using NUnit.Framework;
using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Tests.EditMode
{
    public sealed class CraftingLogicTests
    {
        [Test]
        public void EvaluateAndCraft_RespectsStationAndConsumesIngredients()
        {
            var inv = new InventoryModel(8, 4);
            var wood = ScriptableObject.CreateInstance<ItemDataSO>();
            wood.itemId = "WoodLog";
            wood.maxStack = 20;

            var fiber = ScriptableObject.CreateInstance<ItemDataSO>();
            fiber.itemId = "PlantFiber";
            fiber.maxStack = 20;

            var bow = ScriptableObject.CreateInstance<ItemDataSO>();
            bow.itemId = "HuntingBow";
            bow.maxStack = 1;

            var recipe = ScriptableObject.CreateInstance<CraftingRecipeSO>();
            recipe.outputItem = bow;
            recipe.outputCount = 1;
            recipe.requiredStation = CraftingStationType.Workbench;
            recipe.ingredients = new[]
            {
                new IngredientAmount { item = wood, count = 2 },
                new IngredientAmount { item = fiber, count = 4 }
            };

            inv.AddItem(wood, 2);
            inv.AddItem(fiber, 4);

            Assert.AreEqual(RecipeCraftStatus.NeedsStation, CraftingLogic.EvaluateRecipe(recipe, inv, CraftingStationType.Hand));
            Assert.AreEqual(RecipeCraftStatus.Craftable, CraftingLogic.EvaluateRecipe(recipe, inv, CraftingStationType.Workbench));
            Assert.IsTrue(CraftingLogic.TryCraft(recipe, inv, CraftingStationType.Workbench));
            Assert.AreEqual(0, inv.CountOf(wood));
            Assert.AreEqual(0, inv.CountOf(fiber));
            Assert.AreEqual(1, inv.CountOf(bow));

            Object.DestroyImmediate(wood);
            Object.DestroyImmediate(fiber);
            Object.DestroyImmediate(bow);
            Object.DestroyImmediate(recipe);
        }
    }
}
