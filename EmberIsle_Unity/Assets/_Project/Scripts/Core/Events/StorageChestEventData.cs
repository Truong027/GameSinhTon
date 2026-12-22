using System;

namespace EmberIsle.Core
{
    public enum ChestActionKind
    {
        CloseChest = 0,
        WithdrawChestSlot = 1,
        DepositInventorySlot = 2,
        QuickStack = 3,
        TakeAll = 4
    }

    [Serializable]
    public struct StorageChestAction
    {
        public ChestActionKind kind;
        public int index;
    }

    [Serializable]
    public sealed class StorageChestSnapshot
    {
        public bool isOpen;
        public string chestTitle;
        public int slotCount;
        public ItemStack[] slots;
        public string statusMessage;
    }
}
