using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Tests.EditMode
{
    public class CatalogIntegrityTests
    {
        private const string ItemsFolder = "Assets/_Project/Config/Items";
        private const string RecipesFolder = "Assets/_Project/Config/Recipes";

        [Test]
        public void CatalogBatch1_HasAtLeast83Items_And54Recipes_AllWith1To1PbrMeshesAndPrefabs()
        {
            string[] itemGuids = AssetDatabase.FindAssets("t:ItemDataSO", new[] { ItemsFolder });
            Assert.GreaterOrEqual(itemGuids.Length, 83, "Expected >= 83 ItemDataSO assets after Batch 1.");

            var seenIds = new HashSet<string>();
            for (int i = 0; i < itemGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(itemGuids[i]);
                var item = AssetDatabase.LoadAssetAtPath<ItemDataSO>(path);
                Assert.IsNotNull(item, $"Failed to load ItemDataSO at {path}");
                Assert.IsFalse(string.IsNullOrEmpty(item.itemId), $"Empty itemId on {path}");
                Assert.IsTrue(seenIds.Add(item.itemId), $"Duplicate itemId '{item.itemId}' at {path}");

                Assert.IsNotNull(item.itemMesh, $"Missing itemMesh for '{item.itemId}'");
                Assert.GreaterOrEqual(item.itemMesh.vertexCount, 12, $"itemMesh too sparse for '{item.itemId}'");
                Assert.IsNotNull(item.itemMesh.uv, $"Missing UVs for '{item.itemId}'");
                Assert.Greater(item.itemMesh.uv.Length, 0, $"Empty UVs for '{item.itemId}'");
                Assert.IsNotNull(item.itemMesh.normals, $"Missing normals for '{item.itemId}'");
                Assert.Greater(item.itemMesh.normals.Length, 0, $"Empty normals for '{item.itemId}'");
                Assert.IsNotNull(item.itemMesh.tangents, $"Missing tangents for '{item.itemId}'");
                Assert.Greater(item.itemMesh.tangents.Length, 0, $"Empty tangents for '{item.itemId}'");

                Assert.IsNotNull(item.worldPrefab, $"Missing worldPrefab for '{item.itemId}'");
                Assert.IsNotNull(item.viewmodelPrefab, $"Missing viewmodelPrefab for '{item.itemId}'");

                var worldMr = item.worldPrefab.GetComponentInChildren<MeshRenderer>();
                Assert.IsNotNull(worldMr, $"Missing MeshRenderer on worldPrefab for '{item.itemId}'");
                Material[] mats = worldMr.sharedMaterials;
                Assert.IsNotNull(mats);
                Assert.Greater(mats.Length, 0, $"No materials on worldPrefab for '{item.itemId}'");
                for (int m = 0; m < mats.Length; m++)
                {
                    Material mat = mats[m];
                    Assert.IsNotNull(mat, $"Null material slot {m} on '{item.itemId}'");
                    string shaderName = mat.shader != null ? mat.shader.name : string.Empty;
                    bool validShader = shaderName == "Universal Render Pipeline/Lit" || shaderName.StartsWith("EmberIsle/");
                    Assert.IsTrue(validShader, $"Unexpected shader '{shaderName}' on '{item.itemId}'");
                    Assert.IsNotNull(mat.GetTexture("_BumpMap"), $"Missing _BumpMap on material '{mat.name}' for '{item.itemId}'");
                }
            }

            string[] recipeGuids = AssetDatabase.FindAssets("t:CraftingRecipeSO", new[] { RecipesFolder });
            Assert.GreaterOrEqual(recipeGuids.Length, 54, "Expected >= 54 CraftingRecipeSO assets after Batch 1.");

            for (int i = 0; i < recipeGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(recipeGuids[i]);
                var rec = AssetDatabase.LoadAssetAtPath<CraftingRecipeSO>(path);
                Assert.IsNotNull(rec, $"Failed to load CraftingRecipeSO at {path}");
                Assert.IsNotNull(rec.outputItem, $"Missing outputItem on recipe '{path}'");
                Assert.Greater(rec.outputCount, 0, $"outputCount must be > 0 on recipe '{path}'");
                Assert.IsNotNull(rec.ingredients, $"Null ingredients array on recipe '{path}'");
                Assert.Greater(rec.ingredients.Length, 0, $"Empty ingredients on recipe '{path}'");
            }
        }

        [Test]
        public void CatalogBatch2_HasAtLeast133Items_And88Recipes_And15CropPlotEntries()
        {
            string[] itemGuids = AssetDatabase.FindAssets("t:ItemDataSO", new[] { ItemsFolder });
            Assert.GreaterOrEqual(itemGuids.Length, 133, "Expected >= 133 ItemDataSO assets after Batch 2.");

            var seenIds = new HashSet<string>();
            var seenShapes = new HashSet<ItemMeshShape>();
            for (int i = 0; i < itemGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(itemGuids[i]);
                var item = AssetDatabase.LoadAssetAtPath<ItemDataSO>(path);
                Assert.IsNotNull(item, $"Failed to load ItemDataSO at {path}");
                Assert.IsTrue(seenIds.Add(item.itemId), $"Duplicate itemId '{item.itemId}'");
                Assert.IsTrue(seenShapes.Add(item.meshShape), $"Duplicate meshShape '{item.meshShape}' on '{item.itemId}'");

                if (item.isFood)
                {
                    Assert.IsTrue(item.nutritionBonusHp > 0f || item.nutritionBonusStamina > 0f, $"Food '{item.itemId}' must grant HP or Stamina nutrition.");
                    Assert.Greater(item.nutritionDurationSeconds, 0f, $"Food '{item.itemId}' must have positive nutritionDurationSeconds.");
                }
                if (item.isCookable)
                {
                    Assert.IsNotNull(item.cookedOutput, $"Cookable item '{item.itemId}' is missing cookedOutput.");
                }

                var worldMr = item.worldPrefab != null ? item.worldPrefab.GetComponentInChildren<MeshRenderer>() : null;
                Assert.IsNotNull(worldMr, $"Missing MeshRenderer on worldPrefab for '{item.itemId}'");
                Material[] mats = worldMr.sharedMaterials;
                for (int m = 0; m < mats.Length; m++)
                {
                    Material mat = mats[m];
                    Assert.IsNotNull(mat);
                    if (mat.shader != null && mat.shader.name == "Universal Render Pipeline/Lit")
                    {
                        Assert.IsNotNull(mat.GetTexture("_MetallicGlossMap"), $"Missing _MetallicGlossMap on URP Lit material '{mat.name}' for '{item.itemId}'");
                    }
                }
            }

            string[] recipeGuids = AssetDatabase.FindAssets("t:CraftingRecipeSO", new[] { RecipesFolder });
            Assert.GreaterOrEqual(recipeGuids.Length, 88, "Expected >= 88 CraftingRecipeSO assets after Batch 2.");

            for (int i = 0; i < recipeGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(recipeGuids[i]);
                var rec = AssetDatabase.LoadAssetAtPath<CraftingRecipeSO>(path);
                Assert.IsNotNull(rec);
                Assert.IsNotNull(rec.outputItem);
                Assert.Greater(rec.outputCount, 0);
                Assert.IsNotNull(rec.ingredients);
                Assert.GreaterOrEqual(rec.ingredients.Length, 1);
                Assert.LessOrEqual(rec.ingredients.Length, 4);
                for (int k = 0; k < rec.ingredients.Length; k++)
                {
                    Assert.IsNotNull(rec.ingredients[k].item, $"Null ingredient[{k}] on recipe '{path}'");
                    Assert.Greater(rec.ingredients[k].count, 0, $"Non-positive count[{k}] on recipe '{path}'");
                }
            }

            // Inspect CropPlot build piece via SerializedObject so EditMode avoids depending on EmberIsle.Gameplay
            string[] bpGuids = AssetDatabase.FindAssets("t:BuildPieceDataSO", new[] { "Assets/_Project/Config/BuildPieces" });
            BuildPieceDataSO cropPlotBp = null;
            for (int i = 0; i < bpGuids.Length; i++)
            {
                var bp = AssetDatabase.LoadAssetAtPath<BuildPieceDataSO>(AssetDatabase.GUIDToAssetPath(bpGuids[i]));
                if (bp != null && bp.pieceType == BuildPieceType.CropPlot)
                {
                    cropPlotBp = bp;
                    break;
                }
            }
            Assert.IsNotNull(cropPlotBp, "CropPlot BuildPieceDataSO missing.");
            Assert.IsNotNull(cropPlotBp.placedPrefab, "CropPlot placedPrefab missing.");

            MonoBehaviour cropComp = null;
            MonoBehaviour[] behaviours = cropPlotBp.placedPrefab.GetComponents<MonoBehaviour>();
            for (int i = 0; i < behaviours.Length; i++)
            {
                if (behaviours[i] != null && behaviours[i].GetType().Name == "CropPlotStation")
                {
                    cropComp = behaviours[i];
                    break;
                }
            }
            Assert.IsNotNull(cropComp, "CropPlotStation component missing on CropPlot prefab.");

            var so = new SerializedObject(cropComp);
            SerializedProperty cropsProp = so.FindProperty("_crops");
            Assert.IsNotNull(cropsProp, "_crops property missing on CropPlotStation.");
            Assert.GreaterOrEqual(cropsProp.arraySize, 15, "CropPlotStation must support >= 15 crops after Batch 2.");

            var seenSeeds = new HashSet<Object>();
            for (int i = 0; i < cropsProp.arraySize; i++)
            {
                SerializedProperty entry = cropsProp.GetArrayElementAtIndex(i);
                var seedObj = entry.FindPropertyRelative("seedItem").objectReferenceValue as ItemDataSO;
                var harvestObj = entry.FindPropertyRelative("harvestItem").objectReferenceValue as ItemDataSO;
                float growSec = entry.FindPropertyRelative("growSeconds").floatValue;
                int yieldCount = entry.FindPropertyRelative("harvestYield").intValue;

                Assert.IsNotNull(seedObj, $"Null seedItem at _crops[{i}]");
                Assert.IsTrue(seedObj.isCropSeed, $"seedItem '{seedObj.itemId}' at _crops[{i}] must have isCropSeed = true.");
                Assert.IsTrue(seenSeeds.Add(seedObj), $"Duplicate seedItem '{seedObj.itemId}' at _crops[{i}]");
                Assert.IsNotNull(harvestObj, $"Null harvestItem at _crops[{i}]");
                Assert.Greater(growSec, 0f, $"growSeconds <= 0 at _crops[{i}]");
                Assert.GreaterOrEqual(yieldCount, 1, $"harvestYield < 1 at _crops[{i}]");
            }
        }
    }
}
