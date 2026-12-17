using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Gameplay
{
    public sealed class LootCrateInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string _crateTitle = "Supply Crate";
        [SerializeField] private ItemDataSO[] _lootItems;
        [SerializeField] private int[] _lootCounts;
        [SerializeField] private Transform _lidVisual;

        private bool _isOpened;
        private ISfxService _sfx;
        private ImpactVfxManager _vfx;

        public void Configure(string title, ItemDataSO[] items, int[] counts, Transform lidVisual = null)
        {
            _crateTitle = title;
            _lootItems = items;
            _lootCounts = counts;
            _lidVisual = lidVisual;
        }

        private void Awake()
        {
            _sfx = FindAnyObjectByType<AudioManager>();
            _vfx = FindAnyObjectByType<ImpactVfxManager>();
        }

        public string GetPromptLabel(IItemCollector collector) => _isOpened ? $"{_crateTitle} (Looted)" : $"Open {_crateTitle}";
        public string GetPromptSubLabel(IItemCollector collector) => _isOpened ? "Empty" : "Salvage supplies with [E]";
        public bool CanInteract(IItemCollector collector) => !_isOpened && collector != null;

        public void Interact(IItemCollector collector)
        {
            if (!CanInteract(collector)) return;
            _isOpened = true;
            _sfx?.PlaySfx(SfxKind.CrateOpen, transform.position, 0.85f);
            _vfx?.PlayImpact(ImpactVfxKind.WoodChips, transform.position + Vector3.up * 0.45f, Vector3.up);

            if (_lidVisual != null)
            {
                _lidVisual.localRotation = Quaternion.Euler(-72f, 0f, 0f);
            }

            if (_lootItems != null)
            {
                for (int i = 0; i < _lootItems.Length; i++)
                {
                    if (_lootItems[i] == null) continue;
                    int count = (_lootCounts != null && i < _lootCounts.Length) ? Mathf.Max(1, _lootCounts[i]) : 1;
                    collector.TryAddItem(_lootItems[i], count);
                }
            }

            if (collector is PlayerSurvivalController psc)
            {
                psc.ShowToast($"Looted {_crateTitle}!");
            }
        }
    }
}
