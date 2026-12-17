using System;
using UnityEngine;

namespace EmberIsle.Core
{
    [CreateAssetMenu(menuName = "EmberIsle/Events/Item Event Channel", fileName = "Ev_Item")]
    public sealed class ItemEventChannelSO : ScriptableObject
    {
        public event Action<ItemDataSO> Raised;
        public void Raise(ItemDataSO item) => Raised?.Invoke(item);
    }
}
