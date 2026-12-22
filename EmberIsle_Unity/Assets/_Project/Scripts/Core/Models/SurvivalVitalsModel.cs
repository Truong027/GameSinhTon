using System.Text;
using UnityEngine;

namespace EmberIsle.Core
{
    public sealed class SurvivalVitalsModel
    {
        private float _baseMaxHp;
        private float _baseMaxStamina;
        private readonly StringBuilder _buffSummarySb = new StringBuilder(128);

        public NutritionModel Nutrition { get; } = new NutritionModel(3);

        public float Hp { get; private set; }
        public float MaxHp => _baseMaxHp + Nutrition.BonusMaxHp;

        public float Stamina { get; private set; }
        public float MaxStamina => _baseMaxStamina + Nutrition.BonusMaxStamina;

        public float Thirst { get; private set; }
        public float MaxThirst { get; } = 100f;

        public float Warmth { get; private set; }
        public float MaxWarmth { get; } = 100f;

        public bool IsSheltered { get; private set; }
        public float RestedRemainingSeconds { get; private set; }
        public bool IsRested => RestedRemainingSeconds > 0f;
        public bool IsDead => Hp <= 0f;

        public float ThirstDrainMultiplier { get; set; } = 1f;
        public float WarmthDrainMultiplier { get; set; } = 1f;

        public SurvivalVitalsModel(float baseMaxHp = 100f, float baseMaxStamina = 100f)
        {
            _baseMaxHp = Mathf.Max(10f, baseMaxHp);
            _baseMaxStamina = Mathf.Max(10f, baseMaxStamina);
            ResetForRespawn();
        }

        public void ConfigureFromMode(SurvivalModeConfigSO mode)
        {
            if (mode == null) return;
            _baseMaxHp = Mathf.Max(10f, mode.startingHp);
            _baseMaxStamina = Mathf.Max(10f, mode.startingStamina);
            ThirstDrainMultiplier = Mathf.Max(0f, mode.thirstDrainMultiplier);
            WarmthDrainMultiplier = Mathf.Max(0f, mode.warmthDrainMultiplier);
            Hp = Mathf.Min(Hp, MaxHp);
            Stamina = Mathf.Min(Stamina, MaxStamina);
        }

        public void ResetForRespawn()
        {
            Nutrition.Clear();
            Hp = MaxHp;
            Stamina = MaxStamina;
            Thirst = MaxThirst;
            Warmth = MaxWarmth;
            RestedRemainingSeconds = 0f;
        }

        public void Tick(float deltaTime, float ambientTempCelsius, float warmthSourceBonus, bool sheltered, bool hasFireNearby, bool sprinting, bool isNight = false)
        {
            if (deltaTime <= 0f || IsDead) return;

            IsSheltered = sheltered;
            Nutrition.Tick(deltaTime);

            // Clamp HP/Stamina if food expired
            Hp = Mathf.Min(Hp, MaxHp);
            Stamina = Mathf.Min(Stamina, MaxStamina);

            // Rested buff builds/refreshes inside sheltered base with fire
            if (sheltered && hasFireNearby)
            {
                RestedRemainingSeconds = 300f;
            }
            else if (RestedRemainingSeconds > 0f)
            {
                RestedRemainingSeconds = Mathf.Max(0f, RestedRemainingSeconds - deltaTime);
            }

            // Food Buff multipliers (capped for Blood Moon balance)
            float hydrationReduce = Mathf.Clamp(Nutrition.GetBuffTotal(FoodBuffType.OceanHydration), 0f, 0.55f);
            float coldReduce = Mathf.Clamp(Nutrition.GetBuffTotal(FoodBuffType.EmberWarmth), 0f, 0.55f);
            float lungsBonus = Mathf.Clamp(Nutrition.GetBuffTotal(FoodBuffType.IronLungs), 0f, 0.50f);
            float nightFuryStam = isNight ? Mathf.Min(0.20f, Nutrition.GetBuffTotal(FoodBuffType.BloodMoonFury)) : 0f;
            float regenBonus = Mathf.Clamp(Nutrition.GetBuffTotal(FoodBuffType.VitalityRegen), 0f, 2.5f);

            // Thirst drain (0.38/sec baseline, slower when sheltered or hydrated buff active)
            float shelterFactor = sheltered ? 0.65f : 1f;
            float thirstDrain = 0.38f * ThirstDrainMultiplier * shelterFactor * (1f - hydrationReduce) * deltaTime;
            Thirst = Mathf.Clamp(Thirst - thirstDrain, 0f, MaxThirst);

            // Warmth dynamics: target equilibrium from ambientTemp + shelter + fire/torch + EmberWarmth buff
            float shelterWarmthBonus = sheltered ? 10f : 0f;
            float buffWarmthBonus = coldReduce * 14f;
            float effectiveTemp = ambientTempCelsius + warmthSourceBonus + shelterWarmthBonus + buffWarmthBonus;
            float comfortThreshold = 18f;

            if (effectiveTemp >= comfortThreshold)
            {
                float recovery = Mathf.Min(18f, (effectiveTemp - comfortThreshold) * 0.9f + 4f);
                Warmth = Mathf.Clamp(Warmth + recovery * deltaTime, 0f, MaxWarmth);
            }
            else
            {
                float coldSeverity = (comfortThreshold - effectiveTemp) * 0.18f;
                Warmth = Mathf.Clamp(Warmth - coldSeverity * WarmthDrainMultiplier * (1f - coldReduce) * deltaTime, 0f, MaxWarmth);
            }

            // Stamina regen vs sprint drain
            float restedStaminaMult = (IsRested ? 1.3f : 1f) * (1f + lungsBonus + nightFuryStam);
            float thirstStaminaMult = Thirst <= 15f ? 0.45f : 1f;
            if (sprinting)
            {
                Stamina = Mathf.Max(0f, Stamina - 16f * deltaTime);
            }
            else
            {
                float regen = 14f * restedStaminaMult * thirstStaminaMult;
                Stamina = Mathf.Min(MaxStamina, Stamina + regen * deltaTime);
            }

            // Exposure / severe dehydration gentle tick (never from 3-slot hunger)
            if (Warmth <= 0f && WarmthDrainMultiplier > 0f)
            {
                Hp = Mathf.Max(0f, Hp - 2.2f * deltaTime);
            }
            if (Thirst <= 0f && ThirstDrainMultiplier > 0f)
            {
                Hp = Mathf.Max(0f, Hp - 1.5f * deltaTime);
            }
            else if (Hp < MaxHp && ((Nutrition.BonusMaxHp > 0f && Thirst > 30f && Warmth > 30f) || (regenBonus > 0f && Thirst > 15f && Warmth > 15f)))
            {
                float baseRate = (Nutrition.BonusMaxHp > 0f && Thirst > 30f && Warmth > 30f) ? (IsRested ? 1.6f : 0.7f) : 0f;
                Hp = Mathf.Min(MaxHp, Hp + (baseRate + regenBonus) * deltaTime);
            }
        }

        public bool TryConsumeStamina(float amount)
        {
            if (amount <= 0f) return true;
            if (Stamina < amount) return false;
            Stamina -= amount;
            return true;
        }

        public void ModifyHp(float delta)
        {
            Hp = Mathf.Clamp(Hp + delta, 0f, MaxHp);
        }

        public void AddThirst(float delta)
        {
            Thirst = Mathf.Clamp(Thirst + delta, 0f, MaxThirst);
        }

        public void AddWarmth(float delta)
        {
            Warmth = Mathf.Clamp(Warmth + delta, 0f, MaxWarmth);
        }

        public void AddStamina(float delta)
        {
            Stamina = Mathf.Clamp(Stamina + delta, 0f, MaxStamina);
        }

        public void SetExactVitals(float hp, float stamina, float thirst, float warmth)
        {
            Hp = Mathf.Clamp(hp, 1f, MaxHp);
            Stamina = Mathf.Clamp(stamina, 0f, MaxStamina);
            Thirst = Mathf.Clamp(thirst, 0f, MaxThirst);
            Warmth = Mathf.Clamp(warmth, 0f, MaxWarmth);
        }

        public bool ApplyConsumable(ItemDataSO item, out string feedback)
        {
            if (item == null)
            {
                feedback = string.Empty;
                return false;
            }

            if (item.isFood)
            {
                if (!Nutrition.TryEat(item, out feedback)) return false;
                if (item.instantHpRestore != 0f) ModifyHp(item.instantHpRestore);
                if (item.instantThirstRestore != 0f) AddThirst(item.instantThirstRestore);
                if (item.instantWarmthRestore != 0f) AddWarmth(item.instantWarmthRestore);
                return true;
            }

            if (item.instantHpRestore != 0f || item.instantThirstRestore != 0f || item.instantWarmthRestore != 0f)
            {
                ModifyHp(item.instantHpRestore);
                AddThirst(item.instantThirstRestore);
                AddWarmth(item.instantWarmthRestore);
                feedback = $"Used {item.displayName}.";
                return true;
            }

            feedback = $"{item.displayName} cannot be consumed.";
            return false;
        }

        private ItemDataSO _cachedBuffF0;
        private ItemDataSO _cachedBuffF1;
        private ItemDataSO _cachedBuffF2;
        private string _cachedBuffSummary = string.Empty;

        public VitalsSnapshot ToSnapshot()
        {
            ItemDataSO f0 = Nutrition.GetSlot(0).food;
            ItemDataSO f1 = Nutrition.GetSlot(1).food;
            ItemDataSO f2 = Nutrition.GetSlot(2).food;
            if (f0 != _cachedBuffF0 || f1 != _cachedBuffF1 || f2 != _cachedBuffF2)
            {
                _cachedBuffF0 = f0;
                _cachedBuffF1 = f1;
                _cachedBuffF2 = f2;
                Nutrition.WriteActiveBuffSummary(_buffSummarySb);
                _cachedBuffSummary = _buffSummarySb.Length > 0 ? _buffSummarySb.ToString() : string.Empty;
            }
            return new VitalsSnapshot
            {
                hp = Hp,
                maxHp = MaxHp,
                stamina = Stamina,
                maxStamina = MaxStamina,
                thirst = Thirst,
                maxThirst = MaxThirst,
                warmth = Warmth,
                maxWarmth = MaxWarmth,
                isSheltered = IsSheltered,
                isRested = IsRested,
                slot0 = ToSlotSnapshot(0),
                slot1 = ToSlotSnapshot(1),
                slot2 = ToSlotSnapshot(2),
                activeBuffsSummary = _cachedBuffSummary
            };
        }

        private FoodSlotSnapshot ToSlotSnapshot(int index)
        {
            ActiveFoodSlot slot = Nutrition.GetSlot(index);
            return new FoodSlotSnapshot
            {
                food = slot.food,
                remainingRatio = slot.Ratio
            };
        }
    }
}
