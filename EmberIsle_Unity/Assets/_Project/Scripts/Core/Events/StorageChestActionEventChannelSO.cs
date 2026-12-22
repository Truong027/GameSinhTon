using System;
using UnityEngine;

namespace EmberIsle.Core
{
    [CreateAssetMenu(menuName = "EmberIsle/Events/Storage Chest Action Event Channel", fileName = "Ev_ChestAction")]
    public sealed class StorageChestActionEventChannelSO : ScriptableObject
    {
        public event Action<StorageChestAction> Raised;
        public void Raise(StorageChestAction action) => Raised?.Invoke(action);
    }
}
