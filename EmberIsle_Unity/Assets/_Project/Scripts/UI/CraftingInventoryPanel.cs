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

        [Header("Inventory Tab (24 Slots) & Minecraft Drag-Drop")]
        [SerializeField] private Button[] _inventoryButtons;
        [SerializeField] private Text[] _inventoryButtonTexts;
        [SerializeField] private Image[] _inventorySwatches;
        [SerializeField] private Image[] _inventoryIcons;
        [SerializeField] private Sprite[] _categoryIcons;
        [SerializeField] private Text _invDetailTitleText;
        [SerializeField] private Text _invDetailDescText;
        [SerializeField] private Button _invUseButton;
        [SerializeField] private Button _invDropButton;
        [SerializeField] private GameObject _dragGhostRoot;
        [SerializeField] private Image _dragGhostSwatch;
        [SerializeField] private Text _dragGhostLabel;
        [SerializeField] private InputField _recipeSearchInput;
        [SerializeField] private RectTransform _recipeScrollContent;

        private InventorySnapshot _latestSnapshot;
        private RecipeFilterTab _activeFilter = RecipeFilterTab.All;
        private string _searchQuery = string.Empty;
        private bool _showingCrafting = true;
        private int _selectedRecipeIndex;
        private int _selectedInvSlot;
        private int _draggingSourceSlot = -1;
        private Vector2 _dragPointerPos;
        private ItemDataSO _lastGhostItem;
        private int _lastGhostCount = -1;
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
            Button invDropButton,
            Image[] inventorySwatches = null,
            GameObject dragGhostRoot = null,
            Image dragGhostSwatch = null,
            Text dragGhostLabel = null,
            InputField recipeSearchInput = null,
            RectTransform recipeScrollContent = null,
            Image[] inventoryIcons = null,
            Sprite[] categoryIcons = null)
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
            _inventorySwatches = inventorySwatches;
            _dragGhostRoot = dragGhostRoot;
            _dragGhostSwatch = dragGhostSwatch;
            _dragGhostLabel = dragGhostLabel;
            _recipeSearchInput = recipeSearchInput;
            _recipeScrollContent = recipeScrollContent;
            _inventoryIcons = inventoryIcons;
            _categoryIcons = categoryIcons;
        }

        private void OnEnable()
        {
            if (_inventorySnapshotEvent != null) _inventorySnapshotEvent.Raised += HandleSnapshot;
        }

        private void OnDisable()
        {
            if (_inventorySnapshotEvent != null) _inventorySnapshotEvent.Raised -= HandleSnapshot;
            if (_dragGhostRoot != null) _dragGhostRoot.SetActive(false);
        }

        private void Start()
        {
            WireCallbacks();
            if (_craftProgressFill != null) _craftProgressFill.fillAmount = 0f;
            if (_dragGhostRoot != null) _dragGhostRoot.SetActive(false);
            SetActiveTab(true);
            if (_panelRoot != null) _panelRoot.SetActive(false);
        }

        private void WireCallbacks()
        {
            if (_modeCraftingButton != null) _modeCraftingButton.onClick.AddListener(() => SetActiveTab(true));
            if (_modeInventoryButton != null) _modeInventoryButton.onClick.AddListener(() => SetActiveTab(false));
            if (_recipeSearchInput != null)
            {
                _recipeSearchInput.onValueChanged.AddListener(q =>
                {
                    _searchQuery = q != null ? q.Trim() : string.Empty;
                    RefreshRecipeList();
                });
            }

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
                        InventorySlotInteractHandler handler = _inventoryButtons[i].GetComponent<InventorySlotInteractHandler>();
                        if (handler == null) handler = _inventoryButtons[i].gameObject.AddComponent<InventorySlotInteractHandler>();
                        handler.Configure(
                            slotIdx,
                            _inventoryActionEvent,
                            () => _panelRoot != null && _panelRoot.activeSelf && !_showingCrafting,
                            SelectInventorySlot,
                            (pos, srcSlot) =>
                            {
                                _draggingSourceSlot = srcSlot;
                                _dragPointerPos = pos;
                            },
                            () => _draggingSourceSlot = -1);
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
            if (_panelRoot == null || !_panelRoot.activeSelf)
            {
                if (_dragGhostRoot != null && _dragGhostRoot.activeSelf) _dragGhostRoot.SetActive(false);
                return;
            }

            UpdateDragGhostVisual();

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
                else
                {
                    _draggingSourceSlot = -1;
                    if (_dragGhostRoot != null) _dragGhostRoot.SetActive(false);
                }
            }
            if (open) RefreshAll();
        }

        private void UpdateDragGhostVisual()
        {
            if (_dragGhostRoot == null) return;

            ItemStack held = default;
            if (_draggingSourceSlot >= 0 && _latestSnapshot != null && _latestSnapshot.slots != null && _draggingSourceSlot < _latestSnapshot.slots.Length)
            {
                held = _latestSnapshot.slots[_draggingSourceSlot];
            }
            else if (_latestSnapshot != null && !_latestSnapshot.cursorStack.IsEmpty)
            {
                held = _latestSnapshot.cursorStack;
                Mouse m = Mouse.current;
                if (m != null) _dragPointerPos = m.position.ReadValue();
            }

            bool show = !held.IsEmpty;
            if (_dragGhostRoot.activeSelf != show) _dragGhostRoot.SetActive(show);
            if (!show)
            {
                _lastGhostItem = null;
                _lastGhostCount = -1;
                return;
            }

            _dragGhostRoot.transform.position = _dragPointerPos + new Vector2(18f, -18f);
            if (held.item != _lastGhostItem || held.count != _lastGhostCount)
            {
                _lastGhostItem = held.item;
                _lastGhostCount = held.count;
                if (_dragGhostSwatch != null)
                {
                    ApplyItemIcon(_dragGhostSwatch, held.item, 0.55f);
                }
                if (_dragGhostLabel != null)
                {
                    _dragGhostLabel.text = held.item.hasDurability
                        ? held.item.displayName
                        : $"{held.item.displayName} x{held.count}";
                }
            }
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
            int visibleCount = 0;
            for (int i = 0; i < count; i++)
            {
                CraftingRecipeSO r = _recipes[i];
                bool visible = r != null && r.outputItem != null && MatchesFilter(r, _activeFilter) && MatchesSearch(r);
                _recipeButtons[i].gameObject.SetActive(visible);
                if (!visible) continue;
                visibleCount++;

                RecipeCraftStatus status = _latestSnapshot.EvaluateRecipe(r);
                bool selected = i == _selectedRecipeIndex;

                Image bg = _recipeButtons[i].GetComponent<Image>();
                if (bg != null) bg.color = selected ? RowSelectedBg : RowIdleBg;

                if (_recipeSwatches != null && i < _recipeSwatches.Length && _recipeSwatches[i] != null)
                {
                    ApplyItemIcon(_recipeSwatches[i], r.outputItem, 0.6f);
                }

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

            if (_recipeScrollContent != null)
            {
                float h = Mathf.Max(50f, visibleCount * 50f + 12f);
                Vector2 sd = _recipeScrollContent.sizeDelta;
                if (!Mathf.Approximately(sd.y, h))
                {
                    sd.y = h;
                    _recipeScrollContent.sizeDelta = sd;
                }
            }
        }

        private bool MatchesSearch(CraftingRecipeSO r)
        {
            if (string.IsNullOrEmpty(_searchQuery)) return true;
            if (r.outputItem != null && r.outputItem.displayName.IndexOf(_searchQuery, System.StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
            if (r.outputItem != null && !string.IsNullOrEmpty(r.outputItem.foodBuffSummary) &&
                r.outputItem.foodBuffSummary.IndexOf(_searchQuery, System.StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
            if (r.ingredients != null)
            {
                for (int i = 0; i < r.ingredients.Length; i++)
                {
                    if (r.ingredients[i].item != null &&
                        r.ingredients[i].item.displayName.IndexOf(_searchQuery, System.StringComparison.OrdinalIgnoreCase) >= 0)
                        return true;
                }
            }
            return false;
        }

        private void ApplyItemIcon(Image img, ItemDataSO item, float fallbackTintWeight = 0.6f)
        {
            if (img == null || item == null) return;
            img.preserveAspect = true;
            if (item.icon != null)
            {
                img.sprite = item.icon;
                img.color = Color.white;
                return;
            }
            if (_categoryIcons != null && _categoryIcons.Length > 0)
            {
                int idx = Mathf.Clamp((int)item.category, 0, _categoryIcons.Length - 1);
                if (_categoryIcons[idx] != null) img.sprite = _categoryIcons[idx];
            }
            Color c = item.useVisualTint ? item.visualTint : item.accentColor;
            img.color = Color.Lerp(Color.white, c, fallbackTintWeight);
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
                _stationBadgeText.color = stationOk ? ReadyEmerald : MissingCoral;
                if (_stationBadgeBg != null)
                {
                    _stationBadgeBg.color = stationOk
                        ? new Color(0.08f, 0.24f, 0.18f, 0.90f)
                        : new Color(0.28f, 0.11f, 0.12f, 0.90f);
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
                    {
                        ApplyItemIcon(_ingredientSwatches[i], ing.item, 0.6f);
                    }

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

                if (_inventorySwatches != null && i < _inventorySwatches.Length && _inventorySwatches[i] != null)
                {
                    _inventorySwatches[i].enabled = !s.IsEmpty;
                    if (!s.IsEmpty)
                    {
                        _inventorySwatches[i].color = s.item.useVisualTint ? s.item.visualTint : s.item.accentColor;
                    }
                }

                if (_inventoryIcons != null && i < _inventoryIcons.Length && _inventoryIcons[i] != null)
                {
                    _inventoryIcons[i].enabled = !s.IsEmpty;
                    if (!s.IsEmpty)
                    {
                        ApplyItemIcon(_inventoryIcons[i], s.item, 0.6f);
                    }
                }

                if (_inventoryButtonTexts != null && i < _inventoryButtonTexts.Length && _inventoryButtonTexts[i] != null)
                {
                    bool hasIcon = _inventoryIcons != null && i < _inventoryIcons.Length && _inventoryIcons[i] != null;
                    string shortName = !s.IsEmpty ? ShortInvName(s.item.displayName) : string.Empty;
                    if (hasIcon)
                    {
                        _inventoryButtonTexts[i].text = s.IsEmpty
                            ? "<color=#475569>—</color>"
                            : (s.item.hasDurability
                                ? $"{shortName}\n<color=#34D399>{Mathf.RoundToInt(s.durability)}</color>"
                                : $"{shortName}\n<color=#F59E0B>x{s.count}</color>");
                    }
                    else
                    {
                        string prefix = i < 8 ? $"<color=#38BDF8>[H{i + 1}]</color> " : $"<color=#64748B>{i + 1}</color> ";
                        _inventoryButtonTexts[i].text = s.IsEmpty
                            ? $"{prefix}\n<color=#475569>—</color>"
                            : (s.item.hasDurability
                                ? $"{prefix}\n{shortName}\n<color=#34D399>{Mathf.RoundToInt(s.durability)}</color>"
                                : $"{prefix}\n{shortName}\n<color=#F59E0B>x{s.count}</color>");
                    }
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

        private static string ShortInvName(string full)
        {
            if (string.IsNullOrEmpty(full)) return string.Empty;
            return full.Length <= 15 ? full : full.Substring(0, 14) + "…";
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
                    return cat == ItemCategory.Food || cat == ItemCategory.Consumable || cat == ItemCategory.Farming || r.outputItem.isCookingSpice;
                case RecipeFilterTab.BuildRelics:
                    return cat == ItemCategory.Resource || cat == ItemCategory.Deployable || cat == ItemCategory.Relic;
                default:
                    return true;
            }
        }
    }
}
