using UnityEngine;
using UnityEngine.UI;
using EmberIsle.Core;

namespace EmberIsle.UI
{
    /// <summary>
    /// Pure Event-Channel Storage Chest UI (Obsidian Slate & Warm Ember).
    /// Dynamically renders 4, 8, 12, or 16 chest slots alongside the 24-slot backpack grid.
    /// Zero dependency on EmberIsle.Gameplay.
    /// </summary>
    public sealed class StorageChestPanel : MonoBehaviour
    {
        [Header("Event Channels (Pure SO)")]
        [SerializeField] private StorageChestSnapshotEventChannelSO _chestSnapshotEvent;
        [SerializeField] private StorageChestActionEventChannelSO _chestActionEvent;
        [SerializeField] private InventorySnapshotEventChannelSO _inventorySnapshotEvent;

        [Header("Root & Controls")]
        [SerializeField] private GameObject _panelRoot;
        [SerializeField] private Text _titleText;
        [SerializeField] private Text _statusText;
        [SerializeField] private Text _capacityText;
        [SerializeField] private Button _closeButton;
        [SerializeField] private Button _quickStackButton;
        [SerializeField] private Button _takeAllButton;

        [Header("Chest Slots (max 16)")]
        [SerializeField] private Button[] _chestButtons;
        [SerializeField] private Image[] _chestIcons;
        [SerializeField] private Text[] _chestCounts;

        [Header("Backpack Slots (24)")]
        [SerializeField] private Button[] _bagButtons;
        [SerializeField] private Image[] _bagIcons;
        [SerializeField] private Text[] _bagCounts;

        private StorageChestSnapshot _latestChest;
        private InventorySnapshot _latestInv;

        public void Configure(
            StorageChestSnapshotEventChannelSO chestSnapshotEvent,
            StorageChestActionEventChannelSO chestActionEvent,
            InventorySnapshotEventChannelSO inventorySnapshotEvent,
            GameObject panelRoot,
            Text titleText,
            Text statusText,
            Text capacityText,
            Button closeButton,
            Button quickStackButton,
            Button takeAllButton,
            Button[] chestButtons,
            Image[] chestIcons,
            Text[] chestCounts,
            Button[] bagButtons,
            Image[] bagIcons,
            Text[] bagCounts)
        {
            _chestSnapshotEvent = chestSnapshotEvent;
            _chestActionEvent = chestActionEvent;
            _inventorySnapshotEvent = inventorySnapshotEvent;
            _panelRoot = panelRoot;
            _titleText = titleText;
            _statusText = statusText;
            _capacityText = capacityText;
            _closeButton = closeButton;
            _quickStackButton = quickStackButton;
            _takeAllButton = takeAllButton;
            _chestButtons = chestButtons;
            _chestIcons = chestIcons;
            _chestCounts = chestCounts;
            _bagButtons = bagButtons;
            _bagIcons = bagIcons;
            _bagCounts = bagCounts;
        }

        private void OnEnable()
        {
            if (_chestSnapshotEvent != null) _chestSnapshotEvent.Raised += HandleChestSnapshot;
            if (_inventorySnapshotEvent != null) _inventorySnapshotEvent.Raised += HandleInventorySnapshot;
        }

        private void OnDisable()
        {
            if (_chestSnapshotEvent != null) _chestSnapshotEvent.Raised -= HandleChestSnapshot;
            if (_inventorySnapshotEvent != null) _inventorySnapshotEvent.Raised -= HandleInventorySnapshot;
        }

        private void Start()
        {
            if (_closeButton != null) _closeButton.onClick.AddListener(() => Raise(ChestActionKind.CloseChest, 0));
            if (_quickStackButton != null) _quickStackButton.onClick.AddListener(() => Raise(ChestActionKind.QuickStack, 0));
            if (_takeAllButton != null) _takeAllButton.onClick.AddListener(() => Raise(ChestActionKind.TakeAll, 0));

            if (_chestButtons != null)
            {
                for (int i = 0; i < _chestButtons.Length; i++)
                {
                    int idx = i;
                    if (_chestButtons[i] != null)
                    {
                        _chestButtons[i].onClick.AddListener(() => Raise(ChestActionKind.WithdrawChestSlot, idx));
                    }
                }
            }
            if (_bagButtons != null)
            {
                for (int i = 0; i < _bagButtons.Length; i++)
                {
                    int idx = i;
                    if (_bagButtons[i] != null)
                    {
                        _bagButtons[i].onClick.AddListener(() => Raise(ChestActionKind.DepositInventorySlot, idx));
                    }
                }
            }

            if (_panelRoot != null) _panelRoot.SetActive(false);
        }

        private void Raise(ChestActionKind kind, int idx)
        {
            _chestActionEvent?.Raise(new StorageChestAction { kind = kind, index = idx });
        }

        private void HandleChestSnapshot(StorageChestSnapshot snap)
        {
            _latestChest = snap;
            RefreshView();
        }

        private void HandleInventorySnapshot(InventorySnapshot snap)
        {
            _latestInv = snap;
            if (_latestChest != null && _latestChest.isOpen) RefreshBag();
        }

        private void RefreshView()
        {
            bool open = _latestChest != null && _latestChest.isOpen;
            if (_panelRoot != null) _panelRoot.SetActive(open);
            if (!open) return;

            if (_titleText != null) _titleText.text = string.IsNullOrEmpty(_latestChest.chestTitle) ? "STORAGE CHEST" : _latestChest.chestTitle.ToUpperInvariant();
            if (_statusText != null) _statusText.text = _latestChest.statusMessage ?? string.Empty;

            int activeSlots = Mathf.Clamp(_latestChest.slotCount, 4, _chestButtons != null ? _chestButtons.Length : 16);
            int used = 0;
            if (_chestButtons != null)
            {
                for (int i = 0; i < _chestButtons.Length; i++)
                {
                    bool visible = i < activeSlots;
                    if (_chestButtons[i] != null) _chestButtons[i].gameObject.SetActive(visible);
                    if (!visible) continue;

                    ItemStack s = (_latestChest.slots != null && i < _latestChest.slots.Length) ? _latestChest.slots[i] : default;
                    if (!s.IsEmpty) used++;
                    ApplySlotVisual(
                        _chestIcons != null && i < _chestIcons.Length ? _chestIcons[i] : null,
                        _chestCounts != null && i < _chestCounts.Length ? _chestCounts[i] : null,
                        s);
                }
            }
            if (_capacityText != null) _capacityText.text = $"{used} / {activeSlots} SLOTS";

            RefreshBag();
        }

        private void RefreshBag()
        {
            if (_bagButtons == null || _latestInv == null || _latestInv.slots == null) return;
            for (int i = 0; i < _bagButtons.Length; i++)
            {
                ItemStack s = i < _latestInv.slots.Length ? _latestInv.slots[i] : default;
                ApplySlotVisual(
                    _bagIcons != null && i < _bagIcons.Length ? _bagIcons[i] : null,
                    _bagCounts != null && i < _bagCounts.Length ? _bagCounts[i] : null,
                    s);
            }
        }

        private static void ApplySlotVisual(Image icon, Text countText, ItemStack s)
        {
            if (s.IsEmpty)
            {
                if (icon != null) { icon.enabled = false; icon.sprite = null; }
                if (countText != null) countText.text = string.Empty;
                return;
            }
            if (icon != null)
            {
                icon.sprite = s.item.icon;
                icon.color = s.item.icon != null ? Color.white : s.item.accentColor;
                icon.enabled = true;
            }
            if (countText != null)
            {
                countText.text = s.count > 1 ? s.count.ToString() : string.Empty;
            }
        }
    }
}
