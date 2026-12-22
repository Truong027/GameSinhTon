using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Gameplay
{
    public sealed class DayNightController : MonoBehaviour
    {
        [Header("Lighting, Sky & Events")]
        [SerializeField] private Light _sunLight;
        [SerializeField] private Material _skyboxMaterial;
        [SerializeField] private ReflectionProbe _reflectionProbe;
        [SerializeField] private TimeEventChannelSO _timeEventChannel;
        [SerializeField] private StringEventChannelSO _toastChannel;

        private static readonly int SkyTintId = Shader.PropertyToID("_SkyTint");
        private static readonly int GroundColorId = Shader.PropertyToID("_GroundColor");
        private static readonly int AtmosphereId = Shader.PropertyToID("_AtmosphereThickness");
        private static readonly int ExposureId = Shader.PropertyToID("_Exposure");

        private readonly DayNightModel _model = new DayNightModel(1, 0.28f);
        private GameSessionManager _session;
        private WeatherController _weather;
        private FirstPersonController _fps;
        private WorldExplorationManager _exploration;
        private ISfxService _sfx;
        private float _emitTimer;
        private float _lastProbeNormTime = -1f;

        public int CurrentDay => _model.DayCount;
        public float NormalizedTime => _model.NormalizedTime;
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
                float baseTemp = _model.GetAmbientTempCelsius(interval);
                if (_weather != null) baseTemp += _weather.TemperatureOffsetCelsius;
                if (_exploration != null)
                {
                    if (_exploration.CurrentBiome == OpenWorldBiome.Desert && !IsNight) baseTemp += 10f;
                    else if (_exploration.CurrentBiome == OpenWorldBiome.DarkCursedLand) baseTemp -= 5f;
                    else if (_exploration.CurrentBiome == OpenWorldBiome.SacredHeavenLand) baseTemp = Mathf.Max(baseTemp, 22f);
                    else baseTemp += IslandRegionCatalog.GetRegion(_exploration.CurrentRegion).tempOffsetCelsius;
                }
                return baseTemp;
            }
        }

        public void Configure(Light sunLight, Material skyboxMaterial, TimeEventChannelSO timeChannel, StringEventChannelSO toastChannel, ReflectionProbe reflectionProbe = null)
        {
            _sunLight = sunLight;
            _skyboxMaterial = skyboxMaterial;
            _timeEventChannel = timeChannel;
            _toastChannel = toastChannel;
            _reflectionProbe = reflectionProbe;
        }

        private void Awake()
        {
            _session = FindAnyObjectByType<GameSessionManager>();
            _weather = FindAnyObjectByType<WeatherController>();
            _fps = FindAnyObjectByType<FirstPersonController>();
            _exploration = FindAnyObjectByType<WorldExplorationManager>();
            _sfx = FindAnyObjectByType<AudioManager>();
            if (_reflectionProbe == null) _reflectionProbe = FindAnyObjectByType<ReflectionProbe>();
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        }

        public void RestoreTime(int dayCount, float normalizedTime)
        {
            _model.Reset(Mathf.Max(1, dayCount), Mathf.Repeat(normalizedTime, 1f));
            _lastProbeNormTime = -1f;
            ApplyLighting();
            if (_reflectionProbe != null) _reflectionProbe.RenderProbe();
            PublishTime();
        }

        public void ResetToMode(SurvivalModeConfigSO mode)
        {
            float startNorm = mode != null ? mode.startingNormalizedTime : 0.28f;
            _model.Reset(1, startNorm);
            _lastProbeNormTime = -1f;
            ApplyLighting();
            if (_reflectionProbe != null) _reflectionProbe.RenderProbe();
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
            float sunAngle = (_model.NormalizedTime - 0.25f) * 360f;
            float sunElevRaw = Mathf.Sin((_model.NormalizedTime - 0.25f) * Mathf.PI * 2f);
            float dayFactor = IslandTopology.SmoothRange(-0.14f, 0.20f, sunElevRaw);
            float noonFactor = Mathf.Clamp01(sunElevRaw);
            float sunsetFactor = Mathf.Clamp01(1f - Mathf.Abs(sunElevRaw - 0.04f) / 0.26f);
            float bloodMoonFactor = IsBloodMoon ? (1f - dayFactor) : 0f;

            if (_sunLight != null)
            {
                // Track sun during day with elevated morning/afternoon floor (>=22° once past dawn) so terrain never goes flat black
                float rawDayPitch = sunAngle;
                float liftedDayPitch = Mathf.Clamp(rawDayPitch, 22f, 158f);
                float dayPitch = Mathf.Lerp(rawDayPitch, liftedDayPitch, IslandTopology.SmoothRange(0.20f, 0.55f, dayFactor));
                float lightPitch = dayFactor >= 0.35f ? dayPitch : sunAngle + 180f;
                _sunLight.transform.rotation = Quaternion.Euler(lightPitch, 128f, 0f);
                RenderSettings.sun = _sunLight;

                Color dayColor = Color.Lerp(new Color(1.0f, 0.74f, 0.48f), new Color(1.0f, 0.965f, 0.90f), Mathf.Pow(noonFactor, 0.6f));
                Color moonColor = Color.Lerp(new Color(0.46f, 0.62f, 0.94f), new Color(0.92f, 0.24f, 0.22f), bloodMoonFactor);
                _sunLight.color = Color.Lerp(moonColor, dayColor, dayFactor);

                float dayIntensity = Mathf.Lerp(1.85f, 3.10f, Mathf.Pow(noonFactor, 0.55f));
                float nightIntensity = Mathf.Lerp(0.24f, 0.58f, bloodMoonFactor);
                float horizonDip = Mathf.SmoothStep(0f, 1f, Mathf.Abs(dayFactor - 0.35f) * 2.8f);
                float weatherDim = _weather != null ? _weather.LightDimMultiplier : 1f;
                _sunLight.intensity = Mathf.Lerp(nightIntensity, dayIntensity, dayFactor) * Mathf.Lerp(0.55f, 1f, horizonDip) * weatherDim;
            }

            if (_skyboxMaterial != null)
            {
                RenderSettings.skybox = _skyboxMaterial;
                Color daySky = Color.Lerp(new Color(0.84f, 0.62f, 0.48f), new Color(0.48f, 0.70f, 0.94f), noonFactor);
                Color nightSky = Color.Lerp(new Color(0.06f, 0.11f, 0.22f), new Color(0.38f, 0.08f, 0.08f), bloodMoonFactor);
                Color skyTint = Color.Lerp(nightSky, daySky, dayFactor);

                Color dayGround = Color.Lerp(new Color(0.32f, 0.27f, 0.22f), new Color(0.36f, 0.34f, 0.29f), noonFactor);
                Color nightGround = Color.Lerp(new Color(0.025f, 0.035f, 0.068f), new Color(0.08f, 0.028f, 0.035f), bloodMoonFactor);

                _skyboxMaterial.SetColor(SkyTintId, skyTint);
                _skyboxMaterial.SetColor(GroundColorId, Color.Lerp(nightGround, dayGround, dayFactor));
                _skyboxMaterial.SetFloat(AtmosphereId, Mathf.Lerp(0.82f, 1.50f, sunsetFactor * 0.75f + bloodMoonFactor * 0.65f));
                _skyboxMaterial.SetFloat(ExposureId, Mathf.Lerp(Mathf.Lerp(0.36f, 0.70f, bloodMoonFactor), Mathf.Lerp(1.05f, 1.32f, noonFactor), dayFactor));
            }

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            Color skyAmbDay = Color.Lerp(new Color(0.76f, 0.68f, 0.64f), new Color(0.68f, 0.80f, 0.96f), noonFactor);
            Color skyAmbNight = Color.Lerp(new Color(0.085f, 0.135f, 0.24f), new Color(0.24f, 0.06f, 0.07f), bloodMoonFactor);
            RenderSettings.ambientSkyColor = Color.Lerp(skyAmbNight, skyAmbDay, dayFactor);

            Color eqAmbDay = Color.Lerp(new Color(0.72f, 0.58f, 0.48f), new Color(0.62f, 0.67f, 0.65f), noonFactor);
            Color eqAmbNight = Color.Lerp(new Color(0.055f, 0.085f, 0.15f), new Color(0.18f, 0.045f, 0.055f), bloodMoonFactor);
            RenderSettings.ambientEquatorColor = Color.Lerp(eqAmbNight, eqAmbDay, dayFactor);

            Color grdAmbDay = Color.Lerp(new Color(0.38f, 0.34f, 0.28f), new Color(0.45f, 0.43f, 0.37f), noonFactor);
            Color grdAmbNight = Color.Lerp(new Color(0.035f, 0.045f, 0.075f), new Color(0.08f, 0.025f, 0.03f), bloodMoonFactor);
            RenderSettings.ambientGroundColor = Color.Lerp(grdAmbNight, grdAmbDay, dayFactor);

            OpenWorldBiome curBio = _exploration != null ? _exploration.CurrentBiome : OpenWorldBiome.BeachMeadow;
            Color dayFog = Color.Lerp(new Color(0.84f, 0.68f, 0.54f), new Color(0.68f, 0.78f, 0.86f), noonFactor);
            Color nightFog = Color.Lerp(new Color(0.035f, 0.055f, 0.095f), new Color(0.22f, 0.045f, 0.065f), bloodMoonFactor);
            Color surfaceFogColor = Color.Lerp(nightFog, dayFog, dayFactor);
            float weatherFog = _weather != null ? _weather.FogDensityBonus : 0f;
            float surfaceFogDensity = Mathf.Lerp(Mathf.Lerp(0.0082f, 0.0110f, bloodMoonFactor), Mathf.Lerp(0.0052f, 0.0032f, noonFactor), dayFactor) + weatherFog;

            if (curBio == OpenWorldBiome.DarkCursedLand)
            {
                surfaceFogColor = Color.Lerp(surfaceFogColor, new Color(0.11f, 0.06f, 0.16f), 0.78f);
                surfaceFogDensity += 0.0055f;
            }
            else if (curBio == OpenWorldBiome.Swamp)
            {
                surfaceFogColor = Color.Lerp(surfaceFogColor, new Color(0.32f, 0.42f, 0.34f), 0.55f);
                surfaceFogDensity += 0.0028f;
            }
            else if (curBio == OpenWorldBiome.SacredHeavenLand)
            {
                surfaceFogColor = Color.Lerp(surfaceFogColor, new Color(0.94f, 0.90f, 0.76f), dayFactor * 0.55f);
                surfaceFogDensity *= 0.65f;
            }
            else if (curBio == OpenWorldBiome.Desert && dayFactor > 0.25f)
            {
                surfaceFogColor = Color.Lerp(surfaceFogColor, new Color(0.88f, 0.78f, 0.56f), 0.45f);
                surfaceFogDensity += 0.0014f;
            }

            if (_fps != null && _fps.IsCameraUnderwater)
            {
                RenderSettings.fogColor = new Color(0.04f, 0.24f, 0.28f);
                RenderSettings.fogDensity = 0.065f;
            }
            else
            {
                RenderSettings.fogColor = surfaceFogColor;
                RenderSettings.fogDensity = surfaceFogDensity;
            }

            if (_reflectionProbe != null && Mathf.Abs(_model.NormalizedTime - _lastProbeNormTime) >= 0.06f)
            {
                _lastProbeNormTime = _model.NormalizedTime;
                _reflectionProbe.RenderProbe();
            }
        }

        private void PublishTime()
        {
            int interval = _session != null && _session.ActiveMode != null ? _session.ActiveMode.bloodMoonIntervalDays : 3;
            _timeEventChannel?.Raise(_model.ToSnapshot(interval));
        }
    }
}
