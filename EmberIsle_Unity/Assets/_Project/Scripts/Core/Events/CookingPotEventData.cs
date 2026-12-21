using System;

namespace EmberIsle.Core
{
    public enum PotActionKind
    {
        DepositInventorySlot = 0,
        WithdrawFuel = 1,
        WithdrawIngredient = 2,
        WithdrawSpice = 3,
        WithdrawOutput = 4,
        StartCook = 5,
        QuickLoadRecipe = 6,
        ClosePot = 7
    }

    [Serializable]
    public struct CookingPotAction
    {
        public PotActionKind kind;
        public int index;
    }

    [Serializable]
    public sealed class CookingPotSnapshot
    {
        public bool isOpen;
        public bool isCooking;
        public float cookProgress;
        public float fuelRemainingSeconds;
        public string statusMessage;
        public ItemStack fuelSlot;
        public ItemStack[] ingredientSlots = new ItemStack[3];
        public ItemStack[] spiceSlots = new ItemStack[2];
        public ItemStack outputSlot;
        public CraftingRecipeSO matchedRecipe;
        public CraftingRecipeSO[] availablePotRecipes = Array.Empty<CraftingRecipeSO>();
    }
}
