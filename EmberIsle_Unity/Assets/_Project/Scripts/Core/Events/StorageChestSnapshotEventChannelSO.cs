using System;
using UnityEngine;

namespace EmberIsle.Core
{
    [CreateAssetMenu(menuName = "EmberIsle/Events/Storage Chest Snapshot Event Channel", fileName = "Ev_ChestSnapshot")]
    public sealed class StorageChestSnapshotEventChannelSO : ScriptableObject
    {
        public event Action<StorageChestSnapshot> Raised;
        public void Raise(StorageChestSnapshot snapshot) => Raised?.Invoke(snapshot);
    }
}
