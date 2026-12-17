using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using EmberIsle.Core;

namespace EmberIsle.UI
{
    public sealed class CraftingInventoryPanel : MonoBehaviour
    {
        public enum RecipeFilterTab
        {
            All = 0,
            Tools = 1,
            Food = 2,
            BuildRelics = 3
        }

        [Header("Event Channels (Pure SO)")]
        [SerializeField] private InventorySnapshotEventChannelSO _inventorySnapshotEvent;
        [SerializeField] private CraftRequestEventChannelSO _craftRequestEvent;
        [SerializeField] private InventoryActionEventChannelSO _inventoryActionEvent;

        [Header("Roots & Header")]
        [SerializeField] private GameObject _panelRoot;
        [SerializeField] private GameObject _craftingRoot;
        [SerializeField] private GameObject _inventoryRoot;
        [SerializeField] private Button _modeCraftingButton;
        [SerializeField] private Button _modeInventoryButton;
        [SerializeField] private Text _modeInventoryLabel;
        [SerializeField] private Text _stationHeaderText;

        [Header("Left: Filter Tabs & Recipe Scroll List")]
        [SerializeField] private CraftingRecipeSO[] _recipes;
        [SerializeField] private Button[] _filterButtons;
        [SerializeField] private Button[] _recipeButtons;
        [SerializeField] private Image[] _recipeSwatches;
        [SerializeField] private Text[] _recipeNames;
        [SerializeField] private Text[] _recipeStatusMarks;

        [Header("Center: 3D Preview & Station Pill")]
        [SerializeField] private ItemPreviewStageController _previewStage;
        [SerializeField] private Text _stationBadgeText;
        [SerializeField] private Image _stationBadgeBg;

        [Header("Right: Recipe Details & Ingredient Rows")]
        [SerializeField] private Text _detailTitleText;
        [SerializeField] private Text _detailCategoryText;
        [SerializeField] private Text _detailDescText;
        [SerializeField] private Text _detailStatsText;
        [SerializeField] private GameObject[] _ingredientRows;
        [SerializeField] private Image[] _ingredientSwatches;
        [SerializeField] private Text[] _ingredientNames;
        [SerializeField] private Text[] _ingredientCounts;
        [SerializeField] private Image _craftProgressFill;
        [SerializeField] private Button _craftButton;
        [SerializeField] private Text _craftButtonText;

        [Header("Inventory Tab (24 Slots)")]
        [SerializeField] private Button[] _inventoryButtons;
        [SerializeField] private Text[] _inventoryButtonTexts;
        [SerializeField] private Text _invDetailTitleText;
        [SerializeField] private Text _invDetailDescText;
        [SerializeField] private Button _invUseButton;
        [SerializeField] private Button _invDropButton;

        private InventorySnapshot _latestSnapshot;
        private RecipeFilterTab _activeFilter = RecipeFilterTab.All;
        private bool _showingCrafting = true;
        private int _selectedRecipeIndex;
        private int _selectedInvSlot;
        private bool _isCraftingAnim;
        private float _craftAnimTimer;
        private CraftingRecipeSO _pendingCraftRecipe;
        private readonly StringBuilder _sb = new StringBuilder(160);

        private const float CraftAnimDuration = 0.35f;

        private static readonly Color TabActiveBg = new Color(0.96f, 0.62f, 0.14f, 0.38f);
        private static readonly Color TabIdleBg = new Color(0.11f, 0.16f, 0.24f, 0.88f);
        private static readonly Color RowSelectedBg = new Color(0.96f, 0.62f, 0.14f, 0.30f);
        private static readonly Color RowIdleBg = new Color(0.09f, 0.13f, 0.20f, 0.86f);
        private static readonly Color ReadyEmerald = new Color(0.20f, 0.83f, 0.60f, 1f);
        private static readonly Color MissingCoral = new Color(0.97f, 0.44f, 0.44f, 1f);
        private static readonly Color EmberAmber = new Color(0.96f, 0.62f, 0.14f, 1f);

        public void Configure(
            InventorySnapshotEventChannelSO invSnapEv,
            CraftRequestEventChannelSO craftReqEv,
            InventoryActionEventChannelSO invActEv,
            GameObject panelRoot,
            GameObject craftingRoot,
            GameObject inventoryRoot,
            Button modeCraftingBtn,
            Button modeInventoryBtn,
            Text modeInventoryLabel,
            Text stationHeaderText,
            CraftingRecipeSO[] recipes,
            Button[] filterButtons,
            Button[] recipeButtons,
            Image[] recipeSwatches,
            Text[] recipeNames,
            Text[] recipeStatusMarks,
            ItemPreviewStageController previewStage,
            Text stationBadgeText,
            Image stationBadgeBg,
            Text detailTitleText,
            Text detailCategoryText,
            Text detailDescText,
            Text detailStatsText,
            GameObject[] ingredientRows,
            Image[] ingredientSwatches,
            Text[] ingredientNames,
            Text[] ingredientCounts,
            Image craftProgressFill,
            Button craftButton,
            Text craftButtonText,
            Button[] inventoryButtons,
            Text[] inventoryButtonTexts,
            Text invDetailTitleText,
            Text invDetailDescText,
            Button invUseButton,
            Button invDropButton)
        {
            _inventorySnapshotEvent = invSnapEv;
            _craftRequestEvent = craftReqEv;
            _inventoryActionEvent = invActEv;
            _panelRoot = panelRoot;
            _craftingRoot = craftingRoot;
            _inventoryRoot = inventoryRoot;
            _modeCraftingButton = modeCraftingBtn;
            _modeInventoryButton = modeInventoryBtn;
            _modeInventoryLabel = modeInventoryLabel;
            _stationHeaderText = stationHeaderText;
            _recipes = recipes;
            _filterButtons = filterButtons;
            _recipeButtons = recipeButtons;
            _recipeSwatches = recipeSwatches;
            _recipeNames = recipeNames;
            _recipeStatusMarks = recipeStatusMarks;
            _previewStage = previewStage;
            _stationBadgeText = stationBadgeText;
            _stationBadgeBg = stationBadgeBg;
            _detailTitleText = detailTitleText;
            _detailCategoryText = detailCategoryText;
            _detailDescText = detailDescText;
            _detailStatsText = detailStatsText;
            _ingredientRows = ingredientRows;
            _ingredientSwatches = ingredientSwatches;
            _ingredientNames = ingredientNames;
            _ingredientCounts = ingredientCounts;
            _craftProgressFill = craftProgressFill;
            _craftButton = craftButton;
            _craftButtonText = craftButtonText;
            _inventoryButtons = inventoryButtons;
            _inventoryButtonTexts = inventoryButtonTexts;
            _invDetailTitleText = invDetailTitleText;
            _invDetailDescText = invDetailDescText;
            _invUseButton = invUseButton;
            _invDropButton = invDropButton;
        }

        private void OnEnable()
        {
            if (_inventorySnapshotEvent != null) _inventorySnapshotEvent.Raised += HandleSnapshot;
        }

        private void OnDisable()
        {
            if (_inventorySnapshotEvent != null) _inventorySnapshotEvent.Raised -= HandleSnapshot;
        }

        private void Start()
        {
            WireCallbacks();
            if (_craftProgressFill != null) _craftProgressFill.fillAmount = 0f;
            SetActiveTab(true);
            if (_panelRoot != null) _panelRoot.SetActive(false);
        }

        private void WireCallbacks()
        {
            if (_modeCraftingButton != null) _modeCraftingButton.onClick.AddListener(() => SetActiveTab(true));
            if (_modeInventoryButton != null) _modeInventoryButton.onClick.AddListener(() => SetActiveTab(false));

            if (_filterButtons != null)
            {
                for (int i = 0; i < _filterButtons.Length; i++)
                {
                    int fIdx = i;
                    if (_filterButtons[i] != null)
                    {
                        _filterButtons[i].onClick.AddListener(() => SetFilter((RecipeFilterTab)fIdx));
                    }
                }
            }

            if (_recipeButtons != null)
            {
                for (int i = 0; i < _recipeButtons.Length; i++)
                {
                    int rIdx = i;
                    if (_recipeButtons[i] != null)
                    {
                        _recipeButtons[i].onClick.AddListener(() => SelectRecipeIndex(rIdx));
                    }
                }
            }

            if (_craftButton != null) _craftButton.onClick.AddListener(BeginCraftAction);

            if (_inventoryButtons != null)
            {
                for (int i = 0; i < _inventoryButtons.Length; i++)
                {
                    int slotIdx = i;
                    if (_inventoryButtons[i] != null)
                    {
                        _inventoryButtons[i].onClick.AddListener(() => SelectInventorySlot(slotIdx));
                    }
                }
            }

            if (_invUseButton != null)
            {
                _invUseButton.onClick.AddListener(() =>
                {
                    _inventoryActionEvent?.Raise(new InventorySlotAction { slotIndex = _selectedInvSlot, kind = SlotActionKind.UseOrConsume });
                });
            }

            if (_invDropButton != null)
            {
                _invDropButton.onClick.AddListener(() =>
                {
                    _inventoryActionEvent?.Raise(new InventorySlotAction { slotIndex = _selectedInvSlot, kind = SlotActionKind.Drop });
                });
            }
        }

        private void Update()
        {
            if (_panelRoot == null || !_panelRoot.activeSelf) return;

            if (_isCraftingAnim)
            {
                _craftAnimTimer += Time.unscaledDeltaTime;
                float ratio = Mathf.Clamp01(_craftAnimTimer / CraftAnimDuration);
                if (_craftProgressFill != null) _craftProgressFill.fillAmount = ratio;
                if (_craftAnimTimer >= CraftAnimDuration)
                {
                    _isCraftingAnim = false;
                    if (_craftProgressFill != null) _craftProgressFill.fillAmount = 0f;
                    if (_pendingCraftRecipe != null)
                    {
                        _craftRequestEvent?.Raise(_pendingCraftRecipe);
                        _pendingCraftRecipe = null;
                    }
                }
            }

            Gamepad pad = Gamepad.current;
            if (pad != null)
            {
                if (pad.leftShoulder.wasPressedThisFrame)
                {
                    int prev = ((int)_activeFilter + 3) % 4;
                    SetFilter((RecipeFilterTab)prev);
                }
                else if (pad.rightShoulder.wasPressedThisFrame)
                {
                    int next = ((int)_activeFilter + 1) % 4;
                    SetFilter((RecipeFilterTab)next);
                }
                else if (_showingCrafting && pad.buttonSouth.wasPressedThisFrame)
                {
                    BeginCraftAction();
                }
            }
        }

        private void HandleSnapshot(InventorySnapshot snap)
        {
            _latestSnapshot = snap;
            bool open = snap != null && snap.isInventoryOpen;
            if (_panelRoot != null && _panelRoot.activeSelf != open)
            {
                _panelRoot.SetActive(open);
                if (open) SetActiveTab(true);
            }
            if (open) RefreshAll();
        }

        public void SetActiveTab(bool showCrafting)
        {
            _showingCrafting = showCrafting;
            if (_craftingRoot != null) _craftingRoot.SetActive(showCrafting);
            if (_inventoryRoot != null) _inventoryRoot.SetActive(!showCrafting);

            if (_modeCraftingButton != null)
            {
                Image img = _modeCraftingButton.GetComponent<Image>();
                if (img != null) img.color = showCrafting ? TabActiveBg : TabIdleBg;
            }
            if (_modeInventoryButton != null)
            {
                Image img = _modeInventoryButton.GetComponent<Image>();
                if (img != null) img.color = !showCrafting ? TabActiveBg : TabIdleBg;
            }
            RefreshAll();
        }

        public void SetFilter(RecipeFilterTab tab)
        {
            _activeFilter = tab;
            if (_recipes != null && (_selectedRecipeIndex < 0 || _selectedRecipeIndex >= _recipes.Length || !MatchesFilter(_recipes[_selectedRecipeIndex], tab)))
            {
                for (int i = 0; i < _recipes.Length; i++)
                {
                    if (MatchesFilter(_recipes[i], tab)) { _selectedRecipeIndex = i; break; }
                }
            }
            RefreshAll();
        }

        public void SelectRecipeIndex(int index)
        {
            if (_recipes == null || index < 0 || index >= _recipes.Length) return;
            _selectedRecipeIndex = index;
            RefreshAll();
        }

        private void SelectInventorySlot(int slotIndex)
        {
            _selectedInvSlot = slotIndex;
            if (slotIndex < 8)
            {
                _inventoryActionEvent?.Raise(new InventorySlotAction { slotIndex = slotIndex, kind = SlotActionKind.SelectHotbar });
            }
            RefreshInventoryTab();
        }

        private void BeginCraftAction()
        {
            if (_isCraftingAnim || _latestSnapshot == null || _recipes == null) return;
            if (_selectedRecipeIndex < 0 || _selectedRecipeIndex >= _recipes.Length) return;

            CraftingRecipeSO recipe = _recipes[_selectedRecipeIndex];
            if (recipe == null || _latestSnapshot.EvaluateRecipe(recipe) != RecipeCraftStatus.Craftable) return;

            _pendingCraftRecipe = recipe;
            _isCraftingAnim = true;
            _craftAnimTimer = 0f;
            if (_craftButtonText != null) _craftButtonText.text = "CRAFTING...";
        }

        public void RefreshAll()
        {
            if (_latestSnapshot == null) return;

            if (_stationHeaderText != null)
                _stationHeaderText.text = $"STATION: {_latestSnapshot.nearbyStation.ToString().ToUpperInvariant()}";

            if (_modeInventoryLabel != null)
                _modeInventoryLabel.text = $"INVENTORY ({_latestSnapshot.usedSlotCount}/24)";

            RefreshFilterButtons();
            if (_showingCrafting)
            {
                RefreshRecipeList();
                RefreshSelectedRecipeDetails();
            }
            else
            {
                RefreshInventoryTab();
            }
        }

        private void RefreshFilterButtons()
        {
            if (_filterButtons == null) return;
            for (int i = 0; i < _filterButtons.Length; i++)
            {
                if (_filterButtons[i] == null) continue;
                Image img = _filterButtons[i].GetComponent<Image>();
                if (img != null) img.color = (i == (int)_activeFilter) ? TabActiveBg : TabIdleBg;
            }
        }

        private void RefreshRecipeList()
        {
            if (_recipes == null || _recipeButtons == null) return;
            int count = Mathf.Min(_recipes.Length, _recipeButtons.Length);
            for (int i = 0; i < count; i++)
            {
                CraftingRecipeSO r = _recipes[i];
                bool visible = r != null && r.outputItem != null && MatchesFilter(r, _activeFilter);
                _recipeButtons[i].gameObject.SetActive(visible);
                if (!visible) continue;

                RecipeCraftStatus status = _latestSnapshot.EvaluateRecipe(r);
                bool selected = i == _selectedRecipeIndex;

                Image bg = _recipeButtons[i].GetComponent<Image>();
                if (bg != null) bg.color = selected ? RowSelectedBg : RowIdleBg;

                if (_recipeSwatches != null && i < _recipeSwatches.Length && _recipeSwatches[i] != null)
                    _recipeSwatches[i].color = r.outputItem.accentColor;

                if (_recipeNames != null && i < _recipeNames.Length && _recipeNames[i] != null)
                {
                    _sb.Clear();
                    _sb.Append(r.outputItem.displayName);
                    if (r.outputCount > 1) _sb.Append(" x").Append(r.outputCount);
                    if (r.requiredStation != CraftingStationType.Hand)
                        _sb.Append(" <color=#94A3B8>[").Append(r.requiredStation).Append("]</color>");
                    _recipeNames[i].text = _sb.ToString();
                }

                if (_recipeStatusMarks != null && i < _recipeStatusMarks.Length && _recipeStatusMarks[i] != null)
                {
                    if (status == RecipeCraftStatus.Craftable)
                    {
                        _recipeStatusMarks[i].text = "✓";
                        _recipeStatusMarks[i].color = ReadyEmerald;
                    }
                    else if (status == RecipeCraftStatus.NeedsStation)
                    {
                        _recipeStatusMarks[i].text = "⚒";
                        _recipeStatusMarks[i].color = EmberAmber;
                    }
                    else
                    {
                        _recipeStatusMarks[i].text = "✗";
                        _recipeStatusMarks[i].color = MissingCoral;
                    }
                }
            }
        }

        private void RefreshSelectedRecipeDetails()
        {
            if (_recipes == null || _selectedRecipeIndex < 0 || _selectedRecipeIndex >= _recipes.Length) return;
            CraftingRecipeSO r = _recipes[_selectedRecipeIndex];
            if (r == null || r.outputItem == null) return;

            ItemDataSO outItem = r.outputItem;
            _previewStage?.ShowItem(outItem);

            RecipeCraftStatus status = _latestSnapshot.EvaluateRecipe(r);

            if (_detailTitleText != null)
                _detailTitleText.text = $"{outItem.displayName.ToUpperInvariant()}  <color=#F59E0B>x{r.outputCount}</color>";
            if (_detailCategoryText != null)
                _detailCategoryText.text = $"{outItem.category.ToString().ToUpperInvariant()} · Station: {r.requiredStation.ToString().ToUpperInvariant()}";
            if (_detailDescText != null)
                _detailDescText.text = outItem.description;
            if (_detailStatsText != null)
                _detailStatsText.text = BuildItemStatsText(outItem);

            if (_stationBadgeText != null)
            {
                bool stationOk = _latestSnapshot.freeBuildCost || r.requiredStation == CraftingStationType.Hand || _latestSnapshot.nearbyStation == r.requiredStation;
                _stationBadgeText.text = stationOk
                    ? $"{r.requiredStation.ToString().ToUpperInvariant()} · READY"
                    : $"REQUIRES {r.requiredStation.ToString().ToUpperInvariant()} NEARBY";
                _stationBadgeText.color = stationOk ? ReadyEmerald : EmberAmber;
                if (_stationBadgeBg != null)
                {
                    _stationBadgeBg.color = stationOk
                        ? new Color(0.08f, 0.24f, 0.18f, 0.88f)
                        : new Color(0.28f, 0.18f, 0.08f, 0.88f);
                }
            }

            if (_ingredientRows != null)
            {
                int ingLen = r.ingredients != null ? r.ingredients.Length : 0;
                for (int i = 0; i < _ingredientRows.Length; i++)
                {
                    if (_ingredientRows[i] == null) continue;
                    bool active = i < ingLen && r.ingredients[i].item != null;
                    _ingredientRows[i].SetActive(active);
                    if (!active) continue;

                    IngredientAmount ing = r.ingredients[i];
                    int have = _latestSnapshot.CountOf(ing.item);
                    int need = _latestSnapshot.freeBuildCost ? 0 : ing.count;
                    bool enough = have >= need;

                    if (_ingredientSwatches != null && i < _ingredientSwatches.Length && _ingredientSwatches[i] != null)
                        _ingredientSwatches[i].color = ing.item.accentColor;

                    if (_ingredientNames != null && i < _ingredientNames.Length && _ingredientNames[i] != null)
                    {
                        _ingredientNames[i].text = ing.item.displayName;
                        _ingredientNames[i].color = enough ? Color.white : new Color(0.95f, 0.78f, 0.78f);
                    }

                    if (_ingredientCounts != null && i < _ingredientCounts.Length && _ingredientCounts[i] != null)
                    {
                        _ingredientCounts[i].text = _latestSnapshot.freeBuildCost ? "FREE" : $"[{have} / {need}]";
                        _ingredientCounts[i].color = enough ? ReadyEmerald : MissingCoral;
                    }
                }
            }

            if (_craftButton != null && _craftButtonText != null)
            {
                bool canCraft = status == RecipeCraftStatus.Craftable;
                _craftButton.interactable = canCraft;
                Image btnImg = _craftButton.GetComponent<Image>();
                if (btnImg != null)
                {
                    btnImg.color = canCraft ? new Color(0.86f, 0.50f, 0.12f, 0.96f) : new Color(0.16f, 0.20f, 0.26f, 0.78f);
                }

                if (!_isCraftingAnim)
                {
                    if (canCraft)
                        _craftButtonText.text = $"CRAFT x{r.outputCount}";
                    else if (status == RecipeCraftStatus.NeedsStation)
                        _craftButtonText.text = $"CẦN TRẠM: {r.requiredStation.ToString().ToUpperInvariant()}";
                    else
                        _craftButtonText.text = "THIẾU NGUYÊN LIỆU";
                    _craftButtonText.color = canCraft ? Color.white : new Color(0.65f, 0.72f, 0.80f);
                }
            }
        }

        private void RefreshInventoryTab()
        {
            if (_latestSnapshot == null || _latestSnapshot.slots == null || _inventoryButtons == null) return;
            int count = Mathf.Min(_latestSnapshot.slots.Length, _inventoryButtons.Length);
            for (int i = 0; i < count; i++)
            {
                ItemStack s = _latestSnapshot.slots[i];
                bool selected = i == _selectedInvSlot;
                Image img = _inventoryButtons[i].GetComponent<Image>();
                if (img != null) img.color = selected ? RowSelectedBg : RowIdleBg;

                if (_inventoryButtonTexts != null && i < _inventoryButtonTexts.Length && _inventoryButtonTexts[i] != null)
                {
                    _inventoryButtonTexts[i].text = s.IsEmpty
                        ? $"<color=#475569>{i + 1}\n—</color>"
                        : $"{s.item.displayName}\n<color=#F59E0B>x{s.count}</color>";
                }
            }

            ItemStack active = (_selectedInvSlot >= 0 && _selectedInvSlot < _latestSnapshot.slots.Length)
                ? _latestSnapshot.slots[_selectedInvSlot]
                : default;
            if (!active.IsEmpty)
            {
                _previewStage?.ShowItem(active.item);
                if (_invDetailTitleText != null) _invDetailTitleText.text = $"{active.item.displayName} (x{active.count})";
                if (_invDetailDescText != null) _invDetailDescText.text = $"{active.item.description}\n\n{BuildItemStatsText(active.item)}";
                if (_invUseButton != null) _invUseButton.interactable = active.item.isFood || active.item.category == ItemCategory.Consumable;
                if (_invDropButton != null) _invDropButton.interactable = true;
            }
            else
            {
                if (_invDetailTitleText != null) _invDetailTitleText.text = "Empty Slot";
                if (_invDetailDescText != null) _invDetailDescText.text = "Select an item in your pack to inspect its 3D model, consume it, or drop it.";
                if (_invUseButton != null) _invUseButton.interactable = false;
                if (_invDropButton != null) _invDropButton.interactable = false;
            }
        }

        private string BuildItemStatsText(ItemDataSO item)
        {
            if (item == null) return string.Empty;
            _sb.Clear();
            if (item.attackDamage > 0f && (item.category == ItemCategory.Tool || item.category == ItemCategory.Weapon))
            {
                _sb.Append("Damage: ").Append(Mathf.RoundToInt(item.attackDamage));
                if (item.treeDamageMultiplier > 1.05f) _sb.Append(" · Tree ").Append(item.treeDamageMultiplier.ToString("0.0")).Append('x');
                if (item.rockDamageMultiplier > 1.05f) _sb.Append(" · Rock ").Append(item.rockDamageMultiplier.ToString("0.0")).Append('x');
                _sb.Append('\n');
            }
            if (item.hasDurability) _sb.Append("Durability: ").Append(Mathf.RoundToInt(item.maxDurability)).Append('\n');
            if (item.isFood)
            {
                _sb.Append("Nutrition: +").Append(Mathf.RoundToInt(item.nutritionBonusHp)).Append(" MaxHP · +")
                   .Append(Mathf.RoundToInt(item.nutritionBonusStamina)).Append(" MaxStam (")
                   .Append(Mathf.RoundToInt(item.nutritionDurationSeconds)).Append("s)\n");
            }
            if (item.instantHpRestore > 0f) _sb.Append("Heal: +").Append(Mathf.RoundToInt(item.instantHpRestore)).Append(" HP  ");
            if (item.instantThirstRestore > 0f) _sb.Append("Thirst: +").Append(Mathf.RoundToInt(item.instantThirstRestore)).Append("  ");
            if (item.instantWarmthRestore > 0f) _sb.Append("Warmth: +").Append(Mathf.RoundToInt(item.instantWarmthRestore)).Append("  ");
            if (item.isCampfireFuel) _sb.Append("Fuel Burn: +").Append(Mathf.RoundToInt(item.fuelBurnSeconds)).Append("s");
            if (item.repelsShadowStalkers) _sb.Append("Repels Shadow Stalkers (+Warmth)");
            return _sb.ToString().Trim();
        }

        private static bool MatchesFilter(CraftingRecipeSO r, RecipeFilterTab tab)
        {
            if (r == null || r.outputItem == null) return false;
            ItemCategory cat = r.outputItem.category;
            switch (tab)
            {
                case RecipeFilterTab.Tools:
                    return cat == ItemCategory.Tool || cat == ItemCategory.Weapon || cat == ItemCategory.Ammo;
                case RecipeFilterTab.Food:
                    return cat == ItemCategory.Food || cat == ItemCategory.Consumable || cat == ItemCategory.Farming;
                case RecipeFilterTab.BuildRelics:
                    return cat == ItemCategory.Resource || cat == ItemCategory.Deployable || cat == ItemCategory.Relic;
                default:
                    return true;
            }
        }
    }
}
