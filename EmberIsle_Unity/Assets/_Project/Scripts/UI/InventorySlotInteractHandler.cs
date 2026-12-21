using System;
using UnityEngine;
using UnityEngine.EventSystems;
using EmberIsle.Core;

namespace EmberIsle.UI
{
    public sealed class InventorySlotInteractHandler : MonoBehaviour,
        IPointerDownHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler,
        IPointerEnterHandler, IPointerExitHandler
    {
        private static int s_dragSourceSlot = -1;
        private static bool s_dropConsumed;

        public static bool IsDragging => s_dragSourceSlot >= 0;
        public static int ActiveDragSourceSlot => s_dragSourceSlot;

        private int _slotIndex;
        private InventoryActionEventChannelSO _actionChannel;
        private Func<bool> _canInteractPredicate;
        private Action<int> _onSelectCallback;
        private Action<Vector2, int> _onDragUpdateCallback;
        private Action _onDragEndCallback;
        private UnityEngine.UI.Outline _hoverOutline;
        private Color _baseOutlineColor;
        private static readonly Color DropHighlightColor = new Color(1.0f, 0.72f, 0.22f, 0.96f);

        public void Configure(
            int slotIndex,
            InventoryActionEventChannelSO actionChannel,
            Func<bool> canInteractPredicate,
            Action<int> onSelectCallback,
            Action<Vector2, int> onDragUpdateCallback = null,
            Action onDragEndCallback = null)
        {
            _slotIndex = slotIndex;
            _actionChannel = actionChannel;
            _canInteractPredicate = canInteractPredicate;
            _onSelectCallback = onSelectCallback;
            _onDragUpdateCallback = onDragUpdateCallback;
            _onDragEndCallback = onDragEndCallback;
            if (_hoverOutline == null)
            {
                _hoverOutline = GetComponent<UnityEngine.UI.Outline>();
                if (_hoverOutline != null) _baseOutlineColor = _hoverOutline.effectColor;
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (_hoverOutline != null && IsDragging && s_dragSourceSlot != _slotIndex && CanInteractNow())
            {
                _hoverOutline.effectColor = DropHighlightColor;
            }
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (_hoverOutline != null) _hoverOutline.effectColor = _baseOutlineColor;
        }

        private bool CanInteractNow() => _canInteractPredicate == null || _canInteractPredicate();

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!CanInteractNow()) return;
            _onSelectCallback?.Invoke(_slotIndex);

            if (eventData.button == PointerEventData.InputButton.Right)
            {
                _actionChannel?.Raise(new InventorySlotAction
                {
                    slotIndex = _slotIndex,
                    kind = SlotActionKind.RightClickSlot
                });
            }
            else if (eventData.button == PointerEventData.InputButton.Left && !IsDragging)
            {
                // Single click without drag picks/places/merges via cursor stack on pointer release if not dragged;
                // handled here when using pure click-to-move, OR deferred when dragging starts cleanly.
                _actionChannel?.Raise(new InventorySlotAction
                {
                    slotIndex = _slotIndex,
                    kind = SlotActionKind.LeftClickSlot
                });
            }
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (!CanInteractNow() || eventData.button != PointerEventData.InputButton.Left) return;

            // Cancel the click-pickup triggered by OnPointerDown so drag operates slot->slot cleanly!
            _actionChannel?.Raise(new InventorySlotAction { slotIndex = _slotIndex, kind = SlotActionKind.CancelCursor });
            s_dragSourceSlot = _slotIndex;
            s_dropConsumed = false;
            _onDragUpdateCallback?.Invoke(eventData.position, _slotIndex);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (s_dragSourceSlot == _slotIndex)
            {
                _onDragUpdateCallback?.Invoke(eventData.position, _slotIndex);
            }
        }

        public void OnDrop(PointerEventData eventData)
        {
            if (_hoverOutline != null) _hoverOutline.effectColor = _baseOutlineColor;
            if (!CanInteractNow()) return;
            if (s_dragSourceSlot >= 0 && s_dragSourceSlot != _slotIndex)
            {
                s_dropConsumed = true;
                int src = s_dragSourceSlot;
                s_dragSourceSlot = -1;
                _actionChannel?.Raise(new InventorySlotAction
                {
                    slotIndex = src,
                    targetSlotIndex = _slotIndex,
                    kind = SlotActionKind.DragMoveOrMerge
                });
                _onSelectCallback?.Invoke(_slotIndex);
                _onDragEndCallback?.Invoke();
            }
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (s_dragSourceSlot == _slotIndex)
            {
                s_dragSourceSlot = -1;
                if (!s_dropConsumed)
                {
                    _actionChannel?.Raise(new InventorySlotAction { slotIndex = _slotIndex, kind = SlotActionKind.CancelCursor });
                }
                _onDragEndCallback?.Invoke();
            }
        }
    }
}
