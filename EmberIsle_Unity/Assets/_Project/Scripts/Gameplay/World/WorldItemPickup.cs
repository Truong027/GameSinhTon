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

        private Transform _visualChild;
        private Vector3 _baseLocalPos;
        private float _spinPhase;

        public ItemDataSO ItemData => _itemData;

        public void Initialize(ItemDataSO item, int count = 1, float durability = -1f)
        {
            _itemData = item;
            _count = Mathf.Max(1, count);
            _durability = durability;
        }

        private void Awake()
        {
            if (transform.childCount > 0)
            {
                _visualChild = transform.GetChild(0);
                _baseLocalPos = _visualChild.localPosition;
            }
            _spinPhase = Random.Range(0f, 6.28f);
        }

        private void Update()
        {
            if (_visualChild != null)
            {
                _visualChild.Rotate(Vector3.up, 32f * Time.deltaTime, Space.Self);
                _visualChild.localPosition = _baseLocalPos + Vector3.up * (Mathf.Sin(Time.time * 2.4f + _spinPhase) * 0.04f);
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
