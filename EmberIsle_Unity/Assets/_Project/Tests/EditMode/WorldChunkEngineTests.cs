using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Tests.EditMode
{
    public sealed class WorldChunkEngineTests
    {
        [Test]
        public void WorldDensitySampler_DeterministicSeed_Spans8km_StarterMatchesTopology_AndHighPeaks()
        {
            int seedA = WorldTerrainConfig.CanonicalSeed;
            int seedB = 987654;

            // Determinism check
            float h1 = WorldDensitySampler.SampleSurfaceHeight(1450f, -920f, seedA);
            float h2 = WorldDensitySampler.SampleSurfaceHeight(1450f, -920f, seedA);
            Assert.AreEqual(h1, h2, 0.0001f, "Same seed must produce identical terrain heights.");

            float hDiff = WorldDensitySampler.SampleSurfaceHeight(1450f, -920f, seedB);
            Assert.AreNotEqual(h1, hDiff, "Different seeds must produce distinct 8km open-world layouts.");

            // Starter island exact continuity inside r <= 155m
            Vector2[] starterPts =
            {
                new Vector2(0f, -95f),
                new Vector2(-5f, -10f),
                new Vector2(92f, 82f),
                new Vector2(-88f, 92f),
                new Vector2(-102f, -8f)
            };
            for (int i = 0; i < starterPts.Length; i++)
            {
                float topoH = IslandTopology.SampleHeight(starterPts[i].x, starterPts[i].y);
                float worldH = WorldDensitySampler.SampleSurfaceHeight(starterPts[i].x, starterPts[i].y, seedA);
                Assert.AreEqual(topoH, worldH, 0.001f, $"Starter point {starterPts[i]} must match IslandTopology exactly.");
            }

            // High alpine peaks (+280m..+392m)
            Vector3 peak = WorldDensitySampler.FindHighMountainPeak(seedA, 280f);
            Assert.GreaterOrEqual(peak.y, 280f, $"Expected alpine peak >= 280m, found {peak.y:F1}m.");
            Assert.LessOrEqual(peak.y, WorldTerrainConfig.MaxY, $"Peak exceeded sky cap {WorldTerrainConfig.MaxY}m.");

            // Unbreakable Bedrock at Y <= -127m
            Assert.Greater(WorldDensitySampler.SampleBaseDensity(100f, -127f, 100f, seedA), 50f);
            Assert.Greater(WorldDensitySampler.SampleBaseDensity(100f, -128f, 100f, seedA), 50f);
        }

        [Test]
        public void OreStratificationTable_DeeperIsRarer_AndAbyssalHighValue()
        {
            float cShallow = OreStratificationTable.GetRarityChanceForDepth(-10f);
            float cMid = OreStratificationTable.GetRarityChanceForDepth(-45f);
            float cDeep = OreStratificationTable.GetRarityChanceForDepth(-85f);
            float cAbyss = OreStratificationTable.GetRarityChanceForDepth(-118f);

            Assert.Greater(cShallow, cMid, "Mid strata must be rarer than shallow strata.");
            Assert.Greater(cMid, cDeep, "Deep strata must be rarer than mid strata.");
            Assert.Greater(cDeep, cAbyss, "Abyssal strata must be rarer than deep strata.");

            bool sawHighTierDrop = false;
            for (int i = 0; i < 400; i++)
            {
                OreStratificationTable.ResolveExcavationDrop(
                    new Vector3(i * 1.7f, -116f, i * 2.3f),
                    WorldTerrainConfig.CanonicalSeed,
                    i,
                    toolTier: 3,
                    out string primary,
                    out string bonus,
                    out int bonusCount);
                Assert.AreEqual("Basalt", primary, "Abyssal depth primary rock must be Basalt.");
                if (bonusCount > 0 && (bonus == "EmeraldGem" || bonus == "RubyGem" || bonus == "AncientShard" || bonus == "GoldOre"))
                {
                    sawHighTierDrop = true;
                    break;
                }
            }
            Assert.IsTrue(sawHighTierDrop, "Abyssal tier with Steel pickaxe should yield rare Gold/Gems/AncientShard.");
        }

        [Test]
        public void MarchingCubesMesher_OutwardNormals_AndCarveCreatesOpenCavity()
        {
            var scratch = new MarchingCubesScratch();
            var surfaceCoord = new Vector3Int(0, 0, -3); // Castaway Cove beach surface (y=0..32)

            MarchingCubesMesher.BuildSubChunk(surfaceCoord, WorldTerrainConfig.CanonicalSeed, null, scratch, out bool hasGeom);
            Assert.IsTrue(hasGeom, "Starter surface sub-chunk must produce Marching Cubes geometry.");
            Assert.Greater(scratch.Vertices.Count, 100);
            Assert.AreEqual(0, scratch.Triangles.Count % 3);

            // Check triangle winding matches outward normal direction
            for (int t = 0; t < scratch.Triangles.Count; t += 3)
            {
                int i0 = scratch.Triangles[t];
                int i1 = scratch.Triangles[t + 1];
                int i2 = scratch.Triangles[t + 2];
                Vector3 v0 = scratch.Vertices[i0];
                Vector3 v1 = scratch.Vertices[i1];
                Vector3 v2 = scratch.Vertices[i2];
                Vector3 faceN = Vector3.Cross(v1 - v0, v2 - v0);
                Vector3 avgN = scratch.Normals[i0] + scratch.Normals[i1] + scratch.Normals[i2];
                if (faceN.sqrMagnitude > 1e-6f && avgN.sqrMagnitude > 1e-6f)
                {
                    Assert.GreaterOrEqual(Vector3.Dot(faceN, avgN), -1e-4f, "Triangle winding must face outward.");
                }
            }

            // Carve inside a solid underground sub-chunk (-64m..-32m) and verify real open cavity mesh appears!
            var deepCoord = new Vector3Int(2, -2, 2);
            Vector3 carveWorld = new Vector3(2 * 32f + 16f, -2 * 32f + 16f, 2 * 32f + 16f);
            MarchingCubesMesher.BuildSubChunk(deepCoord, WorldTerrainConfig.CanonicalSeed, p =>
            {
                float dist = Vector3.Distance(p, carveWorld);
                return dist < 5.5f ? -12f * (1f - dist / 5.5f) : 0f;
            }, scratch, out bool carvedHasGeom);
            Assert.IsTrue(carvedHasGeom, "Carving a sphere inside solid underground rock must generate cavity wall geometry.");
            Assert.Greater(scratch.Triangles.Count, 60);
        }

        [Test]
        public void VoxelEditAndSaveData_PreservesWorldSeed_AndEditsJsonRoundtrip()
        {
            var data = new EmberIsleSaveData
            {
                worldSeed = 778899,
                playerPosition = new Vector3(1240.5f, -64.2f, -880.0f),
                voxelEdits = new List<SavedVoxelEditOp>
                {
                    new SavedVoxelEditOp { worldCenter = new Vector3(10f, -20f, 15f), radius = 2.2f, strength = 5.0f },
                    new SavedVoxelEditOp { worldCenter = new Vector3(12f, -65f, 18f), radius = 3.0f, strength = 6.5f }
                }
            };

            string json = JsonUtility.ToJson(data);
            EmberIsleSaveData loaded = JsonUtility.FromJson<EmberIsleSaveData>(json);
            Assert.IsNotNull(loaded);
            Assert.AreEqual(778899, loaded.worldSeed);
            Assert.AreEqual(2, loaded.voxelEdits.Count);
            Assert.AreEqual(new Vector3(12f, -65f, 18f), loaded.voxelEdits[1].worldCenter);
            Assert.AreEqual(3.0f, loaded.voxelEdits[1].radius, 0.001f);
        }
    }
}
