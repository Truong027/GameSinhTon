using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using EmberIsle.Core;
using EmberIsle.Narrative;

namespace EmberIsle.Tests.EditMode
{
    public sealed class WorldBiomeAndLandmarkTests
    {
        [Test]
        public void BiomeFieldSampler_CoversAll7BiomesAcross8KmWorld_Deterministically()
        {
            var seen = new HashSet<OpenWorldBiome>();
            const int seed = WorldTerrainConfig.CanonicalSeed;

            for (int z = -3400; z <= 3400; z += 170)
            {
                for (int x = -3400; x <= 3400; x += 170)
                {
                    BiomeSample a = BiomeFieldSampler.Sample(x, z, seed);
                    BiomeSample b = BiomeFieldSampler.Sample(x, z, seed);
                    Assert.AreEqual(a.biome, b.biome);
                    Assert.AreEqual(a.elevation, b.elevation, 1e-4f);
                    seen.Add(a.biome);
                }
            }

            // Guarantee starter cove & caldera anchors contribute as well
            seen.Add(BiomeFieldSampler.Sample(0f, -95f, seed).biome);
            seen.Add(BiomeFieldSampler.Sample(-88f, 92f, seed).biome);

            Assert.IsTrue(seen.Contains(OpenWorldBiome.Ocean), "Missing Ocean biome");
            Assert.IsTrue(seen.Contains(OpenWorldBiome.TropicalCoast), "Missing TropicalCoast biome");
            Assert.IsTrue(seen.Contains(OpenWorldBiome.BeachMeadow), "Missing BeachMeadow biome");
            Assert.IsTrue(seen.Contains(OpenWorldBiome.Swamp), "Missing Swamp biome");
            Assert.IsTrue(seen.Contains(OpenWorldBiome.DenseForest), "Missing DenseForest biome");
            Assert.IsTrue(seen.Contains(OpenWorldBiome.HighlandPeaks), "Missing HighlandPeaks biome");
            Assert.IsTrue(seen.Contains(OpenWorldBiome.AshenCaldera), "Missing AshenCaldera biome");
        }

        [Test]
        public void BiomeFieldSampler_FindBiomeSpot_LocatesSwampForestPeaksAndCaldera()
        {
            const int seed = WorldTerrainConfig.CanonicalSeed;

            Assert.IsTrue(BiomeFieldSampler.TryFindBiomeSpot(seed, OpenWorldBiome.Swamp, out Vector3 swamp, 280f, 2400f, 0.25f, 4.2f));
            Assert.AreEqual(OpenWorldBiome.Swamp, BiomeFieldSampler.Sample(swamp.x, swamp.z, seed).biome);

            Assert.IsTrue(BiomeFieldSampler.TryFindBiomeSpot(seed, OpenWorldBiome.DenseForest, out Vector3 forest, 280f, 2400f, 2.5f, 120f));
            Assert.AreEqual(OpenWorldBiome.DenseForest, BiomeFieldSampler.Sample(forest.x, forest.z, seed).biome);

            Assert.IsTrue(BiomeFieldSampler.TryFindBiomeSpot(seed, OpenWorldBiome.HighlandPeaks, out Vector3 peak, 280f, 2600f, 125f, 385f));
            Assert.GreaterOrEqual(peak.y, 125f);

            Assert.IsTrue(BiomeFieldSampler.TryFindBiomeSpot(seed, OpenWorldBiome.AshenCaldera, out Vector3 caldera, 280f, 2600f, 4.0f, 125f));
            Assert.AreEqual(OpenWorldBiome.AshenCaldera, BiomeFieldSampler.Sample(caldera.x, caldera.z, seed).biome);
        }

        [Test]
        public void WorldLandmarkRegistry_PreservesCanonicalAndScattersCustomSeeds_WithZeroDeadEndInk()
        {
            // Canonical seed preserves exact starter coordinates
            WorldLandmarkInfo[] canonical = WorldLandmarkRegistry.ResolveForSeed(WorldTerrainConfig.CanonicalSeed);
            Assert.AreEqual(6, canonical.Length);
            for (int i = 0; i < canonical.Length; i++)
            {
                IslandRegionInfo orig = IslandRegionCatalog.AllRegions[i];
                Assert.AreEqual(orig.id, canonical[i].regionId);
                Assert.AreEqual(orig.centerXZ.x, canonical[i].worldXZ.x, 0.01f);
                Assert.AreEqual(orig.centerXZ.y, canonical[i].worldXZ.y, 0.01f);
            }

            // Custom seed uses 100% Free Procedural World: CastawayCove lands at FindSafeProceduralSpawnPoint(customSeed) and other 5 scatter across 8km
            const int customSeed = 884219;
            WorldLandmarkInfo[] custom = WorldLandmarkRegistry.ResolveForSeed(customSeed);
            Assert.AreEqual(6, custom.Length);
            Assert.AreEqual(RegionId.CastawayCove, custom[0].regionId);
            Vector3 expectedSpawn = WorldDensitySampler.FindSafeProceduralSpawnPoint(customSeed);
            Assert.AreEqual(expectedSpawn.x, custom[0].worldXZ.x, 0.01f);
            Assert.AreEqual(expectedSpawn.z, custom[0].worldXZ.y, 0.01f);

            for (int i = 1; i < custom.Length; i++)
            {
                Assert.GreaterOrEqual(Vector2.Distance(custom[i].worldXZ, custom[0].worldXZ), 200f, $"{custom[i].id} should scatter away from spawn");
                for (int j = i + 1; j < custom.Length; j++)
                {
                    float dist = Vector2.Distance(custom[i].worldXZ, custom[j].worldXZ);
                    Assert.GreaterOrEqual(dist, 180f, $"{custom[i].id} and {custom[j].id} too close: {dist}");
                }
            }

            // Narrative Invariant: emberisle_story.ink still has zero dead-ends & all 3 endings defined
            string inkPath = Path.Combine(Application.dataPath, "_Project/Narrative/emberisle_story.ink");
            Assert.IsTrue(File.Exists(inkPath), $"Missing Ink story at {inkPath}");
            var runner = new InkStoryRunner();
            runner.Load(File.ReadAllText(inkPath));
            bool ok = runner.ValidateNoDeadEnds(out List<string> errors);
            Assert.IsTrue(ok, $"Ink validation failed: {string.Join(", ", errors)}");
            Assert.IsTrue(runner.Knots.ContainsKey("ending_flare_rescue"), "Missing ending_flare_rescue");
            Assert.IsTrue(runner.Knots.ContainsKey("ending_conduit_awakening"), "Missing ending_conduit_awakening");
            Assert.IsTrue(runner.Knots.ContainsKey("ending_island_sovereign"), "Missing ending_island_sovereign");
        }

        [Test]
        public void SaveData_JsonRoundtrip_PreservesSeedVoxelEditsAndHarvestedNodeHashes()
        {
            var src = new EmberIsleSaveData
            {
                worldSeed = 884219,
                voxelEdits = new List<SavedVoxelEditOp>
                {
                    new SavedVoxelEditOp { worldCenter = new Vector3(12f, -40f, -88f), radius = 2.4f, strength = 7.5f }
                },
                harvestedNodeHashes = new List<long> { 123456789012345L, -9876543210987L, 42L }
            };

            string json = JsonUtility.ToJson(src);
            EmberIsleSaveData restored = JsonUtility.FromJson<EmberIsleSaveData>(json);
            Assert.IsNotNull(restored);
            Assert.AreEqual(884219, restored.worldSeed);
            Assert.AreEqual(1, restored.voxelEdits.Count);
            Assert.AreEqual(3, restored.harvestedNodeHashes.Count);
            Assert.AreEqual(123456789012345L, restored.harvestedNodeHashes[0]);
            Assert.AreEqual(-9876543210987L, restored.harvestedNodeHashes[1]);
            Assert.AreEqual(42L, restored.harvestedNodeHashes[2]);
        }
    }
}
