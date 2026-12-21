using UnityEngine;
using UnityEngine.EventSystems;

namespace EmberIsle.UI
{
    public sealed class PreviewDragRotator : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [SerializeField] private ItemPreviewStageController _stage;

        public void Configure(ItemPreviewStageController stage) => _stage = stage;
        public void OnBeginDrag(PointerEventData eventData) => _stage?.SetDragging(true);
        public void OnDrag(PointerEventData eventData) => _stage?.RotateManual(-eventData.delta.x * 0.65f);
        public void OnEndDrag(PointerEventData eventData) => _stage?.SetDragging(false);
    }
}
