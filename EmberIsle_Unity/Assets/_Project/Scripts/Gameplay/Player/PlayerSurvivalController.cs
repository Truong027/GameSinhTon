using System.Collections.Generic;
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
        [SerializeField] private ItemDataSO _arrowProjectileItem;
        [SerializeField] private ProjectileArrow _arrowPrefab;
        [SerializeField] private GameObject _deathPouchPrefab;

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
        private ComponentPool<ProjectileArrow> _arrowPool;

        private readonly List<IWarmthSource> _warmthSources = new List<IWarmthSource>(16);
        private float _actionCooldownTimer;
        private float _vitalsEmitTimer;
        private float _torchBurnAccum;
        private Vector3 _respawnPoint;
        private bool _hasDeathPending;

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
            GameObject deathPouchPrefab = null)
        {
            _cameraTransform = cameraTransform;
            _viewmodelRig = viewmodelRig;
            _feelConfig = feelConfig;
            _vitalsEvent = vitalsEvent;
            _toastEvent = toastEvent;
            _arrowProjectileItem = arrowItem;
            _arrowPrefab = arrowPrefab;
            _deathPouchPrefab = deathPouchPrefab;
        }

        private void Awake()
        {
            _fps = GetComponent<FirstPersonController>();
            _input = GetComponent<PlayerInputReader>();
            _dayNight = FindAnyObjectByType<DayNightController>();
            _narrative = FindAnyObjectByType<NarrativeManager>();
            _session = FindAnyObjectByType<GameSessionManager>();
            _building = GetComponent<BaseBuildingController>();
            _sfx = FindAnyObjectByType<AudioManager>();
            _weather = FindAnyObjectByType<WeatherController>();
            _exploration = FindAnyObjectByType<WorldExplorationManager>();
            _respawnPoint = transform.position;

            if (_arrowPrefab != null)
            {
                _arrowPool = new ComponentPool<ProjectileArrow>(_arrowPrefab, null, 8);
            }

            Inventory.OnChanged += RefreshHeldItemVisual;
        }

        private void Start()
        {
            ApplyModeConfig(_session != null ? _session.ActiveMode : null);
            RefreshHeldItemVisual();
            PublishVitals();
        }

        public void ApplyModeConfig(SurvivalModeConfigSO mode)
        {
            Vitals.ConfigureFromMode(mode);
            PublishVitals();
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
                HandleHotbarSelection();
                HandleActions(dt);
            }

            TickEnvironmentAndVitals(dt);
            _viewmodelRig?.TickVisuals(dt, _input.LookDelta, _fps.HorizontalVelocity.magnitude / 8f);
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
            SelectedHotbarIndex = index;
            RefreshHeldItemVisual();
        }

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

            if (item != null && item.isRangedWeapon)
            {
                TryFireBow(item);
                return;
            }

            float cooldown = item != null && item.useCooldown > 0f ? item.useCooldown : 0.42f;
            _actionCooldownTimer = cooldown;
            _viewmodelRig?.TriggerSwing();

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
                    target.ApplyDamage(dmg, hit.point, hit.normal, item);
                    _fps.TriggerImpulse(_feelConfig != null ? _feelConfig.hitImpulseStrength : 0.25f);

                    if (item != null && item.hasDurability)
                    {
                        bool broke = Inventory.ConsumeDurability(SelectedHotbarIndex, 2.5f);
                        if (broke) ShowToast($"{item.displayName} broke!");
                    }
                }
            }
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

            Inventory.RemoveItem(ammo, 1);
            Inventory.ConsumeDurability(SelectedHotbarIndex, 2f);
            _actionCooldownTimer = bow.useCooldown > 0f ? bow.useCooldown : 0.65f;
            _viewmodelRig?.TriggerSwing();
            _sfx?.PlaySfx(SfxKind.BowShot, transform.position, 0.8f);

            if (_arrowPool != null && _cameraTransform != null)
            {
                ProjectileArrow arrow = _arrowPool.Rent();
                Vector3 spawnPos = _cameraTransform.position + _cameraTransform.forward * 0.7f;
                arrow.Launch(spawnPos, _cameraTransform.forward, bow.attackDamage, ammo, _arrowPool);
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

        private void DropActiveWorldItem()
        {
            ItemStack held = Inventory.GetSlot(SelectedHotbarIndex);
            if (held.IsEmpty || held.item.worldPrefab == null || _cameraTransform == null) return;

            Vector3 dropPos = _cameraTransform.position + _cameraTransform.forward * 1.15f;
            GameObject go = Instantiate(held.item.worldPrefab, dropPos, Quaternion.identity);
            WorldItemPickup pickup = go.GetComponent<WorldItemPickup>();
            if (pickup != null)
            {
                pickup.Initialize(held.item, 1, held.durability);
            }
            Rigidbody rb = go.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.linearVelocity = _cameraTransform.forward * 4.5f + Vector3.up * 1.8f;
            }

            Inventory.RemoveFromSlot(SelectedHotbarIndex, 1);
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

            // Detect nearby warmth sources & crafting stations
            NearbyStation = CraftingStationType.Hand;
            Collider[] nearby = Physics.OverlapSphere(transform.position, 7.5f);
            for (int i = 0; i < nearby.Length; i++)
            {
                IWarmthSource ws = nearby[i].GetComponentInParent<IWarmthSource>();
                if (ws != null && ws.IsWarmthActive)
                {
                    float dist = Vector3.Distance(transform.position, ws.Position);
                    if (dist <= ws.WarmthRadius)
                    {
                        warmthBonus += ws.WarmthBonus;
                        fireNearby = true;
                    }
                }

                IStationProvider station = nearby[i].GetComponentInParent<IStationProvider>();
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
            Vitals.Tick(dt, ambientTemp, warmthBonus, sheltered, fireNearby, _fps.IsSprinting);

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
        }

        public void ReceiveEnemyDamage(float rawDamage)
        {
            if (Vitals.IsDead) return;
            float mult = _session != null && _session.ActiveMode != null ? _session.ActiveMode.enemyDamageMultiplier : 1f;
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
                _sfx?.PlaySfx(SfxKind.PickupPop, transform.position, 0.6f);
            }
            return addedAny;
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
        }

        private void PublishVitals()
        {
            _vitalsEvent?.Raise(Vitals.ToSnapshot());
        }
    }

    public interface IStationProvider
    {
        CraftingStationType StationType { get; }
    }
}
