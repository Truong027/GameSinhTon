using System;
using UnityEngine;

namespace EmberIsle.Core
{
    public enum ToastKind
    {
        Pickup = 0,
        Crafted = 1,
        Harvest = 2,
        CaughtFish = 3,
        Built = 4
    }

    [Serializable]
    public struct ItemToastPayload
    {
        public ItemDataSO item;
        public string title;
        public string subtitle;
        public ToastKind kind;
    }

    [CreateAssetMenu(menuName = "EmberIsle/Events/Item Toast Event Channel", fileName = "Ev_ItemToast")]
    public sealed class ItemToastEventChannelSO : ScriptableObject
    {
        public event Action<ItemToastPayload> Raised;
        public void Raise(ItemToastPayload payload) => Raised?.Invoke(payload);
    }
}
