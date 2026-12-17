using System;
using UnityEngine;

namespace EmberIsle.Core
{
    [CreateAssetMenu(menuName = "EmberIsle/Events/Narrative Event Channel", fileName = "Ev_Narrative")]
    public sealed class NarrativeEventChannelSO : ScriptableObject
    {
        public event Action<NarrativePayload> Raised;
        public void Raise(NarrativePayload payload) => Raised?.Invoke(payload);
    }
}
