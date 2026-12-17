using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Gameplay
{
    public sealed class AncientBrazierInteractable : MonoBehaviour, IInteractable, IWarmthSource
    {
        [SerializeField] private Light _fireLight;
        [SerializeField] private ParticleSystem _flamePs;
        [SerializeField] private bool _isLit;

        private ISfxService _sfx;
        private float _baseIntensity = 4.5f;

        public bool IsWarmthActive => _isLit;
        public float WarmthRadius => 11.5f;
        public float WarmthBonus => 20f;
        public bool RepelsShadowStalkers => _isLit;
        public Vector3 Position => transform.position;

        public void Configure(Light fireLight, ParticleSystem flamePs, bool startLit = false)
        {
            _fireLight = fireLight;
            _flamePs = flamePs;
            _isLit = startLit;
            if (_fireLight != null) _baseIntensity = _fireLight.intensity;
            ApplyState();
        }

        private void Awake()
        {
            _sfx = FindAnyObjectByType<AudioManager>();
            if (_fireLight != null) _baseIntensity = _fireLight.intensity;
            ApplyState();
        }

        private void Update()
        {
            if (_isLit && _fireLight != null)
            {
                _fireLight.intensity = _baseIntensity + Mathf.PerlinNoise(Time.time * 8.5f, transform.position.x) * 1.4f;
            }
        }

        public string GetPromptLabel(IItemCollector collector)
        {
            if (_isLit) return "Ancient Brazier (Burning)";
            ItemDataSO held = collector?.ActiveHeldItem;
            if (held != null && (held.repelsShadowStalkers || held.isCampfireFuel))
                return "Ignite Ancient Brazier";
            return "Ancient Brazier (Hold Torch or Wood)";
        }

        public string GetPromptSubLabel(IItemCollector collector) => _isLit ? "Warm Sanctuary · Repels Stalkers" : "Permanent fire beacon";

        public bool CanInteract(IItemCollector collector)
        {
            if (_isLit || collector == null) return false;
            ItemDataSO held = collector.ActiveHeldItem;
            return held != null && (held.repelsShadowStalkers || held.isCampfireFuel);
        }

        public void Interact(IItemCollector collector)
        {
            if (!CanInteract(collector)) return;
            ItemDataSO held = collector.ActiveHeldItem;
            if (held != null && !held.repelsShadowStalkers)
            {
                if (!collector.TryConsumeActiveItem(1)) return;
            }

            _isLit = true;
            ApplyState();
            _sfx?.PlaySfx(SfxKind.FireCrackle, transform.position, 0.9f);
            if (collector is PlayerSurvivalController psc)
            {
                psc.ShowToast("Ancient Brazier Lit! Shadow Stalkers repelled.");
            }
        }

        private void ApplyState()
        {
            if (_fireLight != null) _fireLight.enabled = _isLit;
            if (_flamePs != null)
            {
                if (_isLit && !_flamePs.isPlaying) _flamePs.Play();
                else if (!_isLit && _flamePs.isPlaying) _flamePs.Stop();
            }
        }
    }
}
