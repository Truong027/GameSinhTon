using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Gameplay
{
    public sealed class ViewmodelRigController : MonoBehaviour
    {
        [SerializeField] private Transform _handSocket;
        [SerializeField] private Transform _armsRoot;
        [SerializeField] private Light _torchLight;
        [SerializeField] private GameFeelConfigSO _feelConfig;

        private GameObject _currentVisual;
        private ItemDataSO _currentItem;
        private Vector3 _baseSocketPos;
        private Quaternion _baseSocketRot;
        private Vector3 _baseArmsPos;
        private Quaternion _baseArmsRot;
        private float _swingTimer;
        private float _swingTotalDuration = 0.34f;
        private float _equipRaiseTimer;
        private float _swayTime;

        public void Configure(Transform handSocket, Transform armsRoot, Light torchLight, GameFeelConfigSO feelConfig)
        {
            _handSocket = handSocket;
            _armsRoot = armsRoot;
            _torchLight = torchLight;
            _feelConfig = feelConfig;
            CacheBasePoses();
        }

        private void Awake()
        {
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
        }

        public void SetEquippedItem(ItemDataSO item, float durabilityRatio = 1f)
        {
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

            if (item != null && item.viewmodelPrefab != null && _handSocket != null)
            {
                _currentVisual = Instantiate(item.viewmodelPrefab, _handSocket, false);
                _currentVisual.transform.localPosition = Vector3.zero;
                _currentVisual.transform.localRotation = Quaternion.identity;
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
            float swayAmt = _feelConfig != null ? _feelConfig.viewmodelSwayAmount : 0.025f;

            // Breathing idle + stride sway
            float breathY = Mathf.Sin(Time.time * 2.1f) * 0.005f;
            Vector3 swayOffset = new Vector3(
                -Mathf.Clamp(lookDelta.x * 0.0018f, -swayAmt, swayAmt) + Mathf.Cos(_swayTime * 0.5f) * 0.012f * moveSpeedRatio,
                -Mathf.Clamp(lookDelta.y * 0.0018f, -swayAmt, swayAmt) + Mathf.Sin(_swayTime) * 0.016f * moveSpeedRatio + breathY,
                0f);

            // Equip raise arc
            Vector3 equipOffset = Vector3.zero;
            if (_equipRaiseTimer > 0f)
            {
                _equipRaiseTimer = Mathf.Max(0f, _equipRaiseTimer - deltaTime);
                float eq = _equipRaiseTimer / 0.24f;
                equipOffset = new Vector3(0f, -eq * 0.18f, -eq * 0.08f);
            }

            // Expressive 3-Phase Strike Animation: Wind-up (0..0.28) -> Explosive Slash (0.28..0.55) -> Recoil & Recovery (0.55..1.0)
            Quaternion swingRot = Quaternion.identity;
            Vector3 swingPos = Vector3.zero;
            if (_swingTimer > 0f)
            {
                _swingTimer = Mathf.Max(0f, _swingTimer - deltaTime);
                float p = 1f - (_swingTimer / _swingTotalDuration);
                if (p < 0.28f)
                {
                    float w = p / 0.28f;
                    float easeW = Mathf.Sin(w * Mathf.PI * 0.5f);
                    swingRot = Quaternion.Euler(-24f * easeW, 18f * easeW, -14f * easeW);
                    swingPos = new Vector3(0.05f * easeW, 0.06f * easeW, -0.07f * easeW);
                }
                else if (p < 0.55f)
                {
                    float s = (p - 0.28f) / 0.27f;
                    float snap = Mathf.SmoothStep(0f, 1f, s);
                    swingRot = Quaternion.Euler(Mathf.Lerp(-24f, 64f, snap), Mathf.Lerp(18f, -38f, snap), Mathf.Lerp(-14f, 26f, snap));
                    swingPos = Vector3.Lerp(new Vector3(0.05f, 0.06f, -0.07f), new Vector3(-0.14f, -0.08f, 0.20f), snap);
                }
                else
                {
                    float r = (p - 0.55f) / 0.45f;
                    float rec = Mathf.SmoothStep(0f, 1f, r);
                    swingRot = Quaternion.Euler(Mathf.Lerp(64f, 0f, rec), Mathf.Lerp(-38f, 0f, rec), Mathf.Lerp(26f, 0f, rec));
                    swingPos = Vector3.Lerp(new Vector3(-0.14f, -0.08f, 0.20f), Vector3.zero, rec);
                }
            }

            motionPivot.localPosition = Vector3.Lerp(motionPivot.localPosition, basePos + swayOffset + equipOffset + swingPos, deltaTime * 18f);
            motionPivot.localRotation = Quaternion.Slerp(motionPivot.localRotation, baseRot * swingRot, deltaTime * 18f);

            if (_torchLight != null && _torchLight.enabled)
            {
                _torchLight.intensity = 3.2f + Mathf.PerlinNoise(Time.time * 9f, 0.3f) * 0.9f;
            }
        }

        private void UpdateTorchLight(ItemDataSO item)
        {
            if (_torchLight == null) return;
            _torchLight.enabled = item != null && item.repelsShadowStalkers;
        }
    }
}
