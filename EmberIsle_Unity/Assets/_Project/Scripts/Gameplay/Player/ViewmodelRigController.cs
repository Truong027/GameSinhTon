using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Gameplay
{
    public sealed class ViewmodelRigController : MonoBehaviour
    {
        [SerializeField] private Transform _handSocket;
        [SerializeField] private Light _torchLight;
        [SerializeField] private GameFeelConfigSO _feelConfig;

        private GameObject _currentVisual;
        private ItemDataSO _currentItem;
        private Vector3 _baseSocketPos;
        private Quaternion _baseSocketRot;
        private float _swingTimer;
        private float _swayTime;

        public void Configure(Transform handSocket, Light torchLight, GameFeelConfigSO feelConfig)
        {
            _handSocket = handSocket;
            _torchLight = torchLight;
            _feelConfig = feelConfig;
            if (_handSocket != null)
            {
                _baseSocketPos = _handSocket.localPosition;
                _baseSocketRot = _handSocket.localRotation;
            }
        }

        private void Awake()
        {
            if (_handSocket != null)
            {
                _baseSocketPos = _handSocket.localPosition;
                _baseSocketRot = _handSocket.localRotation;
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

            UpdateTorchLight(item);
        }

        public void TriggerSwing()
        {
            _swingTimer = _feelConfig != null ? _feelConfig.viewmodelSwingDuration : 0.26f;
        }

        public void TickVisuals(float deltaTime, Vector2 lookDelta, float moveSpeedRatio)
        {
            if (_handSocket == null) return;

            _swayTime += deltaTime * (3f + moveSpeedRatio * 7f);
            float swayAmt = _feelConfig != null ? _feelConfig.viewmodelSwayAmount : 0.025f;

            Vector3 swayOffset = new Vector3(
                -Mathf.Clamp(lookDelta.x * 0.002f, -swayAmt, swayAmt) + Mathf.Cos(_swayTime * 0.5f) * 0.008f * moveSpeedRatio,
                -Mathf.Clamp(lookDelta.y * 0.002f, -swayAmt, swayAmt) + Mathf.Sin(_swayTime) * 0.012f * moveSpeedRatio,
                0f);

            Quaternion swingRot = Quaternion.identity;
            Vector3 swingPos = Vector3.zero;
            if (_swingTimer > 0f)
            {
                float dur = _feelConfig != null ? Mathf.Max(0.05f, _feelConfig.viewmodelSwingDuration) : 0.26f;
                _swingTimer = Mathf.Max(0f, _swingTimer - deltaTime);
                float t = 1f - (_swingTimer / dur);
                float arc = Mathf.Sin(t * Mathf.PI);
                swingRot = Quaternion.Euler(arc * 52f, -arc * 24f, arc * 16f);
                swingPos = new Vector3(-arc * 0.08f, -arc * 0.05f, arc * 0.14f);
            }

            _handSocket.localPosition = Vector3.Lerp(_handSocket.localPosition, _baseSocketPos + swayOffset + swingPos, deltaTime * 16f);
            _handSocket.localRotation = Quaternion.Slerp(_handSocket.localRotation, _baseSocketRot * swingRot, deltaTime * 16f);

            if (_torchLight != null && _torchLight.enabled)
            {
                _torchLight.intensity = 2.8f + Mathf.PerlinNoise(Time.time * 9f, 0.3f) * 0.8f;
            }
        }

        private void UpdateTorchLight(ItemDataSO item)
        {
            if (_torchLight == null) return;
            _torchLight.enabled = item != null && item.repelsShadowStalkers;
        }
    }
}
