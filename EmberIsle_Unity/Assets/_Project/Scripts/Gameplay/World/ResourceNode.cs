using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Gameplay
{
    public sealed class ResourceNode : MonoBehaviour, IDamageable, IInteractable
    {
        [SerializeField] private ResourceNodeKind _nodeKind = ResourceNodeKind.PineTree;
        [SerializeField] private float _maxHp = 50f;
        [SerializeField] private ItemDataSO _primaryDrop;
        [SerializeField] private int _dropCount = 3;
        [SerializeField] private int _dropCountMax = 0;
        [SerializeField] private ItemDataSO _secondaryDrop;
        [SerializeField] private int _secondaryCount = 1;
        [SerializeField] private float _secondaryDropChance = 1f;
        [SerializeField] private ItemDataSO _bonusDrop;
        [SerializeField] private float _bonusDropChance = 0f;
        [SerializeField] private bool _allowDirectHarvestInteract;
        [SerializeField] private float _respawnSeconds = 120f;

        private float _hp;
        private int _lastHitFoliageBonus = 1;
        private float _hitShakeTimer;
        private bool _isFalling;
        private float _fallTimer;
        private Vector3 _fallAxis = Vector3.right;
        private float _respawnTimer;
        private Vector3 _baseScale;
        private Quaternion _baseRotation;
        private Collider[] _colliders;
        private Renderer[] _renderers;
        private ISfxService _sfx;
        private ImpactVfxManager _vfx;
        private WindSwayAnimation _sway;

        public bool IsAlive => _hp > 0f && !_isFalling;
        public ResourceNodeKind NodeKind => _nodeKind;
        public long ProceduralNodeHash { get; set; }
        public int PoolPrefabIndex { get; set; } = -1;
        public event System.Action<ResourceNode> OnNodeDepleted;

        public void Configure(
            ResourceNodeKind kind,
            float maxHp,
            ItemDataSO primaryDrop,
            int dropCount,
            ItemDataSO secondaryDrop,
            int secondaryCount,
            bool allowDirectInteract)
        {
            _nodeKind = kind;
            _maxHp = maxHp;
            _primaryDrop = primaryDrop;
            _dropCount = dropCount;
            _secondaryDrop = secondaryDrop;
            _secondaryCount = secondaryCount;
            _allowDirectHarvestInteract = allowDirectInteract;
        }

        public void ConfigureDropChances(int primaryMaxCount, float secondaryChance, ItemDataSO bonusDrop = null, float bonusChance = 0f)
        {
            _dropCountMax = primaryMaxCount;
            _secondaryDropChance = Mathf.Clamp01(secondaryChance);
            _bonusDrop = bonusDrop;
            _bonusDropChance = Mathf.Clamp01(bonusChance);
        }

        private void Awake()
        {
            _hp = _maxHp;
            _baseScale = transform.localScale;
            _baseRotation = transform.rotation;
            _colliders = GetComponentsInChildren<Collider>(true);
            _renderers = GetComponentsInChildren<Renderer>(true);
            _sfx = FindAnyObjectByType<AudioManager>();
            _vfx = FindAnyObjectByType<ImpactVfxManager>();
            _sway = GetComponent<WindSwayAnimation>();
        }

        private void Update()
        {
            if (_hitShakeTimer > 0f && !_isFalling)
            {
                _hitShakeTimer -= Time.deltaTime;
                float s = Mathf.Sin(_hitShakeTimer * 52f) * 0.045f * _hitShakeTimer;
                float tilt = Mathf.Sin(_hitShakeTimer * 44f) * 3.5f * _hitShakeTimer;
                transform.localScale = _baseScale * (1f + s);
                transform.rotation = _baseRotation * Quaternion.Euler(tilt, 0f, -tilt * 0.6f);
                if (_hitShakeTimer <= 0f)
                {
                    transform.localScale = _baseScale;
                    transform.rotation = _baseRotation;
                }
            }

            if (_isFalling)
            {
                _fallTimer += Time.deltaTime;
                float t = Mathf.Clamp01(_fallTimer / 1.05f);
                float ease = t * t * t;
                transform.rotation = _baseRotation * Quaternion.AngleAxis(ease * 86f, _fallAxis);
                if (t >= 1f)
                {
                    _isFalling = false;
                    _vfx?.PlayImpact(ImpactVfxKind.TreeFallDust, transform.position + _fallAxis * 2f, Vector3.up);
                    FinishDepleteAndSpawnDrops();
                }
                return;
            }

            if (_hp <= 0f)
            {
                _respawnTimer -= Time.deltaTime;
                if (_respawnTimer <= 0f)
                {
                    RespawnNode();
                }
            }
        }

        public void ApplyDamage(float amount, Vector3 hitPoint, Vector3 hitNormal, ItemDataSO weaponOrTool)
        {
            if (!IsAlive) return;

            float mult = 1f;
            if (weaponOrTool != null)
            {
                if (_nodeKind == ResourceNodeKind.DryGrass)
                {
                    mult = Mathf.Max(weaponOrTool.treeDamageMultiplier, weaponOrTool.foliageHarvestMultiplier);
                    _lastHitFoliageBonus = (weaponOrTool.toolSpecialty == ToolSpecialtyKind.Shears || weaponOrTool.toolSpecialty == ToolSpecialtyKind.Sickle) ? 2 : 1;
                }
                else if (_nodeKind == ResourceNodeKind.PineTree)
                {
                    mult = weaponOrTool.toolSpecialty == ToolSpecialtyKind.Saw
                        ? Mathf.Max(weaponOrTool.treeDamageMultiplier, 2.2f)
                        : weaponOrTool.treeDamageMultiplier;
                }
                else if (_nodeKind == ResourceNodeKind.FlintBoulder || _nodeKind == ResourceNodeKind.IronVein)
                {
                    mult = weaponOrTool.toolSpecialty == ToolSpecialtyKind.Chisel
                        ? Mathf.Max(weaponOrTool.rockDamageMultiplier, 2.0f)
                        : weaponOrTool.rockDamageMultiplier;
                }
            }
            else if (_nodeKind == ResourceNodeKind.DryGrass)
            {
                _lastHitFoliageBonus = 1;
            }

            _hp -= amount * mult;
            _hitShakeTimer = 0.22f;

            bool isFoliage = _nodeKind == ResourceNodeKind.BerryBush || _nodeKind == ResourceNodeKind.MushroomCluster || _nodeKind == ResourceNodeKind.DryGrass;
            ImpactVfxKind vfxKind = _nodeKind == ResourceNodeKind.PineTree ? ImpactVfxKind.WoodChips
                : (isFoliage ? ImpactVfxKind.FoliageBurst : ImpactVfxKind.StoneSparks);
            _vfx?.PlayImpact(vfxKind, hitPoint, hitNormal);

            SfxKind sound = _nodeKind == ResourceNodeKind.PineTree ? SfxKind.WoodChop
                : (isFoliage ? SfxKind.BushRustle : SfxKind.RockHit);
            _sfx?.PlaySfx(sound, hitPoint, 0.85f);

            if (_hp <= 0f)
            {
                if (_nodeKind == ResourceNodeKind.PineTree)
                {
                    _isFalling = true;
                    _fallTimer = 0f;
                    _sway?.SetPaused(true);
                    Vector3 pushDir = transform.position - hitPoint;
                    pushDir.y = 0f;
                    _fallAxis = pushDir.sqrMagnitude > 0.001f ? Vector3.Cross(Vector3.up, pushDir.normalized) : Vector3.right;
                    for (int i = 0; i < _colliders.Length; i++) _colliders[i].enabled = false;
                }
                else
                {
                    FinishDepleteAndSpawnDrops();
                }
            }
        }

        private void FinishDepleteAndSpawnDrops()
        {
            int primaryQty = _dropCountMax > _dropCount ? Random.Range(_dropCount, _dropCountMax + 1) : _dropCount;
            if (_nodeKind == ResourceNodeKind.DryGrass && _lastHitFoliageBonus > 1)
            {
                primaryQty *= _lastHitFoliageBonus;
            }
            _lastHitFoliageBonus = 1;
            SpawnPickups(_primaryDrop, primaryQty);
            if (_secondaryDrop != null && _secondaryCount > 0 && (_secondaryDropChance >= 0.999f || Random.value <= _secondaryDropChance))
            {
                SpawnPickups(_secondaryDrop, _secondaryCount);
            }
            if (_bonusDrop != null && _bonusDropChance > 0f && Random.value <= _bonusDropChance)
            {
                SpawnPickups(_bonusDrop, 1);
            }

            for (int i = 0; i < _colliders.Length; i++) _colliders[i].enabled = false;
            for (int i = 0; i < _renderers.Length; i++) _renderers[i].enabled = false;
            _respawnTimer = _respawnSeconds;
            OnNodeDepleted?.Invoke(this);
        }

        public void ResetForPool(Vector3 position, Quaternion rotation, Vector3 scale, long nodeHash)
        {
            if (_colliders == null || _colliders.Length == 0) _colliders = GetComponentsInChildren<Collider>(true);
            if (_renderers == null || _renderers.Length == 0) _renderers = GetComponentsInChildren<Renderer>(true);

            transform.position = position;
            transform.rotation = rotation;
            transform.localScale = scale;
            _baseRotation = rotation;
            _baseScale = scale;
            _hp = _maxHp;
            _isFalling = false;
            _fallTimer = 0f;
            _hitShakeTimer = 0f;
            _respawnTimer = 0f;
            ProceduralNodeHash = nodeHash;
            _sway?.SetPaused(false);
            for (int i = 0; i < _colliders.Length; i++) _colliders[i].enabled = true;
            for (int i = 0; i < _renderers.Length; i++) _renderers[i].enabled = true;
        }

        private void RespawnNode()
        {
            _hp = _maxHp;
            _isFalling = false;
            _sway?.SetPaused(false);
            transform.rotation = _baseRotation;
            transform.localScale = _baseScale;
            for (int i = 0; i < _colliders.Length; i++) _colliders[i].enabled = true;
            for (int i = 0; i < _renderers.Length; i++) _renderers[i].enabled = true;
        }

        private void SpawnPickups(ItemDataSO item, int count)
        {
            if (item == null || item.worldPrefab == null || count <= 0) return;

            for (int i = 0; i < count; i++)
            {
                Vector3 offset = new Vector3(Random.Range(-0.8f, 0.8f), 0.85f, Random.Range(-0.8f, 0.8f));
                GameObject go = Instantiate(item.worldPrefab, transform.position + offset, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
                WorldItemPickup pickup = go.GetComponent<WorldItemPickup>();
                if (pickup != null) pickup.Initialize(item, 1);

                Rigidbody rb = go.GetComponent<Rigidbody>();
                if (rb != null)
                {
                    rb.linearVelocity = new Vector3(Random.Range(-1.8f, 1.8f), 2.8f, Random.Range(-1.8f, 1.8f));
                }
            }
        }

        public string GetPromptLabel(IItemCollector collector)
        {
            if (_nodeKind == ResourceNodeKind.DryGrass)
            {
                ItemDataSO held = collector != null ? collector.ActiveHeldItem : null;
                bool bonus = held != null && (held.toolSpecialty == ToolSpecialtyKind.Shears || held.toolSpecialty == ToolSpecialtyKind.Sickle);
                return bonus ? "Cut Dry Grass (x2)" : "Pluck Dry Grass";
            }
            return _allowDirectHarvestInteract ? $"Harvest {_nodeKind}" : $"{_nodeKind} (Strike with Tool)";
        }

        public string GetPromptSubLabel(IItemCollector collector)
        {
            if (_nodeKind == ResourceNodeKind.DryGrass)
                return "[E] Gather Fiber • [LMB] Cut (x2 Shears/Sickle)";
            return _allowDirectHarvestInteract ? "Gather with [E]" : $"HP: {Mathf.CeilToInt(_hp)}/{Mathf.CeilToInt(_maxHp)}";
        }

        public bool CanInteract(IItemCollector collector) => IsAlive && _allowDirectHarvestInteract;

        public void Interact(IItemCollector collector)
        {
            if (!CanInteract(collector)) return;
            _sfx?.PlaySfx(SfxKind.BushRustle, transform.position, 0.8f);
            _vfx?.PlayImpact(ImpactVfxKind.FoliageBurst, transform.position + Vector3.up * 0.6f, Vector3.up);
            if (_nodeKind == ResourceNodeKind.DryGrass)
            {
                ItemDataSO held = collector != null ? collector.ActiveHeldItem : null;
                int bonus = (held != null && (held.toolSpecialty == ToolSpecialtyKind.Shears || held.toolSpecialty == ToolSpecialtyKind.Sickle)) ? 2 : 1;
                int qty = Random.Range(1, 3) * bonus;
                if (_primaryDrop != null) collector.TryAddItem(_primaryDrop, qty);
                if (_secondaryDrop != null && (_secondaryDropChance >= 0.999f || Random.value <= _secondaryDropChance))
                    collector.TryAddItem(_secondaryDrop, _secondaryCount);
                if (_bonusDrop != null && _bonusDropChance > 0f && Random.value <= _bonusDropChance)
                    collector.TryAddItem(_bonusDrop, 1);
            }
            else
            {
                if (_primaryDrop != null) collector.TryAddItem(_primaryDrop, _dropCount);
                if (_secondaryDrop != null) collector.TryAddItem(_secondaryDrop, _secondaryCount);
            }

            _hp = 0f;
            for (int i = 0; i < _colliders.Length; i++) _colliders[i].enabled = false;
            for (int i = 0; i < _renderers.Length; i++) _renderers[i].enabled = false;
            _respawnTimer = _respawnSeconds;
            OnNodeDepleted?.Invoke(this);
        }
    }
}
