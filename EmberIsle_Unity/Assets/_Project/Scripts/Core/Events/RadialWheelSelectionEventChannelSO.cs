using System;
using UnityEngine;

namespace EmberIsle.Core
{
    [CreateAssetMenu(menuName = "EmberIsle/Events/Radial Wheel Selection Event Channel", fileName = "Ev_RadialWheelSelection")]
    public sealed class RadialWheelSelectionEventChannelSO : ScriptableObject
    {
        public event Action<RadialWheelSelection> Raised;
        public void Raise(RadialWheelSelection selection) => Raised?.Invoke(selection);
    }
}
