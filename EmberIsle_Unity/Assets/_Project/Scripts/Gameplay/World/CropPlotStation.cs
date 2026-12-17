using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Gameplay
{
    public sealed class CropPlotStation : MonoBehaviour, IInteractable
    {
        [SerializeField] private ItemDataSO _seedItem;
        [SerializeField] private ItemDataSO _harvestItem;
        [SerializeField] private float _growDuration = 40f;
        [SerializeField] private Transform _plantVisual;

        private bool _planted;
        private float _elapsed;

        public void Configure(ItemDataSO seedItem, ItemDataSO harvestItem, Transform plantVisual)
        {
            _seedItem = seedItem;
            _harvestItem = harvestItem;
            _plantVisual = plantVisual;
            if (_plantVisual != null) _plantVisual.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (!_planted) return;
            _elapsed = Mathf.Min(_growDuration, _elapsed + Time.deltaTime);
            if (_plantVisual != null)
            {
                float ratio = Mathf.Clamp01(_elapsed / Mathf.Max(1f, _growDuration));
                float scale = Mathf.Lerp(0.25f, 1.0f, ratio);
                _plantVisual.localScale = Vector3.one * scale;
            }
        }

        private bool IsMature => _planted && _elapsed >= _growDuration;

        public string GetPromptLabel(IItemCollector collector)
        {
            if (IsMature) return "Harvest Wild Berries (x3)";
            if (_planted) return $"Growing ({Mathf.RoundToInt((_elapsed / _growDuration) * 100f)}%)";
            return "Plant Berry Seed";
        }

        public string GetPromptSubLabel(IItemCollector collector) => _planted ? "Crop Plot" : "Hold Berry Seed & press [E]";

        public bool CanInteract(IItemCollector collector)
        {
            if (IsMature) return true;
            if (!_planted && collector?.ActiveHeldItem != null && collector.ActiveHeldItem == _seedItem) return true;
            return false;
        }

        public void Interact(IItemCollector collector)
        {
            if (IsMature && _harvestItem != null)
            {
                collector.TryAddItem(_harvestItem, 3);
                _planted = false;
                _elapsed = 0f;
                if (_plantVisual != null) _plantVisual.gameObject.SetActive(false);
                return;
            }

            if (!_planted && collector != null && collector.ActiveHeldItem == _seedItem && collector.TryConsumeActiveItem(1))
            {
                _planted = true;
                _elapsed = 0f;
                if (_plantVisual != null)
                {
                    _plantVisual.gameObject.SetActive(true);
                    _plantVisual.localScale = Vector3.one * 0.25f;
                }
            }
        }
    }
}
