using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Tests.EditMode
{
    public sealed class Stage3ExpansionTests
    {
        [Test]
        public void CropGrowthModel_WateringDoublesGrowthRate_AndResetsCleanly()
        {
            var model = new CropGrowthModel();
            model.Plant(40f);
            Assert.IsTrue(model.IsPlanted);
            Assert.IsFalse(model.IsWatered);

            model.Tick(10f);
            Assert.AreEqual(0.25f, model.Progress, 0.001f);

            Assert.IsTrue(model.Water());
            Assert.IsFalse(model.Water(), "Cannot water twice.");
            model.Tick(15f); // 15s * 2x = 30s -> total 40s (100%)
            Assert.IsTrue(model.IsMature);
            Assert.AreEqual(1f, model.Progress, 0.001f);

            model.Reset();
            Assert.IsFalse(model.IsPlanted);
            Assert.IsFalse(model.IsWatered);
        }

        [Test]
        public void FishingRegionResolver_MapsLagoonToPerch_AndOceanShoresToTrout()
        {
            Assert.AreEqual("LagoonPerch", FishingRegionResolver.ResolveFishId(RegionId.EmeraldLagoon));
            Assert.AreEqual("CoastalTrout", FishingRegionResolver.ResolveFishId(RegionId.CastawayCove));
            Assert.AreEqual("CoastalTrout", FishingRegionResolver.ResolveFishId(RegionId.ShipwreckReef));
        }

        [Test]
        public void TrapDurabilityModel_FourCharges_RearmAndRepairCycle()
        {
            var trap = new TrapDurabilityModel(4);
            Assert.IsTrue(trap.IsArmed);
            Assert.AreEqual(4, trap.RemainingCharges);

            for (int i = 0; i < 3; i++)
            {
                Assert.IsTrue(trap.TryTrigger(out bool broke));
                Assert.IsFalse(broke);
                Assert.IsFalse(trap.IsArmed);
                Assert.IsTrue(trap.TryRearm());
            }

            Assert.IsTrue(trap.TryTrigger(out bool brokeFinal));
            Assert.IsTrue(brokeFinal);
            Assert.IsTrue(trap.IsBroken);
            Assert.IsFalse(trap.TryRearm());

            trap.Repair();
            Assert.IsFalse(trap.IsBroken);
            Assert.IsTrue(trap.IsArmed);
            Assert.AreEqual(4, trap.RemainingCharges);
        }

        [Test]
        public void BlueprintProgressModel_TracksIncrementalContributionToCompletion()
        {
            ItemDataSO wood = ScriptableObject.CreateInstance<ItemDataSO>();
            wood.displayName = "Wood Log";
            ItemDataSO flint = ScriptableObject.CreateInstance<ItemDataSO>();
            flint.displayName = "Flint Stone";

            var bp = new BlueprintProgressModel(new[]
            {
                new IngredientAmount { item = wood, count = 2 },
                new IngredientAmount { item = flint, count = 1 }
            });

            Assert.IsFalse(bp.IsComplete);
            Assert.AreEqual(3, bp.TotalRequired);
            Assert.AreEqual(wood, bp.GetNextMissingItem());

            Assert.IsTrue(bp.TryContribute(wood));
            Assert.IsTrue(bp.TryContribute(wood));
            Assert.IsFalse(bp.TryContribute(wood), "Cannot over-contribute satisfied ingredient.");
            Assert.AreEqual(flint, bp.GetNextMissingItem());

            Assert.IsTrue(bp.TryContribute(flint));
            Assert.IsTrue(bp.IsComplete);
            Assert.AreEqual(1f, bp.Progress, 0.001f);

            UnityEngine.Object.DestroyImmediate(wood);
            UnityEngine.Object.DestroyImmediate(flint);
        }

        [Test]
        public void CatalogCountsAndAll33ItemAssets_FollowOneToOneMeshInvariant()
        {
            Assert.GreaterOrEqual(Enum.GetValues(typeof(ItemMeshShape)).Length, 33);
            Assert.GreaterOrEqual(Enum.GetValues(typeof(BuildPieceType)).Length, 13);

            string[] guids = AssetDatabase.FindAssets("t:ItemDataSO", new[] { "Assets/_Project/Config/Items" });
            Assert.GreaterOrEqual(guids.Length, 33, "Expected all 33 ItemDataSO assets.");

            var seenShapes = new HashSet<ItemMeshShape>();
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                ItemDataSO item = AssetDatabase.LoadAssetAtPath<ItemDataSO>(path);
                Assert.IsNotNull(item, $"Failed to load {path}");
                Assert.IsTrue(seenShapes.Add(item.meshShape), $"Duplicate ItemMeshShape {item.meshShape} on {item.itemId}");
                Assert.IsNotNull(item.itemMesh, $"Missing 3D itemMesh on {item.itemId}");
                Assert.IsNotNull(item.worldPrefab, $"Missing worldPrefab on {item.itemId}");
                Assert.IsNotNull(item.viewmodelPrefab, $"Missing viewmodelPrefab on {item.itemId}");
            }
        }

        [Test]
        public void FishingRegionResolver_WeightedTable_CoversAll52SpeciesAcrossRegionsDepthAndNight()
        {
            string[] expectedAll = FishingRegionResolver.GetAllCatchableIds();
            Assert.AreEqual(52, expectedAll.Length, "Expected 2 base + 50 Batch 3 catchable seafood species.");

            var seen = new HashSet<string>();
            RegionId[] regions = { RegionId.CastawayCove, RegionId.EmeraldLagoon, RegionId.ShipwreckReef, RegionId.SignalCliffs };
            bool[] depths = { false, true };
            bool[] nights = { false, true };

            for (int r = 0; r < regions.Length; r++)
            {
                for (int d = 0; d < depths.Length; d++)
                {
                    for (int n = 0; n < nights.Length; n++)
                    {
                        for (int step = 0; step < 40; step++)
                        {
                            float roll = step / 40f;
                            string id = FishingRegionResolver.ResolveWeightedCatchId(regions[r], depths[d], nights[n], 0.25f, roll);
                            Assert.IsFalse(string.IsNullOrEmpty(id));
                            seen.Add(id);
                        }
                    }
                }
            }

            for (int i = 0; i < expectedAll.Length; i++)
            {
                Assert.IsTrue(seen.Contains(expectedAll[i]), $"Catchable species '{expectedAll[i]}' is unreachable in FishingRegionResolver weighted tables.");
            }
        }

        [Test]
        public void CookingPotModel_AcceptsFuelIngredientsSpices_MatchesRecipe_AndProducesDish()
        {
            ItemDataSO fuel = ScriptableObject.CreateInstance<ItemDataSO>();
            fuel.itemId = "WoodLog"; fuel.displayName = "Wood Log"; fuel.isCampfireFuel = true; fuel.fuelBurnSeconds = 35f; fuel.maxStack = 20;
            ItemDataSO fish = ScriptableObject.CreateInstance<ItemDataSO>();
            fish.itemId = "SpinyLobster"; fish.displayName = "Spiny Lobster"; fish.maxStack = 15;
            ItemDataSO spice = ScriptableObject.CreateInstance<ItemDataSO>();
            spice.itemId = "EmberSpiceRub"; spice.displayName = "Ember Spice Rub"; spice.isCookingSpice = true; spice.maxStack = 30;
            ItemDataSO dish = ScriptableObject.CreateInstance<ItemDataSO>();
            dish.itemId = "GarlicButterLobster"; dish.displayName = "Garlic Butter Lobster"; dish.isFood = true; dish.maxStack = 10;

            CraftingRecipeSO rec = ScriptableObject.CreateInstance<CraftingRecipeSO>();
            rec.recipeId = "Test_PotDish";
            rec.outputItem = dish;
            rec.outputCount = 1;
            rec.requiredStation = CraftingStationType.CookingPot;
            rec.ingredients = new[]
            {
                new IngredientAmount { item = fish, count = 1 },
                new IngredientAmount { item = spice, count = 1 }
            };

            try
            {
                var pot = new CookingPotModel();
                Assert.IsTrue(pot.TryInsertAuto(fuel, 1));
                Assert.IsTrue(pot.TryInsertAuto(fish, 1));
                Assert.IsTrue(pot.TryInsertAuto(spice, 1));
                Assert.AreEqual(fuel, pot.FuelSlot.item);
                Assert.AreEqual(fish, pot.GetIngredientSlot(0).item);
                Assert.AreEqual(spice, pot.GetSpiceSlot(0).item);

                Assert.AreEqual(rec, pot.EvaluateMatchedRecipe(new[] { rec }));
                Assert.IsTrue(pot.TryStartCook(new[] { rec }, out _, 4.0f));
                Assert.IsTrue(pot.IsCooking);
                Assert.Greater(pot.FuelRemainingSeconds, 20f);

                pot.Tick(4.5f, out ItemDataSO completed, out int count);
                Assert.AreEqual(dish, completed);
                Assert.AreEqual(1, count);
                Assert.AreEqual(dish, pot.OutputSlot.item);
                Assert.AreEqual(dish, pot.TakeOutput().item);
                Assert.IsTrue(pot.OutputSlot.IsEmpty);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(fuel);
                UnityEngine.Object.DestroyImmediate(fish);
                UnityEngine.Object.DestroyImmediate(spice);
                UnityEngine.Object.DestroyImmediate(dish);
                UnityEngine.Object.DestroyImmediate(rec);
            }
        }
    }
}
