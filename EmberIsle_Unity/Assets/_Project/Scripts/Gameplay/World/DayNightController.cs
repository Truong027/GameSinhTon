using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Gameplay
{
    public sealed class DayNightController : MonoBehaviour
    {
        [Header("Lighting, Sky & Events")]
        [SerializeField] private Light _sunLight;
        [SerializeField] private Material _skyboxMaterial;
        [SerializeField] private TimeEventChannelSO _timeEventChannel;
        [SerializeField] private StringEventChannelSO _toastChannel;

        private static readonly int SkyTintId = Shader.PropertyToID("_SkyTint");
        private static readonly int GroundColorId = Shader.PropertyToID("_GroundColor");
        private static readonly int AtmosphereId = Shader.PropertyToID("_AtmosphereThickness");
        private static readonly int ExposureId = Shader.PropertyToID("_Exposure");

        private readonly DayNightModel _model = new DayNightModel(1, 0.28f);
        private GameSessionManager _session;
        private ISfxService _sfx;
        private float _emitTimer;

        public bool IsNight => _model.IsNight;
        public bool IsBloodMoon
        {
            get
            {
                int interval = _session != null && _session.ActiveMode != null ? _session.ActiveMode.bloodMoonIntervalDays : 3;
                return _model.IsBloodMoon(interval);
            }
        }

        public float CurrentAmbientTemp
        {
            get
            {
                int interval = _session != null && _session.ActiveMode != null ? _session.ActiveMode.bloodMoonIntervalDays : 3;
                return _model.GetAmbientTempCelsius(interval);
            }
        }

        public void Configure(Light sunLight, Material skyboxMaterial, TimeEventChannelSO timeChannel, StringEventChannelSO toastChannel)
        {
            _sunLight = sunLight;
            _skyboxMaterial = skyboxMaterial;
            _timeEventChannel = timeChannel;
            _toastChannel = toastChannel;
        }

        private void Awake()
        {
            _session = FindFirstObjectByType<GameSessionManager>();
            _sfx = FindFirstObjectByType<AudioManager>();
        }

        public void ResetToMode(SurvivalModeConfigSO mode)
        {
            float startNorm = mode != null ? mode.startingNormalizedTime : 0.28f;
            _model.Reset(1, startNorm);
            ApplyLighting();
            PublishTime();
        }

        private void Update()
        {
            if (_session != null && _session.IsPaused) return;

            SurvivalModeConfigSO mode = _session != null ? _session.ActiveMode : null;
            float dayLength = mode != null ? Mathf.Max(30f, mode.dayLengthSeconds) : 240f;
            int interval = mode != null ? mode.bloodMoonIntervalDays : 3;

            _model.Advance(Time.deltaTime, dayLength, interval, out bool enteredNight, out bool enteredBloodMoon);
            ApplyLighting();

            if (enteredBloodMoon)
            {
                _sfx?.PlayUiSfx(SfxKind.BloodMoonHorn, 0.9f);
                _toastChannel?.Raise("BLOOD MOON RISES — Keep fires burning & defend your base!");
            }
            else if (enteredNight)
            {
                _toastChannel?.Raise("Night falls. Stay near light!");
            }

            _emitTimer += Time.deltaTime;
            if (_emitTimer >= 0.25f)
            {
                _emitTimer = 0f;
                PublishTime();
            }
        }

        private void ApplyLighting()
        {
            float angle = (_model.NormalizedTime - 0.25f) * 360f;
            float sunElev = Mathf.Clamp01(Mathf.Sin((_model.NormalizedTime - 0.25f) * Mathf.PI * 2f) * 0.5f + 0.5f);

            if (_sunLight != null)
            {
                _sunLight.transform.rotation = Quaternion.Euler(angle, 145f, 0f);
                RenderSettings.sun = _sunLight;
                if (IsBloodMoon)
                {
                    _sunLight.color = new Color(0.86f, 0.24f, 0.22f);
                    _sunLight.intensity = 0.55f;
                }
                else if (_model.IsNight)
                {
                    _sunLight.color = new Color(0.36f, 0.50f, 0.80f);
                    _sunLight.intensity = 0.26f;
                }
                else
                {
                    Color dawnColor = new Color(1.0f, 0.72f, 0.45f);
                    Color noonColor = new Color(1.0f, 0.96f, 0.88f);
                    _sunLight.color = Color.Lerp(dawnColor, noonColor, sunElev);
                    _sunLight.intensity = Mathf.Lerp(0.85f, 1.45f, sunElev);
                }
            }

            if (_skyboxMaterial != null)
            {
                RenderSettings.skybox = _skyboxMaterial;
                if (IsBloodMoon)
                {
                    _skyboxMaterial.SetColor(SkyTintId, new Color(0.36f, 0.08f, 0.08f));
                    _skyboxMaterial.SetColor(GroundColorId, new Color(0.08f, 0.03f, 0.04f));
                    _skyboxMaterial.SetFloat(AtmosphereId, 1.45f);
                    _skyboxMaterial.SetFloat(ExposureId, 0.72f);
                }
                else if (_model.IsNight)
                {
                    _skyboxMaterial.SetColor(SkyTintId, new Color(0.08f, 0.14f, 0.28f));
                    _skyboxMaterial.SetColor(GroundColorId, new Color(0.03f, 0.04f, 0.08f));
                    _skyboxMaterial.SetFloat(AtmosphereId, 0.75f);
                    _skyboxMaterial.SetFloat(ExposureId, 0.42f);
                }
                else
                {
                    _skyboxMaterial.SetColor(SkyTintId, new Color(0.46f, 0.64f, 0.84f));
                    _skyboxMaterial.SetColor(GroundColorId, new Color(0.24f, 0.22f, 0.19f));
                    _skyboxMaterial.SetFloat(AtmosphereId, Mathf.Lerp(1.35f, 0.85f, sunElev));
                    _skyboxMaterial.SetFloat(ExposureId, Mathf.Lerp(0.95f, 1.25f, sunElev));
                }
            }

            RenderSettings.ambientLight = IsBloodMoon
                ? new Color(0.22f, 0.07f, 0.08f)
                : (_model.IsNight ? new Color(0.09f, 0.12f, 0.19f) : new Color(0.42f, 0.46f, 0.50f));

            RenderSettings.fogColor = IsBloodMoon
                ? new Color(0.22f, 0.05f, 0.07f)
                : (_model.IsNight ? new Color(0.05f, 0.08f, 0.14f) : new Color(0.56f, 0.70f, 0.80f));
        }

        private void PublishTime()
        {
            int interval = _session != null && _session.ActiveMode != null ? _session.ActiveMode.bloodMoonIntervalDays : 3;
            _timeEventChannel?.Raise(_model.ToSnapshot(interval));
        }
    }
}
