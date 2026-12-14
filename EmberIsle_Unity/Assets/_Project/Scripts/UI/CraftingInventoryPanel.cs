using System.Text;
using UnityEngine;
using UnityEngine.UI;
using EmberIsle.Core;
using EmberIsle.Gameplay;

namespace EmberIsle.UI
{
    public sealed class CraftingInventoryPanel : MonoBehaviour
    {
        [SerializeField] private GameObject _panelRoot;
        [SerializeField] private CraftingRecipeSO[] _recipes;
        [SerializeField] private Button[] _inventoryButtons;
        [SerializeField] private Text[] _inventoryButtonTexts;
        [SerializeField] private Button[] _recipeButtons;
        [SerializeField] private Text[] _recipeButtonTexts;
        [SerializeField] private Text _inspectorTitleText;
        [SerializeField] private Text _inspectorDescText;
        [SerializeField] private Text _stationHeaderText;
        [SerializeField] private ItemPreviewStageController _previewStage;

        private PlayerSurvivalController _player;
        private GameSessionManager _session;
        private ISfxService _sfx;
        private readonly StringBuilder _sb = new StringBuilder(128);

        public void Configure(
            GameObject panelRoot,
            CraftingRecipeSO[] recipes,
            Button[] inventoryButtons, Text[] inventoryButtonTexts,
            Button[] recipeButtons, Text[] recipeButtonTexts,
            Text inspectorTitleText, Text inspectorDescText, Text stationHeaderText,
            ItemPreviewStageController previewStage)
        {
            _panelRoot = panelRoot;
            _recipes = recipes;
            _inventoryButtons = inventoryButtons;
            _inventoryButtonTexts = inventoryButtonTexts;
            _recipeButtons = recipeButtons;
            _recipeButtonTexts = recipeButtonTexts;
            _inspectorTitleText = inspectorTitleText;
            _inspectorDescText = inspectorDescText;
            _stationHeaderText = stationHeaderText;
            _previewStage = previewStage;
        }

        private void Awake()
        {
            _player = FindFirstObjectByType<PlayerSurvivalController>();
            _session = FindFirstObjectByType<GameSessionManager>();
            _sfx = FindFirstObjectByType<AudioManager>();
        }

        private void OnEnable()
        {
            if (_session != null) _session.OnSessionUiStateChanged += SyncVisibility;
            if (_player != null) _player.Inventory.OnChanged += RefreshAll;
        }

        private void OnDisable()
        {
            if (_session != null) _session.OnSessionUiStateChanged -= SyncVisibility;
            if (_player != null) _player.Inventory.OnChanged -= RefreshAll;
        }

        private void Start()
        {
            WireButtonCallbacks();
            SyncVisibility();
        }

        private void WireButtonCallbacks()
        {
            if (_inventoryButtons != null)
            {
                for (int i = 0; i < _inventoryButtons.Length; i++)
                {
                    int slotIndex = i;
                    if (_inventoryButtons[i] != null)
                    {
                        _inventoryButtons[i].onClick.AddListener(() => OnInventorySlotClicked(slotIndex));
                    }
                }
            }

            if (_recipeButtons != null)
            {
                for (int i = 0; i < _recipeButtons.Length; i++)
                {
                    int recipeIndex = i;
                    if (_recipeButtons[i] != null)
                    {
                        _recipeButtons[i].onClick.AddListener(() => OnRecipeClicked(recipeIndex));
                    }
                }
            }
        }

        private void SyncVisibility()
        {
            bool open = _session != null && _session.IsInventoryOpen;
            if (_panelRoot != null) _panelRoot.SetActive(open);
            if (open) RefreshAll();
        }

        public void RefreshAll()
        {
            if (_player == null) return;

            if (_stationHeaderText != null)
            {
                _stationHeaderText.text = $"STATION: {_player.NearbyStation.ToString().ToUpperInvariant()}";
            }

            if (_inventoryButtonTexts != null)
            {
                int slotCount = Mathf.Min(_player.Inventory.SlotCount, _inventoryButtonTexts.Length);
                for (int i = 0; i < slotCount; i++)
                {
                    ItemStack s = _player.Inventory.GetSlot(i);
                    _inventoryButtonTexts[i].text = s.IsEmpty ? "-" : $"{s.item.displayName}\nx{s.count}";
                }
            }

            bool freeCraft = _session != null && _session.ActiveMode != null && _session.ActiveMode.freeBuildCost;
            if (_recipes != null && _recipeButtonTexts != null)
            {
                int rCount = Mathf.Min(_recipes.Length, _recipeButtonTexts.Length);
                for (int i = 0; i < rCount; i++)
                {
                    CraftingRecipeSO r = _recipes[i];
                    if (r == null) continue;
                    RecipeCraftStatus status = CraftingLogic.EvaluateRecipe(r, _player.Inventory, _player.NearbyStation, freeCraft);
                    _recipeButtonTexts[i].text = FormatRecipeLabel(r, status);
                    if (_recipeButtons != null && i < _recipeButtons.Length && _recipeButtons[i] != null)
                    {
                        Image img = _recipeButtons[i].GetComponent<Image>();
                        if (img != null)
                        {
                            img.color = status == RecipeCraftStatus.Craftable
                                ? new Color(0.16f, 0.45f, 0.28f, 0.85f)
                                : (status == RecipeCraftStatus.NeedsStation
                                    ? new Color(0.45f, 0.30f, 0.12f, 0.78f)
                                    : new Color(0.14f, 0.17f, 0.22f, 0.78f));
                        }
                    }
                }
            }

            InspectItem(_player.ActiveHeldItem);
        }

        private string FormatRecipeLabel(CraftingRecipeSO r, RecipeCraftStatus status)
        {
            _sb.Clear();
            _sb.Append(r.outputItem.displayName);
            if (r.outputCount > 1) _sb.Append(" x").Append(r.outputCount);
            if (r.requiredStation != CraftingStationType.Hand)
                _sb.Append(" [").Append(r.requiredStation).Append(']');
            _sb.Append('\n');

            if (r.ingredients != null)
            {
                for (int i = 0; i < r.ingredients.Length; i++)
                {
                    IngredientAmount ing = r.ingredients[i];
                    if (ing.item == null) continue;
                    int have = _player.Inventory.CountOf(ing.item);
                    if (i > 0) _sb.Append(", ");
                    _sb.Append(ing.item.displayName).Append(' ').Append(have).Append('/').Append(ing.count);
                }
            }

            if (status == RecipeCraftStatus.NeedsStation) _sb.Append(" (Need Station)");
            return _sb.ToString();
        }

        private void OnInventorySlotClicked(int slotIndex)
        {
            if (_player == null) return;
            ItemStack stack = _player.Inventory.GetSlot(slotIndex);
            if (stack.IsEmpty) return;

            InspectItem(stack.item);
            if (slotIndex < _player.Inventory.HotbarCount)
            {
                _player.SelectHotbar(slotIndex);
            }
            if (stack.item.isFood || stack.item.category == ItemCategory.Consumable)
            {
                _player.TryConsumeSlot(slotIndex);
            }
            _sfx?.PlayUiSfx(SfxKind.UiClick);
        }

        private void OnRecipeClicked(int recipeIndex)
        {
            if (_player == null || _recipes == null || recipeIndex < 0 || recipeIndex >= _recipes.Length) return;
            CraftingRecipeSO recipe = _recipes[recipeIndex];
            InspectItem(recipe.outputItem);

            bool freeCraft = _session != null && _session.ActiveMode != null && _session.ActiveMode.freeBuildCost;
            if (CraftingLogic.TryCraft(recipe, _player.Inventory, _player.NearbyStation, freeCraft))
            {
                _sfx?.PlayUiSfx(SfxKind.CraftChime, 0.85f);
                _player.ShowToast($"Crafted {recipe.outputItem.displayName}!");
                RefreshAll();
            }
            else
            {
                _sfx?.PlayUiSfx(SfxKind.UiClick, 0.6f);
                _player.ShowToast("Missing materials or required station!");
            }
        }

        public void InspectItem(ItemDataSO item)
        {
            if (item == null)
            {
                if (_inspectorTitleText != null) _inspectorTitleText.text = "3D Item Inspector";
                if (_inspectorDescText != null) _inspectorDescText.text = "Click any inventory item or recipe to rotate & inspect its 3D model.";
                return;
            }

            if (_inspectorTitleText != null) _inspectorTitleText.text = $"{item.displayName} ({item.category})";
            if (_inspectorDescText != null)
            {
                string extra = item.isFood
                    ? $"\nNutrition: +{item.nutritionBonusHp:0} MaxHP, +{item.nutritionBonusStamina:0} MaxStam"
                    : (item.attackDamage > 0f ? $"\nDamage: {item.attackDamage:0}" : string.Empty);
                _inspectorDescText.text = item.description + extra;
            }
            _previewStage?.ShowItem(item);
        }
    }
}
