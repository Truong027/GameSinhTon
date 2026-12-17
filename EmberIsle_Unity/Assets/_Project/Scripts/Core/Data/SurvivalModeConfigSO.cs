using UnityEngine;

namespace EmberIsle.Core
{
    [CreateAssetMenu(menuName = "EmberIsle/Config/Survival Mode Config", fileName = "Mode_New")]
    public sealed class SurvivalModeConfigSO : ScriptableObject
    {
        public GameModeType modeType = GameModeType.Survival;
        public string displayName = "Survival";
        [TextArea(2, 3)]
        public string summary;

        [Header("Vitals & Needs")]
        public float thirstDrainMultiplier = 1f;
        public float warmthDrainMultiplier = 1f;
        public float startingHp = 100f;
        public float startingStamina = 100f;

        [Header("Day/Night & Blood Moon")]
        public float dayLengthSeconds = 240f;
        [Range(0f, 1f)]
        public float startingNormalizedTime = 0.28f;
        [Tooltip("0 disables Blood Moon")]
        public int bloodMoonIntervalDays = 3;

        [Header("Threats & Death Rules")]
        public bool spawnNightStalkers = true;
        public float enemyDamageMultiplier = 1f;
        public bool dropInventoryOnDeath = true;
        public bool permadeath;

        [Header("Building")]
        public bool freeBuildCost;
        [Range(0.1f, 2f)]
        public float buildCostMultiplier = 1f;

        public int ResolveBuildCost(int baseCount)
        {
            if (freeBuildCost || baseCount <= 0) return 0;
            return Mathf.Max(1, Mathf.CeilToInt(baseCount * Mathf.Max(0.05f, buildCostMultiplier)));
        }
    }
}
