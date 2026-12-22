using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Gameplay
{
    public sealed class WeatherController : MonoBehaviour
    {
        [Header("Particle Systems & Events")]
        [SerializeField] private ParticleSystem _rainParticles;
        [SerializeField] private ParticleSystem _ashParticles;
        [SerializeField] private StringEventChannelSO _toastChannel;
        [SerializeField] private float _weatherCycleSeconds = 115f;

        private GameSessionManager _session;
        private DayNightController _dayNight;
        private WorldExplorationManager _exploration;
        private PlayerSurvivalController _player;
        private ISfxService _sfx;

        private float _cycleTimer;
        private float _rainSoundTimer;
        private WeatherState _scheduledWeather = WeatherState.Clear;

        public WeatherState CurrentWeather { get; private set; } = WeatherState.Clear;
        public float RainIntensity { get; private set; }
        public float MistIntensity { get; private set; }
        public float AshIntensity { get; private set; }
        public bool IsRaining => RainIntensity > 0.35f;

        public float TemperatureOffsetCelsius
        {
            get
            {
                return CurrentWeather switch
                {
                    WeatherState.CoastalMist => -2f,
                    WeatherState.Rainstorm => -6f,
                    WeatherState.Ashfall => 2f,
                    _ => 0f
                };
            }
        }

        public float FogDensityBonus => MistIntensity * 0.0042f + RainIntensity * 0.0034f + AshIntensity * 0.0032f;
        public float LightDimMultiplier => 1f - RainIntensity * 0.38f - MistIntensity * 0.16f;

        public void Configure(ParticleSystem rainPs, ParticleSystem ashPs, StringEventChannelSO toastChannel)
        {
            _rainParticles = rainPs;
            _ashParticles = ashPs;
            _toastChannel = toastChannel;
        }

        private void Awake()
        {
            _session = FindAnyObjectByType<GameSessionManager>();
            _dayNight = FindAnyObjectByType<DayNightController>();
            _exploration = FindAnyObjectByType<WorldExplorationManager>();
            _player = FindAnyObjectByType<PlayerSurvivalController>();
            _sfx = FindAnyObjectByType<AudioManager>();
        }

        public void SetWeatherImmediate(WeatherState state)
        {
            _scheduledWeather = state;
            CurrentWeather = state;
            RainIntensity = state == WeatherState.Rainstorm ? 1f : 0f;
            MistIntensity = state == WeatherState.CoastalMist ? 1f : 0f;
            AshIntensity = state == WeatherState.Ashfall ? 1f : 0f;
            ApplyParticleState();
        }

        private void Update()
        {
            if (_player != null)
            {
                Vector3 p = _player.transform.position;
                Vector3 canopyPos = new Vector3(p.x, p.y + 14f, p.z);
                if (_rainParticles != null) _rainParticles.transform.position = canopyPos;
                if (_ashParticles != null) _ashParticles.transform.position = canopyPos - Vector3.up * 6f;
            }

            if (_session != null && _session.IsPaused) return;

            float dt = Time.deltaTime;
            bool cozy = _session != null && _session.ActiveMode != null && _session.ActiveMode.modeType == GameModeType.CozySandbox;

            _cycleTimer += dt;
            if (_cycleTimer >= _weatherCycleSeconds)
            {
                _cycleTimer = 0f;
                AdvanceScheduledWeather(cozy);
            }

            bool inCalderaOrCursed = _exploration != null && (_exploration.CurrentRegion == RegionId.AshenCaldera || _exploration.CurrentBiome == OpenWorldBiome.DarkCursedLand);
            bool inSacred = _exploration != null && _exploration.CurrentBiome == OpenWorldBiome.SacredHeavenLand;
            bool inSwamp = _exploration != null && _exploration.CurrentBiome == OpenWorldBiome.Swamp;
            bool bloodMoon = _dayNight != null && _dayNight.IsBloodMoon;
            WeatherState desired = inSacred ? WeatherState.Clear
                                 : ((inCalderaOrCursed || bloodMoon) ? WeatherState.Ashfall
                                 : (inSwamp && _scheduledWeather == WeatherState.Clear ? WeatherState.CoastalMist : _scheduledWeather));
            if (cozy && desired == WeatherState.Rainstorm) desired = WeatherState.CoastalMist;

            if (desired != CurrentWeather)
            {
                CurrentWeather = desired;
                if (desired == WeatherState.Rainstorm)
                {
                    _toastChannel?.Raise("Coastal Rainstorm moving in (-6°C). Seek shelter or fire!");
                }
                else if (desired == WeatherState.CoastalMist)
                {
                    _toastChannel?.Raise("Sea mist drifts across the cove...");
                }
            }

            RainIntensity = Mathf.MoveTowards(RainIntensity, CurrentWeather == WeatherState.Rainstorm ? 1f : 0f, dt * 0.25f);
            MistIntensity = Mathf.MoveTowards(MistIntensity, CurrentWeather == WeatherState.CoastalMist ? 1f : 0f, dt * 0.22f);
            AshIntensity = Mathf.MoveTowards(AshIntensity, CurrentWeather == WeatherState.Ashfall ? 1f : 0f, dt * 0.30f);

            ApplyParticleState();

            if (IsRaining && _player != null)
            {
                _rainSoundTimer += dt;
                if (_rainSoundTimer >= 0.42f)
                {
                    _rainSoundTimer = 0f;
                    _sfx?.PlaySfx(SfxKind.RainAmbient, _player.transform.position, 0.24f * RainIntensity);
                }
            }
            else if ((MistIntensity > 0.35f || AshIntensity > 0.35f) && _player != null)
            {
                _rainSoundTimer += dt;
                if (_rainSoundTimer >= 0.85f)
                {
                    _rainSoundTimer = 0f;
                    float windStr = Mathf.Max(MistIntensity, AshIntensity);
                    _sfx?.PlaySfx(SfxKind.WindAmbient, _player.transform.position, 0.16f * windStr);
                }
            }
        }

        private void AdvanceScheduledWeather(bool cozy)
        {
            _scheduledWeather = _scheduledWeather switch
            {
                WeatherState.Clear => WeatherState.CoastalMist,
                WeatherState.CoastalMist => cozy ? WeatherState.Clear : WeatherState.Rainstorm,
                WeatherState.Rainstorm => WeatherState.Clear,
                _ => WeatherState.Clear
            };
        }

        private void ApplyParticleState()
        {
            if (_rainParticles != null)
            {
                var em = _rainParticles.emission;
                em.rateOverTime = RainIntensity * 420f;
                if (RainIntensity > 0.02f && !_rainParticles.isPlaying) _rainParticles.Play();
                else if (RainIntensity <= 0.02f && _rainParticles.isPlaying) _rainParticles.Stop();
            }

            if (_ashParticles != null)
            {
                var em = _ashParticles.emission;
                em.rateOverTime = AshIntensity * 95f;
                if (AshIntensity > 0.02f && !_ashParticles.isPlaying) _ashParticles.Play();
                else if (AshIntensity <= 0.02f && _ashParticles.isPlaying) _ashParticles.Stop();
            }
        }
    }
}
