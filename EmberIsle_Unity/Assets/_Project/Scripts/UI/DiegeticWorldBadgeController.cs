using UnityEngine;
using UnityEngine.UI;
using EmberIsle.Core;

namespace EmberIsle.UI
{
    public sealed class DiegeticWorldBadgeController : MonoBehaviour
    {
        [SerializeField] private WorldBadgeEventChannelSO _worldBadgeChannel;
        [SerializeField] private Transform _badgeRoot;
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
            Text subtitleText)
        {
            _worldBadgeChannel = worldBadgeChannel;
            _badgeRoot = badgeRoot;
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

        private void LateUpdate()
        {
            if (_badgeRoot == null || _canvasGroup == null) return;
            if (_mainCam == null) _mainCam = Camera.main;

            float distFade = 1f;
            if (_latest.visible && _mainCam != null)
            {
                float dist = Vector3.Distance(_mainCam.transform.position, _latest.worldPosition);
                distFade = 1f - Mathf.Clamp01((dist - 5.0f) / 4.0f);
                _badgeRoot.position = Vector3.Lerp(_badgeRoot.position, _latest.worldPosition, Time.unscaledDeltaTime * 16f);
                Vector3 lookDir = _badgeRoot.position - _mainCam.transform.position;
                if (lookDir.sqrMagnitude > 0.001f)
                {
                    _badgeRoot.rotation = Quaternion.LookRotation(lookDir.normalized, Vector3.up);
                }
            }

            _currentAlpha = Mathf.MoveTowards(_currentAlpha, _targetAlpha * distFade, Time.unscaledDeltaTime * 7f);
            _canvasGroup.alpha = _currentAlpha;
        }
    }
}
