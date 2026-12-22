using System.Collections.Generic;
using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Gameplay
{
    public sealed class StorageChestStation : MonoBehaviour, IInteractable, IWorldBadgeSource
    {
        public static StorageChestStation ActiveOpenChest { get; private set; }
        public static readonly List<StorageChestStation> AllChests = new List<StorageChestStation>(64);

        [Header("Chest Configuration")]
        [SerializeField] private string _chestId;
        [SerializeField] private string _chestTitle = "Wooden Storage Chest";
        [SerializeField] [Range(4, 16)] private int _slotCount = 16;
        [SerializeField] private bool _isWildernessLootChest;
        [SerializeField] private bool _ownedByBoat;
        [SerializeField] private ItemDataSO[] _lootPool;
        [SerializeField] private ItemDataSO[] _starterItems;
        [SerializeField] private int[] _starterCounts;

        [Header("Event Channels")]
        [SerializeField] private StorageChestSnapshotEventChannelSO _snapshotEvent;
        [SerializeField] private StorageChestActionEventChannelSO _actionEvent;

        private StorageChestModel _model;
        private readonly ItemStack[] _snapshotBuffer = new ItemStack[StorageChestModel.MaxSlots];
        private PlayerSurvivalController _player;
        private GameSessionManager _session;
        private ISfxService _sfx;
        private string _statusMessage = "Click backpack items to store, or chest slots to withdraw.";
        private long _seededLootKey = long.MinValue;

        public StorageChestModel Model => _model ??= new StorageChestModel(_slotCount);
        public string ChestTitle => _chestTitle;
        public string ChestId => _chestId;
        public int SlotCount => Model.SlotCount;
        public bool IsOwnedByBoat => _ownedByBoat;
        public bool IsWildernessLootChest => _isWildernessLootChest;

        public void Configure(
            StorageChestSnapshotEventChannelSO snapshotEvent,
            StorageChestActionEventChannelSO actionEvent,
            int slotCount = 16,
            string title = "Wooden Storage Chest",
            string chestId = "",
            ItemDataSO[] lootPool = null,
            bool isWildernessLoot = false,
            bool ownedByBoat = false)
        {
            _snapshotEvent = snapshotEvent;
            _actionEvent = actionEvent;
            _slotCount = Mathf.Clamp(slotCount, StorageChestModel.MinSlots, StorageChestModel.MaxSlots);
            _chestTitle = string.IsNullOrEmpty(title) ? "Wooden Storage Chest" : title;
            _chestId = chestId ?? string.Empty;
            _lootPool = lootPool;
            _isWildernessLootChest = isWildernessLoot;
            _ownedByBoat = ownedByBoat;
            _model = new StorageChestModel(_slotCount);
        }

        private void Awake()
        {
            if (_model == null) _model = new StorageChestModel(_slotCount);
            if (_starterItems != null && _starterCounts != null && _model.IsEmpty)
            {
                SeedStarterSupplies(_starterItems, _starterCounts);
            }
            _player = FindAnyObjectByType<PlayerSurvivalController>();
            _session = FindAnyObjectByType<GameSessionManager>();
            _sfx = FindAnyObjectByType<AudioManager>();
        }

        private void OnEnable()
        {
            if (!AllChests.Contains(this)) AllChests.Add(this);
            if (_actionEvent != null) _actionEvent.Raised += HandleAction;
        }

        private void OnDisable()
        {
            AllChests.Remove(this);
            if (_actionEvent != null) _actionEvent.Raised -= HandleAction;
            if (ActiveOpenChest == this) ActiveOpenChest = null;
        }

        public string GetPersistenceKey(FloatingOriginManager fo)
        {
            if (!string.IsNullOrEmpty(_chestId)) return _chestId;
            Vector3 wPos = fo != null ? fo.ToWorldPosition(transform.position) : transform.position;
            return $"chest_{Mathf.RoundToInt(wPos.x)}_{Mathf.RoundToInt(wPos.y)}_{Mathf.RoundToInt(wPos.z)}";
        }

        public void SetSerializedStarterSupplies(ItemDataSO[] items, int[] counts)
        {
            _starterItems = items;
            _starterCounts = counts;
            if (_model != null) SeedStarterSupplies(items, counts);
        }

        public void SeedStarterSupplies(ItemDataSO[] items, int[] counts)
        {
            if (items == null || counts == null) return;
            Model.Clear();
            int n = Mathf.Min(items.Length, counts.Length);
            for (int i = 0; i < n; i++)
            {
                if (items[i] != null && counts[i] > 0)
                {
                    Model.TryAddItem(items[i], counts[i]);
                }
            }
        }

        public void SeedWildernessLoot(int worldSeed, Vector2Int chunkCoord)
        {
            if (!_isWildernessLootChest || _lootPool == null || _lootPool.Length == 0) return;
            long key = ((long)worldSeed << 32) ^ ((long)(chunkCoord.x & 0xFFFF) << 16) ^ (uint)(chunkCoord.y & 0xFFFF);
            if (_seededLootKey == key) return;
            _seededLootKey = key;

            Model.Clear();
            int pickCount = 2 + Mathf.FloorToInt(WorldDensitySampler.Hash01(chunkCoord.x * 7, 11, chunkCoord.y * 13, worldSeed + 311) * 3f);
            for (int i = 0; i < pickCount; i++)
            {
                float rIdx = WorldDensitySampler.Hash01(chunkCoord.x + i * 5, 19, chunkCoord.y - i * 3, worldSeed + 791 + i * 29);
                int idx = Mathf.Clamp(Mathf.FloorToInt(rIdx * _lootPool.Length), 0, _lootPool.Length - 1);
                ItemDataSO chosen = _lootPool[idx];
                if (chosen == null) continue;
                int qty = chosen.hasDurability ? 1 : (chosen.maxStack >= 10 ? 1 + Mathf.FloorToInt(WorldDensitySampler.Hash01(i, chunkCoord.x, chunkCoord.y, worldSeed + 997) * 3f) : 1);
                Model.TryAddItem(chosen, qty);
            }
        }

        public string GetPromptLabel(IItemCollector collector)
        {
            int occ = Model.OccupiedSlotCount;
            return $"Open {_chestTitle} ({occ}/{Model.SlotCount})";
        }

        public string GetPromptSubLabel(IItemCollector collector)
        {
            return _isWildernessLootChest ? "Wilderness Loot Cache · [E] Open" : "Store, Quick-Stack or Take All · [E]";
        }

        public bool CanInteract(IItemCollector collector) => true;

        public void Interact(IItemCollector collector)
        {
            OpenForPlayer();
        }

        public bool TryGetWorldBadge(out WorldBadgeSnapshot snapshot)
        {
            snapshot = new WorldBadgeSnapshot
            {
                visible = true,
                worldPosition = transform.position + Vector3.up * 1.2f,
                title = _chestTitle,
                subtitle = $"{Model.OccupiedSlotCount}/{Model.SlotCount} slots used",
                progress = Model.SlotCount > 0 ? (float)Model.OccupiedSlotCount / Model.SlotCount : 0f,
                showProgress = true,
                accentColor = new Color(0.92f, 0.62f, 0.24f, 1f)
            };
            return true;
        }

        public void OpenForPlayer()
        {
            if (_player == null) _player = FindAnyObjectByType<PlayerSurvivalController>();
            if (_session == null) _session = FindAnyObjectByType<GameSessionManager>();
            if (_sfx == null) _sfx = FindAnyObjectByType<AudioManager>();

            if (ActiveOpenChest != null && ActiveOpenChest != this)
            {
                ActiveOpenChest.PublishSnapshot(isOpen: false);
            }

            ActiveOpenChest = this;
            _statusMessage = Model.IsEmpty ? "Empty chest — click items on the right to store." : $"{Model.OccupiedSlotCount}/{Model.SlotCount} slots filled.";
            _sfx?.PlaySfx(SfxKind.CrateOpen, transform.position, 0.72f);
            _session?.SetChestOpen(true);
            _player?.PublishInventorySnapshotPublic();
            PublishSnapshot(isOpen: true);
        }

        public static void CloseActiveChestWithoutSession()
        {
            if (ActiveOpenChest == null) return;
            StorageChestStation chest = ActiveOpenChest;
            ActiveOpenChest = null;
            chest.PublishSnapshot(isOpen: false);
        }

        private void HandleAction(StorageChestAction action)
        {
            if (ActiveOpenChest != this) return;
            if (_player == null) _player = FindAnyObjectByType<PlayerSurvivalController>();

            switch (action.kind)
            {
                case ChestActionKind.CloseChest:
                    if (_session == null) _session = FindAnyObjectByType<GameSessionManager>();
                    _session?.SetChestOpen(false);
                    return;

                case ChestActionKind.WithdrawChestSlot:
                    if (Model.WithdrawToInventory(_player != null ? _player.Inventory : null, action.index, out string takeMsg))
                    {
                        _statusMessage = takeMsg;
                        _sfx?.PlayUiSfx(SfxKind.UiPickup, 0.65f);
                        _player?.PublishInventorySnapshotPublic();
                    }
                    else if (!string.IsNullOrEmpty(takeMsg))
                    {
                        _statusMessage = takeMsg;
                    }
                    PublishSnapshot(isOpen: true);
                    break;

                case ChestActionKind.DepositInventorySlot:
                    if (Model.DepositFromInventory(_player != null ? _player.Inventory : null, action.index, out string putMsg))
                    {
                        _statusMessage = putMsg;
                        _sfx?.PlayUiSfx(SfxKind.UiPlace, 0.65f);
                        _player?.PublishInventorySnapshotPublic();
                    }
                    else if (!string.IsNullOrEmpty(putMsg))
                    {
                        _statusMessage = putMsg;
                    }
                    PublishSnapshot(isOpen: true);
                    break;

                case ChestActionKind.QuickStack:
                    int stacked = Model.QuickStackFromInventory(_player != null ? _player.Inventory : null);
                    _statusMessage = stacked > 0 ? $"Quick-stacked {stacked} item(s)." : "No matching stacks to store.";
                    if (stacked > 0)
                    {
                        _sfx?.PlayUiSfx(SfxKind.UiPlace, 0.7f);
                        _player?.PublishInventorySnapshotPublic();
                    }
                    PublishSnapshot(isOpen: true);
                    break;

                case ChestActionKind.TakeAll:
                    int taken = Model.TakeAllToInventory(_player != null ? _player.Inventory : null);
                    _statusMessage = taken > 0 ? $"Took {taken} item(s)." : "Chest is empty or backpack full.";
                    if (taken > 0)
                    {
                        _sfx?.PlayUiSfx(SfxKind.UiPickup, 0.72f);
                        _player?.PublishInventorySnapshotPublic();
                    }
                    PublishSnapshot(isOpen: true);
                    break;
            }
        }

        public void PublishSnapshot(bool isOpen)
        {
            if (_snapshotEvent == null) return;
            Model.CopySnapshotInto(_snapshotBuffer);
            _snapshotEvent.Raise(new StorageChestSnapshot
            {
                isOpen = isOpen,
                chestTitle = _chestTitle,
                slotCount = Model.SlotCount,
                slots = _snapshotBuffer,
                statusMessage = _statusMessage
            });
        }
    }
}
