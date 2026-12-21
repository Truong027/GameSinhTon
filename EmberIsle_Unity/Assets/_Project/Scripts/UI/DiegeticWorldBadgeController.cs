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

        private Camera _mainCam;
        private WorldBadgeSnapshot _latest;
        private float _targetAlpha;
        private float _currentAlpha;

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
            GameObject[] modalRoots = null)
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
            if (_progressTrack != null) _progressTrack.SetActive(snap.showProgress);
            if (_progressFill != null && snap.showProgress)
            {
                _progressFill.fillAmount = Mathf.Clamp01(snap.progress);
                _progressFill.color = snap.accentColor;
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
        }
    }
}
