using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Gameplay
{
    /// <summary>
    /// Procedural Humanoid Foot IK driver for slope adaptation, pelvis drop compensation,
    /// and grounded foot rotation alignment in Third-Person (F5) mode without per-frame allocations.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public sealed class HumanoidFootIkDriver : MonoBehaviour
    {
        [SerializeField] private GameFeelConfigSO _feelConfig;
        [SerializeField] private LayerMask _groundMask = ~0;
        [SerializeField] private bool _isGrounded = true;

        private readonly RaycastHit[] _rayHits = new RaycastHit[6];
        private Animator _animator;
        private Transform _playerRoot;
        private Transform _leftUpperLeg;
        private Transform _rightUpperLeg;
        private float _speedRatio;
        private float _ikBlend = 1f;
        private float _pelvisOffset;
        private float _pelvisVel;
        private float _leftFootYOffset;
        private float _leftFootYVel;
        private float _rightFootYOffset;
        private float _rightFootYVel;
        private float _ungroundedTimer;
        private bool _isAirborneIkOff;
        private bool _pendingJumpDrop;
        private bool _isSitting;
        private Vector3 _leftGroundNormal = Vector3.up;
        private Vector3 _rightGroundNormal = Vector3.up;

        public float LastPelvisOffset => _pelvisOffset;
        public float CurrentIkBlend => _ikBlend;

        public void Configure(GameFeelConfigSO feelConfig, LayerMask groundMask)
        {
            _feelConfig = feelConfig;
            _groundMask = groundMask;
        }

        public void SetMotionState(bool isGrounded, float speedRatio, bool isJumping = false, bool isSitting = false)
        {
            _isGrounded = isGrounded;
            _speedRatio = Mathf.Clamp01(speedRatio);
            _isSitting = isSitting;
            if (isJumping) _pendingJumpDrop = true;
        }

        private void Awake()
        {
            _animator = GetComponent<Animator>();
            _playerRoot = transform.root;
            if (_animator != null && _animator.isHuman)
            {
                _leftUpperLeg = _animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
                _rightUpperLeg = _animator.GetBoneTransform(HumanBodyBones.RightUpperLeg);
            }
        }

        private void ZeroAllIkWeights()
        {
            _animator.SetIKPositionWeight(AvatarIKGoal.LeftFoot, 0f);
            _animator.SetIKRotationWeight(AvatarIKGoal.LeftFoot, 0f);
            _animator.SetIKPositionWeight(AvatarIKGoal.RightFoot, 0f);
            _animator.SetIKRotationWeight(AvatarIKGoal.RightFoot, 0f);
            _animator.SetIKHintPositionWeight(AvatarIKHint.LeftKnee, 0f);
            _animator.SetIKHintPositionWeight(AvatarIKHint.RightKnee, 0f);
        }

        private void OnAnimatorIK(int layerIndex)
        {
            if (layerIndex != 0 || _animator == null || !_animator.isHuman) return;

            float dt = Mathf.Max(0.0001f, Time.deltaTime);
            float rayHeight = _feelConfig != null ? _feelConfig.footIkRayHeight : 0.45f;
            float rayDepth = _feelConfig != null ? _feelConfig.footIkRayDepth : 0.65f;
            float soleOffset = _feelConfig != null ? _feelConfig.footIkSoleOffset : 0.04f;
            float maxPelvisDrop = _feelConfig != null ? _feelConfig.footIkMaxPelvisDrop : 0.26f;
            float maxAnkleDeg = _feelConfig != null ? _feelConfig.footIkMaxAnkleAngleDeg : 35f;
            float sprintWeight = _feelConfig != null ? _feelConfig.footIkSprintWeight : 0.18f;
            float blendSpeed = _feelConfig != null ? _feelConfig.footIkBlendSpeed : 12f;
            float ungroundedGrace = _feelConfig != null ? _feelConfig.footIkUngroundedGraceTime : 0.07f;
            float groundRampRate = _feelConfig != null ? _feelConfig.footIkGroundRampRate : 4.5f;

            if (_isSitting)
            {
                _ikBlend = Mathf.MoveTowards(_ikBlend, 0f, 12f * dt);
                _pelvisOffset = Mathf.SmoothDamp(_pelvisOffset, 0f, ref _pelvisVel, 0.08f, Mathf.Infinity, dt);
                _leftFootYOffset = 0f;
                _leftFootYVel = 0f;
                _rightFootYOffset = 0f;
                _rightFootYVel = 0f;
                ZeroAllIkWeights();
                return;
            }

            if (_pendingJumpDrop)
            {
                _pendingJumpDrop = false;
                _isAirborneIkOff = true;
                _ungroundedTimer = ungroundedGrace;
                _ikBlend = 0f;
                _pelvisOffset = 0f;
                _pelvisVel = 0f;
                _leftFootYOffset = 0f;
                _leftFootYVel = 0f;
                _rightFootYOffset = 0f;
                _rightFootYVel = 0f;
                ZeroAllIkWeights();
                return;
            }

            if (!_isGrounded)
            {
                _ungroundedTimer += dt;
                if (_isAirborneIkOff || _ungroundedTimer >= ungroundedGrace)
                {
                    _isAirborneIkOff = true;
                    _ikBlend = 0f;
                    _pelvisOffset = 0f;
                    _pelvisVel = 0f;
                    _leftFootYOffset = 0f;
                    _leftFootYVel = 0f;
                    _rightFootYOffset = 0f;
                    _rightFootYVel = 0f;
                    ZeroAllIkWeights();
                    return;
                }
            }
            else
            {
                _ungroundedTimer = 0f;
                _isAirborneIkOff = false;
            }

            float targetBlend;
            if (_speedRatio < 0.08f)
            {
                targetBlend = 1f;
            }
            else if (_speedRatio < 0.55f)
            {
                targetBlend = Mathf.Lerp(1f, 0.55f, (_speedRatio - 0.08f) / 0.47f);
            }
            else
            {
                targetBlend = Mathf.Lerp(0.55f, sprintWeight, Mathf.Clamp01((_speedRatio - 0.55f) / 0.45f));
            }

            _ikBlend = Mathf.MoveTowards(_ikBlend, targetBlend, groundRampRate * dt);
            if (_ikBlend <= 0.005f)
            {
                ZeroAllIkWeights();
                _pelvisOffset = Mathf.SmoothDamp(_pelvisOffset, 0f, ref _pelvisVel, 0.07f, Mathf.Infinity, dt);
                return;
            }

            float normalSmooth = 1f - Mathf.Exp(-blendSpeed * dt);

            Vector3 leftAnimPos = _animator.GetIKPosition(AvatarIKGoal.LeftFoot);
            Quaternion leftAnimRot = _animator.GetIKRotation(AvatarIKGoal.LeftFoot);
            Vector3 rightAnimPos = _animator.GetIKPosition(AvatarIKGoal.RightFoot);
            Quaternion rightAnimRot = _animator.GetIKRotation(AvatarIKGoal.RightFoot);

            bool hitLeft = SampleGround(leftAnimPos, rayHeight, rayDepth, out float leftGroundY, out Vector3 leftNormal);
            bool hitRight = SampleGround(rightAnimPos, rayHeight, rayDepth, out float rightGroundY, out Vector3 rightNormal);

            float bodyBaseY = _playerRoot != null ? _playerRoot.position.y : transform.position.y;
            float targetLeftOffset = hitLeft ? Mathf.Clamp(leftGroundY - bodyBaseY, -maxPelvisDrop, 0f) : 0f;
            float targetRightOffset = hitRight ? Mathf.Clamp(rightGroundY - bodyBaseY, -maxPelvisDrop, 0f) : 0f;

            _leftFootYOffset = Mathf.SmoothDamp(_leftFootYOffset, targetLeftOffset, ref _leftFootYVel, 0.07f, Mathf.Infinity, dt);
            _rightFootYOffset = Mathf.SmoothDamp(_rightFootYOffset, targetRightOffset, ref _rightFootYVel, 0.07f, Mathf.Infinity, dt);
            _leftGroundNormal = Vector3.Slerp(_leftGroundNormal, hitLeft ? leftNormal : Vector3.up, normalSmooth);
            _rightGroundNormal = Vector3.Slerp(_rightGroundNormal, hitRight ? rightNormal : Vector3.up, normalSmooth);

            float desiredPelvis = Mathf.Clamp(Mathf.Min(_leftFootYOffset, _rightFootYOffset), -maxPelvisDrop, 0f) * _ikBlend;
            _pelvisOffset = Mathf.SmoothDamp(_pelvisOffset, desiredPelvis, ref _pelvisVel, 0.07f, Mathf.Infinity, dt);
            Vector3 bodyPos = _animator.bodyPosition;
            bodyPos.y += _pelvisOffset;
            _animator.bodyPosition = bodyPos;

            ApplyFootIk(AvatarIKGoal.LeftFoot, AvatarIKHint.LeftKnee, leftAnimPos, leftAnimRot, hitLeft, leftGroundY + soleOffset, bodyBaseY, soleOffset, _leftGroundNormal, maxAnkleDeg, _ikBlend);
            ApplyFootIk(AvatarIKGoal.RightFoot, AvatarIKHint.RightKnee, rightAnimPos, rightAnimRot, hitRight, rightGroundY + soleOffset, bodyBaseY, soleOffset, _rightGroundNormal, maxAnkleDeg, _ikBlend);
        }

        private bool SampleGround(Vector3 footPos, float rayHeight, float rayDepth, out float groundY, out Vector3 normal)
        {
            Vector3 origin = footPos + Vector3.up * rayHeight;
            float totalDist = rayHeight + rayDepth;
            int count = Physics.RaycastNonAlloc(origin, Vector3.down, _rayHits, totalDist, _groundMask, QueryTriggerInteraction.Ignore);

            float bestDist = float.MaxValue;
            bool found = false;
            groundY = footPos.y;
            normal = Vector3.up;

            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = _rayHits[i];
                if (hit.collider == null) continue;
                if (_playerRoot != null && hit.collider.transform.root == _playerRoot) continue;
                if (hit.normal.y < 0.45f) continue;
                if (hit.distance < bestDist)
                {
                    bestDist = hit.distance;
                    groundY = hit.point.y;
                    normal = hit.normal;
                    found = true;
                }
            }

            return found;
        }

        private void ApplyFootIk(AvatarIKGoal goal, AvatarIKHint kneeHint, Vector3 animPos, Quaternion animRot, bool hasHit, float targetGroundY, float bodyBaseY, float soleOffset, Vector3 normal, float maxAnkleDeg, float weight)
        {
            if (!hasHit)
            {
                _animator.SetIKPositionWeight(goal, 0f);
                _animator.SetIKRotationWeight(goal, 0f);
                _animator.SetIKHintPositionWeight(kneeHint, 0f);
                return;
            }

            float footLift = Mathf.Max(0f, animPos.y - bodyBaseY - soleOffset);
            float footGroundFactor = 1f - Mathf.SmoothStep(0.025f, 0.13f, footLift);
            float w = weight * 0.92f * footGroundFactor;
            if (w <= 0.01f)
            {
                _animator.SetIKPositionWeight(goal, 0f);
                _animator.SetIKRotationWeight(goal, 0f);
                _animator.SetIKHintPositionWeight(kneeHint, 0f);
                return;
            }
            Vector3 pos = animPos;
            pos.y = targetGroundY + footLift;

            Quaternion rawSlopeRot = Quaternion.FromToRotation(Vector3.up, normal);
            Quaternion clampedSlopeRot = Quaternion.RotateTowards(Quaternion.identity, rawSlopeRot, maxAnkleDeg);
            Quaternion slopeRot = clampedSlopeRot * animRot;

            float rotW = w * Mathf.Lerp(1f, 0.35f, Mathf.Clamp01((_speedRatio - 0.35f) / 0.55f));
            _animator.SetIKPositionWeight(goal, w);
            _animator.SetIKRotationWeight(goal, rotW);
            _animator.SetIKPosition(goal, pos);
            _animator.SetIKRotation(goal, slopeRot);

            // Hip-aligned knee hint pole so knees track strictly forward along sagittal plane (zero strafe knock-knee)
            Vector3 fwd = _playerRoot != null ? _playerRoot.forward : transform.forward;
            Vector3 hipRef = (goal == AvatarIKGoal.LeftFoot && _leftUpperLeg != null)
                ? _leftUpperLeg.position
                : ((goal == AvatarIKGoal.RightFoot && _rightUpperLeg != null) ? _rightUpperLeg.position : pos);
            Vector3 kneePole = new Vector3(hipRef.x, bodyBaseY + 0.50f + _pelvisOffset, hipRef.z) + fwd * 0.55f;
            _animator.SetIKHintPositionWeight(kneeHint, w * 0.28f);
            _animator.SetIKHintPosition(kneeHint, kneePole);
        }
    }
}
