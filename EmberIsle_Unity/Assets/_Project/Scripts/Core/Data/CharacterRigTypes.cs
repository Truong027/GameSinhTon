using System;

namespace EmberIsle.Core
{
    public enum ItemGripPose
    {
        Open = 0,
        Grip = 1,
        Pinch = 2,
        BowHold = 3,
        TwoHanded = 4
    }

    public enum HairPhysicsPreset
    {
        Natural = 0,
        Flowing = 1,
        Compact = 2
    }

    public enum HairPhysicsOverride
    {
        UseRoleDefaults = 0,
        Natural = 1,
        Flowing = 2,
        Compact = 3
    }

    public enum HairChainRole
    {
        Back = 0,
        Side = 1,
        Bangs = 2,
        Tail = 3
    }

    [Serializable]
    public struct HairSpringParams
    {
        public float stiffness;
        public float damping;
        public float gravity;
        public float windScale;
        public float maxAngleDeg;
    }

    public static class ItemGripResolver
    {
        public static ItemGripPose Resolve(ItemDataSO item)
        {
            if (item == null) return ItemGripPose.Open;
            if (item.isRangedWeapon) return ItemGripPose.BowHold;
            if (item.isFishingRod ||
                item.meshShape == ItemMeshShape.WoodSpear ||
                item.meshShape == ItemMeshShape.IronSpear ||
                item.meshShape == ItemMeshShape.ObsidianSpear)
            {
                return ItemGripPose.TwoHanded;
            }
            if (item.meshShape == ItemMeshShape.FlintKnife ||
                item.isFood ||
                item.isCropSeed ||
                item.category == ItemCategory.Consumable ||
                item.category == ItemCategory.Relic ||
                item.category == ItemCategory.Resource ||
                item.category == ItemCategory.Narrative)
            {
                return ItemGripPose.Pinch;
            }
            if (item.category == ItemCategory.Tool ||
                item.category == ItemCategory.Weapon ||
                item.repelsShadowStalkers)
            {
                return ItemGripPose.Grip;
            }
            return ItemGripPose.Open;
        }

        public static bool UsesLeftHandSocket(ItemGripPose pose)
        {
            return pose == ItemGripPose.BowHold;
        }
    }
}
