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
    }
}
