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

        private CharacterController _cc;
        private PlayerInputReader _input;
        private ISfxService _sfx;

        private float _pitch;
        private float _verticalVelocity;
        private float _coyoteTimer;
        private float _jumpBufferTimer;
        private float _moveBlend;
        private float _bobTimer;
        private float _footstepAccum;
        private Vector3 _basePivotLocalPos;

        public bool ControlsLocked { get; set; }
        public bool IsSprinting { get; private set; }
        public bool IsInWater { get; private set; }
        public bool IsSwimming { get; private set; }
        public bool IsCameraUnderwater { get; private set; }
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
            if (_cameraPivot != null) _basePivotLocalPos = _cameraPivot.localPosition;
        }

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            _input = GetComponent<PlayerInputReader>();
            _sfx = FindAnyObjectByType<AudioManager>();
            if (_cameraPivot != null) _basePivotLocalPos = _cameraPivot.localPosition;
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
            float decelDuration = _feelConfig != null ? Mathf.Max(0.02f, _feelConfig.decelDuration) : 0.10f;
            _moveBlend = hasInput
                ? Mathf.MoveTowards(_moveBlend, 1f, deltaTime / accelDuration)
                : Mathf.MoveTowards(_moveBlend, 0f, deltaTime / decelDuration);

            float curveFactor = _feelConfig != null && _feelConfig.accelerationCurve != null
                ? _feelConfig.accelerationCurve.Evaluate(_moveBlend)
                : _moveBlend;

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
                return;
            }

            Vector3 wishDir = (transform.right * moveInput.x + transform.forward * moveInput.y);
            if (wishDir.sqrMagnitude > 1f) wishDir.Normalize();
            HorizontalVelocity = wishDir * (targetSpeed * curveFactor);

            // Coyote time & jump input buffering
            float coyoteWindow = _feelConfig != null ? _feelConfig.coyoteTime : 0.14f;
            float bufferWindow = _feelConfig != null ? _feelConfig.jumpBufferTime : 0.14f;

            if (_cc.isGrounded)
            {
                _coyoteTimer = coyoteWindow;
                if (_verticalVelocity < 0f) _verticalVelocity = -2.2f;
            }
            else
            {
                _coyoteTimer -= deltaTime;
            }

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
        }

        private void UpdateHeadBobAndFootsteps(float deltaTime, bool hasInput)
        {
            if (_cameraPivot == null) return;

            if ((_cc.isGrounded || IsSwimming) && hasInput)
            {
                float freq = (_feelConfig != null ? _feelConfig.headBobFrequency : 9.5f) * (IsSprinting ? 1.35f : 1f) * (IsSwimming ? 0.55f : 1f);
                float amp = (_feelConfig != null ? _feelConfig.headBobAmplitude : 0.045f) * (IsSwimming ? 0.65f : 1f);
                _bobTimer += deltaTime * freq;
                _cameraPivot.localPosition = _basePivotLocalPos + new Vector3(
                    Mathf.Cos(_bobTimer * 0.5f) * amp * 0.6f,
                    Mathf.Sin(_bobTimer) * amp,
                    0f);

                _footstepAccum += deltaTime * (IsSwimming ? 1.3f : (IsSprinting ? 2.8f : 1.85f));
                if (_footstepAccum >= 1f)
                {
                    _footstepAccum = 0f;
                    SfxKind sfxKind = IsInWater ? SfxKind.WaterSplash : SfxKind.Footstep;
                    _sfx?.PlaySfx(sfxKind, transform.position, IsInWater ? 0.42f : 0.25f);
                }
            }
            else
            {
                _cameraPivot.localPosition = Vector3.Lerp(_cameraPivot.localPosition, _basePivotLocalPos, deltaTime * 10f);
            }
        }
    }
}
