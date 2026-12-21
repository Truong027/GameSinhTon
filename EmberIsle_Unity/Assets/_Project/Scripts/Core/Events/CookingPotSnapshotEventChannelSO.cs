using System;
using UnityEngine;

namespace EmberIsle.Core
{
    [CreateAssetMenu(menuName = "EmberIsle/Events/Cooking Pot Snapshot Event Channel", fileName = "Ev_CookingPotSnapshot")]
    public sealed class CookingPotSnapshotEventChannelSO : ScriptableObject
    {
        public event Action<CookingPotSnapshot> Raised;
        public void Raise(CookingPotSnapshot snapshot) => Raised?.Invoke(snapshot);
    }
}
