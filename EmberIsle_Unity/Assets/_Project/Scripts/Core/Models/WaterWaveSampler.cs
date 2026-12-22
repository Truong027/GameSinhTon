using UnityEngine;

namespace EmberIsle.Core
{
    /// <summary>
    /// Exact CPU mirror of EmberIsle_Water.shader EvaluateGerstner() for zero-GC wave buoyancy,
    /// fishing bobber motion, and boat pitch/roll alignment across the entire 8km x 8km ocean.
    /// </summary>
    public static class WaterWaveSampler
    {
        private const float TimeScale = 1.05f;
        private const float DefaultWaveScale = 0.22f;
        private const float DefaultWaveHeight = 0.14f;

        private static readonly float[] DirX = { 0.84f, 0.42f, -0.68f, 0.25f };
        private static readonly float[] DirZ = { 0.54f, -0.91f, 0.73f, 0.97f };
        private static readonly float[] FreqMul = { 1.0f, 1.55f, 2.35f, 3.4f };
        private static readonly float[] AmpMul = { 0.52f, 0.28f, 0.14f, 0.08f };
        private static readonly float[] SpdMul = { 1.0f, 1.32f, 1.65f, 2.15f };

        public static float SampleWaveHeight(float worldX, float worldZ, float time, float waveScale = DefaultWaveScale, float waveHeight = DefaultWaveHeight)
        {
            float t = time * TimeScale;
            float y = IslandTopology.WaterLevel;
            for (int i = 0; i < 4; i++)
            {
                float f = FreqMul[i] * waveScale;
                float a = AmpMul[i] * waveHeight;
                float phase = (DirX[i] * worldX + DirZ[i] * worldZ) * f + SpdMul[i] * t;
                y += a * Mathf.Sin(phase);
            }
            return y;
        }

        public static Vector3 SampleWaveNormal(float worldX, float worldZ, float time, float eps = 0.6f, float waveScale = DefaultWaveScale, float waveHeight = DefaultWaveHeight)
        {
            float hL = SampleWaveHeight(worldX - eps, worldZ, time, waveScale, waveHeight);
            float hR = SampleWaveHeight(worldX + eps, worldZ, time, waveScale, waveHeight);
            float hD = SampleWaveHeight(worldX, worldZ - eps, time, waveScale, waveHeight);
            float hU = SampleWaveHeight(worldX, worldZ + eps, time, waveScale, waveHeight);
            return new Vector3(hL - hR, 2f * eps, hD - hU).normalized;
        }
    }
}
