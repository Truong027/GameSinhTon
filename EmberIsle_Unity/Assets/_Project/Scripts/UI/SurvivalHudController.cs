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
        [SerializeField] private InventoryActionEventChannelSO _inventoryActionEvent;

        [Header("Vital Bars")]
        [SerializeField] private Image _hpFill;
        [SerializeField] private Image _hpGhostFill;
        [SerializeField] private Text _hpText;
        [SerializeField] private Image _staminaFill;
        [SerializeField] private Image _staminaGhostFill;
        [SerializeField] private Text _staminaText;
        [SerializeField] private Image _thirstFill;
        [SerializeField] private Image _thirstGhostFill;
        [SerializeField] private Text _thirstText;
        [SerializeField] private Image _warmthFill;
        [SerializeField] private Image _warmthGhostFill;
        [SerializeField] private Text _warmthText;
        [SerializeField] private Image _edgeVignette;

        [Header("Unified Time & Status")]
        [SerializeField] private Text _timeAndStatusText;
        [SerializeField] private Image _timePhaseIcon;
        [SerializeField] private Sprite _sunSprite;
        [SerializeField] private Sprite _moonSprite;
        [SerializeField] private Text[] _foodSlotTexts;
        [SerializeField] private Image[] _foodSlotRings;
        [SerializeField] private Image[] _foodSlotIcons;
        [SerializeField] private Text _activeBuffsText;

        [Header("Interaction & Legacy Toast")]
        [SerializeField] private GameObject _promptRoot;
        [SerializeField] private Text _promptKeyText;
        [SerializeField] private Text _promptLabelText;
        [SerializeField] private Text _promptSubText;
        [SerializeField] private GameObject _toastRoot;
        [SerializeField] private Text _toastText;

        [Header("Hotbar & Held Badge")]
        [SerializeField] private Image[] _hotbarFrames;
        [SerializeField] private Image[] _hotbarIcons;
        [SerializeField] private Image[] _hotbarSelectOverlays;
        [SerializeField] private Text[] _hotbarLabels;
        [SerializeField] private Image[] _hotbarDurabilityBars;
        [SerializeField] private UiMicroInteraction[] _hotbarMicroInteractions;
        [SerializeField] private GameObject _heldItemBadgeRoot;
        [SerializeField] private CanvasGroup _heldItemBadgeGroup;
        [SerializeField] private Text _heldItemBadgeText;
        [SerializeField] private Sprite[] _categoryIcons;

        private float _toastTimer;
        private float _heldBadgeTimer;
        private int _lastSelectedHotbarIndex = -1;
        private ItemDataSO _lastHeldItem;
        private float _hpTarget = 1f, _hpGhost = 1f, _hpGhostHold;
        private float _stamTarget = 1f, _stamGhost = 1f, _stamGhostHold;
        private float _thirstTarget = 1f, _thirstGhost = 1f, _thirstGhostHold;
        private float _warmthTarget = 1f, _warmthGhost = 1f, _warmthGhostHold;
        private bool _hasGhostBaseline;
        private float _foodSlot0Ratio, _foodSlot1Ratio, _foodSlot2Ratio;
        private TimeSnapshot _lastTime = new TimeSnapshot { dayCount = 1, normalizedTime = 0.28f, ambientTempCelsius = 20f };
        private VitalsSnapshot _lastVitals;
        private InventorySnapshot _lastInventory;
        private bool _hasTime;
        private bool _hasVitals;

        private const float HeldBadgeDuration = 1.5f;
        private const float HeldBadgeFadeDuration = 0.45f;
        private const float GhostHoldSeconds = 0.18f;
        private const float GhostCatchupDuration = 0.65f;

        public float GetHpFillForTest() => _hpFill != null ? _hpFill.fillAmount : _hpTarget;
        public float GetHpGhostFillForTest() => _hpGhostFill != null ? _hpGhostFill.fillAmount : _hpGhost;

        private static readonly string[] CachedCountStrings = BuildCountCache(999);
        private static readonly Color EmptyRingColor = new Color(0.16f, 0.22f, 0.30f, 0.85f);
        private static readonly Color ActiveRingColor = new Color(0.20f, 0.83f, 0.60f, 0.96f);
        private static readonly Color LowRingColor = new Color(0.96f, 0.62f, 0.12f, 0.96f);
        private static readonly Color HotbarSelectedFrameColor = new Color(0.28f, 0.20f, 0.11f, 0.96f);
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
            Text heldItemBadgeText,
            InventoryActionEventChannelSO invActEv = null,
            Image timePhaseIcon = null, Sprite sunSprite = null, Sprite moonSprite = null,
            Image[] foodSlotIcons = null, Image[] hotbarIcons = null, Image[] hotbarSelectOverlays = null,
            Sprite[] categoryIcons = null,
            UiMicroInteraction[] hotbarMicroInteractions = null,
            GameObject heldItemBadgeRoot = null,
            CanvasGroup heldItemBadgeGroup = null,
            Text activeBuffsText = null,
            Image hpGhostFill = null,
            Image staminaGhostFill = null,
            Image thirstGhostFill = null,
            Image warmthGhostFill = null)
        {
            _activeBuffsText = activeBuffsText;
            _hpGhostFill = hpGhostFill;
            _staminaGhostFill = staminaGhostFill;
            _thirstGhostFill = thirstGhostFill;
            _warmthGhostFill = warmthGhostFill;
            _vitalsEvent = vitalsEv;
            _timeEvent = timeEv;
            _promptEvent = promptEv;
            _toastEvent = toastEv;
            _inventorySnapshotEvent = invSnapEv;
            _inventoryActionEvent = invActEv;
            _timePhaseIcon = timePhaseIcon;
            _sunSprite = sunSprite;
            _moonSprite = moonSprite;
            _foodSlotIcons = foodSlotIcons;
            _hotbarIcons = hotbarIcons;
            _hotbarSelectOverlays = hotbarSelectOverlays;
            _categoryIcons = categoryIcons;
            _hotbarMicroInteractions = hotbarMicroInteractions;
            _heldItemBadgeRoot = heldItemBadgeRoot;
            _heldItemBadgeGroup = heldItemBadgeGroup;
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
            if (_heldItemBadgeGroup != null) _heldItemBadgeGroup.alpha = 0f;
            if (_heldItemBadgeRoot != null) _heldItemBadgeRoot.SetActive(false);
            if (_hotbarFrames != null && _inventoryActionEvent != null)
            {
                for (int i = 0; i < Mathf.Min(8, _hotbarFrames.Length); i++)
                {
                    if (_hotbarFrames[i] == null) continue;
                    int idx = i;
                    InventorySlotInteractHandler h = _hotbarFrames[i].GetComponent<InventorySlotInteractHandler>();
                    if (h == null) h = _hotbarFrames[i].gameObject.AddComponent<InventorySlotInteractHandler>();
                    h.Configure(
                        idx,
                        _inventoryActionEvent,
                        () => _lastInventory != null && _lastInventory.isInventoryOpen,
                        slot => _inventoryActionEvent?.Raise(new InventorySlotAction { slotIndex = slot, kind = SlotActionKind.SelectHotbar }));
                }
            }
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (_toastTimer > 0f)
            {
                _toastTimer -= dt;
                if (_toastTimer <= 0f && _toastRoot != null) _toastRoot.SetActive(false);
            }

            TickGhostBar(_hpGhostFill, _hpTarget, ref _hpGhost, ref _hpGhostHold, dt);
            TickGhostBar(_staminaGhostFill, _stamTarget, ref _stamGhost, ref _stamGhostHold, dt);
            TickGhostBar(_thirstGhostFill, _thirstTarget, ref _thirstGhost, ref _thirstGhostHold, dt);
            TickGhostBar(_warmthGhostFill, _warmthTarget, ref _warmthGhost, ref _warmthGhostHold, dt);

            PulseLowFoodRing(0, _foodSlot0Ratio);
            PulseLowFoodRing(1, _foodSlot1Ratio);
            PulseLowFoodRing(2, _foodSlot2Ratio);

            if (_heldBadgeTimer > 0f)
            {
                _heldBadgeTimer -= dt;
                if (_heldBadgeTimer <= 0f)
                {
                    _heldBadgeTimer = 0f;
                    if (_heldItemBadgeGroup != null) _heldItemBadgeGroup.alpha = 0f;
                    if (_heldItemBadgeRoot != null && _heldItemBadgeRoot.activeSelf) _heldItemBadgeRoot.SetActive(false);
                }
                else if (_heldItemBadgeGroup != null)
                {
                    _heldItemBadgeGroup.alpha = _heldBadgeTimer >= HeldBadgeFadeDuration
                        ? 1f
                        : Mathf.Clamp01(_heldBadgeTimer / HeldBadgeFadeDuration);
                }
            }
        }

        private static void SetGhostTarget(float newTarget, ref float target, ref float ghost, ref float hold, bool resetImmediate)
        {
            target = newTarget;
            if (resetImmediate || newTarget >= ghost)
            {
                ghost = newTarget;
                hold = 0f;
            }
            else
            {
                hold = GhostHoldSeconds;
            }
        }

        private static void TickGhostBar(Image img, float target, ref float ghost, ref float hold, float dt)
        {
            if (img == null) return;
            if (ghost > target)
            {
                if (hold > 0f)
                {
                    hold = Mathf.Max(0f, hold - dt);
                }
                else
                {
                    ghost = Mathf.MoveTowards(ghost, target, dt / GhostCatchupDuration);
                }
            }
            else
            {
                ghost = target;
            }
            if (!Mathf.Approximately(img.fillAmount, ghost))
            {
                img.fillAmount = ghost;
            }
        }

        private void PulseLowFoodRing(int idx, float ratio)
        {
            if (ratio <= 0.001f || ratio >= 0.25f) return;
            if (_foodSlotRings == null || idx >= _foodSlotRings.Length || _foodSlotRings[idx] == null) return;
            float p = 0.72f + Mathf.PingPong(Time.unscaledTime * 2.4f, 0.28f);
            Color c = LowRingColor;
            c.a = p;
            _foodSlotRings[idx].color = c;
        }

        private void HandleVitals(VitalsSnapshot s)
        {
            _lastVitals = s;
            _hasVitals = true;

            float hpR = s.maxHp > 0f ? Mathf.Clamp01(s.hp / s.maxHp) : 0f;
            float stR = s.maxStamina > 0f ? Mathf.Clamp01(s.stamina / s.maxStamina) : 0f;
            float thR = s.maxThirst > 0f ? Mathf.Clamp01(s.thirst / s.maxThirst) : 0f;
            float waR = s.maxWarmth > 0f ? Mathf.Clamp01(s.warmth / s.maxWarmth) : 0f;

            bool reset = !_hasGhostBaseline;
            _hasGhostBaseline = true;
            SetGhostTarget(hpR, ref _hpTarget, ref _hpGhost, ref _hpGhostHold, reset);
            SetGhostTarget(stR, ref _stamTarget, ref _stamGhost, ref _stamGhostHold, reset);
            SetGhostTarget(thR, ref _thirstTarget, ref _thirstGhost, ref _thirstGhostHold, reset);
            SetGhostTarget(waR, ref _warmthTarget, ref _warmthGhost, ref _warmthGhostHold, reset);

            if (_hpGhostFill != null && reset) _hpGhostFill.fillAmount = _hpGhost;
            if (_staminaGhostFill != null && reset) _staminaGhostFill.fillAmount = _stamGhost;
            if (_thirstGhostFill != null && reset) _thirstGhostFill.fillAmount = _thirstGhost;
            if (_warmthGhostFill != null && reset) _warmthGhostFill.fillAmount = _warmthGhost;

            if (_hpFill != null) _hpFill.fillAmount = hpR;
            if (_hpText != null) _hpText.text = $"{Mathf.CeilToInt(s.hp)}/{Mathf.CeilToInt(s.maxHp)}";
            if (_staminaFill != null) _staminaFill.fillAmount = stR;
            if (_staminaText != null) _staminaText.text = $"{Mathf.CeilToInt(s.stamina)}/{Mathf.CeilToInt(s.maxStamina)}";
            if (_thirstFill != null) _thirstFill.fillAmount = thR;
            if (_thirstText != null) _thirstText.text = $"{Mathf.CeilToInt(s.thirst)}%";
            if (_warmthFill != null) _warmthFill.fillAmount = waR;
            if (_warmthText != null) _warmthText.text = $"{Mathf.CeilToInt(s.warmth)}°";

            UpdateFoodSlot(0, s.slot0);
            UpdateFoodSlot(1, s.slot1);
            UpdateFoodSlot(2, s.slot2);
            if (_activeBuffsText != null)
            {
                bool hasBuff = !string.IsNullOrEmpty(s.activeBuffsSummary);
                _activeBuffsText.text = hasBuff ? s.activeBuffsSummary : string.Empty;
                _activeBuffsText.gameObject.SetActive(hasBuff);
            }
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
            float ratio = filled ? Mathf.Clamp01(slot.remainingRatio) : 0f;
            if (idx == 0) _foodSlot0Ratio = ratio;
            else if (idx == 1) _foodSlot1Ratio = ratio;
            else if (idx == 2) _foodSlot2Ratio = ratio;
            if (_foodSlotRings != null && idx < _foodSlotRings.Length && _foodSlotRings[idx] != null)
            {
                Image ring = _foodSlotRings[idx];
                ring.fillAmount = filled ? Mathf.Clamp01(slot.remainingRatio) : 0f;
                ring.color = !filled
                    ? EmptyRingColor
                    : (slot.remainingRatio < 0.25f ? LowRingColor : ActiveRingColor);
            }

            if (_foodSlotIcons != null && idx < _foodSlotIcons.Length && _foodSlotIcons[idx] != null)
            {
                Image ic = _foodSlotIcons[idx];
                ic.preserveAspect = true;
                if (filled && slot.food.icon != null)
                {
                    ic.sprite = slot.food.icon;
                    ic.color = Color.white;
                }
                else
                {
                    ic.color = filled
                        ? Color.Lerp(Color.white, slot.food.accentColor, 0.55f)
                        : new Color(0.55f, 0.64f, 0.76f, 0.48f);
                }
            }

            if (_foodSlotTexts != null && idx < _foodSlotTexts.Length && _foodSlotTexts[idx] != null)
            {
                Text txt = _foodSlotTexts[idx];
                txt.text = filled ? $"{ShortName(slot.food.displayName)} {Mathf.RoundToInt(slot.remainingRatio * 100f)}%" : "Empty";
                txt.color = filled ? Color.white : new Color(0.68f, 0.76f, 0.86f, 0.90f);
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

            if (_timePhaseIcon != null)
            {
                bool night = _hasTime && _lastTime.isNight;
                _timePhaseIcon.sprite = night && _moonSprite != null ? _moonSprite : (_sunSprite != null ? _sunSprite : _timePhaseIcon.sprite);
                _timePhaseIcon.color = _hasTime && _lastTime.isBloodMoon
                    ? new Color(1f, 0.32f, 0.26f, 1f)
                    : (night ? new Color(0.56f, 0.80f, 1f, 1f) : new Color(0.98f, 0.76f, 0.26f, 1f));
            }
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

            if (snap.slots == null) return;
            bool selectionChanged = snap.selectedHotbarIndex != _lastSelectedHotbarIndex;
            int count = Mathf.Min(8, snap.slots.Length);

            for (int i = 0; i < count; i++)
            {
                ItemStack s = snap.slots[i];
                bool selected = i == snap.selectedHotbarIndex;
                Color frameCol = selected ? HotbarSelectedFrameColor : HotbarIdleColor;

                if (_hotbarMicroInteractions != null && i < _hotbarMicroInteractions.Length && _hotbarMicroInteractions[i] != null)
                {
                    UiMicroInteraction micro = _hotbarMicroInteractions[i];
                    micro.SetBaseColor(frameCol);
                    micro.SetSelected(selected);
                    if (selected && selectionChanged)
                    {
                        micro.PulsePop(1.12f);
                    }
                }
                else if (_hotbarFrames != null && i < _hotbarFrames.Length && _hotbarFrames[i] != null)
                {
                    _hotbarFrames[i].color = frameCol;
                }

                if (_hotbarSelectOverlays != null && i < _hotbarSelectOverlays.Length && _hotbarSelectOverlays[i] != null)
                {
                    _hotbarSelectOverlays[i].enabled = selected;
                }

                if (_hotbarIcons != null && i < _hotbarIcons.Length && _hotbarIcons[i] != null)
                {
                    bool hasItem = !s.IsEmpty;
                    Image hIcon = _hotbarIcons[i];
                    hIcon.enabled = hasItem;
                    if (hasItem)
                    {
                        hIcon.preserveAspect = true;
                        if (s.item.icon != null)
                        {
                            hIcon.sprite = s.item.icon;
                            hIcon.color = Color.white;
                        }
                        else
                        {
                            int catIdx = Mathf.Clamp((int)s.item.category, 0, _categoryIcons != null ? _categoryIcons.Length - 1 : 0);
                            if (_categoryIcons != null && _categoryIcons.Length > 0 && _categoryIcons[catIdx] != null)
                            {
                                hIcon.sprite = _categoryIcons[catIdx];
                            }
                            Color c = s.item.useVisualTint ? s.item.visualTint : s.item.accentColor;
                            hIcon.color = Color.Lerp(Color.white, c, 0.65f);
                        }
                    }
                }

                if (_hotbarLabels != null && i < _hotbarLabels.Length && _hotbarLabels[i] != null)
                {
                    _hotbarLabels[i].text = (!s.IsEmpty && !s.item.hasDurability && s.count > 1)
                        ? FormatCount(s.count)
                        : string.Empty;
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

            int sel = snap.selectedHotbarIndex;
            ItemStack held = (sel >= 0 && sel < snap.slots.Length) ? snap.slots[sel] : default;
            if (selectionChanged || held.item != _lastHeldItem)
            {
                _lastSelectedHotbarIndex = sel;
                _lastHeldItem = held.item;

                if (!held.IsEmpty)
                {
                    if (_heldItemBadgeText != null) _heldItemBadgeText.text = held.item.displayName;
                    if (_heldItemBadgeRoot != null) _heldItemBadgeRoot.SetActive(true);
                    if (_heldItemBadgeGroup != null) _heldItemBadgeGroup.alpha = 1f;
                    _heldBadgeTimer = HeldBadgeDuration;
                }
                else
                {
                    _heldBadgeTimer = 0f;
                    if (_heldItemBadgeGroup != null) _heldItemBadgeGroup.alpha = 0f;
                    if (_heldItemBadgeRoot != null) _heldItemBadgeRoot.SetActive(false);
                }
            }
        }

        private static string[] BuildCountCache(int max)
        {
            var arr = new string[max + 1];
            for (int i = 0; i <= max; i++) arr[i] = i.ToString();
            return arr;
        }

        private static string FormatCount(int count)
        {
            if (count <= 0) return string.Empty;
            return count < CachedCountStrings.Length ? CachedCountStrings[count] : count.ToString();
        }

        private static string ShortName(string full)
        {
            if (string.IsNullOrEmpty(full)) return string.Empty;
            return full.Length <= 11 ? full : full.Substring(0, 10) + "…";
        }
    }
}
