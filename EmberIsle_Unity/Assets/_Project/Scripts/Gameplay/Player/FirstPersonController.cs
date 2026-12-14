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
        public Vector3 HorizontalVelocity { get; private set; }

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
            _sfx = FindFirstObjectByType<AudioManager>();
            if (_cameraPivot != null) _basePivotLocalPos = _cameraPivot.localPosition;
        }

        public void TickMovement(float deltaTime, bool canSprint)
        {
            if (_cc == null || _input == null) return;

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

            _verticalVelocity += gravity * deltaTime;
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
            bool wasEnabled = _cc.enabled;
            _cc.enabled = false;
            transform.position = position;
            _verticalVelocity = 0f;
            _cc.enabled = wasEnabled;
        }

        private void UpdateHeadBobAndFootsteps(float deltaTime, bool hasInput)
        {
            if (_cameraPivot == null) return;

            if (_cc.isGrounded && hasInput)
            {
                float freq = (_feelConfig != null ? _feelConfig.headBobFrequency : 9.5f) * (IsSprinting ? 1.35f : 1f);
                float amp = _feelConfig != null ? _feelConfig.headBobAmplitude : 0.045f;
                _bobTimer += deltaTime * freq;
                _cameraPivot.localPosition = _basePivotLocalPos + new Vector3(
                    Mathf.Cos(_bobTimer * 0.5f) * amp * 0.6f,
                    Mathf.Sin(_bobTimer) * amp,
                    0f);

                _footstepAccum += deltaTime * (IsSprinting ? 2.8f : 1.85f);
                if (_footstepAccum >= 1f)
                {
                    _footstepAccum = 0f;
                    _sfx?.PlaySfx(SfxKind.Footstep, transform.position, 0.25f);
                }
            }
            else
            {
                _cameraPivot.localPosition = Vector3.Lerp(_cameraPivot.localPosition, _basePivotLocalPos, deltaTime * 10f);
            }
        }
    }
}
