using System;
using UnityEngine;

namespace EmberIsle.Core
{
    [Serializable]
    public struct WorldBadgeCookSlot
    {
        public bool occupied;
        public ItemDataSO item;
        public float progress;
        public bool isReady;
        public bool isBurningWarning;
    }

    [Serializable]
    public struct WorldBadgeSnapshot
    {
        public bool visible;
        public Vector3 worldPosition;
        public string title;
        public string subtitle;
        public float progress;
        public bool showProgress;
        public Color accentColor;
        public bool showCookingSlots;
        public WorldBadgeCookSlot slot0;
        public WorldBadgeCookSlot slot1;
        public WorldBadgeCookSlot slot2;
        public float fuelRatio;
        public string fuelLabel;
    }

    [CreateAssetMenu(menuName = "EmberIsle/Events/World Badge Event Channel", fileName = "Ev_WorldBadge")]
    public sealed class WorldBadgeEventChannelSO : ScriptableObject
    {
        public event Action<WorldBadgeSnapshot> Raised;
        public void Raise(WorldBadgeSnapshot snapshot) => Raised?.Invoke(snapshot);
    }
}
