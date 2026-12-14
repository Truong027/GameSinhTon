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
        public float accelDuration = 0.14f;
        public float decelDuration = 0.10f;

        [Header("Camera & Viewmodel")]
        public float lookSensitivity = 0.14f;
        public float headBobFrequency = 9.5f;
        public float headBobAmplitude = 0.045f;
        public float viewmodelSwayAmount = 0.025f;
        public float viewmodelSwingDuration = 0.26f;

        [Header("Audio & Juice")]
        public float sfxPitchVariance = 0.1f;
        public float hitImpulseStrength = 0.25f;
        public float damageImpulseStrength = 0.45f;
    }
}
