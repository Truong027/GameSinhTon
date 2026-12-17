using UnityEngine;
using UnityEngine.UI;
using EmberIsle.Core;

namespace EmberIsle.UI
{
    public sealed class SurvivalHudController : MonoBehaviour
    {
        [Header("Event Channels (Pure SO)")]
        [SerializeField] private VitalsEventChannelSO _vitalsEvent;
        [SerializeField] private TimeEventChannelSO _timeEvent;
        [SerializeField] private InteractionPromptEventChannelSO _promptEvent;
        [SerializeField] private StringEventChannelSO _toastEvent;
        [SerializeField] private InventorySnapshotEventChannelSO _inventorySnapshotEvent;

        [Header("Vital Bars")]
        [SerializeField] private Image _hpFill;
        [SerializeField] private Text _hpText;
        [SerializeField] private Image _staminaFill;
        [SerializeField] private Text _staminaText;
        [SerializeField] private Image _thirstFill;
        [SerializeField] private Text _thirstText;
        [SerializeField] private Image _warmthFill;
        [SerializeField] private Text _warmthText;
        [SerializeField] private Image _edgeVignette;

        [Header("Unified Time & Status")]
        [SerializeField] private Text _timeAndStatusText;
        [SerializeField] private Text[] _foodSlotTexts;
        [SerializeField] private Image[] _foodSlotRings;

        [Header("Interaction & Legacy Toast")]
        [SerializeField] private GameObject _promptRoot;
        [SerializeField] private Text _promptKeyText;
        [SerializeField] private Text _promptLabelText;
        [SerializeField] private Text _promptSubText;
        [SerializeField] private GameObject _toastRoot;
        [SerializeField] private Text _toastText;

        [Header("Hotbar & Held Badge")]
        [SerializeField] private Image[] _hotbarFrames;
        [SerializeField] private Text[] _hotbarLabels;
        [SerializeField] private Image[] _hotbarDurabilityBars;
        [SerializeField] private Text _heldItemBadgeText;

        private float _toastTimer;
        private TimeSnapshot _lastTime = new TimeSnapshot { dayCount = 1, normalizedTime = 0.28f, ambientTempCelsius = 20f };
        private VitalsSnapshot _lastVitals;
        private InventorySnapshot _lastInventory;
        private bool _hasTime;
        private bool _hasVitals;

        private static readonly Color EmptyRingColor = new Color(0.16f, 0.22f, 0.30f, 0.85f);
        private static readonly Color ActiveRingColor = new Color(0.20f, 0.83f, 0.60f, 0.96f);
        private static readonly Color LowRingColor = new Color(0.96f, 0.62f, 0.12f, 0.96f);
        private static readonly Color EmptyFoodTextColor = new Color(0.42f, 0.50f, 0.60f, 1f);
        private static readonly Color HotbarSelectedColor = new Color(0.96f, 0.62f, 0.14f, 0.42f);
        private static readonly Color HotbarIdleColor = new Color(0.08f, 0.12f, 0.18f, 0.88f);

        public void Configure(
            VitalsEventChannelSO vitalsEv,
            TimeEventChannelSO timeEv,
            InteractionPromptEventChannelSO promptEv,
            StringEventChannelSO toastEv,
            InventorySnapshotEventChannelSO invSnapEv,
            Image hpFill, Text hpText,
            Image staminaFill, Text staminaText,
            Image thirstFill, Text thirstText,
            Image warmthFill, Text warmthText,
            Image edgeVignette,
            Text timeAndStatusText,
            Text[] foodSlotTexts, Image[] foodSlotRings,
            GameObject promptRoot, Text promptKeyText, Text promptLabelText, Text promptSubText,
            GameObject toastRoot, Text toastText,
            Image[] hotbarFrames, Text[] hotbarLabels, Image[] hotbarDurabilityBars,
            Text heldItemBadgeText)
        {
            _vitalsEvent = vitalsEv;
            _timeEvent = timeEv;
            _promptEvent = promptEv;
            _toastEvent = toastEv;
            _inventorySnapshotEvent = invSnapEv;
            _hpFill = hpFill;
            _hpText = hpText;
            _staminaFill = staminaFill;
            _staminaText = staminaText;
            _thirstFill = thirstFill;
            _thirstText = thirstText;
            _warmthFill = warmthFill;
            _warmthText = warmthText;
            _edgeVignette = edgeVignette;
            _timeAndStatusText = timeAndStatusText;
            _foodSlotTexts = foodSlotTexts;
            _foodSlotRings = foodSlotRings;
            _promptRoot = promptRoot;
            _promptKeyText = promptKeyText;
            _promptLabelText = promptLabelText;
            _promptSubText = promptSubText;
            _toastRoot = toastRoot;
            _toastText = toastText;
            _hotbarFrames = hotbarFrames;
            _hotbarLabels = hotbarLabels;
            _hotbarDurabilityBars = hotbarDurabilityBars;
            _heldItemBadgeText = heldItemBadgeText;
        }

        private void OnEnable()
        {
            if (_vitalsEvent != null) _vitalsEvent.Raised += HandleVitals;
            if (_timeEvent != null) _timeEvent.Raised += HandleTime;
            if (_promptEvent != null) _promptEvent.Raised += HandlePrompt;
            if (_toastEvent != null) _toastEvent.Raised += HandleToast;
            if (_inventorySnapshotEvent != null) _inventorySnapshotEvent.Raised += HandleInventorySnapshot;
        }

        private void OnDisable()
        {
            if (_vitalsEvent != null) _vitalsEvent.Raised -= HandleVitals;
            if (_timeEvent != null) _timeEvent.Raised -= HandleTime;
            if (_promptEvent != null) _promptEvent.Raised -= HandlePrompt;
            if (_toastEvent != null) _toastEvent.Raised -= HandleToast;
            if (_inventorySnapshotEvent != null) _inventorySnapshotEvent.Raised -= HandleInventorySnapshot;
        }

        private void Start()
        {
            if (_promptRoot != null) _promptRoot.SetActive(false);
            if (_toastRoot != null) _toastRoot.SetActive(false);
        }

        private void Update()
        {
            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.unscaledDeltaTime;
                if (_toastTimer <= 0f && _toastRoot != null) _toastRoot.SetActive(false);
            }
        }

        private void HandleVitals(VitalsSnapshot s)
        {
            _lastVitals = s;
            _hasVitals = true;

            if (_hpFill != null) _hpFill.fillAmount = s.maxHp > 0f ? Mathf.Clamp01(s.hp / s.maxHp) : 0f;
            if (_hpText != null) _hpText.text = $"{Mathf.CeilToInt(s.hp)}/{Mathf.CeilToInt(s.maxHp)}";
            if (_staminaFill != null) _staminaFill.fillAmount = s.maxStamina > 0f ? Mathf.Clamp01(s.stamina / s.maxStamina) : 0f;
            if (_staminaText != null) _staminaText.text = $"{Mathf.CeilToInt(s.stamina)}/{Mathf.CeilToInt(s.maxStamina)}";
            if (_thirstFill != null) _thirstFill.fillAmount = s.maxThirst > 0f ? Mathf.Clamp01(s.thirst / s.maxThirst) : 0f;
            if (_thirstText != null) _thirstText.text = $"{Mathf.CeilToInt(s.thirst)}%";
            if (_warmthFill != null) _warmthFill.fillAmount = s.maxWarmth > 0f ? Mathf.Clamp01(s.warmth / s.maxWarmth) : 0f;
            if (_warmthText != null) _warmthText.text = $"{Mathf.CeilToInt(s.warmth)}°";

            UpdateFoodSlot(0, s.slot0);
            UpdateFoodSlot(1, s.slot1);
            UpdateFoodSlot(2, s.slot2);
            RefreshUnifiedTimeStatus();

            if (_edgeVignette != null)
            {
                float hpLow = Mathf.Clamp01(1f - (s.hp / Mathf.Max(1f, s.maxHp) * 2.2f));
                float coldLow = Mathf.Clamp01(1f - (s.warmth / 35f));
                _edgeVignette.color = hpLow >= coldLow
                    ? new Color(0.75f, 0.08f, 0.08f, hpLow * 0.42f)
                    : new Color(0.18f, 0.55f, 0.90f, coldLow * 0.35f);
            }
        }

        private void UpdateFoodSlot(int idx, FoodSlotSnapshot slot)
        {
            bool filled = slot.food != null && slot.remainingRatio > 0.001f;
            if (_foodSlotRings != null && idx < _foodSlotRings.Length && _foodSlotRings[idx] != null)
            {
                Image ring = _foodSlotRings[idx];
                ring.fillAmount = filled ? Mathf.Clamp01(slot.remainingRatio) : 0f;
                ring.color = !filled
                    ? EmptyRingColor
                    : (slot.remainingRatio < 0.25f ? LowRingColor : ActiveRingColor);
            }

            if (_foodSlotTexts != null && idx < _foodSlotTexts.Length && _foodSlotTexts[idx] != null)
            {
                Text txt = _foodSlotTexts[idx];
                txt.text = filled ? $"{ShortName(slot.food.displayName)}\n{Mathf.RoundToInt(slot.remainingRatio * 100f)}%" : "Empty";
                txt.color = filled ? Color.white : EmptyFoodTextColor;
            }
        }

        private void HandleTime(TimeSnapshot t)
        {
            _lastTime = t;
            _hasTime = true;
            RefreshUnifiedTimeStatus();
        }

        private void RefreshUnifiedTimeStatus()
        {
            if (_timeAndStatusText == null) return;
            int hour = _hasTime ? Mathf.FloorToInt(_lastTime.normalizedTime * 24f) : 6;
            string phase = _hasTime && _lastTime.isBloodMoon ? "BLOOD MOON" : (_hasTime && _lastTime.isNight ? "NIGHT" : "DAY");
            string wx = _lastInventory != null && !string.IsNullOrEmpty(_lastInventory.weatherName) ? _lastInventory.weatherName : "CLEAR";
            float temp = _hasTime ? _lastTime.ambientTempCelsius : 20f;
            string shelter = _hasVitals && _lastVitals.isSheltered ? "SHELTERED" : "EXPOSED";
            string rested = _hasVitals && _lastVitals.isRested ? " · RESTED" : string.Empty;
            string swim = _lastInventory != null && _lastInventory.isSwimming ? " · SWIM" : string.Empty;

            _timeAndStatusText.text = $"DAY {_lastTime.dayCount} · {hour:00}:00 · {phase} · {wx} · {temp:0}°C · {shelter}{rested}{swim}";
            _timeAndStatusText.color = _hasTime && _lastTime.isBloodMoon ? new Color(1f, 0.42f, 0.36f, 1f) : new Color(0.92f, 0.96f, 0.99f, 1f);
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
            _toastTimer = 3.0f;
        }

        private void HandleInventorySnapshot(InventorySnapshot snap)
        {
            if (snap == null) return;
            _lastInventory = snap;
            RefreshUnifiedTimeStatus();

            if (_hotbarLabels == null || snap.slots == null) return;
            int count = Mathf.Min(8, Mathf.Min(snap.slots.Length, _hotbarLabels.Length));
            for (int i = 0; i < count; i++)
            {
                ItemStack s = snap.slots[i];
                bool selected = i == snap.selectedHotbarIndex;

                if (_hotbarFrames != null && i < _hotbarFrames.Length && _hotbarFrames[i] != null)
                {
                    _hotbarFrames[i].color = selected ? HotbarSelectedColor : HotbarIdleColor;
                }

                if (_hotbarLabels[i] != null)
                {
                    _hotbarLabels[i].text = s.IsEmpty
                        ? $"<color=#64748B>{i + 1}\n—</color>"
                        : (s.item.hasDurability
                            ? $"<color=#F8FAFC>{i + 1}</color>\n{ShortName(s.item.displayName)}"
                            : $"<color=#F8FAFC>{i + 1}</color>\n{ShortName(s.item.displayName)}\n<color=#94A3B8>x{s.count}</color>");
                }

                if (_hotbarDurabilityBars != null && i < _hotbarDurabilityBars.Length && _hotbarDurabilityBars[i] != null)
                {
                    bool showDur = !s.IsEmpty && s.item.hasDurability && s.item.maxDurability > 0f;
                    _hotbarDurabilityBars[i].enabled = showDur;
                    if (showDur)
                    {
                        float r = Mathf.Clamp01(s.durability / s.item.maxDurability);
                        _hotbarDurabilityBars[i].fillAmount = r;
                        _hotbarDurabilityBars[i].color = r < 0.25f ? new Color(0.97f, 0.44f, 0.44f) : new Color(0.20f, 0.83f, 0.60f);
                    }
                }
            }

            if (_heldItemBadgeText != null)
            {
                int sel = snap.selectedHotbarIndex;
                ItemStack held = (sel >= 0 && sel < snap.slots.Length) ? snap.slots[sel] : default;
                _heldItemBadgeText.text = held.IsEmpty
                    ? "UNARMED · [1-8] Select · [Tab] Craft · [B] Build"
                    : (held.item.hasDurability
                        ? $"{held.item.displayName.ToUpperInvariant()} ({Mathf.RoundToInt(held.durability)}/{Mathf.RoundToInt(held.item.maxDurability)}) · [LMB] Use · [Q] Drop"
                        : $"{held.item.displayName.ToUpperInvariant()} x{held.count} · [E] Interact · [Q] Drop");
            }
        }

        private static string ShortName(string full)
        {
            if (string.IsNullOrEmpty(full)) return string.Empty;
            return full.Length <= 11 ? full : full.Substring(0, 10) + "…";
        }
    }
}
