using UnityEngine;
using UnityEngine.UI;
using EmberIsle.Core;

namespace EmberIsle.UI
{
    public sealed class CookingPotPanel : MonoBehaviour
    {
        [Header("Event Channels (Pure SO)")]
        [SerializeField] private CookingPotSnapshotEventChannelSO _potSnapshotEvent;
        [SerializeField] private CookingPotActionEventChannelSO _potActionEvent;
        [SerializeField] private InventorySnapshotEventChannelSO _inventorySnapshotEvent;

        [Header("Root & Controls")]
        [SerializeField] private GameObject _panelRoot;
        [SerializeField] private Button _closeButton;
        [SerializeField] private Button _cookButton;
        [SerializeField] private Image _cookProgressFill;
        [SerializeField] private Text _statusText;
        [SerializeField] private Text _fuelTimerText;

        [Header("Pot Slots")]
        [SerializeField] private Button _fuelButton;
        [SerializeField] private Image _fuelIcon;
        [SerializeField] private Text _fuelCount;
        [SerializeField] private Button[] _ingredientButtons;
        [SerializeField] private Image[] _ingredientIcons;
        [SerializeField] private Text[] _ingredientCounts;
        [SerializeField] private Button[] _spiceButtons;
        [SerializeField] private Image[] _spiceIcons;
        [SerializeField] private Text[] _spiceCounts;
        [SerializeField] private Button _outputButton;
        [SerializeField] private Image _outputIcon;
        [SerializeField] private Text _outputLabel;

        [Header("Result Preview")]
        [SerializeField] private Image _previewIcon;
        [SerializeField] private Text _previewTitle;
        [SerializeField] private Text _previewStats;
        [SerializeField] private Text _previewBuff;

        [Header("Backpack Quick-Deposit Grid (24)")]
        [SerializeField] private Button[] _bagButtons;
        [SerializeField] private Image[] _bagIcons;
        [SerializeField] private Text[] _bagCounts;

        [Header("Scrollable Pot Recipe Quick-Load List")]
        [SerializeField] private Button[] _recipeButtons;
        [SerializeField] private Image[] _recipeIcons;
        [SerializeField] private Text[] _recipeLabels;

        private CookingPotSnapshot _latestPot;
        private InventorySnapshot _latestInv;

        public void Configure(
            CookingPotSnapshotEventChannelSO potSnapshotEvent,
            CookingPotActionEventChannelSO potActionEvent,
            InventorySnapshotEventChannelSO inventorySnapshotEvent,
            GameObject panelRoot,
            Button closeButton,
            Button cookButton,
            Image cookProgressFill,
            Text statusText,
            Text fuelTimerText,
            Button fuelButton, Image fuelIcon, Text fuelCount,
            Button[] ingredientButtons, Image[] ingredientIcons, Text[] ingredientCounts,
            Button[] spiceButtons, Image[] spiceIcons, Text[] spiceCounts,
            Button outputButton, Image outputIcon, Text outputLabel,
            Image previewIcon, Text previewTitle, Text previewStats, Text previewBuff,
            Button[] bagButtons, Image[] bagIcons, Text[] bagCounts,
            Button[] recipeButtons, Image[] recipeIcons, Text[] recipeLabels)
        {
            _potSnapshotEvent = potSnapshotEvent;
            _potActionEvent = potActionEvent;
            _inventorySnapshotEvent = inventorySnapshotEvent;
            _panelRoot = panelRoot;
            _closeButton = closeButton;
            _cookButton = cookButton;
            _cookProgressFill = cookProgressFill;
            _statusText = statusText;
            _fuelTimerText = fuelTimerText;
            _fuelButton = fuelButton; _fuelIcon = fuelIcon; _fuelCount = fuelCount;
            _ingredientButtons = ingredientButtons; _ingredientIcons = ingredientIcons; _ingredientCounts = ingredientCounts;
            _spiceButtons = spiceButtons; _spiceIcons = spiceIcons; _spiceCounts = spiceCounts;
            _outputButton = outputButton; _outputIcon = outputIcon; _outputLabel = outputLabel;
            _previewIcon = previewIcon; _previewTitle = previewTitle; _previewStats = previewStats; _previewBuff = previewBuff;
            _bagButtons = bagButtons; _bagIcons = bagIcons; _bagCounts = bagCounts;
            _recipeButtons = recipeButtons; _recipeIcons = recipeIcons; _recipeLabels = recipeLabels;
        }

        private void OnEnable()
        {
            if (_potSnapshotEvent != null) _potSnapshotEvent.Raised += HandlePotSnapshot;
            if (_inventorySnapshotEvent != null) _inventorySnapshotEvent.Raised += HandleInventorySnapshot;
        }

        private void OnDisable()
        {
            if (_potSnapshotEvent != null) _potSnapshotEvent.Raised -= HandlePotSnapshot;
            if (_inventorySnapshotEvent != null) _inventorySnapshotEvent.Raised -= HandleInventorySnapshot;
        }

        private void Start()
        {
            if (_closeButton != null) _closeButton.onClick.AddListener(() => Raise(PotActionKind.ClosePot, 0));
            if (_cookButton != null) _cookButton.onClick.AddListener(() => Raise(PotActionKind.StartCook, 0));
            if (_fuelButton != null) _fuelButton.onClick.AddListener(() => Raise(PotActionKind.WithdrawFuel, 0));
            if (_outputButton != null) _outputButton.onClick.AddListener(() => Raise(PotActionKind.WithdrawOutput, 0));

            if (_ingredientButtons != null)
            {
                for (int i = 0; i < _ingredientButtons.Length; i++)
                {
                    int idx = i;
                    if (_ingredientButtons[i] != null) _ingredientButtons[i].onClick.AddListener(() => Raise(PotActionKind.WithdrawIngredient, idx));
                }
            }
            if (_spiceButtons != null)
            {
                for (int i = 0; i < _spiceButtons.Length; i++)
                {
                    int idx = i;
                    if (_spiceButtons[i] != null) _spiceButtons[i].onClick.AddListener(() => Raise(PotActionKind.WithdrawSpice, idx));
                }
            }
            if (_bagButtons != null)
            {
                for (int i = 0; i < _bagButtons.Length; i++)
                {
                    int idx = i;
                    if (_bagButtons[i] != null) _bagButtons[i].onClick.AddListener(() => Raise(PotActionKind.DepositInventorySlot, idx));
                }
            }
            if (_recipeButtons != null)
            {
                for (int i = 0; i < _recipeButtons.Length; i++)
                {
                    int idx = i;
                    if (_recipeButtons[i] != null) _recipeButtons[i].onClick.AddListener(() => Raise(PotActionKind.QuickLoadRecipe, idx));
                }
            }

            if (_panelRoot != null) _panelRoot.SetActive(false);
        }

        private void Raise(PotActionKind kind, int idx)
        {
            _potActionEvent?.Raise(new CookingPotAction { kind = kind, index = idx });
        }

        private void HandlePotSnapshot(CookingPotSnapshot snap)
        {
            _latestPot = snap;
            RefreshView();
        }

        private void HandleInventorySnapshot(InventorySnapshot snap)
        {
            _latestInv = snap;
            if (_latestPot != null && _latestPot.isOpen) RefreshBag();
        }

        private void RefreshView()
        {
            if (_panelRoot == null) return;
            bool open = _latestPot != null && _latestPot.isOpen;
            _panelRoot.SetActive(open);
            if (!open) return;

            if (_statusText != null) _statusText.text = _latestPot.statusMessage ?? string.Empty;
            if (_fuelTimerText != null)
            {
                _fuelTimerText.text = _latestPot.fuelRemainingSeconds > 0f
                    ? $"HEAT: {_latestPot.fuelRemainingSeconds:0}s"
                    : "UNLIT — ADD FUEL";
            }
            if (_cookProgressFill != null) _cookProgressFill.fillAmount = Mathf.Clamp01(_latestPot.cookProgress);

            ApplySlot(_latestPot.fuelSlot, _fuelIcon, _fuelCount, "Fuel");
            for (int i = 0; i < 3; i++)
            {
                ItemStack s = _latestPot.ingredientSlots != null && i < _latestPot.ingredientSlots.Length ? _latestPot.ingredientSlots[i] : default;
                Image ic = _ingredientIcons != null && i < _ingredientIcons.Length ? _ingredientIcons[i] : null;
                Text ct = _ingredientCounts != null && i < _ingredientCounts.Length ? _ingredientCounts[i] : null;
                ApplySlot(s, ic, ct, "Ing");
            }
            for (int i = 0; i < 2; i++)
            {
                ItemStack s = _latestPot.spiceSlots != null && i < _latestPot.spiceSlots.Length ? _latestPot.spiceSlots[i] : default;
                Image ic = _spiceIcons != null && i < _spiceIcons.Length ? _spiceIcons[i] : null;
                Text ct = _spiceCounts != null && i < _spiceCounts.Length ? _spiceCounts[i] : null;
                ApplySlot(s, ic, ct, "Spice");
            }

            if (_outputIcon != null)
            {
                bool hasOut = !_latestPot.outputSlot.IsEmpty;
                _outputIcon.enabled = hasOut;
                if (hasOut && _latestPot.outputSlot.item.icon != null)
                {
                    _outputIcon.sprite = _latestPot.outputSlot.item.icon;
                    _outputIcon.color = Color.white;
                }
            }
            if (_outputLabel != null)
            {
                _outputLabel.text = !_latestPot.outputSlot.IsEmpty
                    ? $"{_latestPot.outputSlot.item.displayName} x{_latestPot.outputSlot.count}\n[Click to Collect]"
                    : "Dish Output";
            }

            CraftingRecipeSO match = _latestPot.matchedRecipe;
            if (match != null && match.outputItem != null)
            {
                ItemDataSO d = match.outputItem;
                if (_previewIcon != null)
                {
                    _previewIcon.enabled = true;
                    _previewIcon.sprite = d.icon;
                    _previewIcon.color = d.icon != null ? Color.white : d.accentColor;
                }
                if (_previewTitle != null) _previewTitle.text = d.displayName;
                if (_previewStats != null) _previewStats.text = $"+{d.nutritionBonusHp:0} MaxHP · +{d.nutritionBonusStamina:0} MaxStam · {d.nutritionDurationSeconds:0}s";
                if (_previewBuff != null) _previewBuff.text = !string.IsNullOrEmpty(d.foodBuffSummary) ? $"BUFF: {d.foodBuffSummary}" : d.category.ToString();
            }
            else
            {
                if (_previewIcon != null) _previewIcon.enabled = false;
                if (_previewTitle != null) _previewTitle.text = "No Matching Recipe";
                if (_previewStats != null) _previewStats.text = "Load Seafood/Produce + Spice or pick a Recipe";
                if (_previewBuff != null) _previewBuff.text = string.Empty;
            }

            RefreshBag();
            RefreshRecipes();
        }

        private void RefreshBag()
        {
            if (_bagButtons == null || _latestInv == null || _latestInv.slots == null) return;
            for (int i = 0; i < _bagButtons.Length; i++)
            {
                ItemStack s = i < _latestInv.slots.Length ? _latestInv.slots[i] : default;
                Image ic = _bagIcons != null && i < _bagIcons.Length ? _bagIcons[i] : null;
                Text ct = _bagCounts != null && i < _bagCounts.Length ? _bagCounts[i] : null;
                ApplySlot(s, ic, ct, string.Empty);
            }
        }

        private void RefreshRecipes()
        {
            if (_recipeButtons == null) return;
            CraftingRecipeSO[] list = _latestPot.availablePotRecipes;
            for (int i = 0; i < _recipeButtons.Length; i++)
            {
                bool active = list != null && i < list.Length && list[i] != null && list[i].outputItem != null;
                _recipeButtons[i].gameObject.SetActive(active);
                if (!active) continue;
                ItemDataSO d = list[i].outputItem;
                if (_recipeIcons != null && i < _recipeIcons.Length && _recipeIcons[i] != null)
                {
                    _recipeIcons[i].sprite = d.icon;
                    _recipeIcons[i].color = d.icon != null ? Color.white : d.accentColor;
                }
                if (_recipeLabels != null && i < _recipeLabels.Length && _recipeLabels[i] != null)
                {
                    string buff = !string.IsNullOrEmpty(d.foodBuffSummary) ? $" [{d.foodBuffSummary}]" : string.Empty;
                    _recipeLabels[i].text = $"{d.displayName}{buff}";
                }
            }
        }

        private static void ApplySlot(ItemStack s, Image icon, Text label, string emptyTag)
        {
            bool filled = !s.IsEmpty;
            if (icon != null)
            {
                icon.enabled = filled;
                if (filled)
                {
                    icon.sprite = s.item.icon;
                    icon.color = s.item.icon != null ? Color.white : s.item.accentColor;
                }
            }
            if (label != null)
            {
                label.text = filled ? $"x{s.count}" : emptyTag;
            }
        }
    }
}
