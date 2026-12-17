using System;
using UnityEngine;

namespace EmberIsle.Core
{
    [CreateAssetMenu(menuName = "EmberIsle/Events/Vitals Event Channel", fileName = "Ev_Vitals")]
    public sealed class VitalsEventChannelSO : ScriptableObject
    {
        public event Action<VitalsSnapshot> Raised;
        public void Raise(VitalsSnapshot snapshot) => Raised?.Invoke(snapshot);
    }
}
