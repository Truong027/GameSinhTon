using UnityEngine;

namespace EmberIsle.Core
{
    [CreateAssetMenu(menuName = "EmberIsle/Data/Item Data", fileName = "Item_New")]
    public sealed class ItemDataSO : ScriptableObject
    {
        [Header("Identity")]
        public string itemId;
        public string displayName;
        [TextArea(2, 4)]
        public string description;
        public ItemCategory category;
        public ItemMeshShape meshShape;
        public ItemTier tier;
        public int harvestTierRequired;
        public Color accentColor = new Color(0.8f, 0.7f, 0.5f, 1f);
        public bool useVisualTint;
        public Color visualTint = Color.white;
        public Sprite icon;

        [Header("Stack & Durability")]
        [Min(1)]
        public int maxStack = 20;
        public bool hasDurability;
        public float maxDurability = 100f;

        [Header("Tool / Weapon / Light")]
        public ToolSpecialtyKind toolSpecialty;
        public float attackDamage = 8f;
        public float treeDamageMultiplier = 1f;
        public float rockDamageMultiplier = 1f;
        public float foliageHarvestMultiplier = 1f;
        public float harvestAreaRadius;
        public float soilDigMultiplier = 1f;
        public float fishingBiteSpeedBonus;
        public float fishingRareLuckBonus;
        public bool isFishingBait;
        public float baitLuckBonus;
        public float useCooldown = 0.45f;
        public float warmthAura;
        public bool repelsShadowStalkers;
        public bool isRangedWeapon;
        public ItemDataSO ammoItem;
        public bool isFishingRod;
        public bool isWateringTool;
        public bool isCropSeed;

        [Header("Food / Nutrition (Valheim 3-Slot)")]
        public bool isFood;
        public float nutritionBonusHp;
        public float nutritionBonusStamina;
        public float nutritionDurationSeconds = 150f;
        public FoodBuffType foodBuffType;
        public float foodBuffMagnitude;
        public string foodBuffSummary;

        [Header("Instant Consumable")]
        public float instantHpRestore;
        public float instantThirstRestore;
        public float instantWarmthRestore;

        [Header("Fuel & Cooking")]
        public bool isCampfireFuel;
        public float fuelBurnSeconds;
        public bool isCookingSpice;
        public bool isCookable;
        public float cookSeconds = 12f;
        public ItemDataSO cookedOutput;
        public float burnAfterCookSeconds = 18f;
        public ItemDataSO burntOutput;

        [Header("Narrative / Deploy")]
        public string inkKnotOnRead;
        public BuildPieceType deployBuildType;
        public BoatKind deployBoatKind;

        [Header("Grip & Hand Alignment")]
        public Vector3 gripPositionOffset;
        public Vector3 gripRotationOffset;
        [Range(0.45f, 1.0f)]
        public float fingerCurlScale = 0.85f;
        public bool useOffHandIkTarget;
        public Vector3 offHandLocalPosition;
        public Vector3 offHandLocalRotation;

        [Header("3D Prefabs")]
        public Mesh itemMesh;
        public GameObject worldPrefab;
        public GameObject viewmodelPrefab;
    }
}
