using System;
using System.Text;
using UnityEngine;

namespace EmberIsle.Core
{
    [Serializable]
    public struct ActiveFoodSlot
    {
        public ItemDataSO food;
        public float remainingSeconds;
        public float maxSeconds;

        public bool IsActive => food != null && remainingSeconds > 0f;
        public float Ratio => maxSeconds > 0f ? Mathf.Clamp01(remainingSeconds / maxSeconds) : 0f;
    }

    public sealed class NutritionModel
    {
        private readonly ActiveFoodSlot[] _slots;

        public int MaxSlots => _slots.Length;

        public NutritionModel(int maxSlots = 3)
        {
            _slots = new ActiveFoodSlot[Mathf.Max(1, maxSlots)];
        }

        public ActiveFoodSlot GetSlot(int index)
        {
            if (index < 0 || index >= _slots.Length) return default;
            return _slots[index];
        }

        public float BonusMaxHp
        {
            get
            {
                float sum = 0f;
                for (int i = 0; i < _slots.Length; i++)
                {
                    if (_slots[i].IsActive) sum += _slots[i].food.nutritionBonusHp;
                }
                return sum;
            }
        }

        public float BonusMaxStamina
        {
            get
            {
                float sum = 0f;
                for (int i = 0; i < _slots.Length; i++)
                {
                    if (_slots[i].IsActive) sum += _slots[i].food.nutritionBonusStamina;
                }
                return sum;
            }
        }

        public bool CanEat(ItemDataSO food, out string rejectReason)
        {
            if (food == null || !food.isFood)
            {
                rejectReason = "Not edible.";
                return false;
            }

            for (int i = 0; i < _slots.Length; i++)
            {
                if (_slots[i].IsActive && _slots[i].food == food)
                {
                    if (_slots[i].Ratio >= 0.25f)
                    {
                        rejectReason = $"Already full on {food.displayName}!";
                        return false;
                    }
                    rejectReason = string.Empty;
                    return true;
                }
            }

            for (int i = 0; i < _slots.Length; i++)
            {
                if (!_slots[i].IsActive)
                {
                    rejectReason = string.Empty;
                    return true;
                }
            }

            rejectReason = "All 3 nutrition slots are full.";
            return false;
        }

        public bool TryEat(ItemDataSO food, out string message)
        {
            if (!CanEat(food, out message)) return false;

            float duration = Mathf.Max(10f, food.nutritionDurationSeconds);

            // Refresh existing food if <25% remaining
            for (int i = 0; i < _slots.Length; i++)
            {
                if (_slots[i].IsActive && _slots[i].food == food)
                {
                    _slots[i].remainingSeconds = duration;
                    _slots[i].maxSeconds = duration;
                    message = $"Refreshed {food.displayName}.";
                    return true;
                }
            }

            // Fill first empty slot
            for (int i = 0; i < _slots.Length; i++)
            {
                if (!_slots[i].IsActive)
                {
                    _slots[i] = new ActiveFoodSlot
                    {
                        food = food,
                        remainingSeconds = duration,
                        maxSeconds = duration
                    };
                    message = $"Ate {food.displayName} (+{food.nutritionBonusHp:0} HP, +{food.nutritionBonusStamina:0} Stam).";
                    return true;
                }
            }

            return false;
        }

        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f) return;
            for (int i = 0; i < _slots.Length; i++)
            {
                if (_slots[i].IsActive)
                {
                    _slots[i].remainingSeconds = Mathf.Max(0f, _slots[i].remainingSeconds - deltaTime);
                    if (_slots[i].remainingSeconds <= 0f)
                    {
                        _slots[i].food = null;
                        _slots[i].maxSeconds = 0f;
                    }
                }
            }
        }

        public void Clear()
        {
            for (int i = 0; i < _slots.Length; i++)
            {
                _slots[i] = default;
            }
        }

        public bool HasBuff(FoodBuffType type)
        {
            if (type == FoodBuffType.None) return false;
            for (int i = 0; i < _slots.Length; i++)
            {
                if (_slots[i].IsActive && _slots[i].food.foodBuffType == type) return true;
            }
            return false;
        }

        public float GetBuffTotal(FoodBuffType type)
        {
            if (type == FoodBuffType.None) return 0f;
            float sum = 0f;
            for (int i = 0; i < _slots.Length; i++)
            {
                if (!_slots[i].IsActive) continue;
                ItemDataSO f = _slots[i].food;
                if (f.foodBuffType == type)
                {
                    sum += f.foodBuffMagnitude;
                }
                else if (f.foodBuffType == FoodBuffType.SovereignFeast)
                {
                    // Sovereign Feast blends balanced multi-stat aura
                    switch (type)
                    {
                        case FoodBuffType.SwiftStride: sum += 0.10f; break;
                        case FoodBuffType.IronLungs: sum += 0.20f; break;
                        case FoodBuffType.VitalityRegen: sum += 1.0f; break;
                        case FoodBuffType.HunterStrike: sum += 0.15f; break;
                        case FoodBuffType.EmberWarmth: sum += 0.20f; break;
                        case FoodBuffType.OceanHydration: sum += 0.20f; break;
                        case FoodBuffType.AnglerLuck: sum += 0.25f; break;
                        case FoodBuffType.ShadowWard: sum += 0.15f; break;
                    }
                }
            }
            return sum;
        }

        public void WriteActiveBuffSummary(StringBuilder sb)
        {
            if (sb == null) return;
            sb.Clear();
            bool any = false;
            for (int i = 0; i < _slots.Length; i++)
            {
                if (!_slots[i].IsActive) continue;
                ItemDataSO f = _slots[i].food;
                if (f.foodBuffType == FoodBuffType.None) continue;
                if (any) sb.Append("  ·  ");
                if (!string.IsNullOrEmpty(f.foodBuffSummary))
                {
                    sb.Append(f.foodBuffSummary);
                }
                else
                {
                    sb.Append(f.foodBuffType.ToString());
                }
                any = true;
            }
        }
    }
}
