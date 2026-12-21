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
        private ItemDataSO _currentItem;
        private int _currentGripPose;
        private Vector3 _baseSocketPos;
        private Quaternion _baseSocketRot;
        private Vector3 _baseArmsPos;
        private Quaternion _baseArmsRot;
        private Vector3 _baseTorchLightLocalPos;
        private float _swingTimer;
        private float _swingTotalDuration = 0.34f;
        private float _equipRaiseTimer;
        private float _swayTime;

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
            if (_handSocket != null)
            {
                _baseSocketPos = _handSocket.localPosition;
                _baseSocketRot = _handSocket.localRotation;
            }
            if (_armsRoot != null)
            {
                _baseArmsPos = _armsRoot.localPosition;
                _baseArmsRot = _armsRoot.localRotation;
            }
            if (_torchLight != null)
            {
                _baseTorchLightLocalPos = _torchLight.transform.localPosition;
            }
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
            if (_currentVisual != null)
            {
                Destroy(_currentVisual);
                _currentVisual = null;
            }

            Transform activeSocket = (ItemGripResolver.UsesLeftHandSocket(grip) && _leftHandSocket != null)
                ? _leftHandSocket
                : (ItemGripResolver.UsesPalmSocket(grip) && _palmSocket != null ? _palmSocket : _handSocket);

            if (item != null && item.viewmodelPrefab != null && activeSocket != null)
            {
                _currentVisual = Instantiate(item.viewmodelPrefab, activeSocket, false);
                ItemGripResolver.ApplyHeldVisualPose(_currentVisual.transform, item, grip, isFirstPerson: true);
                if (item.useVisualTint)
                {
                    if (_mpb == null) _mpb = new MaterialPropertyBlock();
                    ApplyTint(_currentVisual, item.visualTint, _mpb);
                }
            }

            _equipRaiseTimer = 0.24f;
            UpdateTorchLight(item);
        }

        public void TriggerSwing()
        {
            _swingTotalDuration = _feelConfig != null ? Mathf.Max(0.24f, _feelConfig.viewmodelSwingDuration + 0.08f) : 0.34f;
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

            // 3-Phase AnimationCurve Strike: Wind-up -> Explosive Slash -> Recovery
            Quaternion swingRot = Quaternion.identity;
            Vector3 swingPos = Vector3.zero;
            if (_swingTimer > 0f)
            {
                _swingTimer = Mathf.Max(0f, _swingTimer - deltaTime);
                float p = 1f - (_swingTimer / _swingTotalDuration);
                if (p < 0.28f)
                {
                    float w = p / 0.28f;
                    float easeW = _feelConfig != null && _feelConfig.swingWindupCurve != null
                        ? _feelConfig.swingWindupCurve.Evaluate(w)
                        : Mathf.Sin(w * Mathf.PI * 0.5f);
                    swingRot = Quaternion.Euler(-24f * easeW, 18f * easeW, -14f * easeW);
                    swingPos = new Vector3(0.05f * easeW, 0.06f * easeW, -0.07f * easeW);
                }
                else if (p < 0.55f)
                {
                    float s = (p - 0.28f) / 0.27f;
                    float snap = _feelConfig != null && _feelConfig.swingSlashCurve != null
                        ? _feelConfig.swingSlashCurve.Evaluate(s)
                        : Mathf.SmoothStep(0f, 1f, s);
                    swingRot = Quaternion.Euler(Mathf.Lerp(-24f, 64f, snap), Mathf.Lerp(18f, -38f, snap), Mathf.Lerp(-14f, 26f, snap));
                    swingPos = Vector3.Lerp(new Vector3(0.05f, 0.06f, -0.07f), new Vector3(-0.14f, -0.08f, 0.20f), snap);
                }
                else
                {
                    float r = (p - 0.55f) / 0.45f;
                    float rec = _feelConfig != null && _feelConfig.swingRecoveryCurve != null
                        ? _feelConfig.swingRecoveryCurve.Evaluate(r)
                        : Mathf.SmoothStep(0f, 1f, r);
                    swingRot = Quaternion.Euler(Mathf.Lerp(64f, 0f, rec), Mathf.Lerp(-38f, 0f, rec), Mathf.Lerp(26f, 0f, rec));
                    swingPos = Vector3.Lerp(new Vector3(-0.14f, -0.08f, 0.20f), Vector3.zero, rec);
                }
            }

            float damp = 1f - Mathf.Exp(-20f * deltaTime);
            motionPivot.localPosition = Vector3.Lerp(motionPivot.localPosition, basePos + swayOffset + equipOffset + swingPos, damp);
            motionPivot.localRotation = Quaternion.Slerp(motionPivot.localRotation, baseRot * swingRot, damp);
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
