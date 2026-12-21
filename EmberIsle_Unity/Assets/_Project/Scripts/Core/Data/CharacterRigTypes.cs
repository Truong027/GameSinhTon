using System;
using UnityEngine;

namespace EmberIsle.Core
{
    public enum ItemGripPose
    {
        Open = 0,
        Grip = 1,
        ToolGrip = 1,
        Pinch = 2,
        PalmCarry = 2,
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
            if (item.isFood ||
                item.isCropSeed ||
                item.category == ItemCategory.Consumable ||
                item.category == ItemCategory.Relic ||
                item.category == ItemCategory.Resource ||
                item.category == ItemCategory.Narrative)
            {
                return ItemGripPose.Pinch;
            }
            if (item.meshShape == ItemMeshShape.FlintKnife ||
                item.category == ItemCategory.Tool ||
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

        public static bool UsesPalmSocket(ItemGripPose pose)
        {
            return pose == ItemGripPose.Pinch;
        }

        /// <summary>
        /// Aligns carried visuals flush onto the supinated palm socket (PalmCarry) or refines 1P Torch framing (ToolGrip).
        /// Called only on equip changes (0 B/frame in Update/LateUpdate).
        /// </summary>
        public static void ApplyHeldVisualPose(Transform visualRoot, ItemDataSO item, ItemGripPose grip, bool isFirstPerson)
        {
            if (visualRoot == null) return;

            if (grip == ItemGripPose.Pinch)
            {
                float scale = 1f;
                Bounds combined = default;
                bool hasBounds = false;
                MeshFilter[] mfs = visualRoot.GetComponentsInChildren<MeshFilter>(true);
                for (int i = 0; i < mfs.Length; i++)
                {
                    Mesh m = mfs[i] != null ? mfs[i].sharedMesh : null;
                    if (m == null) continue;
                    Bounds b = m.bounds;
                    if (!hasBounds)
                    {
                        combined = b;
                        hasBounds = true;
                    }
                    else
                    {
                        combined.Encapsulate(b);
                    }
                }

                if (hasBounds)
                {
                    float maxHoriz = Mathf.Max(combined.size.x, combined.size.z);
                    if (maxHoriz > 0.30f)
                    {
                        scale = Mathf.Clamp(0.24f / maxHoriz, 0.50f, 1.0f);
                    }
                    visualRoot.localScale = Vector3.one * scale;
                    visualRoot.localRotation = Quaternion.identity;
                    visualRoot.localPosition = new Vector3(
                        -combined.center.x * scale,
                        -combined.min.y * scale + 0.004f,
                        -combined.center.z * scale);
                }
                else
                {
                    visualRoot.localScale = Vector3.one;
                    visualRoot.localRotation = Quaternion.identity;
                    visualRoot.localPosition = Vector3.zero;
                }
                return;
            }

            visualRoot.localScale = Vector3.one;
            if (isFirstPerson && item != null && item.repelsShadowStalkers)
            {
                visualRoot.localPosition = new Vector3(0.03f, -0.04f, 0.02f);
                visualRoot.localRotation = Quaternion.Euler(4f, 0f, -6f);
            }
            else
            {
                visualRoot.localPosition = Vector3.zero;
                visualRoot.localRotation = Quaternion.identity;
            }
        }
    }
}
