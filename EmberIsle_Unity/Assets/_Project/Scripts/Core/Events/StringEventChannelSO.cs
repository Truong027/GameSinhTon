using System;
using UnityEngine;

namespace EmberIsle.Core
{
    [CreateAssetMenu(menuName = "EmberIsle/Events/String Event Channel", fileName = "Ev_String")]
    public sealed class StringEventChannelSO : ScriptableObject
    {
        public event Action<string> Raised;
        public void Raise(string value) => Raised?.Invoke(value);
    }
}
