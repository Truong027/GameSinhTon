using UnityEngine;
using Unity.Cinemachine;
using EmberIsle.Core;

namespace EmberIsle.Gameplay
{
    [RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
    public sealed class FirstPersonController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform _cameraPivot;
        [SerializeField] private GameFeelConfigSO _feelConfig;
        [SerializeField] private CinemachineImpulseSource _impulseSource;

        private static readonly RaycastHit[] SurfaceHits = new RaycastHit[4];
        private static readonly RaycastHit[] BoomHits = new RaycastHit[6];
        private static readonly RaycastHit[] GroundHits = new RaycastHit[8];
        private static readonly RaycastHit[] StepHits = new RaycastHit[6];
        private static readonly Collider[] ClearanceHits = new Collider[8];

        private const float StandingHeight = 1.85f;
        private const float CrouchingHeight = 1.25f;
        private const float MaxStepHeight = 0.38f;
        private const float SlopeMinNormalY = 0.57f; // ~55 deg max walkable slope

        private Rigidbody _rb;
        private CapsuleCollider _capsule;
        private PlayerInputReader _input;
        private ISfxService _sfx;
        private Camera _mainCamera;
        private WorldChunkManager _chunkManager;

        private float _yawDeg;
        private float _pitch;
        private float _verticalVelocity;
        private float _preImpactVy;
        private float _coyoteTimer;
        private float _jumpBufferTimer;
        private float _groundedGraceTimer;
        private float _postJumpIgnoreGroundTimer;
        private float _moveBlend;
        private Vector3 _smoothedWishDir;
        private Vector3 _groundNormal = Vector3.up;
        private float _bobTimer;
        private float _footstepAccum;
        private float _landDipTimer = -1f;
        private float _currentBoomDist;
        private float _crouchOffset;
        private bool _wasGrounded = true;
        private bool _hadCameraOffset;
        private bool _justJumped;
        private Vector3 _basePivotLocalPos;

        // Cached Update() input consumed cleanly in FixedUpdate()
        private Vector2 _cachedMoveInput;
        private bool _cachedSprintHeld;
        private bool _cachedCrouchHeld;
        private bool _cachedJumpHeld;
        private bool _cachedSitTogglePressed;
        private bool _cachedCanSprint = true;

        // Optional synthetic input override for automated PlayMode physics tests
        private bool _useSyntheticInput;
        private Vector2 _synMove;
        private bool _synSprint;
        private bool _synCrouch;
        private bool _synJumpHeld;
        private bool _synJumpPending;
        private bool _synSitTogglePending;

        public bool ControlsLocked { get; set; }
        public float ExternalSpeedMultiplier { get; set; } = 1f;
        public BoatController BoardedBoat { get; private set; }
        public bool IsOnBoat => BoardedBoat != null;
        public bool IsSprinting { get; private set; }
        public bool IsCrouching { get; private set; }
        public bool IsSitting { get; private set; }
        public bool IsInWater { get; private set; }
        public bool IsSwimming { get; private set; }
        public bool IsCameraUnderwater { get; private set; }
        public CameraViewMode CurrentViewMode { get; private set; } = CameraViewMode.FirstPerson;
        public float YawDegrees => _yawDeg;
        public Vector3 HorizontalVelocity { get; private set; }
        public bool RawIsGrounded { get; private set; } = true;
        public bool IsGrounded { get; private set; } = true;
        public float VerticalVelocity => _verticalVelocity;
        public Rigidbody Body => _rb;

        public bool ConsumeJustJumped()
        {
            bool v = _justJumped;
            _justJumped = false;
            return v;
        }

        public void SetBoardedBoat(BoatController boat)
        {
            BoardedBoat = boat;
            bool onBoat = boat != null;
            if (_rb != null)
            {
                _rb.isKinematic = onBoat;
                _rb.interpolation = onBoat ? RigidbodyInterpolation.None : RigidbodyInterpolation.Interpolate;
                if (!onBoat)
                {
                    _rb.linearVelocity = Vector3.zero;
                }
            }
            IsSitting = false;
            IsCrouching = false;
            IsSprinting = false;
            IsInWater = false;
            IsSwimming = false;
            IsGrounded = onBoat || IsGrounded;
            HorizontalVelocity = Vector3.zero;
            _verticalVelocity = 0f;
            if (!onBoat)
            {
                _coyoteTimer = 0.12f;
            }
        }

        public void SetSitting(bool sitting)
        {
            if (sitting)
            {
                if (!IsGrounded || IsSwimming) return;
                IsSitting = true;
                IsCrouching = false;
                IsSprinting = false;
            }
            else
            {
                IsSitting = false;
            }
        }

        public void SetSyntheticInput(Vector2 move, bool sprint, bool jumpPressed, bool crouch = false, bool jumpHeld = false, bool sitToggle = false)
        {
            _useSyntheticInput = true;
            _synMove = Vector2.ClampMagnitude(move, 1f);
            _synSprint = sprint;
            _synCrouch = crouch;
            _synJumpHeld = jumpHeld;
            if (jumpPressed) _synJumpPending = true;
            if (sitToggle) _synSitTogglePending = true;
        }

        public void ClearSyntheticInput()
        {
            _useSyntheticInput = false;
            _synMove = Vector2.zero;
            _synSprint = false;
            _synCrouch = false;
            _synJumpHeld = false;
            _synJumpPending = false;
            _synSitTogglePending = false;
        }

        public void SetYaw(float yawDeg)
        {
            _yawDeg = yawDeg;
            Quaternion q = Quaternion.Euler(0f, _yawDeg, 0f);
            transform.rotation = q;
            if (_rb != null) _rb.rotation = q;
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
            _rb = GetComponent<Rigidbody>();
            _capsule = GetComponent<CapsuleCollider>();
            _input = GetComponent<PlayerInputReader>();
            _sfx = FindAnyObjectByType<AudioManager>();
            _chunkManager = FindAnyObjectByType<WorldChunkManager>();
            _yawDeg = transform.eulerAngles.y;

            if (_rb != null)
            {
                _rb.useGravity = false;
                _rb.interpolation = RigidbodyInterpolation.Interpolate;
                _rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
                _rb.constraints = RigidbodyConstraints.FreezeRotation;
                _rb.linearDamping = 0f;
                _rb.angularDamping = 0.05f;
            }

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
            if (_rb == null || _capsule == null) return;
            deltaTime = Mathf.Min(deltaTime, 0.05f);

            _cachedCanSprint = canSprint;

            if (ControlsLocked)
            {
                _cachedMoveInput = Vector2.zero;
                _cachedSprintHeld = false;
                _cachedCrouchHeld = false;
                _cachedJumpHeld = false;
                _cachedSitTogglePressed = false;
                IsSprinting = false;
                return;
            }

            if (_useSyntheticInput)
            {
                _cachedMoveInput = _synMove;
                _cachedSprintHeld = _synSprint;
                _cachedCrouchHeld = _synCrouch;
                _cachedJumpHeld = _synJumpHeld;
                if (_synJumpPending)
                {
                    float bufferWindow = _feelConfig != null ? _feelConfig.jumpBufferTime : 0.12f;
                    _jumpBufferTimer = bufferWindow;
                    _synJumpPending = false;
                }
                if (_synSitTogglePending)
                {
                    _cachedSitTogglePressed = true;
                    _synSitTogglePending = false;
                }
            }
            else if (_input != null)
            {
                float sensitivity = _feelConfig != null ? _feelConfig.lookSensitivity : 0.14f;
                Vector2 look = _input.LookDelta * sensitivity;
                _yawDeg += look.x;
                _pitch = Mathf.Clamp(_pitch - look.y, -82f, 82f);
                transform.rotation = Quaternion.Euler(0f, _yawDeg, 0f);
                if (_cameraPivot != null)
                {
                    _cameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
                }

                _cachedMoveInput = _input.Move;
                _cachedSprintHeld = _input.SprintHeld;
                _cachedCrouchHeld = _input.CrouchHeld;
                _cachedJumpHeld = _input.JumpHeld;
                _cachedSitTogglePressed |= _input.SitTogglePressed;

                if (_input.JumpPressed)
                {
                    float bufferWindow = _feelConfig != null ? _feelConfig.jumpBufferTime : 0.12f;
                    _jumpBufferTimer = bufferWindow;
                }
            }

            bool hasInput = _cachedMoveInput.sqrMagnitude > 0.01f;
            if (IsOnBoat)
            {
                IsSprinting = false;
                IsCrouching = false;
                IsSitting = false;
                IsGrounded = true;
                IsInWater = false;
                IsSwimming = false;
                HorizontalVelocity = Vector3.zero;
                return;
            }
            UpdateHeadBobAndFootsteps(deltaTime, hasInput);
        }

        private void FixedUpdate()
        {
            if (_rb == null || _capsule == null) return;
            if (IsOnBoat)
            {
                IsGrounded = true;
                IsSitting = false;
                return;
            }
            float fdt = Time.fixedDeltaTime;

            // Keep physics body yaw aligned with Update() look direction without fighting interpolation
            _rb.MoveRotation(Quaternion.Euler(0f, _yawDeg, 0f));

            float waterLevel = IslandTopology.WaterLevel;
            Vector3 rbPos = _rb.position;
            if (rbPos.y < -145f)
            {
                rbPos.y = -124f;
                _rb.position = rbPos;
                transform.position = rbPos;
                _verticalVelocity = 0f;
            }
            bool submergedBody = _chunkManager != null
                ? _chunkManager.IsSubmergedAtLocal(rbPos + Vector3.up * 0.6f)
                : (rbPos.y < waterLevel - 0.58f);
            bool submergedFeet = _chunkManager != null
                ? _chunkManager.IsSubmergedAtLocal(rbPos + Vector3.up * 0.05f)
                : (rbPos.y < waterLevel + 0.15f);
            IsInWater = submergedFeet;
            IsSwimming = submergedBody;
            IsCameraUnderwater = _cameraPivot != null && (_chunkManager != null
                ? _chunkManager.IsSubmergedAtLocal(_cameraPivot.position)
                : (_cameraPivot.position.y < waterLevel - 0.04f));

            float gravity = _feelConfig != null ? _feelConfig.gravity : -22f;
            float coyoteWindow = _feelConfig != null ? _feelConfig.coyoteTime : 0.12f;
            float groundedGrace = _feelConfig != null ? Mathf.Max(0.11f, _feelConfig.groundedGraceTime) : 0.11f;

            if (_postJumpIgnoreGroundTimer > 0f)
            {
                _postJumpIgnoreGroundTimer = Mathf.Max(0f, _postJumpIgnoreGroundTimer - fdt);
            }
            if (_jumpBufferTimer > 0f)
            {
                _jumpBufferTimer = Mathf.Max(0f, _jumpBufferTimer - fdt);
            }

            bool hitGround = (_postJumpIgnoreGroundTimer <= 0f) && !IsSwimming && CheckGrounded(rbPos, out _groundNormal);
            RawIsGrounded = hitGround;

            if (ControlsLocked)
            {
                IsSprinting = false;
                HorizontalVelocity = Vector3.zero;
                if (hitGround)
                {
                    _verticalVelocity = 0f;
                    _rb.linearVelocity = Vector3.zero;
                    _groundedGraceTimer = groundedGrace;
                    _coyoteTimer = coyoteWindow;
                    IsGrounded = true;
                }
                else
                {
                    _groundedGraceTimer = Mathf.Max(0f, _groundedGraceTimer - fdt);
                    IsGrounded = _groundedGraceTimer > 0f;
                    _verticalVelocity = Mathf.Clamp(_rb.linearVelocity.y + gravity * fdt, -28f, 14f);
                    _rb.linearVelocity = new Vector3(0f, _verticalVelocity, 0f);
                }
                _wasGrounded = hitGround;
                return;
            }

            if (hitGround)
            {
                if (!_wasGrounded && _preImpactVy < -7.2f)
                {
                    _landDipTimer = 0f;
                    TriggerImpulse(_feelConfig != null ? _feelConfig.landImpulseStrength : 0.14f);
                    PlaySurfaceFootstep();
                }
                _groundedGraceTimer = groundedGrace;
                _coyoteTimer = coyoteWindow;
                IsGrounded = true;
            }
            else
            {
                _groundedGraceTimer = Mathf.Max(0f, _groundedGraceTimer - fdt);
                _coyoteTimer = Mathf.Max(0f, _coyoteTimer - fdt);
                IsGrounded = _groundedGraceTimer > 0f;
            }
            _wasGrounded = hitGround;

            Vector2 moveInput = _cachedMoveInput;
            bool hasInput = moveInput.sqrMagnitude > 0.01f;

            if (_cachedSitTogglePressed)
            {
                _cachedSitTogglePressed = false;
                if (IsSitting)
                {
                    IsSitting = false;
                }
                else if (hitGround && !IsSwimming)
                {
                    IsSitting = true;
                    IsCrouching = false;
                }
            }

            if (IsSitting && (hasInput || _jumpBufferTimer > 0f || _cachedCrouchHeld || IsSwimming || !hitGround))
            {
                IsSitting = false;
            }

            bool wantsCrouch = !IsSwimming && !IsSitting && _cachedCrouchHeld;
            if (!wantsCrouch && IsCrouching && !CanStandUp(rbPos))
            {
                wantsCrouch = true;
            }
            IsCrouching = wantsCrouch;
            IsSprinting = !IsCrouching && !IsSitting && hasInput && _cachedSprintHeld && _cachedCanSprint && moveInput.y > 0.1f;

            float targetHeight = (IsCrouching || IsSitting) ? CrouchingHeight : StandingHeight;
            float crouchLerp = 1f - Mathf.Exp(-12f * fdt);
            _capsule.height = Mathf.Lerp(_capsule.height, targetHeight, crouchLerp);
            Vector3 capCenter = _capsule.center;
            capCenter.y = _capsule.height * 0.5f;
            _capsule.center = capCenter;
            float targetOffsetY = IsSitting ? -0.64f : (IsCrouching ? -0.48f : 0f);
            _crouchOffset = Mathf.Lerp(_crouchOffset, targetOffsetY, crouchLerp);

            float accelDuration = _feelConfig != null ? Mathf.Max(0.02f, _feelConfig.accelDuration) : 0.12f;
            float decelDuration = _feelConfig != null ? Mathf.Max(0.02f, _feelConfig.decelDuration) : 0.10f;
            _moveBlend = hasInput
                ? Mathf.MoveTowards(_moveBlend, 1f, fdt / accelDuration)
                : Mathf.MoveTowards(_moveBlend, 0f, fdt / decelDuration);

            AnimationCurve curve = hasInput
                ? (_feelConfig != null ? _feelConfig.accelerationCurve : null)
                : (_feelConfig != null ? _feelConfig.decelerationCurve : null);
            float curveFactor = curve != null && curve.length >= 2 ? curve.Evaluate(_moveBlend) : _moveBlend;

            float targetSpeed = IsSprinting
                ? (_feelConfig != null ? _feelConfig.sprintSpeed : 9.0f)
                : (_feelConfig != null ? _feelConfig.walkSpeed : 5.6f);
            targetSpeed *= Mathf.Clamp(ExternalSpeedMultiplier, 0.5f, 1.45f);
            if (IsCrouching) targetSpeed *= (_feelConfig != null ? _feelConfig.crouchSpeedMultiplier : 0.55f);
            if (IsSwimming) targetSpeed *= 0.68f;
            else if (IsInWater) targetSpeed *= 0.85f;

            if (IsSwimming)
            {
                Transform aimBasis = _cameraPivot != null ? _cameraPivot : transform;
                Vector3 swimDir = (transform.right * moveInput.x + aimBasis.forward * moveInput.y);
                if (swimDir.sqrMagnitude > 1f) swimDir.Normalize();
                Vector3 horizSwim = new Vector3(swimDir.x, 0f, swimDir.z) * (targetSpeed * curveFactor);

                float surfaceTargetY = waterLevel - 0.68f;
                float buoyancy = Mathf.Clamp((surfaceTargetY - rbPos.y) * 3.5f, -3.5f, 4.2f);
                float verticalSwim = swimDir.y * targetSpeed * curveFactor;
                if (_cachedJumpHeld) verticalSwim = Mathf.Max(verticalSwim, 3.2f);
                _verticalVelocity = Mathf.Clamp(Mathf.Lerp(_verticalVelocity, buoyancy + verticalSwim, fdt * 5f), -12f, 6f);
                _preImpactVy = _verticalVelocity;

                HorizontalVelocity = horizSwim;
                _rb.linearVelocity = new Vector3(horizSwim.x, _verticalVelocity, horizSwim.z);
                return;
            }

            Vector3 wishDir = (transform.right * moveInput.x + transform.forward * moveInput.y);
            if (wishDir.sqrMagnitude > 1f) wishDir.Normalize();
            float dirSmooth = _feelConfig != null ? Mathf.Max(0.02f, _feelConfig.directionSmoothTime) : 0.07f;
            float smoothRate = hitGround ? dirSmooth : dirSmooth * 1.85f;
            _smoothedWishDir = hasInput
                ? Vector3.Lerp(_smoothedWishDir, wishDir, 1f - Mathf.Exp(-fdt / smoothRate))
                : Vector3.Lerp(_smoothedWishDir, Vector3.zero, 1f - Mathf.Exp(-fdt / (smoothRate * 1.25f)));

            Vector3 desiredHoriz = _smoothedWishDir * (targetSpeed * curveFactor);
            _preImpactVy = _rb.linearVelocity.y;

            // Jump Execution (Coyote Time + Input Buffer)
            if (_jumpBufferTimer > 0f && _coyoteTimer > 0f)
            {
                float jumpHeight = _feelConfig != null ? _feelConfig.jumpHeight : 1.45f;
                _verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
                _jumpBufferTimer = 0f;
                _coyoteTimer = 0f;
                _groundedGraceTimer = 0f;
                _postJumpIgnoreGroundTimer = 0.12f;
                RawIsGrounded = false;
                IsGrounded = false;
                _wasGrounded = false;
                _justJumped = true;

                HorizontalVelocity = desiredHoriz;
                _rb.linearVelocity = new Vector3(desiredHoriz.x, _verticalVelocity, desiredHoriz.z);
                return;
            }

            Vector3 finalVel;
            if (hitGround)
            {
                if (desiredHoriz.sqrMagnitude < 0.0004f)
                {
                    // Prevent passive downhill sliding on slopes when idle
                    finalVel = Vector3.zero;
                    _verticalVelocity = 0f;
                }
                else
                {
                    Vector3 slopeDir = Vector3.ProjectOnPlane(desiredHoriz, _groundNormal);
                    if (slopeDir.sqrMagnitude > 0.0001f)
                    {
                        slopeDir.Normalize();
                        finalVel = slopeDir * desiredHoriz.magnitude;
                    }
                    else
                    {
                        finalVel = desiredHoriz;
                    }

                    // Prevent crest micro-hop at sprint speed while maintaining smooth uphill climb and firm downhill adhesion
                    float stickDown = slopeDir.y > 0.05f ? 1.5f : 4.2f;
                    finalVel.y -= stickDown;

                    // Subtle low-step assist (<= 0.38m) for built floors/foundations
                    if (TryStepUp(rbPos, desiredHoriz.normalized, fdt))
                    {
                        finalVel.y = Mathf.Max(finalVel.y, 2.2f);
                    }
                    _verticalVelocity = finalVel.y;
                }
            }
            else
            {
                float curVy = _rb.linearVelocity.y;
                if (curVy < -28f) curVy = -28f;
                _verticalVelocity = Mathf.Clamp(curVy + gravity * fdt, -28f, 14f);
                finalVel = new Vector3(desiredHoriz.x, _verticalVelocity, desiredHoriz.z);
            }

            _rb.linearVelocity = finalVel;
            HorizontalVelocity = new Vector3(finalVel.x, 0f, finalVel.z);
        }

        private void LateUpdate()
        {
            if (!_useSyntheticInput)
            {
                transform.rotation = Quaternion.Euler(0f, _yawDeg, 0f);
            }
            UpdateCameraBoomAndImpulse(Time.deltaTime, immediate: false);
        }

        private bool CheckGrounded(Vector3 pos, out Vector3 bestNormal)
        {
            bestNormal = Vector3.up;
            float r = _capsule.radius * 0.78f;
            float startOffset = 0.90f;
            float extraReach = _wasGrounded ? 0.28f : 0.14f;
            float castDist = (startOffset - r) + extraReach;
            Vector3 origin = pos + Vector3.up * startOffset;

            int count = Physics.SphereCastNonAlloc(origin, r, Vector3.down, GroundHits, castDist, ~0, QueryTriggerInteraction.Ignore);
            float closest = float.MaxValue;
            bool found = false;

            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = GroundHits[i];
                if (hit.collider == null || hit.collider == _capsule || hit.collider.transform.IsChildOf(transform)) continue;
                if (hit.normal.y < SlopeMinNormalY) continue;
                if (hit.point.y > pos.y + 0.35f) continue;
                if (hit.distance < closest)
                {
                    closest = hit.distance;
                    bestNormal = hit.normal;
                    found = true;
                }
            }

            if (found) return true;

            // Fallback center raycast for narrow terrain creases
            int rayCount = Physics.RaycastNonAlloc(origin, Vector3.down, GroundHits, startOffset + extraReach, ~0, QueryTriggerInteraction.Ignore);
            closest = float.MaxValue;
            for (int i = 0; i < rayCount; i++)
            {
                RaycastHit hit = GroundHits[i];
                if (hit.collider == null || hit.collider == _capsule || hit.collider.transform.IsChildOf(transform)) continue;
                if (hit.normal.y < SlopeMinNormalY) continue;
                if (hit.point.y > pos.y + 0.35f) continue;
                if (hit.distance < closest)
                {
                    closest = hit.distance;
                    bestNormal = hit.normal;
                    found = true;
                }
            }

            return found;
        }

        private bool TryStepUp(Vector3 pos, Vector3 moveDir, float fdt)
        {
            float probeDist = _capsule.radius + Mathf.Max(0.10f, 5.0f * fdt);
            Vector3 lowOrigin = pos + Vector3.up * 0.10f;
            int lowHits = Physics.RaycastNonAlloc(lowOrigin, moveDir, StepHits, probeDist, ~0, QueryTriggerInteraction.Ignore);
            bool hitLow = false;
            for (int i = 0; i < lowHits; i++)
            {
                Collider col = StepHits[i].collider;
                if (col == null || col == _capsule || col.transform.IsChildOf(transform)) continue;
                if (StepHits[i].normal.y < 0.35f)
                {
                    hitLow = true;
                    break;
                }
            }
            if (!hitLow) return false;

            Vector3 highOrigin = pos + Vector3.up * (MaxStepHeight + 0.08f);
            int highHits = Physics.RaycastNonAlloc(highOrigin, moveDir, StepHits, probeDist + 0.08f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < highHits; i++)
            {
                Collider col = StepHits[i].collider;
                if (col == null || col == _capsule || col.transform.IsChildOf(transform)) continue;
                return false;
            }
            return true;
        }

        private bool CanStandUp(Vector3 pos)
        {
            float r = _capsule.radius * 0.85f;
            Vector3 p0 = pos + Vector3.up * (CrouchingHeight - r);
            Vector3 p1 = pos + Vector3.up * (StandingHeight - r);
            int count = Physics.OverlapCapsuleNonAlloc(p0, p1, r, ClearanceHits, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider col = ClearanceHits[i];
                if (col == null || col == _capsule || col.transform.IsChildOf(transform)) continue;
                return false;
            }
            return true;
        }

        public void TriggerImpulse(float strength)
        {
            if (_impulseSource != null && strength > 0f)
            {
                _impulseSource.GenerateImpulse(strength);
            }
        }

        private static readonly RaycastHit[] GroundProbeHits = new RaycastHit[16];

        public void TeleportTo(Vector3 position)
        {
            if (_chunkManager == null) _chunkManager = FindAnyObjectByType<WorldChunkManager>();
            float approxTerrainY;
            if (_chunkManager != null)
            {
                _chunkManager.EnsureChunksReadyAround(ref position, detailedRadius: 2, includeUnderground: position.y < -2f);
                approxTerrainY = _chunkManager.SampleSurfaceHeightAtLocal(position);
            }
            else
            {
                approxTerrainY = IslandTopology.SampleHeight(position.x, position.z);
            }

            bool isUndergroundTarget = position.y < approxTerrainY - 3.5f;
            float probeTopY = isUndergroundTarget ? (position.y + 1.5f) : Mathf.Max(position.y + 2.2f, approxTerrainY + 2.2f);
            float probeDist = isUndergroundTarget ? 4.5f : 16f;
            int hitCount = Physics.RaycastNonAlloc(new Vector3(position.x, probeTopY, position.z), Vector3.down, GroundProbeHits, probeDist, ~0, QueryTriggerInteraction.Ignore);
            float bestGroundY = float.NegativeInfinity;
            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit h = GroundProbeHits[i];
                if (h.collider == null || h.collider == _capsule || h.collider.transform.IsChildOf(transform)) continue;
                if (h.point.y > bestGroundY) bestGroundY = h.point.y;
            }
            if (bestGroundY > float.NegativeInfinity && position.y < bestGroundY + 0.06f)
            {
                position.y = bestGroundY + 0.06f;
            }

            if (_rb != null)
            {
                _rb.linearVelocity = Vector3.zero;
                _rb.angularVelocity = Vector3.zero;
                _rb.position = position;
            }
            transform.position = position;
            HorizontalVelocity = Vector3.zero;
            _verticalVelocity = 0f;
            _preImpactVy = 0f;
            _postJumpIgnoreGroundTimer = 0f;
            _groundedGraceTimer = _feelConfig != null ? _feelConfig.groundedGraceTime : 0.08f;

            float waterLevel = IslandTopology.WaterLevel;
            IsInWater = _chunkManager != null ? _chunkManager.IsSubmergedAtLocal(position + Vector3.up * 0.05f) : (position.y < waterLevel + 0.15f);
            IsSwimming = _chunkManager != null ? _chunkManager.IsSubmergedAtLocal(position + Vector3.up * 0.6f) : (position.y < waterLevel - 0.58f);
            IsCameraUnderwater = _cameraPivot != null && (_chunkManager != null ? _chunkManager.IsSubmergedAtLocal(_cameraPivot.position) : (_cameraPivot.position.y < waterLevel - 0.04f));
            IsGrounded = !IsSwimming;
            RawIsGrounded = !IsSwimming;

            Physics.SyncTransforms();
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

            if ((IsGrounded || IsSwimming) && hasInput)
            {
                float freq = (_feelConfig != null ? _feelConfig.headBobFrequency : 9.5f) * (IsSprinting ? 1.35f : 1f) * (IsSwimming ? 0.55f : 1f);
                float amp = (_feelConfig != null ? _feelConfig.headBobAmplitude : 0.042f) * (IsSwimming ? 0.65f : 1f)
                          * (CurrentViewMode == CameraViewMode.FirstPerson ? 1f : 0.35f);
                _bobTimer += deltaTime * freq;
                _cameraPivot.localPosition = _basePivotLocalPos + new Vector3(
                    Mathf.Cos(_bobTimer * 0.5f) * amp * 0.6f,
                    Mathf.Sin(_bobTimer) * amp + landDipY + _crouchOffset,
                    0f);

                _footstepAccum += deltaTime * (IsSwimming ? 1.3f : (IsSprinting ? 2.8f : (IsCrouching ? 1.25f : 1.85f)));
                if (_footstepAccum >= 1f)
                {
                    _footstepAccum = 0f;
                    PlaySurfaceFootstep();
                }
            }
            else
            {
                Vector3 targetPos = _basePivotLocalPos + new Vector3(0f, landDipY + _crouchOffset, 0f);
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
                    if (col == null || col == _capsule || col.transform.IsChildOf(transform)) continue;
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
                if (col == null || col == _capsule || col.transform.IsChildOf(transform)) continue;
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
