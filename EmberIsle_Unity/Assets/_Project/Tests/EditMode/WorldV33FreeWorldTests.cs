using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using EmberIsle.Core;
using EmberIsle.Narrative;

namespace EmberIsle.Tests.EditMode
{
    public sealed class WorldV33FreeWorldTests
    {
        [TearDown]
        public void TearDown()
        {
            WorldTerrainConfig.FreeProceduralWorld = false;
        }

        [Test]
        public void FreeProceduralWorld_NoFixedStarterIsland_FindsSafeSpawnPerSeed()
        {
            WorldTerrainConfig.FreeProceduralWorld = true;
            try
            {
                Vector3 s1 = WorldDensitySampler.FindSafeProceduralSpawnPoint(482917);
                Vector3 s2 = WorldDensitySampler.FindSafeProceduralSpawnPoint(915302);
                Assert.GreaterOrEqual(s1.y, 1.3f);
                Assert.LessOrEqual(s1.y, 7.6f);
                Assert.GreaterOrEqual(s2.y, 1.3f);
                Assert.LessOrEqual(s2.y, 7.6f);
                Assert.Greater(Vector3.Distance(s1, s2), 10f, "Different seeds should pick different free procedural spawns.");

                // Origin (0,0) in free procedural mode matches outer open-world noise directly (not locked IslandTopology)
                float hFree = WorldDensitySampler.SampleSurfaceHeight(0f, 0f, 482917);
                float hOuter = WorldDensitySampler.SampleOuterOpenWorldHeight(0f, 0f, 482917);
                Assert.AreEqual(hOuter, hFree, 1e-4f);
            }
            finally
            {
                WorldTerrainConfig.FreeProceduralWorld = false;
            }
        }

        [Test]
        public void BiomeFieldSampler_CoversAll11BiomeStates_IncludingRareOuterBiomes()
        {
            WorldTerrainConfig.FreeProceduralWorld = true;
            try
            {
                const int seed = 482917;
                var seen = new HashSet<OpenWorldBiome>();
                for (int z = -3400; z <= 3400; z += 170)
                {
                    for (int x = -3400; x <= 3400; x += 170)
                    {
                        seen.Add(BiomeFieldSampler.Sample(x, z, seed).biome);
                    }
                }

                Assert.IsTrue(seen.Contains(OpenWorldBiome.Ocean), "Missing Ocean");
                Assert.IsTrue(seen.Contains(OpenWorldBiome.TropicalCoast), "Missing TropicalCoast");
                Assert.IsTrue(seen.Contains(OpenWorldBiome.BeachMeadow), "Missing BeachMeadow");
                Assert.IsTrue(seen.Contains(OpenWorldBiome.Swamp), "Missing Swamp");
                Assert.IsTrue(seen.Contains(OpenWorldBiome.DenseForest), "Missing DenseForest");
                Assert.IsTrue(seen.Contains(OpenWorldBiome.HighlandPeaks), "Missing HighlandPeaks");
                Assert.IsTrue(seen.Contains(OpenWorldBiome.Desert), "Missing Desert");
                Assert.IsTrue(seen.Contains(OpenWorldBiome.AncientTemple), "Missing AncientTemple");
                Assert.IsTrue(seen.Contains(OpenWorldBiome.DarkCursedLand), "Missing DarkCursedLand");
                Assert.IsTrue(seen.Contains(OpenWorldBiome.SacredHeavenLand), "Missing SacredHeavenLand");

                Assert.IsTrue(BiomeFieldSampler.TryFindBiomeSpot(seed, OpenWorldBiome.DarkCursedLand, out Vector3 darkPos));
                Assert.GreaterOrEqual(new Vector2(darkPos.x, darkPos.z).magnitude, BiomeFieldSampler.RareBiomeMinRadius);

                Assert.IsTrue(BiomeFieldSampler.TryFindBiomeSpot(seed, OpenWorldBiome.SacredHeavenLand, out Vector3 sacredPos));
                Assert.GreaterOrEqual(new Vector2(sacredPos.x, sacredPos.z).magnitude, BiomeFieldSampler.RareBiomeMinRadius);
            }
            finally
            {
                WorldTerrainConfig.FreeProceduralWorld = false;
            }
        }

        [Test]
        public void GraphicsSettingsCatalog_AutoDetectsHardwareAndRoundtrips()
        {
            Assert.AreEqual(GraphicsQualityPreset.Low, GraphicsSettingsCatalog.DetectRecommendedPreset(2048, 4));
            Assert.AreEqual(GraphicsQualityPreset.Medium, GraphicsSettingsCatalog.DetectRecommendedPreset(4096, 8));
            Assert.AreEqual(GraphicsQualityPreset.High, GraphicsSettingsCatalog.DetectRecommendedPreset(8192, 12));
            Assert.AreEqual(GraphicsQualityPreset.Ultra, GraphicsSettingsCatalog.DetectRecommendedPreset(12288, 16));

            GraphicsSettingsData custom = GraphicsSettingsCatalog.ForPreset(GraphicsQualityPreset.High);
            custom.detailedChunkRadius = 99; // test clamp
            custom.renderScale = 0.2f;       // test clamp
            custom = custom.Sanitized();
            Assert.AreEqual(7, custom.detailedChunkRadius);
            Assert.AreEqual(0.50f, custom.renderScale, 1e-4f);
        }

        [Test]
        public void WorldLandmarkRegistry_FreeProcedural_PlacesStoryLandmarks_ZeroDeadEndInk()
        {
            WorldTerrainConfig.FreeProceduralWorld = true;
            try
            {
                const int seed = 482917;
                WorldLandmarkInfo[] landmarks = WorldLandmarkRegistry.ResolveForSeed(seed);
                Assert.AreEqual(6, landmarks.Length);
                Vector3 spawn = WorldDensitySampler.FindSafeProceduralSpawnPoint(seed);
                Assert.AreEqual(spawn.x, landmarks[0].worldXZ.x, 0.01f);
                Assert.AreEqual(spawn.z, landmarks[0].worldXZ.y, 0.01f);

                for (int i = 1; i < landmarks.Length; i++)
                {
                    Assert.Greater(Vector2.Distance(landmarks[i].worldXZ, landmarks[0].worldXZ), 200f);
                }

                string inkPath = Path.Combine(Application.dataPath, "_Project/Narrative/emberisle_story.ink");
                var runner = new InkStoryRunner();
                runner.Load(File.ReadAllText(inkPath));
                Assert.IsTrue(runner.ValidateNoDeadEnds(out List<string> errs), string.Join(", ", errs));
                Assert.IsTrue(runner.Knots.ContainsKey("ending_flare_rescue"));
                Assert.IsTrue(runner.Knots.ContainsKey("ending_conduit_awakening"));
                Assert.IsTrue(runner.Knots.ContainsKey("ending_island_sovereign"));
            }
            finally
            {
                WorldTerrainConfig.FreeProceduralWorld = false;
            }
        }
    }
}
