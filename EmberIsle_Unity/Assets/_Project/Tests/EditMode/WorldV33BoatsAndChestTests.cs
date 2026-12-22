using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Tests.EditMode
{
    public sealed class WorldV33BoatsAndChestTests
    {
        [Test]
        public void WorldSeedUtility_BlankProducesDistinctFreshSeeds_AndTextHashesDeterministically()
        {
            int s1 = WorldSeedUtility.ResolveSeed("", out bool wasRand1);
            int s2 = WorldSeedUtility.ResolveSeed("   ", out bool wasRand2);
            int s3 = WorldSeedUtility.ResolveSeed(null, out bool wasRand3);

            Assert.IsTrue(wasRand1 && wasRand2 && wasRand3, "Blank seed inputs must flag random generation.");
            Assert.AreNotEqual(0, s1);
            Assert.AreNotEqual(WorldTerrainConfig.CanonicalSeed, s1);
            Assert.AreNotEqual(s1, s2, "Two blank runs should generate distinct random seeds.");
            Assert.AreNotEqual(s2, s3, "Consecutive blank runs should generate distinct random seeds.");

            int numSeed = WorldSeedUtility.ResolveSeed("424242", out bool wasRandNum);
            Assert.IsFalse(wasRandNum);
            Assert.AreEqual(424242, numSeed);

            int textA = WorldSeedUtility.ResolveSeed("EmberIsle", out bool wasRandText);
            int textB = WorldSeedUtility.ResolveSeed("EmberIsle", out _);
            int textC = WorldSeedUtility.ResolveSeed("DifferentWorld", out _);
            Assert.IsFalse(wasRandText);
            Assert.AreEqual(textA, textB, "Identical seed strings must hash deterministically like Minecraft.");
            Assert.AreNotEqual(textA, textC, "Different seed strings must hash differently.");
        }

        [Test]
        public void StorageChestModel_Supports4To16Slots_Stacking_QuickStack_TakeAll_AndPersistenceRoundtrip()
        {
            ItemDataSO wood = ScriptableObject.CreateInstance<ItemDataSO>();
            wood.itemId = "TestWood";
            wood.displayName = "Test Wood";
            wood.maxStack = 10;
            ItemDataSO fiber = ScriptableObject.CreateInstance<ItemDataSO>();
            fiber.itemId = "TestFiber";
            fiber.displayName = "Test Fiber";
            fiber.maxStack = 20;

            try
            {
                var raftChest = new StorageChestModel(4);
                Assert.AreEqual(4, raftChest.SlotCount);
                Assert.IsTrue(raftChest.IsEmpty);

                var boatChest = new StorageChestModel(12);
                Assert.AreEqual(12, boatChest.SlotCount);

                var baseChest = new StorageChestModel(16);
                Assert.AreEqual(16, baseChest.SlotCount);

                var inv = new InventoryModel(12);
                inv.AddItem(wood, 8);
                inv.AddItem(fiber, 5);

                Assert.IsTrue(baseChest.DepositFromInventory(inv, 0, out _));
                Assert.AreEqual(8, baseChest.GetSlot(0).count);
                Assert.AreEqual(0, inv.CountOf(wood));

                // Quick-stack matching item only
                inv.AddItem(wood, 4);
                int stacked = baseChest.QuickStackFromInventory(inv);
                Assert.AreEqual(4, stacked);
                Assert.AreEqual(10, baseChest.GetSlot(0).count);
                Assert.AreEqual(2, baseChest.GetSlot(1).count);
                Assert.AreEqual(5, inv.CountOf(fiber), "QuickStack must NOT pull unmatched items.");

                // Save/Restore roundtrip
                var saved = new List<SavedSlotData>();
                baseChest.ExportSlots(saved);
                var lookup = new Dictionary<string, ItemDataSO>
                {
                    { wood.itemId, wood },
                    { fiber.itemId, fiber }
                };
                var restored = new StorageChestModel(16);
                restored.RestoreSlots(saved, lookup);
                Assert.AreEqual(10, restored.GetSlot(0).count);
                Assert.AreEqual(2, restored.GetSlot(1).count);

                // TakeAll pulls back cleanly
                int taken = restored.TakeAllToInventory(inv);
                Assert.AreEqual(12, taken);
                Assert.IsTrue(restored.IsEmpty);
                Assert.AreEqual(12, inv.CountOf(wood));
            }
            finally
            {
                Object.DestroyImmediate(wood);
                Object.DestroyImmediate(fiber);
            }
        }

        [Test]
        public void WaterWaveSampler_SmoothContinuousHeightAndUpwardNormal()
        {
            float h0 = WaterWaveSampler.SampleWaveHeight(12f, -34f, 1.5f);
            float h1 = WaterWaveSampler.SampleWaveHeight(12.2f, -34f, 1.5f);
            Assert.Less(Mathf.Abs(h0), 0.35f, "Gerstner ocean wave height should stay realistically bounded.");
            Assert.Less(Mathf.Abs(h1 - h0), 0.05f, "Adjacent ocean wave samples must be continuous.");

            Vector3 n = WaterWaveSampler.SampleWaveNormal(12f, -34f, 1.5f);
            Assert.Greater(n.y, 0.90f, "Ocean wave normal must point cleanly upward.");
            Assert.AreEqual(1f, n.magnitude, 0.01f);
        }

        [Test]
        public void BoatCatalog_HasWoodenRaftAndExplorerSailboat_WithFbxIconsRecipesAndSaveJsonRoundtrip()
        {
            ItemDataSO raft = AssetDatabase.LoadAssetAtPath<ItemDataSO>("Assets/_Project/Config/Items/Item_WoodenRaft.asset");
            ItemDataSO sail = AssetDatabase.LoadAssetAtPath<ItemDataSO>("Assets/_Project/Config/Items/Item_ExplorerSailboat.asset");
            Assert.IsNotNull(raft, "Missing Item_WoodenRaft.asset");
            Assert.IsNotNull(sail, "Missing Item_ExplorerSailboat.asset");
            Assert.AreEqual(ItemCategory.Deployable, raft.category);
            Assert.AreEqual(BoatKind.WoodenRaft, raft.deployBoatKind);
            Assert.AreEqual(ItemCategory.Deployable, sail.category);
            Assert.AreEqual(BoatKind.ExplorerSailboat, sail.deployBoatKind);
            Assert.IsNotNull(raft.itemMesh);
            Assert.IsNotNull(sail.itemMesh);
            Assert.IsNotNull(raft.icon);
            Assert.IsNotNull(sail.icon);
            Assert.AreNotEqual(ItemGripPose.Open, ItemGripResolver.Resolve(raft));
            Assert.AreNotEqual(ItemGripPose.Open, ItemGripResolver.Resolve(sail));

            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Meshes/Boats/BOAT_WoodenRaft.fbx"));
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/Meshes/Boats/BOAT_ExplorerSailboat.fbx"));
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Boats/Boat_WoodenRaft.prefab"));
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Boats/Boat_ExplorerSailboat.prefab"));

            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<CraftingRecipeSO>("Assets/_Project/Config/Recipes/Recipe_189_WoodenRaft.asset"));
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<CraftingRecipeSO>("Assets/_Project/Config/Recipes/Recipe_190_ExplorerSailboat.asset"));

            var data = new EmberIsleSaveData { worldSeed = 88112233 };
            data.placedBoats.Add(new SavedBoatData
            {
                boatKind = (int)BoatKind.ExplorerSailboat,
                boatId = "boat_test_01",
                worldPosition = new Vector3(120f, 0f, -240f),
                rotation = Quaternion.Euler(0f, 45f, 0f),
                bowTorchLit = true,
                chestSlots = new List<SavedSlotData> { new SavedSlotData { itemId = "WoodLog", count = 5, durability = 0f } }
            });
            data.savedChests.Add(new SavedChestData
            {
                chestKey = "chest_starter_cove",
                worldPosition = new Vector3(4.8f, 1.5f, -90.6f),
                slotCount = 16,
                slots = new List<SavedSlotData> { new SavedSlotData { itemId = "PlantFiber", count = 8, durability = 0f } }
            });
            string json = JsonUtility.ToJson(data);
            EmberIsleSaveData back = JsonUtility.FromJson<EmberIsleSaveData>(json);
            Assert.AreEqual(88112233, back.worldSeed);
            Assert.AreEqual(1, back.placedBoats.Count);
            Assert.AreEqual("boat_test_01", back.placedBoats[0].boatId);
            Assert.IsTrue(back.placedBoats[0].bowTorchLit);
            Assert.AreEqual(1, back.savedChests.Count);
            Assert.AreEqual("chest_starter_cove", back.savedChests[0].chestKey);
        }
    }
}
