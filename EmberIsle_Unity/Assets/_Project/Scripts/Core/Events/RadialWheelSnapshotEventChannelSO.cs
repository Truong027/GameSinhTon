using System;
using UnityEngine;

namespace EmberIsle.Core
{
    [CreateAssetMenu(menuName = "EmberIsle/Events/Radial Wheel Snapshot Event Channel", fileName = "Ev_RadialWheelSnapshot")]
    public sealed class RadialWheelSnapshotEventChannelSO : ScriptableObject
    {
        public event Action<RadialWheelSnapshot> Raised;
        public void Raise(RadialWheelSnapshot snapshot) => Raised?.Invoke(snapshot);
    }
}
