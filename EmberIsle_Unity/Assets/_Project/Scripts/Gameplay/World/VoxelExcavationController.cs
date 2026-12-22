using System.Collections.Generic;
using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Gameplay
{
    /// <summary>
    /// Allows Minecraft-style 3D voxel excavation of Marching Cubes terrain using Pickaxes or IronShovel.
    /// Awards depth-stratified rock/ore/gem drops (rarer &amp; more valuable deeper underground) and protects Bedrock.
    /// </summary>
    public sealed class VoxelExcavationController : MonoBehaviour
    {
        [SerializeField] private ItemDataSO[] _allItems;
        [SerializeField] private StringEventChannelSO _toastChannel;

        private readonly Dictionary<string, ItemDataSO> _itemLookup = new Dictionary<string, ItemDataSO>(256);
        private WorldChunkManager _chunkManager;
        private ImpactVfxManager _vfx;
        private ISfxService _sfx;
        private int _editOrdinal;

        public void Configure(ItemDataSO[] allItems, StringEventChannelSO toastChannel = null)
        {
            _allItems = allItems;
            _toastChannel = toastChannel;
            RebuildLookup();
        }

        private void Awake()
        {
            _chunkManager = FindAnyObjectByType<WorldChunkManager>();
            _vfx = FindAnyObjectByType<ImpactVfxManager>();
            _sfx = FindAnyObjectByType<AudioManager>();
            RebuildLookup();
        }

        private void RebuildLookup()
        {
            _itemLookup.Clear();
            if (_allItems == null) return;
            for (int i = 0; i < _allItems.Length; i++)
            {
                if (_allItems[i] != null && !string.IsNullOrEmpty(_allItems[i].itemId))
                {
                    _itemLookup[_allItems[i].itemId] = _allItems[i];
                }
            }
        }

        public bool TryExcavateTerrain(RaycastHit hit, ItemDataSO heldItem, PlayerSurvivalController player, out bool hitBedrock)
        {
            hitBedrock = false;
            if (heldItem == null || string.IsNullOrEmpty(heldItem.itemId) || hit.collider == null) return false;

            string id = heldItem.itemId;
            bool canDig = id.EndsWith("Pickaxe") || id == "IronShovel";
            if (!canDig) return false;

            if (hit.collider.GetComponent<TerrainChunkMarker>() == null) return false;
            if (_chunkManager == null) _chunkManager = FindAnyObjectByType<WorldChunkManager>();
            if (_chunkManager == null) return false;

            int toolTier = id.StartsWith("Steel") ? 3 : (id.StartsWith("Iron") ? 2 : (id.StartsWith("Copper") ? 1 : 0));
            float radius = id == "IronShovel" ? 1.85f : (1.65f + toolTier * 0.22f);
            float strength = 3.2f + toolTier * 0.85f;
            Vector3 carveCenter = hit.point - hit.normal * 0.55f;

            if (!_chunkManager.CarveSphere(carveCenter, radius, strength, out hitBedrock))
            {
                if (hitBedrock)
                {
                    _vfx?.PlayImpact(ImpactVfxKind.StoneSparks, hit.point, hit.normal);
                    _sfx?.PlaySfx(SfxKind.RockHit, hit.point, 0.85f);
                    _toastChannel?.Raise("Unbreakable Bedrock (-128m)!");
                }
                return false;
            }

            _vfx?.PlayImpact(ImpactVfxKind.StoneSparks, hit.point, hit.normal);
            _sfx?.PlaySfx(SfxKind.RockHit, hit.point, 0.78f);

            _editOrdinal++;
            Vector3 worldHit = _chunkManager.ToWorldPosition(carveCenter);
            OreStratificationTable.ResolveExcavationDrop(
                worldHit,
                _chunkManager.WorldSeed,
                _editOrdinal,
                toolTier,
                out string primaryId,
                out string bonusId,
                out int bonusCount);

            if (player != null && player.Inventory != null)
            {
                if (!string.IsNullOrEmpty(primaryId) && _itemLookup.TryGetValue(primaryId, out ItemDataSO primarySo))
                {
                    player.Inventory.AddItem(primarySo, 1);
                }
                if (!string.IsNullOrEmpty(bonusId) && bonusCount > 0 && _itemLookup.TryGetValue(bonusId, out ItemDataSO bonusSo))
                {
                    player.Inventory.AddItem(bonusSo, bonusCount);
                    if (worldHit.y < -24f)
                    {
                        _toastChannel?.Raise($"Found rare {bonusSo.displayName} ({worldHit.y:F0}m)!");
                    }
                }
            }

            return true;
        }
    }
}
