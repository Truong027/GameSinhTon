using System;
using UnityEngine;

namespace EmberIsle.Core
{
    [CreateAssetMenu(menuName = "EmberIsle/Events/Float Event Channel", fileName = "Ev_Float")]
    public sealed class FloatEventChannelSO : ScriptableObject
    {
        public event Action<float> Raised;
        public void Raise(float value) => Raised?.Invoke(value);
    }
}
