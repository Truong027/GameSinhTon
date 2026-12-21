using System;
using UnityEngine;

namespace EmberIsle.Core
{
    [Serializable]
    public struct HairColliderDef
    {
        public Transform anchor;
        public Vector3 localOffset;
        public float radius;
    }

    [Serializable]
    public struct HairCapsuleColliderDef
    {
        public Transform anchorA;
        public Vector3 offsetA;
        public Transform anchorB;
        public Vector3 offsetB;
        public float radius;
    }

    [Serializable]
    public struct HairChainDef
    {
        public string chainName;
        public HairChainRole role;
        public Transform[] bones;
        public float tipRadius;
    }

    /// <summary>
    /// Zero-allocation Verlet spring-bone simulation for hair bone chains with
    /// head, neck, torso, shoulder, and upper-arm Sphere + Capsule collision projection.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public sealed class HairSpringBone : MonoBehaviour
    {
        [SerializeField] private GameFeelConfigSO _feelConfig;
        [SerializeField] private Transform _velocityRoot;
        [SerializeField] private bool _isStudio;
        [SerializeField] private bool _simulationEnabled = true;
        [SerializeField] private HairChainDef[] _chains;
        [SerializeField] private HairColliderDef[] _colliders;
        [SerializeField] private HairCapsuleColliderDef[] _capsules;

        private Rigidbody _rb;
        private CharacterController _cc;
        private Vector3 _prevRootPos;
        private bool _hasPrevRootPos;
        private Vector3 _worldWind;
        private float _windPhase;

        private Quaternion[] _restLocalRot;
        private Vector3[] _restLocalDir;
        private float[] _segLen;
        private Vector3[] _currTip;
        private Vector3[] _prevTip;
        private int[] _chainStart;
        private int[] _chainCount;
        private int _totalNodes;

        public float LastMaxDisplacement { get; private set; }
        public int SphereColliderCount => _colliders != null ? _colliders.Length : 0;
        public int CapsuleColliderCount => _capsules != null ? _capsules.Length : 0;

        public void Configure(
            GameFeelConfigSO feelConfig,
            Transform velocityRoot,
            bool isStudio,
            HairChainDef[] chains,
            HairColliderDef[] colliders,
            bool simulationEnabled = true,
            HairCapsuleColliderDef[] capsules = null)
        {
            _feelConfig = feelConfig;
            _velocityRoot = velocityRoot != null ? velocityRoot : transform;
            _isStudio = isStudio;
            _chains = chains;
            _colliders = colliders;
            _capsules = capsules;
            _simulationEnabled = simulationEnabled;
            CacheVelocitySources();
            RebuildBuffers();
            ResetToRestPose();
        }

        private void Awake()
        {
            if (_velocityRoot == null) _velocityRoot = transform;
            CacheVelocitySources();
            RebuildBuffers();
            ResetToRestPose();
        }

        private void OnEnable()
        {
            _hasPrevRootPos = false;
            ResetToRestPose();
        }

        public void SetSimulationEnabled(bool enabled)
        {
            if (_simulationEnabled == enabled) return;
            _simulationEnabled = enabled;
            if (!enabled)
            {
                ResetToRestPose();
            }
            else
            {
                _hasPrevRootPos = false;
            }
        }

        public void SetWind(Vector3 worldWind)
        {
            _worldWind = worldWind;
        }

        private void CacheVelocitySources()
        {
            _rb = _velocityRoot != null ? _velocityRoot.GetComponentInParent<Rigidbody>() : null;
            _cc = _velocityRoot != null ? _velocityRoot.GetComponentInParent<CharacterController>() : null;
        }

        private void RebuildBuffers()
        {
            _totalNodes = 0;
            if (_chains == null || _chains.Length == 0) return;

            _chainStart = new int[_chains.Length];
            _chainCount = new int[_chains.Length];
            for (int c = 0; c < _chains.Length; c++)
            {
                _chainStart[c] = _totalNodes;
                Transform[] bones = _chains[c].bones;
                int cnt = bones != null ? bones.Length : 0;
                _chainCount[c] = cnt;
                _totalNodes += cnt;
            }

            if (_totalNodes == 0) return;

            _restLocalRot = new Quaternion[_totalNodes];
            _restLocalDir = new Vector3[_totalNodes];
            _segLen = new float[_totalNodes];
            _currTip = new Vector3[_totalNodes];
            _prevTip = new Vector3[_totalNodes];

            int idx = 0;
            for (int c = 0; c < _chains.Length; c++)
            {
                Transform[] bones = _chains[c].bones;
                if (bones == null) continue;
                for (int b = 0; b < bones.Length; b++)
                {
                    Transform bone = bones[b];
                    if (bone != null)
                    {
                        _restLocalRot[idx] = bone.localRotation;
                        Vector3 childLocal = Vector3.up * 0.08f;
                        if (b + 1 < bones.Length && bones[b + 1] != null)
                        {
                            childLocal = bone.InverseTransformPoint(bones[b + 1].position);
                        }
                        else if (bone.childCount > 0)
                        {
                            childLocal = bone.GetChild(0).localPosition;
                        }
                        float len = childLocal.magnitude;
                        _segLen[idx] = len > 0.01f ? len : 0.08f;
                        _restLocalDir[idx] = len > 1e-4f ? (childLocal / len) : Vector3.up;
                    }
                    else
                    {
                        _restLocalRot[idx] = Quaternion.identity;
                        _restLocalDir[idx] = Vector3.up;
                        _segLen[idx] = 0.08f;
                    }
                    idx++;
                }
            }
        }

        public void ResetToRestPose()
        {
            LastMaxDisplacement = 0f;
            if (_chains == null || _restLocalRot == null || _totalNodes == 0) return;

            int idx = 0;
            for (int c = 0; c < _chains.Length; c++)
            {
                Transform[] bones = _chains[c].bones;
                if (bones == null) continue;
                for (int b = 0; b < bones.Length; b++)
                {
                    Transform bone = bones[b];
                    if (bone != null)
                    {
                        bone.localRotation = _restLocalRot[idx];
                        Vector3 tip = bone.TransformPoint(_restLocalDir[idx] * _segLen[idx]);
                        _currTip[idx] = tip;
                        _prevTip[idx] = tip;
                    }
                    idx++;
                }
            }
            if (_velocityRoot != null)
            {
                _prevRootPos = _velocityRoot.position;
                _hasPrevRootPos = true;
            }
        }

        private void LateUpdate()
        {
            if (!_simulationEnabled || _totalNodes == 0 || _chains == null) return;
            if (_isStudio && _feelConfig != null && !_feelConfig.enableStudioHairPhysics) return;

            float dt = _isStudio
                ? (Time.deltaTime > 0.0001f ? Time.deltaTime : Time.unscaledDeltaTime)
                : Time.deltaTime;
            if (dt < 0.0001f) return;
            if (dt > 0.033f) dt = 0.033f;

            Vector3 rootPos = _velocityRoot != null ? _velocityRoot.position : transform.position;
            Vector3 rootVel = Vector3.zero;
            if (_rb != null && !_rb.isKinematic)
            {
                rootVel = _rb.linearVelocity;
            }
            else if (_cc != null && _cc.enabled)
            {
                rootVel = _cc.velocity;
            }
            else if (_hasPrevRootPos)
            {
                Vector3 delta = rootPos - _prevRootPos;
                if (delta.sqrMagnitude > 9f)
                {
                    ResetToRestPose();
                    return;
                }
                rootVel = delta / dt;
            }
            _prevRootPos = rootPos;
            _hasPrevRootPos = true;

            float speedSq = rootVel.sqrMagnitude;
            if (speedSq > 324f) rootVel *= 18f / Mathf.Sqrt(speedSq);

            _windPhase += dt * 3.1f;
            float maxDisp = 0f;

            for (int c = 0; c < _chains.Length; c++)
            {
                Transform[] bones = _chains[c].bones;
                int count = _chainCount[c];
                if (bones == null || count == 0) continue;

                HairSpringParams prm = _feelConfig != null
                    ? _feelConfig.ResolveHairParams(_chains[c].role)
                    : DefaultParams(_chains[c].role);

                float dragFactor = Mathf.Clamp01(1f - prm.damping);
                float dtSq = dt * dt;
                float gust = 0.72f + 0.28f * Mathf.Sin(_windPhase + c * 1.37f);
                Vector3 chainForce = new Vector3(0f, -prm.gravity, 0f)
                    + _worldWind * (prm.windScale * gust)
                    - rootVel * 0.85f;

                int baseIdx = _chainStart[c];
                float minDot = Mathf.Cos(prm.maxAngleDeg * Mathf.Deg2Rad);

                for (int b = 0; b < count; b++)
                {
                    int idx = baseIdx + b;
                    Transform bone = bones[b];
                    if (bone == null || bone.parent == null) continue;

                    Quaternion baseWorldRot = bone.parent.rotation * _restLocalRot[idx];
                    Vector3 restWorldDir = baseWorldRot * _restLocalDir[idx];
                    float len = _segLen[idx];
                    Vector3 head = bone.position;

                    Vector3 curr = _currTip[idx];
                    Vector3 vel = (curr - _prevTip[idx]) * dragFactor;
                    _prevTip[idx] = curr;

                    Vector3 next = curr + vel + chainForce * dtSq;
                    Vector3 restTip = head + restWorldDir * len;
                    next += (restTip - next) * Mathf.Clamp01(prm.stiffness);

                    float tipR = _chains[c].tipRadius > 0.001f ? _chains[c].tipRadius : 0.016f;
                    for (int iter = 0; iter < 2; iter++)
                    {
                        if (_colliders != null)
                        {
                            for (int k = 0; k < _colliders.Length; k++)
                            {
                                Transform anchor = _colliders[k].anchor;
                                if (anchor == null) continue;
                                Vector3 center = anchor.TransformPoint(_colliders[k].localOffset);
                                float minDist = _colliders[k].radius + tipR;
                                Vector3 diff = next - center;
                                float dSq = diff.sqrMagnitude;
                                if (dSq < minDist * minDist && dSq > 1e-8f)
                                {
                                    next = center + diff * (minDist / Mathf.Sqrt(dSq));
                                }
                            }
                        }

                        if (_capsules != null)
                        {
                            for (int k = 0; k < _capsules.Length; k++)
                            {
                                Transform a = _capsules[k].anchorA;
                                Transform bTf = _capsules[k].anchorB;
                                if (a == null || bTf == null) continue;
                                Vector3 pA = a.TransformPoint(_capsules[k].offsetA);
                                Vector3 pB = bTf.TransformPoint(_capsules[k].offsetB);
                                Vector3 ab = pB - pA;
                                float abSq = ab.sqrMagnitude;
                                float tSeg = abSq > 1e-6f ? Mathf.Clamp01(Vector3.Dot(next - pA, ab) / abSq) : 0f;
                                Vector3 closest = pA + ab * tSeg;
                                float minDist = _capsules[k].radius + tipR;
                                Vector3 diff = next - closest;
                                float dSq = diff.sqrMagnitude;
                                if (dSq < minDist * minDist && dSq > 1e-8f)
                                {
                                    next = closest + diff * (minDist / Mathf.Sqrt(dSq));
                                }
                            }
                        }
                    }

                    Vector3 finalDir = (next - head);
                    float dLen = finalDir.magnitude;
                    finalDir = dLen > 1e-5f ? (finalDir / dLen) : restWorldDir;

                    float dot = Vector3.Dot(finalDir, restWorldDir);
                    if (dot < minDot)
                    {
                        Vector3 ortho = finalDir - restWorldDir * dot;
                        float oMag = ortho.magnitude;
                        if (oMag > 1e-5f)
                        {
                            float sinMax = Mathf.Sqrt(Mathf.Max(0f, 1f - minDot * minDot));
                            finalDir = (restWorldDir * minDot + (ortho / oMag) * sinMax).normalized;
                        }
                        else
                        {
                            finalDir = restWorldDir;
                        }
                    }

                    float disp = (finalDir - restWorldDir).magnitude;
                    if (disp > maxDisp) maxDisp = disp;

                    _currTip[idx] = head + finalDir * len;
                    bone.rotation = Quaternion.FromToRotation(restWorldDir, finalDir) * baseWorldRot;
                }
            }

            LastMaxDisplacement = maxDisp;
        }

        private static HairSpringParams DefaultParams(HairChainRole role)
        {
            switch (role)
            {
                case HairChainRole.Bangs:
                    return new HairSpringParams { stiffness = 0.38f, damping = 0.38f, gravity = 4.8f, windScale = 0.38f, maxAngleDeg = 14f };
                case HairChainRole.Tail:
                    return new HairSpringParams { stiffness = 0.11f, damping = 0.15f, gravity = 5.4f, windScale = 1.40f, maxAngleDeg = 50f };
                default:
                    return new HairSpringParams { stiffness = 0.19f, damping = 0.24f, gravity = 6.2f, windScale = 1.0f, maxAngleDeg = 38f };
            }
        }
    }
}
