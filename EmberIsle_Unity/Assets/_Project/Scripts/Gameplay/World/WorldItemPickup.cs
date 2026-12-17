using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Gameplay
{
    [RequireComponent(typeof(Collider))]
    public sealed class WorldItemPickup : MonoBehaviour, IInteractable
    {
        [SerializeField] private ItemDataSO _itemData;
        [SerializeField] private int _count = 1;
        [SerializeField] private float _durability = -1f;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private Transform _visualChild;

        public ItemDataSO ItemData => _itemData;

        public void Initialize(ItemDataSO item, int count = 1, float durability = -1f)
        {
            _itemData = item;
            _count = Mathf.Max(1, count);
            _durability = durability;
            ApplyVisualTint();
        }

        private void Awake()
        {
            if (transform.childCount > 0)
            {
                _visualChild = transform.GetChild(0);
            }
            ApplyVisualTint();
        }

        private void ApplyVisualTint()
        {
            if (_itemData == null || !_itemData.useVisualTint) return;
            var mpb = new MaterialPropertyBlock();
            Renderer[] rends = GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rends.Length; i++)
            {
                if (rends[i] == null || rends[i] is ParticleSystemRenderer) continue;
                int subCount = rends[i].sharedMaterials != null ? rends[i].sharedMaterials.Length : 1;
                for (int m = 0; m < subCount; m++)
                {
                    rends[i].GetPropertyBlock(mpb, m);
                    mpb.SetColor(BaseColorId, _itemData.visualTint);
                    rends[i].SetPropertyBlock(mpb, m);
                }
            }
        }

        public string GetPromptLabel(IItemCollector collector)
        {
            if (_itemData == null) return "Pick up Item";
            return _count > 1 ? $"Pick up {_itemData.displayName} x{_count}" : $"Pick up {_itemData.displayName}";
        }

        public string GetPromptSubLabel(IItemCollector collector)
        {
            return _itemData != null ? _itemData.category.ToString() : string.Empty;
        }

        public bool CanInteract(IItemCollector collector) => _itemData != null && collector != null;

        public void Interact(IItemCollector collector)
        {
            if (!CanInteract(collector)) return;
            if (collector.TryAddItem(_itemData, _count, _durability))
            {
                Destroy(gameObject);
            }
        }
    }
}
