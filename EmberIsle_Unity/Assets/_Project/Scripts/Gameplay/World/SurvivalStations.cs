using System.Collections.Generic;
using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Gameplay
{
    public sealed class WorkbenchStation : MonoBehaviour, IStationProvider, IInteractable
    {
        public CraftingStationType StationType => CraftingStationType.Workbench;
        public string GetPromptLabel(IItemCollector collector) => "Workbench (Open [Tab] near bench)";
        public string GetPromptSubLabel(IItemCollector collector) => "Unlocks Bow, Pickaxe, Soup & Tools";
        public bool CanInteract(IItemCollector collector) => true;

        public void Interact(IItemCollector collector)
        {
            if (collector is PlayerSurvivalController psc)
            {
                psc.ShowToast("Press [Tab] beside Workbench to craft Tier-2 gear!");
            }
        }
    }

    public sealed class RespawnBedStation : MonoBehaviour, IInteractable
    {
        public string GetPromptLabel(IItemCollector collector) => "Bind Respawn Bed";
        public string GetPromptSubLabel(IItemCollector collector) => "Sets wake-up point if you fall";
        public bool CanInteract(IItemCollector collector) => collector != null;

        public void Interact(IItemCollector collector)
        {
            collector.BindRespawnPoint(transform.position + Vector3.up * 0.4f);
        }
    }

    public sealed class StorageChestStation : MonoBehaviour, IInteractable
    {
        private readonly List<ItemStack> _stored = new List<ItemStack>(12);

        public string GetPromptLabel(IItemCollector collector)
        {
            ItemDataSO held = collector?.ActiveHeldItem;
            return held != null ? $"Store {held.displayName} in Chest" : $"Retrieve Item ({_stored.Count} stored)";
        }

        public string GetPromptSubLabel(IItemCollector collector) => $"Chest Contents: {_stored.Count} stacks";
        public bool CanInteract(IItemCollector collector) => collector != null && (collector.ActiveHeldItem != null || _stored.Count > 0);

        public void Interact(IItemCollector collector)
        {
            if (collector == null) return;
            ItemDataSO held = collector.ActiveHeldItem;
            if (held != null && collector.TryConsumeActiveItem(1))
            {
                _stored.Add(new ItemStack { item = held, count = 1, durability = held.maxDurability });
                return;
            }

            if (_stored.Count > 0)
            {
                int last = _stored.Count - 1;
                ItemStack stack = _stored[last];
                if (collector.TryAddItem(stack.item, stack.count, stack.durability))
                {
                    _stored.RemoveAt(last);
                }
            }
        }
    }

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

    public sealed class SpikeTrapHazard : MonoBehaviour
    {
        [SerializeField] private float _damagePerTrigger = 28f;
        private float _cooldown;

        private void Update()
        {
            if (_cooldown > 0f) _cooldown -= Time.deltaTime;
        }

        private void OnTriggerStay(Collider other)
        {
            if (_cooldown > 0f) return;
            NightCreatureAI creature = other.GetComponentInParent<NightCreatureAI>();
            if (creature != null && creature.IsAlive)
            {
                creature.ApplyDamage(_damagePerTrigger, other.transform.position, Vector3.up, null);
                _cooldown = 1.1f;
            }
        }
    }

    public sealed class JournalRelicInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string _knotName = "castaway_journal_1";
        [SerializeField] private string _promptTitle = "Inspect Castaway Journal";
        [SerializeField] private string _subTitle = "Read survivor notes";

        public void Configure(string knotName, string promptTitle, string subTitle)
        {
            _knotName = knotName;
            _promptTitle = promptTitle;
            _subTitle = subTitle;
        }

        public string GetPromptLabel(IItemCollector collector) => _promptTitle;
        public string GetPromptSubLabel(IItemCollector collector) => _subTitle;
        public bool CanInteract(IItemCollector collector) => collector != null;
        public void Interact(IItemCollector collector) => collector.OpenNarrativeKnot(_knotName);
    }

    public sealed class DeathPouchInteractable : MonoBehaviour, IInteractable
    {
        private readonly List<ItemStack> _items = new List<ItemStack>();

        public static void SpawnAt(Vector3 pos, List<ItemStack> items)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "DeathPouch";
            go.transform.position = pos;
            go.transform.localScale = new Vector3(0.6f, 0.45f, 0.6f);
            Renderer r = go.GetComponent<Renderer>();
            if (r != null) r.material.color = new Color(0.55f, 0.35f, 0.16f);
            DeathPouchInteractable pouch = go.AddComponent<DeathPouchInteractable>();
            pouch._items.AddRange(items);
        }

        public string GetPromptLabel(IItemCollector collector) => $"Recover Dropped Pack ({_items.Count} stacks)";
        public string GetPromptSubLabel(IItemCollector collector) => "Press [E] to reclaim items";
        public bool CanInteract(IItemCollector collector) => collector != null && _items.Count > 0;

        public void Interact(IItemCollector collector)
        {
            for (int i = _items.Count - 1; i >= 0; i--)
            {
                ItemStack s = _items[i];
                if (collector.TryAddItem(s.item, s.count, s.durability))
                {
                    _items.RemoveAt(i);
                }
            }
            if (_items.Count == 0) Destroy(gameObject);
        }
    }
}
