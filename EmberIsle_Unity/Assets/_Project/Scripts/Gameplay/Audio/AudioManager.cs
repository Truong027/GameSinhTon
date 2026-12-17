using System.Collections.Generic;
using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Gameplay
{
    public sealed class AudioManager : MonoBehaviour, ISfxService
    {
        [SerializeField] private GameFeelConfigSO _feelConfig;

        private struct ActiveVoice
        {
            public AudioSource source;
            public float releaseAt;
        }

        private Dictionary<SfxKind, AudioClip> _clips;
        private ComponentPool<AudioSource> _pool;
        private readonly List<ActiveVoice> _activeVoices = new List<ActiveVoice>(24);
        private AudioSource _template;

        private void Awake()
        {
            _clips = ProceduralAudioBank.BuildAllClips();

            var templateGo = new GameObject("PooledAudioVoice");
            templateGo.transform.SetParent(transform, false);
            _template = templateGo.AddComponent<AudioSource>();
            _template.playOnAwake = false;
            _template.spatialBlend = 0.8f;
            _template.minDistance = 2f;
            _template.maxDistance = 26f;
            templateGo.SetActive(false);

            _pool = new ComponentPool<AudioSource>(_template, transform, 10);
        }

        public void Configure(GameFeelConfigSO feelConfig)
        {
            _feelConfig = feelConfig;
        }

        private void Update()
        {
            float now = Time.unscaledTime;
            for (int i = _activeVoices.Count - 1; i >= 0; i--)
            {
                if (now >= _activeVoices[i].releaseAt)
                {
                    _pool.Return(_activeVoices[i].source);
                    _activeVoices.RemoveAt(i);
                }
            }
        }

        public void PlaySfx(SfxKind kind, Vector3 worldPos, float volume = 0.85f)
        {
            PlayInternal(kind, worldPos, volume, 0.85f);
        }

        public void PlayUiSfx(SfxKind kind, float volume = 0.7f)
        {
            PlayInternal(kind, Vector3.zero, volume, 0f);
        }

        private void PlayInternal(SfxKind kind, Vector3 worldPos, float volume, float spatialBlend)
        {
            if (_clips == null || !_clips.TryGetValue(kind, out AudioClip clip) || clip == null) return;

            AudioSource src = _pool.Rent();
            src.transform.position = worldPos;
            src.spatialBlend = spatialBlend;
            src.clip = clip;
            src.volume = volume;
            float variance = _feelConfig != null ? _feelConfig.sfxPitchVariance : 0.1f;
            src.pitch = 1f + Random.Range(-variance, variance);
            src.Play();

            _activeVoices.Add(new ActiveVoice
            {
                source = src,
                releaseAt = Time.unscaledTime + (clip.length / Mathf.Max(0.25f, src.pitch)) + 0.05f
            });
        }
    }
}
