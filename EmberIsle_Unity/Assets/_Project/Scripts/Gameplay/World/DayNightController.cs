using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Gameplay
{
    public sealed class DayNightController : MonoBehaviour
    {
        [Header("Lighting & Events")]
        [SerializeField] private Light _sunLight;
        [SerializeField] private TimeEventChannelSO _timeEventChannel;
        [SerializeField] private StringEventChannelSO _toastChannel;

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

        public void Configure(Light sunLight, TimeEventChannelSO timeChannel, StringEventChannelSO toastChannel)
        {
            _sunLight = sunLight;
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
            if (_sunLight != null)
            {
                _sunLight.transform.rotation = Quaternion.Euler(angle, 145f, 0f);
                if (IsBloodMoon)
                {
                    _sunLight.color = new Color(0.85f, 0.22f, 0.22f);
                    _sunLight.intensity = 0.55f;
                }
                else if (_model.IsNight)
                {
                    _sunLight.color = new Color(0.35f, 0.48f, 0.78f);
                    _sunLight.intensity = 0.25f;
                }
                else
                {
                    _sunLight.color = new Color(1.0f, 0.94f, 0.80f);
                    _sunLight.intensity = 1.25f;
                }
            }

            RenderSettings.ambientLight = IsBloodMoon
                ? new Color(0.24f, 0.08f, 0.09f)
                : (_model.IsNight ? new Color(0.11f, 0.14f, 0.22f) : new Color(0.45f, 0.48f, 0.52f));

            RenderSettings.fogColor = IsBloodMoon
                ? new Color(0.22f, 0.05f, 0.07f)
                : (_model.IsNight ? new Color(0.06f, 0.09f, 0.15f) : new Color(0.58f, 0.74f, 0.82f));
        }

        private void PublishTime()
        {
            int interval = _session != null && _session.ActiveMode != null ? _session.ActiveMode.bloodMoonIntervalDays : 3;
            _timeEventChannel?.Raise(_model.ToSnapshot(interval));
        }
    }
}
