using System;
using UnityEngine;

namespace EmberIsle.Core
{
    public enum RadialWheelRingMode
    {
        HotbarTools = 0,
        BuildPiecesPage1 = 1,
        BuildPiecesPage2 = 2
    }

    [Serializable]
    public struct RadialWheelEntry
    {
        public int actionIndex;
        public string title;
        public string subtitle;
        public Sprite icon;
        public Color accentColor;
        public bool isOccupied;
        public bool isSelected;
        public bool isAffordable;
        public float durabilityRatio;
        public int stackCount;
    }

    [Serializable]
    public sealed class RadialWheelSnapshot
    {
        public bool isOpen;
        public RadialWheelRingMode ringMode;
        public string ringTitle;
        public string switchHint;
        public RadialWheelEntry[] entries = new RadialWheelEntry[8];
    }

    [Serializable]
    public struct RadialWheelSelection
    {
        public RadialWheelRingMode ringMode;
        public int wedgeIndex;
        public int actionIndex;
        public bool switchRingOnly;
        public bool cancel;
    }
}
