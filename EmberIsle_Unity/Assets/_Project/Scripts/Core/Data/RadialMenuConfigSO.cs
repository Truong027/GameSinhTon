using UnityEngine;

namespace EmberIsle.Core
{
    [CreateAssetMenu(menuName = "EmberIsle/Config/Radial Menu Config", fileName = "Config_RadialMenu")]
    public sealed class RadialMenuConfigSO : ScriptableObject
    {
        public float wheelRadius = 168f;
        public float centerDeadzone = 38f;
        public float hoverScale = 1.12f;
        public float fadeSpeed = 16f;
        public Color wedgeIdleColor = new Color(0.06f, 0.095f, 0.145f, 0.88f);
        public Color wedgeHoverColor = new Color(0.96f, 0.62f, 0.14f, 0.42f);
        public Color wedgeActiveColor = new Color(0.24f, 0.18f, 0.10f, 0.94f);
        public Color hubBgColor = new Color(0.035f, 0.055f, 0.086f, 0.94f);
    }
}
