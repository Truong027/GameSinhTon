using System;
using UnityEngine;

namespace EmberIsle.Core
{
    [CreateAssetMenu(menuName = "EmberIsle/Events/Interaction Prompt Event Channel", fileName = "Ev_InteractPrompt")]
    public sealed class InteractionPromptEventChannelSO : ScriptableObject
    {
        public event Action<InteractionPromptData> Raised;
        public void Raise(InteractionPromptData data) => Raised?.Invoke(data);
    }
}
