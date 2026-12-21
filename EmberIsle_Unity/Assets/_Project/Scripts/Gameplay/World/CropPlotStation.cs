using System;
using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Gameplay
{
    public sealed class CropPlotStation : MonoBehaviour, IInteractable, IWorldBadgeSource
    {
        [Serializable]
        public struct CropRecipeEntry
        {
            public ItemDataSO seedItem;
            public ItemDataSO harvestItem;
            public float growSeconds;
            public int harvestYield;
        }

        [SerializeField] private CropRecipeEntry[] _crops = Array.Empty<CropRecipeEntry>();
        [SerializeField] private Transform _plantVisual;
        [SerializeField] private MeshFilter _plantFilter;
        [SerializeField] private MeshRenderer _plantRenderer;
        [SerializeField] private MeshRenderer _soilRenderer;
        [SerializeField] private Material _drySoilMat;
        [SerializeField] private Material _wetSoilMat;
        [SerializeField] private ItemToastEventChannelSO _itemToastEvent;

        private readonly CropGrowthModel _growth = new CropGrowthModel();
        private WeatherController _weather;
        private ISfxService _sfx;
        private int _activeCropIndex = -1;
        private MaterialPropertyBlock _mpb;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        public bool IsPlanted => _growth.IsPlanted;
        public bool IsWatered => _growth.IsWatered;
        public bool IsMature => _growth.IsMature;
        public float GrowthProgress => _growth.Progress;
        public int SupportedCropCount => _crops != null ? _crops.Length : 0;

        public void Configure(
            CropRecipeEntry[] crops,
            Transform plantVisual,
            MeshRenderer soilRenderer,
            Material drySoilMat,
            Material wetSoilMat,
            ItemToastEventChannelSO itemToastEvent = null)
        {
            _crops = crops ?? Array.Empty<CropRecipeEntry>();
            _plantVisual = plantVisual;
            if (_plantVisual != null)
            {
                _plantFilter = _plantVisual.GetComponent<MeshFilter>();
                _plantRenderer = _plantVisual.GetComponent<MeshRenderer>();
                _plantVisual.gameObject.SetActive(false);
            }
            _soilRenderer = soilRenderer;
            _drySoilMat = drySoilMat;
            _wetSoilMat = wetSoilMat;
            _itemToastEvent = itemToastEvent;
            ApplySoilMaterial(false);
        }

        private void Awake()
        {
            _weather = FindAnyObjectByType<WeatherController>();
            _sfx = FindAnyObjectByType<AudioManager>();
            if (_plantVisual != null && _plantFilter == null)
            {
                _plantFilter = _plantVisual.GetComponent<MeshFilter>();
                _plantRenderer = _plantVisual.GetComponent<MeshRenderer>();
            }
        }

        private void Update()
        {
            if (!_growth.IsPlanted) return;

            if (!_growth.IsWatered && _weather != null && _weather.IsRaining)
            {
                if (_growth.Water()) ApplySoilMaterial(true);
            }

            _growth.Tick(Time.deltaTime);
            if (_plantVisual != null)
            {
                float scale = Mathf.Lerp(0.25f, 1.0f, _growth.Progress);
                _plantVisual.localScale = Vector3.one * scale;
            }
        }

        public string GetPromptLabel(IItemCollector collector)
        {
            if (IsMature && HasValidActiveCrop(out CropRecipeEntry matureEntry))
                return $"Harvest {matureEntry.harvestItem.displayName} (x{Mathf.Max(1, matureEntry.harvestYield)})";

            if (_growth.IsPlanted)
            {
                if (!_growth.IsWatered && collector?.ActiveHeldItem != null && collector.ActiveHeldItem.isWateringTool)
                    return "Water Crop (2x Growth Speed)";
                string waterTag = _growth.IsWatered ? "Watered 2x" : "Dry";
                return $"Growing ({Mathf.RoundToInt(_growth.Progress * 100f)}% · {waterTag})";
            }

            if (FindCropIndex(collector?.ActiveHeldItem) >= 0)
                return $"Plant {collector.ActiveHeldItem.displayName}";

            return "Empty Crop Plot";
        }

        public string GetPromptSubLabel(IItemCollector collector)
        {
            if (IsMature) return "Crop Plot · Ready!";
            if (_growth.IsPlanted) return _growth.IsWatered ? "Soil Moist (2x Speed)" : "Hold Water Flask & [E] to Water";
            return "Hold Any Crop Seed & Press [E]";
        }

        public bool CanInteract(IItemCollector collector)
        {
            if (IsMature) return true;
            if (_growth.IsPlanted && !_growth.IsWatered && collector?.ActiveHeldItem != null && collector.ActiveHeldItem.isWateringTool)
                return true;
            if (!_growth.IsPlanted && FindCropIndex(collector?.ActiveHeldItem) >= 0)
                return true;
            return false;
        }

        public void Interact(IItemCollector collector)
        {
            if (collector == null) return;

            if (IsMature && HasValidActiveCrop(out CropRecipeEntry entry))
            {
                int yieldCount = Mathf.Max(1, entry.harvestYield);
                if (collector.TryAddItem(entry.harvestItem, yieldCount))
                {
                    _sfx?.PlaySfx(SfxKind.HarvestPop, transform.position, 0.72f);
                    _itemToastEvent?.Raise(new ItemToastPayload
                    {
                        item = entry.harvestItem,
                        title = $"Harvested {entry.harvestItem.displayName} x{yieldCount}",
                        subtitle = _growth.IsWatered ? "Irrigated Crop Plot Yield" : "Crop Plot Yield",
                        kind = ToastKind.Harvest
                    });
                    ResetPlot();
                }
                return;
            }

            if (_growth.IsPlanted && !_growth.IsWatered && collector.ActiveHeldItem != null && collector.ActiveHeldItem.isWateringTool)
            {
                if (_growth.Water())
                {
                    ApplySoilMaterial(true);
                    _sfx?.PlaySfx(SfxKind.WaterSplash, transform.position, 0.75f);
                }
                return;
            }

            if (!_growth.IsPlanted)
            {
                int idx = FindCropIndex(collector.ActiveHeldItem);
                if (idx >= 0 && collector.TryConsumeActiveItem(1))
                {
                    _activeCropIndex = idx;
                    CropRecipeEntry chosen = _crops[idx];
                    _growth.Plant(chosen.growSeconds);
                    ApplySoilMaterial(false);
                    ApplyCropVisual(chosen.harvestItem);
                    _sfx?.PlaySfx(SfxKind.BushRustle, transform.position, 0.7f);
                }
            }
        }

        public bool TryGetWorldBadge(out WorldBadgeSnapshot snapshot)
        {
            if (!_growth.IsPlanted)
            {
                snapshot = new WorldBadgeSnapshot
                {
                    visible = true,
                    worldPosition = transform.position + Vector3.up * 1.30f,
                    title = "Crop Plot",
                    subtitle = "Hold Seed & Press [E] to Plant",
                    progress = 0f,
                    showProgress = false,
                    accentColor = new Color(0.55f, 0.80f, 0.42f, 1f)
                };
                return true;
            }

            string cropName = HasValidActiveCrop(out CropRecipeEntry entry) && entry.harvestItem != null
                ? entry.harvestItem.displayName
                : "Crop";
            string sub = IsMature
                ? "MATURE · Press [E] to Harvest"
                : (_growth.IsWatered ? $"WET (2x) · Growth {Mathf.RoundToInt(_growth.Progress * 100f)}%" : $"DRY (1x) · Growth {Mathf.RoundToInt(_growth.Progress * 100f)}% · Water [E]");

            snapshot = new WorldBadgeSnapshot
            {
                visible = true,
                worldPosition = transform.position + Vector3.up * 1.30f,
                title = cropName,
                subtitle = sub,
                progress = _growth.Progress,
                showProgress = true,
                accentColor = IsMature
                    ? new Color(1.0f, 0.82f, 0.30f, 1f)
                    : (_growth.IsWatered ? new Color(0.28f, 0.78f, 0.96f, 1f) : new Color(0.55f, 0.80f, 0.42f, 1f))
            };
            return true;
        }

        private int FindCropIndex(ItemDataSO seed)
        {
            if (seed == null || _crops == null) return -1;
            for (int i = 0; i < _crops.Length; i++)
            {
                if (_crops[i].seedItem == seed) return i;
            }
            return -1;
        }

        private bool HasValidActiveCrop(out CropRecipeEntry entry)
        {
            if (_crops != null && _activeCropIndex >= 0 && _activeCropIndex < _crops.Length && _crops[_activeCropIndex].harvestItem != null)
            {
                entry = _crops[_activeCropIndex];
                return true;
            }
            entry = default;
            return false;
        }

        private void ApplyCropVisual(ItemDataSO harvestItem)
        {
            if (_plantVisual == null) return;
            _plantVisual.gameObject.SetActive(true);
            _plantVisual.localScale = Vector3.one * 0.25f;
            if (harvestItem != null)
            {
                if (_plantFilter != null && harvestItem.itemMesh != null)
                    _plantFilter.sharedMesh = harvestItem.itemMesh;
                if (_plantRenderer != null && harvestItem.worldPrefab != null)
                {
                    MeshRenderer src = harvestItem.worldPrefab.GetComponentInChildren<MeshRenderer>();
                    if (src != null)
                    {
                        _plantRenderer.sharedMaterials = src.sharedMaterials;
                        int subCount = src.sharedMaterials != null ? src.sharedMaterials.Length : 1;
                        if (harvestItem.useVisualTint)
                        {
                            if (_mpb == null) _mpb = new MaterialPropertyBlock();
                            for (int m = 0; m < subCount; m++)
                            {
                                _plantRenderer.GetPropertyBlock(_mpb, m);
                                _mpb.SetColor(BaseColorId, harvestItem.visualTint);
                                _plantRenderer.SetPropertyBlock(_mpb, m);
                            }
                        }
                        else
                        {
                            for (int m = 0; m < subCount; m++)
                            {
                                _plantRenderer.SetPropertyBlock(null, m);
                            }
                        }
                    }
                }
            }
        }

        private void ApplySoilMaterial(bool wet)
        {
            if (_soilRenderer == null) return;
            Material target = wet ? _wetSoilMat : _drySoilMat;
            if (target != null) _soilRenderer.sharedMaterial = target;
        }

        private void ResetPlot()
        {
            _growth.Reset();
            _activeCropIndex = -1;
            ApplySoilMaterial(false);
            if (_plantVisual != null) _plantVisual.gameObject.SetActive(false);
        }
    }
}
