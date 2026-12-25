using System.Collections.Generic;
using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Gameplay
{
    /// <summary>
    /// v35b AAA Pooled Audio Manager:
    /// - 32-voice ComponentPool&lt;AudioSource&gt; with custom 3D rolloff (2..34m) &amp; AudioReverbFilter
    /// - Per-SfxKind cooldown anti-spam + priority-based voice stealing (zero GC)
    /// - Round-Robin 3-4 variant playback for natural non-repetitive foley
    /// - 5 independent volume buses (Master / Music / SFX / Ambience / UI)
    /// - Dynamic Cave Reverb level smoothly controlled by DynamicSoundscapeManager
    /// </summary>
    public sealed class AudioManager : MonoBehaviour, ISfxService
    {
        public const int MaxVoices = 32;

        [SerializeField] private GameFeelConfigSO _feelConfig;

        private struct ActiveVoice
        {
            public AudioSource source;
            public AudioReverbFilter reverb;
            public float releaseAt;
            public int priority;
            public bool isUi;
        }

        private Dictionary<SfxKind, AudioClip[]> _variantClips;
        private ComponentPool<AudioSource> _pool;
        private readonly List<ActiveVoice> _activeVoices = new List<ActiveVoice>(MaxVoices);
        private readonly Dictionary<AudioSource, AudioReverbFilter> _reverbCache = new Dictionary<AudioSource, AudioReverbFilter>(MaxVoices);
        private readonly float[] _lastPlayedAt = new float[64];
        private readonly int[] _roundRobinIdx = new int[64];
        private AudioSource _template;
        private AnimationCurve _customRolloff;

        public float MasterVolume { get; private set; } = 1.00f;
        public float MusicVolume { get; private set; } = 0.65f;
        public float SfxVolume { get; private set; } = 0.90f;
        public float AmbienceVolume { get; private set; } = 0.80f;
        public float UiVolume { get; private set; } = 0.85f;
        public float CaveReverbFactor { get; private set; }
        public int ActiveVoiceCount => _activeVoices.Count;
        public int PoolCapacity => MaxVoices;
        public int CooldownRejectedCount { get; private set; }

        private void Awake()
        {
            _variantClips = ProceduralAudioBank.BuildAllVariantClips();
            _customRolloff = new AnimationCurve(
                new Keyframe(0f, 1.0f),
                new Keyframe(0.10f, 0.88f),
                new Keyframe(0.32f, 0.45f),
                new Keyframe(0.65f, 0.16f),
                new Keyframe(1.0f, 0.0f));

            var templateGo = new GameObject("PooledAudioVoice");
            templateGo.transform.SetParent(transform, false);
            _template = templateGo.AddComponent<AudioSource>();
            _template.playOnAwake = false;
            _template.spatialBlend = 0.85f;
            _template.minDistance = 2f;
            _template.maxDistance = 34f;
            _template.rolloffMode = AudioRolloffMode.Custom;
            _template.SetCustomCurve(AudioSourceCurveType.CustomRolloff, _customRolloff);

            AudioReverbFilter reverb = templateGo.AddComponent<AudioReverbFilter>();
            reverb.reverbPreset = AudioReverbPreset.Cave;
            reverb.enabled = false;
            templateGo.SetActive(false);

            _pool = new ComponentPool<AudioSource>(_template, transform, MaxVoices);
            for (int i = 0; i < _lastPlayedAt.Length; i++) _lastPlayedAt[i] = -999f;
        }

        public void Configure(GameFeelConfigSO feelConfig)
        {
            _feelConfig = feelConfig;
        }

        public void ApplyAudioVolumes(float master, float music, float sfx, float ambience, float ui)
        {
            MasterVolume = Mathf.Clamp01(master);
            MusicVolume = Mathf.Clamp01(music);
            SfxVolume = Mathf.Clamp01(sfx);
            AmbienceVolume = Mathf.Clamp01(ambience);
            UiVolume = Mathf.Clamp01(ui);
        }

        public void SetCaveReverbFactor(float factor)
        {
            CaveReverbFactor = Mathf.Clamp01(factor);
        }

        public int VariantCountFor(SfxKind kind)
        {
            if (_variantClips == null || !_variantClips.TryGetValue(kind, out AudioClip[] arr) || arr == null) return 0;
            return arr.Length;
        }

        private void Update()
        {
            float now = Time.unscaledTime;
            for (int i = _activeVoices.Count - 1; i >= 0; i--)
            {
                if (now >= _activeVoices[i].releaseAt)
                {
                    AudioSource src = _activeVoices[i].source;
                    if (src != null)
                    {
                        src.Stop();
                        _pool.Return(src);
                    }
                    _activeVoices.RemoveAt(i);
                }
            }
        }

        public void PlaySfx(SfxKind kind, Vector3 worldPos, float volume = 0.85f)
        {
            PlayInternal(kind, worldPos, volume, 0.88f, isUi: false);
        }

        public void PlayUiSfx(SfxKind kind, float volume = 0.7f)
        {
            PlayInternal(kind, Vector3.zero, volume, 0f, isUi: true);
        }

        private static float GetCooldownFor(SfxKind kind)
        {
            switch (kind)
            {
                case SfxKind.Footstep:
                case SfxKind.FootstepSand:
                case SfxKind.FootstepDirt:
                case SfxKind.FootstepGrass:
                case SfxKind.FootstepRock:
                case SfxKind.FootstepWood:
                case SfxKind.FootstepWater:
                    return 0.14f;
                case SfxKind.ShovelDigSoil:
                case SfxKind.ShovelDigSand:
                case SfxKind.PickaxeHitStone:
                case SfxKind.PickaxeHitMetalOre:
                case SfxKind.WoodChop:
                case SfxKind.RockHit:
                    return 0.09f;
                case SfxKind.CaveDrip:
                    return 0.45f;
                case SfxKind.PickupPop:
                case SfxKind.UiClick:
                    return 0.05f;
                case SfxKind.BloodMoonHorn:
                case SfxKind.RegionDiscover:
                    return 1.2f;
                default:
                    return 0.06f;
            }
        }

        private static int GetPriorityFor(SfxKind kind, bool isUi)
        {
            if (kind == SfxKind.BloodMoonHorn || kind == SfxKind.PlayerHurt || kind == SfxKind.RegionDiscover) return 100;
            if (isUi || kind == SfxKind.PickaxeBreakCrystal || kind == SfxKind.RockShatter) return 80;
            if (kind == SfxKind.PickaxeHitMetalOre || kind == SfxKind.PickaxeHitStone || kind == SfxKind.ShovelDigSoil || kind == SfxKind.ShovelDigSand || kind == SfxKind.WoodChop) return 65;
            if (kind == SfxKind.CaveDrip || kind == SfxKind.ToolSwing) return 30;
            return 50;
        }

        private void PlayInternal(SfxKind kind, Vector3 worldPos, float volume, float spatialBlend, bool isUi)
        {
            if (_variantClips == null || !_variantClips.TryGetValue(kind, out AudioClip[] variants) || variants == null || variants.Length == 0)
            {
                return;
            }

            int idxKey = Mathf.Clamp((int)kind, 0, _lastPlayedAt.Length - 1);
            float now = Time.unscaledTime;
            float cooldown = GetCooldownFor(kind);
            if (now - _lastPlayedAt[idxKey] < cooldown)
            {
                CooldownRejectedCount++;
                return;
            }
            _lastPlayedAt[idxKey] = now;

            int rr = _roundRobinIdx[idxKey] % variants.Length;
            _roundRobinIdx[idxKey] = (rr + 1) % variants.Length;
            AudioClip clip = variants[rr];
            if (clip == null) return;

            int priority = GetPriorityFor(kind, isUi);
            AudioSource src = AcquireVoice(priority);
            if (src == null) return;

            float busVol = MasterVolume * (isUi ? UiVolume : SfxVolume);
            src.transform.position = worldPos;
            src.spatialBlend = spatialBlend;
            src.clip = clip;
            src.volume = Mathf.Clamp01(volume * busVol);
            float variance = _feelConfig != null ? _feelConfig.sfxPitchVariance : 0.08f;
            src.pitch = 1f + Random.Range(-variance, variance);

            if (!_reverbCache.TryGetValue(src, out AudioReverbFilter reverb))
            {
                reverb = src.GetComponent<AudioReverbFilter>();
                _reverbCache[src] = reverb;
            }
            if (reverb != null)
            {
                bool useReverb = !isUi && CaveReverbFactor > 0.04f;
                reverb.enabled = useReverb;
                if (useReverb)
                {
                    reverb.dryLevel = 0f;
                    reverb.room = Mathf.Lerp(-2400f, -650f, CaveReverbFactor);
                    reverb.decayTime = Mathf.Lerp(1.2f, 3.8f, CaveReverbFactor);
                    reverb.reflectionsLevel = Mathf.Lerp(-2200f, -700f, CaveReverbFactor);
                }
            }

            src.Play();
            _activeVoices.Add(new ActiveVoice
            {
                source = src,
                reverb = reverb,
                releaseAt = now + (clip.length / Mathf.Max(0.25f, src.pitch)) + 0.05f,
                priority = priority,
                isUi = isUi
            });
        }

        private AudioSource AcquireVoice(int requestedPriority)
        {
            if (_activeVoices.Count < MaxVoices)
            {
                return _pool.Rent();
            }

            // Priority stealing: evict lowest-priority active voice (prefer older voices on tie)
            int victimIdx = -1;
            int lowestPrio = requestedPriority;
            float earliestRelease = float.MaxValue;
            for (int i = 0; i < _activeVoices.Count; i++)
            {
                var v = _activeVoices[i];
                if (v.priority < lowestPrio || (v.priority == lowestPrio && v.releaseAt < earliestRelease))
                {
                    lowestPrio = v.priority;
                    earliestRelease = v.releaseAt;
                    victimIdx = i;
                }
            }
            if (victimIdx < 0) return null;

            AudioSource stolen = _activeVoices[victimIdx].source;
            _activeVoices.RemoveAt(victimIdx);
            stolen.Stop();
            return stolen;
        }
    }
}
