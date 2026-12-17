using System;
using UnityEngine;

namespace EmberIsle.Core
{
    [CreateAssetMenu(menuName = "EmberIsle/Events/Character Profile Event Channel", fileName = "Ev_CharacterProfile")]
    public sealed class CharacterProfileEventChannelSO : ScriptableObject
    {
        public event Action<CharacterAppearanceData> Raised;
        public void Raise(CharacterAppearanceData data) => Raised?.Invoke(data);
    }
}
