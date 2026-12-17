using System;
using UnityEngine;

namespace EmberIsle.Core
{
    [Serializable]
    public sealed class InventorySnapshot
    {
        public ItemStack[] slots = Array.Empty<ItemStack>();
        public ItemStack cursorStack;
        public int selectedHotbarIndex;
        public CraftingStationType nearbyStation;
        public bool freeBuildCost;
        public float buildCostMultiplier = 1f;
        public string weatherName = "CLEAR";
        public bool isSwimming;
        public int usedSlotCount;
        public bool isInventoryOpen;

        public int CountOf(ItemDataSO item)
        {
            if (item == null || slots == null) return 0;
            int total = 0;
            for (int i = 0; i < slots.Length; i++)
            {
                if (!slots[i].IsEmpty && slots[i].item == item)
                {
                    total += slots[i].count;
                }
            }
            return total;
        }

        public bool HasIngredients(IngredientAmount[] ingredients, bool freeCost)
        {
            if (freeCost) return true;
            if (ingredients == null) return true;
            for (int i = 0; i < ingredients.Length; i++)
            {
                if (ingredients[i].item == null) continue;
                if (CountOf(ingredients[i].item) < ingredients[i].count) return false;
            }
            return true;
        }

        public RecipeCraftStatus EvaluateRecipe(CraftingRecipeSO recipe)
        {
            if (recipe == null || recipe.outputItem == null) return RecipeCraftStatus.MissingIngredients;
            if (!freeBuildCost && recipe.requiredStation != CraftingStationType.Hand && nearbyStation != recipe.requiredStation)
                return RecipeCraftStatus.NeedsStation;
            if (!HasIngredients(recipe.ingredients, freeBuildCost))
                return RecipeCraftStatus.MissingIngredients;
            return RecipeCraftStatus.Craftable;
        }
    }

    [CreateAssetMenu(menuName = "EmberIsle/Events/Inventory Snapshot Event Channel", fileName = "Ev_InventorySnapshot")]
    public sealed class InventorySnapshotEventChannelSO : ScriptableObject
    {
        public event Action<InventorySnapshot> Raised;
        public void Raise(InventorySnapshot snapshot) => Raised?.Invoke(snapshot);
    }
}
