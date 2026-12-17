using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.UI
{
    public sealed class ContextualHudController : MonoBehaviour
    {
        [SerializeField] private VitalsEventChannelSO _vitalsEvent;
        [SerializeField] private TimeEventChannelSO _timeEvent;
        [SerializeField] private InteractionPromptEventChannelSO _promptEvent;
        [SerializeField] private CanvasGroup[] _contextualGroups;

        private float _revealTimer;
        private float _currentAlpha = 1f;
        private bool _isBloodMoon;
        private bool _isPromptVisible;
        private bool _vitalsAlert;

        public void Configure(
            VitalsEventChannelSO vitalsEvent,
            TimeEventChannelSO timeEvent,
            InteractionPromptEventChannelSO promptEvent,
            CanvasGroup[] contextualGroups)
        {
            _vitalsEvent = vitalsEvent;
            _timeEvent = timeEvent;
            _promptEvent = promptEvent;
            _contextualGroups = contextualGroups;
        }

        private void OnEnable()
        {
            if (_vitalsEvent != null) _vitalsEvent.Raised += OnVitals;
            if (_timeEvent != null) _timeEvent.Raised += OnTime;
            if (_promptEvent != null) _promptEvent.Raised += OnPrompt;
        }

        private void OnDisable()
        {
            if (_vitalsEvent != null) _vitalsEvent.Raised -= OnVitals;
            if (_timeEvent != null) _timeEvent.Raised -= OnTime;
            if (_promptEvent != null) _promptEvent.Raised -= OnPrompt;
        }

        private void OnVitals(VitalsSnapshot s)
        {
            float hpRatio = s.maxHp > 0.01f ? s.hp / s.maxHp : 1f;
            float stamRatio = s.maxStamina > 0.01f ? s.stamina / s.maxStamina : 1f;
            float thirstRatio = s.maxThirst > 0.01f ? s.thirst / s.maxThirst : 1f;
            float warmthRatio = s.maxWarmth > 0.01f ? s.warmth / s.maxWarmth : 1f;

            bool needsAttention = hpRatio < 0.95f || stamRatio < 0.95f || thirstRatio < 0.70f || warmthRatio < 0.60f;
            _vitalsAlert = needsAttention;
            if (needsAttention) _revealTimer = 3.5f;
        }

        private void OnTime(TimeSnapshot t)
        {
            _isBloodMoon = t.isBloodMoon;
            if (_isBloodMoon) _revealTimer = 3.5f;
        }

        private void OnPrompt(InteractionPromptData p)
        {
            _isPromptVisible = p.visible;
            if (p.visible) _revealTimer = 2.5f;
        }

        private void Update()
        {
            if (_contextualGroups == null || _contextualGroups.Length == 0) return;

            if (_revealTimer > 0f) _revealTimer = Mathf.Max(0f, _revealTimer - Time.unscaledDeltaTime);

            bool shouldShowFull = _vitalsAlert || _isBloodMoon || _isPromptVisible || _revealTimer > 0f;
            float targetAlpha = shouldShowFull ? 1.0f : 0.84f;
            _currentAlpha = Mathf.MoveTowards(_currentAlpha, targetAlpha, Time.unscaledDeltaTime * 2.6f);

            for (int i = 0; i < _contextualGroups.Length; i++)
            {
                if (_contextualGroups[i] != null)
                {
                    float minAlpha = i == 0 ? 0.84f : 0.90f;
                    _contextualGroups[i].alpha = Mathf.Max(minAlpha, _currentAlpha);
                }
            }
        }
    }
}
