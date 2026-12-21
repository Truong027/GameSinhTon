using UnityEngine;
using UnityEngine.EventSystems;

namespace EmberIsle.UI
{
    public sealed class CharacterTurntableDrag : MonoBehaviour, IDragHandler
    {
        [SerializeField] private CharacterPreviewStageController _stage;

        public void Configure(CharacterPreviewStageController stage) => _stage = stage;
        public void OnDrag(PointerEventData eventData) => _stage?.RotateBy(-eventData.delta.x * 0.6f);
    }
}
