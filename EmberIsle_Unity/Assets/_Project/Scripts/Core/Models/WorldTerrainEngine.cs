using System;
using UnityEngine;

namespace EmberIsle.Core
{
    public static class WorldTerrainConfig
    {
        public const float WorldHalfSize = 4000f;   // 8km x 8km (-4000..+4000)
        public const float MinY = -128f;
        public const float MaxY = 392f;
        public const float BedrockY = -127f;
        public const float WaterLevel = 0f;

        public const int ChunkSizeXZ = 32;
        public const int SubChunkSizeY = 32;
        public const int MinSubChunkY = -4;         // -128m
        public const int MaxSubChunkY = 12;         // +416m (covers +392m)

        public const float VoxelStep = 2.0f;        // 16 cells across 32m
        public const int CellsPerAxis = 16;
        public const int SamplesPerAxis = 17;       // CellsPerAxis + 1

        public const int CanonicalSeed = 133742;
        public const float StarterExactRadius = 175f;
        public const float StarterBlendOuterRadius = 255f;

        /// <summary>
        /// When true, the entire 8km x 8km world (-128..+392) is generated purely from WorldSeed
        /// with NO fixed starter island at (0,0). Left false only inside legacy canonical regression tests.
        /// </summary>
        public static bool FreeProceduralWorld = false;

        public static bool IsFreeProcedural(int seed)
        {
            return FreeProceduralWorld || seed != CanonicalSeed;
        }
    }

    /// <summary>
    /// Minecraft Java-style seed resolution: blank generates a fresh unique random seed every run,
    /// integers parse verbatim, and any text string hashes deterministically.
    /// </summary>
    public static class WorldSeedUtility
    {
        public static int GenerateFreshRandomSeed()
        {
            byte[] guidBytes = Guid.NewGuid().ToByteArray();
            long ticks = DateTime.UtcNow.Ticks;
            int mixed = BitConverter.ToInt32(guidBytes, 0)
                      ^ BitConverter.ToInt32(guidBytes, 4)
                      ^ BitConverter.ToInt32(guidBytes, 8)
                      ^ BitConverter.ToInt32(guidBytes, 12)
                      ^ (int)(ticks ^ (ticks >> 32))
                      ^ Environment.TickCount;
            int positive = Mathf.Abs(mixed == int.MinValue ? 71938421 : mixed);
            int seed = (positive % 998000000) + 1000000;
            if (seed == WorldTerrainConfig.CanonicalSeed) seed += 17;
            return seed;
        }

        public static int HashSeedString(string text)
        {
            if (string.IsNullOrEmpty(text)) return GenerateFreshRandomSeed();
            int hash = 17;
            for (int i = 0; i < text.Length; i++)
            {
                hash = unchecked(hash * 31 + text[i]);
            }
            int positive = Mathf.Abs(hash == int.MinValue ? 19283746 : hash);
            return (positive % 999800000) + 100000;
        }

        public static int ResolveSeed(string rawInput, out bool wasRandomlyGenerated)
        {
            if (string.IsNullOrWhiteSpace(rawInput))
            {
                wasRandomlyGenerated = true;
                return GenerateFreshRandomSeed();
            }

            string trimmed = rawInput.Trim();
            wasRandomlyGenerated = false;
            if (int.TryParse(trimmed, out int numeric) && numeric != 0)
            {
                return numeric;
            }
            return HashSeedString(trimmed);
        }
    }

    /// <summary>
    /// Deterministic, zero-allocation seeded 2D/3D continuous noise and open-world terrain SDF sampler.
    /// Exact match to IslandTopology inside r &lt;= 155m, blending smoothly out into an 8km x 8km (-128..+392)
    /// open world with oceans, tropical islands, swamps, rolling timberlands, alpine peaks (+280..+388m),
    /// irregular underground pockets, sparse deep aquifers, and unbreakable Bedrock at Y &lt;= -127m.
    /// </summary>
    public static class WorldDensitySampler
    {
        private static float Smooth(float t) => t * t * (3f - 2f * t);

        private static uint Hash2(int x, int z, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + z * 668265263 + seed * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u;
                return h ^ (h >> 16);
            }
        }

        private static uint Hash3(int x, int y, int z, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 2147483647 + z * 668265263 + seed * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u;
                return h ^ (h >> 16);
            }
        }

        public static float Hash01(int x, int y, int z, int seed)
        {
            return (Hash3(x, y, z, seed) & 0x00FFFFFFu) / 16777216f;
        }

        public static float Noise2D(float x, float z, int seed)
        {
            int ix = Mathf.FloorToInt(x);
            int iz = Mathf.FloorToInt(z);
            float fx = Smooth(x - ix);
            float fz = Smooth(z - iz);

            float v00 = (Hash2(ix, iz, seed) & 0x00FFFFFFu) / 16777216f;
            float v10 = (Hash2(ix + 1, iz, seed) & 0x00FFFFFFu) / 16777216f;
            float v01 = (Hash2(ix, iz + 1, seed) & 0x00FFFFFFu) / 16777216f;
            float v11 = (Hash2(ix + 1, iz + 1, seed) & 0x00FFFFFFu) / 16777216f;

            float a = v00 + (v10 - v00) * fx;
            float b = v01 + (v11 - v01) * fx;
            return a + (b - a) * fz;
        }

        public static float Noise3D(float x, float y, float z, int seed)
        {
            int ix = Mathf.FloorToInt(x);
            int iy = Mathf.FloorToInt(y);
            int iz = Mathf.FloorToInt(z);
            float fx = Smooth(x - ix);
            float fy = Smooth(y - iy);
            float fz = Smooth(z - iz);

            float c000 = Hash01(ix, iy, iz, seed);
            float c100 = Hash01(ix + 1, iy, iz, seed);
            float c010 = Hash01(ix, iy + 1, iz, seed);
            float c110 = Hash01(ix + 1, iy + 1, iz, seed);
            float c001 = Hash01(ix, iy, iz + 1, seed);
            float c101 = Hash01(ix + 1, iy, iz + 1, seed);
            float c011 = Hash01(ix, iy + 1, iz + 1, seed);
            float c111 = Hash01(ix + 1, iy + 1, iz + 1, seed);

            float x00 = c000 + (c100 - c000) * fx;
            float x10 = c010 + (c110 - c010) * fx;
            float x01 = c001 + (c101 - c001) * fx;
            float x11 = c011 + (c111 - c011) * fx;

            float y0 = x00 + (x10 - x00) * fy;
            float y1 = x01 + (x11 - x01) * fy;
            return y0 + (y1 - y0) * fz;
        }

        public static float Fbm2D(float x, float z, int seed, int octaves = 4)
        {
            float sum = 0f;
            float norm = 0f;
            float amp = 1f;
            float freq = 1f;
            for (int i = 0; i < octaves; i++)
            {
                sum += Noise2D(x * freq, z * freq, seed + i * 7919) * amp;
                norm += amp;
                amp *= 0.5f;
                freq *= 2.03f;
            }
            return sum / norm;
        }

        public static float Ridged2D(float x, float z, int seed, int octaves = 4)
        {
            float sum = 0f;
            float norm = 0f;
            float amp = 1f;
            float freq = 1f;
            for (int i = 0; i < octaves; i++)
            {
                float n = Noise2D(x * freq, z * freq, seed + 313 + i * 6271);
                float r = 1f - Mathf.Abs(n * 2f - 1f);
                sum += (r * r) * amp;
                norm += amp;
                amp *= 0.5f;
                freq *= 2.07f;
            }
            return sum / norm;
        }

        public static float Fbm3D(float x, float y, float z, int seed, int octaves = 3)
        {
            float sum = 0f;
            float norm = 0f;
            float amp = 1f;
            float freq = 1f;
            for (int i = 0; i < octaves; i++)
            {
                sum += Noise3D(x * freq, y * freq, z * freq, seed + 1709 + i * 4099) * amp;
                norm += amp;
                amp *= 0.5f;
                freq *= 2.01f;
            }
            return sum / norm;
        }

        public static float SampleOuterOpenWorldHeight(float wx, float wz, int seed)
        {
            float sx = Mathf.Clamp(wx, -WorldTerrainConfig.WorldHalfSize, WorldTerrainConfig.WorldHalfSize);
            float sz = Mathf.Clamp(wz, -WorldTerrainConfig.WorldHalfSize, WorldTerrainConfig.WorldHalfSize);

            // Domain warp prevents straight grid ridges across 8km
            float warpX = (Fbm2D(sx * 0.00095f, sz * 0.00095f, seed + 11, 2) - 0.5f) * 260f;
            float warpZ = (Fbm2D(sx * 0.00095f + 17.3f, sz * 0.00095f - 9.1f, seed + 29, 2) - 0.5f) * 260f;
            float px = sx + warpX;
            float pz = sz + warpZ;

            float continent = Fbm2D(px * 0.00085f, pz * 0.00085f, seed + 101, 4);
            float mountainMask = IslandTopology.SmoothRange(0.56f, 0.80f, continent);
            float landMask = IslandTopology.SmoothRange(0.36f, 0.54f, continent);

            float oceanDepth = (1f - landMask) * -22f;
            float lowlands = landMask * (1.2f + Fbm2D(px * 0.0042f, pz * 0.0042f, seed + 211, 3) * 18f);
            float hills = landMask * IslandTopology.SmoothRange(0.45f, 0.72f, continent)
                        * Fbm2D(px * 0.0028f, pz * 0.0028f, seed + 307, 3) * 48f;

            // Sweeping desert dunes & stepped highland plateaus (+120..+240m) mixed with alpine spires (+390m)
            float alpineRidge = Ridged2D(px * 0.00175f, pz * 0.00175f, seed + 419, 4);
            float alpineSpike = Mathf.Pow(Mathf.Clamp01(alpineRidge), 1.35f);
            float rawAlpine = mountainMask * (115f + alpineSpike * 310f);
            float plateauStep = Mathf.Floor(rawAlpine / 55f) * 55f + IslandTopology.SmoothRange(0.35f, 0.65f, Mathf.Repeat(rawAlpine, 55f) / 55f) * 55f;
            float plateauBlend = IslandTopology.SmoothRange(0.42f, 0.74f, Fbm2D(px * 0.0011f - 11.7f, pz * 0.0011f + 5.2f, seed + 613, 2));
            float alpine = Mathf.Lerp(rawAlpine, plateauStep, plateauBlend * 0.55f);

            float detail = (Fbm2D(sx * 0.022f, sz * 0.022f, seed + 509, 2) - 0.5f) * (2.2f + mountainMask * 8.0f);
            float h = oceanDepth + lowlands + hills + alpine + detail;

            // Outer world edge coastal shelf fade beyond 3700m
            float edgeDist = Mathf.Max(Mathf.Abs(wx), Mathf.Abs(wz));
            if (edgeDist > 3700f)
            {
                float t = IslandTopology.SmoothRange(3700f, 4000f, edgeDist);
                h = Mathf.Lerp(h, -18f, t);
            }

            return Mathf.Clamp(h, -28f, WorldTerrainConfig.MaxY - 1f);
        }

        public static float SampleSurfaceHeight(float wx, float wz, int seed)
        {
            if (WorldTerrainConfig.IsFreeProcedural(seed))
            {
                return SampleOuterOpenWorldHeight(wx, wz, seed);
            }

            float r = Mathf.Sqrt(wx * wx + wz * wz);
            if (r <= WorldTerrainConfig.StarterExactRadius)
            {
                return IslandTopology.SampleHeight(wx, wz);
            }

            float outerH = SampleOuterOpenWorldHeight(wx, wz, seed);
            if (r >= WorldTerrainConfig.StarterBlendOuterRadius)
            {
                return outerH;
            }

            float starterH = IslandTopology.SampleHeight(wx, wz);
            float t = IslandTopology.SmoothRange(WorldTerrainConfig.StarterExactRadius, WorldTerrainConfig.StarterBlendOuterRadius, r);
            return Mathf.Lerp(starterH, outerH, t);
        }

        /// <summary>
        /// Finds a deterministic, dry, flat coastal beach/meadow spawn point for Free Procedural worlds,
        /// ideally close to navigable water (&lt; 80m) so players can gather &amp; launch boats easily.
        /// </summary>
        public static Vector3 FindSafeProceduralSpawnPoint(int seed)
        {
            float phase = (Mathf.Abs(seed) % 360) * Mathf.Deg2Rad;
            Vector3 fallbackLand = Vector3.zero;
            bool hasFallback = false;

            for (float r = 0f; r <= 1800f; r += 32f)
            {
                int steps = r < 1f ? 1 : Mathf.Max(16, Mathf.RoundToInt((2f * Mathf.PI * r) / 48f));
                for (int i = 0; i < steps; i++)
                {
                    float ang = phase + (i / (float)steps) * Mathf.PI * 2f;
                    float wx = Mathf.Cos(ang) * r;
                    float wz = Mathf.Sin(ang) * r;
                    float h = SampleOuterOpenWorldHeight(wx, wz, seed);
                    if (h < 1.35f || h > 7.5f) continue;

                    float hx = SampleOuterOpenWorldHeight(wx + 4f, wz, seed) - SampleOuterOpenWorldHeight(wx - 4f, wz, seed);
                    float hz = SampleOuterOpenWorldHeight(wx, wz + 4f, seed) - SampleOuterOpenWorldHeight(wx, wz - 4f, seed);
                    if (Mathf.Abs(hx) > 2.2f || Mathf.Abs(hz) > 2.2f) continue;

                    if (!hasFallback)
                    {
                        fallbackLand = new Vector3(wx, h, wz);
                        hasFallback = true;
                    }

                    // Prefer scenic coastal landing near ocean
                    for (int d = 0; d < 8; d++)
                    {
                        float wa = (d / 8f) * Mathf.PI * 2f;
                        if (SampleOuterOpenWorldHeight(wx + Mathf.Cos(wa) * 56f, wz + Mathf.Sin(wa) * 56f, seed) < -0.5f)
                        {
                            return new Vector3(wx, h, wz);
                        }
                    }
                }
            }
            return hasFallback ? fallbackLand : new Vector3(0f, Mathf.Max(2f, SampleOuterOpenWorldHeight(0f, 0f, seed)), 0f);
        }

        /// <summary>
        /// Deterministic search for a soaring mountain peak (&gt;= minHeight, &lt;= 391m) outside the starter island.
        /// </summary>
        public static Vector3 FindHighMountainPeak(int seed, float minHeight = 280f)
        {
            Vector3 best = new Vector3(900f, 0f, 900f);
            float bestH = float.NegativeInfinity;

            for (float r = 380f; r <= 2200f; r += 64f)
            {
                int steps = Mathf.Max(16, Mathf.RoundToInt((2f * Mathf.PI * r) / 96f));
                for (int i = 0; i < steps; i++)
                {
                    float ang = (i / (float)steps) * Mathf.PI * 2f;
                    float x = Mathf.Cos(ang) * r;
                    float z = Mathf.Sin(ang) * r;
                    float h = SampleSurfaceHeight(x, z, seed);
                    if (h > bestH)
                    {
                        bestH = h;
                        best = new Vector3(x, h, z);
                    }
                    if (h >= minHeight && h <= WorldTerrainConfig.MaxY - 1f)
                    {
                        // Local hillclimb refinement (2m steps)
                        float bx = x, bz = z, bh = h;
                        for (int pass = 0; pass < 3; pass++)
                        {
                            float step = pass == 0 ? 18f : (pass == 1 ? 8f : 3f);
                            for (int dz = -1; dz <= 1; dz++)
                            {
                                for (int dx = -1; dx <= 1; dx++)
                                {
                                    float tx = bx + dx * step;
                                    float tz = bz + dz * step;
                                    float th = SampleSurfaceHeight(tx, tz, seed);
                                    if (th > bh) { bh = th; bx = tx; bz = tz; }
                                }
                            }
                        }
                        return new Vector3(bx, bh, bz);
                    }
                }
            }
            return best;
        }

        /// <summary>
        /// Continuous 3D terrain density SDF (&gt; 0 solid, &lt;= 0 air).
        /// Preserves unbreakable Bedrock at Y &lt;= -127m and organic natural pockets underground (no artificial halls).
        /// </summary>
        public static float SampleBaseDensity(float wx, float wy, float wz, int seed)
        {
            if (wy <= WorldTerrainConfig.BedrockY)
            {
                return 100f;
            }

            float surfY = SampleSurfaceHeight(wx, wz, seed);
            // Truncated SDF (TSDF) keeps interior solid rock density bounded around +6.5 so pickaxe
            // excavation carves uniform, crisp spherical tunnels equally well at surface and -120m depth.
            float baseSdf = Mathf.Clamp(surfY - wy, -32f, 4.5f);

            // Keep deep air fast-exit
            if (wy > surfY + 14f) return baseSdf;

            // Irregular natural subterranean pockets & mineral fissures below surface cover
            float depth = surfY - wy;
            float r = Mathf.Sqrt(wx * wx + wz * wz);
            float minCover = (!WorldTerrainConfig.IsFreeProcedural(seed) && r < 170f) ? 9.5f : 6.0f;
            if (depth > minCover && wy > WorldTerrainConfig.BedrockY + 3.0f && wy < -4f)
            {
                float pocket = Fbm3D(wx * 0.038f, wy * 0.052f, wz * 0.038f, seed + 887, 3);
                float fissure = 1f - Mathf.Abs(Fbm3D(wx * 0.025f + 9.2f, wy * 0.032f, wz * 0.025f - 4.7f, seed + 997, 2) * 2f - 1f);
                if (pocket > 0.72f)
                {
                    baseSdf -= (pocket - 0.72f) * 34f;
                }
                else if (fissure > 0.90f && depth > 14f)
                {
                    baseSdf -= (fissure - 0.90f) * 26f;
                }
            }

            // Smooth bedrock ramp in [-127 .. -123]
            if (wy < WorldTerrainConfig.BedrockY + 4f)
            {
                float bT = IslandTopology.SmoothRange(WorldTerrainConfig.BedrockY + 4f, WorldTerrainConfig.BedrockY, wy);
                baseSdf = Mathf.Lerp(baseSdf, 40f, bT);
            }

            return baseSdf;
        }

        /// <summary>
        /// Distinguishes surface ocean/lagoon water from dry underground caves/tunnels.
        /// </summary>
        public static bool IsSubmergedInWater(Vector3 worldPos, int seed)
        {
            if (worldPos.y >= WorldTerrainConfig.WaterLevel) return false;

            float surfY = SampleSurfaceHeight(worldPos.x, worldPos.z, seed);
            // Open sea, reef, lagoon, swamp water above submerged ground bed
            if (surfY < WorldTerrainConfig.WaterLevel + 0.1f && worldPos.y > surfY - 0.5f)
            {
                return true;
            }

            // Sparse localized deep aquifers only (dry player-dug tunnels stay 100% dry)
            if (worldPos.y <= -48f && worldPos.y >= -96f && SampleBaseDensity(worldPos.x, worldPos.y, worldPos.z, seed) <= 0f)
            {
                float aq = Fbm3D(worldPos.x * 0.018f, worldPos.y * 0.028f, worldPos.z * 0.018f, seed + 1453, 2);
                return aq > 0.80f;
            }
            return false;
        }
    }

    /// <summary>
    /// Minecraft-style geological strata classifier:
    /// Biome-calibrated soft overburden (Sand 5.0-6.5m, Soil 3.5-5.0m, SwampMud 4.0-5.5m, Gravel 1.0-2.2m)
    /// dug rapidly with Shovels before hitting Stone/Granite/Basalt layers (Pickaxe required).
    /// Zero GC allocations.
    /// </summary>
    public static class VoxelStrataClassifier
    {
        public static bool IsSoftOverburden(VoxelStratumKind s)
        {
            return s == VoxelStratumKind.Soil ||
                   s == VoxelStratumKind.Sand ||
                   s == VoxelStratumKind.SwampMud ||
                   s == VoxelStratumKind.Gravel;
        }

        public static float GetStratumHardness(VoxelStratumKind stratum)
        {
            switch (stratum)
            {
                case VoxelStratumKind.Soil:
                case VoxelStratumKind.Sand:
                case VoxelStratumKind.SwampMud:
                    return 1.4f;
                case VoxelStratumKind.Gravel:
                    return 2.0f;
                case VoxelStratumKind.Stone:
                    return 4.0f;
                case VoxelStratumKind.Granite:
                    return 6.5f;
                case VoxelStratumKind.Basalt:
                case VoxelStratumKind.DeepRock:
                    return 9.5f;
                case VoxelStratumKind.Bedrock:
                    return 9999f;
                default:
                    return 4.0f;
            }
        }

        public static float GetOverburdenThickness(OpenWorldBiome biome, float wx, float wz, int seed)
        {
            float n = WorldDensitySampler.Hash01(Mathf.FloorToInt(wx * 0.15f), 29, Mathf.FloorToInt(wz * 0.15f), seed + 4409);
            switch (biome)
            {
                case OpenWorldBiome.TropicalCoast:
                case OpenWorldBiome.Desert:
                    return Mathf.Lerp(5.0f, 6.5f, n);
                case OpenWorldBiome.Swamp:
                    return Mathf.Lerp(4.0f, 5.5f, n);
                case OpenWorldBiome.HighlandPeaks:
                case OpenWorldBiome.AncientTemple:
                case OpenWorldBiome.DarkCursedLand:
                case OpenWorldBiome.AshenCaldera:
                    return Mathf.Lerp(1.0f, 2.2f, n);
                default:
                    return Mathf.Lerp(3.5f, 5.0f, n);
            }
        }

        public static VoxelStratumKind Classify(
            Vector3 worldPos,
            int seed,
            out float overburdenDepth,
            out float depthBelowSurface,
            out int minPickaxeTier)
        {
            if (worldPos.y <= WorldTerrainConfig.BedrockY + 0.5f)
            {
                overburdenDepth = 0f;
                depthBelowSurface = 999f;
                minPickaxeTier = 99;
                return VoxelStratumKind.Bedrock;
            }

            BiomeSample bio = BiomeFieldSampler.Sample(worldPos.x, worldPos.z, seed);
            float surfY = WorldDensitySampler.SampleSurfaceHeight(worldPos.x, worldPos.z, seed);
            overburdenDepth = GetOverburdenThickness(bio.biome, worldPos.x, worldPos.z, seed);
            depthBelowSurface = surfY - worldPos.y;

            if (depthBelowSurface <= overburdenDepth)
            {
                minPickaxeTier = 0;
                switch (bio.biome)
                {
                    case OpenWorldBiome.TropicalCoast:
                    case OpenWorldBiome.Desert:
                        return VoxelStratumKind.Sand;
                    case OpenWorldBiome.Swamp:
                        return VoxelStratumKind.SwampMud;
                    case OpenWorldBiome.HighlandPeaks:
                    case OpenWorldBiome.AncientTemple:
                    case OpenWorldBiome.DarkCursedLand:
                    case OpenWorldBiome.AshenCaldera:
                        return VoxelStratumKind.Gravel;
                    default:
                        return VoxelStratumKind.Soil;
                }
            }

            if (worldPos.y > -35f)
            {
                minPickaxeTier = 0;
                return VoxelStratumKind.Stone;
            }
            if (worldPos.y > -80f)
            {
                minPickaxeTier = 1;
                return VoxelStratumKind.Granite;
            }
            if (worldPos.y > -108f)
            {
                minPickaxeTier = 2;
                return VoxelStratumKind.Basalt;
            }
            minPickaxeTier = 2;
            return VoxelStratumKind.DeepRock;
        }

        public static void ResolveOverburdenDrop(
            VoxelStratumKind stratum,
            Vector3 worldPos,
            int seed,
            int editOrdinal,
            out string primaryId,
            out string bonusId,
            out int bonusCount)
        {
            int hx = Mathf.FloorToInt(worldPos.x * 2f);
            int hy = Mathf.FloorToInt(worldPos.y * 2f);
            int hz = Mathf.FloorToInt(worldPos.z * 2f);
            float roll = WorldDensitySampler.Hash01(hx, hy, hz, seed + editOrdinal * 71 + 1907);

            bonusId = null;
            bonusCount = 0;
            switch (stratum)
            {
                case VoxelStratumKind.Sand:
                    primaryId = "SandPile";
                    if (roll < 0.12f) { bonusId = roll < 0.06f ? "Clay" : "SaltCrystal"; bonusCount = 1; }
                    break;
                case VoxelStratumKind.SwampMud:
                    primaryId = "Clay";
                    if (roll < 0.35f) { bonusId = "SoilClod"; bonusCount = 1; }
                    break;
                case VoxelStratumKind.Gravel:
                    primaryId = "GravelPile";
                    if (roll < 0.25f) { bonusId = roll < 0.12f ? "FlintStone" : "Cobblestone"; bonusCount = 1; }
                    break;
                default:
                    primaryId = "SoilClod";
                    if (roll < 0.15f) { bonusId = roll < 0.08f ? "Clay" : "FlintStone"; bonusCount = 1; }
                    break;
            }
        }
    }

    /// <summary>
    /// Depth-stratified ore &amp; gem table: deeper strata yield rarer spawns with higher-value resources.
    /// </summary>
    public static class OreStratificationTable
    {
        public static int GetTierIndexForDepth(float worldY)
        {
            if (worldY >= -24f) return 0;   // Shallow (-0..-24)
            if (worldY >= -64f) return 1;   // Mid (-24..-64)
            if (worldY >= -104f) return 2;  // Deep (-64..-104)
            return 3;                       // Abyssal (-104..-126)
        }

        public static float GetRarityChanceForDepth(float worldY)
        {
            switch (GetTierIndexForDepth(worldY))
            {
                case 0: return 0.28f;
                case 1: return 0.16f;
                case 2: return 0.09f;
                default: return 0.045f;
            }
        }

        /// <summary>
        /// Minecraft-style triangular depth distribution score in [0..1] peaking at peakY and tapering to 0 at minY/maxY.
        /// </summary>
        public static float TriangularDepthWeight(float worldY, float minY, float peakY, float maxY)
        {
            if (worldY <= minY || worldY >= maxY) return 0f;
            if (worldY <= peakY)
            {
                float span = Mathf.Max(0.001f, peakY - minY);
                return Mathf.Clamp01((worldY - minY) / span);
            }
            float upSpan = Mathf.Max(0.001f, maxY - peakY);
            return Mathf.Clamp01((maxY - worldY) / upSpan);
        }

        /// <summary>
        /// Deterministic continuous 3D ore vein cluster sampler following Minecraft-style depth curves:
        /// - Shallow (-5..-35m): Coal, Copper
        /// - Mid (-35..-80m): Iron, SilverQuartz
        /// - Deep (-80..-127m): Gold, GemCluster (Emerald/Ruby), ObsidianShard (AncientShard)
        /// </summary>
        public static bool SampleOreVeinAt(Vector3 worldPos, int seed, out UndergroundOreKind oreKind, out float richness)
        {
            oreKind = UndergroundOreKind.Coal;
            richness = 0f;
            float y = worldPos.y;
            if (y > -3f || y <= WorldTerrainConfig.BedrockY + 0.5f) return false;

            float wCoal = TriangularDepthWeight(y, -48f, -14f, -2f);
            float wCopper = TriangularDepthWeight(y, -56f, -22f, -3f);
            float wIron = TriangularDepthWeight(y, -92f, -52f, -16f);
            float wSilver = TriangularDepthWeight(y, -104f, -66f, -32f);
            float wGold = TriangularDepthWeight(y, -126f, -94f, -56f);
            float wGem = TriangularDepthWeight(y, -127f, -108f, -72f);
            float wObsidian = TriangularDepthWeight(y, -127f, -118f, -78f);

            float bestScore = 0f;
            UndergroundOreKind bestKind = UndergroundOreKind.Coal;

            // Evaluate 3D continuous vein noise fields with distinct frequencies/seeds so clusters form rich continuous veins
            if (wCoal > 0.05f)
            {
                float n = WorldDensitySampler.Fbm3D(worldPos.x * 0.085f, y * 0.11f, worldPos.z * 0.085f, seed + 6101, 2);
                float s = (n - 0.58f) * 2.4f * wCoal;
                if (s > bestScore) { bestScore = s; bestKind = UndergroundOreKind.Coal; }
            }
            if (wCopper > 0.05f)
            {
                float n = WorldDensitySampler.Fbm3D(worldPos.x * 0.09f + 4.3f, y * 0.115f, worldPos.z * 0.09f - 2.1f, seed + 6217, 2);
                float s = (n - 0.59f) * 2.5f * wCopper;
                if (s > bestScore) { bestScore = s; bestKind = UndergroundOreKind.Copper; }
            }
            if (wIron > 0.05f)
            {
                float n = WorldDensitySampler.Fbm3D(worldPos.x * 0.082f - 6.7f, y * 0.105f, worldPos.z * 0.082f + 3.4f, seed + 6337, 2);
                float s = (n - 0.59f) * 2.6f * wIron;
                if (s > bestScore) { bestScore = s; bestKind = UndergroundOreKind.Iron; }
            }
            if (wSilver > 0.05f)
            {
                float n = WorldDensitySampler.Fbm3D(worldPos.x * 0.095f + 1.9f, y * 0.12f, worldPos.z * 0.095f + 8.2f, seed + 6449, 2);
                float s = (n - 0.61f) * 2.75f * wSilver;
                if (s > bestScore) { bestScore = s; bestKind = UndergroundOreKind.SilverQuartz; }
            }
            if (wGold > 0.05f)
            {
                float n = WorldDensitySampler.Fbm3D(worldPos.x * 0.09f - 9.4f, y * 0.115f, worldPos.z * 0.09f - 5.6f, seed + 6571, 2);
                float s = (n - 0.615f) * 2.85f * wGold;
                if (s > bestScore) { bestScore = s; bestKind = UndergroundOreKind.Gold; }
            }
            if (wGem > 0.05f)
            {
                float n = WorldDensitySampler.Fbm3D(worldPos.x * 0.105f + 12.1f, y * 0.13f, worldPos.z * 0.105f - 7.8f, seed + 6689, 2);
                float s = (n - 0.625f) * 3.0f * wGem;
                if (s > bestScore) { bestScore = s; bestKind = UndergroundOreKind.GemCluster; }
            }
            if (wObsidian > 0.05f)
            {
                float n = WorldDensitySampler.Fbm3D(worldPos.x * 0.095f - 3.3f, y * 0.12f, worldPos.z * 0.095f + 14.5f, seed + 6803, 2);
                float s = (n - 0.62f) * 3.05f * wObsidian;
                if (s > bestScore) { bestScore = s; bestKind = UndergroundOreKind.ObsidianShard; }
            }

            if (bestScore > 0.02f)
            {
                oreKind = bestKind;
                richness = Mathf.Clamp01(bestScore);
                return true;
            }
            return false;
        }

        public static int GetPrefabIndexForOreKind(UndergroundOreKind kind)
        {
            return Mathf.Clamp((int)kind, 0, 6);
        }

        public static bool IsMetallicOreKind(UndergroundOreKind kind)
        {
            return kind == UndergroundOreKind.Copper ||
                   kind == UndergroundOreKind.Iron ||
                   kind == UndergroundOreKind.Gold ||
                   kind == UndergroundOreKind.SilverQuartz;
        }

        public static bool IsCrystalOreKind(UndergroundOreKind kind)
        {
            return kind == UndergroundOreKind.GemCluster ||
                   kind == UndergroundOreKind.ObsidianShard ||
                   kind == UndergroundOreKind.SilverQuartz;
        }

        public static void GetOreDropForKind(
            UndergroundOreKind kind,
            out string primaryId,
            out string bonusId,
            out int minCount,
            out int maxCount)
        {
            minCount = 2;
            maxCount = 4;
            switch (kind)
            {
                case UndergroundOreKind.Coal:
                    primaryId = "Coal";
                    bonusId = "FlintStone";
                    break;
                case UndergroundOreKind.Copper:
                    primaryId = "CopperOre";
                    bonusId = "SaltCrystal";
                    break;
                case UndergroundOreKind.Iron:
                    primaryId = "IronOre";
                    bonusId = "Sulfur";
                    break;
                case UndergroundOreKind.SilverQuartz:
                    primaryId = "SilverOre";
                    bonusId = "Quartz";
                    break;
                case UndergroundOreKind.Gold:
                    primaryId = "GoldOre";
                    bonusId = "Quartz";
                    minCount = 1;
                    maxCount = 3;
                    break;
                case UndergroundOreKind.GemCluster:
                    primaryId = "EmeraldGem";
                    bonusId = "RubyGem";
                    minCount = 1;
                    maxCount = 2;
                    break;
                default:
                    primaryId = "Obsidian";
                    bonusId = "AncientShard";
                    minCount = 1;
                    maxCount = 2;
                    break;
            }
        }

        public static void ResolveExcavationDrop(
            Vector3 worldPos,
            int seed,
            int editOrdinal,
            int toolTier,
            out string primaryRockItemId,
            out string bonusOreItemId,
            out int bonusCount)
        {
            float y = worldPos.y;
            if (y >= -3f)
            {
                primaryRockItemId = y >= 0.8f ? "Cobblestone" : "Clay";
            }
            else if (y >= -30f)
            {
                primaryRockItemId = (Mathf.Abs(Mathf.FloorToInt(worldPos.x + worldPos.z)) % 2 == 0) ? "Cobblestone" : "Limestone";
            }
            else if (y >= -80f)
            {
                primaryRockItemId = "Granite";
            }
            else
            {
                primaryRockItemId = "Basalt";
            }

            bonusOreItemId = null;
            bonusCount = 0;

            int hx = Mathf.FloorToInt(worldPos.x * 2f);
            int hy = Mathf.FloorToInt(worldPos.y * 2f);
            int hz = Mathf.FloorToInt(worldPos.z * 2f);
            float roll = WorldDensitySampler.Hash01(hx, hy, hz, seed + editOrdinal * 97 + 3001);
            float pick = WorldDensitySampler.Hash01(hx + 13, hy - 7, hz + 5, seed + editOrdinal * 53 + 5003);

            int tier = GetTierIndexForDepth(y);
            if (roll > GetRarityChanceForDepth(y)) return;

            switch (tier)
            {
                case 0:
                    if (pick < 0.35f) bonusOreItemId = "FlintStone";
                    else if (pick < 0.62f) bonusOreItemId = "Clay";
                    else if (pick < 0.85f) bonusOreItemId = "Coal";
                    else bonusOreItemId = "CopperOre";
                    bonusCount = 1;
                    break;
                case 1:
                    if (pick < 0.32f) bonusOreItemId = "CopperOre";
                    else if (pick < 0.62f) bonusOreItemId = toolTier >= 1 ? "IronOre" : "CopperOre";
                    else if (pick < 0.82f) bonusOreItemId = "Sulfur";
                    else bonusOreItemId = toolTier >= 1 ? "Quartz" : "Coal";
                    bonusCount = 1;
                    break;
                case 2:
                    if (pick < 0.30f) bonusOreItemId = "IronOre";
                    else if (pick < 0.54f) bonusOreItemId = toolTier >= 1 ? "SilverOre" : "IronOre";
                    else if (pick < 0.74f) bonusOreItemId = toolTier >= 2 ? "GoldOre" : "SilverOre";
                    else if (pick < 0.90f) bonusOreItemId = toolTier >= 2 ? "Obsidian" : "Granite";
                    else bonusOreItemId = "GlowMushroom";
                    bonusCount = 1;
                    break;
                default:
                    if (pick < 0.36f) bonusOreItemId = toolTier >= 2 ? "GoldOre" : "SilverOre";
                    else if (pick < 0.62f) bonusOreItemId = toolTier >= 2 ? "EmeraldGem" : "Quartz";
                    else if (pick < 0.86f) bonusOreItemId = toolTier >= 2 ? "RubyGem" : "Quartz";
                    else bonusOreItemId = toolTier >= 2 ? "AncientShard" : "Obsidian";
                    bonusCount = 1;
                    break;
            }
        }
    }
}
