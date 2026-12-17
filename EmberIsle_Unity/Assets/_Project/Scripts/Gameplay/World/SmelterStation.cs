using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Gameplay
{
    public sealed class SmelterStation : MonoBehaviour, IInteractable, IWarmthSource, IStationProvider
    {
        [SerializeField] private ItemDataSO _oreItem;
        [SerializeField] private ItemDataSO _ingotItem;
        [SerializeField] private float _smeltDuration = 12f;

        private bool _smelting;
        private bool _ready;
        private float _elapsed;

        public CraftingStationType StationType => CraftingStationType.Smelter;
        public bool IsWarmthActive => _smelting;
        public float WarmthRadius => 6f;
        public float WarmthBonus => 12f;
        public bool RepelsShadowStalkers => _smelting;
        public Vector3 Position => transform.position;

        public void Configure(ItemDataSO oreItem, ItemDataSO ingotItem)
        {
            _oreItem = oreItem;
            _ingotItem = ingotItem;
        }

        private void Update()
        {
            if (!_smelting) return;
            _elapsed += Time.deltaTime;
            if (_elapsed >= _smeltDuration)
            {
                _smelting = false;
                _ready = true;
            }
        }

        public string GetPromptLabel(IItemCollector collector)
        {
            if (_ready) return "Collect Iron Ingot";
            if (_smelting) return $"Smelting Iron ({Mathf.CeilToInt(_smeltDuration - _elapsed)}s)";
            return "Insert Iron Ore to Smelt";
        }

        public string GetPromptSubLabel(IItemCollector collector) => "Stone Smelter";

        public bool CanInteract(IItemCollector collector)
        {
            if (_ready) return true;
            return !_smelting && collector?.ActiveHeldItem == _oreItem;
        }

        public void Interact(IItemCollector collector)
        {
            if (_ready && _ingotItem != null)
            {
                collector.TryAddItem(_ingotItem, 1);
                _ready = false;
                return;
            }

            if (!_smelting && collector != null && collector.ActiveHeldItem == _oreItem && collector.TryConsumeActiveItem(1))
            {
                _smelting = true;
                _elapsed = 0f;
            }
        }
    }
}
