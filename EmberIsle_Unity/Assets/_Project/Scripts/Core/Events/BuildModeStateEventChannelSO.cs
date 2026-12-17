using System;
using UnityEngine;

namespace EmberIsle.Core
{
    [Serializable]
    public sealed class BuildModeStateSnapshot
    {
        public bool isActive;
        public int selectedIndex;
        public BuildPieceDataSO[] pieces = Array.Empty<BuildPieceDataSO>();
        public bool freeBuildCost;
        public float buildCostMultiplier = 1f;
    }

    [CreateAssetMenu(menuName = "EmberIsle/Events/Build Mode State Event Channel", fileName = "Ev_BuildModeState")]
    public sealed class BuildModeStateEventChannelSO : ScriptableObject
    {
        public event Action<BuildModeStateSnapshot> Raised;
        public void Raise(BuildModeStateSnapshot snapshot) => Raised?.Invoke(snapshot);
    }
}
