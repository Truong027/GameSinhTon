using System;
using UnityEngine;

namespace EmberIsle.Core
{
    public enum OpenWorldBiome
    {
        Ocean = 0,
        TropicalCoast = 1,
        BeachMeadow = 2,
        Swamp = 3,
        DenseForest = 4,
        HighlandPeaks = 5,
        AshenCaldera = 6,
        Desert = 7,
        AncientTemple = 8,
        DarkCursedLand = 9,
        SacredHeavenLand = 10
    }

    public struct BiomeSample
    {
        public OpenWorldBiome biome;
        public float elevation;
        public float temperature;
        public float moisture;
        public float volcanicWeight;
        public float swampWeight;
        public float mysticValue;
        public float ruinValue;
    }

    public struct WorldLandmarkInfo
    {
        public RegionId regionId;
        public string id;
        public string displayName;
        public string subtitle;
        public Vector2 worldXZ;
        public float surfaceY;
        public OpenWorldBiome preferredBiome;
        public Color mapColor;
        public bool isOuterPoi;
    }

    /// <summary>
    /// Deterministic, zero-allocation climate field covering all 9+ distinct biomes across 8km x 8km (-4000..+4000).
    /// Respects WorldTerrainConfig.IsFreeProcedural(seed): zero forced starter island when free procedural is active.
    /// </summary>
    public static class BiomeFieldSampler
    {
        public const float RareBiomeMinRadius = 600f;

        public static BiomeSample Sample(float wx, float wz, int seed)
        {
            float h = WorldDensitySampler.SampleSurfaceHeight(wx, wz, seed);
            float r = Mathf.Sqrt(wx * wx + wz * wz);
            bool freeMode = WorldTerrainConfig.IsFreeProcedural(seed);

            BiomeSample res = new BiomeSample
            {
                elevation = h,
                temperature = 0.55f,
                moisture = 0.50f,
                volcanicWeight = 0f,
                swampWeight = 0f,
                mysticValue = 0.50f,
                ruinValue = 0.25f
            };

            if (!freeMode && r <= WorldTerrainConfig.StarterExactRadius)
            {
                if (h < 0.05f)
                {
                    res.biome = OpenWorldBiome.Ocean;
                    return res;
                }

                float calDist = Vector2.Distance(new Vector2(wx, wz), new Vector2(-88f, 92f));
                if (calDist < 52f)
                {
                    res.biome = OpenWorldBiome.AshenCaldera;
                    res.temperature = 0.90f;
                    res.moisture = 0.22f;
                    res.volcanicWeight = 1f - IslandTopology.SmoothRange(22f, 52f, calDist);
                    return res;
                }

                float cliffDist = Vector2.Distance(new Vector2(wx, wz), new Vector2(92f, 82f));
                if (cliffDist < 42f && h > 10f)
                {
                    res.biome = OpenWorldBiome.HighlandPeaks;
                    res.temperature = 0.30f;
                    res.moisture = 0.40f;
                    return res;
                }

                float lagDist = Vector2.Distance(new Vector2(wx, wz), new Vector2(-102f, -8f));
                if (lagDist < 42f && h >= 0.05f && h < 3.2f)
                {
                    res.biome = OpenWorldBiome.Swamp;
                    res.temperature = 0.62f;
                    res.moisture = 0.88f;
                    res.swampWeight = 0.85f * (1f - IslandTopology.SmoothRange(22f, 42f, lagDist));
                    return res;
                }

                if (h < 2.15f)
                {
                    res.biome = OpenWorldBiome.TropicalCoast;
                    res.temperature = 0.72f;
                    res.moisture = 0.48f;
                    return res;
                }

                float coveDist = Vector2.Distance(new Vector2(wx, wz), new Vector2(0f, -95f));
                res.biome = coveDist < 40f ? OpenWorldBiome.BeachMeadow : OpenWorldBiome.DenseForest;
                res.moisture = coveDist < 40f ? 0.42f : 0.68f;
                return res;
            }

            float temperature = WorldDensitySampler.Fbm2D(wx * 0.00055f + 31.7f, wz * 0.00055f - 19.3f, seed + 1301, 3);
            float moisture = WorldDensitySampler.Fbm2D(wx * 0.00062f - 47.1f, wz * 0.00062f + 23.9f, seed + 1907, 3);
            float volcanic = WorldDensitySampler.Ridged2D(wx * 0.00048f + 13.1f, wz * 0.00048f + 53.7f, seed + 2411, 2);
            float mystic = WorldDensitySampler.Fbm2D(wx * 0.00046f - 71.3f, wz * 0.00046f + 83.1f, seed + 3571, 3);
            float ruin = WorldDensitySampler.Ridged2D(wx * 0.00078f + 19.4f, wz * 0.00078f - 41.2f, seed + 4219, 2);

            res.temperature = temperature;
            res.moisture = moisture;
            res.mysticValue = mystic;
            res.ruinValue = ruin;

            if (h < -0.15f)
            {
                res.biome = OpenWorldBiome.Ocean;
                return res;
            }

            // Rare outer supernatural biomes (r >= 600m)
            if (r >= RareBiomeMinRadius)
            {
                if (mystic < 0.30f && h > 1.5f && h < 130f)
                {
                    res.biome = OpenWorldBiome.DarkCursedLand;
                    res.volcanicWeight = 0.65f;
                    return res;
                }
                if (mystic > 0.70f && h > 3.0f)
                {
                    res.biome = OpenWorldBiome.SacredHeavenLand;
                    return res;
                }
            }

            // Ancient Temple stone ruin basins
            if (ruin > 0.76f && h > 2.2f && h < 115f)
            {
                res.biome = OpenWorldBiome.AncientTemple;
                return res;
            }

            if (h >= 120f)
            {
                res.biome = OpenWorldBiome.HighlandPeaks;
                return res;
            }

            if (volcanic > 0.78f && temperature > 0.56f && h > 4.0f)
            {
                res.biome = OpenWorldBiome.AshenCaldera;
                res.volcanicWeight = Mathf.Clamp01((volcanic - 0.65f) / 0.35f);
                return res;
            }

            if (temperature > 0.56f && moisture < 0.45f && h >= 0.4f && h < 65f)
            {
                res.biome = OpenWorldBiome.Desert;
                return res;
            }

            if (h <= 4.5f && moisture > 0.51f)
            {
                res.biome = OpenWorldBiome.Swamp;
                res.swampWeight = IslandTopology.SmoothRange(0.46f, 0.64f, moisture)
                                * (1f - IslandTopology.SmoothRange(2.4f, 4.6f, h));
                return res;
            }

            if (h <= 2.4f)
            {
                res.biome = OpenWorldBiome.TropicalCoast;
                return res;
            }

            res.biome = moisture > 0.46f ? OpenWorldBiome.DenseForest : OpenWorldBiome.BeachMeadow;
            return res;
        }

        public static string GetDisplayName(OpenWorldBiome b)
        {
            switch (b)
            {
                case OpenWorldBiome.Ocean: return "Open Ocean";
                case OpenWorldBiome.TropicalCoast: return "Tropical Coast";
                case OpenWorldBiome.BeachMeadow: return "Sunlit Meadow";
                case OpenWorldBiome.Swamp: return "Misty Swamp";
                case OpenWorldBiome.DenseForest: return "Dense Forest";
                case OpenWorldBiome.HighlandPeaks: return "Highland Plateau";
                case OpenWorldBiome.AshenCaldera: return "Ashen Caldera";
                case OpenWorldBiome.Desert: return "Sunscorched Desert";
                case OpenWorldBiome.AncientTemple: return "Ancient Temple";
                case OpenWorldBiome.DarkCursedLand: return "Dark Cursed Land";
                case OpenWorldBiome.SacredHeavenLand: return "Sacred Heaven";
                default: return "Wilderness";
            }
        }

        public static Color GetMapColor(OpenWorldBiome b)
        {
            switch (b)
            {
                case OpenWorldBiome.Ocean: return new Color(0.06f, 0.20f, 0.34f, 1f);
                case OpenWorldBiome.TropicalCoast: return new Color(0.79f, 0.71f, 0.48f, 1f);
                case OpenWorldBiome.BeachMeadow: return new Color(0.42f, 0.58f, 0.24f, 1f);
                case OpenWorldBiome.Swamp: return new Color(0.22f, 0.35f, 0.26f, 1f);
                case OpenWorldBiome.DenseForest: return new Color(0.14f, 0.37f, 0.17f, 1f);
                case OpenWorldBiome.HighlandPeaks: return new Color(0.48f, 0.52f, 0.56f, 1f);
                case OpenWorldBiome.AshenCaldera: return new Color(0.32f, 0.22f, 0.20f, 1f);
                case OpenWorldBiome.Desert: return new Color(0.90f, 0.76f, 0.42f, 1f);
                case OpenWorldBiome.AncientTemple: return new Color(0.72f, 0.60f, 0.38f, 1f);
                case OpenWorldBiome.DarkCursedLand: return new Color(0.23f, 0.13f, 0.29f, 1f);
                case OpenWorldBiome.SacredHeavenLand: return new Color(0.95f, 0.91f, 0.72f, 1f);
                default: return new Color(0.30f, 0.45f, 0.25f, 1f);
            }
        }

        public static bool TryFindBiomeSpot(
            int seed,
            OpenWorldBiome target,
            out Vector3 worldPos,
            float minRadius = 280f,
            float maxRadius = 2800f,
            float minElevation = 0.5f,
            float maxElevation = 360f,
            Vector2[] avoidCenters = null,
            float minSpacing = 0f,
            float maxSlopeDiff = 4.0f)
        {
            worldPos = Vector3.zero;
            if (target == OpenWorldBiome.DarkCursedLand || target == OpenWorldBiome.SacredHeavenLand)
            {
                minRadius = Mathf.Max(minRadius, RareBiomeMinRadius + 20f);
                maxRadius = Mathf.Max(maxRadius, 3200f);
            }

            float anglePhase = (Mathf.Abs(seed) % 360) * Mathf.Deg2Rad;
            float minSpacingSq = minSpacing * minSpacing;

            for (float r = minRadius; r <= maxRadius; r += 44f)
            {
                int steps = Mathf.Max(20, Mathf.RoundToInt((2f * Mathf.PI * r) / 56f));
                for (int i = 0; i < steps; i++)
                {
                    float ang = anglePhase + (i / (float)steps) * Mathf.PI * 2f;
                    float wx = Mathf.Cos(ang) * r;
                    float wz = Mathf.Sin(ang) * r;
                    if (Mathf.Abs(wx) > WorldTerrainConfig.WorldHalfSize - 120f ||
                        Mathf.Abs(wz) > WorldTerrainConfig.WorldHalfSize - 120f)
                    {
                        continue;
                    }

                    if (avoidCenters != null && minSpacing > 0f)
                    {
                        bool tooClose = false;
                        for (int a = 0; a < avoidCenters.Length; a++)
                        {
                            float dx = wx - avoidCenters[a].x;
                            float dz = wz - avoidCenters[a].y;
                            if (dx * dx + dz * dz < minSpacingSq) { tooClose = true; break; }
                        }
                        if (tooClose) continue;
                    }

                    BiomeSample s = Sample(wx, wz, seed);
                    if (s.biome != target) continue;
                    if (s.elevation < minElevation || s.elevation > maxElevation) continue;

                    float hx = WorldDensitySampler.SampleSurfaceHeight(wx + 4f, wz, seed)
                             - WorldDensitySampler.SampleSurfaceHeight(wx - 4f, wz, seed);
                    float hz = WorldDensitySampler.SampleSurfaceHeight(wx, wz + 4f, seed)
                             - WorldDensitySampler.SampleSurfaceHeight(wx, wz - 4f, seed);
                    if (Mathf.Abs(hx) > maxSlopeDiff || Mathf.Abs(hz) > maxSlopeDiff) continue;

                    worldPos = new Vector3(wx, s.elevation, wz);
                    return true;
                }
            }

            if (maxSlopeDiff < 14f)
            {
                return TryFindBiomeSpot(seed, target, out worldPos, minRadius, Mathf.Min(3750f, maxRadius + 900f), minElevation, maxElevation, avoidCenters, minSpacing, 14f);
            }

            return false;
        }

        public static Vector3 FindBiomeSpot(
            int seed,
            OpenWorldBiome target,
            float minRadius = 280f,
            float maxRadius = 2800f,
            float minElevation = 0.5f,
            float maxElevation = 360f)
        {
            if (TryFindBiomeSpot(seed, target, out Vector3 found, minRadius, maxRadius, minElevation, maxElevation))
            {
                return found;
            }
            if (target == OpenWorldBiome.HighlandPeaks)
            {
                return WorldDensitySampler.FindHighMountainPeak(seed, 160f);
            }
            Vector3 fallback = WorldTerrainConfig.IsFreeProcedural(seed)
                ? WorldDensitySampler.FindSafeProceduralSpawnPoint(seed)
                : new Vector3(0f, WorldDensitySampler.SampleSurfaceHeight(0f, -95f, seed), -95f);
            return fallback;
        }
    }

    public static class WorldLandmarkRegistry
    {
        public static WorldLandmarkInfo[] ResolveForSeed(int seed)
        {
            IslandRegionInfo[] baseRegions = IslandRegionCatalog.AllRegions;
            var result = new WorldLandmarkInfo[baseRegions.Length];
            bool freeMode = WorldTerrainConfig.IsFreeProcedural(seed);

            if (!freeMode)
            {
                for (int i = 0; i < baseRegions.Length; i++)
                {
                    IslandRegionInfo reg = baseRegions[i];
                    float y = WorldDensitySampler.SampleSurfaceHeight(reg.centerXZ.x, reg.centerXZ.y, seed);
                    result[i] = new WorldLandmarkInfo
                    {
                        regionId = reg.id,
                        id = reg.id.ToString(),
                        displayName = reg.displayName,
                        subtitle = reg.subtitle,
                        worldXZ = reg.centerXZ,
                        surfaceY = y,
                        preferredBiome = GetPreferredBiome(reg.id),
                        mapColor = reg.mapColor,
                        isOuterPoi = false
                    };
                }
                return result;
            }

            Vector2[] placed = new Vector2[baseRegions.Length];
            int placedCount = 0;
            Vector3 spawnPos = WorldDensitySampler.FindSafeProceduralSpawnPoint(seed);

            for (int i = 0; i < baseRegions.Length; i++)
            {
                IslandRegionInfo reg = baseRegions[i];
                OpenWorldBiome pref = GetPreferredBiome(reg.id);
                Vector2 xz;

                if (reg.id == RegionId.CastawayCove)
                {
                    xz = new Vector2(spawnPos.x, spawnPos.z);
                }
                else
                {
                    Vector2[] avoid = new Vector2[placedCount];
                    Array.Copy(placed, avoid, placedCount);

                    float minElev = reg.id == RegionId.SignalCliffs ? 45f
                                  : (reg.id == RegionId.AshenCaldera ? 3.0f : 0.6f);
                    float maxElev = reg.id == RegionId.EmeraldLagoon ? 4.5f : 340f;
                    OpenWorldBiome searchBiome = reg.id == RegionId.AshenCaldera ? OpenWorldBiome.DarkCursedLand : pref;

                    bool found = BiomeFieldSampler.TryFindBiomeSpot(
                        seed + i * 97,
                        searchBiome,
                        out Vector3 pos,
                        minRadius: searchBiome == OpenWorldBiome.DarkCursedLand ? 620f : 280f,
                        maxRadius: 2200f,
                        minElevation: minElev,
                        maxElevation: maxElev,
                        avoidCenters: avoid,
                        minSpacing: 260f,
                        maxSlopeDiff: reg.id == RegionId.SignalCliffs ? 9.5f : 4.5f);

                    if (!found && reg.id == RegionId.AshenCaldera)
                    {
                        found = BiomeFieldSampler.TryFindBiomeSpot(seed + i * 131, OpenWorldBiome.AncientTemple, out pos, 280f, 2400f, 2.5f, 115f, avoid, 240f, 5.5f);
                    }
                    if (!found)
                    {
                        found = TryFindAnyLandSpot(seed + i * 193, avoid, 240f, reg.id == RegionId.SignalCliffs ? 20f : 0.8f, out pos);
                    }
                    if (!found)
                    {
                        float fallbackAng = (i / (float)baseRegions.Length) * Mathf.PI * 2f + (seed % 37) * 0.1f;
                        float fallbackR = 520f + i * 140f;
                        pos = new Vector3(Mathf.Cos(fallbackAng) * fallbackR, 0f, Mathf.Sin(fallbackAng) * fallbackR);
                    }
                    xz = new Vector2(pos.x, pos.z);
                }

                placed[placedCount++] = xz;
                float surfY = WorldDensitySampler.SampleSurfaceHeight(xz.x, xz.y, seed);
                result[i] = new WorldLandmarkInfo
                {
                    regionId = reg.id,
                    id = reg.id.ToString(),
                    displayName = reg.displayName,
                    subtitle = reg.subtitle,
                    worldXZ = xz,
                    surfaceY = surfY,
                    preferredBiome = pref,
                    mapColor = reg.mapColor,
                    isOuterPoi = false
                };
            }

            return result;
        }

        public static WorldLandmarkInfo[] GetOuterWorldPois(int seed)
        {
            var pois = new WorldLandmarkInfo[4];

            Vector3 sacred = BiomeFieldSampler.FindBiomeSpot(seed + 11, OpenWorldBiome.SacredHeavenLand, 620f, 3000f, 3.5f, 340f);
            pois[0] = new WorldLandmarkInfo
            {
                regionId = RegionId.SignalCliffs,
                id = "Outer_SacredSanctuary",
                displayName = "Sacred Heaven",
                subtitle = "Radiant Sanctuary · Zero Night Stalkers",
                worldXZ = new Vector2(sacred.x, sacred.z),
                surfaceY = sacred.y,
                preferredBiome = OpenWorldBiome.SacredHeavenLand,
                mapColor = new Color(0.98f, 0.92f, 0.65f),
                isOuterPoi = true
            };

            Vector3 cursed = BiomeFieldSampler.FindBiomeSpot(seed + 37, OpenWorldBiome.DarkCursedLand, 620f, 3000f, 1.8f, 125f);
            pois[1] = new WorldLandmarkInfo
            {
                regionId = RegionId.AshenCaldera,
                id = "Outer_DarkCursed",
                displayName = "Cursed Abyss",
                subtitle = "Dark Obsidian · Dusk Stalkers & Rare Shards",
                worldXZ = new Vector2(cursed.x, cursed.z),
                surfaceY = cursed.y,
                preferredBiome = OpenWorldBiome.DarkCursedLand,
                mapColor = new Color(0.76f, 0.44f, 0.96f),
                isOuterPoi = true
            };

            Vector3 temple = BiomeFieldSampler.FindBiomeSpot(seed + 71, OpenWorldBiome.AncientTemple, 360f, 2600f, 2.5f, 110f);
            pois[2] = new WorldLandmarkInfo
            {
                regionId = RegionId.WhisperingPines,
                id = "Outer_AncientTemple",
                displayName = "Ancient Temple",
                subtitle = "Carved Ruins, Relics & Hidden Veins",
                worldXZ = new Vector2(temple.x, temple.z),
                surfaceY = temple.y,
                preferredBiome = OpenWorldBiome.AncientTemple,
                mapColor = new Color(0.92f, 0.78f, 0.48f),
                isOuterPoi = true
            };

            Vector3 desert = BiomeFieldSampler.FindBiomeSpot(seed + 109, OpenWorldBiome.Desert, 360f, 2600f, 1.0f, 60f);
            pois[3] = new WorldLandmarkInfo
            {
                regionId = RegionId.ShipwreckReef,
                id = "Outer_SunscorchedDesert",
                displayName = "Sunscorched Dunes",
                subtitle = "Arid Sands, Aloe Oases & High Heat",
                worldXZ = new Vector2(desert.x, desert.z),
                surfaceY = desert.y,
                preferredBiome = OpenWorldBiome.Desert,
                mapColor = new Color(0.96f, 0.84f, 0.42f),
                isOuterPoi = true
            };

            return pois;
        }

        public static IslandRegionInfo GetRegionAt(Vector3 worldPos, int seed, WorldLandmarkInfo[] cachedLandmarks = null)
        {
            if (!WorldTerrainConfig.IsFreeProcedural(seed))
            {
                float r = Mathf.Sqrt(worldPos.x * worldPos.x + worldPos.z * worldPos.z);
                if (r <= WorldTerrainConfig.StarterExactRadius)
                {
                    return IslandRegionCatalog.GetRegionAt(worldPos);
                }
            }

            WorldLandmarkInfo[] list = cachedLandmarks ?? ResolveForSeed(seed);
            Vector2 p = new Vector2(worldPos.x, worldPos.z);
            float bestDist = float.MaxValue;
            int bestIdx = 0;
            for (int i = 0; i < list.Length; i++)
            {
                float d = Vector2.SqrMagnitude(p - list[i].worldXZ);
                if (d < bestDist)
                {
                    bestDist = d;
                    bestIdx = i;
                }
            }

            if (bestDist < 190f * 190f)
            {
                return IslandRegionCatalog.GetRegion(list[bestIdx].regionId);
            }

            BiomeSample b = BiomeFieldSampler.Sample(worldPos.x, worldPos.z, seed);
            switch (b.biome)
            {
                case OpenWorldBiome.Swamp: return IslandRegionCatalog.GetRegion(RegionId.EmeraldLagoon);
                case OpenWorldBiome.AshenCaldera:
                case OpenWorldBiome.DarkCursedLand: return IslandRegionCatalog.GetRegion(RegionId.AshenCaldera);
                case OpenWorldBiome.HighlandPeaks:
                case OpenWorldBiome.SacredHeavenLand: return IslandRegionCatalog.GetRegion(RegionId.SignalCliffs);
                case OpenWorldBiome.TropicalCoast:
                case OpenWorldBiome.Desert: return IslandRegionCatalog.GetRegion(RegionId.ShipwreckReef);
                case OpenWorldBiome.BeachMeadow: return IslandRegionCatalog.GetRegion(RegionId.CastawayCove);
                default: return IslandRegionCatalog.GetRegion(RegionId.WhisperingPines);
            }
        }

        private static OpenWorldBiome GetPreferredBiome(RegionId id)
        {
            switch (id)
            {
                case RegionId.CastawayCove: return OpenWorldBiome.TropicalCoast;
                case RegionId.WhisperingPines: return OpenWorldBiome.DenseForest;
                case RegionId.ShipwreckReef: return OpenWorldBiome.TropicalCoast;
                case RegionId.EmeraldLagoon: return OpenWorldBiome.Swamp;
                case RegionId.SignalCliffs: return OpenWorldBiome.HighlandPeaks;
                case RegionId.AshenCaldera: return OpenWorldBiome.AshenCaldera;
                default: return OpenWorldBiome.BeachMeadow;
            }
        }

        private static bool TryFindAnyLandSpot(int seed, Vector2[] avoid, float minSpacing, float minElev, out Vector3 pos)
        {
            pos = Vector3.zero;
            float minSq = minSpacing * minSpacing;
            float phase = (Mathf.Abs(seed) % 360) * Mathf.Deg2Rad;
            for (float r = 340f; r <= 2400f; r += 60f)
            {
                for (int i = 0; i < 24; i++)
                {
                    float ang = phase + (i / 24f) * Mathf.PI * 2f;
                    float wx = Mathf.Cos(ang) * r;
                    float wz = Mathf.Sin(ang) * r;
                    bool bad = false;
                    for (int a = 0; a < avoid.Length; a++)
                    {
                        float dx = wx - avoid[a].x;
                        float dz = wz - avoid[a].y;
                        if (dx * dx + dz * dz < minSq) { bad = true; break; }
                    }
                    if (bad) continue;
                    float h = WorldDensitySampler.SampleSurfaceHeight(wx, wz, seed);
                    if (h >= minElev && h <= 340f)
                    {
                        pos = new Vector3(wx, h, wz);
                        return true;
                    }
                }
            }
            return false;
        }
    }
}
