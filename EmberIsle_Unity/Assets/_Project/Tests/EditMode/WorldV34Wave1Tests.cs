using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Tests.EditMode
{
    public class WorldV34Wave1Tests
    {
        [Test]
        public void Wave1_V34a_CordageAndStarterTools_ExistWithPbrFbxAndRecipes()
        {
            string[] expectedIds =
            {
                "FreshGrassBlade", "PlantString", "Twine", "ReinforcedRope",
                "FlintShears", "WoodSickle"
            };
            var loaded = new Dictionary<string, ItemDataSO>();
            for (int i = 0; i < expectedIds.Length; i++)
            {
                string id = expectedIds[i];
                var item = AssetDatabase.LoadAssetAtPath<ItemDataSO>($"Assets/_Project/Config/Items/Item_{id}.asset");
                Assert.IsNotNull(item, $"Missing ItemDataSO: {id}");
                Assert.IsNotNull(item.itemMesh, $"Missing itemMesh on {id}");
                Assert.IsNotNull(item.worldPrefab, $"Missing worldPrefab on {id}");
                Assert.IsNotNull(item.viewmodelPrefab, $"Missing viewmodelPrefab on {id}");
                loaded[id] = item;
            }

            Assert.AreEqual(ToolSpecialtyKind.Shears, loaded["FlintShears"].toolSpecialty);
            Assert.GreaterOrEqual(loaded["FlintShears"].foliageHarvestMultiplier, 2.0f);
            Assert.AreEqual(ToolSpecialtyKind.Sickle, loaded["WoodSickle"].toolSpecialty);
            Assert.GreaterOrEqual(loaded["WoodSickle"].harvestAreaRadius, 2.0f);

            string[] recipePaths =
            {
                "Assets/_Project/Config/Recipes/Recipe_191_FiberFromFreshGrass.asset",
                "Assets/_Project/Config/Recipes/Recipe_192_PlantStringFromFiber.asset",
                "Assets/_Project/Config/Recipes/Recipe_193_PlantStringFromFreshGrass.asset",
                "Assets/_Project/Config/Recipes/Recipe_194_Twine.asset",
                "Assets/_Project/Config/Recipes/Recipe_195_ReinforcedRope.asset",
                "Assets/_Project/Config/Recipes/Recipe_196_FlintShears.asset",
                "Assets/_Project/Config/Recipes/Recipe_197_WoodSickle.asset"
            };
            for (int i = 0; i < recipePaths.Length; i++)
            {
                var r = AssetDatabase.LoadAssetAtPath<CraftingRecipeSO>(recipePaths[i]);
                Assert.IsNotNull(r, $"Missing recipe: {recipePaths[i]}");
                Assert.IsNotNull(r.outputItem);
            }

            string[] itemGuids = AssetDatabase.FindAssets("t:ItemDataSO", new[] { "Assets/_Project/Config/Items" });
            Assert.GreaterOrEqual(itemGuids.Length, 271, "Expected >= 271 ItemDataSOs after v34a.");
        }

        [Test]
        public void Wave1_V34a_DryGrassDirectInteract_FishingRodTipSocket_AndSurvivor3PFishingStates()
        {
            var dryGrassPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Nodes/Node_DryGrass.prefab");
            Assert.IsNotNull(dryGrassPrefab, "Missing Node_DryGrass.prefab");
            var so = new SerializedObject(dryGrassPrefab.GetComponent("ResourceNode"));
            Assert.IsTrue(so.FindProperty("_allowDirectHarvestInteract").boolValue, "Node_DryGrass must allow direct [E] plucking.");

            var rodVm = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Items_Viewmodel/Viewmodel_FishingRod.prefab");
            Assert.IsNotNull(rodVm, "Missing Viewmodel_FishingRod.prefab");
            Transform tipSocket = rodVm.transform.Find("RodTipSocket");
            Assert.IsNotNull(tipSocket, "Viewmodel_FishingRod must have an explicit RodTipSocket child.");
            Assert.Greater(tipSocket.localPosition.y, 0.7f, "RodTipSocket should sit at the tip of the fishing rod.");

            var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/_Project/Art/Meshes/Character/EmberIsle_Survivor3P.controller");
            Assert.IsNotNull(ctrl, "Missing EmberIsle_Survivor3P.controller");
            Assert.GreaterOrEqual(ctrl.layers.Length, 4);

            bool hasFishBiteParam = false;
            for (int i = 0; i < ctrl.parameters.Length; i++)
            {
                if (ctrl.parameters[i].name == "IsFishingBiting") hasFishBiteParam = true;
            }
            Assert.IsTrue(hasFishBiteParam, "Survivor3P controller must have IsFishingBiting parameter.");

            var atkSm = ctrl.layers[3].stateMachine;
            var stateNames = new HashSet<string>();
            for (int i = 0; i < atkSm.states.Length; i++)
            {
                stateNames.Add(atkSm.states[i].state.name);
            }
            Assert.IsTrue(stateNames.Contains("FishCast"), "Missing FishCast state.");
            Assert.IsTrue(stateNames.Contains("FishWait"), "Missing FishWait state.");
            Assert.IsTrue(stateNames.Contains("FishBite"), "Missing FishBite state.");
            Assert.IsTrue(stateNames.Contains("FishReel"), "Missing FishReel state.");
        }
    }
}
