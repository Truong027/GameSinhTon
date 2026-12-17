using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Gameplay
{
    public sealed class BrazierPalisadeStation : MonoBehaviour, IInteractable, IWarmthSource, IWorldBadgeSource
    {
        [SerializeField] private Light _fireLight;
        [SerializeField] private ParticleSystem _flameParticles;
        [SerializeField] private float _fuelRemainingSeconds = 180f;
        [SerializeField] private float _warmthRadius = 7.5f;
        [SerializeField] private float _warmthBonus = 14f;
        [SerializeField] private float _contactDamage = 18f;

        private ISfxService _sfx;
        private float _contactCooldown;

        public bool IsWarmthActive => _fuelRemainingSeconds > 0f;
        public float WarmthRadius => _warmthRadius;
        public float WarmthBonus => _warmthBonus;
        public bool RepelsShadowStalkers => _fuelRemainingSeconds > 0f;
        public Vector3 Position => transform.position;

        public void Configure(Light fireLight, ParticleSystem flameParticles, float initialFuel = 180f)
        {
            _fireLight = fireLight;
            _flameParticles = flameParticles;
            _fuelRemainingSeconds = initialFuel;
        }

        private void Awake()
        {
            _sfx = FindAnyObjectByType<AudioManager>();
            UpdateVisuals();
        }

        private void Update()
        {
            if (_contactCooldown > 0f) _contactCooldown -= Time.deltaTime;

            bool wasLit = IsWarmthActive;
            if (_fuelRemainingSeconds > 0f)
            {
                _fuelRemainingSeconds = Mathf.Max(0f, _fuelRemainingSeconds - Time.deltaTime);
                if (_fireLight != null)
                {
                    float flicker = Mathf.PerlinNoise(Time.time * 8f, 3.1f);
                    _fireLight.intensity = 3.2f + flicker * 1.1f;
                }
            }

            if (wasLit != IsWarmthActive) UpdateVisuals();
        }

        private void OnTriggerStay(Collider other)
        {
            if (_contactCooldown > 0f || other == null) return;
            NightCreatureAI creature = other.GetComponentInParent<NightCreatureAI>();
            if (creature != null && creature.IsAlive)
            {
                creature.ApplyDamage(_contactDamage, other.transform.position, Vector3.up, null);
                _contactCooldown = 1.2f;
            }
        }

        public string GetPromptLabel(IItemCollector collector)
        {
            ItemDataSO held = collector?.ActiveHeldItem;
            if (held != null && held.isCampfireFuel)
                return $"Add {held.displayName} (+{held.fuelBurnSeconds:0}s Brazier)";
            return IsWarmthActive ? "Brazier Palisade (Lit)" : "Brazier Palisade (Unlit)";
        }

        public string GetPromptSubLabel(IItemCollector collector)
        {
            return IsWarmthActive
                ? $"Fuel: {_fuelRemainingSeconds:0}s · Repels Shadow Stalkers"
                : "Hold Wood Log or Stick Bundle & [E]";
        }

        public bool CanInteract(IItemCollector collector)
        {
            return collector?.ActiveHeldItem != null && collector.ActiveHeldItem.isCampfireFuel;
        }

        public void Interact(IItemCollector collector)
        {
            ItemDataSO held = collector?.ActiveHeldItem;
            if (held != null && held.isCampfireFuel && collector.TryConsumeActiveItem(1))
            {
                _fuelRemainingSeconds += held.fuelBurnSeconds;
                _sfx?.PlaySfx(SfxKind.FireCrackle, transform.position, 0.8f);
                UpdateVisuals();
            }
        }

        public bool TryGetWorldBadge(out WorldBadgeSnapshot snapshot)
        {
            snapshot = new WorldBadgeSnapshot
            {
                visible = true,
                worldPosition = transform.position + Vector3.up * 2.25f,
                title = "Brazier Palisade",
                subtitle = IsWarmthActive ? $"Lit ({_fuelRemainingSeconds:0}s) · Fire Perimeter" : "Unlit — Add Wood/Sticks",
                progress = Mathf.Clamp01(_fuelRemainingSeconds / 180f),
                showProgress = true,
                accentColor = IsWarmthActive ? new Color(1.0f, 0.56f, 0.20f, 1f) : new Color(0.62f, 0.68f, 0.75f, 1f)
            };
            return true;
        }

        private void UpdateVisuals()
        {
            bool lit = IsWarmthActive;
            if (_fireLight != null) _fireLight.enabled = lit;
            if (_flameParticles != null)
            {
                if (lit && !_flameParticles.isPlaying) _flameParticles.Play();
                else if (!lit && _flameParticles.isPlaying) _flameParticles.Stop();
            }
        }
    }
}
