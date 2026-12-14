namespace EmberIsle.Core
{
    public static class CraftingLogic
    {
        public static RecipeCraftStatus EvaluateRecipe(
            CraftingRecipeSO recipe,
            InventoryModel inventory,
            CraftingStationType activeStation,
            bool freeBuildMode = false)
        {
            if (recipe == null || recipe.outputItem == null || inventory == null)
            {
                return RecipeCraftStatus.MissingIngredients;
            }

            if (recipe.requiredStation != CraftingStationType.Hand && recipe.requiredStation != activeStation && !freeBuildMode)
            {
                return RecipeCraftStatus.NeedsStation;
            }

            if (freeBuildMode)
            {
                return RecipeCraftStatus.Craftable;
            }

            return inventory.HasIngredients(recipe.ingredients)
                ? RecipeCraftStatus.Craftable
                : RecipeCraftStatus.MissingIngredients;
        }

        public static bool TryCraft(
            CraftingRecipeSO recipe,
            InventoryModel inventory,
            CraftingStationType activeStation,
            bool freeBuildMode = false)
        {
            if (EvaluateRecipe(recipe, inventory, activeStation, freeBuildMode) != RecipeCraftStatus.Craftable)
            {
                return false;
            }

            if (!freeBuildMode && recipe.ingredients != null)
            {
                for (int i = 0; i < recipe.ingredients.Length; i++)
                {
                    IngredientAmount ing = recipe.ingredients[i];
                    if (ing.item == null) continue;
                    if (!inventory.RemoveItem(ing.item, ing.count))
                    {
                        return false;
                    }
                }
            }

            int leftover = inventory.AddItem(recipe.outputItem, recipe.outputCount);
            return leftover == 0;
        }
    }
}
