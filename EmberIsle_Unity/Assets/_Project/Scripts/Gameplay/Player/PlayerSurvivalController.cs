using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;
using EmberIsle.Core;
using EmberIsle.Narrative;

namespace EmberIsle.Gameplay
{
    public sealed class PlayerSurvivalController : MonoBehaviour, IItemCollector
    {
        [Header("Configs & Events")]
        [SerializeField] private GameFeelConfigSO _feelConfig;
        [SerializeField] private VitalsEventChannelSO _vitalsEvent;
        [SerializeField] private StringEventChannelSO _toastEvent;
        [SerializeField] private ItemToastEventChannelSO _itemToastEvent;
        [SerializeField] private InventorySnapshotEventChannelSO _inventorySnapshotEvent;
        [SerializeField] private CraftRequestEventChannelSO _craftRequestEvent;
        [SerializeField] private InventoryActionEventChannelSO _inventoryActionEvent;
        [SerializeField] private ItemDataSO _arrowProjectileItem;
        [SerializeField] private ProjectileArrow _arrowPrefab;
        [SerializeField] private GameObject _deathPouchPrefab;
        [SerializeField] private ItemDataSO _plantFiberItem;
        [SerializeField] private ItemDataSO _freshGrassBladeItem;
        [SerializeField] private ItemDataSO _wheatSeedItem;

        [Header("Scene Links")]
        [SerializeField] private Transform _cameraTransform;
        [SerializeField] private ViewmodelRigController _viewmodelRig;

        private FirstPersonController _fps;
        private PlayerInputReader _input;
        private DayNightController _dayNight;
        private NarrativeManager _narrative;
        private GameSessionManager _session;
        private ISfxService _sfx;
        private BaseBuildingController _building;
        private WeatherController _weather;
        private WorldExplorationManager _exploration;
        private CharacterAppearanceSync _characterSync;
        private ComponentPool<ProjectileArrow> _arrowPool;

        private readonly List<IWarmthSource> _warmthSources = new List<IWarmthSource>(16);
        private float _actionCooldownTimer;
        private float _vitalsEmitTimer;
        private float _torchBurnAccum;
        private Vector3 _respawnPoint;
        private bool _hasDeathPending;

        private readonly InventorySnapshot _cachedSnapshot = new InventorySnapshot { slots = new ItemStack[24] };
        private CraftingStationType _lastPublishedStation = CraftingStationType.Hand;
        private WeatherState _lastPublishedWeather = WeatherState.Clear;
        private bool _lastPublishedSwimming;
        private float _snapshotSyncTimer;
        private VoxelExcavationController _excavator;
        private ChunkVegetationStreamer _vegStreamer;
        private ImpactVfxManager _vfx;

        public InventoryModel Inventory { get; } = new InventoryModel(24, 8);
        public SurvivalVitalsModel Vitals { get; } = new SurvivalVitalsModel(100f, 100f);
        public int SelectedHotbarIndex { get; private set; }
        public CraftingStationType NearbyStation { get; private set; } = CraftingStationType.Hand;

        public ItemDataSO ActiveHeldItem => Inventory.GetSlot(SelectedHotbarIndex).item;
        public bool IsHoldingRepellingTorch => ActiveHeldItem != null && ActiveHeldItem.repelsShadowStalkers;
        public Vector3 RespawnPoint => _respawnPoint;

        public void Configure(
            Transform cameraTransform,
            ViewmodelRigController viewmodelRig,
            GameFeelConfigSO feelConfig,
            VitalsEventChannelSO vitalsEvent,
            StringEventChannelSO toastEvent,
            ItemDataSO arrowItem,
            ProjectileArrow arrowPrefab,
            GameObject deathPouchPrefab = null,
            ItemToastEventChannelSO itemToastEvent = null,
            InventorySnapshotEventChannelSO inventorySnapshotEvent = null,
            CraftRequestEventChannelSO craftRequestEvent = null,
            InventoryActionEventChannelSO inventoryActionEvent = null)
        {
            _cameraTransform = cameraTransform;
            _viewmodelRig = viewmodelRig;
            _feelConfig = feelConfig;
            _vitalsEvent = vitalsEvent;
            _toastEvent = toastEvent;
            _arrowProjectileItem = arrowItem;
            _arrowPrefab = arrowPrefab;
            _deathPouchPrefab = deathPouchPrefab;
            _itemToastEvent = itemToastEvent;
            _inventorySnapshotEvent = inventorySnapshotEvent;
            _craftRequestEvent = craftRequestEvent;
            _inventoryActionEvent = inventoryActionEvent;
        }

        public void ConfigureGrassHarvestItems(ItemDataSO plantFiber, ItemDataSO freshGrassBlade, ItemDataSO wheatSeed)
        {
            _plantFiberItem = plantFiber;
            _freshGrassBladeItem = freshGrassBlade;
            _wheatSeedItem = wheatSeed;
        }

        private void Awake()
        {
            _fps = GetComponent<FirstPersonController>();
            _input = GetComponent<PlayerInputReader>();
            _dayNight = FindAnyObjectByType<DayNightController>();
            _narrative = FindAnyObjectByType<NarrativeManager>();
            _session = FindAnyObjectByType<GameSessionManager>();
            _excavator = GetComponent<VoxelExcavationController>();
            _vegStreamer = FindAnyObjectByType<ChunkVegetationStreamer>();
            _vfx = FindAnyObjectByType<ImpactVfxManager>();
            _building = GetComponent<BaseBuildingController>();
            _sfx = FindAnyObjectByType<AudioManager>();
            _weather = FindAnyObjectByType<WeatherController>();
            _exploration = FindAnyObjectByType<WorldExplorationManager>();
            _characterSync = GetComponent<CharacterAppearanceSync>();
            _respawnPoint = transform.position;

            if (_arrowPrefab != null)
            {
                _arrowPool = new ComponentPool<ProjectileArrow>(_arrowPrefab, null, 8);
            }

            Inventory.OnChanged += OnInventoryChanged;
        }

        private void OnEnable()
        {
            if (_craftRequestEvent != null) _craftRequestEvent.Raised += HandleCraftRequest;
            if (_inventoryActionEvent != null) _inventoryActionEvent.Raised += HandleInventoryAction;
            if (_session != null) _session.OnSessionUiStateChanged += HandleSessionUiStateChanged;
        }

        private void OnDisable()
        {
            if (_craftRequestEvent != null) _craftRequestEvent.Raised -= HandleCraftRequest;
            if (_inventoryActionEvent != null) _inventoryActionEvent.Raised -= HandleInventoryAction;
            if (_session != null) _session.OnSessionUiStateChanged -= HandleSessionUiStateChanged;
        }

        private void HandleSessionUiStateChanged()
        {
            if (_session != null && !_session.IsInventoryOpen && !Inventory.CursorStack.IsEmpty)
            {
                Inventory.ReturnCursorToInventory();
            }
            PublishInventorySnapshot();
        }

        private void OnInventoryChanged()
        {
            RefreshHeldItemVisual();
            PublishInventorySnapshot();
        }

        private void Start()
        {
            ApplyModeConfig(_session != null ? _session.ActiveMode : null);
            RefreshHeldItemVisual();
            PublishVitals();
            PublishInventorySnapshot();
        }

        public void ApplyModeConfig(SurvivalModeConfigSO mode)
        {
            Vitals.ConfigureFromMode(mode);
            PublishVitals();
            PublishInventorySnapshot();
        }

        public void ResetStarterKit(ItemDataSO[] starterItems)
        {
            Inventory.Clear();
            Vitals.ResetForRespawn();
            _hasDeathPending = false;
            _respawnPoint = transform.position;

            if (starterItems != null)
            {
                for (int i = 0; i < starterItems.Length; i++)
                {
                    if (starterItems[i] != null)
                    {
                        Inventory.AddItem(starterItems[i], 1);
                    }
                }
            }

            SelectedHotbarIndex = 0;
            RefreshHeldItemVisual();
            PublishVitals();
            PublishInventorySnapshot();
        }

        private void Update()
        {
            if (_session != null && _session.IsPaused)
            {
                _fps.ControlsLocked = true;
                _fps.TickMovement(Time.deltaTime, false);
                return;
            }

            bool dialogueOpen = _narrative != null && _narrative.IsDialogueOpen;
            bool menuOpen = _session != null && _session.IsInventoryOrPauseOpen;
            bool mapOpen = _exploration != null && _exploration.IsMapOpen;
            _fps.ControlsLocked = dialogueOpen || menuOpen || mapOpen;

            float dt = Time.deltaTime;
            bool canSprint = Vitals.Stamina > 2f;
            _fps.TickMovement(dt, canSprint);

            if (!dialogueOpen && !menuOpen && !mapOpen)
            {
                if (_input.ToggleCameraViewPressed)
                {
                    CameraViewMode mode = _fps.CycleCameraViewMode();
                    _characterSync?.SetCameraPerspective(mode);
                    _sfx?.PlayUiSfx(SfxKind.EquipSwitch, 0.35f);
                    string modeLabel = mode switch
                    {
                        CameraViewMode.ThirdPersonBack => "Camera [F5]: Third Person (Back)",
                        CameraViewMode.ThirdPersonFront => "Camera [F5]: Third Person (Front)",
                        _ => "Camera [F5]: First Person"
                    };
                    ShowToast(modeLabel);
                }

                HandleHotbarSelection();
                HandleActions(dt);
            }

            float speedRatio = _fps.HorizontalVelocity.magnitude / 8f;
            _fps.ExternalSpeedMultiplier = 1f + Mathf.Min(0.30f, Vitals.Nutrition.GetBuffTotal(FoodBuffType.SwiftStride));
            TickEnvironmentAndVitals(dt);
            _viewmodelRig?.TickVisuals(dt, _input.LookDelta, speedRatio);
            Vector3 hairWind = _weather != null
                ? new Vector3(1.8f + _weather.RainIntensity * 3.6f + _weather.AshIntensity * 2.4f, 0f, 0.9f + _weather.MistIntensity * 1.4f)
                : new Vector3(1.4f, 0f, 0.6f);
            _characterSync?.TickThirdPersonMotion(dt, speedRatio, _fps.IsSprinting, _fps.IsGrounded, _fps.HorizontalVelocity, hairWind, _fps.IsCrouching, _fps.VerticalVelocity, _fps.ConsumeJustJumped(), _fps.IsSitting);
        }

        private void HandleHotbarSelection()
        {
            if (_input.HotbarNumberPressed >= 0 && _input.HotbarNumberPressed < Inventory.HotbarCount)
            {
                SelectHotbar(_input.HotbarNumberPressed);
            }
            else if (Mathf.Abs(_input.ScrollDelta) > 0.1f)
            {
                int dir = _input.ScrollDelta > 0f ? -1 : 1;
                int next = (SelectedHotbarIndex + dir + Inventory.HotbarCount) % Inventory.HotbarCount;
                SelectHotbar(next);
            }
        }

        public void SelectHotbar(int index)
        {
            if (index < 0 || index >= Inventory.HotbarCount) return;
            if (SelectedHotbarIndex != index)
            {
                _sfx?.PlayUiSfx(SfxKind.EquipSwitch, 0.34f);
            }
            SelectedHotbarIndex = index;
            RefreshHeldItemVisual();
            PublishInventorySnapshot();
        }

        private static readonly ProfilerMarker SurvivalTickMarker = new ProfilerMarker("EmberIsle.SurvivalTick");
        private static readonly Collider[] NearbyColliderBuffer = new Collider[48];

        private void HandleActions(float dt)
        {
            _actionCooldownTimer = Mathf.Max(0f, _actionCooldownTimer - dt);

            if (_input.QuickEatPressed)
            {
                TryQuickConsumeHeldOrInventory();
            }

            if (_input.DropPressed)
            {
                DropActiveWorldItem();
            }

            if (_building != null && _building.IsBuildModeActive)
            {
                return;
            }

            if (_input.PrimaryPressed && _actionCooldownTimer <= 0f)
            {
                ExecutePrimaryAction();
            }
        }

        private void ExecutePrimaryAction()
        {
            ItemStack held = Inventory.GetSlot(SelectedHotbarIndex);
            ItemDataSO item = held.item;

            if (item != null && (item.isFood || item.category == ItemCategory.Consumable))
            {
                TryConsumeSlot(SelectedHotbarIndex);
                _actionCooldownTimer = 0.35f;
                return;
            }

            if (item != null && item.category == ItemCategory.Narrative && !string.IsNullOrEmpty(item.inkKnotOnRead))
            {
                OpenNarrativeKnot(item.inkKnotOnRead);
                _actionCooldownTimer = 0.4f;
                return;
            }

            if (item != null && item.isFishingRod)
            {
                return;
            }

            if (item != null && item.deployBoatKind != BoatKind.None)
            {
                return;
            }

            if (item != null && item.isRangedWeapon)
            {
                TryFireBow(item);
                return;
            }

            if (_fps != null && _fps.IsSitting) _fps.SetSitting(false);
            float cooldown = item != null && item.useCooldown > 0f ? item.useCooldown : 0.42f;
            _actionCooldownTimer = cooldown;
            SurvivalActionAnim actionAnim = ResolveActionAnimForItem(item);
            _viewmodelRig?.TriggerActionSwing(actionAnim);
            _characterSync?.TriggerThirdPersonAction(actionAnim);
            _sfx?.PlaySfx(SfxKind.ToolSwing, transform.position + Vector3.up * 1.4f, 0.42f);

            if (!Vitals.TryConsumeStamina(6f))
            {
                ShowToast("Low stamina!");
                return;
            }

            if (_cameraTransform == null) return;

            if (Physics.Raycast(_cameraTransform.position, _cameraTransform.forward, out RaycastHit hit, 3.3f))
            {
                IDamageable target = hit.collider.GetComponentInParent<IDamageable>();
                if (target != null && target.IsAlive)
                {
                    float dmg = item != null ? Mathf.Max(6f, item.attackDamage) : 8f;
                    bool isNight = _dayNight != null && _dayNight.IsNight;
                    float combatBonus = Mathf.Min(0.45f, Vitals.Nutrition.GetBuffTotal(FoodBuffType.HunterStrike) + (isNight ? Vitals.Nutrition.GetBuffTotal(FoodBuffType.BloodMoonFury) : 0f));
                    ResourceNode hitNode = hit.collider.GetComponentInParent<ResourceNode>();
                    if (hitNode != null)
                    {
                        float harvestBonus = hitNode.NodeKind == ResourceNodeKind.PineTree
                            ? Mathf.Min(0.45f, Vitals.Nutrition.GetBuffTotal(FoodBuffType.LumberjackMight))
                            : (hitNode.NodeKind == ResourceNodeKind.FlintBoulder || hitNode.NodeKind == ResourceNodeKind.IronVein
                                ? Mathf.Min(0.45f, Vitals.Nutrition.GetBuffTotal(FoodBuffType.MinerFocus))
                                : 0f);
                        dmg *= 1f + harvestBonus;
                    }
                    else
                    {
                        dmg *= 1f + combatBonus;
                    }
                    target.ApplyDamage(dmg, hit.point, hit.normal, item);
                    bool isNode = hitNode != null;
                    float imp = isNode
                        ? (_feelConfig != null ? _feelConfig.chopImpulseStrength : 0.18f)
                        : (_feelConfig != null ? _feelConfig.hitImpulseStrength : 0.24f);
                    _fps.TriggerImpulse(imp);

                    if (item != null && item.hasDurability)
                    {
                        bool broke = Inventory.ConsumeDurability(SelectedHotbarIndex, 2.5f);
                        if (broke) ShowToast($"{item.displayName} broke!");
                    }
                }
                else if (_excavator != null && _excavator.TryExcavateTerrain(hit, item, this, out _))
                {
                    float imp = _excavator.LastImpactImpulse > 0.01f
                        ? _excavator.LastImpactImpulse
                        : (_feelConfig != null ? _feelConfig.chopImpulseStrength : 0.18f);
                    _fps.TriggerImpulse(imp);
                    if (item != null && item.hasDurability)
                    {
                        float wear = _excavator.LastHitDealtPartialDamage ? 0.9f : 1.8f;
                        bool broke = Inventory.ConsumeDurability(SelectedHotbarIndex, wear);
                        if (broke) ShowToast($"{item.displayName} broke!");
                    }
                }
                else if (TryCutInstancedFoliageFromAim(item))
                {
                    // Handled foliage burst, SFX, drops & durability inside helper
                }
            }
            else
            {
                TryCutInstancedFoliageFromAim(item);
            }
        }

        private bool TryCutInstancedFoliageFromAim(ItemDataSO heldItem)
        {
            if (_vegStreamer == null || _cameraTransform == null) return false;
            if (!_vegStreamer.TryQueryInstancedFoliageTarget(
                _cameraTransform.position,
                _cameraTransform.forward,
                3.4f,
                out int hitLayer,
                out Vector2Int chunkCoord,
                out int instIdx,
                out Vector3 tuftPos,
                out _))
            {
                return false;
            }
            return TryHarvestInstancedFoliage(chunkCoord, hitLayer, instIdx, tuftPos, fromInteract: false);
        }

        public bool TryHarvestInstancedFoliage(Vector2Int chunkCoord, int layer, int instanceIndex, Vector3 tuftLocalPos, bool fromInteract)
        {
            if (_vegStreamer == null) _vegStreamer = FindAnyObjectByType<ChunkVegetationStreamer>();
            if (_vegStreamer == null) return false;

            ItemDataSO held = ActiveHeldItem;
            bool isShears = held != null && held.toolSpecialty == ToolSpecialtyKind.Shears;
            bool isSickle = held != null && held.toolSpecialty == ToolSpecialtyKind.Sickle;
            bool hasBladeTool = isShears || isSickle;
            bool isFresh = layer == 0;

            if (isFresh && !hasBladeTool)
            {
                ShowToast("Equip Shears or Sickle to cut Fresh Grass!");
                return false;
            }

            int freshCut = 0;
            int dryCut = 0;
            if (isSickle && !fromInteract && held.harvestAreaRadius > 0.25f)
            {
                _vegStreamer.HarvestInstancedFoliageInRadius(tuftLocalPos, held.harvestAreaRadius, includeFreshGrass: true, includeDryGrass: true, out freshCut, out dryCut);
            }
            else
            {
                if (!_vegStreamer.TryHarvestInstancedFoliage(chunkCoord, layer, instanceIndex, out tuftLocalPos))
                    return false;
                if (isFresh) freshCut = 1;
                else dryCut = 1;
            }

            if (freshCut + dryCut <= 0) return false;

            if (fromInteract) TriggerGatherAnimation();
            _sfx?.PlaySfx(SfxKind.BushRustle, tuftLocalPos, 0.82f);
            _vfx?.PlayImpact(ImpactVfxKind.FoliageBurst, tuftLocalPos, Vector3.up);

            if (freshCut > 0 && _freshGrassBladeItem != null)
            {
                int mult = isShears ? 2 : 1;
                TryAddItem(_freshGrassBladeItem, freshCut * mult);
                if (_wheatSeedItem != null && Random.value <= 0.12f * freshCut)
                {
                    TryAddItem(_wheatSeedItem, 1);
                }
            }
            if (dryCut > 0 && _plantFiberItem != null)
            {
                int mult = hasBladeTool ? 2 : 1;
                int qty = dryCut * (fromInteract ? 1 : 2) * mult;
                TryAddItem(_plantFiberItem, qty);
                if (_wheatSeedItem != null && Random.value <= 0.15f * dryCut)
                {
                    TryAddItem(_wheatSeedItem, 1);
                }
            }

            if (hasBladeTool && held.hasDurability)
            {
                bool broke = Inventory.ConsumeDurability(SelectedHotbarIndex, 1.0f);
                if (broke) ShowToast($"{held.displayName} broke!");
            }
            return true;
        }

        public void TriggerGatherAnimation()
        {
            if (_fps != null && _fps.IsSitting) _fps.SetSitting(false);
            _characterSync?.TriggerThirdPersonAction(SurvivalActionAnim.GatherPickup);
        }

        private static SurvivalActionAnim ResolveActionAnimForItem(ItemDataSO item)
        {
            if (item == null || string.IsNullOrEmpty(item.itemId)) return SurvivalActionAnim.AttackSwing;
            string id = item.itemId;
            if (id.EndsWith("Axe")) return SurvivalActionAnim.ChopTree;
            if (id.EndsWith("Pickaxe") || id == "IronShovel" || id == "CopperHoe" || id == "RepairHammer")
            {
                return SurvivalActionAnim.MineOre;
            }
            if (id.EndsWith("Knife") || id.EndsWith("Sword") || id.EndsWith("Machete") || id.EndsWith("Spear"))
            {
                return SurvivalActionAnim.AttackMelee;
            }
            return SurvivalActionAnim.AttackSwing;
        }

        private void TryFireBow(ItemDataSO bow)
        {
            ItemDataSO ammo = bow.ammoItem != null ? bow.ammoItem : _arrowProjectileItem;
            if (ammo == null || Inventory.CountOf(ammo) <= 0)
            {
                ShowToast("Out of Wood Arrows!");
                _actionCooldownTimer = 0.4f;
                return;
            }

            if (!Vitals.TryConsumeStamina(10f))
            {
                ShowToast("Low stamina!");
                return;
            }

            if (_fps != null && _fps.IsSitting) _fps.SetSitting(false);
            Inventory.RemoveItem(ammo, 1);
            Inventory.ConsumeDurability(SelectedHotbarIndex, 2f);
            _actionCooldownTimer = bow.useCooldown > 0f ? bow.useCooldown : 0.65f;
            _viewmodelRig?.TriggerActionSwing(SurvivalActionAnim.BowDraw);
            _characterSync?.TriggerThirdPersonAction(SurvivalActionAnim.BowDraw);
            _sfx?.PlaySfx(SfxKind.BowShot, transform.position, 0.8f);

            if (_arrowPool != null && _cameraTransform != null)
            {
                ProjectileArrow arrow = _arrowPool.Rent();
                Vector3 spawnPos = _cameraTransform.position + _cameraTransform.forward * 0.7f;
                bool isNight = _dayNight != null && _dayNight.IsNight;
                float combatBonus = Mathf.Min(0.45f, Vitals.Nutrition.GetBuffTotal(FoodBuffType.HunterStrike) + (isNight ? Vitals.Nutrition.GetBuffTotal(FoodBuffType.BloodMoonFury) : 0f));
                arrow.Launch(spawnPos, _cameraTransform.forward, bow.attackDamage * (1f + combatBonus), ammo, _arrowPool);
            }
        }

        private void TryQuickConsumeHeldOrInventory()
        {
            ItemStack held = Inventory.GetSlot(SelectedHotbarIndex);
            if (!held.IsEmpty && (held.item.isFood || held.item.category == ItemCategory.Consumable))
            {
                TryConsumeSlot(SelectedHotbarIndex);
                return;
            }

            int foodSlot = Inventory.FindFirstSlot(ItemCategory.Food);
            if (foodSlot >= 0)
            {
                TryConsumeSlot(foodSlot);
                return;
            }

            int consumableSlot = Inventory.FindFirstSlot(ItemCategory.Consumable);
            if (consumableSlot >= 0)
            {
                TryConsumeSlot(consumableSlot);
                return;
            }

            ShowToast("No food or medicine in pack.");
        }

        public bool TryConsumeSlot(int slotIndex)
        {
            ItemStack stack = Inventory.GetSlot(slotIndex);
            if (stack.IsEmpty) return false;

            if (!Vitals.ApplyConsumable(stack.item, out string feedback))
            {
                ShowToast(feedback);
                return false;
            }

            Inventory.RemoveFromSlot(slotIndex, 1);
            _sfx?.PlayUiSfx(SfxKind.PickupPop, 0.7f);
            ShowToast(feedback);
            PublishVitals();
            return true;
        }

        private void DropActiveWorldItem() => DropSlotWorldItem(SelectedHotbarIndex);

        private void DropSlotWorldItem(int slotIndex)
        {
            ItemStack stack = Inventory.GetSlot(slotIndex);
            if (stack.IsEmpty || stack.item.worldPrefab == null || _cameraTransform == null) return;

            Vector3 dropPos = _cameraTransform.position + _cameraTransform.forward * 1.15f;
            GameObject go = Instantiate(stack.item.worldPrefab, dropPos, Quaternion.identity);
            WorldItemPickup pickup = go.GetComponent<WorldItemPickup>();
            if (pickup != null)
            {
                pickup.Initialize(stack.item, 1, stack.durability);
            }
            Rigidbody rb = go.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.linearVelocity = _cameraTransform.forward * 4.5f + Vector3.up * 1.8f;
            }

            Inventory.RemoveFromSlot(slotIndex, 1);
        }

        private void TickEnvironmentAndVitals(float dt)
        {
            float ambientTemp = _dayNight != null ? _dayNight.CurrentAmbientTemp : 21f;

            // Active held torch burns down slowly & warms player
            float warmthBonus = 0f;
            bool fireNearby = false;

            ItemStack held = Inventory.GetSlot(SelectedHotbarIndex);
            if (!held.IsEmpty && held.item.repelsShadowStalkers)
            {
                warmthBonus += held.item.warmthAura;
                fireNearby = true;
                _torchBurnAccum += dt;
                if (_torchBurnAccum >= 1f)
                {
                    _torchBurnAccum -= 1f;
                    Inventory.ConsumeDurability(SelectedHotbarIndex, 1f);
                }
            }

            // Detect nearby warmth sources & crafting stations (zero-GC NonAlloc)
            using var _survMarker = SurvivalTickMarker.Auto();
            NearbyStation = CraftingStationType.Hand;
            int nearCount = Physics.OverlapSphereNonAlloc(transform.position, 7.5f, NearbyColliderBuffer);
            for (int i = 0; i < nearCount; i++)
            {
                Collider col = NearbyColliderBuffer[i];
                if (col == null) continue;
                IWarmthSource ws = col.GetComponentInParent<IWarmthSource>();
                if (ws != null && ws.IsWarmthActive)
                {
                    float dist = Vector3.Distance(transform.position, ws.Position);
                    if (dist <= ws.WarmthRadius)
                    {
                        warmthBonus += ws.WarmthBonus;
                        fireNearby = true;
                    }
                }

                IStationProvider station = col.GetComponentInParent<IStationProvider>();
                if (station != null && station.StationType != CraftingStationType.Hand)
                {
                    if (station.StationType == CraftingStationType.Workbench)
                        NearbyStation = CraftingStationType.Workbench;
                    else if (NearbyStation == CraftingStationType.Hand)
                        NearbyStation = station.StationType;
                }
            }

            bool sheltered = Physics.Raycast(transform.position + Vector3.up * 0.6f, Vector3.up, 5.5f);
            if (_fps != null && _fps.IsSwimming) ambientTemp -= 4f;
            if (_weather != null && _weather.IsRaining && !sheltered) ambientTemp -= 3f;
            bool isNightNow = _dayNight != null && _dayNight.IsNight;
            bool cozyMode = _session != null && _session.ActiveMode != null && _session.ActiveMode.modeType == GameModeType.CozySandbox;
            if (_exploration != null)
            {
                OpenWorldBiome curBio = _exploration.CurrentBiome;
                if (curBio == OpenWorldBiome.Desert && !isNightNow && !cozyMode)
                {
                    Vitals.AddThirst(-dt * 0.45f);
                }
                else if (curBio == OpenWorldBiome.SacredHeavenLand)
                {
                    warmthBonus += 8f;
                    Vitals.AddStamina(dt * 4.0f);
                }
            }
            Vitals.Tick(dt, ambientTemp, warmthBonus, sheltered, fireNearby, _fps.IsSprinting, isNightNow);

            if (Vitals.IsDead && !_hasDeathPending)
            {
                HandlePlayerDeath();
            }

            _vitalsEmitTimer += dt;
            if (_vitalsEmitTimer >= 0.12f)
            {
                _vitalsEmitTimer = 0f;
                PublishVitals();
            }

            _snapshotSyncTimer += dt;
            if (_snapshotSyncTimer >= 0.2f)
            {
                _snapshotSyncTimer = 0f;
                WeatherState wx = _weather != null ? _weather.CurrentWeather : WeatherState.Clear;
                bool swim = _fps != null && _fps.IsSwimming;
                if (NearbyStation != _lastPublishedStation || wx != _lastPublishedWeather || swim != _lastPublishedSwimming)
                {
                    PublishInventorySnapshot();
                }
            }
        }

        public void ReceiveEnemyDamage(float rawDamage, bool isShadowStalker = false)
        {
            if (Vitals.IsDead) return;
            float mult = _session != null && _session.ActiveMode != null ? _session.ActiveMode.enemyDamageMultiplier : 1f;
            if (isShadowStalker)
            {
                float ward = Mathf.Clamp(Vitals.Nutrition.GetBuffTotal(FoodBuffType.ShadowWard), 0f, 0.40f);
                mult *= 1f - ward;
            }
            Vitals.ModifyHp(-rawDamage * mult);
            _sfx?.PlaySfx(SfxKind.PlayerHurt, transform.position, 0.9f);
            _fps.TriggerImpulse(_feelConfig != null ? _feelConfig.damageImpulseStrength : 0.45f);
            PublishVitals();

            if (Vitals.IsDead && !_hasDeathPending)
            {
                HandlePlayerDeath();
            }
        }

        private void HandlePlayerDeath()
        {
            _hasDeathPending = true;
            SurvivalModeConfigSO mode = _session != null ? _session.ActiveMode : null;

            if (mode != null && mode.permadeath)
            {
                ShowToast("PERMADEATH — Restarting run...");
                _session.RestartCurrentMode();
                return;
            }

            if (mode == null || mode.dropInventoryOnDeath)
            {
                List<ItemStack> dropped = Inventory.ExtractAllForDropPouch();
                if (dropped.Count > 0)
                {
                    DeathPouchInteractable.SpawnAt(transform.position + Vector3.up * 0.4f, dropped, _deathPouchPrefab);
                }
            }

            Vitals.ResetForRespawn();
            _fps.TeleportTo(_respawnPoint + Vector3.up * 0.5f);
            _hasDeathPending = false;
            ShowToast("Woke at shelter. Retrieve your dropped pack!");
            PublishVitals();
        }

        public bool TryConsumeActiveItem(int amount) => Inventory.RemoveFromSlot(SelectedHotbarIndex, amount);

        public bool TryAddItem(ItemDataSO item, int count, float durabilityOverride = -1f)
        {
            int leftover = Inventory.AddItem(item, count, durabilityOverride);
            bool addedAny = leftover < count;
            if (addedAny)
            {
                int addedCount = count - leftover;
                _sfx?.PlaySfx(SfxKind.PickupPop, transform.position, 0.6f);
                _itemToastEvent?.Raise(new ItemToastPayload
                {
                    item = item,
                    title = $"+{addedCount} {item.displayName}",
                    subtitle = $"{item.category} · Total {Inventory.CountOf(item)}",
                    kind = ToastKind.Pickup
                });
            }
            return addedAny;
        }

        public void NotifyCrafted(ItemDataSO item, int count)
        {
            if (item == null) return;
            _itemToastEvent?.Raise(new ItemToastPayload
            {
                item = item,
                title = $"Crafted {item.displayName} x{Mathf.Max(1, count)}",
                subtitle = "Added to Inventory",
                kind = ToastKind.Crafted
            });
        }

        public void RestoreFromConsumable(ItemDataSO item)
        {
            if (Vitals.ApplyConsumable(item, out string feedback))
            {
                ShowToast(feedback);
                PublishVitals();
            }
        }

        public void BindRespawnPoint(Vector3 worldPos)
        {
            _respawnPoint = worldPos;
            ShowToast("Respawn bed bound!");
        }

        public void DrinkFreshwater(float amount)
        {
            Vitals.AddThirst(amount);
            PublishVitals();
            ShowToast($"Drank crisp freshwater (+{amount:0} Thirst)");
        }

        public void RestoreLoadedState(
            Vector3 respawn,
            float hp,
            float stam,
            float thirst,
            float warmth,
            int hotbarIdx,
            List<SavedSlotData> slots,
            Dictionary<string, ItemDataSO> itemLookup)
        {
            _respawnPoint = respawn;
            _hasDeathPending = false;
            Inventory.Clear();
            if (slots != null && itemLookup != null)
            {
                int count = Mathf.Min(Inventory.SlotCount, slots.Count);
                for (int i = 0; i < count; i++)
                {
                    SavedSlotData s = slots[i];
                    if (s == null || string.IsNullOrEmpty(s.itemId) || s.count <= 0) continue;
                    if (itemLookup.TryGetValue(s.itemId, out ItemDataSO item))
                    {
                        Inventory.SetSlotDirect(i, item, s.count, s.durability);
                    }
                }
            }
            Inventory.NotifyChanged();
            SelectedHotbarIndex = Mathf.Clamp(hotbarIdx, 0, Inventory.HotbarCount - 1);
            Vitals.SetExactVitals(hp, stam, thirst, warmth);
            RefreshHeldItemVisual();
            PublishVitals();
            PublishInventorySnapshot();
        }

        public void OpenNarrativeKnot(string knotName)
        {
            _narrative?.OpenKnot(knotName, this);
        }

        public void ShowToast(string message)
        {
            if (!string.IsNullOrEmpty(message))
            {
                _toastEvent?.Raise(message);
            }
        }

        private void RefreshHeldItemVisual()
        {
            ItemStack held = Inventory.GetSlot(SelectedHotbarIndex);
            float ratio = !held.IsEmpty && held.item.hasDurability && held.item.maxDurability > 0f
                ? held.durability / held.item.maxDurability
                : 1f;
            _viewmodelRig?.SetEquippedItem(held.item, ratio);
            _characterSync?.SetThirdPersonEquippedItem(held.item);
        }

        private void PublishVitals()
        {
            _vitalsEvent?.Raise(Vitals.ToSnapshot());
        }

        public void PublishInventorySnapshotPublic() => PublishInventorySnapshot();

        public void PublishInventorySnapshot()
        {
            if (_inventorySnapshotEvent == null) return;
            if (_cachedSnapshot.slots == null || _cachedSnapshot.slots.Length != Inventory.SlotCount)
            {
                _cachedSnapshot.slots = new ItemStack[Inventory.SlotCount];
            }

            int used = 0;
            for (int i = 0; i < Inventory.SlotCount; i++)
            {
                ItemStack s = Inventory.GetSlot(i);
                _cachedSnapshot.slots[i] = s;
                if (!s.IsEmpty) used++;
            }

            SurvivalModeConfigSO mode = _session != null ? _session.ActiveMode : null;
            WeatherState wx = _weather != null ? _weather.CurrentWeather : WeatherState.Clear;
            bool swim = _fps != null && _fps.IsSwimming;

            _cachedSnapshot.cursorStack = Inventory.CursorStack;
            _cachedSnapshot.selectedHotbarIndex = SelectedHotbarIndex;
            _cachedSnapshot.nearbyStation = NearbyStation;
            _cachedSnapshot.freeBuildCost = mode != null && mode.freeBuildCost;
            _cachedSnapshot.buildCostMultiplier = mode != null ? mode.buildCostMultiplier : 1f;
            _cachedSnapshot.weatherName = wx.ToString().ToUpperInvariant();
            _cachedSnapshot.isSwimming = swim;
            _cachedSnapshot.usedSlotCount = used;
            _cachedSnapshot.isInventoryOpen = _session != null && _session.IsInventoryOpen;

            _lastPublishedStation = NearbyStation;
            _lastPublishedWeather = wx;
            _lastPublishedSwimming = swim;

            _inventorySnapshotEvent.Raise(_cachedSnapshot);
        }

        private void HandleCraftRequest(CraftingRecipeSO recipe)
        {
            if (recipe == null || recipe.outputItem == null) return;
            bool freeCraft = _session != null && _session.ActiveMode != null && _session.ActiveMode.freeBuildCost;
            if (CraftingLogic.TryCraft(recipe, Inventory, NearbyStation, freeCraft))
            {
                _sfx?.PlayUiSfx(SfxKind.CraftChime, 0.85f);
                ShowToast($"Crafted {recipe.outputItem.displayName} x{recipe.outputCount}!");
                NotifyCrafted(recipe.outputItem, recipe.outputCount);
                PublishInventorySnapshot();
            }
            else
            {
                _sfx?.PlayUiSfx(SfxKind.UiClick, 0.6f);
                ShowToast("Missing materials or required station!");
            }
        }

        private void HandleInventoryAction(InventorySlotAction action)
        {
            switch (action.kind)
            {
                case SlotActionKind.SelectHotbar:
                    SelectHotbar(action.slotIndex);
                    break;
                case SlotActionKind.UseOrConsume:
                    TryConsumeSlot(action.slotIndex);
                    break;
                case SlotActionKind.Drop:
                    DropSlotWorldItem(action.slotIndex);
                    break;
                case SlotActionKind.LeftClickSlot:
                {
                    bool hadCursor = !Inventory.CursorStack.IsEmpty;
                    if (Inventory.LeftClickSlot(action.slotIndex))
                    {
                        _sfx?.PlayUiSfx(hadCursor ? SfxKind.UiPlace : SfxKind.UiPickup, 0.55f);
                        RefreshHeldItemVisual();
                        PublishInventorySnapshot();
                    }
                    break;
                }
                case SlotActionKind.RightClickSlot:
                {
                    bool hadCursor = !Inventory.CursorStack.IsEmpty;
                    if (Inventory.RightClickSlot(action.slotIndex))
                    {
                        _sfx?.PlayUiSfx(hadCursor ? SfxKind.UiPlace : SfxKind.UiSplit, 0.55f);
                        RefreshHeldItemVisual();
                        PublishInventorySnapshot();
                    }
                    break;
                }
                case SlotActionKind.DragMoveOrMerge:
                    if (Inventory.MoveOrMergeSlot(action.slotIndex, action.targetSlotIndex))
                    {
                        _sfx?.PlayUiSfx(SfxKind.UiPlace, 0.58f);
                        RefreshHeldItemVisual();
                        PublishInventorySnapshot();
                    }
                    break;
                case SlotActionKind.CancelCursor:
                    if (Inventory.ReturnCursorToInventory())
                    {
                        _sfx?.PlayUiSfx(SfxKind.UiPlace, 0.45f);
                        RefreshHeldItemVisual();
                        PublishInventorySnapshot();
                    }
                    break;
            }
        }
    }

    public interface IStationProvider
    {
        CraftingStationType StationType { get; }
    }
}
