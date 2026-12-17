using System;
using UnityEngine;

namespace EmberIsle.Core
{
    [CreateAssetMenu(menuName = "EmberIsle/Events/Int Event Channel", fileName = "Ev_Int")]
    public sealed class IntEventChannelSO : ScriptableObject
    {
        public event Action<int> Raised;
        public void Raise(int value) => Raised?.Invoke(value);
    }
}
