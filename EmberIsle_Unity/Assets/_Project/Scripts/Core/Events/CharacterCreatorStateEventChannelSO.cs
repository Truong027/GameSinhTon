using System;
using UnityEngine;

namespace EmberIsle.Core
{
    [Serializable]
    public struct CharacterCreatorState
    {
        public bool isOpen;
        public string modeDisplayName;
        public bool isFirstTimeRun;
        public CharacterAppearanceData initialAppearance;
    }

    [CreateAssetMenu(menuName = "EmberIsle/Events/Character Creator State Event Channel", fileName = "Ev_CharacterCreatorState")]
    public sealed class CharacterCreatorStateEventChannelSO : ScriptableObject
    {
        public event Action<CharacterCreatorState> Raised;
        public void Raise(CharacterCreatorState state) => Raised?.Invoke(state);
    }
}
