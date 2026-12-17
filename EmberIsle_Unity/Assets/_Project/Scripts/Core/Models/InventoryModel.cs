using System;
using System.Collections.Generic;
using UnityEngine;

namespace EmberIsle.Core
{
    [Serializable]
    public struct ItemStack
    {
        public ItemDataSO item;
        public int count;
        public float durability;

        public bool IsEmpty => item == null || count <= 0;

        public void Clear()
        {
            item = null;
            count = 0;
            durability = 0f;
        }
    }

    public sealed class InventoryModel
    {
        private readonly ItemStack[] _slots;

        public int SlotCount => _slots.Length;
        public int HotbarCount { get; }

        public event Action OnChanged;

        public InventoryModel(int slotCount = 24, int hotbarCount = 8)
        {
            if (slotCount < 1) throw new ArgumentOutOfRangeException(nameof(slotCount));
            if (hotbarCount < 1 || hotbarCount > slotCount) throw new ArgumentOutOfRangeException(nameof(hotbarCount));
            _slots = new ItemStack[slotCount];
            HotbarCount = hotbarCount;
        }

        public ItemStack GetSlot(int index)
        {
            if (index < 0 || index >= _slots.Length) return default;
            return _slots[index];
        }

        public int CountOf(ItemDataSO item)
        {
            if (item == null) return 0;
            int total = 0;
            for (int i = 0; i < _slots.Length; i++)
            {
                if (_slots[i].item == item)
                {
                    total += _slots[i].count;
                }
            }
            return total;
        }

        public int AddItem(ItemDataSO item, int amount, float durabilityOverride = -1f)
        {
            if (item == null || amount <= 0) return amount;

            int remaining = amount;
            int stackCap = Mathf.Max(1, item.maxStack);

            if (!item.hasDurability && stackCap > 1)
            {
                for (int i = 0; i < _slots.Length && remaining > 0; i++)
                {
                    if (_slots[i].item == item && _slots[i].count < stackCap)
                    {
                        int add = Mathf.Min(remaining, stackCap - _slots[i].count);
                        _slots[i].count += add;
                        remaining -= add;
                    }
                }
            }

            for (int i = 0; i < _slots.Length && remaining > 0; i++)
            {
                if (_slots[i].IsEmpty)
                {
                    int add = item.hasDurability ? 1 : Mathf.Min(remaining, stackCap);
                    _slots[i] = new ItemStack
                    {
                        item = item,
                        count = add,
                        durability = item.hasDurability
                            ? (durabilityOverride > 0f ? durabilityOverride : item.maxDurability)
                            : 0f
                    };
                    remaining -= add;
                }
            }

            if (remaining != amount)
            {
                OnChanged?.Invoke();
            }

            return remaining;
        }

        public bool RemoveItem(ItemDataSO item, int amount)
        {
            if (item == null || amount <= 0) return false;
            if (CountOf(item) < amount) return false;

            int remaining = amount;
            for (int i = _slots.Length - 1; i >= 0 && remaining > 0; i--)
            {
                if (_slots[i].item != item) continue;
                int take = Mathf.Min(remaining, _slots[i].count);
                _slots[i].count -= take;
                remaining -= take;
                if (_slots[i].count <= 0)
                {
                    _slots[i].Clear();
                }
            }

            OnChanged?.Invoke();
            return true;
        }

        public bool RemoveFromSlot(int slotIndex, int amount)
        {
            if (slotIndex < 0 || slotIndex >= _slots.Length || amount <= 0) return false;
            if (_slots[slotIndex].IsEmpty || _slots[slotIndex].count < amount) return false;

            _slots[slotIndex].count -= amount;
            if (_slots[slotIndex].count <= 0)
            {
                _slots[slotIndex].Clear();
            }
            OnChanged?.Invoke();
            return true;
        }

        public bool ConsumeDurability(int slotIndex, float delta)
        {
            if (slotIndex < 0 || slotIndex >= _slots.Length || delta <= 0f) return false;
            ref ItemStack slot = ref _slots[slotIndex];
            if (slot.IsEmpty || !slot.item.hasDurability) return false;

            slot.durability -= delta;
            bool broke = slot.durability <= 0f;
            if (broke)
            {
                slot.Clear();
            }
            OnChanged?.Invoke();
            return broke;
        }

        public bool HasIngredients(IngredientAmount[] ingredients)
        {
            if (ingredients == null) return true;
            for (int i = 0; i < ingredients.Length; i++)
            {
                if (ingredients[i].item == null) continue;
                if (CountOf(ingredients[i].item) < ingredients[i].count) return false;
            }
            return true;
        }

        public void SwapSlots(int a, int b)
        {
            if (a < 0 || a >= _slots.Length || b < 0 || b >= _slots.Length || a == b) return;
            ItemStack tmp = _slots[a];
            _slots[a] = _slots[b];
            _slots[b] = tmp;
            OnChanged?.Invoke();
        }

        public int FindFirstSlot(ItemCategory category)
        {
            for (int i = 0; i < _slots.Length; i++)
            {
                if (!_slots[i].IsEmpty && _slots[i].item.category == category) return i;
            }
            return -1;
        }

        public List<ItemStack> ExtractAllForDropPouch()
        {
            var dropped = new List<ItemStack>(_slots.Length);
            for (int i = 0; i < _slots.Length; i++)
            {
                if (!_slots[i].IsEmpty)
                {
                    dropped.Add(_slots[i]);
                    _slots[i].Clear();
                }
            }
            if (dropped.Count > 0)
            {
                OnChanged?.Invoke();
            }
            return dropped;
        }

        public void Clear()
        {
            for (int i = 0; i < _slots.Length; i++) _slots[i].Clear();
            OnChanged?.Invoke();
        }

        public void SetSlotDirect(int index, ItemDataSO item, int count, float durability)
        {
            if (index < 0 || index >= _slots.Length) return;
            if (item == null || count <= 0)
            {
                _slots[index].Clear();
            }
            else
            {
                _slots[index] = new ItemStack
                {
                    item = item,
                    count = count,
                    durability = item.hasDurability ? durability : 0f
                };
            }
        }

        public void NotifyChanged() => OnChanged?.Invoke();
    }
}
