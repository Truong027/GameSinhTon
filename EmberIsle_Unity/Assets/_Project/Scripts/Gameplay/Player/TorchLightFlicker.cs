using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Gameplay
{
    /// <summary>
    /// Zero-allocation realistic firelight flicker & 1P/3P perspective anchor tracker for Torch items.
    /// Keeps HeldTorchLight lit and shadow-casting across both First-Person and F5 Third-Person views.
    /// </summary>
    public sealed class TorchLightFlicker : MonoBehaviour
    {
        [SerializeField] private Light _light;
        [SerializeField] private GameFeelConfigSO _feelConfig;
        [SerializeField] private Transform _fpAnchor;
        [SerializeField] private Transform _tpAnchor;
        [SerializeField] private bool _isWorldPickup;
        [SerializeField] private bool _isFirstPerson = true;
        [SerializeField] private Vector3 _tipOffset = new Vector3(0f, 0.52f, 0.12f);

        private static readonly Color CoolEmberColor = new Color(1.0f, 0.44f, 0.12f);
        private static readonly Color HotFlameColor = new Color(1.0f, 0.72f, 0.30f);

        private Vector3 _worldBaseLocalPos;
        private float _noiseSeed;
        private bool _isLit;

        public Light TargetLight => _light;

        public void ConfigureHeld(Light light, Transform fpAnchor, Transform tpAnchor, GameFeelConfigSO config, Vector3 tipOffset = default)
        {
            _light = light;
            _fpAnchor = fpAnchor;
            _tpAnchor = tpAnchor;
            _feelConfig = config;
            _isWorldPickup = false;
            _tipOffset = tipOffset == default ? new Vector3(0f, 0.52f, 0.12f) : tipOffset;
            _noiseSeed = 0.37f;
            _isLit = false;
            if (_light != null) _light.enabled = false;
        }

        public void ConfigureWorld(Light light, GameFeelConfigSO config)
        {
            _light = light;
            _feelConfig = config;
            _isWorldPickup = true;
            _isLit = true;
            if (_light != null)
            {
                _worldBaseLocalPos = _light.transform.localPosition;
                _light.shadows = LightShadows.None;
                _light.enabled = true;
            }
            _noiseSeed = Mathf.Abs((transform.position.x * 13.7f + transform.position.z * 7.3f)) % 100f;
        }

        public void SetActive(bool active)
        {
            _isLit = active;
            if (_light != null)
            {
                _light.enabled = active;
            }
            if (active && !_isWorldPickup)
            {
                SnapToAnchor(Vector3.zero);
            }
        }

        public void SetPerspective(bool isFirstPerson)
        {
            _isFirstPerson = isFirstPerson;
            if (_isLit && !_isWorldPickup)
            {
                SnapToAnchor(Vector3.zero);
            }
        }

        private void Awake()
        {
            if (_isWorldPickup)
            {
                _isLit = true;
                if (_light != null) _worldBaseLocalPos = _light.transform.localPosition;
                _noiseSeed = Mathf.Abs((transform.position.x * 13.7f + transform.position.z * 7.3f)) % 100f;
            }
        }

        private void LateUpdate()
        {
            if (_light == null || !_isLit) return;
            if (!_light.enabled) _light.enabled = true;

            float speed = _feelConfig != null ? _feelConfig.torchFlickerSpeed : 10.5f;
            float t = Time.time;
            float n1 = Mathf.PerlinNoise(t * speed, _noiseSeed);
            float n2 = Mathf.PerlinNoise(t * (speed * 1.92f), _noiseSeed + 4.3f);
            float n3 = Mathf.PerlinNoise(t * (speed * 0.48f), _noiseSeed + 9.1f);
            float flicker = n1 * 0.56f + n2 * 0.28f + n3 * 0.16f;

            if (_isWorldPickup)
            {
                float wBase = _feelConfig != null ? _feelConfig.torchWorldLightIntensity : 6.5f;
                float wRange = _feelConfig != null ? _feelConfig.torchWorldLightRange : 11.0f;
                _light.intensity = wBase * (0.86f + flicker * 0.28f);
                _light.range = wRange;
                _light.color = Color.Lerp(CoolEmberColor, HotFlameColor, flicker);
                _light.transform.localPosition = _worldBaseLocalPos + new Vector3((n1 - 0.5f) * 0.03f, (n2 - 0.5f) * 0.025f, (n3 - 0.5f) * 0.02f);
            }
            else
            {
                float minI = _feelConfig != null ? _feelConfig.torchLightIntensityMin : 11.0f;
                float maxI = _feelConfig != null ? _feelConfig.torchLightIntensityMax : 14.5f;
                float range = _feelConfig != null ? _feelConfig.torchLightRange : 22.0f;
                _light.intensity = Mathf.Lerp(minI, maxI, flicker);
                _light.range = range;
                _light.color = Color.Lerp(CoolEmberColor, HotFlameColor, flicker);
                Vector3 jitter = new Vector3((n1 - 0.5f) * 0.045f, (n2 - 0.5f) * 0.035f, (n3 - 0.5f) * 0.030f);
                SnapToAnchor(jitter);
            }
        }

        private void SnapToAnchor(Vector3 jitter)
        {
            Transform anchor = _isFirstPerson ? _fpAnchor : _tpAnchor;
            if (anchor == null) anchor = _fpAnchor != null ? _fpAnchor : _tpAnchor;
            if (anchor == null || _light == null) return;
            _light.transform.position = anchor.TransformPoint(_tipOffset) + jitter;
        }
    }
}
