using System;
using UnityEngine;

namespace EmberIsle.Core
{
    public enum SlotActionKind
    {
        SelectHotbar = 0,
        UseOrConsume = 1,
        Drop = 2,
        LeftClickSlot = 3,
        RightClickSlot = 4,
        DragMoveOrMerge = 5,
        CancelCursor = 6
    }

    [Serializable]
    public struct InventorySlotAction
    {
        public int slotIndex;
        public int targetSlotIndex;
        public SlotActionKind kind;
    }

    [CreateAssetMenu(menuName = "EmberIsle/Events/Inventory Action Event Channel", fileName = "Ev_InventoryAction")]
    public sealed class InventoryActionEventChannelSO : ScriptableObject
    {
        public event Action<InventorySlotAction> Raised;
        public void Raise(InventorySlotAction action) => Raised?.Invoke(action);
    }
}
