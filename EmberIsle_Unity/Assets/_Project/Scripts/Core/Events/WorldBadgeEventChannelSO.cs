using System;
using UnityEngine;

namespace EmberIsle.Core
{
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
    }

    [CreateAssetMenu(menuName = "EmberIsle/Events/World Badge Event Channel", fileName = "Ev_WorldBadge")]
    public sealed class WorldBadgeEventChannelSO : ScriptableObject
    {
        public event Action<WorldBadgeSnapshot> Raised;
        public void Raise(WorldBadgeSnapshot snapshot) => Raised?.Invoke(snapshot);
    }
}
