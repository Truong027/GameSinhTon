using UnityEngine;
using UnityEngine.UI;
using EmberIsle.Core;

namespace EmberIsle.UI
{
    public sealed class BloodMoonAlertBanner : MonoBehaviour
    {
        [SerializeField] private TimeEventChannelSO _timeEvent;
        [SerializeField] private RectTransform _bannerRect;
        [SerializeField] private CanvasGroup _bannerGroup;
        [SerializeField] private Image _glowTrim;
        [SerializeField] private Text _titleText;
        [SerializeField] private Text _subtitleText;

        private bool _wasBloodMoon;
        private float _alertTimer;

        public void Configure(
            TimeEventChannelSO timeEvent,
            RectTransform bannerRect,
            CanvasGroup bannerGroup,
            Image glowTrim,
            Text titleText,
            Text subtitleText)
        {
            _timeEvent = timeEvent;
            _bannerRect = bannerRect;
            _bannerGroup = bannerGroup;
            _glowTrim = glowTrim;
            _titleText = titleText;
            _subtitleText = subtitleText;
            if (_bannerGroup != null) _bannerGroup.alpha = 0f;
            if (_bannerRect != null) _bannerRect.anchoredPosition = new Vector2(0f, 110f);
        }

        private void OnEnable()
        {
            if (_timeEvent != null) _timeEvent.Raised += OnTimeChanged;
        }

        private void OnDisable()
        {
            if (_timeEvent != null) _timeEvent.Raised -= OnTimeChanged;
        }

        private void OnTimeChanged(TimeSnapshot t)
        {
            if (t.isBloodMoon && !_wasBloodMoon)
            {
                _alertTimer = 4.6f;
                if (_titleText != null) _titleText.text = $"BLOOD MOON RISES — NIGHT {t.dayCount}";
                if (_subtitleText != null) _subtitleText.text = "Shadow Stalkers grow bold! Hold Torches & Guard Campfires";
            }
            _wasBloodMoon = t.isBloodMoon;
        }

        private void Update()
        {
            if (_bannerRect == null || _bannerGroup == null) return;

            if (_alertTimer > 0f)
            {
                _alertTimer -= Time.unscaledDeltaTime;
                _bannerGroup.alpha = Mathf.MoveTowards(_bannerGroup.alpha, 1f, Time.unscaledDeltaTime * 5f);
                _bannerRect.anchoredPosition = Vector2.Lerp(_bannerRect.anchoredPosition, new Vector2(0f, -152f), Time.unscaledDeltaTime * 9f);
                if (_glowTrim != null)
                {
                    float pulse = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 7.5f);
                    _glowTrim.color = new Color(1.0f, 0.22f, 0.16f, pulse);
                }
            }
            else
            {
                _bannerGroup.alpha = Mathf.MoveTowards(_bannerGroup.alpha, 0f, Time.unscaledDeltaTime * 3.5f);
                _bannerRect.anchoredPosition = Vector2.Lerp(_bannerRect.anchoredPosition, new Vector2(0f, 110f), Time.unscaledDeltaTime * 6f);
            }
        }
    }
}
