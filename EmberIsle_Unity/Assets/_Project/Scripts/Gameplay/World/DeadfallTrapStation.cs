using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Gameplay
{
    public sealed class DeadfallTrapStation : MonoBehaviour, IInteractable, IWorldBadgeSource
    {
        [SerializeField] private Transform _heavyLogPivot;
        [SerializeField] private ItemDataSO _repairStickItem;
        [SerializeField] private float _damage = 75f;
        [SerializeField] private float _knockbackImpulse = 9f;

        private readonly TrapDurabilityModel _model = new TrapDurabilityModel(4);
        private ISfxService _sfx;
        private ImpactVfxManager _vfx;
        private float _targetDropBlend;

        public bool IsArmed => _model.IsArmed;
        public bool IsBroken => _model.IsBroken;
        public int RemainingCharges => _model.RemainingCharges;

        public void Configure(Transform heavyLogPivot, ItemDataSO repairStickItem, float damage = 75f)
        {
            _heavyLogPivot = heavyLogPivot;
            _repairStickItem = repairStickItem;
            _damage = damage;
            _targetDropBlend = _model.IsArmed ? 0f : 1f;
            ApplyPivotPose(_targetDropBlend);
        }

        private void Awake()
        {
            _sfx = FindAnyObjectByType<AudioManager>();
            _vfx = FindAnyObjectByType<ImpactVfxManager>();
        }

        private void Update()
        {
            _targetDropBlend = _model.IsArmed ? 0f : 1f;
            if (_heavyLogPivot == null) return;
            float currentY = _heavyLogPivot.localPosition.y;
            float desiredY = Mathf.Lerp(1.38f, 0.24f, _targetDropBlend);
            if (Mathf.Abs(currentY - desiredY) > 0.002f)
            {
                float nextY = Mathf.MoveTowards(currentY, desiredY, Time.deltaTime * 11f);
                float blend = Mathf.InverseLerp(1.38f, 0.24f, nextY);
                ApplyPivotPose(blend);
            }
        }

        private void OnTriggerEnter(Collider other) => TrySpringTrap(other);
        private void OnTriggerStay(Collider other) => TrySpringTrap(other);

        private void TrySpringTrap(Collider other)
        {
            if (!_model.IsArmed || other == null) return;
            NightCreatureAI creature = other.GetComponentInParent<NightCreatureAI>();
            if (creature == null || !creature.IsAlive) return;

            if (_model.TryTrigger(out _))
            {
                Vector3 hitDir = (creature.transform.position - transform.position).normalized;
                if (hitDir.sqrMagnitude < 0.01f) hitDir = Vector3.forward;
                creature.ApplyDamage(_damage, creature.transform.position, Vector3.up, null);
                Rigidbody rb = creature.GetComponent<Rigidbody>();
                if (rb != null)
                {
                    rb.AddForce(hitDir * _knockbackImpulse + Vector3.up * 2.5f, ForceMode.VelocityChange);
                }
                _sfx?.PlaySfx(SfxKind.WoodChop, transform.position, 1.0f);
                _vfx?.PlayImpact(ImpactVfxKind.TreeFallDust, transform.position + Vector3.up * 0.2f, Vector3.up);
            }
        }

        public string GetPromptLabel(IItemCollector collector)
        {
            if (_model.IsBroken) return "Repair Deadfall Trap (2 Sticks)";
            if (!_model.IsArmed) return $"Rearm Deadfall Trap ({_model.RemainingCharges}/{_model.MaxCharges})";
            return "Deadfall Trap (Armed)";
        }

        public string GetPromptSubLabel(IItemCollector collector)
        {
            if (_model.IsBroken) return "Needs 2x Stick Bundle in Inventory";
            return _model.IsArmed ? "High-Impact Blood Moon Trap" : "Press [E] to Reset Heavy Log";
        }

        public bool CanInteract(IItemCollector collector)
        {
            if (_model.IsArmed) return false;
            if (!_model.IsBroken) return true;
            return collector != null && _repairStickItem != null && collector.Inventory.CountOf(_repairStickItem) >= 2;
        }

        public void Interact(IItemCollector collector)
        {
            if (!_model.IsBroken && _model.TryRearm())
            {
                _sfx?.PlaySfx(SfxKind.BuildSnap, transform.position, 0.85f);
                return;
            }

            if (_model.IsBroken && collector != null && _repairStickItem != null && collector.Inventory.RemoveItem(_repairStickItem, 2))
            {
                _model.Repair();
                _sfx?.PlaySfx(SfxKind.BuildSnap, transform.position, 0.9f);
            }
        }

        public bool TryGetWorldBadge(out WorldBadgeSnapshot snapshot)
        {
            string sub = _model.IsBroken
                ? "Broken — [E] Repair (2 Sticks)"
                : (_model.IsArmed ? $"Armed ({_model.RemainingCharges}/{_model.MaxCharges} charges)" : $"Triggered — [E] Rearm ({_model.RemainingCharges}/{_model.MaxCharges})");

            snapshot = new WorldBadgeSnapshot
            {
                visible = true,
                worldPosition = transform.position + Vector3.up * 2.15f,
                title = "Deadfall Trap",
                subtitle = sub,
                progress = (float)_model.RemainingCharges / _model.MaxCharges,
                showProgress = true,
                accentColor = _model.IsBroken
                    ? new Color(0.95f, 0.30f, 0.25f, 1f)
                    : (_model.IsArmed ? new Color(0.32f, 0.88f, 0.52f, 1f) : new Color(0.96f, 0.72f, 0.24f, 1f))
            };
            return true;
        }

        private void ApplyPivotPose(float dropBlend)
        {
            if (_heavyLogPivot == null) return;
            _heavyLogPivot.localPosition = new Vector3(0f, Mathf.Lerp(1.38f, 0.24f, dropBlend), 0f);
            _heavyLogPivot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(16f, 0f, dropBlend));
        }
    }
}
