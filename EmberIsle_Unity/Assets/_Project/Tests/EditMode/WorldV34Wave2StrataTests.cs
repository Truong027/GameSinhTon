using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Tests.EditMode
{
    public class WorldV34Wave2StrataTests
    {
        [Test]
        public void Wave2_V34b_ShovelsAndStrataResources_ExistWithProgressiveDigMultiplier()
        {
            string[] newIds =
            {
                "SoilClod", "GravelPile",
                "WoodShovel", "FlintShovel", "CopperShovel", "BronzeShovel",
                "SteelShovel", "GoldShovel", "ObsidianShovel"
            };
            for (int i = 0; i < newIds.Length; i++)
            {
                var item = AssetDatabase.LoadAssetAtPath<ItemDataSO>($"Assets/_Project/Config/Items/Item_{newIds[i]}.asset");
                Assert.IsNotNull(item, $"Missing Wave 2 item: {newIds[i]}");
                Assert.IsNotNull(item.itemMesh, $"Missing itemMesh on {newIds[i]}");
                Assert.IsNotNull(item.worldPrefab, $"Missing worldPrefab on {newIds[i]}");
                Assert.IsNotNull(item.viewmodelPrefab, $"Missing viewmodelPrefab on {newIds[i]}");
            }

            string[] allShovels =
            {
                "WoodShovel", "FlintShovel", "CopperShovel", "BronzeShovel",
                "IronShovel", "SteelShovel", "GoldShovel", "ObsidianShovel"
            };
            float prevMult = 0f;
            for (int i = 0; i < allShovels.Length; i++)
            {
                var sh = AssetDatabase.LoadAssetAtPath<ItemDataSO>($"Assets/_Project/Config/Items/Item_{allShovels[i]}.asset");
                Assert.IsNotNull(sh, $"Missing shovel: {allShovels[i]}");
                Assert.AreEqual(ToolSpecialtyKind.Shovel, sh.toolSpecialty, $"{allShovels[i]} must have ToolSpecialtyKind.Shovel.");
                Assert.Greater(sh.soilDigMultiplier, prevMult, $"{allShovels[i]} dig multiplier should progress monotonically.");
                prevMult = sh.soilDigMultiplier;
            }

            string[] itemGuids = AssetDatabase.FindAssets("t:ItemDataSO", new[] { "Assets/_Project/Config/Items" });
            Assert.GreaterOrEqual(itemGuids.Length, 280, "Expected >= 280 ItemDataSOs after v34b.");
        }

        [Test]
        public void Wave2_V34b_VoxelStrataClassifier_CalibratedThicknessAndDepthTransitions()
        {
            Assert.That(VoxelStrataClassifier.GetOverburdenThickness(OpenWorldBiome.TropicalCoast, 12f, 24f, 482917), Is.InRange(5.0f, 6.5f));
            Assert.That(VoxelStrataClassifier.GetOverburdenThickness(OpenWorldBiome.Desert, 50f, -40f, 482917), Is.InRange(5.0f, 6.5f));
            Assert.That(VoxelStrataClassifier.GetOverburdenThickness(OpenWorldBiome.BeachMeadow, 0f, 0f, 482917), Is.InRange(3.5f, 5.0f));
            Assert.That(VoxelStrataClassifier.GetOverburdenThickness(OpenWorldBiome.DenseForest, 100f, 100f, 482917), Is.InRange(3.5f, 5.0f));
            Assert.That(VoxelStrataClassifier.GetOverburdenThickness(OpenWorldBiome.Swamp, -80f, 30f, 482917), Is.InRange(4.0f, 5.5f));
            Assert.That(VoxelStrataClassifier.GetOverburdenThickness(OpenWorldBiome.HighlandPeaks, 200f, 200f, 482917), Is.InRange(1.0f, 2.2f));

            int seed = 482917;
            WorldTerrainConfig.FreeProceduralWorld = true;
            try
            {
                Vector3 forestSpot = BiomeFieldSampler.FindBiomeSpot(seed, OpenWorldBiome.DenseForest, 260f, 2400f, 1.5f, 180f);
                float surfY = WorldDensitySampler.SampleSurfaceHeight(forestSpot.x, forestSpot.z, seed);

                var sSurface = VoxelStrataClassifier.Classify(new Vector3(forestSpot.x, surfY - 0.8f, forestSpot.z), seed, out float obDepth, out _, out _);
                Assert.IsTrue(VoxelStrataClassifier.IsSoftOverburden(sSurface), $"Expected soft overburden near surface, got {sSurface}");

                var sRock = VoxelStrataClassifier.Classify(new Vector3(forestSpot.x, surfY - obDepth - 4.0f, forestSpot.z), seed, out _, out _, out _);
                Assert.IsFalse(VoxelStrataClassifier.IsSoftOverburden(sRock), $"Expected hard rock below overburden, got {sRock}");

                var sGranite = VoxelStrataClassifier.Classify(new Vector3(forestSpot.x, -55f, forestSpot.z), seed, out _, out _, out int gTier);
                Assert.AreEqual(VoxelStratumKind.Granite, sGranite);
                Assert.GreaterOrEqual(gTier, 1);

                var sBasalt = VoxelStrataClassifier.Classify(new Vector3(forestSpot.x, -95f, forestSpot.z), seed, out _, out _, out int bTier);
                Assert.AreEqual(VoxelStratumKind.Basalt, sBasalt);
                Assert.GreaterOrEqual(bTier, 2);

                var sBedrock = VoxelStrataClassifier.Classify(new Vector3(forestSpot.x, WorldTerrainConfig.BedrockY, forestSpot.z), seed, out _, out _, out _);
                Assert.AreEqual(VoxelStratumKind.Bedrock, sBedrock);
            }
            finally
            {
                WorldTerrainConfig.FreeProceduralWorld = false;
            }
        }
    }
}
