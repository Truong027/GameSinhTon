using System;
using UnityEngine;

namespace EmberIsle.Core
{
    public enum SurvivalActionAnim
    {
        AttackSwing = 0,
        AttackMelee = 1,
        ChopTree = 2,
        MineOre = 3,
        BowDraw = 4,
        FishCast = 5,
        FishReel = 6,
        GatherPickup = 7
    }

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
                item.category == ItemCategory.Deployable ||
                item.category == ItemCategory.Farming ||
                item.category == ItemCategory.Consumable ||
                item.category == ItemCategory.Relic ||
                item.category == ItemCategory.Resource ||
                item.category == ItemCategory.Narrative)
            {
                return ItemGripPose.Pinch;
            }
            if (item.meshShape == ItemMeshShape.FlintKnife ||
                item.toolSpecialty == ToolSpecialtyKind.Shears ||
                item.toolSpecialty == ToolSpecialtyKind.Sickle ||
                item.toolSpecialty == ToolSpecialtyKind.Shovel ||
                item.toolSpecialty == ToolSpecialtyKind.Hoe ||
                item.toolSpecialty == ToolSpecialtyKind.Hammer ||
                item.toolSpecialty == ToolSpecialtyKind.Saw ||
                item.toolSpecialty == ToolSpecialtyKind.Chisel ||
                item.category == ItemCategory.Tool ||
                item.category == ItemCategory.Weapon ||
                item.repelsShadowStalkers)
            {
                return ItemGripPose.Grip;
            }
            return ItemGripPose.Pinch;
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
        /// Returns exact physical shaft radius (meters) per tool/weapon family for SurfaceAwareFingerSolver.
        /// </summary>
        public static float EstimateShaftRadius(ItemDataSO item)
        {
            if (item == null) return 0.0170f;
            if (item.meshShape == ItemMeshShape.FlintKnife ||
                item.meshShape == ItemMeshShape.CopperSword ||
                item.meshShape == ItemMeshShape.IronSword ||
                item.meshShape == ItemMeshShape.SteelMachete ||
                item.toolSpecialty == ToolSpecialtyKind.Shears ||
                item.toolSpecialty == ToolSpecialtyKind.Sickle ||
                item.toolSpecialty == ToolSpecialtyKind.Chisel)
            {
                return 0.0160f;
            }
            if (item.repelsShadowStalkers ||
                item.isFishingRod ||
                item.toolSpecialty == ToolSpecialtyKind.Shovel ||
                item.toolSpecialty == ToolSpecialtyKind.Hoe ||
                item.meshShape == ItemMeshShape.WoodSpear ||
                item.meshShape == ItemMeshShape.IronSpear ||
                item.meshShape == ItemMeshShape.ObsidianSpear)
            {
                return 0.0175f;
            }
            return 0.0185f;
        }

        /// <summary>
        /// Computes combined local-space MeshFilter bounds relative to visualRoot (call on equip only, 0 B/frame in LateUpdate).
        /// </summary>
        public static bool ComputeLocalBounds(GameObject root, out Bounds localBounds)
        {
            localBounds = default;
            if (root == null) return false;

            Transform rootTf = root.transform;
            Matrix4x4 worldToRoot = rootTf.worldToLocalMatrix;
            bool hasBounds = false;
            MeshFilter[] mfs = root.GetComponentsInChildren<MeshFilter>(true);
            for (int i = 0; i < mfs.Length; i++)
            {
                MeshFilter mf = mfs[i];
                Mesh m = mf != null ? mf.sharedMesh : null;
                if (m == null) continue;
                Bounds b = m.bounds;
                Matrix4x4 mat = worldToRoot * mf.transform.localToWorldMatrix;
                Vector3 c = b.center;
                Vector3 e = b.extents;
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    for (int sy = -1; sy <= 1; sy += 2)
                    {
                        for (int sz = -1; sz <= 1; sz += 2)
                        {
                            Vector3 corner = mat.MultiplyPoint3x4(new Vector3(c.x + e.x * sx, c.y + e.y * sy, c.z + e.z * sz));
                            if (!hasBounds)
                            {
                                localBounds = new Bounds(corner, Vector3.zero);
                                hasBounds = true;
                            }
                            else
                            {
                                localBounds.Encapsulate(corner);
                            }
                        }
                    }
                }
            }
            return hasBounds;
        }

        /// <summary>
        /// Aligns carried visuals flush onto the supinated palm socket (PalmCarry) or applies per-item calibrated grip offsets.
        /// Called only on equip changes (0 B/frame in Update/LateUpdate).
        /// </summary>
        public static void ApplyHeldVisualPose(Transform visualRoot, ItemDataSO item, ItemGripPose grip, bool isFirstPerson)
        {
            if (visualRoot == null) return;

            Vector3 posOffset = item != null ? item.gripPositionOffset : Vector3.zero;
            Vector3 rotOffset = item != null ? item.gripRotationOffset : Vector3.zero;

            if (grip == ItemGripPose.Pinch)
            {
                float scale = 1f;
                bool hasBounds = ComputeLocalBounds(visualRoot.gameObject, out Bounds combined);

                if (hasBounds)
                {
                    float maxHoriz = Mathf.Max(combined.size.x, combined.size.z);
                    float maxHorizAllowed = isFirstPerson ? 0.185f : 0.235f;
                    float maxVertAllowed = isFirstPerson ? 0.17f : 0.22f;
                    if (maxHoriz > maxHorizAllowed && maxHoriz > 1e-4f)
                    {
                        scale = Mathf.Min(scale, maxHorizAllowed / maxHoriz);
                    }
                    if (combined.size.y > maxVertAllowed && combined.size.y > 1e-4f)
                    {
                        scale = Mathf.Min(scale, maxVertAllowed / combined.size.y);
                    }
                    scale = Mathf.Clamp(scale, 0.42f, 1.0f);

                    float palmClearance = isFirstPerson ? 0.0045f : 0.0055f;
                    visualRoot.localScale = Vector3.one * scale;
                    visualRoot.localRotation = Quaternion.Euler(rotOffset);
                    visualRoot.localPosition = new Vector3(
                        -combined.center.x * scale,
                        -combined.min.y * scale + palmClearance,
                        -combined.center.z * scale + (isFirstPerson ? 0.008f : 0.006f)) + posOffset;
                }
                else
                {
                    visualRoot.localScale = Vector3.one;
                    visualRoot.localRotation = Quaternion.Euler(rotOffset);
                    visualRoot.localPosition = posOffset;
                }
                return;
            }

            visualRoot.localScale = Vector3.one;
            if (item != null && item.isFishingRod)
            {
                // Natural forward-angled fishing rod stance in both 1P and F5 3P without arm/torso clipping
                Vector3 rodPos = posOffset + (isFirstPerson ? new Vector3(0.02f, -0.02f, 0.01f) : new Vector3(0.0f, 0.0f, 0.0f));
                Vector3 rodRot = rotOffset + (isFirstPerson ? new Vector3(26f, -6f, -4f) : new Vector3(18f, 0f, 0f));
                visualRoot.localPosition = rodPos;
                visualRoot.localRotation = Quaternion.Euler(rodRot);
                return;
            }
            if (item != null && item.toolSpecialty == ToolSpecialtyKind.Saw)
            {
                // Flip serrated saw plate forward away from forearm/wrist in 1P and 3P
                visualRoot.localPosition = posOffset;
                visualRoot.localRotation = Quaternion.Euler(rotOffset + new Vector3(0f, 180f, 0f));
                return;
            }
            visualRoot.localPosition = posOffset;
            visualRoot.localRotation = Quaternion.Euler(rotOffset);
        }
    }
}
