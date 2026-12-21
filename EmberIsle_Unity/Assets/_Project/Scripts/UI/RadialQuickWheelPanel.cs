using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using EmberIsle.Core;

namespace EmberIsle.UI
{
    /// <summary>
    /// Pure SO Event-Channel Radial Quick-Wheel Menu (zero Gameplay assembly references).
    /// Supports Mouse, Keyboard (V hold), and Gamepad (LB hold + Right Stick).
    /// </summary>
    public sealed class RadialQuickWheelPanel : MonoBehaviour
    {
        [Header("Config & Event Channels (Pure SO)")]
        [SerializeField] private RadialMenuConfigSO _config;
        [SerializeField] private RadialWheelSnapshotEventChannelSO _snapshotEvent;
        [SerializeField] private RadialWheelSelectionEventChannelSO _selectionEvent;

        [Header("Root & Hub")]
        [SerializeField] private GameObject _root;
        [SerializeField] private CanvasGroup _canvasGroup;
        [SerializeField] private Text _ringTitleText;
        [SerializeField] private Text _switchHintText;
        [SerializeField] private Image _hubIcon;
        [SerializeField] private Text _hubTitleText;
        [SerializeField] private Text _hubSubText;
        [SerializeField] private Button _switchRingButton;

        [Header("8 Wedges")]
        [SerializeField] private RectTransform[] _wedgeRoots;
        [SerializeField] private Image[] _wedgeBgs;
        [SerializeField] private Image[] _wedgeIcons;
        [SerializeField] private Text[] _wedgeLabels;
        [SerializeField] private Text[] _wedgeBadges;
        [SerializeField] private Button[] _wedgeButtons;

        private RadialWheelSnapshot _latest;
        private bool _isOpen;
        private int _hoveredWedge = -1;
        private float _alpha;
        private bool _hoverLockedByTest;

        public bool IsOpen => _isOpen;
        public int HoveredWedge => _hoveredWedge;

        public void Configure(
            RadialMenuConfigSO config,
            RadialWheelSnapshotEventChannelSO snapshotEvent,
            RadialWheelSelectionEventChannelSO selectionEvent,
            GameObject root,
            CanvasGroup canvasGroup,
            Text ringTitleText,
            Text switchHintText,
            Image hubIcon,
            Text hubTitleText,
            Text hubSubText,
            Button switchRingButton,
            RectTransform[] wedgeRoots,
            Image[] wedgeBgs,
            Image[] wedgeIcons,
            Text[] wedgeLabels,
            Text[] wedgeBadges,
            Button[] wedgeButtons)
        {
            _config = config;
            _snapshotEvent = snapshotEvent;
            _selectionEvent = selectionEvent;
            _root = root;
            _canvasGroup = canvasGroup;
            _ringTitleText = ringTitleText;
            _switchHintText = switchHintText;
            _hubIcon = hubIcon;
            _hubTitleText = hubTitleText;
            _hubSubText = hubSubText;
            _switchRingButton = switchRingButton;
            _wedgeRoots = wedgeRoots;
            _wedgeBgs = wedgeBgs;
            _wedgeIcons = wedgeIcons;
            _wedgeLabels = wedgeLabels;
            _wedgeBadges = wedgeBadges;
            _wedgeButtons = wedgeButtons;
        }

        private void Awake()
        {
            if (_switchRingButton != null)
            {
                _switchRingButton.onClick.AddListener(() =>
                {
                    _selectionEvent?.Raise(new RadialWheelSelection { switchRingOnly = true });
                });
            }
            if (_wedgeButtons != null)
            {
                for (int i = 0; i < _wedgeButtons.Length; i++)
                {
                    int idx = i;
                    if (_wedgeButtons[i] != null)
                    {
                        _wedgeButtons[i].onClick.AddListener(() => EmitWedgeSelection(idx));
                    }
                }
            }
            if (_canvasGroup != null) _canvasGroup.alpha = 0f;
            if (_root != null) _root.SetActive(false);
        }

        private void OnEnable()
        {
            if (_snapshotEvent != null) _snapshotEvent.Raised += HandleSnapshot;
        }

        private void OnDisable()
        {
            if (_snapshotEvent != null) _snapshotEvent.Raised -= HandleSnapshot;
        }

        private void HandleSnapshot(RadialWheelSnapshot snap)
        {
            if (snap == null) return;
            bool wasOpen = _isOpen;
            _latest = snap;
            _isOpen = snap.isOpen;

            if (_isOpen)
            {
                if (_root != null && !_root.activeSelf) _root.SetActive(true);
                _hoverLockedByTest = false;
                if (!wasOpen) _hoveredWedge = FindSelectedWedgeIndex(snap);
                if (_ringTitleText != null) _ringTitleText.text = snap.ringTitle ?? string.Empty;
                if (_switchHintText != null) _switchHintText.text = snap.switchHint ?? string.Empty;
                RefreshWedgesVisual();
                RefreshHubTooltip();
            }
            else if (wasOpen)
            {
                if (_hoveredWedge >= 0) EmitWedgeSelection(_hoveredWedge);
                _hoveredWedge = -1;
                _hoverLockedByTest = false;
            }
        }

        public void SetHoveredWedgeForTest(int idx)
        {
            _hoverLockedByTest = idx >= 0;
            _hoveredWedge = Mathf.Clamp(idx, -1, 7);
            RefreshWedgesVisual();
            RefreshHubTooltip();
        }

        private void EmitWedgeSelection(int wedgeIdx)
        {
            if (_latest == null || _latest.entries == null || wedgeIdx < 0 || wedgeIdx >= _latest.entries.Length) return;
            RadialWheelEntry e = _latest.entries[wedgeIdx];
            if (e.actionIndex < 0) return;
            _selectionEvent?.Raise(new RadialWheelSelection
            {
                ringMode = _latest.ringMode,
                wedgeIndex = wedgeIdx,
                actionIndex = e.actionIndex,
                switchRingOnly = false,
                cancel = false
            });
        }

        private void Update()
        {
            if (_canvasGroup == null && _root == null) return;
            float dt = Time.unscaledDeltaTime;
            float fadeSpd = _config != null ? _config.fadeSpeed : 16f;
            float targetAlpha = _isOpen ? 1f : 0f;
            _alpha = Mathf.MoveTowards(_alpha, targetAlpha, dt * fadeSpd);

            if (_canvasGroup != null) _canvasGroup.alpha = _alpha;
            if (!_isOpen && _alpha <= 0.01f && _root != null && _root.activeSelf)
            {
                _root.SetActive(false);
                return;
            }
            if (!_isOpen) return;

            if (!_hoverLockedByTest)
            {
                int newHover = ComputeHoveredWedge();
                if (newHover >= 0 && newHover != _hoveredWedge)
                {
                    _hoveredWedge = newHover;
                    RefreshWedgesVisual();
                    RefreshHubTooltip();
                }
            }

            float targetHoverScale = _config != null ? _config.hoverScale : 1.12f;
            if (_wedgeRoots != null)
            {
                float lerpK = Mathf.Clamp01(dt * 18f);
                for (int i = 0; i < _wedgeRoots.Length; i++)
                {
                    RectTransform rt = _wedgeRoots[i];
                    if (rt == null) continue;
                    float ts = i == _hoveredWedge ? targetHoverScale : 1.0f;
                    float cur = rt.localScale.x;
                    float next = Mathf.Lerp(cur, ts, lerpK);
                    if (Mathf.Abs(next - cur) > 0.0005f)
                    {
                        rt.localScale = new Vector3(next, next, 1f);
                    }
                }
            }
        }

        private int ComputeHoveredWedge()
        {
            Vector2 dir = Vector2.zero;
            Gamepad pad = Gamepad.current;
            if (pad != null)
            {
                Vector2 rs = pad.rightStick.ReadValue();
                if (rs.sqrMagnitude > 0.12f) dir = rs;
            }
            if (dir.sqrMagnitude < 0.01f && Mouse.current != null)
            {
                Vector2 center = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
                Vector2 delta = Mouse.current.position.ReadValue() - center;
                float dead = _config != null ? _config.centerDeadzone : 38f;
                if (delta.sqrMagnitude >= dead * dead) dir = delta;
            }
            if (dir.sqrMagnitude < 0.01f) return -1;

            // Angle 0 at top (+Y), moving clockwise through 8 wedges
            float angleDeg = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
            if (angleDeg < 0f) angleDeg += 360f;
            return Mathf.FloorToInt((angleDeg + 22.5f) / 45f) % 8;
        }

        private void RefreshWedgesVisual()
        {
            if (_latest == null || _latest.entries == null) return;
            Color idleCol = _config != null ? _config.wedgeIdleColor : new Color(0.06f, 0.095f, 0.145f, 0.88f);
            Color hoverCol = _config != null ? _config.wedgeHoverColor : new Color(0.96f, 0.62f, 0.14f, 0.42f);
            Color activeCol = _config != null ? _config.wedgeActiveColor : new Color(0.24f, 0.18f, 0.10f, 0.94f);

            int n = Mathf.Min(8, _latest.entries.Length);
            for (int i = 0; i < n; i++)
            {
                RadialWheelEntry e = _latest.entries[i];
                bool hover = i == _hoveredWedge;
                if (_wedgeBgs != null && i < _wedgeBgs.Length && _wedgeBgs[i] != null)
                {
                    _wedgeBgs[i].color = hover ? hoverCol : (e.isSelected ? activeCol : idleCol);
                }
                if (_wedgeIcons != null && i < _wedgeIcons.Length && _wedgeIcons[i] != null)
                {
                    bool hasIcon = e.icon != null;
                    _wedgeIcons[i].enabled = hasIcon;
                    if (hasIcon)
                    {
                        _wedgeIcons[i].sprite = e.icon;
                        _wedgeIcons[i].color = e.isOccupied ? Color.white : new Color(0.6f, 0.7f, 0.8f, 0.4f);
                    }
                }
                if (_wedgeLabels != null && i < _wedgeLabels.Length && _wedgeLabels[i] != null)
                {
                    _wedgeLabels[i].text = ShortLabel(e.title);
                    _wedgeLabels[i].color = e.isOccupied ? (hover ? new Color(1f, 0.90f, 0.56f) : Color.white) : new Color(0.54f, 0.64f, 0.74f, 0.75f);
                }
                if (_wedgeBadges != null && i < _wedgeBadges.Length && _wedgeBadges[i] != null)
                {
                    if (_latest.ringMode == RadialWheelRingMode.HotbarTools)
                    {
                        _wedgeBadges[i].text = e.stackCount > 1 ? $"x{e.stackCount}" : $"{i + 1}";
                    }
                    else
                    {
                        _wedgeBadges[i].text = e.isOccupied ? (e.isAffordable ? "✓" : "!") : string.Empty;
                        _wedgeBadges[i].color = e.isAffordable ? new Color(0.20f, 0.83f, 0.60f) : new Color(0.97f, 0.44f, 0.44f);
                    }
                }
            }
        }

        private void RefreshHubTooltip()
        {
            if (_latest == null || _latest.entries == null) return;
            if (_hoveredWedge < 0 || _hoveredWedge >= _latest.entries.Length)
            {
                if (_hubIcon != null) _hubIcon.enabled = false;
                if (_hubTitleText != null) _hubTitleText.text = _latest.ringMode == RadialWheelRingMode.HotbarTools ? "HOTBAR" : "BUILD";
                if (_hubSubText != null) _hubSubText.text = "Aim & release V";
                return;
            }
            RadialWheelEntry e = _latest.entries[_hoveredWedge];
            if (_hubIcon != null)
            {
                _hubIcon.enabled = e.icon != null;
                if (e.icon != null)
                {
                    _hubIcon.sprite = e.icon;
                    _hubIcon.color = Color.white;
                }
            }
            if (_hubTitleText != null) _hubTitleText.text = e.title ?? string.Empty;
            if (_hubSubText != null)
            {
                _hubSubText.text = e.subtitle ?? string.Empty;
                _hubSubText.color = e.isAffordable ? new Color(0.84f, 0.92f, 0.98f) : new Color(0.98f, 0.56f, 0.52f);
            }
        }

        private static int FindSelectedWedgeIndex(RadialWheelSnapshot snap)
        {
            if (snap.entries == null) return -1;
            for (int i = 0; i < snap.entries.Length; i++)
            {
                if (snap.entries[i].isSelected) return i;
            }
            return -1;
        }

        private static string ShortLabel(string full)
        {
            if (string.IsNullOrEmpty(full)) return string.Empty;
            return full.Length <= 11 ? full : full.Substring(0, 10) + "…";
        }
    }
}
