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
        [SerializeField] private ItemDataSO _secondaryDrop;
        [SerializeField] private int _secondaryCount = 1;
        [SerializeField] private bool _allowDirectHarvestInteract;
        [SerializeField] private float _respawnSeconds = 120f;

        private float _hp;
        private float _hitShakeTimer;
        private float _respawnTimer;
        private Vector3 _baseScale;
        private Quaternion _baseRotation;
        private Collider[] _colliders;
        private Renderer[] _renderers;
        private ISfxService _sfx;

        public bool IsAlive => _hp > 0f;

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

        private void Awake()
        {
            _hp = _maxHp;
            _baseScale = transform.localScale;
            _baseRotation = transform.rotation;
            _colliders = GetComponentsInChildren<Collider>(true);
            _renderers = GetComponentsInChildren<Renderer>(true);
            _sfx = FindFirstObjectByType<AudioManager>();
        }

        private void Update()
        {
            if (_hitShakeTimer > 0f)
            {
                _hitShakeTimer -= Time.deltaTime;
                float s = Mathf.Sin(_hitShakeTimer * 48f) * 0.06f * _hitShakeTimer;
                transform.localScale = _baseScale * (1f + s);
                if (_hitShakeTimer <= 0f)
                {
                    transform.localScale = _baseScale;
                }
            }

            if (!IsAlive)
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
                if (_nodeKind == ResourceNodeKind.PineTree)
                    mult = weaponOrTool.treeDamageMultiplier;
                else if (_nodeKind == ResourceNodeKind.FlintBoulder || _nodeKind == ResourceNodeKind.IronVein)
                    mult = weaponOrTool.rockDamageMultiplier;
            }

            _hp -= amount * mult;
            _hitShakeTimer = 0.2f;

            SfxKind sound = _nodeKind == ResourceNodeKind.PineTree ? SfxKind.WoodChop
                : (_nodeKind == ResourceNodeKind.BerryBush || _nodeKind == ResourceNodeKind.MushroomCluster ? SfxKind.BushRustle : SfxKind.RockHit);
            _sfx?.PlaySfx(sound, hitPoint, 0.85f);

            if (_hp <= 0f)
            {
                DepleteAndSpawnDrops();
            }
        }

        private void DepleteAndSpawnDrops()
        {
            SpawnPickups(_primaryDrop, _dropCount);
            SpawnPickups(_secondaryDrop, _secondaryCount);

            for (int i = 0; i < _colliders.Length; i++) _colliders[i].enabled = false;
            for (int i = 0; i < _renderers.Length; i++) _renderers[i].enabled = false;
            _respawnTimer = _respawnSeconds;
        }

        private void RespawnNode()
        {
            _hp = _maxHp;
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
                Vector3 offset = new Vector3(Random.Range(-0.7f, 0.7f), 0.75f, Random.Range(-0.7f, 0.7f));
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
            return _allowDirectHarvestInteract ? $"Harvest {_nodeKind}" : $"{_nodeKind} (Strike with Tool)";
        }

        public string GetPromptSubLabel(IItemCollector collector)
        {
            return _allowDirectHarvestInteract ? "Gather with [E]" : $"HP: {Mathf.CeilToInt(_hp)}/{Mathf.CeilToInt(_maxHp)}";
        }

        public bool CanInteract(IItemCollector collector) => IsAlive && _allowDirectHarvestInteract;

        public void Interact(IItemCollector collector)
        {
            if (!CanInteract(collector)) return;
            _sfx?.PlaySfx(SfxKind.BushRustle, transform.position, 0.8f);
            if (_primaryDrop != null) collector.TryAddItem(_primaryDrop, _dropCount);
            if (_secondaryDrop != null) collector.TryAddItem(_secondaryDrop, _secondaryCount);

            _hp = 0f;
            for (int i = 0; i < _colliders.Length; i++) _colliders[i].enabled = false;
            for (int i = 0; i < _renderers.Length; i++) _renderers[i].enabled = false;
            _respawnTimer = _respawnSeconds;
        }
    }
}
