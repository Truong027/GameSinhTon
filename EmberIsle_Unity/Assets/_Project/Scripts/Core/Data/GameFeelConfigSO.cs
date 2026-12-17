using UnityEngine;

namespace EmberIsle.Core
{
    [CreateAssetMenu(menuName = "EmberIsle/Config/Game Feel Config", fileName = "GameFeelConfig")]
    public sealed class GameFeelConfigSO : ScriptableObject
    {
        [Header("Movement & Locomotion")]
        public float walkSpeed = 5.6f;
        public float sprintSpeed = 9.0f;
        public float jumpHeight = 1.45f;
        public float gravity = -22f;
        public float coyoteTime = 0.14f;
        public float jumpBufferTime = 0.14f;
        public AnimationCurve accelerationCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        public AnimationCurve decelerationCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        public float accelDuration = 0.14f;
        public float decelDuration = 0.11f;
        public float directionSmoothTime = 0.08f;

        [Header("Camera & Viewmodel")]
        public float lookSensitivity = 0.14f;
        public float baseFov = 72f;
        public float sprintFovBoost = 6.0f;
        public float headBobFrequency = 9.5f;
        public float headBobAmplitude = 0.042f;
        public float viewmodelSwayAmount = 0.024f;
        public float viewmodelSwingDuration = 0.28f;
        public float thirdPersonDistance = 3.4f;
        public float thirdPersonHeightOffset = 0.28f;
        public AnimationCurve equipRaiseCurve = AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);
        public AnimationCurve swingWindupCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        public AnimationCurve swingSlashCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        public AnimationCurve swingRecoveryCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        public AnimationCurve jumpLandDipCurve = new AnimationCurve(
            new Keyframe(0f, 0f),
            new Keyframe(0.32f, -0.09f),
            new Keyframe(1f, 0f));

        [Header("Audio & Juice")]
        public float sfxPitchVariance = 0.1f;
        public float hitImpulseStrength = 0.24f;
        public float chopImpulseStrength = 0.18f;
        public float damageImpulseStrength = 0.45f;
        public float landImpulseStrength = 0.14f;
    }
}
