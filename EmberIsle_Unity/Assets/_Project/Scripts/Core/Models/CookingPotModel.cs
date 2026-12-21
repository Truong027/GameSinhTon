using System.Collections.Generic;
using UnityEngine;

namespace EmberIsle.Core
{
    public sealed class CookingPotModel
    {
        public const int IngredientSlotCount = 3;
        public const int SpiceSlotCount = 2;
        public const float DefaultCookDuration = 5.0f;

        private ItemStack _fuelSlot;
        private readonly ItemStack[] _ingredientSlots = new ItemStack[IngredientSlotCount];
        private readonly ItemStack[] _spiceSlots = new ItemStack[SpiceSlotCount];
        private ItemStack _outputSlot;

        private readonly Dictionary<ItemDataSO, int> _inputCounts = new Dictionary<ItemDataSO, int>(8);

        public ItemStack FuelSlot => _fuelSlot;
        public float FuelRemainingSeconds { get; private set; }
        public ItemStack OutputSlot => _outputSlot;
        public bool IsCooking { get; private set; }
        public float CookElapsed { get; private set; }
        public float CookDuration { get; private set; } = DefaultCookDuration;
        public float CookProgress => IsCooking && CookDuration > 0.01f ? Mathf.Clamp01(CookElapsed / CookDuration) : 0f;
        public CraftingRecipeSO ActiveRecipe { get; private set; }
        public CraftingRecipeSO MatchedRecipe { get; private set; }

        public ItemStack GetIngredientSlot(int index)
        {
            if (index < 0 || index >= _ingredientSlots.Length) return default;
            return _ingredientSlots[index];
        }

        public ItemStack GetSpiceSlot(int index)
        {
            if (index < 0 || index >= _spiceSlots.Length) return default;
            return _spiceSlots[index];
        }

        public bool TryInsertFuel(ItemDataSO item, int count = 1)
        {
            if (item == null || !item.isCampfireFuel || count <= 0) return false;
            return TryAddToStack(ref _fuelSlot, item, count);
        }

        public bool TryInsertIngredient(ItemDataSO item, int count = 1)
        {
            if (item == null || count <= 0 || IsCooking) return false;
            if (!TryAddToArray(_ingredientSlots, item, count)) return false;
            return true;
        }

        public bool TryInsertSpice(ItemDataSO item, int count = 1)
        {
            if (item == null || !item.isCookingSpice || count <= 0 || IsCooking) return false;
            return TryAddToArray(_spiceSlots, item, count);
        }

        public bool TryInsertAuto(ItemDataSO item, int count = 1)
        {
            if (item == null || count <= 0) return false;
            if (item.isCampfireFuel) return TryInsertFuel(item, count);
            if (IsCooking) return false;
            if (item.isCookingSpice) return TryInsertSpice(item, count);
            return TryInsertIngredient(item, count);
        }

        public ItemStack TakeFuel()
        {
            ItemStack s = _fuelSlot;
            _fuelSlot.Clear();
            return s;
        }

        public ItemStack TakeIngredient(int index)
        {
            if (IsCooking || index < 0 || index >= _ingredientSlots.Length) return default;
            ItemStack s = _ingredientSlots[index];
            _ingredientSlots[index].Clear();
            return s;
        }

        public ItemStack TakeSpice(int index)
        {
            if (IsCooking || index < 0 || index >= _spiceSlots.Length) return default;
            ItemStack s = _spiceSlots[index];
            _spiceSlots[index].Clear();
            return s;
        }

        public ItemStack TakeOutput()
        {
            ItemStack s = _outputSlot;
            _outputSlot.Clear();
            return s;
        }

        public void AddBurnSeconds(float seconds)
        {
            if (seconds > 0f) FuelRemainingSeconds += seconds;
        }

        public bool HasAnyUsableFuel()
        {
            return FuelRemainingSeconds > 0.1f || (!_fuelSlot.IsEmpty && _fuelSlot.item.isCampfireFuel);
        }

        public CraftingRecipeSO EvaluateMatchedRecipe(CraftingRecipeSO[] recipes)
        {
            MatchedRecipe = null;
            if (recipes == null || recipes.Length == 0) return null;

            _inputCounts.Clear();
            AccumulateSlots(_ingredientSlots);
            AccumulateSlots(_spiceSlots);
            if (_inputCounts.Count == 0) return null;

            CraftingRecipeSO best = null;
            int bestIngredientSum = -1;
            int bestTypeCount = -1;

            for (int i = 0; i < recipes.Length; i++)
            {
                CraftingRecipeSO r = recipes[i];
                if (r == null || r.outputItem == null || r.ingredients == null || r.ingredients.Length == 0) continue;
                if (r.requiredStation != CraftingStationType.CookingPot && r.requiredStation != CraftingStationType.Campfire) continue;

                bool matches = true;
                int totalUnits = 0;
                for (int k = 0; k < r.ingredients.Length; k++)
                {
                    ItemDataSO req = r.ingredients[k].item;
                    int need = r.ingredients[k].count;
                    if (req == null || need <= 0 || !_inputCounts.TryGetValue(req, out int have) || have < need)
                    {
                        matches = false;
                        break;
                    }
                    totalUnits += need;
                }

                if (!matches) continue;
                if (r.ingredients.Length > bestTypeCount || (r.ingredients.Length == bestTypeCount && totalUnits > bestIngredientSum))
                {
                    best = r;
                    bestTypeCount = r.ingredients.Length;
                    bestIngredientSum = totalUnits;
                }
            }

            MatchedRecipe = best;
            return best;
        }

        public bool CanStartCook(CraftingRecipeSO[] recipes, out string reason)
        {
            if (IsCooking)
            {
                reason = "Pot is already simmering...";
                return false;
            }
            if (!_outputSlot.IsEmpty)
            {
                reason = "Collect finished dish first.";
                return false;
            }

            CraftingRecipeSO match = EvaluateMatchedRecipe(recipes);
            if (match == null)
            {
                reason = "Add valid ingredients & spices.";
                return false;
            }
            if (!HasAnyUsableFuel())
            {
                reason = "Add firewood or charcoal fuel.";
                return false;
            }

            reason = string.Empty;
            return true;
        }

        public bool TryStartCook(CraftingRecipeSO[] recipes, out string message, float cookDurationSeconds = DefaultCookDuration)
        {
            if (!CanStartCook(recipes, out message)) return false;

            CraftingRecipeSO match = MatchedRecipe;
            if (FuelRemainingSeconds <= 0.1f && !_fuelSlot.IsEmpty && _fuelSlot.item.isCampfireFuel)
            {
                FuelRemainingSeconds += Mathf.Max(10f, _fuelSlot.item.fuelBurnSeconds);
                _fuelSlot.count -= 1;
                if (_fuelSlot.count <= 0) _fuelSlot.Clear();
            }

            // Consume recipe ingredients from ingredientSlots first, then spiceSlots
            for (int k = 0; k < match.ingredients.Length; k++)
            {
                ItemDataSO req = match.ingredients[k].item;
                int remain = match.ingredients[k].count;
                remain = ConsumeFromArray(_spiceSlots, req, remain);
                remain = ConsumeFromArray(_ingredientSlots, req, remain);
                if (remain > 0)
                {
                    remain = ConsumeFromArray(_spiceSlots, req, remain);
                }
            }

            ActiveRecipe = match;
            CookDuration = Mathf.Max(1f, cookDurationSeconds);
            CookElapsed = 0f;
            IsCooking = true;
            EvaluateMatchedRecipe(recipes);
            message = $"Simmering {match.outputItem.displayName}...";
            return true;
        }

        public void Tick(float deltaTime, out ItemDataSO completedItem, out int completedCount)
        {
            completedItem = null;
            completedCount = 0;
            if (deltaTime <= 0f) return;

            if (FuelRemainingSeconds > 0f)
            {
                FuelRemainingSeconds = Mathf.Max(0f, FuelRemainingSeconds - deltaTime);
            }

            if (!IsCooking || ActiveRecipe == null) return;

            if (FuelRemainingSeconds <= 0f && !_fuelSlot.IsEmpty && _fuelSlot.item.isCampfireFuel)
            {
                FuelRemainingSeconds += Mathf.Max(10f, _fuelSlot.item.fuelBurnSeconds);
                _fuelSlot.count -= 1;
                if (_fuelSlot.count <= 0) _fuelSlot.Clear();
            }

            if (FuelRemainingSeconds <= 0f) return;

            CookElapsed += deltaTime;
            if (CookElapsed >= CookDuration)
            {
                completedItem = ActiveRecipe.outputItem;
                completedCount = Mathf.Max(1, ActiveRecipe.outputCount);
                _outputSlot = new ItemStack
                {
                    item = completedItem,
                    count = completedCount,
                    durability = completedItem.hasDurability ? completedItem.maxDurability : 0f
                };
                IsCooking = false;
                CookElapsed = 0f;
                ActiveRecipe = null;
            }
        }

        public void ClearInputs()
        {
            for (int i = 0; i < _ingredientSlots.Length; i++) _ingredientSlots[i].Clear();
            for (int i = 0; i < _spiceSlots.Length; i++) _spiceSlots[i].Clear();
        }

        private void AccumulateSlots(ItemStack[] arr)
        {
            for (int i = 0; i < arr.Length; i++)
            {
                if (arr[i].IsEmpty) continue;
                ItemDataSO item = arr[i].item;
                _inputCounts.TryGetValue(item, out int prev);
                _inputCounts[item] = prev + arr[i].count;
            }
        }

        private static bool TryAddToArray(ItemStack[] arr, ItemDataSO item, int count)
        {
            for (int i = 0; i < arr.Length; i++)
            {
                if (!arr[i].IsEmpty && arr[i].item == item && arr[i].count + count <= item.maxStack)
                {
                    arr[i].count += count;
                    return true;
                }
            }
            for (int i = 0; i < arr.Length; i++)
            {
                if (arr[i].IsEmpty)
                {
                    arr[i] = new ItemStack { item = item, count = count, durability = item.hasDurability ? item.maxDurability : 0f };
                    return true;
                }
            }
            return false;
        }

        private static bool TryAddToStack(ref ItemStack slot, ItemDataSO item, int count)
        {
            if (slot.IsEmpty)
            {
                slot = new ItemStack { item = item, count = count };
                return true;
            }
            if (slot.item == item && slot.count + count <= item.maxStack)
            {
                slot.count += count;
                return true;
            }
            return false;
        }

        private static int ConsumeFromArray(ItemStack[] arr, ItemDataSO item, int remain)
        {
            if (remain <= 0 || item == null) return remain;
            for (int i = 0; i < arr.Length && remain > 0; i++)
            {
                if (arr[i].IsEmpty || arr[i].item != item) continue;
                int take = Mathf.Min(arr[i].count, remain);
                arr[i].count -= take;
                remain -= take;
                if (arr[i].count <= 0) arr[i].Clear();
            }
            return remain;
        }
    }
}
