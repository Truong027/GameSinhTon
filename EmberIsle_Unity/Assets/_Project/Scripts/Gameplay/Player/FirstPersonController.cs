using UnityEngine;
using Unity.Cinemachine;
using EmberIsle.Core;

namespace EmberIsle.Gameplay
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class FirstPersonController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform _cameraPivot;
        [SerializeField] private GameFeelConfigSO _feelConfig;
        [SerializeField] private CinemachineImpulseSource _impulseSource;

        private static readonly RaycastHit[] SurfaceHits = new RaycastHit[4];
        private static readonly RaycastHit[] BoomHits = new RaycastHit[6];

        private CharacterController _cc;
        private PlayerInputReader _input;
        private ISfxService _sfx;
        private Camera _mainCamera;

        private float _pitch;
        private float _verticalVelocity;
        private float _coyoteTimer;
        private float _jumpBufferTimer;
        private float _moveBlend;
        private Vector3 _smoothedWishDir;
        private float _bobTimer;
        private float _footstepAccum;
        private float _landDipTimer = -1f;
        private float _currentBoomDist;
        private bool _wasGrounded = true;
        private bool _hadCameraOffset;
        private Vector3 _basePivotLocalPos;

        public bool ControlsLocked { get; set; }
        public bool IsSprinting { get; private set; }
        public bool IsInWater { get; private set; }
        public bool IsSwimming { get; private set; }
        public bool IsCameraUnderwater { get; private set; }
        public CameraViewMode CurrentViewMode { get; private set; } = CameraViewMode.FirstPerson;
        public float YawDegrees => transform.eulerAngles.y;
        public Vector3 HorizontalVelocity { get; private set; }

        public void SetYaw(float yawDeg)
        {
            Vector3 e = transform.eulerAngles;
            e.y = yawDeg;
            transform.eulerAngles = e;
        }

        public void Configure(Transform cameraPivot, GameFeelConfigSO feelConfig, CinemachineImpulseSource impulseSource)
        {
            _cameraPivot = cameraPivot;
            _feelConfig = feelConfig;
            _impulseSource = impulseSource;
            if (_cameraPivot != null)
            {
                _basePivotLocalPos = _cameraPivot.localPosition;
                _mainCamera = _cameraPivot.GetComponentInChildren<Camera>();
            }
        }

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            _input = GetComponent<PlayerInputReader>();
            _sfx = FindAnyObjectByType<AudioManager>();
            if (_cameraPivot != null)
            {
                _basePivotLocalPos = _cameraPivot.localPosition;
                _mainCamera = _cameraPivot.GetComponentInChildren<Camera>();
            }
        }

        public CameraViewMode CycleCameraViewMode()
        {
            CameraViewMode next = (CameraViewMode)(((int)CurrentViewMode + 1) % 3);
            SetCameraViewMode(next);
            return next;
        }

        public void SetCameraViewMode(CameraViewMode mode)
        {
            CurrentViewMode = mode;
            UpdateCameraBoomAndImpulse(Time.deltaTime, immediate: true);
        }

        public void TickMovement(float deltaTime, bool canSprint)
        {
            if (_cc == null || _input == null) return;
            deltaTime = Mathf.Min(deltaTime, 0.05f);

            if (ControlsLocked)
            {
                IsSprinting = false;
                HorizontalVelocity = Vector3.zero;
                _verticalVelocity += (_feelConfig != null ? _feelConfig.gravity : -22f) * deltaTime;
                if (_cc.isGrounded && _verticalVelocity < 0f) _verticalVelocity = -2f;
                _cc.Move(new Vector3(0f, _verticalVelocity, 0f) * deltaTime);
                UpdateCameraBoomAndImpulse(deltaTime, immediate: false);
                return;
            }

            float sensitivity = _feelConfig != null ? _feelConfig.lookSensitivity : 0.14f;
            Vector2 look = _input.LookDelta * sensitivity;
            transform.Rotate(Vector3.up * look.x);
            _pitch = Mathf.Clamp(_pitch - look.y, -82f, 82f);
            if (_cameraPivot != null)
            {
                _cameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
            }

            Vector2 moveInput = _input.Move;
            bool hasInput = moveInput.sqrMagnitude > 0.01f;

            float waterLevel = IslandTopology.WaterLevel;
            IsInWater = transform.position.y < waterLevel + 0.15f;
            IsSwimming = transform.position.y < waterLevel - 0.58f;
            IsCameraUnderwater = _cameraPivot != null && _cameraPivot.position.y < waterLevel - 0.04f;

            IsSprinting = hasInput && _input.SprintHeld && canSprint && moveInput.y > 0.1f;

            float accelDuration = _feelConfig != null ? Mathf.Max(0.02f, _feelConfig.accelDuration) : 0.14f;
            float decelDuration = _feelConfig != null ? Mathf.Max(0.02f, _feelConfig.decelDuration) : 0.11f;
            _moveBlend = hasInput
                ? Mathf.MoveTowards(_moveBlend, 1f, deltaTime / accelDuration)
                : Mathf.MoveTowards(_moveBlend, 0f, deltaTime / decelDuration);

            AnimationCurve curve = hasInput
                ? (_feelConfig != null ? _feelConfig.accelerationCurve : null)
                : (_feelConfig != null ? _feelConfig.decelerationCurve : null);
            float curveFactor = curve != null ? curve.Evaluate(_moveBlend) : _moveBlend;

            float targetSpeed = IsSprinting
                ? (_feelConfig != null ? _feelConfig.sprintSpeed : 9f)
                : (_feelConfig != null ? _feelConfig.walkSpeed : 5.6f);
            if (IsSwimming) targetSpeed *= 0.68f;
            else if (IsInWater) targetSpeed *= 0.85f;

            if (IsSwimming)
            {
                Transform aimBasis = _cameraPivot != null ? _cameraPivot : transform;
                Vector3 swimDir = (transform.right * moveInput.x + aimBasis.forward * moveInput.y);
                if (swimDir.sqrMagnitude > 1f) swimDir.Normalize();
                HorizontalVelocity = new Vector3(swimDir.x, 0f, swimDir.z) * (targetSpeed * curveFactor);

                float surfaceTargetY = waterLevel - 0.68f;
                float buoyancy = Mathf.Clamp((surfaceTargetY - transform.position.y) * 3.5f, -3.5f, 4.2f);
                float verticalSwim = swimDir.y * targetSpeed * curveFactor;
                if (_input.JumpHeld) verticalSwim = Mathf.Max(verticalSwim, 3.2f);
                _verticalVelocity = Mathf.Clamp(Mathf.Lerp(_verticalVelocity, buoyancy + verticalSwim, deltaTime * 5f), -12f, 6f);

                _cc.Move((HorizontalVelocity + new Vector3(0f, _verticalVelocity, 0f)) * deltaTime);
                UpdateHeadBobAndFootsteps(deltaTime, hasInput);
                UpdateCameraBoomAndImpulse(deltaTime, immediate: false);
                return;
            }

            Vector3 wishDir = (transform.right * moveInput.x + transform.forward * moveInput.y);
            if (wishDir.sqrMagnitude > 1f) wishDir.Normalize();
            float dirSmooth = _feelConfig != null ? Mathf.Max(0.02f, _feelConfig.directionSmoothTime) : 0.08f;
            _smoothedWishDir = hasInput
                ? Vector3.Lerp(_smoothedWishDir, wishDir, 1f - Mathf.Exp(-deltaTime / dirSmooth))
                : Vector3.Lerp(_smoothedWishDir, Vector3.zero, 1f - Mathf.Exp(-deltaTime / (dirSmooth * 1.3f)));
            HorizontalVelocity = _smoothedWishDir * (targetSpeed * curveFactor);

            // Coyote time & jump input buffering
            float coyoteWindow = _feelConfig != null ? _feelConfig.coyoteTime : 0.14f;
            float bufferWindow = _feelConfig != null ? _feelConfig.jumpBufferTime : 0.14f;

            float preImpactVy = _verticalVelocity;
            if (_cc.isGrounded)
            {
                if (!_wasGrounded && preImpactVy < -7.2f)
                {
                    _landDipTimer = 0f;
                    TriggerImpulse(_feelConfig != null ? _feelConfig.landImpulseStrength : 0.14f);
                    PlaySurfaceFootstep();
                }
                _coyoteTimer = coyoteWindow;
                if (_verticalVelocity < 0f) _verticalVelocity = -2.2f;
            }
            else
            {
                _coyoteTimer -= deltaTime;
            }
            _wasGrounded = _cc.isGrounded;

            if (_input.JumpPressed)
            {
                _jumpBufferTimer = bufferWindow;
            }
            else
            {
                _jumpBufferTimer -= deltaTime;
            }

            float gravity = _feelConfig != null ? _feelConfig.gravity : -22f;
            if (_jumpBufferTimer > 0f && _coyoteTimer > 0f)
            {
                float jumpHeight = _feelConfig != null ? _feelConfig.jumpHeight : 1.45f;
                _verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
                _jumpBufferTimer = 0f;
                _coyoteTimer = 0f;
            }

            _verticalVelocity = Mathf.Clamp(_verticalVelocity + gravity * deltaTime, -28f, 14f);
            Vector3 motion = HorizontalVelocity + new Vector3(0f, _verticalVelocity, 0f);
            _cc.Move(motion * deltaTime);

            UpdateHeadBobAndFootsteps(deltaTime, hasInput);
            UpdateCameraBoomAndImpulse(deltaTime, immediate: false);
        }

        public void TriggerImpulse(float strength)
        {
            if (_impulseSource != null && strength > 0f)
            {
                _impulseSource.GenerateImpulse(strength);
            }
        }

        public void TeleportTo(Vector3 position)
        {
            float approxTerrainY = IslandTopology.SampleHeight(position.x, position.z);
            float probeTopY = Mathf.Max(position.y + 2.2f, approxTerrainY + 2.2f);
            RaycastHit[] hits = Physics.RaycastAll(new Vector3(position.x, probeTopY, position.z), Vector3.down, 16f, ~0, QueryTriggerInteraction.Ignore);
            float bestGroundY = float.NegativeInfinity;
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].collider == null || hits[i].collider == _cc || hits[i].collider.transform.IsChildOf(transform)) continue;
                if (hits[i].point.y > bestGroundY) bestGroundY = hits[i].point.y;
            }
            if (bestGroundY > float.NegativeInfinity && position.y < bestGroundY + 0.06f)
            {
                position.y = bestGroundY + 0.06f;
            }

            bool wasEnabled = _cc.enabled;
            _cc.enabled = false;
            transform.position = position;
            _verticalVelocity = 0f;
            _cc.enabled = wasEnabled;
            UpdateCameraBoomAndImpulse(0.02f, immediate: true);
        }

        private void UpdateHeadBobAndFootsteps(float deltaTime, bool hasInput)
        {
            if (_cameraPivot == null) return;

            float landDipY = 0f;
            if (_landDipTimer >= 0f)
            {
                _landDipTimer += deltaTime * 3.8f;
                if (_landDipTimer >= 1f)
                {
                    _landDipTimer = -1f;
                }
                else if (_feelConfig != null && _feelConfig.jumpLandDipCurve != null)
                {
                    landDipY = _feelConfig.jumpLandDipCurve.Evaluate(_landDipTimer);
                }
            }

            if ((_cc.isGrounded || IsSwimming) && hasInput)
            {
                float freq = (_feelConfig != null ? _feelConfig.headBobFrequency : 9.5f) * (IsSprinting ? 1.35f : 1f) * (IsSwimming ? 0.55f : 1f);
                float amp = (_feelConfig != null ? _feelConfig.headBobAmplitude : 0.042f) * (IsSwimming ? 0.65f : 1f)
                          * (CurrentViewMode == CameraViewMode.FirstPerson ? 1f : 0.35f);
                _bobTimer += deltaTime * freq;
                _cameraPivot.localPosition = _basePivotLocalPos + new Vector3(
                    Mathf.Cos(_bobTimer * 0.5f) * amp * 0.6f,
                    Mathf.Sin(_bobTimer) * amp + landDipY,
                    0f);

                _footstepAccum += deltaTime * (IsSwimming ? 1.3f : (IsSprinting ? 2.8f : 1.85f));
                if (_footstepAccum >= 1f)
                {
                    _footstepAccum = 0f;
                    PlaySurfaceFootstep();
                }
            }
            else
            {
                Vector3 targetPos = _basePivotLocalPos + new Vector3(0f, landDipY, 0f);
                _cameraPivot.localPosition = Vector3.Lerp(_cameraPivot.localPosition, targetPos, 1f - Mathf.Exp(-12f * deltaTime));
            }

            if (_mainCamera != null)
            {
                float baseFov = _feelConfig != null && _feelConfig.baseFov > 30f ? _feelConfig.baseFov : 72f;
                float boost = IsSprinting ? (_feelConfig != null ? _feelConfig.sprintFovBoost : 6f) : 0f;
                _mainCamera.fieldOfView = Mathf.Lerp(_mainCamera.fieldOfView, baseFov + boost, 1f - Mathf.Exp(-8f * deltaTime));
            }
        }

        private void UpdateCameraBoomAndImpulse(float deltaTime, bool immediate)
        {
            if (_mainCamera == null || _cameraPivot == null) return;

            float targetDist = CurrentViewMode == CameraViewMode.FirstPerson
                ? 0f
                : (_feelConfig != null ? _feelConfig.thirdPersonDistance : 3.4f);

            if (targetDist > 0.01f)
            {
                Vector3 dir = CurrentViewMode == CameraViewMode.ThirdPersonBack ? -_cameraPivot.forward : _cameraPivot.forward;
                float heightBoost = _feelConfig != null ? _feelConfig.thirdPersonHeightOffset : 0.28f;
                Vector3 origin = _cameraPivot.position + Vector3.up * heightBoost;

                int hitCount = Physics.SphereCastNonAlloc(origin, 0.22f, dir, BoomHits, targetDist, ~0, QueryTriggerInteraction.Ignore);
                float clippedDist = targetDist;
                for (int i = 0; i < hitCount; i++)
                {
                    Collider col = BoomHits[i].collider;
                    if (col == null || col == _cc || col.transform.IsChildOf(transform)) continue;
                    if (BoomHits[i].distance < clippedDist)
                    {
                        clippedDist = Mathf.Max(0.55f, BoomHits[i].distance - 0.14f);
                    }
                }
                targetDist = clippedDist;
            }

            _currentBoomDist = immediate
                ? targetDist
                : Mathf.Lerp(_currentBoomDist, targetDist, 1f - Mathf.Exp(-14f * deltaTime));

            Vector3 localPos = Vector3.zero;
            Quaternion localRot = Quaternion.identity;
            if (CurrentViewMode == CameraViewMode.ThirdPersonBack && _currentBoomDist > 0.01f)
            {
                float hOff = _feelConfig != null ? _feelConfig.thirdPersonHeightOffset : 0.28f;
                localPos = new Vector3(0.28f, hOff, -_currentBoomDist);
                localRot = Quaternion.Euler(7f, 0f, 0f);
            }
            else if (CurrentViewMode == CameraViewMode.ThirdPersonFront && _currentBoomDist > 0.01f)
            {
                float hOff = _feelConfig != null ? _feelConfig.thirdPersonHeightOffset : 0.28f;
                localPos = new Vector3(0f, hOff, _currentBoomDist);
                localRot = Quaternion.Euler(7f, 180f, 0f);
            }

            // Read native Unity.Cinemachine 6.6.0 impulse signals directly for zero-latency camera shake
            bool hasImpulse = CinemachineImpulseManager.Instance.GetImpulseAt(_mainCamera.transform.position, false, ~0, out Vector3 impPos, out Quaternion impRot);
            if (hasImpulse)
            {
                localPos += _cameraPivot.InverseTransformVector(impPos);
                localRot *= impRot;
            }

            bool isIdleFirstPerson = CurrentViewMode == CameraViewMode.FirstPerson && _currentBoomDist <= 0.01f && !hasImpulse;
            if (!isIdleFirstPerson || immediate || _hadCameraOffset)
            {
                _mainCamera.transform.localPosition = localPos;
                _mainCamera.transform.localRotation = localRot;
            }
            _hadCameraOffset = !isIdleFirstPerson;
        }

        private void PlaySurfaceFootstep()
        {
            if (_sfx == null) return;
            if (IsInWater)
            {
                _sfx.PlaySfx(SfxKind.FootstepWater, transform.position, 0.36f);
                return;
            }

            GroundSurfaceKind surface = DetectGroundSurface();
            SfxKind kind = surface switch
            {
                GroundSurfaceKind.Sand => SfxKind.FootstepSand,
                GroundSurfaceKind.Dirt => SfxKind.FootstepDirt,
                GroundSurfaceKind.Grass => SfxKind.FootstepGrass,
                GroundSurfaceKind.Rock => SfxKind.FootstepRock,
                GroundSurfaceKind.Wood => SfxKind.FootstepWood,
                GroundSurfaceKind.Water => SfxKind.FootstepWater,
                _ => SfxKind.Footstep
            };
            _sfx.PlaySfx(kind, transform.position, IsSprinting ? 0.30f : 0.22f);
        }

        private GroundSurfaceKind DetectGroundSurface()
        {
            Vector3 probe = transform.position + Vector3.up * 0.4f;
            int hits = Physics.RaycastNonAlloc(probe, Vector3.down, SurfaceHits, 1.6f, ~0, QueryTriggerInteraction.Ignore);
            float closestDist = float.MaxValue;
            RaycastHit bestHit = default;
            bool found = false;

            for (int i = 0; i < hits; i++)
            {
                Collider col = SurfaceHits[i].collider;
                if (col == null || col == _cc || col.transform.IsChildOf(transform)) continue;
                if (SurfaceHits[i].distance < closestDist)
                {
                    closestDist = SurfaceHits[i].distance;
                    bestHit = SurfaceHits[i];
                    found = true;
                }
            }

            if (found)
            {
                if (bestHit.collider.GetComponentInParent<PlacedBuildPieceMarker>() != null)
                {
                    return GroundSurfaceKind.Wood;
                }
                return IslandTopology.SampleSurfaceKind(bestHit.point, bestHit.normal);
            }

            return IslandTopology.SampleSurfaceKind(transform.position, Vector3.up);
        }
    }
}
