using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.UI
{
    public sealed class ItemPreviewStageController : MonoBehaviour
    {
        [SerializeField] private Transform _turntablePivot;
        [SerializeField] private Camera _previewCamera;

        private GameObject _spawnedPreview;
        private ItemDataSO _currentItem;

        public void Configure(Transform turntablePivot, Camera previewCamera)
        {
            _turntablePivot = turntablePivot;
            _previewCamera = previewCamera;
        }

        public void ShowItem(ItemDataSO item)
        {
            if (_currentItem == item) return;
            _currentItem = item;

            if (_spawnedPreview != null)
            {
                Destroy(_spawnedPreview);
                _spawnedPreview = null;
            }

            if (item == null || _turntablePivot == null) return;

            GameObject source = item.viewmodelPrefab != null ? item.viewmodelPrefab : item.worldPrefab;
            if (source == null) return;

            _spawnedPreview = Instantiate(source, _turntablePivot, false);
            _spawnedPreview.transform.localPosition = Vector3.zero;
            _spawnedPreview.transform.localRotation = Quaternion.Euler(14f, 25f, 0f);
            _spawnedPreview.transform.localScale = Vector3.one * 1.4f;

            foreach (Collider col in _spawnedPreview.GetComponentsInChildren<Collider>()) col.enabled = false;
            foreach (Rigidbody rb in _spawnedPreview.GetComponentsInChildren<Rigidbody>()) Destroy(rb);
        }

        private void Update()
        {
            if (_turntablePivot != null && _spawnedPreview != null)
            {
                _turntablePivot.Rotate(Vector3.up, 42f * Time.unscaledDeltaTime, Space.World);
            }
        }
    }
}
