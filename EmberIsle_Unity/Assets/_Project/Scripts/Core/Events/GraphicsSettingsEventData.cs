using System;

namespace EmberIsle.Core
{
    public enum GraphicsSettingsActionKind
    {
        OpenPanel = 0,
        ClosePanel = 1,
        ApplySettings = 2,
        ResetAutoDetect = 3
    }

    [Serializable]
    public struct GraphicsSettingsAction
    {
        public GraphicsSettingsActionKind kind;
        public GraphicsSettingsData data;
    }

    [Serializable]
    public sealed class GraphicsSettingsSnapshot
    {
        public bool isOpen;
        public GraphicsSettingsData current;
        public GraphicsQualityPreset hardwareRecommended;
        public string hardwareSummary;
        public string statusMessage;
    }
}
