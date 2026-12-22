using System.Collections.Generic;
using EmberIsle.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace EmberIsle.Gameplay
{
    [DefaultExecutionOrder(100)]
    public sealed class CharacterAppearanceSync : MonoBehaviour
    {
        [SerializeField] private CharacterProfileSO _profile;
        [SerializeField] private CharacterProfileEventChannelSO _profileEvent;
        [SerializeField] private GameObject _firstPersonArmsRoot;
        [SerializeField] private Transform _armsMeshTransform;
        [SerializeField] private Renderer _armsRenderer;
        [SerializeField] private GameObject _thirdPersonAvatarRoot;
        [SerializeField] private GameObject[] _bodyRoots;
        [SerializeField] private GameObject[] _hairRoots;
        [SerializeField] private GameObject[] _facialHairRoots;
        [SerializeField] private GameObject[] _accessoryRoots;
        [SerializeField] private GameObject[] _outfitDetailRoots;
        [SerializeField] private Animator _thirdPersonAnimator;
        [SerializeField] private Transform _thirdPersonHandSocket;
        [SerializeField] private Transform _thirdPersonLeftHandSocket;
        [SerializeField] private Transform _thirdPersonPalmSocket;
        [SerializeField] private HairSpringBone _hairSpringBone;
        [SerializeField] private HumanoidFootIkDriver _footIkDriver;
        [SerializeField] private GameFeelConfigSO _feelConfig;
        [SerializeField] private TorchLightFlicker _torchFlicker;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int MoveSpeedHash = Animator.StringToHash("MoveSpeed");
        private static readonly int MoveXHash = Animator.StringToHash("MoveX");
        private static readonly int MoveZHash = Animator.StringToHash("MoveZ");
        private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
        private static readonly int IsCrouchingHash = Animator.StringToHash("IsCrouching");
        private static readonly int VerticalVelHash = Animator.StringToHash("VerticalVel");
        private static readonly int AttackTriggerHash = Animator.StringToHash("Attack");
        private static readonly int IsSittingHash = Animator.StringToHash("IsSitting");
        private static readonly int GatherTriggerHash = Animator.StringToHash("Gather");
        private static readonly int ChopTriggerHash = Animator.StringToHash("Chop");
        private static readonly int MineTriggerHash = Animator.StringToHash("Mine");
        private static readonly int AttackMeleeTriggerHash = Animator.StringToHash("AttackMelee");
        private static readonly int BowDrawTriggerHash = Animator.StringToHash("BowDraw");
        private static readonly int FishCastTriggerHash = Animator.StringToHash("FishCast");
        private static readonly int IsFishingWaitHash = Animator.StringToHash("IsFishingWait");
        private static readonly int IsFishingBitingHash = Animator.StringToHash("IsFishingBiting");
        private static readonly int FishReelTriggerHash = Animator.StringToHash("FishReel");
        private static readonly int EmptyStateHash = Animator.StringToHash("Empty");
        private static readonly int RightGripPoseHash = Animator.StringToHash("RightGripPose");
        private static readonly int LeftGripPoseHash = Animator.StringToHash("LeftGripPose");
        private int _skinSubmeshIndex = -1;
        private int _sleeveSubmeshIndex = -1;
        private int _leatherSubmeshIndex = -1;
        private MaterialPropertyBlock _mpb;

        private readonly List<Renderer> _thirdPersonRenderers = new List<Renderer>(24);
        private readonly List<Renderer> _bodyRenderers = new List<Renderer>(4);
        private readonly List<Renderer> _hairRenderers = new List<Renderer>(8);
        private readonly List<Renderer> _facialRenderers = new List<Renderer>(4);
        private readonly List<Renderer> _accessoryRenderers = new List<Renderer>(4);
        private readonly List<Renderer> _outfitDetailRenderers = new List<Renderer>(4);

        private CameraViewMode _currentMode = CameraViewMode.FirstPerson;
        private ItemDataSO _equippedItem;
        private GameObject _thirdPersonHeldVisual;
        private Transform _thirdPersonOffHandSocket;
        private Transform _thirdPersonRodTipSocket;
        private Quaternion _thirdPersonBaseVisualRot = Quaternion.identity;
        private float _tpRodBendDeg;
        private float _tpRodBendVel;
        private Transform _thirdPersonTorchTipAnchor;
        private readonly SurfaceAwareFingerSolver _tpRightFingerSolver = new SurfaceAwareFingerSolver();
        private readonly SurfaceAwareFingerSolver _tpLeftFingerSolver = new SurfaceAwareFingerSolver();
        private Transform _tpLeftUpperArm;
        private Transform _tpLeftLowerArm;
        private Transform _tpLeftHand;
        private Transform _tpRightUpperArm;
        private Transform _tpRightLowerArm;
        private Transform _tpRightHand;
        private Vector3 _baseAvatarLocalPos;
        private float _strideTimer;
        private int _rightGripPose;
        private int _leftGripPose;
        private float _targetRightLayerWeight;
        private float _targetLeftLayerWeight;
        private float _torsoPitchLean;
        private float _torsoPitchVel;
        private float _torsoRollLean;
        private float _torsoRollVel;
        private float _turnBankRoll;
        private float _turnBankVel;
        private float _attackLayerWeight;
        private float _attackLayerVel;
        private float _attackLayerTimer;
        private bool _isFishingWait;
        private FishingVisualPhase _fishingPhase = FishingVisualPhase.None;
        private bool _isSitting;
        private float _sitVisualDropY;
        private float _sitVisualDropVel;
        private Transform _spineBone;
        private Transform _chestBone;
        private Transform _upperChestBone;
        private Transform _neckBone;
        private float _prevYawDeg;
        private bool _hasPrevYaw;
        private GameSessionManager _session;

        public float CurrentAttackLayerWeight => _attackLayerWeight;

        public void Configure(
            CharacterProfileSO profile,
            CharacterProfileEventChannelSO profileEvent,
            GameObject firstPersonArmsRoot,
            Transform armsMeshTransform,
            Renderer armsRenderer,
            GameObject thirdPersonAvatarRoot,
            GameObject[] bodyRoots,
            GameObject[] hairRoots,
            GameObject[] facialHairRoots,
            GameObject[] accessoryRoots,
            Transform thirdPersonHandSocket,
            GameObject[] outfitDetailRoots = null,
            Animator thirdPersonAnimator = null,
            Transform thirdPersonLeftHandSocket = null,
            HairSpringBone hairSpringBone = null,
            HumanoidFootIkDriver footIkDriver = null,
            GameFeelConfigSO feelConfig = null,
            TorchLightFlicker torchFlicker = null,
            Transform thirdPersonPalmSocket = null)
        {
            _profile = profile;
            _profileEvent = profileEvent;
            _firstPersonArmsRoot = firstPersonArmsRoot;
            _armsMeshTransform = armsMeshTransform;
            _armsRenderer = armsRenderer;
            _thirdPersonAvatarRoot = thirdPersonAvatarRoot;
            _bodyRoots = bodyRoots;
            _hairRoots = hairRoots;
            _facialHairRoots = facialHairRoots;
            _accessoryRoots = accessoryRoots;
            _thirdPersonHandSocket = thirdPersonHandSocket;
            _thirdPersonLeftHandSocket = thirdPersonLeftHandSocket;
            _thirdPersonPalmSocket = thirdPersonPalmSocket;
            _outfitDetailRoots = outfitDetailRoots;
            _thirdPersonAnimator = thirdPersonAnimator;
            _hairSpringBone = hairSpringBone;
            _footIkDriver = footIkDriver;
            _feelConfig = feelConfig;
            _torchFlicker = torchFlicker;
            CacheAllRenderers();
            CacheHumanoidSpineBones();
        }

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            _session = FindAnyObjectByType<GameSessionManager>();
            if (_thirdPersonAvatarRoot != null)
            {
                _baseAvatarLocalPos = _thirdPersonAvatarRoot.transform.localPosition;
            }
            CacheAllRenderers();
            CacheHumanoidSpineBones();
        }

        private void CacheHumanoidSpineBones()
        {
            _spineBone = null;
            _chestBone = null;
            _upperChestBone = null;
            _neckBone = null;
            _tpLeftUpperArm = null;
            _tpLeftLowerArm = null;
            _tpLeftHand = null;
            _tpRightUpperArm = null;
            _tpRightLowerArm = null;
            _tpRightHand = null;
            if (_thirdPersonAnimator != null && _thirdPersonAnimator.isHuman)
            {
                _spineBone = _thirdPersonAnimator.GetBoneTransform(HumanBodyBones.Spine);
                _chestBone = _thirdPersonAnimator.GetBoneTransform(HumanBodyBones.Chest);
                _upperChestBone = _thirdPersonAnimator.GetBoneTransform(HumanBodyBones.UpperChest);
                _neckBone = _thirdPersonAnimator.GetBoneTransform(HumanBodyBones.Neck);
                _tpLeftUpperArm = _thirdPersonAnimator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
                _tpLeftLowerArm = _thirdPersonAnimator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
                _tpLeftHand = _thirdPersonAnimator.GetBoneTransform(HumanBodyBones.LeftHand);
                _tpRightUpperArm = _thirdPersonAnimator.GetBoneTransform(HumanBodyBones.RightUpperArm);
                _tpRightLowerArm = _thirdPersonAnimator.GetBoneTransform(HumanBodyBones.RightLowerArm);
                _tpRightHand = _thirdPersonAnimator.GetBoneTransform(HumanBodyBones.RightHand);
            }
            if (_thirdPersonAvatarRoot != null)
            {
                _tpRightFingerSolver.Initialize(_thirdPersonAvatarRoot.transform, isRightHand: true, _thirdPersonAnimator);
                _tpLeftFingerSolver.Initialize(_thirdPersonAvatarRoot.transform, isRightHand: false, _thirdPersonAnimator);
            }
        }

        private void OnEnable()
        {
            if (_profileEvent != null) _profileEvent.Raised += ApplyAppearance;
        }

        private void OnDisable()
        {
            if (_profileEvent != null) _profileEvent.Raised -= ApplyAppearance;
        }

        private void Start()
        {
            if (_session != null)
            {
                ApplyAppearance(_session.ActiveAppearance);
            }
            else if (_profile != null)
            {
                ApplyAppearance(_profile.activeAppearance);
            }
            SetCameraPerspective(_currentMode);
        }

        private void CacheAllRenderers()
        {
            _skinSubmeshIndex = -1;
            _sleeveSubmeshIndex = -1;
            _leatherSubmeshIndex = -1;
            if (_armsRenderer != null)
            {
                Material[] mats = _armsRenderer.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    string mName = mats[i].name;
                    if (mName.Contains("SkinHuman") && _skinSubmeshIndex < 0) _skinSubmeshIndex = i;
                    else if (mName.Contains("ClothTunic") && _sleeveSubmeshIndex < 0) _sleeveSubmeshIndex = i;
                    else if (mName.Contains("LeatherFabric") && _leatherSubmeshIndex < 0) _leatherSubmeshIndex = i;
                }
            }

            _thirdPersonRenderers.Clear();
            CacheGroup(_bodyRoots, _bodyRenderers);
            CacheGroup(_hairRoots, _hairRenderers);
            CacheGroup(_facialHairRoots, _facialRenderers);
            CacheGroup(_accessoryRoots, _accessoryRenderers);
            CacheGroup(_outfitDetailRoots, _outfitDetailRenderers);
        }

        private void CacheGroup(GameObject[] roots, List<Renderer> dest)
        {
            dest.Clear();
            if (roots == null) return;
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i] == null) continue;
                Renderer[] rs = roots[i].GetComponentsInChildren<Renderer>(true);
                for (int r = 0; r < rs.Length; r++)
                {
                    if (rs[r] == null) continue;
                    dest.Add(rs[r]);
                    _thirdPersonRenderers.Add(rs[r]);
                }
            }
        }

        public void SetCameraPerspective(CameraViewMode mode)
        {
            _currentMode = mode;
            bool isFp = mode == CameraViewMode.FirstPerson;
            if (_firstPersonArmsRoot != null) _firstPersonArmsRoot.SetActive(isFp);

            ShadowCastingMode modeShadow = isFp ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
            for (int i = 0; i < _thirdPersonRenderers.Count; i++)
            {
                if (_thirdPersonRenderers[i] != null)
                {
                    _thirdPersonRenderers[i].shadowCastingMode = modeShadow;
                }
            }

            if (_thirdPersonHeldVisual != null)
            {
                _thirdPersonHeldVisual.SetActive(!isFp);
            }
            if (_hairSpringBone != null)
            {
                _hairSpringBone.SetSimulationEnabled(!isFp);
            }
            if (_torchFlicker != null)
            {
                _torchFlicker.SetPerspective(isFp);
            }
        }

        public void SetThirdPersonEquippedItem(ItemDataSO item)
        {
            ItemGripPose grip = ItemGripResolver.Resolve(item);
            ApplyGripTargets(grip);
            ApplyGripToThirdPersonAnimator(1f);

            if (_equippedItem == item && _thirdPersonHeldVisual != null)
            {
                _thirdPersonHeldVisual.SetActive(_currentMode != CameraViewMode.FirstPerson);
                return;
            }

            _equippedItem = item;
            _thirdPersonOffHandSocket = null;
            _thirdPersonTorchTipAnchor = null;
            _torchFlicker?.SetThirdPersonTipAnchor(null);
            _tpRightFingerSolver.ClearTarget();
            _tpLeftFingerSolver.ClearTarget();
            if (_thirdPersonHeldVisual != null)
            {
                Destroy(_thirdPersonHeldVisual);
                _thirdPersonHeldVisual = null;
            }

            bool usesLeft = ItemGripResolver.UsesLeftHandSocket(grip) && _thirdPersonLeftHandSocket != null;
            Transform activeSocket = usesLeft
                ? _thirdPersonLeftHandSocket
                : (ItemGripResolver.UsesPalmSocket(grip) && _thirdPersonPalmSocket != null ? _thirdPersonPalmSocket : _thirdPersonHandSocket);

            _thirdPersonRodTipSocket = null;
            _tpRodBendDeg = 0f;
            _tpRodBendVel = 0f;
            if (item != null && item.viewmodelPrefab != null && activeSocket != null)
            {
                _thirdPersonHeldVisual = Instantiate(item.viewmodelPrefab, activeSocket, false);
                ItemGripResolver.ApplyHeldVisualPose(_thirdPersonHeldVisual.transform, item, grip, isFirstPerson: false);
                _thirdPersonBaseVisualRot = _thirdPersonHeldVisual.transform.localRotation;
                _thirdPersonRodTipSocket = item.isFishingRod ? _thirdPersonHeldVisual.transform.Find("RodTipSocket") : null;
                if (item.useVisualTint)
                {
                    if (_mpb == null) _mpb = new MaterialPropertyBlock();
                    ApplyTintToHierarchy(_thirdPersonHeldVisual, item.visualTint, _mpb);
                }
                if (item.useOffHandIkTarget)
                {
                    _thirdPersonOffHandSocket = _thirdPersonHeldVisual.transform.Find("OffHandSocket");
                }
                if (item.repelsShadowStalkers)
                {
                    _thirdPersonTorchTipAnchor = _thirdPersonHeldVisual.transform.Find("TorchTipAnchor");
                    _torchFlicker?.SetThirdPersonTipAnchor(_thirdPersonTorchTipAnchor);
                }
                if (usesLeft)
                {
                    _tpLeftFingerSolver.SetHeldTarget(_thirdPersonHeldVisual.transform, item, grip);
                    if (_thirdPersonOffHandSocket != null) _tpRightFingerSolver.SetHeldTarget(_thirdPersonHeldVisual.transform, item, grip);
                }
                else
                {
                    _tpRightFingerSolver.SetHeldTarget(_thirdPersonHeldVisual.transform, item, grip);
                    if (_thirdPersonOffHandSocket != null) _tpLeftFingerSolver.SetHeldTarget(_thirdPersonHeldVisual.transform, item, grip);
                }
                _thirdPersonHeldVisual.SetActive(_currentMode != CameraViewMode.FirstPerson);
            }
        }

        private void ApplyGripTargets(ItemGripPose grip)
        {
            switch (grip)
            {
                case ItemGripPose.Grip:
                    _rightGripPose = 1;
                    _leftGripPose = 0;
                    _targetRightLayerWeight = 1f;
                    _targetLeftLayerWeight = 0f;
                    break;
                case ItemGripPose.Pinch:
                    _rightGripPose = 2;
                    _leftGripPose = 0;
                    _targetRightLayerWeight = 1f;
                    _targetLeftLayerWeight = 0f;
                    break;
                case ItemGripPose.BowHold:
                    _rightGripPose = 3;
                    _leftGripPose = 3;
                    _targetRightLayerWeight = 1f;
                    _targetLeftLayerWeight = 1f;
                    break;
                case ItemGripPose.TwoHanded:
                    _rightGripPose = 4;
                    _leftGripPose = 4;
                    _targetRightLayerWeight = 1f;
                    _targetLeftLayerWeight = 1f;
                    break;
                default:
                    _rightGripPose = 0;
                    _leftGripPose = 0;
                    _targetRightLayerWeight = 0f;
                    _targetLeftLayerWeight = 0f;
                    break;
            }
        }

        private void ApplyGripToThirdPersonAnimator(float blendAlpha)
        {
            if (_thirdPersonAnimator == null || _thirdPersonAnimator.runtimeAnimatorController == null) return;
            _thirdPersonAnimator.SetInteger(RightGripPoseHash, _rightGripPose);
            _thirdPersonAnimator.SetInteger(LeftGripPoseHash, _leftGripPose);
            if (_thirdPersonAnimator.layerCount > 1)
            {
                float curR = _thirdPersonAnimator.GetLayerWeight(1);
                _thirdPersonAnimator.SetLayerWeight(1, Mathf.Lerp(curR, _targetRightLayerWeight, blendAlpha));
            }
            if (_thirdPersonAnimator.layerCount > 2)
            {
                float curL = _thirdPersonAnimator.GetLayerWeight(2);
                _thirdPersonAnimator.SetLayerWeight(2, Mathf.Lerp(curL, _targetLeftLayerWeight, blendAlpha));
            }
        }

        public void TriggerThirdPersonSwing() => TriggerThirdPersonAction(SurvivalActionAnim.AttackSwing);

        public void TriggerThirdPersonAction(SurvivalActionAnim action)
        {
            if (_thirdPersonAnimator == null || !_thirdPersonAnimator.isActiveAndEnabled || _thirdPersonAnimator.runtimeAnimatorController == null) return;

            switch (action)
            {
                case SurvivalActionAnim.GatherPickup:
                    _thirdPersonAnimator.SetTrigger(GatherTriggerHash);
                    return;
                case SurvivalActionAnim.AttackMelee:
                    _attackLayerTimer = 0.72f;
                    _thirdPersonAnimator.SetTrigger(AttackMeleeTriggerHash);
                    return;
                case SurvivalActionAnim.ChopTree:
                    _attackLayerTimer = 0.90f;
                    _thirdPersonAnimator.SetTrigger(ChopTriggerHash);
                    return;
                case SurvivalActionAnim.MineOre:
                    _attackLayerTimer = 0.98f;
                    _thirdPersonAnimator.SetTrigger(MineTriggerHash);
                    return;
                case SurvivalActionAnim.BowDraw:
                    _attackLayerTimer = 0.90f;
                    _thirdPersonAnimator.SetTrigger(BowDrawTriggerHash);
                    return;
                case SurvivalActionAnim.FishCast:
                    _attackLayerTimer = 0.90f;
                    _thirdPersonAnimator.SetTrigger(FishCastTriggerHash);
                    return;
                case SurvivalActionAnim.FishReel:
                    _attackLayerTimer = 0.90f;
                    _thirdPersonAnimator.SetTrigger(FishReelTriggerHash);
                    return;
                default:
                    _attackLayerTimer = 0.72f;
                    _thirdPersonAnimator.SetTrigger(AttackTriggerHash);
                    return;
            }
        }

        public void SetThirdPersonFishingWait(bool waiting)
        {
            _isFishingWait = waiting;
            if (!waiting && (_fishingPhase == FishingVisualPhase.Waiting || _fishingPhase == FishingVisualPhase.Biting))
            {
                _fishingPhase = FishingVisualPhase.None;
            }
            if (_thirdPersonAnimator != null && _thirdPersonAnimator.runtimeAnimatorController != null)
            {
                _thirdPersonAnimator.SetBool(IsFishingWaitHash, waiting);
            }
        }

        public void SetThirdPersonFishingPhase(FishingVisualPhase phase)
        {
            _fishingPhase = phase;
            bool waitPose = phase == FishingVisualPhase.Waiting;
            bool bitePose = phase == FishingVisualPhase.Biting;
            _isFishingWait = waitPose || bitePose;
            if (_thirdPersonAnimator != null && _thirdPersonAnimator.runtimeAnimatorController != null)
            {
                _thirdPersonAnimator.SetBool(IsFishingWaitHash, waitPose || bitePose);
                _thirdPersonAnimator.SetBool(IsFishingBitingHash, bitePose);
            }
            if (phase == FishingVisualPhase.Casting) TriggerThirdPersonAction(SurvivalActionAnim.FishCast);
            else if (phase == FishingVisualPhase.Reeling) TriggerThirdPersonAction(SurvivalActionAnim.FishReel);
        }

        public Vector3 GetThirdPersonItemTipWorldPosition(float forwardDist = 0.95f, float upDist = 0.42f)
        {
            if (_thirdPersonRodTipSocket != null)
            {
                return _thirdPersonRodTipSocket.position;
            }
            if (_thirdPersonHeldVisual != null)
            {
                return _thirdPersonHeldVisual.transform.TransformPoint(new Vector3(0f, upDist, forwardDist));
            }
            if (_thirdPersonPalmSocket != null)
            {
                return _thirdPersonPalmSocket.position + _thirdPersonPalmSocket.forward * forwardDist + _thirdPersonPalmSocket.up * upDist;
            }
            return _thirdPersonAvatarRoot != null ? _thirdPersonAvatarRoot.transform.position + Vector3.up * 1.45f : transform.position + Vector3.up * 1.45f;
        }

        public void TickThirdPersonMotion(float dt, float moveSpeedRatio, bool isSprinting, bool isGrounded = true, Vector3 worldVelocity = default, Vector3 worldWind = default, bool isCrouching = false, float verticalVelocity = 0f, bool justJumped = false, bool isSitting = false)
        {
            _isSitting = isSitting;
            if (_footIkDriver != null) _footIkDriver.SetMotionState(isGrounded, moveSpeedRatio, justJumped, isSitting);
            if (_hairSpringBone != null) _hairSpringBone.SetWind(worldWind);

            if (_thirdPersonAvatarRoot == null) return;

            if (_thirdPersonAnimator != null && _thirdPersonAnimator.runtimeAnimatorController != null)
            {
                float safeDt = Mathf.Max(0.0001f, dt);
                float clampedSpeed = isSprinting ? Mathf.Max(0.85f, moveSpeedRatio) : Mathf.Clamp(moveSpeedRatio * 0.6f, 0f, 0.65f);
                Transform refParent = _thirdPersonAvatarRoot.transform.parent != null
                    ? _thirdPersonAvatarRoot.transform.parent
                    : _thirdPersonAvatarRoot.transform;
                Vector3 localVel = refParent.InverseTransformDirection(worldVelocity);
                float moveX = Mathf.Clamp(localVel.x / 5.6f, -1.2f, 1.2f);
                float moveZ = Mathf.Clamp(localVel.z / 5.6f, -1.2f, 1.65f);

                _thirdPersonAnimator.SetFloat(MoveSpeedHash, clampedSpeed, 0.08f, safeDt);
                _thirdPersonAnimator.SetFloat(MoveXHash, moveX, 0.07f, safeDt);
                _thirdPersonAnimator.SetFloat(MoveZHash, moveZ, 0.07f, safeDt);
                _thirdPersonAnimator.SetBool(IsGroundedHash, isGrounded);
                _thirdPersonAnimator.SetBool(IsCrouchingHash, isCrouching);
                _thirdPersonAnimator.SetBool(IsSittingHash, isSitting);
                _thirdPersonAnimator.SetBool(IsFishingWaitHash, _isFishingWait);
                _thirdPersonAnimator.SetFloat(VerticalVelHash, verticalVelocity);
                float targetSitDrop = _isSitting ? -0.52f : 0f;
                _sitVisualDropY = Mathf.SmoothDamp(_sitVisualDropY, targetSitDrop, ref _sitVisualDropVel, 0.12f, Mathf.Infinity, safeDt);
                if (!_isSitting && Mathf.Abs(_sitVisualDropY) < 0.002f) _sitVisualDropY = 0f;
                ApplyGripToThirdPersonAnimator(1f - Mathf.Exp(-14f * safeDt));

                // Dynamically gate UpperBodyAttack (Layer 3) to 0 when idle/locomoting so Spine/Chest stay free
                if (_attackLayerTimer > 0f) _attackLayerTimer = Mathf.Max(0f, _attackLayerTimer - safeDt);
                bool attackActive = _isFishingWait || _attackLayerTimer > 0.14f;
                if (_thirdPersonAnimator.layerCount > 3)
                {
                    AnimatorStateInfo atkState = _thirdPersonAnimator.GetCurrentAnimatorStateInfo(3);
                    if (atkState.shortNameHash != EmptyStateHash && (atkState.loop || atkState.normalizedTime < 0.85f))
                    {
                        attackActive = true;
                    }
                    float atkTarget = attackActive ? 1f : 0f;
                    float atkSmooth = attackActive ? 0.045f : 0.10f;
                    _attackLayerWeight = Mathf.SmoothDamp(_attackLayerWeight, atkTarget, ref _attackLayerVel, atkSmooth, Mathf.Infinity, safeDt);
                    if (!attackActive && _attackLayerWeight < 0.005f) _attackLayerWeight = 0f;
                    _thirdPersonAnimator.SetLayerWeight(3, _attackLayerWeight);
                }

                float maxPitch = _feelConfig != null ? _feelConfig.maxTorsoPitchLeanDeg : 4.5f;
                float maxRoll = _feelConfig != null ? _feelConfig.maxTorsoRollLeanDeg : 6.5f;
                float maxBank = _feelConfig != null ? _feelConfig.maxTurnBankDeg : 5.5f;
                float leanSmoothTime = _feelConfig != null ? Mathf.Max(0.03f, _feelConfig.torsoLeanSmoothTime) : 0.11f;
                float curveT = Mathf.Clamp01(moveSpeedRatio);
                if (_feelConfig != null && _feelConfig.torsoLeanCurve != null && _feelConfig.torsoLeanCurve.length >= 2)
                {
                    curveT = _feelConfig.torsoLeanCurve.Evaluate(curveT);
                }

                float fwdFactor = Mathf.Clamp(localVel.z / 7.5f, -0.6f, 1f);
                float latFactor = Mathf.Clamp(localVel.x / 5.5f, -1f, 1f);

                float tgtPitch = (!_isSitting && _currentMode != CameraViewMode.FirstPerson && moveSpeedRatio > 0.03f)
                    ? maxPitch * curveT * (isSprinting ? 1f : 0.45f) * fwdFactor
                    : 0f;
                float tgtRoll = (!_isSitting && _currentMode != CameraViewMode.FirstPerson && moveSpeedRatio > 0.03f)
                    ? -maxRoll * 0.38f * curveT * latFactor
                    : 0f;

                float tgtTurnBank = 0f;
                float curYaw = refParent.eulerAngles.y;
                if (!_isSitting && _hasPrevYaw && safeDt > 0.0001f && _currentMode != CameraViewMode.FirstPerson)
                {
                    float yawRate = Mathf.DeltaAngle(_prevYawDeg, curYaw) / safeDt;
                    tgtTurnBank = Mathf.Clamp(-yawRate * 0.030f * curveT, -maxBank, maxBank);
                }
                _prevYawDeg = curYaw;
                _hasPrevYaw = true;

                _torsoPitchLean = Mathf.SmoothDamp(_torsoPitchLean, tgtPitch, ref _torsoPitchVel, leanSmoothTime, Mathf.Infinity, safeDt);
                _torsoRollLean = Mathf.SmoothDamp(_torsoRollLean, tgtRoll, ref _torsoRollVel, leanSmoothTime, Mathf.Infinity, safeDt);
                _turnBankRoll = Mathf.SmoothDamp(_turnBankRoll, tgtTurnBank, ref _turnBankVel, leanSmoothTime * 0.9f, Mathf.Infinity, safeDt);
                return;
            }

            if (_currentMode == CameraViewMode.FirstPerson) return;

            if (moveSpeedRatio > 0.05f)
            {
                _strideTimer += dt * (isSprinting ? 12.5f : 8.5f);
                float bob = Mathf.Abs(Mathf.Sin(_strideTimer)) * 0.045f * moveSpeedRatio;
                float tilt = Mathf.Sin(_strideTimer * 0.5f) * 2.2f * moveSpeedRatio;
                _thirdPersonAvatarRoot.transform.localPosition = _baseAvatarLocalPos + new Vector3(0f, bob, 0f);
                _thirdPersonAvatarRoot.transform.localRotation = Quaternion.Euler(moveSpeedRatio * (isSprinting ? 7f : 3.5f), 0f, tilt);
            }
            else
            {
                _thirdPersonAvatarRoot.transform.localPosition = Vector3.Lerp(_thirdPersonAvatarRoot.transform.localPosition, _baseAvatarLocalPos, 1f - Mathf.Exp(-10f * dt));
                _thirdPersonAvatarRoot.transform.localRotation = Quaternion.Slerp(_thirdPersonAvatarRoot.transform.localRotation, Quaternion.identity, 1f - Mathf.Exp(-10f * dt));
            }
        }

        private void LateUpdate()
        {
            // Applied strictly after Animator + OnAnimatorIK (order 100) and before HairSpringBone (order 200).
            // Keep avatar root upright so Foot IK feet remain planted flat; distribute banking lean across spine bones.
            if (_thirdPersonAvatarRoot != null && _thirdPersonAnimator != null && _thirdPersonAnimator.runtimeAnimatorController != null)
            {
                _thirdPersonAvatarRoot.transform.localPosition = _baseAvatarLocalPos + new Vector3(0f, _sitVisualDropY, 0f);
                _thirdPersonAvatarRoot.transform.localRotation = Quaternion.identity;

                if (_currentMode != CameraViewMode.FirstPerson && _spineBone != null)
                {
                    float pitch = _torsoPitchLean;
                    // Damp procedural lateral roll & turn bank to zero during Layer 3 chops/attacks/fishing so back stays dead straight
                    float attackRollDamp = (_attackLayerWeight > 0.05f || _fishingPhase != FishingVisualPhase.None)
                        ? 1f - Mathf.Clamp01((Mathf.Max(_attackLayerWeight, _fishingPhase != FishingVisualPhase.None ? 1f : 0f) - 0.05f) / 0.15f)
                        : 1f;
                    float roll = Mathf.Clamp(_torsoRollLean + _turnBankRoll, -3.5f, 3.5f) * attackRollDamp;
                    if (Mathf.Abs(pitch) > 0.01f || Mathf.Abs(roll) > 0.01f)
                    {
                        Transform refParent = _thirdPersonAvatarRoot.transform.parent != null
                            ? _thirdPersonAvatarRoot.transform.parent
                            : _thirdPersonAvatarRoot.transform;
                        Vector3 axisRight = refParent.right;
                        Vector3 axisFwd = refParent.forward;

                        ApplySpineLean(_spineBone, axisRight, axisFwd, pitch * 0.35f, roll * 0.35f);
                        ApplySpineLean(_chestBone, axisRight, axisFwd, pitch * 0.40f, roll * 0.40f);
                        ApplySpineLean(_upperChestBone, axisRight, axisFwd, pitch * 0.25f, roll * 0.25f);
                        ApplySpineLean(_neckBone, axisRight, axisFwd, -pitch * 0.35f, -roll * 0.25f);
                    }
                }

                // 3P fishing rod bend/vibration overlay (non-compounding, zero-GC)
                if (_thirdPersonHeldVisual != null && _equippedItem != null && _equippedItem.isFishingRod)
                {
                    float t = Time.time;
                    float targetBend = _fishingPhase == FishingVisualPhase.Biting
                        ? 22f + Mathf.Sin(t * 42f) * 4.5f
                        : (_fishingPhase == FishingVisualPhase.Reeling ? 16f + Mathf.Sin(t * 24f) * 3.5f
                        : (_fishingPhase == FishingVisualPhase.Waiting ? 4.5f + Mathf.Sin(t * 2.1f) * 1.0f : 0f));
                    _tpRodBendDeg = Mathf.SmoothDamp(_tpRodBendDeg, targetBend, ref _tpRodBendVel, 0.06f, Mathf.Infinity, Mathf.Max(0.0001f, Time.deltaTime));
                    _thirdPersonHeldVisual.transform.localRotation = _thirdPersonBaseVisualRot * Quaternion.Euler(_tpRodBendDeg, 0f, 0f);
                }

                // 3P Off-Hand Analytical IK & Surface-Aware Finger Stop (zero-GC, runs before HairSpringBone order 200)
                if (_currentMode != CameraViewMode.FirstPerson && _thirdPersonHeldVisual != null && _equippedItem != null)
                {
                    float offHandScale = _isFishingWait ? 0.65f : Mathf.Clamp01(1f - _attackLayerWeight);
                    if (_thirdPersonOffHandSocket != null && offHandScale > 0.02f)
                    {
                        ItemGripPose grip = ItemGripResolver.Resolve(_equippedItem);
                        bool rightIsOffHand = ItemGripResolver.UsesLeftHandSocket(grip);
                        Transform refParent = _thirdPersonAvatarRoot.transform;
                        if (rightIsOffHand && _tpRightUpperArm != null && _tpRightLowerArm != null && _tpRightHand != null)
                        {
                            Vector3 pole = _tpRightUpperArm.position + refParent.right * 0.55f - refParent.up * 0.52f;
                            AnalyticalTwoBoneArmIk.Solve(_tpRightUpperArm, _tpRightLowerArm, _tpRightHand, _thirdPersonOffHandSocket.position, _thirdPersonOffHandSocket.rotation, pole, 0.92f * offHandScale, 0.25f);
                        }
                        else if (!rightIsOffHand && _tpLeftUpperArm != null && _tpLeftLowerArm != null && _tpLeftHand != null)
                        {
                            Vector3 pole = _tpLeftUpperArm.position - refParent.right * 0.55f - refParent.up * 0.52f;
                            AnalyticalTwoBoneArmIk.Solve(_tpLeftUpperArm, _tpLeftLowerArm, _tpLeftHand, _thirdPersonOffHandSocket.position, _thirdPersonOffHandSocket.rotation, pole, 0.92f * offHandScale, 0f);
                        }
                    }

                    float clearance = _feelConfig != null ? _feelConfig.fingerSurfaceClearance : 0.0015f;
                    _tpRightFingerSolver.SolveLateUpdate(clearance);
                    _tpLeftFingerSolver.SolveLateUpdate(clearance);
                }
            }
        }

        private static void ApplySpineLean(Transform bone, Vector3 axisRight, Vector3 axisFwd, float pitchDeg, float rollDeg)
        {
            if (bone == null) return;
            Quaternion delta = Quaternion.AngleAxis(pitchDeg, axisRight) * Quaternion.AngleAxis(rollDeg, axisFwd);
            bone.rotation = delta * bone.rotation;
        }

        public void ApplyAppearance(CharacterAppearanceData data)
        {
            if (_profile == null) return;
            data = _profile.Sanitize(data);
            if (_mpb == null) _mpb = new MaterialPropertyBlock();

            Color skin = _profile.GetTintedSkin(data.skinToneIndex);
            Color tunic = _profile.GetTintedTunic(data.outfitIndex);
            Color trousers = _profile.GetTintedTrousers(data.outfitIndex);
            Color leather = _profile.GetTintedLeather(data.outfitIndex);
            Color hairCol = _profile.GetTintedHair(data.hairColorIndex);
            Color eyeCol = _profile.GetTintedEye(data.eyeColorIndex);

            // 1. First-person arms sync (color + sleeve + strap + Nam/Nu arm scale)
            if (_armsMeshTransform != null)
            {
                _armsMeshTransform.localScale = _profile.GetFpArmsScale(data.bodyPreset);
            }
            if (_armsRenderer != null)
            {
                if (_skinSubmeshIndex >= 0) SetSubmeshTint(_armsRenderer, _skinSubmeshIndex, skin);
                if (_sleeveSubmeshIndex >= 0) SetSubmeshTint(_armsRenderer, _sleeveSubmeshIndex, tunic);
                if (_leatherSubmeshIndex >= 0) SetSubmeshTint(_armsRenderer, _leatherSubmeshIndex, leather);
            }

            // 2. Third-person avatar visibility & unified tint sync
            if (_thirdPersonAvatarRoot != null)
            {
                _thirdPersonAvatarRoot.transform.localScale = _profile.GetBodyScale(data.bodyPreset);
            }
            ToggleArray(_bodyRoots, data.bodyPreset);
            ToggleArray(_hairRoots, data.hairStyle);
            ToggleArray(_facialHairRoots, data.facialHairIndex - 1);
            ToggleArray(_accessoryRoots, data.accessoryIndex - 1);
            int detailIdx = (data.outfitIndex == 0 || data.outfitIndex == 3) ? 0
                : (data.outfitIndex == 1 || data.outfitIndex == 5) ? 1 : 2;
            ToggleArray(_outfitDetailRoots, detailIdx);

            ApplyGroupTints(_bodyRenderers, skin, tunic, trousers, leather, hairCol, eyeCol);
            ApplyGroupTints(_hairRenderers, skin, tunic, trousers, leather, hairCol, eyeCol);
            ApplyGroupTints(_facialRenderers, skin, tunic, trousers, leather, hairCol, eyeCol);
            ApplyGroupTints(_accessoryRenderers, skin, tunic, trousers, leather, hairCol, eyeCol);
            ApplyGroupTints(_outfitDetailRenderers, skin, tunic, trousers, leather, hairCol, eyeCol);
        }

        private void ApplyGroupTints(List<Renderer> renderers, Color skin, Color tunic, Color trousers, Color leather, Color hairCol, Color eyeCol)
        {
            for (int r = 0; r < renderers.Count; r++)
            {
                Renderer rend = renderers[r];
                if (rend == null) continue;
                Material[] mats = rend.sharedMaterials;
                for (int m = 0; m < mats.Length; m++)
                {
                    if (mats[m] == null) continue;
                    string n = mats[m].name;
                    Color tint;
                    if (n.Contains("SkinHuman")) tint = skin;
                    else if (n.Contains("ClothTunic")) tint = tunic;
                    else if (n.Contains("ClothTrousers")) tint = trousers;
                    else if (n.Contains("LeatherFabric")) tint = leather;
                    else if (n.Contains("HairMat")) tint = hairCol;
                    else if (n.Contains("EyeIris")) tint = eyeCol;
                    else continue;

                    SetSubmeshTint(rend, m, tint);
                }
            }
        }

        private void SetSubmeshTint(Renderer rend, int submeshIndex, Color color)
        {
            rend.GetPropertyBlock(_mpb, submeshIndex);
            _mpb.SetColor(BaseColorId, color);
            rend.SetPropertyBlock(_mpb, submeshIndex);
        }

        private static void ToggleArray(GameObject[] roots, int activeIndex)
        {
            if (roots == null) return;
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i] != null) roots[i].SetActive(i == activeIndex);
            }
        }

        private static void ApplyTintToHierarchy(GameObject root, Color tint, MaterialPropertyBlock mpb)
        {
            Renderer[] rends = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rends.Length; i++)
            {
                if (rends[i] == null || rends[i] is ParticleSystemRenderer) continue;
                int subCount = rends[i].sharedMaterials != null ? rends[i].sharedMaterials.Length : 1;
                for (int m = 0; m < subCount; m++)
                {
                    rends[i].GetPropertyBlock(mpb, m);
                    mpb.SetColor(BaseColorId, tint);
                    rends[i].SetPropertyBlock(mpb, m);
                }
            }
        }
    }
}
