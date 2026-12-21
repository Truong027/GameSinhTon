using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Gameplay
{
    /// <summary>
    /// Zero-GC LateUpdate finger surface-stop solver.
    /// - For ToolGrip / BowHold / TwoHanded: tests each phalanx against the local Ø 0.036 m cylindrical handle shaft
    ///   (NEVER against giant axe heads / bow limbs AABBs!).
    /// - For PalmCarry (Pinch): tests each phalanx against the compact carried item's local OBB.
    /// Stops finger flexion cleanly outside the surface by `clearance` (default 1.5 mm) with 0 B/frame GC Alloc.
    /// </summary>
    public sealed class SurfaceAwareFingerSolver
    {
        private const int FingerCount = 5;
        private const int SegmentsPerFinger = 3;
        private const int TotalBones = FingerCount * SegmentsPerFinger;

        private static readonly string[] FingerNames = { "Thumb", "Index", "Middle", "Ring", "Little" };
        private static readonly string[] SegmentNames = { "Proximal", "Intermediate", "Distal" };
        private static readonly float[] SegmentRadii = { 0.0065f, 0.0055f, 0.0045f };

        private static readonly HumanBodyBones[] RightHumanBones =
        {
            HumanBodyBones.RightThumbProximal, HumanBodyBones.RightThumbIntermediate, HumanBodyBones.RightThumbDistal,
            HumanBodyBones.RightIndexProximal, HumanBodyBones.RightIndexIntermediate, HumanBodyBones.RightIndexDistal,
            HumanBodyBones.RightMiddleProximal, HumanBodyBones.RightMiddleIntermediate, HumanBodyBones.RightMiddleDistal,
            HumanBodyBones.RightRingProximal, HumanBodyBones.RightRingIntermediate, HumanBodyBones.RightRingDistal,
            HumanBodyBones.RightLittleProximal, HumanBodyBones.RightLittleIntermediate, HumanBodyBones.RightLittleDistal
        };

        private static readonly HumanBodyBones[] LeftHumanBones =
        {
            HumanBodyBones.LeftThumbProximal, HumanBodyBones.LeftThumbIntermediate, HumanBodyBones.LeftThumbDistal,
            HumanBodyBones.LeftIndexProximal, HumanBodyBones.LeftIndexIntermediate, HumanBodyBones.LeftIndexDistal,
            HumanBodyBones.LeftMiddleProximal, HumanBodyBones.LeftMiddleIntermediate, HumanBodyBones.LeftMiddleDistal,
            HumanBodyBones.LeftRingProximal, HumanBodyBones.LeftRingIntermediate, HumanBodyBones.LeftRingDistal,
            HumanBodyBones.LeftLittleProximal, HumanBodyBones.LeftLittleIntermediate, HumanBodyBones.LeftLittleDistal
        };

        private readonly Transform[] _bones = new Transform[TotalBones];
        private readonly Vector3[] _childLocalDir = new Vector3[TotalBones];
        private readonly float[] _tipLengths = new float[TotalBones];

        private Transform _targetTransform;
        private Bounds _targetLocalBounds;
        private ItemGripPose _gripMode = ItemGripPose.Open;
        private float _curlScale = 0.85f;
        private float _shaftRadius = 0.017f;
        private bool _initialized;
        private bool _active;

        public bool IsActive => _active;
        public float ActiveCurlScale => _curlScale;

        public void Initialize(Transform rigRoot, bool isRightHand, Animator humanoidAnimator = null)
        {
            _initialized = false;
            if (rigRoot == null) return;

            string side = isRightHand ? "Right" : "Left";
            HumanBodyBones[] map = isRightHand ? RightHumanBones : LeftHumanBones;
            bool useHuman = humanoidAnimator != null && humanoidAnimator.isHuman;

            int foundCount = 0;
            for (int f = 0; f < FingerCount; f++)
            {
                for (int s = 0; s < SegmentsPerFinger; s++)
                {
                    int idx = f * SegmentsPerFinger + s;
                    Transform t = useHuman ? humanoidAnimator.GetBoneTransform(map[idx]) : null;
                    if (t == null)
                    {
                        t = FindDeepChild(rigRoot, $"{side}{FingerNames[f]}{SegmentNames[s]}");
                    }
                    _bones[idx] = t;
                    if (t != null) foundCount++;
                }
            }

            // Compute exact phalanx bone directions and lengths once at initialization (0 B/frame later)
            for (int f = 0; f < FingerCount; f++)
            {
                for (int s = 0; s < SegmentsPerFinger; s++)
                {
                    int idx = f * SegmentsPerFinger + s;
                    Transform cur = _bones[idx];
                    if (cur == null)
                    {
                        _tipLengths[idx] = 0.020f;
                        _childLocalDir[idx] = Vector3.up;
                        continue;
                    }
                    if (s < SegmentsPerFinger - 1 && _bones[idx + 1] != null)
                    {
                        Vector3 diffW = _bones[idx + 1].position - cur.position;
                        float len = Mathf.Clamp(diffW.magnitude, 0.012f, 0.065f);
                        _tipLengths[idx] = len;
                        Vector3 localD = cur.InverseTransformDirection(diffW);
                        _childLocalDir[idx] = localD.sqrMagnitude > 1e-6f ? localD.normalized : Vector3.up;
                    }
                    else
                    {
                        _tipLengths[idx] = f == 0 ? 0.025f : 0.019f;
                        _childLocalDir[idx] = Vector3.up;
                    }
                }
            }

            _initialized = foundCount > 0;
        }

        public void SetHeldTarget(Transform visualRoot, ItemDataSO item, ItemGripPose grip)
        {
            if (visualRoot == null || item == null || grip == ItemGripPose.Open)
            {
                _targetTransform = null;
                _active = false;
                _gripMode = ItemGripPose.Open;
                _curlScale = 0.85f;
                return;
            }

            _gripMode = grip;
            _curlScale = Mathf.Clamp(item.fingerCurlScale > 0.01f ? item.fingerCurlScale : 0.85f, 0.45f, 1.0f);
            _shaftRadius = ItemGripResolver.EstimateShaftRadius(item);
            _targetTransform = visualRoot;
            _active = ItemGripResolver.ComputeLocalBounds(visualRoot.gameObject, out _targetLocalBounds);
        }

        public void ClearTarget()
        {
            _targetTransform = null;
            _active = false;
            _gripMode = ItemGripPose.Open;
        }

        public void SolveLateUpdate(float clearance = 0.0015f)
        {
            if (!_initialized || !_active || _targetTransform == null) return;

            Matrix4x4 worldToTarget = _targetTransform.worldToLocalMatrix;
            Vector3 bMin = _targetLocalBounds.min;
            Vector3 bMax = _targetLocalBounds.max;
            float invScale = 1f / Mathf.Max(0.05f, Mathf.Abs(_targetTransform.lossyScale.x));
            bool isShaftGrip = _gripMode == ItemGripPose.Grip || _gripMode == ItemGripPose.BowHold || _gripMode == ItemGripPose.TwoHanded;

            for (int f = 0; f < FingerCount; f++)
            {
                for (int s = 0; s < SegmentsPerFinger; s++)
                {
                    int idx = f * SegmentsPerFinger + s;
                    Transform bone = _bones[idx];
                    if (bone == null) continue;

                    Quaternion animRot = bone.localRotation;
                    float segLen = _tipLengths[idx];
                    Vector3 localDir = _childLocalDir[idx];
                    float padLocal = (clearance + SegmentRadii[s]) * invScale;

                    // Only relax this phalanx away from the shaft cylinder / compact OBB if it actually penetrates!
                    if (!SegmentPenetrates(bone, segLen, localDir, worldToTarget, bMin, bMax, padLocal, isShaftGrip, _shaftRadius))
                    {
                        continue;
                    }

                    // Determine which sign around local X relaxes the finger outward (4-iteration binary search, 0 B alloc)
                    float maxBackDeg = (1.0f - _curlScale) * 34f + 22f;
                    bone.localRotation = animRot * Quaternion.AngleAxis(-maxBackDeg, Vector3.right);
                    bool negImproves = !SegmentPenetrates(bone, segLen, localDir, worldToTarget, bMin, bMax, padLocal, isShaftGrip, _shaftRadius);

                    float sign = -1f;
                    if (!negImproves)
                    {
                        bone.localRotation = animRot * Quaternion.AngleAxis(maxBackDeg, Vector3.right);
                        bool posImproves = !SegmentPenetrates(bone, segLen, localDir, worldToTarget, bMin, bMax, padLocal, isShaftGrip, _shaftRadius);
                        if (!posImproves)
                        {
                            // Neither slight relaxation clears deep core — gently bias outward to preserve natural pose
                            bone.localRotation = animRot * Quaternion.AngleAxis(-maxBackDeg * 0.5f, Vector3.right);
                            continue;
                        }
                        sign = 1f;
                    }

                    float lo = 0f;
                    float hi = maxBackDeg;
                    float best = maxBackDeg;
                    for (int iter = 0; iter < 4; iter++)
                    {
                        float mid = (lo + hi) * 0.5f;
                        bone.localRotation = animRot * Quaternion.AngleAxis(sign * mid, Vector3.right);
                        if (SegmentPenetrates(bone, segLen, localDir, worldToTarget, bMin, bMax, padLocal, isShaftGrip, _shaftRadius))
                        {
                            lo = mid;
                        }
                        else
                        {
                            best = mid;
                            hi = mid;
                        }
                    }
                    bone.localRotation = animRot * Quaternion.AngleAxis(sign * best, Vector3.right);
                }
            }
        }

        private static bool SegmentPenetrates(
            Transform bone,
            float segLen,
            in Vector3 localDir,
            in Matrix4x4 worldToTarget,
            in Vector3 bMin,
            in Vector3 bMax,
            float padLocal,
            bool isShaftGrip,
            float shaftRadius)
        {
            Vector3 dirW = bone.TransformDirection(localDir);
            Vector3 basePos = bone.position;
            Vector3 midPos = basePos + dirW * (segLen * 0.55f);
            Vector3 tipPos = basePos + dirW * segLen;

            Vector3 p1 = worldToTarget.MultiplyPoint3x4(midPos);
            Vector3 p2 = worldToTarget.MultiplyPoint3x4(tipPos);

            if (isShaftGrip)
            {
                float rSq = (shaftRadius + padLocal) * (shaftRadius + padLocal);
                if (p1.y >= -0.22f && p1.y <= 0.34f && (p1.x * p1.x + p1.z * p1.z) < rSq) return true;
                if (p2.y >= -0.22f && p2.y <= 0.34f && (p2.x * p2.x + p2.z * p2.z) < rSq) return true;
                return false;
            }

            return IsInsideExpandedAabb(p1, bMin, bMax, padLocal) ||
                   IsInsideExpandedAabb(p2, bMin, bMax, padLocal);
        }

        private static bool IsInsideExpandedAabb(in Vector3 p, in Vector3 min, in Vector3 max, float pad)
        {
            return p.x > (min.x - pad) && p.x < (max.x + pad) &&
                   p.y > (min.y - pad) && p.y < (max.y + pad) &&
                   p.z > (min.z - pad) && p.z < (max.z + pad);
        }

        private static Transform FindDeepChild(Transform root, string targetName)
        {
            if (root == null) return null;
            if (root.name == targetName) return root;
            int childCount = root.childCount;
            for (int i = 0; i < childCount; i++)
            {
                Transform hit = FindDeepChild(root.GetChild(i), targetName);
                if (hit != null) return hit;
            }
            return null;
        }
    }

    /// <summary>
    /// Zero-GC analytical 2-bone law-of-cosines IK solver for attaching the off-hand to OffHandSocket targets
    /// on BowHold & TwoHanded items in both 1P Viewmodel and 3P Avatar rigs.
    /// </summary>
    public static class AnalyticalTwoBoneArmIk
    {
        public static void Solve(
            Transform upperArm,
            Transform lowerArm,
            Transform hand,
            Vector3 targetWorldPos,
            Quaternion targetWorldRot,
            Vector3 poleWorldPos,
            float weight = 1f,
            float rotationWeight = 0.25f)
        {
            if (upperArm == null || lowerArm == null || hand == null || weight <= 0.001f) return;

            Vector3 shoulderPos = upperArm.position;
            Vector3 elbowPos = lowerArm.position;
            Vector3 wristPos = hand.position;

            float len1 = Vector3.Distance(shoulderPos, elbowPos);
            float len2 = Vector3.Distance(elbowPos, wristPos);
            if (len1 < 0.05f || len2 < 0.05f) return;

            Vector3 desiredPos = Vector3.Lerp(wristPos, targetWorldPos, weight);
            Vector3 toTarget = desiredPos - shoulderPos;
            float maxReach = Mathf.Max(0.05f, (len1 + len2) - 0.004f);
            float minReach = Mathf.Abs(len1 - len2) + 0.01f;
            float dist = Mathf.Clamp(toTarget.magnitude, minReach, maxReach);
            Vector3 dirST = toTarget.sqrMagnitude > 1e-6f ? toTarget.normalized : upperArm.forward;

            Vector3 poleVec = poleWorldPos - shoulderPos;
            Vector3 polePerp = poleVec - dirST * Vector3.Dot(poleVec, dirST);
            if (polePerp.sqrMagnitude < 1e-5f) polePerp = Vector3.Cross(dirST, Vector3.up);
            if (polePerp.sqrMagnitude < 1e-5f) polePerp = Vector3.right;
            polePerp.Normalize();

            float cosAngle = Mathf.Clamp((len1 * len1 + dist * dist - len2 * len2) / (2f * len1 * dist), -1f, 1f);
            float sinAngle = Mathf.Sqrt(Mathf.Max(0f, 1f - cosAngle * cosAngle));
            Vector3 solvedElbow = shoulderPos + dirST * (len1 * cosAngle) + polePerp * (len1 * sinAngle);

            Vector3 curUpperDir = elbowPos - shoulderPos;
            Vector3 newUpperDir = solvedElbow - shoulderPos;
            if (curUpperDir.sqrMagnitude > 1e-6f && newUpperDir.sqrMagnitude > 1e-6f)
            {
                upperArm.rotation = Quaternion.FromToRotation(curUpperDir, newUpperDir) * upperArm.rotation;
            }

            Vector3 updatedElbow = lowerArm.position;
            Vector3 updatedWrist = hand.position;
            Vector3 curLowerDir = updatedWrist - updatedElbow;
            Vector3 newLowerDir = desiredPos - updatedElbow;
            if (curLowerDir.sqrMagnitude > 1e-6f && newLowerDir.sqrMagnitude > 1e-6f)
            {
                lowerArm.rotation = Quaternion.FromToRotation(curLowerDir, newLowerDir) * lowerArm.rotation;
            }

            if (rotationWeight > 0.001f)
            {
                hand.rotation = Quaternion.Slerp(hand.rotation, targetWorldRot, weight * rotationWeight);
            }
        }
    }
}
