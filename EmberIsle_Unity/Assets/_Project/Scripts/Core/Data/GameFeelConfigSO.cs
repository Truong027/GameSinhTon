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
        public float coyoteTime = 0.12f;
        public float jumpBufferTime = 0.12f;
        public AnimationCurve accelerationCurve = new AnimationCurve(
            new Keyframe(0f, 0f, 0f, 2.2f),
            new Keyframe(1f, 1f, 0.15f, 0f));
        public AnimationCurve decelerationCurve = new AnimationCurve(
            new Keyframe(0f, 0f, 0f, 1.8f),
            new Keyframe(1f, 1f, 0.2f, 0f));
        public float accelDuration = 0.12f;
        public float decelDuration = 0.10f;
        public float directionSmoothTime = 0.07f;
        public float groundedGraceTime = 0.08f;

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

        [Header("Character Hair & Procedural Motion")]
        public HairPhysicsOverride hairPresetOverride = HairPhysicsOverride.UseRoleDefaults;
        public bool enableStudioHairPhysics = true;
        public HairSpringParams hairNatural = new HairSpringParams { stiffness = 0.19f, damping = 0.24f, gravity = 6.2f, windScale = 1.0f, maxAngleDeg = 38f };
        public HairSpringParams hairFlowing = new HairSpringParams { stiffness = 0.11f, damping = 0.15f, gravity = 5.4f, windScale = 1.40f, maxAngleDeg = 50f };
        public HairSpringParams hairCompact = new HairSpringParams { stiffness = 0.38f, damping = 0.38f, gravity = 4.8f, windScale = 0.38f, maxAngleDeg = 14f };
        public float footIkRayHeight = 0.45f;
        public float footIkRayDepth = 0.65f;
        public float footIkSoleOffset = 0.04f;
        public float footIkMaxPelvisDrop = 0.26f;
        public float footIkMaxAnkleAngleDeg = 35f;
        public float footIkSprintWeight = 0.18f;
        public float footIkBlendSpeed = 12f;
        public float footIkUngroundedGraceTime = 0.07f;
        public float footIkGroundRampRate = 4.5f;
        public float crouchSpeedMultiplier = 0.55f;
        public float maxTorsoPitchLeanDeg = 4.5f;
        public float maxTorsoRollLeanDeg = 6.5f;
        public float maxTurnBankDeg = 5.5f;
        public float torsoLeanSmoothTime = 0.11f;
        public AnimationCurve torsoLeanCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        [Header("Precision Grip & Wall Avoidance")]
        public float fingerSurfaceClearance = 0.0015f;
        public float wallAvoidanceDistance = 0.60f;
        public float wallAvoidanceRadius = 0.14f;
        public float wallAvoidanceMaxPullback = 0.22f;
        public float wallAvoidanceSmoothTime = 0.08f;

        [Header("Torch Lighting (Smart Day/Night/Cave)")]
        public float torchDayIntensityMin = 1.8f;
        public float torchDayIntensityMax = 2.8f;
        public float torchDayRange = 7.0f;
        public float torchLightIntensityMin = 10.6f;
        public float torchLightIntensityMax = 12.8f;
        public float torchLightRange = 14.0f;
        public float torchNightShadowStrength = 0.70f;
        public float torchShadowBias = 0.05f;
        public float torchShadowNormalBias = 0.45f;
        public float torchShadowNearPlane = 0.30f;
        public float torchWorldLightIntensity = 6.5f;
        public float torchWorldLightRange = 11.0f;
        public float torchFlickerSpeed = 10.5f;

        public HairSpringParams ResolveHairParams(HairChainRole role)
        {
            HairPhysicsPreset preset = HairPhysicsPreset.Natural;
            if (hairPresetOverride != HairPhysicsOverride.UseRoleDefaults)
            {
                preset = (HairPhysicsPreset)((int)hairPresetOverride - 1);
            }
            else if (role == HairChainRole.Bangs)
            {
                preset = HairPhysicsPreset.Compact;
            }
            else if (role == HairChainRole.Tail)
            {
                preset = HairPhysicsPreset.Flowing;
            }

            switch (preset)
            {
                case HairPhysicsPreset.Flowing: return hairFlowing;
                case HairPhysicsPreset.Compact: return hairCompact;
                default: return hairNatural;
            }
        }
    }
}
