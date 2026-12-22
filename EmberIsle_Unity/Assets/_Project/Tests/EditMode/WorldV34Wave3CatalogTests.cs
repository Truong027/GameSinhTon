using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Tests.EditMode
{
    public class WorldV34Wave3CatalogTests
    {
        [Test]
        public void Wave3_V34c_Full335ItemCatalog_All70NewItems_RodsBaitsAndSpecialties()
        {
            string[] itemGuids = AssetDatabase.FindAssets("t:ItemDataSO", new[] { "Assets/_Project/Config/Items" });
            Assert.GreaterOrEqual(itemGuids.Length, 335, "Expected >= 335 ItemDataSO assets after v34c.");

            string[] recGuids = AssetDatabase.FindAssets("t:CraftingRecipeSO", new[] { "Assets/_Project/Config/Recipes" });
            Assert.GreaterOrEqual(recGuids.Length, 255, "Expected >= 255 CraftingRecipeSO assets after v34c.");

            var specCounts = new Dictionary<ToolSpecialtyKind, int>();
            int rodCount = 0;
            int baitCount = 0;

            for (int i = 0; i < itemGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(itemGuids[i]);
                var item = AssetDatabase.LoadAssetAtPath<ItemDataSO>(path);
                Assert.IsNotNull(item, $"Null ItemDataSO at {path}");
                Assert.IsNotNull(item.itemMesh, $"Missing itemMesh on {item.itemId}");
                Assert.IsNotNull(item.worldPrefab, $"Missing worldPrefab on {item.itemId}");
                Assert.IsNotNull(item.viewmodelPrefab, $"Missing viewmodelPrefab on {item.itemId}");
                Assert.IsNotNull(item.icon, $"Missing baked icon on {item.itemId}");

                if (item.toolSpecialty != ToolSpecialtyKind.None)
                {
                    specCounts.TryGetValue(item.toolSpecialty, out int c);
                    specCounts[item.toolSpecialty] = c + 1;
                }
                if (item.isFishingRod)
                {
                    rodCount++;
                    Assert.IsNotNull(item.viewmodelPrefab.transform.Find("RodTipSocket"),
                        $"Fishing rod '{item.itemId}' viewmodel prefab missing RodTipSocket.");
                }
                if (item.isFishingBait)
                {
                    baitCount++;
                    Assert.Greater(item.baitLuckBonus, 0f, $"Bait '{item.itemId}' must grant positive baitLuckBonus.");
                }
            }

            Assert.AreEqual(5, rodCount, "Expected 5 total Fishing Rods (1 base + 4 upgraded).");
            Assert.AreEqual(6, baitCount, "Expected 6 Fishing Baits & Lures.");
            Assert.GreaterOrEqual(specCounts[ToolSpecialtyKind.Shovel], 8, "Expected >= 8 Shovels.");
            Assert.GreaterOrEqual(specCounts[ToolSpecialtyKind.Shears], 6, "Expected >= 6 Shears.");
            Assert.GreaterOrEqual(specCounts[ToolSpecialtyKind.Sickle], 7, "Expected >= 7 Sickles.");
            Assert.GreaterOrEqual(specCounts[ToolSpecialtyKind.Hoe], 7, "Expected >= 7 Hoes.");
            Assert.GreaterOrEqual(specCounts[ToolSpecialtyKind.Hammer], 7, "Expected >= 7 Hammers.");
            Assert.GreaterOrEqual(specCounts[ToolSpecialtyKind.Saw], 6, "Expected >= 6 Saws.");
            Assert.GreaterOrEqual(specCounts[ToolSpecialtyKind.Chisel], 6, "Expected >= 6 Chisels.");
            Assert.GreaterOrEqual(specCounts[ToolSpecialtyKind.Axe], 9, "Expected >= 9 Axes.");
            Assert.GreaterOrEqual(specCounts[ToolSpecialtyKind.Pickaxe], 9, "Expected >= 9 Pickaxes.");
        }
    }
}
