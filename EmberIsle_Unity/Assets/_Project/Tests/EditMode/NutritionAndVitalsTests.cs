using NUnit.Framework;
using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Tests.EditMode
{
    public sealed class NutritionAndVitalsTests
    {
        private ItemDataSO MakeFood(string id, float bonusHp, float bonusStam, float duration = 100f)
        {
            var so = ScriptableObject.CreateInstance<ItemDataSO>();
            so.itemId = id;
            so.displayName = id;
            so.isFood = true;
            so.nutritionBonusHp = bonusHp;
            so.nutritionBonusStamina = bonusStam;
            so.nutritionDurationSeconds = duration;
            return so;
        }

        [Test]
        public void ThreeSlotNutrition_RaisesMaxHpAndStamina_BlocksDuplicateAbove25Percent()
        {
            var vitals = new SurvivalVitalsModel(100f, 100f);
            var steak = MakeFood("CookedMeat", 35f, 20f, 100f);
            var berry = MakeFood("WildBerry", 10f, 25f, 100f);
            var soup = MakeFood("MushroomSoup", 45f, 40f, 100f);

            Assert.IsTrue(vitals.Nutrition.TryEat(steak, out _));
            Assert.IsFalse(vitals.Nutrition.TryEat(steak, out _)); // duplicate blocked while >25%
            Assert.IsTrue(vitals.Nutrition.TryEat(berry, out _));
            Assert.IsTrue(vitals.Nutrition.TryEat(soup, out _));

            Assert.AreEqual(190f, vitals.MaxHp, 0.01f);
            Assert.AreEqual(185f, vitals.MaxStamina, 0.01f);

            // Advance 80s -> steak drops to 20% (<25%), so refreshing is allowed
            vitals.Nutrition.Tick(80f);
            Assert.IsTrue(vitals.Nutrition.TryEat(steak, out _));

            Object.DestroyImmediate(steak);
            Object.DestroyImmediate(berry);
            Object.DestroyImmediate(soup);
        }

        [Test]
        public void CozyMode_ZeroDrainMultipliersPreserveThirstAndWarmth()
        {
            var mode = ScriptableObject.CreateInstance<SurvivalModeConfigSO>();
            mode.modeType = GameModeType.CozySandbox;
            mode.thirstDrainMultiplier = 0f;
            mode.warmthDrainMultiplier = 0f;
            mode.startingHp = 120f;
            mode.startingStamina = 140f;

            var vitals = new SurvivalVitalsModel(100f, 100f);
            vitals.ConfigureFromMode(mode);
            vitals.ResetForRespawn();
            vitals.Tick(30f, ambientTempCelsius: 5f, warmthSourceBonus: 0f, sheltered: false, hasFireNearby: false, sprinting: false);

            Assert.AreEqual(100f, vitals.Thirst, 0.01f);
            Assert.AreEqual(100f, vitals.Warmth, 0.01f);
            Assert.IsFalse(vitals.IsDead);
            Object.DestroyImmediate(mode);
        }

        [Test]
        public void ShelteredWithFire_GrantsRestedBuff()
        {
            var vitals = new SurvivalVitalsModel(100f, 100f);
            vitals.Tick(1f, ambientTempCelsius: 12f, warmthSourceBonus: 18f, sheltered: true, hasFireNearby: true, sprinting: false);

            Assert.IsTrue(vitals.IsSheltered);
            Assert.IsTrue(vitals.IsRested);
        }

        [Test]
        public void FoodBuffs_ApplyHydrationWarmthRegenAndSovereignAura()
        {
            var baseVitals = new SurvivalVitalsModel(100f, 100f);
            var buffVitals = new SurvivalVitalsModel(100f, 100f);

            var hydra = MakeFood("SeaGrapeCitrusSalad", 38f, 50f, 200f);
            hydra.foodBuffType = FoodBuffType.OceanHydration;
            hydra.foodBuffMagnitude = 0.40f;
            hydra.foodBuffSummary = "-40% Thirst";

            var warm = MakeFood("SpicyTomYumPrawn", 52f, 50f, 200f);
            warm.foodBuffType = FoodBuffType.EmberWarmth;
            warm.foodBuffMagnitude = 0.40f;
            warm.foodBuffSummary = "-40% Cold";

            var feast = MakeFood("SovereignOceanFeast", 72f, 60f, 360f);
            feast.foodBuffType = FoodBuffType.SovereignFeast;
            feast.foodBuffMagnitude = 1.0f;
            feast.foodBuffSummary = "All-Aura Feast";

            Assert.IsTrue(buffVitals.Nutrition.TryEat(hydra, out _));
            Assert.IsTrue(buffVitals.Nutrition.TryEat(warm, out _));
            Assert.IsTrue(buffVitals.Nutrition.TryEat(feast, out _));

            baseVitals.Tick(20f, ambientTempCelsius: 0f, warmthSourceBonus: 0f, sheltered: false, hasFireNearby: false, sprinting: false, isNight: true);
            buffVitals.Tick(20f, ambientTempCelsius: 0f, warmthSourceBonus: 0f, sheltered: false, hasFireNearby: false, sprinting: false, isNight: true);

            Assert.Greater(buffVitals.Thirst, baseVitals.Thirst, "OceanHydration must slow thirst drain.");
            Assert.Greater(buffVitals.Warmth, baseVitals.Warmth, "EmberWarmth must slow cold drain.");
            Assert.Greater(buffVitals.Nutrition.GetBuffTotal(FoodBuffType.SwiftStride), 0f, "SovereignFeast must contribute SwiftStride aura.");
            Assert.Greater(buffVitals.Nutrition.GetBuffTotal(FoodBuffType.HunterStrike), 0f, "SovereignFeast must contribute HunterStrike aura.");
            Assert.IsFalse(string.IsNullOrEmpty(buffVitals.ToSnapshot().activeBuffsSummary), "VitalsSnapshot must publish activeBuffsSummary.");

            Object.DestroyImmediate(hydra);
            Object.DestroyImmediate(warm);
            Object.DestroyImmediate(feast);
        }
    }
}
