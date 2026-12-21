using UnityEngine;
using UnityEngine.UI;
using EmberIsle.Core;

namespace EmberIsle.UI
{
    public sealed class DiegeticWorldBadgeController : MonoBehaviour
    {
        [SerializeField] private WorldBadgeEventChannelSO _worldBadgeChannel;
        [SerializeField] private Transform _badgeRoot;
        [SerializeField] private RectTransform _badgeRect;
        [SerializeField] private RectTransform _canvasRect;
        [SerializeField] private Canvas _parentCanvas;
        [SerializeField] private GameObject[] _modalRoots;
        [SerializeField] private CanvasGroup _canvasGroup;
        [SerializeField] private Image _accentBar;
        [SerializeField] private Image _progressFill;
        [SerializeField] private GameObject _progressTrack;
        [SerializeField] private Text _titleText;
        [SerializeField] private Text _subtitleText;
        [Header("Campfire 3-Slot Cooking Card")]
        [SerializeField] private GameObject _cookSlotsRowRoot;
        [SerializeField] private Image[] _cookSlotIcons;
        [SerializeField] private Image[] _cookSlotBars;
        [SerializeField] private Text[] _cookSlotLabels;
        [SerializeField] private GameObject _fuelTrackRoot;
        [SerializeField] private Image _fuelFill;
        [SerializeField] private Text _fuelText;

        private Camera _mainCam;
        private WorldBadgeSnapshot _latest;
        private float _targetAlpha;
        private float _currentAlpha;
        private bool _hasBurnWarning;

        private static readonly Color CookingColor = new Color(0.96f, 0.72f, 0.22f, 1f);
        private static readonly Color ReadyColor = new Color(0.20f, 0.85f, 0.56f, 1f);
        private static readonly Color BurnWarnColor = new Color(1.0f, 0.28f, 0.24f, 1f);
        private static readonly Color EmptySlotTint = new Color(0.50f, 0.60f, 0.72f, 0.35f);
        private static readonly Vector2 StandardCardSize = new Vector2(326f, 86f);
        private static readonly Vector2 CookingCardSize = new Vector2(376f, 156f);

        public void Configure(
            WorldBadgeEventChannelSO worldBadgeChannel,
            Transform badgeRoot,
            CanvasGroup canvasGroup,
            Image accentBar,
            Image progressFill,
            GameObject progressTrack,
            Text titleText,
            Text subtitleText,
            RectTransform badgeRect = null,
            RectTransform canvasRect = null,
            Canvas parentCanvas = null,
            GameObject[] modalRoots = null,
            GameObject cookSlotsRowRoot = null,
            Image[] cookSlotIcons = null,
            Image[] cookSlotBars = null,
            Text[] cookSlotLabels = null,
            GameObject fuelTrackRoot = null,
            Image fuelFill = null,
            Text fuelText = null)
        {
            _worldBadgeChannel = worldBadgeChannel;
            _badgeRoot = badgeRoot;
            _badgeRect = badgeRect != null ? badgeRect : (badgeRoot as RectTransform);
            _canvasRect = canvasRect;
            _parentCanvas = parentCanvas;
            _modalRoots = modalRoots;
            _canvasGroup = canvasGroup;
            _accentBar = accentBar;
            _progressFill = progressFill;
            _progressTrack = progressTrack;
            _titleText = titleText;
            _subtitleText = subtitleText;
            _cookSlotsRowRoot = cookSlotsRowRoot;
            _cookSlotIcons = cookSlotIcons;
            _cookSlotBars = cookSlotBars;
            _cookSlotLabels = cookSlotLabels;
            _fuelTrackRoot = fuelTrackRoot;
            _fuelFill = fuelFill;
            _fuelText = fuelText;

            if (_canvasGroup != null) _canvasGroup.alpha = 0f;
        }

        private void Awake()
        {
            _mainCam = Camera.main;
            if (_badgeRect == null && _badgeRoot != null) _badgeRect = _badgeRoot as RectTransform;
        }

        private void OnEnable()
        {
            if (_worldBadgeChannel != null) _worldBadgeChannel.Raised += OnBadgeReceived;
        }

        private void OnDisable()
        {
            if (_worldBadgeChannel != null) _worldBadgeChannel.Raised -= OnBadgeReceived;
        }

        private void OnBadgeReceived(WorldBadgeSnapshot snap)
        {
            _latest = snap;
            _targetAlpha = snap.visible ? 1f : 0f;
            if (!snap.visible) return;

            if (_titleText != null) _titleText.text = snap.title ?? string.Empty;
            if (_subtitleText != null) _subtitleText.text = snap.subtitle ?? string.Empty;
            if (_accentBar != null) _accentBar.color = snap.accentColor;

            bool useCookCard = snap.showCookingSlots && _cookSlotsRowRoot != null;
            if (_badgeRect != null) _badgeRect.sizeDelta = useCookCard ? CookingCardSize : StandardCardSize;
            if (_cookSlotsRowRoot != null) _cookSlotsRowRoot.SetActive(useCookCard);
            if (_fuelTrackRoot != null) _fuelTrackRoot.SetActive(useCookCard);
            if (_progressTrack != null) _progressTrack.SetActive(!useCookCard && snap.showProgress);

            if (useCookCard)
            {
                _hasBurnWarning = snap.slot0.isBurningWarning || snap.slot1.isBurningWarning || snap.slot2.isBurningWarning;
                ApplyCookSlot(0, snap.slot0);
                ApplyCookSlot(1, snap.slot1);
                ApplyCookSlot(2, snap.slot2);
                if (_fuelFill != null) _fuelFill.fillAmount = Mathf.Clamp01(snap.fuelRatio);
                if (_fuelText != null) _fuelText.text = snap.fuelLabel ?? string.Empty;
            }
            else
            {
                _hasBurnWarning = false;
                if (_progressFill != null && snap.showProgress)
                {
                    _progressFill.fillAmount = Mathf.Clamp01(snap.progress);
                    _progressFill.color = snap.accentColor;
                }
            }
        }

        private void ApplyCookSlot(int idx, WorldBadgeCookSlot slot)
        {
            if (_cookSlotIcons != null && idx < _cookSlotIcons.Length && _cookSlotIcons[idx] != null)
            {
                Image ic = _cookSlotIcons[idx];
                ic.preserveAspect = true;
                bool hasSprite = slot.occupied && slot.item != null && slot.item.icon != null;
                ic.enabled = hasSprite;
                if (hasSprite)
                {
                    ic.sprite = slot.item.icon;
                    ic.color = Color.white;
                }
                else
                {
                    ic.color = EmptySlotTint;
                }
            }

            if (_cookSlotBars != null && idx < _cookSlotBars.Length && _cookSlotBars[idx] != null)
            {
                Image bar = _cookSlotBars[idx];
                bar.fillAmount = slot.occupied ? Mathf.Clamp01(slot.progress) : 0f;
                bar.color = !slot.occupied
                    ? EmptySlotTint
                    : (slot.isBurningWarning ? BurnWarnColor : (slot.isReady ? ReadyColor : CookingColor));
            }

            if (_cookSlotLabels != null && idx < _cookSlotLabels.Length && _cookSlotLabels[idx] != null)
            {
                Text lbl = _cookSlotLabels[idx];
                if (!slot.occupied)
                {
                    lbl.text = "EMPTY";
                    lbl.color = new Color(0.56f, 0.66f, 0.76f, 0.72f);
                }
                else if (slot.isBurningWarning)
                {
                    lbl.text = "!BURN";
                    lbl.color = BurnWarnColor;
                }
                else if (slot.isReady)
                {
                    lbl.text = "READY!";
                    lbl.color = ReadyColor;
                }
                else
                {
                    lbl.text = $"{Mathf.RoundToInt(slot.progress * 100f)}%";
                    lbl.color = CookingColor;
                }
            }
        }

        private bool IsAnyModalOpen()
        {
            if (_modalRoots == null) return false;
            for (int i = 0; i < _modalRoots.Length; i++)
            {
                if (_modalRoots[i] != null && _modalRoots[i].activeInHierarchy) return true;
            }
            return false;
        }

        private void LateUpdate()
        {
            if (_canvasGroup == null) return;
            if (_mainCam == null) _mainCam = Camera.main;

            float desiredAlpha = 0f;
            if (_latest.visible && _mainCam != null && !IsAnyModalOpen())
            {
                float dist = Vector3.Distance(_mainCam.transform.position, _latest.worldPosition);
                float distFade = 1f - Mathf.Clamp01((dist - 6.0f) / 5.0f);

                if (_badgeRect != null && _canvasRect != null)
                {
                    Vector3 screenPos = _mainCam.WorldToScreenPoint(_latest.worldPosition);
                    if (screenPos.z > 0.15f && distFade > 0.01f)
                    {
                        Camera camForUi = (_parentCanvas != null && _parentCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
                            ? (_parentCanvas.worldCamera != null ? _parentCanvas.worldCamera : _mainCam)
                            : null;
                        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, screenPos, camForUi, out Vector2 localPt))
                        {
                            Rect cr = _canvasRect.rect;
                            float halfW = cr.width * 0.5f;
                            float halfH = cr.height * 0.5f;
                            localPt.x = Mathf.Clamp(localPt.x, -halfW + 175f, halfW - 175f);
                            localPt.y = Mathf.Clamp(localPt.y, -halfH + 175f, halfH - 135f);
                            if (_currentAlpha < 0.05f)
                            {
                                _badgeRect.anchoredPosition = localPt;
                            }
                            else
                            {
                                _badgeRect.anchoredPosition = Vector2.Lerp(_badgeRect.anchoredPosition, localPt, Time.unscaledDeltaTime * 18f);
                            }
                            desiredAlpha = _targetAlpha * distFade;
                        }
                    }
                }
                else if (_badgeRoot != null)
                {
                    _badgeRoot.position = Vector3.Lerp(_badgeRoot.position, _latest.worldPosition, Time.unscaledDeltaTime * 16f);
                    Vector3 lookDir = _badgeRoot.position - _mainCam.transform.position;
                    if (lookDir.sqrMagnitude > 0.001f)
                    {
                        _badgeRoot.rotation = Quaternion.LookRotation(lookDir.normalized, Vector3.up);
                    }
                    desiredAlpha = _targetAlpha * distFade;
                }
            }

            _currentAlpha = Mathf.MoveTowards(_currentAlpha, desiredAlpha, Time.unscaledDeltaTime * 8f);
            _canvasGroup.alpha = _currentAlpha;

            if (_hasBurnWarning && _currentAlpha > 0.05f && _cookSlotBars != null)
            {
                float pulse = 0.55f + Mathf.PingPong(Time.unscaledTime * 5.2f, 0.45f);
                Color warn = BurnWarnColor;
                warn.a = pulse;
                if (_latest.slot0.isBurningWarning && _cookSlotBars.Length > 0 && _cookSlotBars[0] != null) _cookSlotBars[0].color = warn;
                if (_latest.slot1.isBurningWarning && _cookSlotBars.Length > 1 && _cookSlotBars[1] != null) _cookSlotBars[1].color = warn;
                if (_latest.slot2.isBurningWarning && _cookSlotBars.Length > 2 && _cookSlotBars[2] != null) _cookSlotBars[2].color = warn;
            }
        }
    }
}
