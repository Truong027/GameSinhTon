using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Gameplay
{
    public sealed class ViewmodelRigController : MonoBehaviour
    {
        [SerializeField] private Transform _handSocket;
        [SerializeField] private Transform _leftHandSocket;
        [SerializeField] private Transform _palmSocket;
        [SerializeField] private Transform _armsRoot;
        [SerializeField] private Light _torchLight;
        [SerializeField] private TorchLightFlicker _torchFlicker;
        [SerializeField] private GameFeelConfigSO _feelConfig;
        [SerializeField] private Animator _armsAnimator;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int GripPoseHash = Animator.StringToHash("GripPose");

        private MaterialPropertyBlock _mpb;
        private GameObject _currentVisual;
        private Transform _offHandSocket;
        private Transform _activeRodTipSocket;
        private Quaternion _activeBaseVisualRot = Quaternion.identity;
        private float _rodBendDeg;
        private float _rodBendVel;
        private ItemDataSO _currentItem;
        private int _currentGripPose;
        private Vector3 _baseSocketPos;
        private Quaternion _baseSocketRot;
        private Vector3 _baseArmsPos;
        private Quaternion _baseArmsRot;
        private Vector3 _baseTorchLightLocalPos;
        private float _swingTimer;
        private float _swingTotalDuration = 0.34f;
        private SurvivalActionAnim _activeAction = SurvivalActionAnim.AttackSwing;
        private FishingVisualPhase _fishingPhase = FishingVisualPhase.None;
        private float _equipRaiseTimer;
        private float _swayTime;

        private readonly SurfaceAwareFingerSolver _rightFingerSolver = new SurfaceAwareFingerSolver();
        private readonly SurfaceAwareFingerSolver _leftFingerSolver = new SurfaceAwareFingerSolver();
        private Transform _fpLeftUpperArm;
        private Transform _fpLeftLowerArm;
        private Transform _fpLeftHand;
        private Transform _fpRightUpperArm;
        private Transform _fpRightLowerArm;
        private Transform _fpRightHand;
        private readonly RaycastHit[] _wallHits = new RaycastHit[4];
        private float _wallAvoidFactor;
        private float _wallAvoidVel;
        private Transform _playerRoot;
        private Camera _mainCam;

        public float CurrentWallAvoidanceFactor => _wallAvoidFactor;
        public bool HasActiveOffHandTarget => _offHandSocket != null;
        public float ActiveFingerCurlScale => _rightFingerSolver.IsActive ? _rightFingerSolver.ActiveCurlScale : (_leftFingerSolver.IsActive ? _leftFingerSolver.ActiveCurlScale : 0f);

        public void Configure(Transform handSocket, Transform armsRoot, Light torchLight, GameFeelConfigSO feelConfig, Animator armsAnimator = null, Transform leftHandSocket = null, TorchLightFlicker torchFlicker = null, Transform palmSocket = null)
        {
            _handSocket = handSocket;
            _leftHandSocket = leftHandSocket;
            _palmSocket = palmSocket;
            _armsRoot = armsRoot;
            _torchLight = torchLight;
            _torchFlicker = torchFlicker;
            _feelConfig = feelConfig;
            _armsAnimator = armsAnimator;
            if (_armsAnimator != null) _armsAnimator.keepAnimatorStateOnDisable = true;
            CacheBasePoses();
        }

        private void Awake()
        {
            if (_armsAnimator != null) _armsAnimator.keepAnimatorStateOnDisable = true;
            CacheBasePoses();
        }

        private void CacheBasePoses()
        {
            _playerRoot = transform.root;
            if (_mainCam == null) _mainCam = GetComponentInChildren<Camera>(true) ?? Camera.main;
            if (_handSocket != null)
            {
                _baseSocketPos = _handSocket.localPosition;
                _baseSocketRot = _handSocket.localRotation;
            }
            if (_armsRoot != null)
            {
                _baseArmsPos = _armsRoot.localPosition;
                _baseArmsRot = _armsRoot.localRotation;
                _rightFingerSolver.Initialize(_armsRoot, isRightHand: true);
                _leftFingerSolver.Initialize(_armsRoot, isRightHand: false);
                _fpLeftUpperArm = FindDeepChild(_armsRoot, "LeftUpperArm");
                _fpLeftLowerArm = FindDeepChild(_armsRoot, "LeftLowerArm");
                _fpLeftHand = FindDeepChild(_armsRoot, "LeftHand");
                _fpRightUpperArm = FindDeepChild(_armsRoot, "RightUpperArm");
                _fpRightLowerArm = FindDeepChild(_armsRoot, "RightLowerArm");
                _fpRightHand = FindDeepChild(_armsRoot, "RightHand");
            }
            if (_torchLight != null)
            {
                _baseTorchLightLocalPos = _torchLight.transform.localPosition;
            }
        }

        private static Transform FindDeepChild(Transform root, string targetName)
        {
            if (root == null) return null;
            if (root.name == targetName) return root;
            int n = root.childCount;
            for (int i = 0; i < n; i++)
            {
                Transform hit = FindDeepChild(root.GetChild(i), targetName);
                if (hit != null) return hit;
            }
            return null;
        }

        public void SetEquippedItem(ItemDataSO item, float durabilityRatio = 1f)
        {
            ItemGripPose grip = ItemGripResolver.Resolve(item);
            _currentGripPose = (int)grip;
            ApplyGripPoseToAnimator();

            if (_currentItem == item)
            {
                UpdateTorchLight(item);
                return;
            }

            _currentItem = item;
            _offHandSocket = null;
            _activeRodTipSocket = null;
            _rodBendDeg = 0f;
            _rodBendVel = 0f;
            _torchFlicker?.SetFirstPersonTipAnchor(null);
            _rightFingerSolver.ClearTarget();
            _leftFingerSolver.ClearTarget();
            if (_currentVisual != null)
            {
                Destroy(_currentVisual);
                _currentVisual = null;
            }

            bool usesLeft = ItemGripResolver.UsesLeftHandSocket(grip) && _leftHandSocket != null;
            Transform activeSocket = usesLeft
                ? _leftHandSocket
                : (ItemGripResolver.UsesPalmSocket(grip) && _palmSocket != null ? _palmSocket : _handSocket);

            if (item != null && item.viewmodelPrefab != null && activeSocket != null)
            {
                _currentVisual = Instantiate(item.viewmodelPrefab, activeSocket, false);
                ItemGripResolver.ApplyHeldVisualPose(_currentVisual.transform, item, grip, isFirstPerson: true);
                _activeBaseVisualRot = _currentVisual.transform.localRotation;
                _activeRodTipSocket = item.isFishingRod ? _currentVisual.transform.Find("RodTipSocket") : null;
                if (item.useVisualTint)
                {
                    if (_mpb == null) _mpb = new MaterialPropertyBlock();
                    ApplyTint(_currentVisual, item.visualTint, _mpb);
                }
                if (item.useOffHandIkTarget)
                {
                    _offHandSocket = _currentVisual.transform.Find("OffHandSocket");
                }
                if (item.repelsShadowStalkers)
                {
                    Transform tipAnchor = _currentVisual.transform.Find("TorchTipAnchor");
                    _torchFlicker?.SetFirstPersonTipAnchor(tipAnchor);
                }
                if (usesLeft)
                {
                    _leftFingerSolver.SetHeldTarget(_currentVisual.transform, item, grip);
                    if (_offHandSocket != null) _rightFingerSolver.SetHeldTarget(_currentVisual.transform, item, grip);
                }
                else
                {
                    _rightFingerSolver.SetHeldTarget(_currentVisual.transform, item, grip);
                    if (_offHandSocket != null) _leftFingerSolver.SetHeldTarget(_currentVisual.transform, item, grip);
                }
            }

            _equipRaiseTimer = 0.24f;
            UpdateTorchLight(item);
        }

        public void TriggerSwing() => TriggerActionSwing(SurvivalActionAnim.AttackSwing);

        public void SetFishingPhase(FishingVisualPhase phase)
        {
            _fishingPhase = phase;
            if (phase == FishingVisualPhase.Casting) TriggerActionSwing(SurvivalActionAnim.FishCast);
            else if (phase == FishingVisualPhase.Reeling) TriggerActionSwing(SurvivalActionAnim.FishReel);
        }

        public Vector3 GetActiveItemTipWorldPosition(float forwardDist = 0.92f, float upDist = 0.42f)
        {
            if (_activeRodTipSocket != null)
            {
                return _activeRodTipSocket.position;
            }
            if (_currentVisual != null)
            {
                return _currentVisual.transform.TransformPoint(new Vector3(0f, upDist, forwardDist));
            }
            if (_handSocket != null)
            {
                return _handSocket.position + _handSocket.forward * forwardDist + _handSocket.up * upDist;
            }
            return transform.position + transform.forward * 0.7f + Vector3.up * 1.4f;
        }

        public void TriggerActionSwing(SurvivalActionAnim action)
        {
            _activeAction = action;
            float baseDur = _feelConfig != null ? Mathf.Max(0.24f, _feelConfig.viewmodelSwingDuration + 0.08f) : 0.34f;
            _swingTotalDuration = action switch
            {
                SurvivalActionAnim.ChopTree => Mathf.Max(0.42f, baseDur + 0.08f),
                SurvivalActionAnim.MineOre => Mathf.Max(0.48f, baseDur + 0.14f),
                SurvivalActionAnim.BowDraw => 0.38f,
                SurvivalActionAnim.FishCast => 0.42f,
                SurvivalActionAnim.FishReel => 0.60f,
                SurvivalActionAnim.AttackMelee => Mathf.Max(0.30f, baseDur),
                _ => baseDur
            };
            _swingTimer = _swingTotalDuration;
        }

        public void TickVisuals(float deltaTime, Vector2 lookDelta, float moveSpeedRatio)
        {
            Transform motionPivot = _armsRoot != null ? _armsRoot : _handSocket;
            if (motionPivot == null) return;

            Vector3 basePos = _armsRoot != null ? _baseArmsPos : _baseSocketPos;
            Quaternion baseRot = _armsRoot != null ? _baseArmsRot : _baseSocketRot;

            _swayTime += deltaTime * (2.2f + moveSpeedRatio * 7.5f);
            float swayAmt = _feelConfig != null ? _feelConfig.viewmodelSwayAmount : 0.024f;

            // Breathing idle + stride sway
            float breathY = Mathf.Sin(Time.time * 2.1f) * 0.0045f;
            Vector3 swayOffset = new Vector3(
                -Mathf.Clamp(lookDelta.x * 0.0018f, -swayAmt, swayAmt) + Mathf.Cos(_swayTime * 0.5f) * 0.011f * moveSpeedRatio,
                -Mathf.Clamp(lookDelta.y * 0.0018f, -swayAmt, swayAmt) + Mathf.Sin(_swayTime) * 0.015f * moveSpeedRatio + breathY,
                0f);

            // AnimationCurve Equip Raise Arc
            Vector3 equipOffset = Vector3.zero;
            if (_equipRaiseTimer > 0f)
            {
                _equipRaiseTimer = Mathf.Max(0f, _equipRaiseTimer - deltaTime);
                float elapsedFrac = 1f - (_equipRaiseTimer / 0.24f);
                float eq = _feelConfig != null && _feelConfig.equipRaiseCurve != null
                    ? _feelConfig.equipRaiseCurve.Evaluate(elapsedFrac)
                    : (1f - elapsedFrac);
                equipOffset = new Vector3(0f, -eq * 0.18f, -eq * 0.08f);
            }

            // 3-Phase AnimationCurve Strike tailored per SurvivalActionAnim (0 B/frame GC)
            Quaternion swingRot = Quaternion.identity;
            Vector3 swingPos = Vector3.zero;
            if (_swingTimer > 0f)
            {
                _swingTimer = Mathf.Max(0f, _swingTimer - deltaTime);
                float p = 1f - (_swingTimer / _swingTotalDuration);
                Vector3 wRot, sRot, wPos, sPos;
                switch (_activeAction)
                {
                    case SurvivalActionAnim.ChopTree:
                        wRot = new Vector3(-18f, 28f, -26f); sRot = new Vector3(44f, -52f, 38f);
                        wPos = new Vector3(0.09f, 0.05f, -0.06f); sPos = new Vector3(-0.18f, -0.08f, 0.18f);
                        break;
                    case SurvivalActionAnim.MineOre:
                        wRot = new Vector3(-38f, 6f, -6f); sRot = new Vector3(72f, -6f, 6f);
                        wPos = new Vector3(0.02f, 0.12f, -0.08f); sPos = new Vector3(-0.04f, -0.15f, 0.22f);
                        break;
                    case SurvivalActionAnim.AttackMelee:
                        wRot = new Vector3(-12f, 12f, -8f); sRot = new Vector3(18f, -22f, 14f);
                        wPos = new Vector3(0.03f, 0.02f, -0.09f); sPos = new Vector3(-0.06f, -0.02f, 0.24f);
                        break;
                    case SurvivalActionAnim.BowDraw:
                        wRot = new Vector3(-4f, -4f, 2f); sRot = new Vector3(8f, 2f, -2f);
                        wPos = new Vector3(-0.02f, 0.01f, -0.08f); sPos = new Vector3(0.01f, 0f, 0.04f);
                        break;
                    case SurvivalActionAnim.FishCast:
                        wRot = new Vector3(-52f, 10f, -8f); sRot = new Vector3(50f, -10f, 8f);
                        wPos = new Vector3(0.04f, 0.12f, -0.12f); sPos = new Vector3(-0.03f, -0.05f, 0.20f);
                        break;
                    case SurvivalActionAnim.FishReel:
                        wRot = new Vector3(-28f, -4f, 4f); sRot = new Vector3(-16f, -10f, -8f);
                        wPos = new Vector3(0f, 0.06f, -0.09f); sPos = new Vector3(-0.03f, 0.03f, 0.02f);
                        break;
                    default:
                        wRot = new Vector3(-24f, 18f, -14f); sRot = new Vector3(64f, -38f, 26f);
                        wPos = new Vector3(0.05f, 0.06f, -0.07f); sPos = new Vector3(-0.14f, -0.08f, 0.20f);
                        break;
                }
                if (p < 0.28f)
                {
                    float w = p / 0.28f;
                    float easeW = _feelConfig != null && _feelConfig.swingWindupCurve != null
                        ? _feelConfig.swingWindupCurve.Evaluate(w)
                        : Mathf.Sin(w * Mathf.PI * 0.5f);
                    swingRot = Quaternion.Euler(wRot.x * easeW, wRot.y * easeW, wRot.z * easeW);
                    swingPos = wPos * easeW;
                }
                else if (p < 0.55f)
                {
                    float s = (p - 0.28f) / 0.27f;
                    float snap = _feelConfig != null && _feelConfig.swingSlashCurve != null
                        ? _feelConfig.swingSlashCurve.Evaluate(s)
                        : Mathf.SmoothStep(0f, 1f, s);
                    swingRot = Quaternion.Euler(Mathf.Lerp(wRot.x, sRot.x, snap), Mathf.Lerp(wRot.y, sRot.y, snap), Mathf.Lerp(wRot.z, sRot.z, snap));
                    swingPos = Vector3.Lerp(wPos, sPos, snap);
                }
                else
                {
                    float r = (p - 0.55f) / 0.45f;
                    float rec = _feelConfig != null && _feelConfig.swingRecoveryCurve != null
                        ? _feelConfig.swingRecoveryCurve.Evaluate(r)
                        : Mathf.SmoothStep(0f, 1f, r);
                    swingRot = Quaternion.Euler(Mathf.Lerp(sRot.x, 0f, rec), Mathf.Lerp(sRot.y, 0f, rec), Mathf.Lerp(sRot.z, 0f, rec));
                    swingPos = Vector3.Lerp(sPos, Vector3.zero, rec);
                }
            }

            // Fishing stance overlay (0 B/frame GC): gentle breathing hold, tense biting tremor, rhythmic cranking reel
            Quaternion fishRot = Quaternion.identity;
            Vector3 fishPos = Vector3.zero;
            if (_fishingPhase == FishingVisualPhase.Waiting)
            {
                float t = Time.time;
                fishRot = Quaternion.Euler(-14f + Mathf.Sin(t * 2.1f) * 1.4f, -4f, 3f + Mathf.Cos(t * 1.5f) * 0.9f);
                fishPos = new Vector3(0.02f, -0.02f + Mathf.Sin(t * 2.1f) * 0.006f, 0.08f);
            }
            else if (_fishingPhase == FishingVisualPhase.Biting)
            {
                float t = Time.time;
                float tug = Mathf.Sin(t * 44f) * 3.4f + Mathf.Cos(t * 29f) * 1.8f;
                fishRot = Quaternion.Euler(18f + tug, -3f, Mathf.Sin(t * 37f) * 2.4f);
                fishPos = new Vector3(0.01f, -0.045f + Mathf.Sin(t * 44f) * 0.012f, 0.10f);
            }
            else if (_fishingPhase == FishingVisualPhase.Reeling)
            {
                float t = Time.time;
                fishRot = Quaternion.Euler(-24f + Mathf.Sin(t * 26f) * 4.5f, -4f, Mathf.Sin(t * 22f) * 9.0f);
                fishPos = new Vector3(-0.02f, 0.04f, -0.05f + Mathf.Cos(t * 22f) * 0.018f);
            }

            // Viewmodel Wall/Tree Avoidance (zero-GC SphereCastNonAlloc)
            float wallF = UpdateWallAvoidance(deltaTime);
            float maxPull = _feelConfig != null ? _feelConfig.wallAvoidanceMaxPullback : 0.22f;
            Vector3 wallPosOffset = new Vector3(0f, -0.05f * wallF, -maxPull * wallF);
            Quaternion wallRotOffset = Quaternion.Euler(8f * wallF, -14f * wallF, 10f * wallF);

            float damp = 1f - Mathf.Exp(-20f * deltaTime);
            motionPivot.localPosition = Vector3.Lerp(motionPivot.localPosition, basePos + swayOffset + equipOffset + swingPos + fishPos + wallPosOffset, damp);
            motionPivot.localRotation = Quaternion.Slerp(motionPivot.localRotation, baseRot * wallRotOffset * fishRot * swingRot, damp);

            // Smooth procedural rod flex around base equip pose (zero drift, 0 B/frame GC)
            if (_currentVisual != null && _currentItem != null && _currentItem.isFishingRod)
            {
                float tNow = Time.time;
                float targetBend = _fishingPhase == FishingVisualPhase.Biting
                    ? 22f + Mathf.Sin(tNow * 38f) * 5.2f
                    : (_fishingPhase == FishingVisualPhase.Reeling ? 16f + Mathf.Sin(tNow * 24f) * 3.0f
                    : (_fishingPhase == FishingVisualPhase.Waiting ? 4.5f + Mathf.Sin(tNow * 2.1f) * 1.2f : 0f));
                _rodBendDeg = Mathf.SmoothDamp(_rodBendDeg, targetBend, ref _rodBendVel, 0.06f, Mathf.Infinity, Mathf.Max(0.0001f, deltaTime));
                _currentVisual.transform.localRotation = _activeBaseVisualRot * Quaternion.Euler(_rodBendDeg, 0f, 0f);
            }
            if (_armsAnimator != null && _armsAnimator.isActiveAndEnabled && _armsAnimator.runtimeAnimatorController != null && _armsAnimator.GetInteger(GripPoseHash) != _currentGripPose)
            {
                _armsAnimator.SetInteger(GripPoseHash, _currentGripPose);
            }

            if (_torchFlicker == null && _torchLight != null && _torchLight.enabled)
            {
                float t = Time.time;
                float n1 = Mathf.PerlinNoise(t * 9.2f, 0.3f);
                float n2 = Mathf.PerlinNoise(t * 17.5f, 2.8f);
                float flicker = n1 * 0.68f + n2 * 0.32f;
                _torchLight.intensity = 11.0f + flicker * 3.5f;
                _torchLight.color = Color.Lerp(new Color(1.0f, 0.44f, 0.12f), new Color(1.0f, 0.72f, 0.30f), flicker);
                _torchLight.transform.localPosition = _baseTorchLightLocalPos + new Vector3((n1 - 0.5f) * 0.04f, (n2 - 0.5f) * 0.03f, 0f);
            }
        }

        private float UpdateWallAvoidance(float deltaTime)
        {
            if (_mainCam == null) _mainCam = Camera.main;
            float targetFactor = 0f;
            if (_mainCam != null && _armsRoot != null && _armsRoot.gameObject.activeInHierarchy)
            {
                float maxDist = _feelConfig != null ? _feelConfig.wallAvoidanceDistance : 0.60f;
                float radius = _feelConfig != null ? _feelConfig.wallAvoidanceRadius : 0.14f;
                Vector3 origin = _mainCam.transform.position;
                Vector3 dir = _mainCam.transform.forward;
                int hitCount = Physics.SphereCastNonAlloc(origin, radius, dir, _wallHits, maxDist, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                float nearest = maxDist;
                for (int i = 0; i < hitCount; i++)
                {
                    Collider col = _wallHits[i].collider;
                    if (col == null) continue;
                    if (_playerRoot != null && col.transform.IsChildOf(_playerRoot)) continue;
                    if (_wallHits[i].distance < nearest) nearest = _wallHits[i].distance;
                }
                if (nearest < maxDist)
                {
                    targetFactor = Mathf.Clamp01(1f - (nearest / Mathf.Max(0.05f, maxDist)));
                }
            }
            float smoothTime = _feelConfig != null ? Mathf.Max(0.03f, _feelConfig.wallAvoidanceSmoothTime) : 0.08f;
            _wallAvoidFactor = Mathf.SmoothDamp(_wallAvoidFactor, targetFactor, ref _wallAvoidVel, smoothTime, Mathf.Infinity, Mathf.Max(0.0001f, deltaTime));
            return _wallAvoidFactor;
        }

        private void LateUpdate()
        {
            if (_armsRoot == null || !_armsRoot.gameObject.activeInHierarchy || _currentVisual == null) return;

            if (_offHandSocket != null)
            {
                ItemGripPose grip = (ItemGripPose)_currentGripPose;
                bool rightIsOffHand = ItemGripResolver.UsesLeftHandSocket(grip);
                if (rightIsOffHand && _fpRightUpperArm != null && _fpRightLowerArm != null && _fpRightHand != null)
                {
                    Vector3 pole = _fpRightUpperArm.position + _armsRoot.right * 0.62f - _armsRoot.up * 0.72f;
                    AnalyticalTwoBoneArmIk.Solve(_fpRightUpperArm, _fpRightLowerArm, _fpRightHand, _offHandSocket.position, _offHandSocket.rotation, pole, 0.55f, 0.12f);
                }
                else if (!rightIsOffHand && _fpLeftUpperArm != null && _fpLeftLowerArm != null && _fpLeftHand != null)
                {
                    Vector3 pole = _fpLeftUpperArm.position - _armsRoot.right * 0.45f - _armsRoot.up * 0.95f + _armsRoot.forward * 0.12f;
                    AnalyticalTwoBoneArmIk.Solve(_fpLeftUpperArm, _fpLeftLowerArm, _fpLeftHand, _offHandSocket.position, _offHandSocket.rotation, pole, 0.80f, 0f);
                }
            }

            float clearance = _feelConfig != null ? _feelConfig.fingerSurfaceClearance : 0.0015f;
            _rightFingerSolver.SolveLateUpdate(clearance);
            _leftFingerSolver.SolveLateUpdate(clearance);
        }

        private void ApplyGripPoseToAnimator()
        {
            if (_armsAnimator != null && _armsAnimator.isActiveAndEnabled && _armsAnimator.runtimeAnimatorController != null)
            {
                _armsAnimator.SetInteger(GripPoseHash, _currentGripPose);
            }
        }

        private void UpdateTorchLight(ItemDataSO item)
        {
            bool active = item != null && item.repelsShadowStalkers;
            if (_torchFlicker != null) _torchFlicker.SetActive(active);
            else if (_torchLight != null) _torchLight.enabled = active;
            if (_currentVisual != null)
            {
                foreach (ParticleSystem ps in _currentVisual.GetComponentsInChildren<ParticleSystem>(true))
                {
                    if (active && !ps.isPlaying) ps.Play();
                    else if (!active && ps.isPlaying) ps.Stop();
                }
            }
        }

        private static void ApplyTint(GameObject root, Color tint, MaterialPropertyBlock mpb)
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
