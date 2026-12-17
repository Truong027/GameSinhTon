using System;
using UnityEngine;

namespace EmberIsle.Core
{
    [CreateAssetMenu(menuName = "EmberIsle/Events/Time Event Channel", fileName = "Ev_Time")]
    public sealed class TimeEventChannelSO : ScriptableObject
    {
        public event Action<TimeSnapshot> Raised;
        public void Raise(TimeSnapshot snapshot) => Raised?.Invoke(snapshot);
    }
}
