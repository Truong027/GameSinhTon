using System.Collections.Generic;
using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Gameplay
{
    /// <summary>
    /// Allows Minecraft-style geological strata 3D voxel excavation of Marching Cubes terrain:
    /// - Shovels carve soft surface overburden (Soil/Sand/SwampMud/Gravel, 3.5-6.5m by Biome) rapidly into stepped tunnels.
    /// - Hard rock strata (Stone/Granite/Basalt) bounce Shovels with sparks and require tiered Pickaxes to breach into caves.
    /// Includes a zero-GC floor-safe stepping guard so digging underfoot never causes fall-through.
    /// </summary>
    public sealed class VoxelExcavationController : MonoBehaviour
    {
        [SerializeField] private ItemDataSO[] _allItems;
        [SerializeField] private StringEventChannelSO _toastChannel;

        private readonly Dictionary<string, ItemDataSO> _itemLookup = new Dictionary<string, ItemDataSO>(384);
        private readonly RaycastHit[] _floorHits = new RaycastHit[8];
        private WorldChunkManager _chunkManager;
        private ImpactVfxManager _vfx;
        private ISfxService _sfx;
        private int _editOrdinal;

        public VoxelStratumKind LastHitStratum { get; private set; }
        public bool LastDigBlockedByRock { get; private set; }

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

        private static int ResolveToolTier(ItemDataSO item)
        {
            if (item == null || string.IsNullOrEmpty(item.itemId)) return 0;
            string id = item.itemId;
            if (id.StartsWith("Obsidian") || id.StartsWith("Crystal")) return 4;
            if (id.StartsWith("Steel") || id.StartsWith("Silver") || id.StartsWith("Gold")) return 3;
            if (id.StartsWith("Iron")) return 2;
            if (id.StartsWith("Copper") || id.StartsWith("Bronze")) return 1;
            return 0;
        }

        public bool TryExcavateTerrain(RaycastHit hit, ItemDataSO heldItem, PlayerSurvivalController player, out bool hitBedrock)
        {
            hitBedrock = false;
            LastDigBlockedByRock = false;
            if (heldItem == null || string.IsNullOrEmpty(heldItem.itemId) || hit.collider == null) return false;

            string id = heldItem.itemId;
            bool isShovel = heldItem.toolSpecialty == ToolSpecialtyKind.Shovel || id.EndsWith("Shovel");
            bool isPickaxe = heldItem.toolSpecialty == ToolSpecialtyKind.Pickaxe || id.EndsWith("Pickaxe");
            if (!isShovel && !isPickaxe) return false;

            if (hit.collider.GetComponent<TerrainChunkMarker>() == null) return false;
            if (_chunkManager == null) _chunkManager = FindAnyObjectByType<WorldChunkManager>();
            if (_chunkManager == null) return false;

            int toolTier = ResolveToolTier(heldItem);
            Vector3 carveCenter = hit.point - hit.normal * 0.55f;
            Vector3 worldHit = _chunkManager.ToWorldPosition(carveCenter);

            VoxelStratumKind stratum = VoxelStrataClassifier.Classify(
                worldHit,
                _chunkManager.WorldSeed,
                out _,
                out _,
                out int minPickaxeTier);
            LastHitStratum = stratum;
            bool isSoft = VoxelStrataClassifier.IsSoftOverburden(stratum);

            if (stratum == VoxelStratumKind.Bedrock)
            {
                hitBedrock = true;
                _vfx?.PlayImpact(ImpactVfxKind.StoneSparks, hit.point, hit.normal);
                _sfx?.PlaySfx(SfxKind.RockHit, hit.point, 0.85f);
                _toastChannel?.Raise("Unbreakable Bedrock (-128m)!");
                return false;
            }

            // Shovels bounce off hard rock layers
            if (isShovel && !isSoft)
            {
                LastDigBlockedByRock = true;
                _vfx?.PlayImpact(ImpactVfxKind.StoneSparks, hit.point, hit.normal);
                _sfx?.PlaySfx(SfxKind.RockHit, hit.point, 0.82f);
                _toastChannel?.Raise("Hard rock layer — switch to a Pickaxe!");
                return false;
            }

            // Pickaxe tier check on deep Granite/Basalt strata
            if (isPickaxe && !isSoft && toolTier < minPickaxeTier)
            {
                LastDigBlockedByRock = true;
                _vfx?.PlayImpact(ImpactVfxKind.StoneSparks, hit.point, hit.normal);
                _sfx?.PlaySfx(SfxKind.RockHit, hit.point, 0.85f);
                _toastChannel?.Raise($"Requires stronger Pickaxe (Tier {minPickaxeTier}+) for {stratum}!");
                return false;
            }

            float radius;
            float strength;
            if (isShovel)
            {
                float digMult = Mathf.Max(0.8f, heldItem.soilDigMultiplier);
                radius = 1.62f + Mathf.Min(toolTier, 4) * 0.16f;
                strength = (3.4f + toolTier * 0.72f) * Mathf.Clamp(digMult * 0.72f, 0.9f, 1.85f);
            }
            else if (isSoft)
            {
                // Pickaxe scoops soft overburden more slowly than a Shovel
                radius = 1.25f + toolTier * 0.10f;
                strength = 2.4f + toolTier * 0.45f;
            }
            else
            {
                radius = 1.65f + toolTier * 0.20f;
                strength = 3.4f + toolTier * 0.85f;
            }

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

            // Feedback tailored to stratum material
            if (isSoft)
            {
                _vfx?.PlayImpact(ImpactVfxKind.TreeFallDust, hit.point, hit.normal);
                _sfx?.PlaySfx(stratum == VoxelStratumKind.Sand ? SfxKind.FootstepSand : SfxKind.FootstepDirt, hit.point, 0.88f);
            }
            else
            {
                _vfx?.PlayImpact(ImpactVfxKind.StoneSparks, hit.point, hit.normal);
                _sfx?.PlaySfx(SfxKind.RockHit, hit.point, 0.78f);
            }

            // Floor-safe stepping guard: keep player seated cleanly above newly carved floor underfoot
            if (player != null)
            {
                Vector3 pPos = player.transform.position;
                float dx = pPos.x - carveCenter.x;
                float dz = pPos.z - carveCenter.z;
                if (dx * dx + dz * dz < (radius + 0.75f) * (radius + 0.75f))
                {
                    int hitCount = Physics.RaycastNonAlloc(new Ray(pPos + Vector3.up * 0.9f, Vector3.down), _floorHits, 4.5f, ~0, QueryTriggerInteraction.Ignore);
                    float bestFloorY = float.NegativeInfinity;
                    for (int h = 0; h < hitCount; h++)
                    {
                        if (_floorHits[h].collider == null || _floorHits[h].collider.GetComponent<TerrainChunkMarker>() == null) continue;
                        if (_floorHits[h].point.y > bestFloorY) bestFloorY = _floorHits[h].point.y;
                    }
                    if (bestFloorY > float.NegativeInfinity && pPos.y < bestFloorY + 0.05f)
                    {
                        player.transform.position = new Vector3(pPos.x, bestFloorY + 0.08f, pPos.z);
                    }
                }
            }

            _editOrdinal++;
            string primaryId;
            string bonusId;
            int bonusCount;
            if (isSoft)
            {
                VoxelStrataClassifier.ResolveOverburdenDrop(
                    stratum,
                    worldHit,
                    _chunkManager.WorldSeed,
                    _editOrdinal,
                    out primaryId,
                    out bonusId,
                    out bonusCount);
            }
            else
            {
                OreStratificationTable.ResolveExcavationDrop(
                    worldHit,
                    _chunkManager.WorldSeed,
                    _editOrdinal,
                    toolTier,
                    out primaryId,
                    out bonusId,
                    out bonusCount);
            }

            if (player != null && player.Inventory != null)
            {
                if (!string.IsNullOrEmpty(primaryId) && _itemLookup.TryGetValue(primaryId, out ItemDataSO primarySo))
                {
                    player.Inventory.AddItem(primarySo, 1);
                }
                if (!string.IsNullOrEmpty(bonusId) && bonusCount > 0 && _itemLookup.TryGetValue(bonusId, out ItemDataSO bonusSo))
                {
                    player.Inventory.AddItem(bonusSo, bonusCount);
                    if (!isSoft && worldHit.y < -24f)
                    {
                        _toastChannel?.Raise($"Found rare {bonusSo.displayName} ({worldHit.y:F0}m)!");
                    }
                }
            }

            return true;
        }
    }
}
