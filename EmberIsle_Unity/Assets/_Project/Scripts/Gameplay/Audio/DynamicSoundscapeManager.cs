using System.Collections.Generic;
using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Gameplay
{
    /// <summary>
    /// v35b Dynamic Soundscape, Cave Acoustics &amp; Adaptive Music Controller (0 B/frame steady GC):
    /// - Crossfades 8 seamless 44.1 kHz ambient loops across Biomes, Weather, and underground depth.
    /// - Smoothly engages AudioLowPassFilter (22000 Hz -&gt; 720 Hz) on outdoor beds and drives
    ///   AudioManager.SetCaveReverbFactor() inside caves/shelters.
    /// - Schedules spatialized 3D water drips echoing inside caves.
    /// - Dual-deck A/B crossfades 4 studio multi-instrument adaptive music tracks (SoundscapeConfigSO).
    /// </summary>
    public sealed class DynamicSoundscapeManager : MonoBehaviour
    {
        [SerializeField] private SoundscapeConfigSO _config;

        private AudioManager _audioManager;
        private DayNightController _dayNight;
        private WeatherController _weather;
        private WorldChunkManager _chunkManager;
        private TorchLightFlicker _torch;
        private Transform _player;

        private AudioSource[] _ambientSources;
        private AudioLowPassFilter[] _ambientLowPass;
        private float[] _ambientCurrentWeights;
        private float[] _ambientTargetWeights;

        private AudioSource _musicDeckA;
        private AudioSource _musicDeckB;
        private bool _usingDeckA = true;
        private float _musicBlend = 1f; // 1 = active deck full, 0 = swapping
        private float _dripTimer = 3.5f;
        private float _biomeSampleTimer;
        private float _masterVol = 1.0f;
        private float _musicVol = 0.65f;
        private float _ambienceVol = 0.80f;

        public AdaptiveMusicState CurrentMusicState { get; private set; } = AdaptiveMusicState.DayExploration;
        public OpenWorldBiome CurrentActiveBiome { get; private set; } = OpenWorldBiome.TropicalCoast;
        public float CaveAcousticsFactor { get; private set; }
        public float CurrentOutdoorLowPassHz { get; private set; } = 22000f;
        public bool IsPlayingMusic => (_musicDeckA != null && _musicDeckA.isPlaying) || (_musicDeckB != null && _musicDeckB.isPlaying);
        public int AmbienceLoopCount => _ambientSources != null ? _ambientSources.Length : 0;
        public float ActiveMusicVolume => _musicDeckA != null && _usingDeckA ? _musicDeckA.volume : (_musicDeckB != null ? _musicDeckB.volume : 0f);

        public void Configure(SoundscapeConfigSO config)
        {
            _config = config;
        }

        public void ApplyAudioVolumes(float master, float music, float ambience)
        {
            _masterVol = Mathf.Clamp01(master);
            _musicVol = Mathf.Clamp01(music);
            _ambienceVol = Mathf.Clamp01(ambience);
        }

        public void ForceEvaluateNowForTest()
        {
            CacheReferences();
            EvaluateTargetsAndAcoustics(dt: 1.0f, snapImmediate: true);
        }

        private void Awake()
        {
            CacheReferences();
            BuildAmbientDecks();
            BuildMusicDecks();
            StartMusicState(AdaptiveMusicState.DayExploration, immediate: true);
        }

        private void CacheReferences()
        {
            if (_audioManager == null) _audioManager = FindAnyObjectByType<AudioManager>();
            if (_dayNight == null) _dayNight = FindAnyObjectByType<DayNightController>();
            if (_weather == null) _weather = FindAnyObjectByType<WeatherController>();
            if (_chunkManager == null) _chunkManager = FindAnyObjectByType<WorldChunkManager>();
            if (_torch == null) _torch = FindAnyObjectByType<TorchLightFlicker>();
            if (_player == null)
            {
                var p = FindAnyObjectByType<PlayerSurvivalController>();
                if (p != null) _player = p.transform;
            }
        }

        private void BuildAmbientDecks()
        {
            Dictionary<AmbientLoopKind, AudioClip> loops = ProceduralAudioBank.BuildAmbientLoops();
            int count = System.Enum.GetValues(typeof(AmbientLoopKind)).Length;
            _ambientSources = new AudioSource[count];
            _ambientLowPass = new AudioLowPassFilter[count];
            _ambientCurrentWeights = new float[count];
            _ambientTargetWeights = new float[count];

            var root = new GameObject("AmbientBeds");
            root.transform.SetParent(transform, false);
            for (int i = 0; i < count; i++)
            {
                var kind = (AmbientLoopKind)i;
                var go = new GameObject($"Bed_{kind}");
                go.transform.SetParent(root.transform, false);
                AudioSource src = go.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.loop = true;
                src.spatialBlend = 0f;
                src.volume = 0f;
                if (loops.TryGetValue(kind, out AudioClip clip) && clip != null)
                {
                    src.clip = clip;
                    src.Play();
                }
                _ambientSources[i] = src;

                // Outdoor beds receive low-pass muffling when the player enters a cave or shelter
                if (kind != AmbientLoopKind.CaveDeepRumble)
                {
                    AudioLowPassFilter lpf = go.AddComponent<AudioLowPassFilter>();
                    lpf.cutoffFrequency = 22000f;
                    lpf.lowpassResonanceQ = 1.0f;
                    _ambientLowPass[i] = lpf;
                }
            }
        }

        private void BuildMusicDecks()
        {
            var mRoot = new GameObject("AdaptiveMusicDecks");
            mRoot.transform.SetParent(transform, false);

            var goA = new GameObject("MusicDeck_A");
            goA.transform.SetParent(mRoot.transform, false);
            _musicDeckA = goA.AddComponent<AudioSource>();
            _musicDeckA.playOnAwake = false;
            _musicDeckA.loop = true;
            _musicDeckA.spatialBlend = 0f;
            _musicDeckA.volume = 0f;

            var goB = new GameObject("MusicDeck_B");
            goB.transform.SetParent(mRoot.transform, false);
            _musicDeckB = goB.AddComponent<AudioSource>();
            _musicDeckB.playOnAwake = false;
            _musicDeckB.loop = true;
            _musicDeckB.spatialBlend = 0f;
            _musicDeckB.volume = 0f;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f) return;
            EvaluateTargetsAndAcoustics(dt, snapImmediate: false);
        }

        private void EvaluateTargetsAndAcoustics(float dt, bool snapImmediate)
        {
            float caveThreshold = _config != null ? _config.caveDepthThresholdY : -2.5f;
            float rumbleStart = _config != null ? _config.deepCaveRumbleStartY : -22f;
            float rumbleFull = _config != null ? _config.deepCaveRumbleFullY : -105f;
            float caveCutoff = _config != null ? _config.caveOutdoorLowPassHz : 720f;
            float outdoorCutoff = _config != null ? _config.outdoorLowPassHz : 22000f;
            float xfadeSpeed = _config != null ? _config.ambienceCrossfadeSpeed : 1.4f;

            Vector3 worldPos = _player != null
                ? (_chunkManager != null ? _chunkManager.ToWorldPosition(_player.position) : _player.position)
                : Vector3.zero;

            bool sheltered = _torch != null && _torch.IsSheltered;
            bool inCave = worldPos.y < caveThreshold || sheltered;
            float depthCave = worldPos.y < caveThreshold
                ? Mathf.Clamp01((caveThreshold - worldPos.y) / 14f)
                : 0f;
            float targetCaveFactor = inCave ? Mathf.Max(sheltered ? 0.72f : 0f, depthCave > 0f ? Mathf.Lerp(0.75f, 1.0f, depthCave) : 0.72f) : 0f;

            CaveAcousticsFactor = snapImmediate
                ? targetCaveFactor
                : Mathf.MoveTowards(CaveAcousticsFactor, targetCaveFactor, dt * 1.8f);
            CurrentOutdoorLowPassHz = Mathf.Lerp(outdoorCutoff, caveCutoff, CaveAcousticsFactor);
            _audioManager?.SetCaveReverbFactor(CaveAcousticsFactor);

            // Sample biome periodically (0 GC)
            _biomeSampleTimer -= dt;
            if (_biomeSampleTimer <= 0f || snapImmediate)
            {
                _biomeSampleTimer = 0.35f;
                int seed = _chunkManager != null ? _chunkManager.WorldSeed : WorldTerrainConfig.CanonicalSeed;
                CurrentActiveBiome = BiomeFieldSampler.Sample(worldPos.x, worldPos.z, seed).biome;
            }

            // Compute target ambience bed weights
            if (_ambientTargetWeights != null)
            {
                for (int i = 0; i < _ambientTargetWeights.Length; i++) _ambientTargetWeights[i] = 0f;
                switch (CurrentActiveBiome)
                {
                    case OpenWorldBiome.Ocean:
                    case OpenWorldBiome.TropicalCoast:
                    case OpenWorldBiome.BeachMeadow:
                        _ambientTargetWeights[(int)AmbientLoopKind.OceanSurf] = 0.75f;
                        _ambientTargetWeights[(int)AmbientLoopKind.ForestWindBirds] = 0.25f;
                        break;
                    case OpenWorldBiome.DenseForest:
                        _ambientTargetWeights[(int)AmbientLoopKind.ForestWindBirds] = 0.85f;
                        break;
                    case OpenWorldBiome.Swamp:
                        _ambientTargetWeights[(int)AmbientLoopKind.SwampInsects] = 0.88f;
                        break;
                    case OpenWorldBiome.Desert:
                    case OpenWorldBiome.HighlandPeaks:
                    case OpenWorldBiome.AshenCaldera:
                        _ambientTargetWeights[(int)AmbientLoopKind.DesertWind] = 0.82f;
                        break;
                    case OpenWorldBiome.DarkCursedLand:
                        _ambientTargetWeights[(int)AmbientLoopKind.DarkCursedDrone] = 0.90f;
                        break;
                    case OpenWorldBiome.SacredHeavenLand:
                        _ambientTargetWeights[(int)AmbientLoopKind.SacredHeavenChimes] = 0.85f;
                        break;
                    default:
                        _ambientTargetWeights[(int)AmbientLoopKind.ForestWindBirds] = 0.55f;
                        _ambientTargetWeights[(int)AmbientLoopKind.OceanSurf] = 0.35f;
                        break;
                }

                float rain = _weather != null ? _weather.RainIntensity : 0f;
                _ambientTargetWeights[(int)AmbientLoopKind.RainStorm] = Mathf.Clamp01(rain * 0.95f);

                float deepRumble = Mathf.InverseLerp(rumbleStart, rumbleFull, worldPos.y);
                _ambientTargetWeights[(int)AmbientLoopKind.CaveDeepRumble] = Mathf.Clamp01(Mathf.Max(deepRumble, CaveAcousticsFactor * 0.28f));

                float ambBus = _masterVol * _ambienceVol * (_config != null ? _config.ambienceBaseVolume : 0.70f);
                for (int i = 0; i < _ambientSources.Length; i++)
                {
                    float next = snapImmediate
                        ? _ambientTargetWeights[i]
                        : Mathf.MoveTowards(_ambientCurrentWeights[i], _ambientTargetWeights[i], dt * xfadeSpeed);
                    _ambientCurrentWeights[i] = next;

                    // Attenuate outdoor beds slightly deeper in caves while keeping low-pass muffling audible
                    float caveAtten = (i == (int)AmbientLoopKind.CaveDeepRumble) ? 1f : Mathf.Lerp(1f, 0.38f, CaveAcousticsFactor);
                    if (_ambientSources[i] != null)
                    {
                        _ambientSources[i].volume = Mathf.Clamp01(next * caveAtten * ambBus);
                    }
                    if (_ambientLowPass[i] != null)
                    {
                        _ambientLowPass[i].cutoffFrequency = CurrentOutdoorLowPassHz;
                    }
                }
            }

            // Spatialized echoing water drips inside caves
            if (CaveAcousticsFactor > 0.55f && _audioManager != null && _player != null)
            {
                _dripTimer -= dt;
                if (_dripTimer <= 0f)
                {
                    Vector2 range = _config != null ? _config.caveDripIntervalSeconds : new Vector2(2.6f, 7.2f);
                    _dripTimer = Random.Range(range.x, range.y);
                    float ang = Random.Range(0f, Mathf.PI * 2f);
                    float dist = Random.Range(3.5f, 11.0f);
                    Vector3 dripPos = _player.position + new Vector3(Mathf.Cos(ang) * dist, Random.Range(1.2f, 4.2f), Mathf.Sin(ang) * dist);
                    _audioManager.PlaySfx(SfxKind.CaveDrip, dripPos, _config != null ? _config.caveDripVolume : 0.36f);
                }
            }

            // Adaptive music state selection & dual-deck crossfade
            AdaptiveMusicState desired = ResolveMusicState(worldPos.y);
            if (desired != CurrentMusicState)
            {
                StartMusicState(desired, immediate: snapImmediate);
            }
            UpdateMusicCrossfade(dt, snapImmediate);
        }

        private AdaptiveMusicState ResolveMusicState(float worldY)
        {
            if (_dayNight != null && _dayNight.IsBloodMoon) return AdaptiveMusicState.BloodMoonCombat;
            float caveThreshold = _config != null ? _config.caveDepthThresholdY : -2.5f;
            if (worldY < caveThreshold || CaveAcousticsFactor > 0.65f) return AdaptiveMusicState.CaveDepths;
            if (_dayNight != null && _dayNight.IsNight) return AdaptiveMusicState.NightMystery;
            return AdaptiveMusicState.DayExploration;
        }

        private void StartMusicState(AdaptiveMusicState state, bool immediate)
        {
            CurrentMusicState = state;
            if (_musicDeckA == null || _musicDeckB == null) return;
            AudioClip clip = _config != null ? _config.GetMusicClip(state) : null;
            if (clip == null) return;

            if (immediate)
            {
                AudioSource active = _usingDeckA ? _musicDeckA : _musicDeckB;
                AudioSource idle = _usingDeckA ? _musicDeckB : _musicDeckA;
                active.clip = clip;
                active.Play();
                idle.Stop();
                _musicBlend = 1f;
                return;
            }

            _usingDeckA = !_usingDeckA;
            AudioSource incoming = _usingDeckA ? _musicDeckA : _musicDeckB;
            incoming.clip = clip;
            incoming.volume = 0f;
            incoming.Play();
            _musicBlend = 0f;
        }

        private void UpdateMusicCrossfade(float dt, bool snapImmediate)
        {
            if (_musicDeckA == null || _musicDeckB == null) return;
            float xfadeSec = _config != null ? Mathf.Max(0.25f, _config.musicCrossfadeSeconds) : 2.8f;
            _musicBlend = snapImmediate ? 1f : Mathf.MoveTowards(_musicBlend, 1f, dt / xfadeSec);

            float targetVol = _masterVol * _musicVol * (_config != null ? _config.musicBaseVolume : 0.65f);
            float inGain = Mathf.Sin(_musicBlend * Mathf.PI * 0.5f) * targetVol;
            float outGain = Mathf.Cos(_musicBlend * Mathf.PI * 0.5f) * targetVol;

            AudioSource active = _usingDeckA ? _musicDeckA : _musicDeckB;
            AudioSource fading = _usingDeckA ? _musicDeckB : _musicDeckA;
            active.volume = inGain;
            fading.volume = outGain;
            if (_musicBlend >= 0.999f && fading.isPlaying)
            {
                fading.Stop();
            }
        }
    }
}
