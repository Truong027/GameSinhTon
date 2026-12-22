using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Gameplay
{
    /// <summary>
    /// Zero-allocation smart firelight flicker & 1P/3P perspective anchor tracker for Torch items.
    /// Daytime outdoors: disables shadows and uses subtle warm fill so no giant shadow appears under sunlight.
    /// Nighttime or sheltered caves/roofs: smoothly enables soft shadow casting with tuned cave-friendly range & bias.
    /// </summary>
    public sealed class TorchLightFlicker : MonoBehaviour
    {
        [SerializeField] private Light _light;
        [SerializeField] private GameFeelConfigSO _feelConfig;
        [SerializeField] private TimeEventChannelSO _timeChannel;
        [SerializeField] private Transform _fpAnchor;
        [SerializeField] private Transform _tpAnchor;
        [SerializeField] private bool _isWorldPickup;
        [SerializeField] private bool _isFirstPerson = true;
        [SerializeField] private Vector3 _tipOffset = new Vector3(0f, 0.38f, 0.015f);

        private static readonly Color CoolEmberColor = new Color(1.0f, 0.44f, 0.12f);
        private static readonly Color HotFlameColor = new Color(1.0f, 0.72f, 0.30f);
        private static readonly Vector3 RayDiagRight = new Vector3(0.36f, 0.933f, 0f);
        private static readonly Vector3 RayDiagLeft = new Vector3(-0.36f, 0.933f, 0f);

        private readonly RaycastHit[] _shelterHits = new RaycastHit[4];

        private DayNightController _dayNight;
        private Transform _ownerRoot;
        private Transform _fpTipAnchor;
        private Transform _tpTipAnchor;
        private Vector3 _worldBaseLocalPos;
        private float _noiseSeed;
        private float _shelterCheckTimer;
        private float _darkBlend;
        private bool _isLit;
        private bool _isNight;
        private bool _isSheltered;

        public Light TargetLight => _light;
        public bool IsSheltered => _isSheltered;
        public bool IsDarkEnvironment => _isNight || _isSheltered;

        public void SetFirstPersonTipAnchor(Transform tipAnchor)
        {
            _fpTipAnchor = tipAnchor;
            if (_isLit && !_isWorldPickup && _isFirstPerson) SnapToAnchor(Vector3.zero);
        }

        public void SetThirdPersonTipAnchor(Transform tipAnchor)
        {
            _tpTipAnchor = tipAnchor;
            if (_isLit && !_isWorldPickup && !_isFirstPerson) SnapToAnchor(Vector3.zero);
        }

        public void ConfigureHeld(
            Light light,
            Transform fpAnchor,
            Transform tpAnchor,
            GameFeelConfigSO config,
            Vector3 tipOffset = default,
            TimeEventChannelSO timeChannel = null)
        {
            _light = light;
            _fpAnchor = fpAnchor;
            _tpAnchor = tpAnchor;
            _feelConfig = config;
            _timeChannel = timeChannel;
            _isWorldPickup = false;
            _tipOffset = tipOffset == default ? new Vector3(0f, 0.38f, 0.015f) : tipOffset;
            _noiseSeed = 0.37f;
            _isLit = false;
            _ownerRoot = transform.root;
            if (_light != null)
            {
                _light.shadows = LightShadows.None;
                _light.enabled = false;
            }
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
                RefreshEnvironmentNow();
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

        public void RefreshEnvironmentNow()
        {
            if (_isWorldPickup || _light == null) return;
            if (_dayNight == null) _dayNight = FindAnyObjectByType<DayNightController>();
            if (_ownerRoot == null) _ownerRoot = transform.root;
            if (_dayNight != null) _isNight = _dayNight.IsNight;
            UpdateShelterState();
            _shelterCheckTimer = 0.25f;
            _darkBlend = IsDarkEnvironment ? 1f : 0f;
            ApplyHeldLightingState(0.5f, Vector3.zero);
        }

        private void Awake()
        {
            _ownerRoot = transform.root;
            if (_isWorldPickup)
            {
                _isLit = true;
                if (_light != null) _worldBaseLocalPos = _light.transform.localPosition;
                _noiseSeed = Mathf.Abs((transform.position.x * 13.7f + transform.position.z * 7.3f)) % 100f;
            }
            else
            {
                _dayNight = FindAnyObjectByType<DayNightController>();
                if (_dayNight != null) _isNight = _dayNight.IsNight;
                _darkBlend = _isNight ? 1f : 0f;
            }
        }

        private void OnEnable()
        {
            if (!_isWorldPickup && _timeChannel != null)
            {
                _timeChannel.Raised += OnTimeSnapshot;
            }
        }

        private void OnDisable()
        {
            if (_timeChannel != null)
            {
                _timeChannel.Raised -= OnTimeSnapshot;
            }
        }

        private void OnTimeSnapshot(TimeSnapshot snap)
        {
            _isNight = snap.isNight;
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
                if (_dayNight != null) _isNight = _dayNight.IsNight;
                _shelterCheckTimer -= Time.deltaTime;
                if (_shelterCheckTimer <= 0f)
                {
                    _shelterCheckTimer = 0.25f;
                    UpdateShelterState();
                }

                bool darkEnv = _isNight || _isSheltered;
                _darkBlend = Mathf.MoveTowards(_darkBlend, darkEnv ? 1f : 0f, Time.deltaTime * 5.0f);
                Vector3 jitter = new Vector3((n1 - 0.5f) * 0.045f, (n2 - 0.5f) * 0.035f, (n3 - 0.5f) * 0.030f);
                ApplyHeldLightingState(flicker, jitter);
            }
        }

        private void ApplyHeldLightingState(float flicker, Vector3 jitter)
        {
            if (_light == null) return;

            bool darkEnv = _isNight || _isSheltered;
            if (!darkEnv)
            {
                _light.shadows = LightShadows.None;
            }
            else
            {
                _light.shadows = LightShadows.Soft;
                _light.shadowStrength = _feelConfig != null ? _feelConfig.torchNightShadowStrength : 0.70f;
                _light.shadowBias = _feelConfig != null ? _feelConfig.torchShadowBias : 0.05f;
                _light.shadowNormalBias = _feelConfig != null ? _feelConfig.torchShadowNormalBias : 0.45f;
                _light.shadowNearPlane = _feelConfig != null ? _feelConfig.torchShadowNearPlane : 0.30f;
            }

            float dayMin = _feelConfig != null ? _feelConfig.torchDayIntensityMin : 1.8f;
            float dayMax = _feelConfig != null ? _feelConfig.torchDayIntensityMax : 2.8f;
            float dayRange = _feelConfig != null ? _feelConfig.torchDayRange : 7.0f;

            float nightMin = _feelConfig != null ? _feelConfig.torchLightIntensityMin : 10.6f;
            float nightMax = _feelConfig != null ? _feelConfig.torchLightIntensityMax : 12.8f;
            float nightRange = _feelConfig != null ? _feelConfig.torchLightRange : 14.0f;

            float dayI = Mathf.Lerp(dayMin, dayMax, flicker);
            float nightI = Mathf.Lerp(nightMin, nightMax, flicker);
            _light.intensity = Mathf.Lerp(dayI, nightI, _darkBlend);
            _light.range = Mathf.Lerp(dayRange, nightRange, _darkBlend);
            _light.color = Color.Lerp(CoolEmberColor, HotFlameColor, flicker);
            SnapToAnchor(jitter);
        }

        private void UpdateShelterState()
        {
            Transform exactTip = _isFirstPerson ? _fpTipAnchor : _tpTipAnchor;
            Vector3 probePos = (exactTip != null && exactTip.gameObject.activeInHierarchy)
                ? exactTip.position + Vector3.up * 0.15f
                : (_light != null ? _light.transform.position + Vector3.up * 0.15f : transform.position + Vector3.up * 1.4f);

            if (probePos.y < -2.5f)
            {
                _isSheltered = true;
                return;
            }

            int cUp = Physics.RaycastNonAlloc(probePos, Vector3.up, _shelterHits, 28f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            bool hitUp = HasNonSelfHit(cUp, 18f);

            int cRight = Physics.RaycastNonAlloc(probePos, RayDiagRight, _shelterHits, 28f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            bool hitRight = HasNonSelfHit(cRight, 26f);

            int cLeft = Physics.RaycastNonAlloc(probePos, RayDiagLeft, _shelterHits, 28f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            bool hitLeft = HasNonSelfHit(cLeft, 26f);

            int count = (hitUp ? 1 : 0) + (hitRight ? 1 : 0) + (hitLeft ? 1 : 0);
            _isSheltered = hitUp || count >= 2;
        }

        private bool HasNonSelfHit(int count, float maxDist)
        {
            for (int i = 0; i < count; i++)
            {
                Transform t = _shelterHits[i].transform;
                if (t == null) continue;
                if (_ownerRoot != null && t.IsChildOf(_ownerRoot)) continue;
                if (_shelterHits[i].distance <= maxDist) return true;
            }
            return false;
        }

        private void SnapToAnchor(Vector3 jitter)
        {
            if (_light == null) return;
            Transform exactTip = _isFirstPerson ? _fpTipAnchor : _tpTipAnchor;
            if (exactTip != null && exactTip.gameObject.activeInHierarchy)
            {
                _light.transform.position = exactTip.position + jitter;
                return;
            }
            Transform anchor = _isFirstPerson ? _fpAnchor : _tpAnchor;
            if (anchor == null) anchor = _fpAnchor != null ? _fpAnchor : _tpAnchor;
            if (anchor == null) return;
            _light.transform.position = anchor.TransformPoint(_tipOffset) + jitter;
        }
    }
}
