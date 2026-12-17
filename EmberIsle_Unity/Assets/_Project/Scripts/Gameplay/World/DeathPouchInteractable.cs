using System.Collections.Generic;
using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Gameplay
{
    public sealed class DeathPouchInteractable : MonoBehaviour, IInteractable
    {
        private readonly List<ItemStack> _items = new List<ItemStack>();

        public static void SpawnAt(Vector3 pos, List<ItemStack> items, GameObject pouchPrefab = null)
        {
            GameObject go;
            if (pouchPrefab != null)
            {
                go = Instantiate(pouchPrefab, pos, Quaternion.identity);
                go.name = "DeathPouch";
            }
            else
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                go.name = "DeathPouch";
                go.transform.position = pos;
                go.transform.localScale = new Vector3(0.48f, 0.28f, 0.38f);
                Renderer r = go.GetComponent<Renderer>();
                Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
                if (r != null && urpLit != null)
                {
                    Material mat = new Material(urpLit);
                    mat.SetColor("_BaseColor", new Color(0.38f, 0.23f, 0.13f));
                    mat.SetFloat("_Smoothness", 0.25f);
                    r.sharedMaterial = mat;
                }
            }

            if (go.GetComponent<Collider>() == null)
            {
                BoxCollider col = go.AddComponent<BoxCollider>();
                col.size = new Vector3(0.6f, 0.45f, 0.6f);
            }

            DeathPouchInteractable pouch = go.GetComponent<DeathPouchInteractable>();
            if (pouch == null) pouch = go.AddComponent<DeathPouchInteractable>();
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
