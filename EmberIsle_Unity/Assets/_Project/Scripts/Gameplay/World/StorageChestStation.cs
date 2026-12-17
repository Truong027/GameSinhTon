using System.Collections.Generic;
using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Gameplay
{
    public sealed class StorageChestStation : MonoBehaviour, IInteractable
    {
        private readonly List<ItemStack> _stored = new List<ItemStack>(12);

        public string GetPromptLabel(IItemCollector collector)
        {
            ItemDataSO held = collector?.ActiveHeldItem;
            return held != null ? $"Store {held.displayName} in Chest" : $"Retrieve Item ({_stored.Count} stored)";
        }

        public string GetPromptSubLabel(IItemCollector collector) => $"Chest Contents: {_stored.Count} stacks";
        public bool CanInteract(IItemCollector collector) => collector != null && (collector.ActiveHeldItem != null || _stored.Count > 0);

        public void Interact(IItemCollector collector)
        {
            if (collector == null) return;
            ItemDataSO held = collector.ActiveHeldItem;
            if (held != null && collector.TryConsumeActiveItem(1))
            {
                _stored.Add(new ItemStack { item = held, count = 1, durability = held.maxDurability });
                return;
            }

            if (_stored.Count > 0)
            {
                int last = _stored.Count - 1;
                ItemStack stack = _stored[last];
                if (collector.TryAddItem(stack.item, stack.count, stack.durability))
                {
                    _stored.RemoveAt(last);
                }
            }
        }
    }
}
