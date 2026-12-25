using UnityEngine;

namespace EmberIsle.Core
{
    /// <summary>
    /// Authoring configuration for EmberIsle's adaptive multi-instrument soundtrack,
    /// biome ambient crossfades, and underground cave acoustics.
    /// The four music clip slots can be swapped anytime with custom .ogg/.wav files.
    /// </summary>
    [CreateAssetMenu(menuName = "EmberIsle/Audio/Soundscape Config", fileName = "SoundscapeConfig")]
    public sealed class SoundscapeConfigSO : ScriptableObject
    {
        [Header("Adaptive Music Tracks (Stereo Streaming)")]
        public AudioClip dayExplorationMusic;
        public AudioClip nightMysteryMusic;
        public AudioClip caveDepthsMusic;
        public AudioClip bloodMoonCombatMusic;

        [Header("Crossfade & Mix Tuning")]
        [Range(0.2f, 8f)] public float musicCrossfadeSeconds = 2.8f;
        [Range(0.1f, 1f)] public float musicBaseVolume = 0.65f;
        [Range(0.1f, 1f)] public float ambienceBaseVolume = 0.70f;
        [Range(0.05f, 1f)] public float ambienceCrossfadeSpeed = 1.4f;

        [Header("Cave Acoustics")]
        public float caveDepthThresholdY = -2.5f;
        public float deepCaveRumbleStartY = -22f;
        public float deepCaveRumbleFullY = -105f;
        [Range(200f, 3000f)] public float caveOutdoorLowPassHz = 720f;
        public float outdoorLowPassHz = 22000f;
        public Vector2 caveDripIntervalSeconds = new Vector2(2.6f, 7.2f);
        [Range(0f, 1f)] public float caveDripVolume = 0.36f;

        public AudioClip GetMusicClip(AdaptiveMusicState state)
        {
            switch (state)
            {
                case AdaptiveMusicState.NightMystery: return nightMysteryMusic;
                case AdaptiveMusicState.CaveDepths: return caveDepthsMusic;
                case AdaptiveMusicState.BloodMoonCombat: return bloodMoonCombatMusic;
                default: return dayExplorationMusic;
            }
        }
    }
}
