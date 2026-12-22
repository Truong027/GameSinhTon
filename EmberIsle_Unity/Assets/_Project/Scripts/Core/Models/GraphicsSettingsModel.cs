using System;
using UnityEngine;

namespace EmberIsle.Core
{
    public enum GraphicsQualityPreset
    {
        Low = 0,
        Medium = 1,
        High = 2,
        Ultra = 3,
        Custom = 4
    }

    [Serializable]
    public struct GraphicsSettingsData
    {
        public GraphicsQualityPreset preset;
        public int detailedChunkRadius;
        public int lodChunkRadius;
        public float renderScale;
        public int msaaSamples;
        public int shadowQuality;
        public float shadowDistance;
        public float foliageDensity;
        public bool postProcessingEnabled;
        public int vSyncCount;
        public int targetFrameRate;

        public GraphicsSettingsData Sanitized()
        {
            detailedChunkRadius = Mathf.Clamp(detailedChunkRadius, 3, 7);
            lodChunkRadius = Mathf.Clamp(Mathf.Max(lodChunkRadius, detailedChunkRadius + 3), 7, 16);
            renderScale = Mathf.Clamp(renderScale, 0.50f, 1.00f);
            msaaSamples = msaaSamples >= 4 ? 4 : (msaaSamples >= 2 ? 2 : 1);
            shadowQuality = Mathf.Clamp(shadowQuality, 0, 3);
            shadowDistance = Mathf.Clamp(shadowDistance, 35f, 140f);
            foliageDensity = Mathf.Clamp(foliageDensity, 0.25f, 1.00f);
            vSyncCount = vSyncCount > 0 ? 1 : 0;
            if (targetFrameRate != -1 && targetFrameRate != 30 && targetFrameRate != 60 && targetFrameRate != 120)
            {
                targetFrameRate = 60;
            }
            return this;
        }
    }

    public static class GraphicsSettingsCatalog
    {
        public const string PlayerPrefsKey = "EmberIsle_GraphicsSettings_v1";

        public static GraphicsSettingsData ForPreset(GraphicsQualityPreset preset)
        {
            switch (preset)
            {
                case GraphicsQualityPreset.Low:
                    return new GraphicsSettingsData
                    {
                        preset = GraphicsQualityPreset.Low,
                        detailedChunkRadius = 3,
                        lodChunkRadius = 7,
                        renderScale = 0.75f,
                        msaaSamples = 1,
                        shadowQuality = 0,
                        shadowDistance = 40f,
                        foliageDensity = 0.40f,
                        postProcessingEnabled = false,
                        vSyncCount = 0,
                        targetFrameRate = 60
                    };
                case GraphicsQualityPreset.High:
                    return new GraphicsSettingsData
                    {
                        preset = GraphicsQualityPreset.High,
                        detailedChunkRadius = 5,
                        lodChunkRadius = 12,
                        renderScale = 1.00f,
                        msaaSamples = 2,
                        shadowQuality = 2,
                        shadowDistance = 95f,
                        foliageDensity = 1.00f,
                        postProcessingEnabled = true,
                        vSyncCount = 1,
                        targetFrameRate = 120
                    };
                case GraphicsQualityPreset.Ultra:
                    return new GraphicsSettingsData
                    {
                        preset = GraphicsQualityPreset.Ultra,
                        detailedChunkRadius = 7,
                        lodChunkRadius = 16,
                        renderScale = 1.00f,
                        msaaSamples = 4,
                        shadowQuality = 3,
                        shadowDistance = 135f,
                        foliageDensity = 1.00f,
                        postProcessingEnabled = true,
                        vSyncCount = 0,
                        targetFrameRate = -1
                    };
                default:
                    return new GraphicsSettingsData
                    {
                        preset = GraphicsQualityPreset.Medium,
                        detailedChunkRadius = 4,
                        lodChunkRadius = 10,
                        renderScale = 0.90f,
                        msaaSamples = 2,
                        shadowQuality = 1,
                        shadowDistance = 65f,
                        foliageDensity = 0.75f,
                        postProcessingEnabled = true,
                        vSyncCount = 1,
                        targetFrameRate = 60
                    };
            }
        }

        public static GraphicsQualityPreset DetectRecommendedPreset(int vramMb, int cpuCores)
        {
            if (vramMb <= 2500 || cpuCores <= 4) return GraphicsQualityPreset.Low;
            if (vramMb <= 4600) return GraphicsQualityPreset.Medium;
            if (vramMb <= 8500) return GraphicsQualityPreset.High;
            return GraphicsQualityPreset.Ultra;
        }

        public static GraphicsSettingsData DetectRecommended()
        {
            return ForPreset(DetectRecommendedPreset(SystemInfo.graphicsMemorySize, SystemInfo.processorCount));
        }

        public static GraphicsSettingsData LoadOrDetect()
        {
            if (PlayerPrefs.HasKey(PlayerPrefsKey))
            {
                string json = PlayerPrefs.GetString(PlayerPrefsKey, string.Empty);
                if (!string.IsNullOrEmpty(json))
                {
                    try
                    {
                        GraphicsSettingsData parsed = JsonUtility.FromJson<GraphicsSettingsData>(json);
                        return parsed.Sanitized();
                    }
                    catch (Exception)
                    {
                        // Fallback to auto-detect on malformed prefs
                    }
                }
            }
            return DetectRecommended();
        }

        public static void Save(GraphicsSettingsData data)
        {
            data = data.Sanitized();
            PlayerPrefs.SetString(PlayerPrefsKey, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }

        public static GraphicsQualityPreset NextPreset(GraphicsQualityPreset current)
        {
            switch (current)
            {
                case GraphicsQualityPreset.Low: return GraphicsQualityPreset.Medium;
                case GraphicsQualityPreset.Medium: return GraphicsQualityPreset.High;
                case GraphicsQualityPreset.High: return GraphicsQualityPreset.Ultra;
                default: return GraphicsQualityPreset.Low;
            }
        }
    }
}
