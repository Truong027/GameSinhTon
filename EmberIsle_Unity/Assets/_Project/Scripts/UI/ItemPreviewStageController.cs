using UnityEngine;
using UnityEngine.EventSystems;
using EmberIsle.Core;

namespace EmberIsle.UI
{
    public sealed class ItemPreviewStageController : MonoBehaviour
    {
        [SerializeField] private Transform _turntablePivot;
        [SerializeField] private Camera _previewCamera;

        private GameObject _spawnedPreview;
        private ItemDataSO _currentItem;
        private bool _isDragging;

        public void Configure(Transform turntablePivot, Camera previewCamera)
        {
            _turntablePivot = turntablePivot;
            _previewCamera = previewCamera;
        }

        public void SetDragging(bool dragging) => _isDragging = dragging;

        public void RotateManual(float deltaYaw)
        {
            if (_turntablePivot != null)
            {
                _turntablePivot.Rotate(Vector3.up, deltaYaw, Space.World);
            }
        }

        public void ShowItem(ItemDataSO item)
        {
            if (_previewCamera != null) _previewCamera.enabled = (item != null);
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
            _spawnedPreview.transform.localScale = Vector3.one;

            foreach (Collider col in _spawnedPreview.GetComponentsInChildren<Collider>()) col.enabled = false;
            foreach (Rigidbody rb in _spawnedPreview.GetComponentsInChildren<Rigidbody>()) Destroy(rb);

            // Auto-fit and center bounds inside turntable viewport so long axes/bows/spears never crop!
            if (TryComputePreviewBounds(_spawnedPreview, out Bounds rawBounds))
            {
                float maxDim = Mathf.Max(rawBounds.size.x, Mathf.Max(rawBounds.size.y, rawBounds.size.z));
                float maxExtent = Mathf.Max(0.01f, maxDim);
                float fitScale = Mathf.Clamp(0.62f / maxExtent, 0.25f, 2.2f);
                _spawnedPreview.transform.localScale = Vector3.one * fitScale;
                if (TryComputePreviewBounds(_spawnedPreview, out Bounds scaledBounds))
                {
                    _spawnedPreview.transform.position += (_turntablePivot.position - scaledBounds.center);
                }
            }

            if (item.useVisualTint)
            {
                int baseColorId = Shader.PropertyToID("_BaseColor");
                var mpb = new MaterialPropertyBlock();
                foreach (Renderer rend in _spawnedPreview.GetComponentsInChildren<Renderer>(true))
                {
                    if (rend == null || rend is ParticleSystemRenderer) continue;
                    int subCount = rend.sharedMaterials != null ? rend.sharedMaterials.Length : 1;
                    for (int m = 0; m < subCount; m++)
                    {
                        rend.GetPropertyBlock(mpb, m);
                        mpb.SetColor(baseColorId, item.visualTint);
                        rend.SetPropertyBlock(mpb, m);
                    }
                }
            }
        }

        private void Update()
        {
            if (_turntablePivot != null && _spawnedPreview != null && !_isDragging)
            {
                _turntablePivot.Rotate(Vector3.up, 38f * Time.unscaledDeltaTime, Space.World);
            }
        }

        private static bool TryComputePreviewBounds(GameObject root, out Bounds bounds)
        {
            bounds = default;
            bool hasBounds = false;
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null || r is ParticleSystemRenderer || !r.enabled) continue;
                if (!hasBounds)
                {
                    bounds = r.bounds;
                    hasBounds = true;
                }
                else
                {
                    bounds.Encapsulate(r.bounds);
                }
            }
            return hasBounds;
        }
    }

    public sealed class PreviewDragRotator : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [SerializeField] private ItemPreviewStageController _stage;

        public void Configure(ItemPreviewStageController stage) => _stage = stage;
        public void OnBeginDrag(PointerEventData eventData) => _stage?.SetDragging(true);
        public void OnDrag(PointerEventData eventData) => _stage?.RotateManual(-eventData.delta.x * 0.65f);
        public void OnEndDrag(PointerEventData eventData) => _stage?.SetDragging(false);
    }
}
