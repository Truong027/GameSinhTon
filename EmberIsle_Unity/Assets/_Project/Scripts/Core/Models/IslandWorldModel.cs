using System;
using System.Collections.Generic;
using UnityEngine;

namespace EmberIsle.Core
{
    public struct IslandRegionInfo
    {
        public RegionId id;
        public string displayName;
        public string subtitle;
        public Vector2 centerXZ;
        public float radius;
        public float tempOffsetCelsius;
        public int dangerTier;
        public Color mapColor;
    }

    public static class IslandRegionCatalog
    {
        public static readonly IslandRegionInfo[] AllRegions =
        {
            new IslandRegionInfo
            {
                id = RegionId.CastawayCove,
                displayName = "Castaway Cove",
                subtitle = "Sunlit Southern Landing & Wooden Jetty",
                centerXZ = new Vector2(0f, -95f),
                radius = 58f,
                tempOffsetCelsius = 2f,
                dangerTier = 1,
                mapColor = new Color(0.88f, 0.78f, 0.50f)
            },
            new IslandRegionInfo
            {
                id = RegionId.WhisperingPines,
                displayName = "Whispering Pines",
                subtitle = "Central Timberland & Hunter's Watchtower",
                centerXZ = new Vector2(-5f, -10f),
                radius = 68f,
                tempOffsetCelsius = 0f,
                dangerTier = 1,
                mapColor = new Color(0.26f, 0.56f, 0.28f)
            },
            new IslandRegionInfo
            {
                id = RegionId.ShipwreckReef,
                displayName = "Shipwreck Reef",
                subtitle = "Tidal Sandbar & Beached Hull Salvage",
                centerXZ = new Vector2(105f, -62f),
                radius = 58f,
                tempOffsetCelsius = -1f,
                dangerTier = 2,
                mapColor = new Color(0.24f, 0.68f, 0.72f)
            },
            new IslandRegionInfo
            {
                id = RegionId.EmeraldLagoon,
                displayName = "Emerald Lagoon",
                subtitle = "Freshwater Spring, Ferns & Stone Arch",
                centerXZ = new Vector2(-102f, -8f),
                radius = 58f,
                tempOffsetCelsius = 1f,
                dangerTier = 2,
                mapColor = new Color(0.20f, 0.75f, 0.52f)
            },
            new IslandRegionInfo
            {
                id = RegionId.SignalCliffs,
                displayName = "Signal Cliffs",
                subtitle = "Windswept Iron Ridge & Coastal Radio Relay",
                centerXZ = new Vector2(92f, 82f),
                radius = 64f,
                tempOffsetCelsius = -5f,
                dangerTier = 2,
                mapColor = new Color(0.58f, 0.64f, 0.72f)
            },
            new IslandRegionInfo
            {
                id = RegionId.AshenCaldera,
                displayName = "Ashen Caldera",
                subtitle = "Volcanic Basalt Crater & Ancient Conduit",
                centerXZ = new Vector2(-88f, 92f),
                radius = 66f,
                tempOffsetCelsius = 4f,
                dangerTier = 3,
                mapColor = new Color(0.88f, 0.34f, 0.18f)
            }
        };

        public static IslandRegionInfo GetRegion(RegionId id)
        {
            for (int i = 0; i < AllRegions.Length; i++)
            {
                if (AllRegions[i].id == id) return AllRegions[i];
            }
            return AllRegions[0];
        }

        public static IslandRegionInfo GetRegionAt(Vector3 worldPos)
        {
            Vector2 p = new Vector2(worldPos.x, worldPos.z);
            float bestNorm = float.MaxValue;
            int bestIdx = 1; // WhisperingPines fallback

            for (int i = 0; i < AllRegions.Length; i++)
            {
                float dist = Vector2.Distance(p, AllRegions[i].centerXZ);
                float norm = dist / Mathf.Max(1f, AllRegions[i].radius);
                if (norm < bestNorm)
                {
                    bestNorm = norm;
                    bestIdx = i;
                }
            }
            return AllRegions[bestIdx];
        }
    }

    public static class IslandTopology
    {
        public const float TerrainHalfSize = 185f;
        public const float WaterLevel = 0f;

        /// <summary>GLSL/HLSL-style smoothstep returning 0..1 across [edge0, edge1].</summary>
        public static float SmoothRange(float edge0, float edge1, float x)
        {
            float denom = edge1 - edge0;
            float t = Mathf.Abs(denom) < 0.0001f ? (x >= edge1 ? 1f : 0f) : Mathf.Clamp01((x - edge0) / denom);
            return t * t * (3f - 2f * t);
        }

        public static float SampleHeight(float x, float z)
        {
            Vector2 p = new Vector2(x, z);
            float dist = p.magnitude;
            float ang = Mathf.Atan2(z, x);

            // Multi-lobed organic mega-island silhouette extending into 4 outer peninsulas
            float coveMod = 1.0f + 0.14f * Mathf.Sin(ang * 3f + 0.45f) + 0.08f * Mathf.Cos(ang * 5f - 1.05f);
            float lobeReef = Mathf.Exp(-Vector2.SqrMagnitude(p - new Vector2(105f, -62f)) / (46f * 46f)) * 0.24f;
            float lobeCliffs = Mathf.Exp(-Vector2.SqrMagnitude(p - new Vector2(92f, 82f)) / (52f * 52f)) * 0.26f;
            float lobeCaldera = Mathf.Exp(-Vector2.SqrMagnitude(p - new Vector2(-88f, 92f)) / (54f * 54f)) * 0.28f;
            float lobeLagoon = Mathf.Exp(-Vector2.SqrMagnitude(p - new Vector2(-102f, -8f)) / (48f * 48f)) * 0.22f;
            float effDist = dist / (coveMod + lobeReef + lobeCliffs + lobeCaldera + lobeLagoon);

            float islandMask = Mathf.Clamp01(1f - Mathf.Pow(effDist / 152f, 2.25f));
            float ridge = Mathf.PerlinNoise((x + 210f) * 0.022f, (z + 210f) * 0.022f) * 8.4f;
            float detail = Mathf.PerlinNoise((x - 75f) * 0.068f, (z + 115f) * 0.068f) * 1.75f;
            float micro = Mathf.PerlinNoise((x + 31f) * 0.19f, (z - 47f) * 0.19f) * 0.36f;

            float baseH = (islandMask * (2.5f + ridge + detail + micro)) - 2.4f;

            // Castaway Cove: safe sunlit beach landing around (0, -95) sloping south into sea
            float coveDist = Vector2.Distance(p, new Vector2(0f, -95f));
            float coveFlat = 1f - SmoothRange(10f, 36f, coveDist);
            baseH = Mathf.Lerp(baseH, 1.75f + micro * 0.35f, coveFlat * 0.88f);
            if (z < -108f && Mathf.Abs(x) < 42f)
            {
                float tSea = Mathf.Clamp01((-z - 108f) / 36f);
                baseH = Mathf.Lerp(baseH, -2.6f, tSea * 0.82f);
            }

            // Shipwreck Reef: shallow tidal sandbar shoal at (105, -62)
            float reefDist = Vector2.Distance(p, new Vector2(105f, -62f));
            float reefMask = 1f - SmoothRange(14f, 44f, reefDist);
            float reefBar = 0.65f + Mathf.PerlinNoise((x + 40f) * 0.08f, (z - 20f) * 0.08f) * 1.6f;
            baseH = Mathf.Lerp(baseH, reefBar, reefMask * 0.72f);

            // Emerald Lagoon: recessed translucent lagoon basin at (-102, -8) with lush banks
            float lagDist = Vector2.Distance(p, new Vector2(-102f, -8f));
            if (lagDist < 34f)
            {
                float basin = 1f - SmoothRange(8f, 22f, lagDist);
                float bank = Mathf.Sin(Mathf.Clamp01((lagDist - 16f) / 18f) * Mathf.PI) * 2.4f;
                baseH = Mathf.Lerp(baseH, -1.15f, basin * 0.92f) + bank;
            }

            // Signal Cliffs: dramatic northeast highland plateau at (92, 82)
            float cliffDist = Vector2.Distance(p, new Vector2(92f, 82f));
            float cliffRise = 1f - SmoothRange(24f, 58f, cliffDist);
            float cliffTopFlat = 1f - SmoothRange(9f, 22f, cliffDist);
            baseH += cliffRise * 10.6f;
            baseH = Mathf.Lerp(baseH, 15.5f, cliffTopFlat * 0.88f);

            // Ashen Caldera: volcanic crater ring at (-88, 92) with sunken floor & SE approach pass
            Vector2 calCenter = new Vector2(-88f, 92f);
            Vector2 calDelta = p - calCenter;
            float calDist = calDelta.magnitude;
            if (calDist < 58f)
            {
                float rimBell = Mathf.Exp(-Mathf.Pow((calDist - 29f) / 11f, 2f));
                // SE approach pass toward Whispering Pines (angle around -45 deg: +x, -z)
                Vector2 dirNorm = calDist > 0.01f ? calDelta / calDist : Vector2.right;
                float passAlign = Mathf.Clamp01(Vector2.Dot(dirNorm, new Vector2(0.707f, -0.707f)));
                float passCut = Mathf.Pow(passAlign, 3f);

                float rimBoost = rimBell * (14.2f * (1f - passCut * 0.78f));
                float craterBasin = 1f - SmoothRange(12f, 24f, calDist);
                baseH += rimBoost;
                baseH = Mathf.Lerp(baseH, 8.2f + micro * 0.25f, craterBasin * 0.92f);
            }

            // Smooth outer ocean seabed drop beyond coastline
            if (effDist > 134f)
            {
                float drop = Mathf.Clamp((effDist - 134f) * 0.16f, 0f, 4.4f);
                baseH -= drop;
            }

            return baseH;
        }

        private static float SmoothStepEdge(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / Mathf.Max(0.0001f, edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        public static GroundSurfaceKind SampleSurfaceKind(Vector3 worldPos, Vector3 groundNormal)
        {
            if (worldPos.y <= WaterLevel + 0.15f)
            {
                return GroundSurfaceKind.Water;
            }

            float y = worldPos.y;
            float forestPatch = Mathf.Clamp01(Mathf.Sin(worldPos.x * 0.075f + 0.7f) * Mathf.Cos(worldPos.z * 0.068f - 0.4f) * 0.6f + 0.48f);
            float midVeg = SmoothStepEdge(0.95f, 2.35f, y) * (1f - SmoothStepEdge(4.8f, 7.0f, y));

            float grassW = midVeg * (1f - forestPatch * 0.65f);
            float forestW = midVeg * forestPatch * 0.85f;
            float highRock = SmoothStepEdge(4.5f, 6.8f, y);
            float slopeRock = SmoothStepEdge(0.24f, 0.56f, 1f - groundNormal.y);
            float rockW = Mathf.Clamp01(Mathf.Max(highRock, slopeRock));
            float sandW = Mathf.Clamp01(1f - SmoothStepEdge(0.85f, 2.25f, y)) * (1f - rockW * 0.75f);

            if (rockW >= sandW && rockW >= grassW && rockW >= forestW) return GroundSurfaceKind.Rock;
            if (sandW >= grassW && sandW >= forestW) return GroundSurfaceKind.Sand;
            if (forestW > grassW) return GroundSurfaceKind.Dirt;
            return GroundSurfaceKind.Grass;
        }
    }

    [Serializable]
    public sealed class SavedSlotData
    {
        public string itemId;
        public int count;
        public float durability;
    }

    [Serializable]
    public sealed class SavedBuildData
    {
        public string pieceId;
        public Vector3 position;
        public Quaternion rotation;
    }

    [Serializable]
    public struct SavedVoxelEditOp
    {
        public Vector3 worldCenter;
        public float radius;
        public float strength;
    }

    [Serializable]
    public sealed class SavedChestData
    {
        public string chestKey;
        public Vector3 worldPosition;
        public int slotCount = 16;
        public List<SavedSlotData> slots = new List<SavedSlotData>();
    }

    [Serializable]
    public sealed class SavedBoatData
    {
        public int boatKind;
        public string boatId;
        public Vector3 worldPosition;
        public Quaternion rotation = Quaternion.identity;
        public bool bowTorchLit;
        public List<SavedSlotData> chestSlots = new List<SavedSlotData>();
    }

    [Serializable]
    public sealed class EmberIsleSaveData
    {
        public int worldSeed = 133742;
        public int modeIndex;
        public int dayCount;
        public float normalizedTime;
        public int weatherState;
        public Vector3 playerPosition;
        public float playerYaw;
        public Vector3 respawnPoint;
        public float hp;
        public float stamina;
        public float thirst;
        public float warmth;
        public float restedSeconds;
        public int selectedHotbarIndex;
        public bool hasCreatedCharacter;
        public string survivorName;
        public int bodyPreset;
        public int hairStyle;
        public int hairColorIndex;
        public int skinToneIndex;
        public int eyeColorIndex;
        public int facialHairIndex;
        public int accessoryIndex;
        public int outfitIndex;
        public List<SavedSlotData> inventorySlots = new List<SavedSlotData>();
        public List<int> discoveredRegions = new List<int>();
        public List<SavedBuildData> placedBuildings = new List<SavedBuildData>();
        public List<SavedVoxelEditOp> voxelEdits = new List<SavedVoxelEditOp>();
        public List<long> harvestedNodeHashes = new List<long>();
        public List<long> harvestedFoliageHashes = new List<long>();
        public List<SavedChestData> savedChests = new List<SavedChestData>();
        public List<SavedBoatData> placedBoats = new List<SavedBoatData>();
    }
}
