using UnityEngine;
using UnityEngine.UI;
using EmberIsle.Core;
using EmberIsle.Gameplay;

namespace EmberIsle.UI
{
    public sealed class SurvivalHudController : MonoBehaviour
    {
        [Header("Event Channels")]
        [SerializeField] private VitalsEventChannelSO _vitalsEvent;
        [SerializeField] private TimeEventChannelSO _timeEvent;
        [SerializeField] private InteractionPromptEventChannelSO _promptEvent;
        [SerializeField] private StringEventChannelSO _toastEvent;

        [Header("Vital Bars")]
        [SerializeField] private Image _hpFill;
        [SerializeField] private Text _hpText;
        [SerializeField] private Image _staminaFill;
        [SerializeField] private Text _staminaText;
        [SerializeField] private Image _thirstFill;
        [SerializeField] private Image _warmthFill;
        [SerializeField] private Image _edgeVignette;

        [Header("Status & Time")]
        [SerializeField] private Text _statusBadgeText;
        [SerializeField] private Text _timeBadgeText;
        [SerializeField] private Text[] _foodSlotTexts;
        [SerializeField] private Image[] _foodSlotFills;

        [Header("Interaction & Toast")]
        [SerializeField] private GameObject _promptRoot;
        [SerializeField] private Text _promptKeyText;
        [SerializeField] private Text _promptLabelText;
        [SerializeField] private Text _promptSubText;
        [SerializeField] private GameObject _toastRoot;
        [SerializeField] private Text _toastText;

        [Header("Hotbar")]
        [SerializeField] private Image[] _hotbarFrames;
        [SerializeField] private Text[] _hotbarLabels;
        [SerializeField] private Image[] _hotbarDurabilityBars;

        private PlayerSurvivalController _player;
        private WeatherController _weather;
        private FirstPersonController _fps;
        private float _toastTimer;

        public void Configure(
            VitalsEventChannelSO vitalsEv,
            TimeEventChannelSO timeEv,
            InteractionPromptEventChannelSO promptEv,
            StringEventChannelSO toastEv,
            Image hpFill, Text hpText,
            Image staminaFill, Text staminaText,
            Image thirstFill, Image warmthFill, Image edgeVignette,
            Text statusBadgeText, Text timeBadgeText,
            Text[] foodSlotTexts, Image[] foodSlotFills,
            GameObject promptRoot, Text promptKeyText, Text promptLabelText, Text promptSubText,
            GameObject toastRoot, Text toastText,
            Image[] hotbarFrames, Text[] hotbarLabels, Image[] hotbarDurabilityBars)
        {
            _vitalsEvent = vitalsEv;
            _timeEvent = timeEv;
            _promptEvent = promptEv;
            _toastEvent = toastEv;
            _hpFill = hpFill;
            _hpText = hpText;
            _staminaFill = staminaFill;
            _staminaText = staminaText;
            _thirstFill = thirstFill;
            _warmthFill = warmthFill;
            _edgeVignette = edgeVignette;
            _statusBadgeText = statusBadgeText;
            _timeBadgeText = timeBadgeText;
            _foodSlotTexts = foodSlotTexts;
            _foodSlotFills = foodSlotFills;
            _promptRoot = promptRoot;
            _promptKeyText = promptKeyText;
            _promptLabelText = promptLabelText;
            _promptSubText = promptSubText;
            _toastRoot = toastRoot;
            _toastText = toastText;
            _hotbarFrames = hotbarFrames;
            _hotbarLabels = hotbarLabels;
            _hotbarDurabilityBars = hotbarDurabilityBars;
        }

        private void Awake()
        {
            _player = FindAnyObjectByType<PlayerSurvivalController>();
            _weather = FindAnyObjectByType<WeatherController>();
            _fps = FindAnyObjectByType<FirstPersonController>();
        }

        private void OnEnable()
        {
            if (_vitalsEvent != null) _vitalsEvent.Raised += HandleVitals;
            if (_timeEvent != null) _timeEvent.Raised += HandleTime;
            if (_promptEvent != null) _promptEvent.Raised += HandlePrompt;
            if (_toastEvent != null) _toastEvent.Raised += HandleToast;
            if (_player != null) _player.Inventory.OnChanged += RefreshHotbar;
        }

        private void OnDisable()
        {
            if (_vitalsEvent != null) _vitalsEvent.Raised -= HandleVitals;
            if (_timeEvent != null) _timeEvent.Raised -= HandleTime;
            if (_promptEvent != null) _promptEvent.Raised -= HandlePrompt;
            if (_toastEvent != null) _toastEvent.Raised -= HandleToast;
            if (_player != null) _player.Inventory.OnChanged -= RefreshHotbar;
        }

        private void Start()
        {
            if (_promptRoot != null) _promptRoot.SetActive(false);
            if (_toastRoot != null) _toastRoot.SetActive(false);
            RefreshHotbar();
        }

        private void Update()
        {
            RefreshHotbar();
            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.unscaledDeltaTime;
                if (_toastTimer <= 0f && _toastRoot != null) _toastRoot.SetActive(false);
            }
        }

        private void HandleVitals(VitalsSnapshot s)
        {
            if (_hpFill != null) _hpFill.fillAmount = s.maxHp > 0f ? Mathf.Clamp01(s.hp / s.maxHp) : 0f;
            if (_hpText != null) _hpText.text = $"{Mathf.CeilToInt(s.hp)}/{Mathf.CeilToInt(s.maxHp)}";
            if (_staminaFill != null) _staminaFill.fillAmount = s.maxStamina > 0f ? Mathf.Clamp01(s.stamina / s.maxStamina) : 0f;
            if (_staminaText != null) _staminaText.text = $"{Mathf.CeilToInt(s.stamina)}/{Mathf.CeilToInt(s.maxStamina)}";
            if (_thirstFill != null) _thirstFill.fillAmount = s.maxThirst > 0f ? Mathf.Clamp01(s.thirst / s.maxThirst) : 0f;
            if (_warmthFill != null) _warmthFill.fillAmount = s.maxWarmth > 0f ? Mathf.Clamp01(s.warmth / s.maxWarmth) : 0f;

            if (_statusBadgeText != null)
            {
                string shelter = s.isSheltered ? "SHELTERED" : "EXPOSED";
                string rested = s.isRested ? " | RESTED +30%" : string.Empty;
                string swim = (_fps != null && _fps.IsSwimming) ? " | SWIMMING" : string.Empty;
                _statusBadgeText.text = $"{shelter}{rested}{swim}";
            }

            UpdateFoodSlot(0, s.slot0);
            UpdateFoodSlot(1, s.slot1);
            UpdateFoodSlot(2, s.slot2);

            if (_edgeVignette != null)
            {
                float hpLow = Mathf.Clamp01(1f - (s.hp / Mathf.Max(1f, s.maxHp) * 2.2f));
                float coldLow = Mathf.Clamp01(1f - (s.warmth / 35f));
                Color vigColor = hpLow >= coldLow
                    ? new Color(0.75f, 0.08f, 0.08f, hpLow * 0.42f)
                    : new Color(0.18f, 0.55f, 0.90f, coldLow * 0.35f);
                _edgeVignette.color = vigColor;
            }
        }

        private void UpdateFoodSlot(int idx, FoodSlotSnapshot slot)
        {
            if (_foodSlotTexts != null && idx < _foodSlotTexts.Length && _foodSlotTexts[idx] != null)
            {
                _foodSlotTexts[idx].text = slot.food != null ? slot.food.displayName : "Empty Food";
            }
            if (_foodSlotFills != null && idx < _foodSlotFills.Length && _foodSlotFills[idx] != null)
            {
                _foodSlotFills[idx].fillAmount = slot.food != null ? slot.remainingRatio : 0f;
            }
        }

        private void HandleTime(TimeSnapshot t)
        {
            if (_timeBadgeText == null) return;
            int hour = Mathf.FloorToInt(t.normalizedTime * 24f);
            string phase = t.isBloodMoon ? "BLOOD MOON" : (t.isNight ? "NIGHT" : "DAY");
            string wx = _weather != null ? _weather.CurrentWeather.ToString().ToUpperInvariant() : "CLEAR";
            _timeBadgeText.text = $"DAY {t.dayCount} · {hour:00}:00 · {phase} · {wx} · {t.ambientTempCelsius:0}°C";
            _timeBadgeText.color = t.isBloodMoon ? new Color(1f, 0.38f, 0.38f) : Color.white;
        }

        private void HandlePrompt(InteractionPromptData data)
        {
            if (_promptRoot == null) return;
            _promptRoot.SetActive(data.visible);
            if (!data.visible) return;
            if (_promptKeyText != null) _promptKeyText.text = $"[{data.actionKey}]";
            if (_promptLabelText != null) _promptLabelText.text = data.label;
            if (_promptSubText != null) _promptSubText.text = data.subLabel;
        }

        private void HandleToast(string msg)
        {
            if (_toastRoot == null || _toastText == null) return;
            _toastRoot.SetActive(true);
            _toastText.text = msg;
            _toastTimer = 3.2f;
        }

        private void RefreshHotbar()
        {
            if (_player == null || _hotbarLabels == null) return;
            int count = Mathf.Min(_player.Inventory.HotbarCount, _hotbarLabels.Length);
            for (int i = 0; i < count; i++)
            {
                ItemStack s = _player.Inventory.GetSlot(i);
                bool selected = i == _player.SelectedHotbarIndex;

                if (_hotbarFrames != null && i < _hotbarFrames.Length && _hotbarFrames[i] != null)
                {
                    _hotbarFrames[i].color = selected
                        ? new Color(0.96f, 0.65f, 0.22f, 0.55f)
                        : new Color(0.08f, 0.11f, 0.16f, 0.72f);
                }

                if (_hotbarLabels[i] != null)
                {
                    _hotbarLabels[i].text = s.IsEmpty
                        ? $"{i + 1}\n-"
                        : (s.item.hasDurability ? $"{i + 1}\n{s.item.displayName}" : $"{i + 1}\n{s.item.displayName}\nx{s.count}");
                }

                if (_hotbarDurabilityBars != null && i < _hotbarDurabilityBars.Length && _hotbarDurabilityBars[i] != null)
                {
                    bool showDur = !s.IsEmpty && s.item.hasDurability && s.item.maxDurability > 0f;
                    _hotbarDurabilityBars[i].enabled = showDur;
                    if (showDur)
                    {
                        _hotbarDurabilityBars[i].fillAmount = Mathf.Clamp01(s.durability / s.item.maxDurability);
                    }
                }
            }
        }
    }
}
