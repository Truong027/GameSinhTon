using System;
using System.Collections.Generic;
using UnityEngine;

namespace EmberIsle.Core
{
    /// <summary>
    /// Pure C# variable-capacity storage chest model (4=Raft, 8=Wilderness Loot, 12=Sailboat, 16=Base Chest).
    /// Supports stacking, 1-click deposit/withdraw, Quick Stack, Take All, and Save/Load roundtrip.
    /// </summary>
    public sealed class StorageChestModel
    {
        public const int MinSlots = 4;
        public const int MaxSlots = 16;

        private readonly ItemStack[] _slots;

        public int SlotCount => _slots.Length;

        public StorageChestModel(int slotCount = 16)
        {
            int clamped = Mathf.Clamp(slotCount, MinSlots, MaxSlots);
            _slots = new ItemStack[clamped];
        }

        public ItemStack GetSlot(int index)
        {
            if (index < 0 || index >= _slots.Length) return default;
            return _slots[index];
        }

        public void SetSlot(int index, ItemStack stack)
        {
            if (index < 0 || index >= _slots.Length) return;
            _slots[index] = stack.IsEmpty ? default : stack;
        }

        public int OccupiedSlotCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < _slots.Length; i++)
                {
                    if (!_slots[i].IsEmpty) n++;
                }
                return n;
            }
        }

        public bool IsEmpty => OccupiedSlotCount == 0;

        public void Clear()
        {
            for (int i = 0; i < _slots.Length; i++) _slots[i] = default;
        }

        public bool ContainsItem(ItemDataSO item)
        {
            if (item == null) return false;
            for (int i = 0; i < _slots.Length; i++)
            {
                if (!_slots[i].IsEmpty && _slots[i].item == item) return true;
            }
            return false;
        }

        public bool TryAddItem(ItemDataSO item, int count, float durability, out int addedCount)
        {
            addedCount = 0;
            if (item == null || count <= 0) return false;

            int remaining = count;
            int maxStack = Mathf.Max(1, item.maxStack);
            float dur = item.hasDurability ? (durability >= 0f ? durability : item.maxDurability) : 0f;

            if (!item.hasDurability)
            {
                for (int i = 0; i < _slots.Length && remaining > 0; i++)
                {
                    if (!_slots[i].IsEmpty && _slots[i].item == item && _slots[i].count < maxStack)
                    {
                        int add = Mathf.Min(remaining, maxStack - _slots[i].count);
                        _slots[i].count += add;
                        remaining -= add;
                        addedCount += add;
                    }
                }
            }

            for (int i = 0; i < _slots.Length && remaining > 0; i++)
            {
                if (_slots[i].IsEmpty)
                {
                    int add = item.hasDurability ? 1 : Mathf.Min(remaining, maxStack);
                    _slots[i] = new ItemStack
                    {
                        item = item,
                        count = add,
                        durability = dur
                    };
                    remaining -= add;
                    addedCount += add;
                }
            }

            return addedCount > 0;
        }

        public bool TryAddItem(ItemDataSO item, int count, float durability = -1f)
        {
            return TryAddItem(item, count, durability, out _);
        }

        public bool TryRemoveFromSlot(int index, int count, out ItemStack removed)
        {
            removed = default;
            if (index < 0 || index >= _slots.Length || count <= 0) return false;
            ItemStack cur = _slots[index];
            if (cur.IsEmpty) return false;

            int take = Mathf.Min(count, cur.count);
            removed = new ItemStack { item = cur.item, count = take, durability = cur.durability };
            cur.count -= take;
            _slots[index] = cur.count <= 0 ? default : cur;
            return true;
        }

        public bool DepositFromInventory(InventoryModel inv, int invSlot, out string message)
        {
            message = string.Empty;
            if (inv == null) return false;
            ItemStack src = inv.GetSlot(invSlot);
            if (src.IsEmpty) return false;

            if (!TryAddItem(src.item, src.count, src.durability, out int moved) || moved <= 0)
            {
                message = "Chest is full!";
                return false;
            }
            inv.RemoveFromSlot(invSlot, moved);
            message = $"Stored {src.item.displayName} x{moved}";
            return true;
        }

        public bool WithdrawToInventory(InventoryModel inv, int chestSlot, out string message)
        {
            message = string.Empty;
            if (inv == null) return false;
            ItemStack src = GetSlot(chestSlot);
            if (src.IsEmpty) return false;

            int leftover = inv.AddItem(src.item, src.count, src.durability);
            int moved = src.count - leftover;
            if (moved <= 0)
            {
                message = "Backpack is full!";
                return false;
            }
            if (leftover <= 0)
            {
                _slots[chestSlot] = default;
            }
            else
            {
                TryRemoveFromSlot(chestSlot, moved, out _);
            }
            message = $"Took {src.item.displayName} x{moved}";
            return true;
        }

        public int QuickStackFromInventory(InventoryModel inv)
        {
            if (inv == null) return 0;
            int totalMoved = 0;
            for (int i = 0; i < inv.SlotCount; i++)
            {
                ItemStack s = inv.GetSlot(i);
                if (s.IsEmpty || s.item.hasDurability) continue;
                if (!ContainsItem(s.item)) continue;
                if (TryAddItem(s.item, s.count, s.durability, out int moved) && moved > 0)
                {
                    inv.RemoveFromSlot(i, moved);
                    totalMoved += moved;
                }
            }
            return totalMoved;
        }

        public int TakeAllToInventory(InventoryModel inv)
        {
            if (inv == null) return 0;
            int totalMoved = 0;
            for (int i = 0; i < _slots.Length; i++)
            {
                ItemStack s = _slots[i];
                if (s.IsEmpty) continue;
                int leftover = inv.AddItem(s.item, s.count, s.durability);
                int moved = s.count - leftover;
                if (moved > 0)
                {
                    totalMoved += moved;
                    if (leftover <= 0) _slots[i] = default;
                    else TryRemoveFromSlot(i, moved, out _);
                }
            }
            return totalMoved;
        }

        public void CopySnapshotInto(ItemStack[] dest)
        {
            if (dest == null) return;
            int n = Mathf.Min(dest.Length, _slots.Length);
            for (int i = 0; i < n; i++) dest[i] = _slots[i];
            for (int i = n; i < dest.Length; i++) dest[i] = default;
        }

        public void ExportSlots(List<SavedSlotData> output)
        {
            if (output == null) return;
            output.Clear();
            for (int i = 0; i < _slots.Length; i++)
            {
                ItemStack s = _slots[i];
                output.Add(new SavedSlotData
                {
                    itemId = s.IsEmpty ? string.Empty : s.item.itemId,
                    count = s.IsEmpty ? 0 : s.count,
                    durability = s.IsEmpty ? 0f : s.durability
                });
            }
        }

        public void RestoreSlots(List<SavedSlotData> input, Dictionary<string, ItemDataSO> lookup)
        {
            Clear();
            if (input == null || lookup == null) return;
            int n = Mathf.Min(input.Count, _slots.Length);
            for (int i = 0; i < n; i++)
            {
                SavedSlotData sd = input[i];
                if (sd == null || sd.count <= 0 || string.IsNullOrEmpty(sd.itemId)) continue;
                if (lookup.TryGetValue(sd.itemId, out ItemDataSO item) && item != null)
                {
                    _slots[i] = new ItemStack
                    {
                        item = item,
                        count = Mathf.Clamp(sd.count, 1, Mathf.Max(1, item.maxStack)),
                        durability = item.hasDurability ? sd.durability : 0f
                    };
                }
            }
        }
    }
}
