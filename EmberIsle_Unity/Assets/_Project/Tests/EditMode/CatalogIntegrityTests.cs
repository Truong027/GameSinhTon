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

        [Test]
        public void CatalogItems_AllHaveBaked3DSpriteIcons_WithValidTransparencyAndBrightness()
        {
            string[] itemGuids = AssetDatabase.FindAssets("t:ItemDataSO", new[] { ItemsFolder });
            Assert.GreaterOrEqual(itemGuids.Length, 133, "Expected >= 133 ItemDataSO assets.");

            var probeTex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                for (int i = 0; i < itemGuids.Length; i++)
                {
                    string path = AssetDatabase.GUIDToAssetPath(itemGuids[i]);
                    var item = AssetDatabase.LoadAssetAtPath<ItemDataSO>(path);
                    Assert.IsNotNull(item, $"Failed to load ItemDataSO at {path}");
                    Assert.IsNotNull(item.icon, $"Missing baked 3D icon sprite on '{item.itemId}'");

                    string iconAssetPath = AssetDatabase.GetAssetPath(item.icon);
                    Assert.IsTrue(iconAssetPath.StartsWith("Assets/_Project/Art/UI/ItemIcons/Icon_"),
                        $"Unexpected icon path '{iconAssetPath}' on '{item.itemId}'");
                    Assert.AreEqual(256, item.icon.texture.width, $"Expected 256px width on '{item.itemId}' icon.");
                    Assert.AreEqual(256, item.icon.texture.height, $"Expected 256px height on '{item.itemId}' icon.");

                    byte[] pngBytes = System.IO.File.ReadAllBytes(System.IO.Path.GetFullPath(iconAssetPath));
                    Assert.IsTrue(probeTex.LoadImage(pngBytes), $"Failed to decode PNG bytes at {iconAssetPath}");
                    Color32[] px = probeTex.GetPixels32();
                    Assert.AreEqual(256 * 256, px.Length);

                    Assert.Less(px[0].a, 12, $"Bottom-left corner not transparent on '{item.itemId}'");
                    Assert.Less(px[255].a, 12, $"Bottom-right corner not transparent on '{item.itemId}'");
                    Assert.Less(px[255 * 256].a, 12, $"Top-left corner not transparent on '{item.itemId}'");
                    Assert.Less(px[256 * 256 - 1].a, 12, $"Top-right corner not transparent on '{item.itemId}'");

                    int visibleCount = 0;
                    double lumaSum = 0d;
                    for (int p = 0; p < px.Length; p++)
                    {
                        if (px[p].a < 25) continue;
                        visibleCount++;
                        lumaSum += (0.2126 * px[p].r + 0.7152 * px[p].g + 0.0722 * px[p].b) / 255.0;
                    }

                    float coverage = visibleCount / (float)px.Length;
                    Assert.GreaterOrEqual(coverage, 0.02f, $"Icon silhouette too tiny/blank ({coverage:P1}) on '{item.itemId}'");
                    Assert.LessOrEqual(coverage, 0.90f, $"Icon silhouette overfills canvas ({coverage:P1}) on '{item.itemId}'");

                    double meanLuma = lumaSum / System.Math.Max(1, visibleCount);
                    Assert.GreaterOrEqual(meanLuma, 0.07d, $"Icon too dark/black (mean luma={meanLuma:F3}) on '{item.itemId}'");
                }
            }
            finally
            {
                Object.DestroyImmediate(probeTex);
            }
        }

        [Test]
        public void Batch1CoreTools_All26UseImportedBlenderFbxMeshes()
        {
            string[] ids =
            {
                "StoneAxe", "StonePickaxe", "Torch", "HuntingBow", "WoodArrow", "FishingRod",
                "CopperAxe", "IronAxe", "SteelAxe", "CopperPickaxe", "IronPickaxe", "SteelPickaxe",
                "FlintKnife", "CopperSword", "IronSword", "SteelMachete",
                "WoodSpear", "IronSpear", "ObsidianSpear",
                "CopperHoe", "IronShovel", "RepairHammer",
                "CompositeBow", "IronArrow", "SteelArrow", "FireArrow"
            };

            for (int i = 0; i < ids.Length; i++)
            {
                string id = ids[i];
                string itemPath = $"{ItemsFolder}/Item_{id}.asset";
                ItemDataSO item = AssetDatabase.LoadAssetAtPath<ItemDataSO>(itemPath);
                Assert.IsNotNull(item, $"Missing ItemDataSO at {itemPath}");
                Assert.IsNotNull(item.itemMesh, $"Missing itemMesh on '{id}'");

                string expectedFbxPath = $"Assets/_Project/Art/Meshes/Items/PROP_{id}.fbx";
                Assert.AreEqual(expectedFbxPath, AssetDatabase.GetAssetPath(item.itemMesh),
                    $"'{id}' should use imported Blender FBX mesh at {expectedFbxPath}");

                Assert.IsNotNull(item.worldPrefab, $"Missing worldPrefab on '{id}'");
                Assert.IsNotNull(item.viewmodelPrefab, $"Missing viewmodelPrefab on '{id}'");
                MeshFilter worldMf = item.worldPrefab.GetComponentInChildren<MeshFilter>(true);
                MeshFilter vmMf = item.viewmodelPrefab.GetComponentInChildren<MeshFilter>(true);
                Assert.IsNotNull(worldMf);
                Assert.IsNotNull(vmMf);
                Assert.AreEqual(item.itemMesh, worldMf.sharedMesh, $"World prefab mesh mismatch on '{id}'");
                Assert.AreEqual(item.itemMesh, vmMf.sharedMesh, $"Viewmodel prefab mesh mismatch on '{id}'");

                MeshRenderer worldMr = item.worldPrefab.GetComponentInChildren<MeshRenderer>(true);
                Assert.IsNotNull(worldMr);
                Material[] mats = worldMr.sharedMaterials;
                Assert.Greater(mats.Length, 0, $"No materials on '{id}'");
                for (int m = 0; m < mats.Length; m++)
                {
                    Material mat = mats[m];
                    Assert.IsNotNull(mat, $"Null material slot {m} on '{id}'");
                    Assert.AreEqual("Universal Render Pipeline/Lit", mat.shader != null ? mat.shader.name : string.Empty,
                        $"Prop '{id}' material '{mat.name}' should use URP/Lit.");
                    Assert.IsNotNull(mat.GetTexture("_BumpMap"), $"Missing _BumpMap on '{mat.name}' for '{id}'");
                    Assert.IsNotNull(mat.GetTexture("_MetallicGlossMap"), $"Missing _MetallicGlossMap on '{mat.name}' for '{id}'");
                }
            }
        }

        [Test]
        public void Batch2Resources_All36UseImportedBlenderFbxMeshes()
        {
            string[] ids =
            {
                // Group A — Woods & Forest Byproducts (11)
                "WoodLog", "StickBundle", "PlantFiber", "OakLog", "BirchLog", "CedarLog",
                "Driftwood", "Charcoal", "TreeResin", "WoodPlank", "HardwoodPlank",
                // Group B — Stones, Ores, Minerals & Gems (18)
                "FlintStone", "IronOre", "Cobblestone", "Limestone", "Granite", "Basalt",
                "Obsidian", "Clay", "SandPile", "Coal", "CopperOre", "SilverOre",
                "GoldOre", "Sulfur", "SaltCrystal", "Quartz", "EmeraldGem", "RubyGem",
                // Group C — Smelted Ingots & Fasteners (7)
                "IronIngot", "CopperIngot", "BronzeIngot", "SteelIngot", "SilverIngot", "GoldIngot", "IronNails"
            };

            Assert.AreEqual(36, ids.Length, "Expected exactly 36 Batch 2 resource prop IDs.");

            for (int i = 0; i < ids.Length; i++)
            {
                string id = ids[i];
                string itemPath = $"{ItemsFolder}/Item_{id}.asset";
                ItemDataSO item = AssetDatabase.LoadAssetAtPath<ItemDataSO>(itemPath);
                Assert.IsNotNull(item, $"Missing ItemDataSO at {itemPath}");
                Assert.IsNotNull(item.itemMesh, $"Missing itemMesh on '{id}'");

                string expectedFbxPath = $"Assets/_Project/Art/Meshes/Items/PROP_{id}.fbx";
                Assert.AreEqual(expectedFbxPath, AssetDatabase.GetAssetPath(item.itemMesh),
                    $"'{id}' should use imported Blender FBX mesh at {expectedFbxPath}");

                string legacyAssetPath = System.IO.Path.GetFullPath($"Assets/_Project/Art/Meshes/Mesh_Item_{id}.asset");
                Assert.IsFalse(System.IO.File.Exists(legacyAssetPath),
                    $"Legacy procedural mesh should be deleted for '{id}': {legacyAssetPath}");

                int triCount = item.itemMesh.triangles.Length / 3;
                Assert.GreaterOrEqual(triCount, 120, $"Batch 2 FBX '{id}' triCount too low ({triCount}).");
                Assert.LessOrEqual(triCount, 1400, $"Batch 2 FBX '{id}' triCount exceeds mid-poly budget ({triCount}).");

                Assert.IsNotNull(item.worldPrefab, $"Missing worldPrefab on '{id}'");
                Assert.IsNotNull(item.viewmodelPrefab, $"Missing viewmodelPrefab on '{id}'");
                Assert.IsNotNull(item.icon, $"Missing baked 256x256 icon on '{id}'");

                MeshFilter worldMf = item.worldPrefab.GetComponentInChildren<MeshFilter>(true);
                MeshFilter vmMf = item.viewmodelPrefab.GetComponentInChildren<MeshFilter>(true);
                Assert.IsNotNull(worldMf);
                Assert.IsNotNull(vmMf);
                Assert.AreEqual(item.itemMesh, worldMf.sharedMesh, $"World prefab mesh mismatch on '{id}'");
                Assert.AreEqual(item.itemMesh, vmMf.sharedMesh, $"Viewmodel prefab mesh mismatch on '{id}'");

                MeshRenderer worldMr = item.worldPrefab.GetComponentInChildren<MeshRenderer>(true);
                Assert.IsNotNull(worldMr);
                Material[] mats = worldMr.sharedMaterials;
                Assert.Greater(mats.Length, 0, $"No materials on '{id}'");
                for (int m = 0; m < mats.Length; m++)
                {
                    Material mat = mats[m];
                    Assert.IsNotNull(mat, $"Null material slot {m} on '{id}'");
                    Assert.AreEqual("Universal Render Pipeline/Lit", mat.shader != null ? mat.shader.name : string.Empty,
                        $"Prop '{id}' material '{mat.name}' should use URP/Lit.");
                    Assert.IsNotNull(mat.GetTexture("_BumpMap"), $"Missing _BumpMap on '{mat.name}' for '{id}'");
                    Assert.IsNotNull(mat.GetTexture("_MetallicGlossMap"), $"Missing _MetallicGlossMap on '{mat.name}' for '{id}'");
                }
            }
        }

        [Test]
        public void CatalogBatch3_HasAtLeast263Items_188Recipes_14BuildPieces_And130NewBlenderFbxs()
        {
            string[] itemGuids = AssetDatabase.FindAssets("t:ItemDataSO", new[] { ItemsFolder });
            Assert.GreaterOrEqual(itemGuids.Length, 263, "Expected >= 263 ItemDataSO assets after Batch 3.");

            string[] recipeGuids = AssetDatabase.FindAssets("t:CraftingRecipeSO", new[] { RecipesFolder });
            Assert.GreaterOrEqual(recipeGuids.Length, 188, "Expected >= 188 CraftingRecipeSO assets after Batch 3.");

            string[] bpGuids = AssetDatabase.FindAssets("t:BuildPieceDataSO", new[] { "Assets/_Project/Config/BuildPieces" });
            Assert.GreaterOrEqual(bpGuids.Length, 14, "Expected >= 14 BuildPieceDataSO assets including CookingPot.");

            BuildPieceDataSO potBp = AssetDatabase.LoadAssetAtPath<BuildPieceDataSO>("Assets/_Project/Config/BuildPieces/Build_CookingPot.asset");
            Assert.IsNotNull(potBp, "Missing Build_CookingPot.asset");
            Assert.AreEqual(BuildPieceType.CookingPot, potBp.pieceType);
            Assert.IsNotNull(potBp.placedPrefab, "CookingPot placedPrefab missing.");
            Assert.AreEqual("Assets/_Project/Art/Meshes/Items/PROP_Station_CookingPot.fbx", AssetDatabase.GetAssetPath(potBp.previewMesh),
                "CookingPot previewMesh must use PROP_Station_CookingPot.fbx");

            bool hasPotComp = false;
            MonoBehaviour[] potComps = potBp.placedPrefab.GetComponents<MonoBehaviour>();
            for (int i = 0; i < potComps.Length; i++)
            {
                if (potComps[i] != null && potComps[i].GetType().Name == "CookingPotStation") { hasPotComp = true; break; }
            }
            Assert.IsTrue(hasPotComp, "CookingPot prefab must carry CookingPotStation.");

            var seenIds = new HashSet<string>();
            var seenShapes = new HashSet<ItemMeshShape>();
            int batch3FbxCount = 0;
            int buffedDishCount = 0;
            for (int i = 0; i < itemGuids.Length; i++)
            {
                ItemDataSO item = AssetDatabase.LoadAssetAtPath<ItemDataSO>(AssetDatabase.GUIDToAssetPath(itemGuids[i]));
                Assert.IsNotNull(item);
                Assert.IsTrue(seenIds.Add(item.itemId), $"Duplicate itemId '{item.itemId}'");
                Assert.IsTrue(seenShapes.Add(item.meshShape), $"Duplicate meshShape '{item.meshShape}' on '{item.itemId}'");
                Assert.IsNotNull(item.icon, $"Missing icon sprite on '{item.itemId}'");

                if ((int)item.meshShape >= 133 && (int)item.meshShape <= 262)
                {
                    string expectedFbx = $"Assets/_Project/Art/Meshes/Items/PROP_{item.itemId}.fbx";
                    Assert.AreEqual(expectedFbx, AssetDatabase.GetAssetPath(item.itemMesh),
                        $"Batch 3 item '{item.itemId}' must use imported Blender FBX at {expectedFbx}");
                    int tris = item.itemMesh.triangles.Length / 3;
                    Assert.GreaterOrEqual(tris, 120, $"Batch 3 FBX '{item.itemId}' triCount too low ({tris}).");
                    Assert.LessOrEqual(tris, 1400, $"Batch 3 FBX '{item.itemId}' triCount exceeds mid-poly budget ({tris}).");
                    Assert.IsFalse(System.IO.File.Exists(System.IO.Path.GetFullPath($"Assets/_Project/Art/Meshes/Mesh_Item_{item.itemId}.asset")),
                        $"Legacy procedural mesh should not exist for Batch 3 item '{item.itemId}'.");
                    batch3FbxCount++;

                    if ((int)item.meshShape >= 213 && (int)item.meshShape <= 262)
                    {
                        Assert.IsTrue(item.isFood, $"Dish '{item.itemId}' must be edible food.");
                        Assert.AreNotEqual(FoodBuffType.None, item.foodBuffType, $"Dish '{item.itemId}' must grant a FoodBuffType.");
                        Assert.Greater(item.foodBuffMagnitude, 0f, $"Dish '{item.itemId}' must have positive foodBuffMagnitude.");
                        Assert.LessOrEqual(item.nutritionBonusHp, 75f, $"Dish '{item.itemId}' HP bonus breaks balance cap.");
                        Assert.LessOrEqual(item.nutritionBonusStamina, 65f, $"Dish '{item.itemId}' Stamina bonus breaks balance cap.");
                        buffedDishCount++;
                    }
                }
            }

            Assert.AreEqual(130, batch3FbxCount, "Expected exactly 130 Batch 3 Blender FBX items.");
            Assert.AreEqual(50, buffedDishCount, "Expected exactly 50 buffed Batch 3 culinary dishes.");
        }

        [Test]
        public void All263Items_UseImportedBlenderFbxMeshes_ZeroLegacyItemAssets_AndCalibratedNonPlasticPbr()
        {
            string[] itemGuids = AssetDatabase.FindAssets("t:ItemDataSO", new[] { ItemsFolder });
            Assert.GreaterOrEqual(itemGuids.Length, 263, "Expected >= 263 ItemDataSO assets.");

            for (int i = 0; i < itemGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(itemGuids[i]);
                ItemDataSO item = AssetDatabase.LoadAssetAtPath<ItemDataSO>(path);
                Assert.IsNotNull(item, $"Failed to load {path}");
                Assert.IsNotNull(item.itemMesh, $"Missing itemMesh on '{item.itemId}'");
                Assert.IsNotNull(item.icon, $"Missing baked 256x256 icon on '{item.itemId}'");

                string expectedFbx = $"Assets/_Project/Art/Meshes/Items/PROP_{item.itemId}.fbx";
                Assert.AreEqual(expectedFbx, AssetDatabase.GetAssetPath(item.itemMesh),
                    $"Item '{item.itemId}' must use Blender FBX {expectedFbx}");

                Assert.IsNotNull(item.worldPrefab, $"Missing worldPrefab on '{item.itemId}'");
                Assert.IsNotNull(item.viewmodelPrefab, $"Missing viewmodelPrefab on '{item.itemId}'");
                MeshFilter worldMf = item.worldPrefab.GetComponentInChildren<MeshFilter>(true);
                MeshFilter vmMf = item.viewmodelPrefab.GetComponentInChildren<MeshFilter>(true);
                Assert.IsNotNull(worldMf, $"Missing MeshFilter on worldPrefab for '{item.itemId}'");
                Assert.IsNotNull(vmMf, $"Missing MeshFilter on viewmodelPrefab for '{item.itemId}'");
                Assert.AreEqual(item.itemMesh, worldMf.sharedMesh, $"World prefab mesh mismatch on '{item.itemId}'");
                Assert.AreEqual(item.itemMesh, vmMf.sharedMesh, $"Viewmodel prefab mesh mismatch on '{item.itemId}'");
            }

            string meshesDir = System.IO.Path.GetFullPath("Assets/_Project/Art/Meshes");
            string[] legacyFiles = System.IO.Directory.Exists(meshesDir)
                ? System.IO.Directory.GetFiles(meshesDir, "Mesh_Item_*.asset", System.IO.SearchOption.TopDirectoryOnly)
                : new string[0];
            Assert.AreEqual(0, legacyFiles.Length,
                $"Expected zero legacy Mesh_Item_*.asset files, found: {string.Join(", ", legacyFiles)}");

            string[] matGuids = AssetDatabase.FindAssets("t:Material", new[] { "Assets/_Project/Art/Materials" });
            int checkedUrpLit = 0;
            for (int i = 0; i < matGuids.Length; i++)
            {
                string matPath = AssetDatabase.GUIDToAssetPath(matGuids[i]);
                if (!System.IO.Path.GetFileName(matPath).StartsWith("Mat_PBR_")) continue;
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat == null || mat.shader == null || mat.shader.name != "Universal Render Pipeline/Lit") continue;
                checkedUrpLit++;
                Assert.IsTrue(mat.enableInstancing, $"GPU Instancing must remain enabled on '{mat.name}'.");
                Assert.IsNotNull(mat.GetTexture("_BumpMap"), $"Missing _BumpMap on '{mat.name}'.");
                Assert.IsNotNull(mat.GetTexture("_MetallicGlossMap"), $"Missing _MetallicGlossMap on '{mat.name}'.");

                if (mat.name == "Mat_PBR_WoodNeutral" || mat.name == "Mat_PBR_StoneNeutral")
                {
                    Texture baseMap = mat.GetTexture("_BaseMap");
                    Assert.IsNotNull(baseMap, $"Missing _BaseMap on '{mat.name}'.");
                    Assert.IsFalse(baseMap.name.Contains("Iron_Forged"),
                        $"'{mat.name}' must NOT use Iron_Forged albedo texture.");
                }
            }
            Assert.GreaterOrEqual(checkedUrpLit, 40, "Expected >= 40 URP Lit Mat_PBR_* materials audited.");

            string[] matteDielectrics =
            {
                "BarkPine", "WoodTimber", "WoodNeutral", "StoneFlint", "StoneNeutral",
                "LeatherFabric", "PaperParchment", "FoliagePine", "TerrainGrass", "ForestFloor",
                "LeafFresh", "LeafDeep", "LeafSage", "LeafWheat",
                "PetalRed", "PetalGold", "PetalViolet", "PetalWhite", "PetalPink",
                "MeatBurnt", "ProducePeach", "ProduceBrown", "ProduceCream", "ProduceCopper",
                "ProduceOrange", "ProduceGreen", "ProduceYellow", "ProducePurple",
                "DryGrassStraw"
            };
            for (int i = 0; i < matteDielectrics.Length; i++)
            {
                string p = $"Assets/_Project/Art/Materials/Mat_PBR_{matteDielectrics[i]}.mat";
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(p);
                Assert.IsNotNull(mat, $"Missing matte dielectric material {p}");
                float sm = mat.GetFloat("_Smoothness");
                Assert.LessOrEqual(sm, 0.34f + 1e-4f,
                    $"Matte dielectric '{mat.name}' smoothness ({sm:F3}) exceeds real-world 0.34 cap.");
            }
        }

        [Test]
        public void All263Items_HaveValidGripCalibration_NoOpenPoseFallback_AndOffHandSocketsOnTwoHanded()
        {
            string[] itemGuids = AssetDatabase.FindAssets("t:ItemDataSO", new[] { ItemsFolder });
            Assert.GreaterOrEqual(itemGuids.Length, 263, "Expected >= 263 ItemDataSO assets.");

            int offHandCount = 0;
            for (int i = 0; i < itemGuids.Length; i++)
            {
                ItemDataSO item = AssetDatabase.LoadAssetAtPath<ItemDataSO>(AssetDatabase.GUIDToAssetPath(itemGuids[i]));
                Assert.IsNotNull(item);
                Assert.GreaterOrEqual(item.fingerCurlScale, 0.45f, $"Item '{item.itemId}' fingerCurlScale below 0.45.");
                Assert.LessOrEqual(item.fingerCurlScale, 1.0f, $"Item '{item.itemId}' fingerCurlScale above 1.0.");

                ItemGripPose grip = ItemGripResolver.Resolve(item);
                Assert.AreNotEqual(ItemGripPose.Open, grip, $"Item '{item.itemId}' fell through to ItemGripPose.Open.");

                if (grip == ItemGripPose.BowHold || grip == ItemGripPose.TwoHanded)
                {
                    Assert.IsTrue(item.useOffHandIkTarget, $"Two-handed/bow item '{item.itemId}' must enable useOffHandIkTarget.");
                    Assert.IsNotNull(item.viewmodelPrefab, $"Missing viewmodelPrefab on '{item.itemId}'.");
                    Transform sock = item.viewmodelPrefab.transform.Find("OffHandSocket");
                    Assert.IsNotNull(sock, $"Missing OffHandSocket child on viewmodelPrefab for '{item.itemId}'.");
                    offHandCount++;
                }
            }
            Assert.GreaterOrEqual(offHandCount, 6, "Expected >= 6 BowHold/TwoHanded items with OffHandSocket.");
        }

        [Test]
        public void Survivor3PAnimator_Preserves4Layers_IkPass_AndKimodoOverrideFolder()
        {
            var ctrl = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(
                "Assets/_Project/Art/Meshes/Character/EmberIsle_Survivor3P.controller");
            Assert.IsNotNull(ctrl, "Missing EmberIsle_Survivor3P.controller.");
            Assert.AreEqual(4, ctrl.layers.Length, "Expected 4 layers on EmberIsle_Survivor3P.controller.");
            Assert.IsTrue(ctrl.layers[0].iKPass, "Base locomotion layer must keep iKPass = true for HumanoidFootIkDriver.");
            Assert.AreEqual("RightHandGrip", ctrl.layers[1].name);
            Assert.AreEqual("LeftHandGrip", ctrl.layers[2].name);
            Assert.AreEqual("UpperBodyAttack", ctrl.layers[3].name);
            Assert.IsTrue(AssetDatabase.IsValidFolder("Assets/_Project/Art/Animations/Kimodo"),
                "Missing isolated Kimodo animation import folder.");
        }

        [Test]
        public void Survivor3PAnimator_HasFullV28bSurvivalActionStates_AndTriggers()
        {
            const string ctrlPath = "Assets/_Project/Art/Meshes/Character/EmberIsle_Survivor3P.controller";
            const string fbxPath = "Assets/_Project/Art/Meshes/Character/CHAR_Survivor_Master.fbx";
            var ctrl = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(ctrlPath);
            Assert.IsNotNull(ctrl, "Missing EmberIsle_Survivor3P.controller.");
            Assert.AreEqual(4, ctrl.layers.Length, "Must preserve exactly 4 Animator layers.");
            Assert.IsTrue(ctrl.layers[0].iKPass, "Layer 0 must preserve iKPass = true.");
            Assert.AreEqual(0f, ctrl.layers[3].defaultWeight, 0.0001f, "Layer 3 defaultWeight must remain 0f.");

            string[] requiredParams =
            {
                "IsSitting", "Gather", "Chop", "Mine", "AttackMelee",
                "BowDraw", "FishCast", "IsFishingWait", "FishReel"
            };
            var paramNames = new HashSet<string>();
            for (int i = 0; i < ctrl.parameters.Length; i++) paramNames.Add(ctrl.parameters[i].name);
            for (int i = 0; i < requiredParams.Length; i++)
            {
                Assert.IsTrue(paramNames.Contains(requiredParams[i]), $"Missing Animator parameter '{requiredParams[i]}'.");
            }

            var clips = new Dictionary<string, AnimationClip>();
            foreach (Object sub in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
            {
                if (sub is AnimationClip c && !string.IsNullOrEmpty(c.name) && !c.name.StartsWith("__preview__"))
                {
                    clips[c.name] = c;
                    int pipeIdx = c.name.LastIndexOf('|');
                    if (pipeIdx >= 0 && pipeIdx < c.name.Length - 1)
                    {
                        clips[c.name.Substring(pipeIdx + 1)] = c;
                    }
                }
            }
            string[] newClips =
            {
                "Anim_SitIdle", "Anim_GatherPickup", "Anim_ChopTree", "Anim_MineOre",
                "Anim_AttackMelee", "Anim_BowDraw", "Anim_FishCast", "Anim_FishWait", "Anim_FishReel"
            };
            for (int i = 0; i < newClips.Length; i++)
            {
                Assert.IsTrue(clips.TryGetValue(newClips[i], out AnimationClip clip) && clip != null,
                    $"Missing Blender FBX AnimationClip '{newClips[i]}' on CHAR_Survivor_Master.fbx.");
                if (newClips[i] == "Anim_SitIdle" || newClips[i] == "Anim_FishWait")
                {
                    Assert.IsTrue(clip.isLooping, $"Clip '{newClips[i]}' must loop.");
                }
            }

            var baseStates = new Dictionary<string, UnityEditor.Animations.AnimatorState>();
            foreach (var cs in ctrl.layers[0].stateMachine.states) baseStates[cs.state.name] = cs.state;
            Assert.IsTrue(baseStates.ContainsKey("SitIdle") && baseStates["SitIdle"].motion is AnimationClip, "Missing Layer 0 SitIdle state.");
            Assert.IsTrue(baseStates.ContainsKey("GatherPickup") && baseStates["GatherPickup"].motion is AnimationClip, "Missing Layer 0 GatherPickup state.");

            var upperStates = new Dictionary<string, UnityEditor.Animations.AnimatorState>();
            foreach (var cs in ctrl.layers[3].stateMachine.states) upperStates[cs.state.name] = cs.state;
            string[] requiredUpper = { "Empty", "AttackSwing", "ChopTree", "MineOre", "AttackMelee", "BowDraw", "FishCast", "FishWait", "FishReel" };
            for (int i = 0; i < requiredUpper.Length; i++)
            {
                Assert.IsTrue(upperStates.ContainsKey(requiredUpper[i]), $"Missing Layer 3 state '{requiredUpper[i]}'.");
                if (requiredUpper[i] != "Empty")
                {
                    Assert.IsInstanceOf<AnimationClip>(upperStates[requiredUpper[i]].motion,
                        $"Layer 3 state '{requiredUpper[i]}' must bind a non-null AnimationClip.");
                }
            }
        }

        [Test]
        public void Seafood52_AllHaveDedicatedPbrTriplets_AndAnatomicalTriBudgets()
        {
            string[] seafoodMats =
            {
                "Mat_PBR_FishSilverScale", "Mat_PBR_FishReefStripe", "Mat_PBR_FishSpottedSkin",
                "Mat_PBR_CrustaceanShell", "Mat_PBR_CephalopodWetSkin", "Mat_PBR_FishEyeGloss"
            };
            for (int i = 0; i < seafoodMats.Length; i++)
            {
                string path = $"Assets/_Project/Art/Materials/{seafoodMats[i]}.mat";
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                Assert.IsNotNull(mat, $"Missing dedicated seafood PBR material {path}");
                Assert.AreEqual("Universal Render Pipeline/Lit", mat.shader.name);
                Assert.IsTrue(mat.enableInstancing, $"GPU Instancing must remain enabled on {seafoodMats[i]}.");
                Assert.IsNotNull(mat.GetTexture("_BumpMap"), $"Missing _BumpMap on {seafoodMats[i]}.");
                Assert.IsNotNull(mat.GetTexture("_MetallicGlossMap"), $"Missing _MetallicGlossMap on {seafoodMats[i]}.");
            }

            string[] species =
            {
                "CoastalTrout", "LagoonPerch",
                "SilverSardine", "CoastalMackerel", "SandFlounder", "LagoonBream", "SpottedMullet",
                "GoldenSnapper", "SeaBass", "RedGrouper", "EmeraldCatfish", "TidepoolGoby",
                "ReefParrotfish", "BlueTang", "ClownWrasse", "Lionfish", "MorayEel",
                "StripedTriggerfish", "CoralGrouper", "SpottedPuffer", "BarredBarracuda", "SunsetAngelfish",
                "BluefinTuna", "IslandSalmon", "SilverSwordfish", "MahiMahi", "DeepCod",
                "MoonlightLanternfish", "ObsidianSquid", "KingHalibut", "AbyssalAngler", "CrimsonOarfish",
                "TigerPrawn", "KingCrab", "SpinyLobster", "RockOyster", "BlueMussel",
                "GiantClam", "CoastalScallop", "ReefOctopus", "SeaUrchin", "SpottedAbalone",
                "GreenKelp", "NoriSheet", "RedDulse", "SeaGrapes", "WakameFrond",
                "SeaCucumber", "SandDollarClam", "RazorClam", "MantisShrimp", "GoldenCaviar"
            };
            Assert.AreEqual(52, species.Length, "Expected exactly 52 seafood species.");
            for (int i = 0; i < species.Length; i++)
            {
                string id = species[i];
                ItemDataSO item = AssetDatabase.LoadAssetAtPath<ItemDataSO>($"{ItemsFolder}/Item_{id}.asset");
                Assert.IsNotNull(item, $"Missing Item_{id}.asset");
                Assert.IsNotNull(item.itemMesh, $"Missing itemMesh on {id}");
                Assert.IsNotNull(item.icon, $"Missing baked 256x256 icon on {id}");
                Assert.AreEqual($"Assets/_Project/Art/Meshes/Items/PROP_{id}.fbx", AssetDatabase.GetAssetPath(item.itemMesh));
                int tris = item.itemMesh.triangles.Length / 3;
                Assert.GreaterOrEqual(tris, 220, $"Seafood FBX '{id}' triCount too low ({tris}).");
                Assert.LessOrEqual(tris, 1400, $"Seafood FBX '{id}' triCount exceeds budget ({tris}).");
            }
        }

        [Test]
        public void MainScene_HasZeroEmbeddedMonoScripts_AndNoMissingScripts()
        {
            string scenePath = System.IO.Path.GetFullPath("Assets/_Project/Scenes/EmberIsle_Main.unity");
            Assert.IsTrue(System.IO.File.Exists(scenePath), $"Missing scene at {scenePath}");
            string yaml = System.IO.File.ReadAllText(scenePath);
            Assert.IsFalse(yaml.Contains("--- !u!115 "),
                "EmberIsle_Main.unity must contain zero embedded synthetic MonoScript (!u!115) blocks (corrupts Win64 Standalone level0).");
            Assert.IsFalse(yaml.Contains("m_Script: {fileID: 0}"),
                "EmberIsle_Main.unity must contain zero missing script references.");
        }

        [Test]
        public void All14BuildPieces_And10ResourceNodes_UseBlenderFbxMeshes_ZeroLegacyAssets()
        {
            string[] bpIds =
            {
                "Floor", "Wall", "Doorway", "Roof", "Campfire", "Workbench", "RespawnBed",
                "StorageChest", "SpikeTrap", "CropPlot", "StoneSmelter", "DeadfallTrap",
                "BrazierPalisade", "CookingPot"
            };
            for (int i = 0; i < bpIds.Length; i++)
            {
                string id = bpIds[i];
                BuildPieceDataSO bp = AssetDatabase.LoadAssetAtPath<BuildPieceDataSO>($"Assets/_Project/Config/BuildPieces/Build_{id}.asset");
                Assert.IsNotNull(bp, $"Missing Build_{id}.asset");
                Assert.IsNotNull(bp.previewMesh, $"Missing previewMesh on Build_{id}");
                string expectedFbx = id == "CookingPot"
                    ? "Assets/_Project/Art/Meshes/Items/PROP_Station_CookingPot.fbx"
                    : $"Assets/_Project/Art/Meshes/BuildPieces/BUILD_{id}.fbx";
                Assert.AreEqual(expectedFbx, AssetDatabase.GetAssetPath(bp.previewMesh),
                    $"Build_{id} previewMesh must use imported Blender FBX {expectedFbx}");
                Assert.IsFalse(System.IO.File.Exists(System.IO.Path.GetFullPath($"Assets/_Project/Art/Meshes/Mesh_Build_{id}.asset")),
                    $"Legacy procedural mesh should be deleted: Mesh_Build_{id}.asset");
            }

            BuildPieceDataSO deadfallBp = AssetDatabase.LoadAssetAtPath<BuildPieceDataSO>("Assets/_Project/Config/BuildPieces/Build_DeadfallTrap.asset");
            Assert.IsNotNull(deadfallBp?.placedPrefab);
            Transform heavyLog = deadfallBp.placedPrefab.transform.Find("HeavyLogPivot");
            Assert.IsNotNull(heavyLog, "DeadfallTrap missing HeavyLogPivot.");
            MeshFilter heavyMf = heavyLog.GetComponent<MeshFilter>();
            Assert.IsNotNull(heavyMf?.sharedMesh);
            Assert.AreEqual("Assets/_Project/Art/Meshes/BuildPieces/BUILD_DeadfallHeavyLog.fbx", AssetDatabase.GetAssetPath(heavyMf.sharedMesh));
            Assert.IsFalse(System.IO.File.Exists(System.IO.Path.GetFullPath("Assets/_Project/Art/Meshes/Mesh_Build_DeadfallHeavyLog.asset")));

            string[] nodeNames =
            {
                "PineTree", "FlintBoulder", "IronVein", "CopperVein", "CoalVein",
                "BerryBush", "MushroomCluster", "WildHerbPatch", "WildFlowerPatch", "AloeCluster",
                "DryGrass"
            };
            for (int i = 0; i < nodeNames.Length; i++)
            {
                string nn = nodeNames[i];
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/Nodes/Node_{nn}.prefab");
                Assert.IsNotNull(prefab, $"Missing Node_{nn}.prefab");
                MeshFilter mf = prefab.GetComponentInChildren<MeshFilter>(true);
                Assert.IsNotNull(mf?.sharedMesh, $"Missing MeshFilter on Node_{nn}");
                Assert.AreEqual($"Assets/_Project/Art/Meshes/Nodes/NODE_{nn}.fbx", AssetDatabase.GetAssetPath(mf.sharedMesh),
                    $"Node_{nn} must use imported Blender FBX.");
                Assert.IsFalse(System.IO.File.Exists(System.IO.Path.GetFullPath($"Assets/_Project/Art/Meshes/Mesh_Node_{nn}.asset")),
                    $"Legacy procedural mesh should be deleted: Mesh_Node_{nn}.asset");
            }
        }

        [Test]
        public void KimodoLocomotion11_AllPresentInPlace_AndMergedIntoSurvivor3PController()
        {
            string[] clips =
            {
                "Anim_Idle", "Anim_Walk", "Anim_Sprint", "Anim_WalkBack",
                "Anim_StrafeLeft", "Anim_StrafeRight", "Anim_Jump", "Anim_Fall",
                "Anim_Land", "Anim_CrouchIdle", "Anim_CrouchWalk"
            };

            const string kimodoDir = "Assets/_Project/Art/Animations/Kimodo";
            for (int i = 0; i < clips.Length; i++)
            {
                string fbxPath = $"{kimodoDir}/{clips[i]}.fbx";
                Assert.IsTrue(System.IO.File.Exists(System.IO.Path.GetFullPath(fbxPath)), $"Missing Kimodo clip FBX: {fbxPath}");
                var importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
                Assert.IsNotNull(importer, $"Missing ModelImporter for {fbxPath}");
                Assert.AreEqual(ModelImporterAnimationType.Human, importer.animationType, $"{clips[i]} must be Humanoid.");
                Assert.AreEqual(ModelImporterAvatarSetup.CopyFromOther, importer.avatarSetup, $"{clips[i]} must copy CHAR_Survivor_Master Avatar.");

                ModelImporterClipAnimation[] clipAnims = importer.clipAnimations;
                Assert.IsNotNull(clipAnims, $"{clips[i]} missing clipAnimations.");
                Assert.GreaterOrEqual(clipAnims.Length, 1, $"{clips[i]} must contain at least 1 clip.");
                for (int c = 0; c < clipAnims.Length; c++)
                {
                    Assert.IsTrue(clipAnims[c].lockRootPositionXZ, $"{clips[i]} must enable lockRootPositionXZ (animate_in_place).");
                    Assert.IsFalse(clipAnims[c].keepOriginalPositionXZ, $"{clips[i]} must disable keepOriginalPositionXZ.");
                    Assert.IsTrue(clipAnims[c].lockRootRotation, $"{clips[i]} must enable lockRootRotation.");
                }
            }

            var ctrl = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(
                "Assets/_Project/Art/Meshes/Character/EmberIsle_Survivor3P.controller");
            Assert.IsNotNull(ctrl);
            Assert.AreEqual(4, ctrl.layers.Length, "Must preserve 4 Animator layers.");
            Assert.IsTrue(ctrl.layers[0].iKPass, "Layer 0 must keep iKPass = true.");

            var sm = ctrl.layers[0].stateMachine;
            var foundSources = new HashSet<string>();
            void CollectMotions(Motion m)
            {
                if (m is AnimationClip ac)
                {
                    foundSources.Add(AssetDatabase.GetAssetPath(ac));
                }
                else if (m is UnityEditor.Animations.BlendTree bt)
                {
                    for (int k = 0; k < bt.children.Length; k++) CollectMotions(bt.children[k].motion);
                }
            }
            for (int i = 0; i < sm.states.Length; i++)
            {
                CollectMotions(sm.states[i].state.motion);
            }
            for (int i = 0; i < clips.Length; i++)
            {
                string expectedPath = $"{kimodoDir}/{clips[i]}.fbx";
                Assert.IsTrue(foundSources.Contains(expectedPath),
                    $"EmberIsle_Survivor3P.controller did not bind Kimodo override '{expectedPath}'.");
            }
        }

        [Test]
        public void DryGrass40Clusters_AndPlantFiberCraftingRecipes_AreValid()
        {
            // 1. Verify DryGrass material calibration & instancing
            Material strawMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/Mat_PBR_DryGrassStraw.mat");
            Assert.IsNotNull(strawMat, "Missing Mat_PBR_DryGrassStraw.mat");
            Assert.IsTrue(strawMat.enableInstancing, "Mat_PBR_DryGrassStraw must keep enableInstancing = true.");
            Assert.LessOrEqual(strawMat.GetFloat("_Smoothness"), 0.30f + 1e-4f, "DryGrassStraw smoothness must be <= 0.30.");

            Material cardMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/Mat_PBR_DryGrassCard.mat");
            Assert.IsNotNull(cardMat, "Missing Mat_PBR_DryGrassCard.mat");
            Assert.IsTrue(cardMat.enableInstancing, "Mat_PBR_DryGrassCard must keep enableInstancing = true.");

            // 2. Verify prefab setup
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Nodes/Node_DryGrass.prefab");
            Assert.IsNotNull(prefab, "Missing Node_DryGrass.prefab");
            Assert.IsNotNull(prefab.GetComponent("WindSwayAnimation"), "Node_DryGrass must include WindSwayAnimation.");
            UnityEngine.Component rn = prefab.GetComponent("ResourceNode");
            Assert.IsNotNull(rn, "Node_DryGrass must include ResourceNode.");
            var so = new SerializedObject(rn);
            Assert.AreEqual((int)ResourceNodeKind.DryGrass, so.FindProperty("_nodeKind").enumValueIndex);
            Assert.IsTrue(so.FindProperty("_allowDirectHarvestInteract").boolValue, "DryGrass must support direct [E] plucking (v34a) and [LMB] cutting with x2 Shears/Sickle bonus.");
            Assert.AreEqual(2, so.FindProperty("_dropCount").intValue);
            Assert.AreEqual(4, so.FindProperty("_dropCountMax").intValue);

            // 3. Verify 40 placed DryGrass PrefabInstances in EmberIsle_Main.unity
            string dryGrassGuid = AssetDatabase.AssetPathToGUID("Assets/_Project/Prefabs/Nodes/Node_DryGrass.prefab");
            Assert.IsFalse(string.IsNullOrEmpty(dryGrassGuid), "Missing GUID for Node_DryGrass.prefab");
            string scenePath = System.IO.Path.GetFullPath("Assets/_Project/Scenes/EmberIsle_Main.unity");
            string[] sceneLines = System.IO.File.ReadAllLines(scenePath);
            int markerCount = 0;
            for (int i = 0; i < sceneLines.Length; i++)
            {
                if (sceneLines[i].Contains("m_SourcePrefab:") && sceneLines[i].Contains(dryGrassGuid))
                {
                    markerCount++;
                }
            }
            Assert.AreEqual(40, markerCount, $"Expected exactly 40 Node_DryGrass clusters in EmberIsle_Main.unity, found {markerCount}.");

            // 4. Verify Torch, HerbBandage, HuntingBow, FishingRod & RespawnBed consume PlantFiber
            string[] recipeFiles = { "Recipe_03_Torch", "Recipe_05_HerbBandage", "Recipe_08_HuntingBow", "Recipe_19_FishingRod" };
            for (int i = 0; i < recipeFiles.Length; i++)
            {
                CraftingRecipeSO rec = AssetDatabase.LoadAssetAtPath<CraftingRecipeSO>($"{RecipesFolder}/{recipeFiles[i]}.asset");
                Assert.IsNotNull(rec, $"Missing {recipeFiles[i]}.asset");
                bool usesFiber = false;
                for (int k = 0; k < rec.ingredients.Length; k++)
                {
                    if (rec.ingredients[k].item != null && rec.ingredients[k].item.itemId == "PlantFiber") usesFiber = true;
                }
                Assert.IsTrue(usesFiber, $"{recipeFiles[i]} must use PlantFiber.");
            }
            BuildPieceDataSO bed = AssetDatabase.LoadAssetAtPath<BuildPieceDataSO>("Assets/_Project/Config/BuildPieces/Build_RespawnBed.asset");
            Assert.IsNotNull(bed);
            bool bedUsesFiber = false;
            for (int k = 0; k < bed.cost.Length; k++)
            {
                if (bed.cost[k].item != null && bed.cost[k].item.itemId == "PlantFiber") bedUsesFiber = true;
            }
            Assert.IsTrue(bedUsesFiber, "Build_RespawnBed must use PlantFiber.");
        }

        [Test]
        public void Batch1Tools26_ZeroOffsets_TorchVfxTipAlignment_AndStraightAttackLayer()
        {
            string[] batch1Tools =
            {
                "StoneAxe", "CopperAxe", "IronAxe", "SteelAxe",
                "StonePickaxe", "CopperPickaxe", "IronPickaxe", "SteelPickaxe",
                "FlintKnife", "CopperSword", "IronSword", "SteelMachete",
                "WoodSpear", "IronSpear", "ObsidianSpear",
                "HuntingBow", "CompositeBow",
                "WoodArrow", "IronArrow", "SteelArrow", "FireArrow",
                "Torch", "FishingRod", "CopperHoe", "IronShovel", "RepairHammer"
            };
            Assert.AreEqual(26, batch1Tools.Length);

            for (int i = 0; i < batch1Tools.Length; i++)
            {
                string id = batch1Tools[i];
                ItemDataSO item = AssetDatabase.LoadAssetAtPath<ItemDataSO>($"{ItemsFolder}/Item_{id}.asset");
                Assert.IsNotNull(item, $"Missing Item_{id}.asset");
                Assert.AreEqual(Vector3.zero, item.gripPositionOffset, $"Item_{id} must have zero gripPositionOffset so handle centers in 5-finger hole.");
                Assert.AreEqual(Vector3.zero, item.gripRotationOffset, $"Item_{id} must have zero gripRotationOffset.");
                Assert.IsNotNull(item.itemMesh, $"Missing itemMesh for {id}");
                Assert.GreaterOrEqual(item.itemMesh.vertexCount, 40, $"itemMesh too sparse for {id}");
                Assert.AreEqual($"Assets/_Project/Art/Meshes/Items/PROP_{id}.fbx", AssetDatabase.GetAssetPath(item.itemMesh));
            }

            // Verify Viewmodel_Torch VFX & TorchTipAnchor exact alignment
            GameObject vmTorch = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Items_Viewmodel/Viewmodel_Torch.prefab");
            Assert.IsNotNull(vmTorch, "Missing Viewmodel_Torch.prefab");
            Transform tipAnchor = vmTorch.transform.Find("TorchTipAnchor");
            Transform vmCore = vmTorch.transform.Find("TorchCoreVfx");
            Transform vmFlame = vmTorch.transform.Find("TorchFlameVfx");
            Transform vmSparks = vmTorch.transform.Find("TorchSparksVfx");
            Transform vmSmoke = vmTorch.transform.Find("TorchSmokeVfx");
            Assert.IsNotNull(tipAnchor, "Viewmodel_Torch missing TorchTipAnchor.");
            Assert.IsNotNull(vmCore, "Viewmodel_Torch missing TorchCoreVfx.");
            Assert.IsNotNull(vmFlame, "Viewmodel_Torch missing TorchFlameVfx.");
            Assert.IsNotNull(vmSparks, "Viewmodel_Torch missing TorchSparksVfx.");
            Assert.IsNotNull(vmSmoke, "Viewmodel_Torch missing TorchSmokeVfx.");
            Assert.AreEqual(0f, tipAnchor.localPosition.x, 0.001f);
            Assert.AreEqual(0f, tipAnchor.localPosition.z, 0.001f);
            Assert.That(tipAnchor.localPosition.y, Is.InRange(0.36f, 0.39f));
            Assert.AreEqual(0f, vmCore.localPosition.x, 0.001f);
            Assert.AreEqual(0f, vmCore.localPosition.z, 0.001f);
            Assert.That(vmCore.localPosition.y, Is.InRange(0.35f, 0.38f));

            // Verify World_Torch VFX & Light exact alignment
            GameObject wTorch = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Items_World/World_Torch.prefab");
            Assert.IsNotNull(wTorch, "Missing World_Torch.prefab");
            Transform wCore = wTorch.transform.Find("TorchCoreVfx");
            Transform wLightTf = wTorch.transform.Find("WorldTorchLight");
            Assert.IsNotNull(wCore, "World_Torch missing TorchCoreVfx.");
            Assert.IsNotNull(wLightTf, "World_Torch missing WorldTorchLight.");
            Assert.That(wCore.localPosition.y, Is.InRange(0.35f, 0.38f));
            Assert.That(wLightTf.localPosition.y, Is.InRange(0.37f, 0.43f));
            Light wl = wLightTf.GetComponent<Light>();
            Assert.IsNotNull(wl);
            Assert.AreEqual(LightShadows.None, wl.shadows);

            // Regression: EmberGlow must preserve _EMISSION keyword & FX_FlameSoft.png must have bright center + soft transparent corners
            Material emberMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/Mat_PBR_EmberGlow.mat");
            Assert.IsNotNull(emberMat, "Missing Mat_PBR_EmberGlow.mat");
            Assert.IsTrue(emberMat.IsKeywordEnabled("_EMISSION"), "Mat_PBR_EmberGlow must keep _EMISSION keyword enabled.");

            string flameFullPath = System.IO.Path.GetFullPath("Assets/_Project/Art/Textures/PBR/FX_FlameSoft.png");
            Assert.IsTrue(System.IO.File.Exists(flameFullPath), "Missing FX_FlameSoft.png.");
            byte[] flameBytes = System.IO.File.ReadAllBytes(flameFullPath);
            var flameTex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                Assert.IsTrue(flameTex.LoadImage(flameBytes), "Failed to decode FX_FlameSoft.png.");
                Color32 centerPx = flameTex.GetPixel(flameTex.width / 2, flameTex.height / 2);
                Color32 cornerPx = flameTex.GetPixel(0, 0);
                Assert.GreaterOrEqual(centerPx.a, 200, $"FX_FlameSoft center alpha too dim ({centerPx.a}/255).");
                Assert.LessOrEqual(cornerPx.a, 10, $"FX_FlameSoft corner alpha not soft/transparent ({cornerPx.a}/255).");
            }
            finally
            {
                Object.DestroyImmediate(flameTex);
            }
        }

        [Test]
        public void Wave1_V32a_Terrain7LayerArrays_AndSmartTorchConfig()
        {
            string[] arrayPaths =
            {
                "Assets/_Project/Art/Textures/PBR/Terrain_AlbedoArray.asset",
                "Assets/_Project/Art/Textures/PBR/Terrain_NormalArray.asset",
                "Assets/_Project/Art/Textures/PBR/Terrain_MaskArray.asset"
            };
            for (int i = 0; i < arrayPaths.Length; i++)
            {
                Texture2DArray arr = AssetDatabase.LoadAssetAtPath<Texture2DArray>(arrayPaths[i]);
                Assert.IsNotNull(arr, $"Missing 7-layer terrain array: {arrayPaths[i]}");
                Assert.GreaterOrEqual(arr.depth, 7, $"{arrayPaths[i]} must contain at least 7 layers.");
                Assert.AreEqual(1024, arr.width, $"{arrayPaths[i]} must be 1024px wide.");
                Assert.AreEqual(1024, arr.height, $"{arrayPaths[i]} must be 1024px tall.");
            }

            Material terMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/Mat_EmberIsle_Terrain.mat");
            Assert.IsNotNull(terMat, "Missing Mat_EmberIsle_Terrain.mat");
            Assert.AreEqual("EmberIsle/PBRTerrain", terMat.shader.name);
            Assert.IsTrue(terMat.enableInstancing, "Mat_EmberIsle_Terrain must enable GPU Instancing.");
            Assert.IsNotNull(terMat.GetTexture("_AlbedoArray"));
            Assert.IsNotNull(terMat.GetTexture("_NormalArray"));
            Assert.IsNotNull(terMat.GetTexture("_MaskArray"));
            Assert.LessOrEqual(terMat.GetFloat("_DrySmoothnessCap"), 0.30f, "Dry terrain smoothness must stay matte <= 0.30.");

            GameFeelConfigSO feel = AssetDatabase.LoadAssetAtPath<GameFeelConfigSO>("Assets/_Project/Config/GameFeelConfig.asset");
            Assert.IsNotNull(feel, "Missing GameFeelConfig.asset");
            Assert.That(feel.torchDayIntensityMin, Is.InRange(1.5f, 3.0f));
            Assert.That(feel.torchDayIntensityMax, Is.InRange(1.8f, 3.2f));
            Assert.That(feel.torchDayRange, Is.InRange(5.5f, 8.5f));
            Assert.That(feel.torchLightIntensityMin, Is.InRange(10.5f, 13.5f));
            Assert.That(feel.torchLightRange, Is.InRange(12.0f, 15.5f));
            Assert.That(feel.torchNightShadowStrength, Is.InRange(0.60f, 0.80f));
        }
    }
}
