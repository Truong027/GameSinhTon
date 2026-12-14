using System;
using UnityEngine;

namespace EmberIsle.Core
{
    [Serializable]
    public struct IngredientAmount
    {
        public ItemDataSO item;
        [Min(1)]
        public int count;
    }

    [CreateAssetMenu(menuName = "EmberIsle/Data/Crafting Recipe", fileName = "Recipe_New")]
    public sealed class CraftingRecipeSO : ScriptableObject
    {
        public string recipeId;
        public ItemDataSO outputItem;
        [Min(1)]
        public int outputCount = 1;
        public CraftingStationType requiredStation = CraftingStationType.Hand;
        public IngredientAmount[] ingredients = Array.Empty<IngredientAmount>();
    }
}
