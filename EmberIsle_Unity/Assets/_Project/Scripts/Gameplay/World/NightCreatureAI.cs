using Unity.Profiling;
using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Gameplay
{
    public enum CreatureArchetype
    {
        WildBoar = 0,
        ShadowStalker = 1
    }

    public sealed class NightCreatureAI : MonoBehaviour, IDamageable
    {
        [SerializeField] private CreatureArchetype _archetype = CreatureArchetype.WildBoar;
        [SerializeField] private float _maxHp = 45f;
        [SerializeField] private float _moveSpeed = 3.8f;
        [SerializeField] private float _attackDamage = 14f;
        [SerializeField] private ItemDataSO _dropItem;
        [SerializeField] private int _dropCount = 2;

        private float _hp;
        private float _attackCooldown;
        private float _hitFlashTimer;
        private float _currentMoveSpeed;
        private Vector3 _wanderCenter;
        private Vector3 _wanderTarget;
        private float _wanderTimer;
        private PlayerSurvivalController _player;
        private DayNightController _dayNight;
        private WorldChunkManager _chunkManager;
        private FloatingOriginManager _floatingOrigin;
        private ISfxService _sfx;
        private ImpactVfxManager _vfx;
        private ProceduralCreatureAnimator _animator;
        private Renderer[] _renderers;
        private MaterialPropertyBlock _mpb;

        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        public bool IsAlive => _hp > 0f;
        public CreatureArchetype Archetype => _archetype;

        public void Configure(CreatureArchetype archetype, float maxHp, float moveSpeed, float attackDamage, ItemDataSO dropItem, int dropCount)
        {
            _archetype = archetype;
            _maxHp = maxHp;
            _moveSpeed = moveSpeed;
            _attackDamage = attackDamage;
            _dropItem = dropItem;
            _dropCount = dropCount;
        }

        private void Awake()
        {
            _hp = _maxHp;
            _wanderCenter = transform.position;
            _wanderTarget = _wanderCenter;
            _player = FindAnyObjectByType<PlayerSurvivalController>();
            _dayNight = FindAnyObjectByType<DayNightController>();
            _chunkManager = FindAnyObjectByType<WorldChunkManager>();
            _floatingOrigin = FindAnyObjectByType<FloatingOriginManager>();
            _sfx = FindAnyObjectByType<AudioManager>();
            _vfx = FindAnyObjectByType<ImpactVfxManager>();
            _animator = GetComponent<ProceduralCreatureAnimator>();
            _renderers = GetComponentsInChildren<Renderer>();
            _mpb = new MaterialPropertyBlock();
        }

        private static readonly ProfilerMarker CreatureAiMarker = new ProfilerMarker("EmberIsle.CreatureAI");
        private static readonly Collider[] RepelColliderBuffer = new Collider[32];

        private void Update()
        {
            using (CreatureAiMarker.Auto())
            {
            if (!IsAlive || _player == null) return;

            float dt = Time.deltaTime;
            _attackCooldown = Mathf.Max(0f, _attackCooldown - dt);
            _currentMoveSpeed = 0f;

            if (_hitFlashTimer > 0f)
            {
                _hitFlashTimer -= dt;
                if (_hitFlashTimer <= 0f) ClearEmissionFlash();
            }

            if (_archetype == CreatureArchetype.ShadowStalker && _dayNight != null && !_dayNight.IsNight)
            {
                Destroy(gameObject);
                return;
            }

            Vector3 toPlayer = _player.transform.position - transform.position;
            toPlayer.y = 0f;
            float dist = toPlayer.magnitude;

            if (_archetype == CreatureArchetype.ShadowStalker)
            {
                bool bloodMoon = _dayNight != null && _dayNight.IsBloodMoon;
                bool repelledByTorch = !bloodMoon && _player.IsHoldingRepellingTorch && dist < 8.5f;
                Vector3 fireRepelPos = FindNearestRepellingFire(out bool nearFire);

                if (nearFire && !bloodMoon)
                {
                    MoveAwayFrom(fireRepelPos, dt, _moveSpeed * 1.15f);
                }
                else if (repelledByTorch)
                {
                    MoveAwayFrom(_player.transform.position, dt, _moveSpeed * 1.1f);
                }
                else if (dist < 28f)
                {
                    MoveTowards(_player.transform.position, dt, _moveSpeed * (bloodMoon ? 1.25f : 1f));
                    if (dist <= 2.2f && _attackCooldown <= 0f)
                    {
                        _attackCooldown = 1.35f;
                        _animator?.TriggerAttackLunge();
                        _sfx?.PlaySfx(SfxKind.StalkerHiss, transform.position, 0.8f);
                        _player.ReceiveEnemyDamage(_attackDamage * (bloodMoon ? 1.35f : 1f), isShadowStalker: true);
                    }
                }
                else
                {
                    Wander(dt);
                }
            }
            else
            {
                if (dist < 8.0f)
                {
                    MoveTowards(_player.transform.position, dt, _moveSpeed * 1.12f);
                    if (dist <= 2.1f && _attackCooldown <= 0f)
                    {
                        _attackCooldown = 1.6f;
                        _animator?.TriggerAttackLunge();
                        _sfx?.PlaySfx(SfxKind.BoarGrunt, transform.position, 0.7f);
                        _player.ReceiveEnemyDamage(_attackDamage);
                    }
                }
                else
                {
                    Wander(dt);
                }
            }

            SnapToGround(dt);
            _animator?.SetMoveSpeed(_currentMoveSpeed);
            }
        }

        private void Wander(float dt)
        {
            _wanderTimer -= dt;
            if (_wanderTimer <= 0f || Vector3.Distance(transform.position, _wanderTarget) < 1.2f)
            {
                _wanderTimer = Random.Range(3f, 6f);
                Vector2 rnd = Random.insideUnitCircle * 9f;
                _wanderTarget = _wanderCenter + new Vector3(rnd.x, 0f, rnd.y);
            }
            MoveTowards(_wanderTarget, dt, _moveSpeed * 0.55f);
        }

        private static readonly RaycastHit[] GroundHitsBuffer = new RaycastHit[8];

        private void SnapToGround(float dt)
        {
            Vector3 probe = transform.position + Vector3.up * 12.0f;
            Ray downRay = new Ray(probe, Vector3.down);

            // Prioritize live 3D Marching Cubes chunks and solid world geometry across the 8km world
            int hitCount = Physics.RaycastNonAlloc(downRay, GroundHitsBuffer, 36.0f, ~0, QueryTriggerInteraction.Ignore);
            float bestY = float.NegativeInfinity;
            bool found = false;
            for (int i = 0; i < hitCount; i++)
            {
                Collider col = GroundHitsBuffer[i].collider;
                if (col == null) continue;
                if (col.GetComponentInParent<NightCreatureAI>() != null) continue;
                if (col.GetComponentInParent<FirstPersonController>() != null) continue;
                if (GroundHitsBuffer[i].point.y > bestY)
                {
                    bestY = GroundHitsBuffer[i].point.y;
                    found = true;
                }
            }

            if (found)
            {
                Vector3 pos = transform.position;
                pos.y = Mathf.Lerp(pos.y, bestY, Mathf.Clamp01(dt * 24f));
                transform.position = pos;
                return;
            }

            // Fallback to deterministic open-world surface heightfield when outside detailed chunks
            int seed = _chunkManager != null ? _chunkManager.WorldSeed : WorldTerrainConfig.CanonicalSeed;
            Vector3 wPos = _floatingOrigin != null ? _floatingOrigin.ToWorldPosition(transform.position) : transform.position;
            float surfY = WorldDensitySampler.SampleSurfaceHeight(wPos.x, wPos.z, seed);
            if (surfY > -120f)
            {
                Vector3 pos = transform.position;
                pos.y = Mathf.Lerp(pos.y, surfY, Mathf.Clamp01(dt * 14f));
                transform.position = pos;
            }
        }

        private Vector3 FindNearestRepellingFire(out bool found)
        {
            found = false;
            int hitCount = Physics.OverlapSphereNonAlloc(transform.position, 10f, RepelColliderBuffer);
            for (int i = 0; i < hitCount; i++)
            {
                Collider col = RepelColliderBuffer[i];
                if (col == null) continue;
                IWarmthSource ws = col.GetComponentInParent<IWarmthSource>();
                if (ws != null && ws.IsWarmthActive && ws.RepelsShadowStalkers)
                {
                    if (Vector3.Distance(transform.position, ws.Position) <= ws.WarmthRadius + 1.5f)
                    {
                        found = true;
                        return ws.Position;
                    }
                }
            }
            return Vector3.zero;
        }

        private void MoveTowards(Vector3 target, float dt, float speed)
        {
            Vector3 dir = target - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.04f) return;
            dir.Normalize();
            Vector3 nextPos = transform.position + dir * (speed * dt);
            if (_chunkManager != null && _chunkManager.IsSubmergedAtLocal(nextPos + Vector3.down * 0.25f))
            {
                return;
            }
            if (_chunkManager != null)
            {
                float nextSurf = _chunkManager.SampleSurfaceHeightAtLocal(nextPos);
                if (transform.position.y - nextSurf > 4.0f) return;
            }
            _currentMoveSpeed = speed;
            transform.position = nextPos;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), dt * 8f);
        }

        private void MoveAwayFrom(Vector3 threat, float dt, float speed)
        {
            Vector3 dir = transform.position - threat;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) dir = transform.forward;
            dir.Normalize();
            _currentMoveSpeed = speed;
            transform.position += dir * (speed * dt);
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), dt * 8f);
        }

        public void ApplyDamage(float amount, Vector3 hitPoint, Vector3 hitNormal, ItemDataSO weaponOrTool)
        {
            if (!IsAlive) return;
            _hp -= amount;
            _hitFlashTimer = 0.14f;
            SetEmissionFlash(new Color(0.75f, 0.15f, 0.12f));
            _animator?.TriggerHitStagger();
            _vfx?.PlayImpact(ImpactVfxKind.HitBlood, hitPoint, hitNormal);

            _sfx?.PlaySfx(_archetype == CreatureArchetype.WildBoar ? SfxKind.BoarGrunt : SfxKind.StalkerHiss, hitPoint, 0.85f);

            if (_hp <= 0f)
            {
                if (_dropItem != null && _dropItem.worldPrefab != null)
                {
                    for (int i = 0; i < _dropCount; i++)
                    {
                        Vector3 pos = transform.position + new Vector3(Random.Range(-0.6f, 0.6f), 0.7f, Random.Range(-0.6f, 0.6f));
                        GameObject go = Instantiate(_dropItem.worldPrefab, pos, Quaternion.identity);
                        WorldItemPickup p = go.GetComponent<WorldItemPickup>();
                        if (p != null) p.Initialize(_dropItem, 1);
                    }
                }
                Destroy(gameObject);
            }
        }

        private void SetEmissionFlash(Color color)
        {
            if (_renderers == null || _mpb == null) return;
            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] != null)
                {
                    _renderers[i].GetPropertyBlock(_mpb);
                    _mpb.SetColor(EmissionColorId, color);
                    _renderers[i].SetPropertyBlock(_mpb);
                }
            }
        }

        private void ClearEmissionFlash()
        {
            if (_renderers == null) return;
            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] != null)
                {
                    _renderers[i].SetPropertyBlock(null);
                }
            }
        }
    }
}
