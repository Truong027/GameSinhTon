using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Gameplay
{
    public sealed class CookingPotStation : MonoBehaviour, IInteractable, IWarmthSource, IStationProvider, IWorldBadgeSource
    {
        public static CookingPotStation ActiveOpenPot { get; private set; }

        [Header("Recipes & Event Channels")]
        [SerializeField] private CraftingRecipeSO[] _potRecipes;
        [SerializeField] private CookingPotSnapshotEventChannelSO _potSnapshotEvent;
        [SerializeField] private CookingPotActionEventChannelSO _potActionEvent;
        [SerializeField] private ItemToastEventChannelSO _itemToastEvent;

        [Header("Visuals & Warmth")]
        [SerializeField] private float _warmthRadius = 7.5f;
        [SerializeField] private float _warmthBonus = 15f;
        [SerializeField] private Light _fireLight;
        [SerializeField] private ParticleSystem _flameParticles;
        [SerializeField] private ParticleSystem _steamParticles;

        public CookingPotModel Model { get; } = new CookingPotModel();
        public CraftingRecipeSO[] PotRecipes => _potRecipes;
        public CraftingStationType StationType => CraftingStationType.CookingPot;
        public bool IsWarmthActive => Model.FuelRemainingSeconds > 0f;
        public float WarmthRadius => _warmthRadius;
        public float WarmthBonus => _warmthBonus;
        public bool RepelsShadowStalkers => Model.FuelRemainingSeconds > 0f;
        public Vector3 Position => transform.position;

        private PlayerSurvivalController _player;
        private GameSessionManager _session;
        private ISfxService _sfx;
        private string _statusMessage = "Add fuel, seafood/produce & spices";
        private float _emitTimer;
        private bool _wasLit;

        public void Configure(
            CraftingRecipeSO[] potRecipes,
            CookingPotSnapshotEventChannelSO snapshotEv,
            CookingPotActionEventChannelSO actionEv,
            ItemToastEventChannelSO toastEv,
            Light fireLight,
            ParticleSystem flameParticles,
            ParticleSystem steamParticles)
        {
            _potRecipes = potRecipes;
            _potSnapshotEvent = snapshotEv;
            _potActionEvent = actionEv;
            _itemToastEvent = toastEv;
            _fireLight = fireLight;
            _flameParticles = flameParticles;
            _steamParticles = steamParticles;
        }

        private void Awake()
        {
            _player = FindAnyObjectByType<PlayerSurvivalController>();
            _session = FindAnyObjectByType<GameSessionManager>();
            _sfx = FindAnyObjectByType<AudioManager>();
            UpdateFireVisuals();
        }

        private void OnEnable()
        {
            if (_potActionEvent != null) _potActionEvent.Raised += HandleAction;
        }

        private void OnDisable()
        {
            if (_potActionEvent != null) _potActionEvent.Raised -= HandleAction;
            if (ActiveOpenPot == this) ActiveOpenPot = null;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            bool wasCooking = Model.IsCooking;
            Model.Tick(dt, out ItemDataSO completedItem, out int completedCount);

            if (completedItem != null)
            {
                _statusMessage = $"Ready: {completedItem.displayName} x{completedCount}!";
                _sfx?.PlaySfx(SfxKind.CookComplete, transform.position, 0.85f);
                _itemToastEvent?.Raise(new ItemToastPayload
                {
                    item = completedItem,
                    title = $"Cooked {completedItem.displayName}!",
                    subtitle = string.IsNullOrEmpty(completedItem.foodBuffSummary) ? "Collect from Cooking Pot" : completedItem.foodBuffSummary,
                    kind = ToastKind.Crafted
                });
                if (ActiveOpenPot == this) PublishSnapshot(isOpen: true);
            }

            bool isLit = IsWarmthActive || Model.IsCooking;
            if (_fireLight != null && isLit)
            {
                float n = Mathf.PerlinNoise(Time.time * 8.2f, 3.1f);
                _fireLight.intensity = 2.6f + n * 1.15f;
            }
            if (isLit != _wasLit)
            {
                _wasLit = isLit;
                UpdateFireVisuals();
            }

            if (ActiveOpenPot == this && (wasCooking || Model.IsCooking || Model.FuelRemainingSeconds > 0f))
            {
                _emitTimer += dt;
                if (_emitTimer >= 0.12f)
                {
                    _emitTimer = 0f;
                    PublishSnapshot(isOpen: true);
                }
            }
        }

        public string GetPromptLabel(IItemCollector collector)
        {
            if (!Model.OutputSlot.IsEmpty) return $"Open Cooking Pot ({Model.OutputSlot.item.displayName} Ready!)";
            if (Model.IsCooking) return $"Open Cooking Pot ({Mathf.RoundToInt(Model.CookProgress * 100f)}%)";
            return "Open Cooking Pot";
        }

        public string GetPromptSubLabel(IItemCollector collector)
        {
            return IsWarmthActive ? $"Lit ({Model.FuelRemainingSeconds:0}s fuel) · Fuel + 3 Ingredients + 2 Spices" : "Add Fuel, Ingredients & Spices";
        }

        public bool CanInteract(IItemCollector collector) => true;

        public void Interact(IItemCollector collector)
        {
            OpenForPlayer();
        }

        public void OpenForPlayer()
        {
            if (_player == null) _player = FindAnyObjectByType<PlayerSurvivalController>();
            if (_session == null) _session = FindAnyObjectByType<GameSessionManager>();
            if (ActiveOpenPot != null && ActiveOpenPot != this)
            {
                ActiveOpenPot.PublishSnapshot(isOpen: false);
            }
            ActiveOpenPot = this;
            Model.EvaluateMatchedRecipe(_potRecipes);
            _session?.SetCookingPotOpen(true);
            PublishSnapshot(isOpen: true);
        }

        public static void CloseActivePotWithoutSession()
        {
            if (ActiveOpenPot == null) return;
            CookingPotStation pot = ActiveOpenPot;
            ActiveOpenPot = null;
            pot.PublishSnapshot(isOpen: false);
        }

        private void HandleAction(CookingPotAction action)
        {
            if (ActiveOpenPot != this) return;
            if (_player == null) _player = FindAnyObjectByType<PlayerSurvivalController>();
            if (_session == null) _session = FindAnyObjectByType<GameSessionManager>();
            if (_player == null) return;

            bool changed = false;
            switch (action.kind)
            {
                case PotActionKind.ClosePot:
                    _session?.SetCookingPotOpen(false);
                    return;

                case PotActionKind.DepositInventorySlot:
                    changed = TryDepositFromInventorySlot(action.index);
                    break;

                case PotActionKind.WithdrawFuel:
                    changed = ReturnStackToPlayer(Model.TakeFuel());
                    break;

                case PotActionKind.WithdrawIngredient:
                    changed = ReturnStackToPlayer(Model.TakeIngredient(action.index));
                    break;

                case PotActionKind.WithdrawSpice:
                    changed = ReturnStackToPlayer(Model.TakeSpice(action.index));
                    break;

                case PotActionKind.WithdrawOutput:
                    changed = ReturnStackToPlayer(Model.TakeOutput());
                    if (changed) _statusMessage = "Collected dish!";
                    break;

                case PotActionKind.StartCook:
                    if (Model.TryStartCook(_potRecipes, out string msg))
                    {
                        _statusMessage = msg;
                        _sfx?.PlaySfx(SfxKind.FireCrackle, transform.position, 0.78f);
                        UpdateFireVisuals();
                        changed = true;
                    }
                    else
                    {
                        _statusMessage = msg;
                        _player.ShowToast(msg);
                    }
                    break;

                case PotActionKind.QuickLoadRecipe:
                    changed = TryQuickLoadRecipe(action.index);
                    break;
            }

            if (changed)
            {
                Model.EvaluateMatchedRecipe(_potRecipes);
                _player.Inventory.NotifyChanged();
                UpdateFireVisuals();
            }
            PublishSnapshot(isOpen: true);
        }

        private bool TryDepositFromInventorySlot(int invIndex)
        {
            ItemStack s = _player.Inventory.GetSlot(invIndex);
            if (s.IsEmpty) return false;
            if (Model.TryInsertAuto(s.item, 1))
            {
                _player.Inventory.RemoveFromSlot(invIndex, 1);
                _sfx?.PlayUiSfx(SfxKind.UiPlace, 0.5f);
                _statusMessage = $"Added {s.item.displayName}.";
                return true;
            }
            _statusMessage = Model.IsCooking ? "Wait for current dish to finish." : "Matching pot slot is full.";
            return false;
        }

        private bool ReturnStackToPlayer(ItemStack stack)
        {
            if (stack.IsEmpty) return false;
            int leftover = _player.Inventory.AddItem(stack.item, stack.count, stack.durability > 0f ? stack.durability : -1f);
            if (leftover > 0)
            {
                // Re-insert remainder safely so no item is ever lost
                Model.TryInsertAuto(stack.item, leftover);
                _statusMessage = "Inventory full!";
                return leftover < stack.count;
            }
            _sfx?.PlayUiSfx(SfxKind.UiPickup, 0.48f);
            return true;
        }

        private bool TryQuickLoadRecipe(int recipeIdx)
        {
            if (_potRecipes == null || recipeIdx < 0 || recipeIdx >= _potRecipes.Length) return false;
            if (Model.IsCooking)
            {
                _statusMessage = "Already cooking!";
                return false;
            }
            CraftingRecipeSO r = _potRecipes[recipeIdx];
            if (r == null || r.ingredients == null) return false;

            // Return existing non-matching inputs cleanly so players can switch dishes effortlessly
            for (int i = 0; i < CookingPotModel.IngredientSlotCount; i++) ReturnStackToPlayer(Model.TakeIngredient(i));
            for (int i = 0; i < CookingPotModel.SpiceSlotCount; i++) ReturnStackToPlayer(Model.TakeSpice(i));

            // Check player has all ingredients before pulling them out
            if (!_player.Inventory.HasIngredients(r.ingredients))
            {
                _statusMessage = $"Missing items for {r.outputItem.displayName}.";
                return false;
            }

            for (int k = 0; k < r.ingredients.Length; k++)
            {
                ItemDataSO req = r.ingredients[k].item;
                int need = r.ingredients[k].count;
                if (req == null || need <= 0) continue;
                if (Model.TryInsertAuto(req, need))
                {
                    _player.Inventory.RemoveItem(req, need);
                }
            }
            _statusMessage = $"Loaded {r.outputItem.displayName}!";
            _sfx?.PlayUiSfx(SfxKind.UiPlace, 0.6f);
            return true;
        }

        public void PublishSnapshot(bool isOpen)
        {
            if (_potSnapshotEvent == null) return;
            var snap = new CookingPotSnapshot
            {
                isOpen = isOpen,
                isCooking = Model.IsCooking,
                cookProgress = Model.CookProgress,
                fuelRemainingSeconds = Model.FuelRemainingSeconds,
                statusMessage = _statusMessage,
                fuelSlot = Model.FuelSlot,
                outputSlot = Model.OutputSlot,
                matchedRecipe = Model.MatchedRecipe != null ? Model.MatchedRecipe : Model.ActiveRecipe,
                availablePotRecipes = _potRecipes ?? System.Array.Empty<CraftingRecipeSO>()
            };
            snap.ingredientSlots[0] = Model.GetIngredientSlot(0);
            snap.ingredientSlots[1] = Model.GetIngredientSlot(1);
            snap.ingredientSlots[2] = Model.GetIngredientSlot(2);
            snap.spiceSlots[0] = Model.GetSpiceSlot(0);
            snap.spiceSlots[1] = Model.GetSpiceSlot(1);
            _potSnapshotEvent.Raise(snap);
        }

        private void UpdateFireVisuals()
        {
            bool lit = IsWarmthActive || Model.IsCooking;
            if (_fireLight != null) _fireLight.enabled = lit;
            if (_flameParticles != null)
            {
                if (lit && !_flameParticles.isPlaying) _flameParticles.Play();
                else if (!lit && _flameParticles.isPlaying) _flameParticles.Stop();
            }
            if (_steamParticles != null)
            {
                if (Model.IsCooking && !_steamParticles.isPlaying) _steamParticles.Play();
                else if (!Model.IsCooking && _steamParticles.isPlaying) _steamParticles.Stop();
            }
        }

        public bool TryGetWorldBadge(out WorldBadgeSnapshot snapshot)
        {
            string title;
            string subtitle;
            float progress;
            bool showProgress;
            if (!Model.OutputSlot.IsEmpty)
            {
                title = $"Cooking Pot · {Model.OutputSlot.item.displayName} Ready!";
                subtitle = "Press [E] to collect dish";
                progress = 1f;
                showProgress = true;
            }
            else if (Model.IsCooking && Model.ActiveRecipe != null)
            {
                title = $"Simmering {Model.ActiveRecipe.outputItem.displayName} ({Mathf.RoundToInt(Model.CookProgress * 100f)}%)";
                subtitle = $"Fuel {Model.FuelRemainingSeconds:0}s · [E] Open Pot";
                progress = Model.CookProgress;
                showProgress = true;
            }
            else
            {
                title = IsWarmthActive ? $"Cooking Pot · Fuel {Model.FuelRemainingSeconds:0}s" : "Cooking Pot (Unlit)";
                subtitle = "Press [E] · Fuel + 3 Ingredients + 2 Spices";
                progress = Mathf.Clamp01(Model.FuelRemainingSeconds / 90f);
                showProgress = IsWarmthActive;
            }

            snapshot = new WorldBadgeSnapshot
            {
                visible = true,
                worldPosition = transform.position + Vector3.up * 1.65f,
                title = title,
                subtitle = subtitle,
                progress = progress,
                showProgress = showProgress,
                accentColor = IsWarmthActive || Model.IsCooking ? new Color(1.0f, 0.62f, 0.22f, 1f) : new Color(0.62f, 0.68f, 0.75f, 1f)
            };
            return true;
        }
    }
}
