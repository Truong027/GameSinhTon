using System;
using UnityEngine;

namespace EmberIsle.Core
{
    [CreateAssetMenu(menuName = "EmberIsle/Events/Graphics Settings Snapshot Event Channel", fileName = "Ev_GraphicsSettingsSnapshot")]
    public sealed class GraphicsSettingsSnapshotEventChannelSO : ScriptableObject
    {
        public event Action<GraphicsSettingsSnapshot> Raised;
        public void Raise(GraphicsSettingsSnapshot snapshot) => Raised?.Invoke(snapshot);
    }
}
