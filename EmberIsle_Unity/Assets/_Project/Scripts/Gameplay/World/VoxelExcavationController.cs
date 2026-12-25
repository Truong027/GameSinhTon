using System.Collections.Generic;
using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Gameplay
{
    /// <summary>
    /// Allows Minecraft-style geological strata 3D voxel excavation of Marching Cubes terrain:
    /// - Shovels carve soft surface overburden (Soil/Sand/SwampMud/Gravel, 3.5-6.5m by Biome) rapidly into stepped tunnels.
    /// - Hard rock strata (Stone/Granite/Basalt/DeepRock) bounce Shovels with sparks and require tiered Pickaxes to breach into caves.
    /// - v35a: Zero-GC multi-hit cell durability ring buffer (8 slots), hardness-scaled camera impulse,
    ///   material-aware 44.1 kHz audio cues, and diegetic WorldBadge progress snapshot.
    /// Includes a zero-GC floor-safe stepping guard so digging underfoot never causes fall-through.
    /// </summary>
    public sealed class VoxelExcavationController : MonoBehaviour
    {
        private struct DigCellProgress
        {
            public bool active;
            public Vector3Int cell;
            public float damage;
            public float hardness;
            public float lastHitTime;
            public VoxelStratumKind stratum;
        }

        [SerializeField] private ItemDataSO[] _allItems;
        [SerializeField] private StringEventChannelSO _toastChannel;

        private static readonly string[] StratumTitles =
        {
            "SOIL", "SAND", "SWAMP MUD", "GRAVEL", "STONE", "GRANITE", "BASALT", "BEDROCK", "DEEP ROCK"
        };

        private readonly Dictionary<string, ItemDataSO> _itemLookup = new Dictionary<string, ItemDataSO>(384);
        private readonly RaycastHit[] _floorHits = new RaycastHit[8];
        private readonly DigCellProgress[] _cellRing = new DigCellProgress[8];
        private int _ringWriteIdx;
        private WorldChunkManager _chunkManager;
        private ImpactVfxManager _vfx;
        private ISfxService _sfx;
        private int _editOrdinal;

        // Zero-GC cache for steady aiming WorldBadge queries
        private bool _hasCachedBadge;
        private Vector3Int _cachedBadgeCell;
        private VoxelStratumKind _cachedBadgeStratum;
        private int _cachedBadgeToolTier;
        private bool _cachedBadgeIsShovel;
        private int _cachedBadgeProgressStep;
        private int _cachedBadgeDepthY;
        private WorldBadgeSnapshot _cachedBadgeSnapshot;

        public VoxelStratumKind LastHitStratum { get; private set; }
        public bool LastDigBlockedByRock { get; private set; }
        public bool LastHitDealtPartialDamage { get; private set; }
        public float CurrentCellProgress01 { get; private set; }
        public float LastImpactImpulse { get; private set; } = 0.18f;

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

        private static Vector3Int WorldToDigCell(Vector3 worldPos)
        {
            const float inv = 1f / WorldTerrainConfig.VoxelStep;
            return new Vector3Int(
                Mathf.FloorToInt(worldPos.x * inv),
                Mathf.FloorToInt(worldPos.y * inv),
                Mathf.FloorToInt(worldPos.z * inv));
        }

        private int FindCellSlot(Vector3Int cell)
        {
            float now = Time.unscaledTime;
            for (int i = 0; i < _cellRing.Length; i++)
            {
                if (_cellRing[i].active && _cellRing[i].cell == cell && (now - _cellRing[i].lastHitTime) < 12f)
                {
                    return i;
                }
            }
            return -1;
        }

        private float ComputeHitDamage(bool isShovel, bool isSoft, int toolTier, ItemDataSO heldItem)
        {
            if (isShovel && isSoft)
            {
                float mult = Mathf.Max(0.8f, heldItem.soilDigMultiplier);
                // Wood ~0.8 (2 hits on Soil), Flint ~1.05 (2 hits), Copper ~1.35 (2 hits), Iron ~1.65 (1 hit), Steel ~2.0+ (1 hit)
                return (0.78f + toolTier * 0.36f) * Mathf.Clamp(mult * 0.52f, 0.9f, 1.6f);
            }
            if (!isShovel && isSoft)
            {
                // Pickaxe scoops overburden noticeably slower than a matching Shovel
                return 0.65f + toolTier * 0.25f;
            }
            // Pickaxe vs hard rock strata:
            // StonePick (0): 1.65 (Stone=3 hits), Copper (1): 2.5 (Stone=2 hits, Granite=3 hits),
            // Iron (2): 3.4 (Stone=2 hits, Granite=2 hits, Basalt/DeepRock=3 hits),
            // Steel (3): 4.6 (Stone=1 hit, Granite=2 hits, Basalt/DeepRock=3 hits),
            // Obsidian/Crystal (4): 6.2 (Granite=2 hits, Basalt/DeepRock=2 hits)
            return 1.65f + toolTier * 0.85f + (toolTier >= 3 ? 0.40f : 0f) + (toolTier >= 4 ? 0.75f : 0f);
        }

        public bool TryGetExcavationWorldBadge(RaycastHit hit, ItemDataSO heldItem, out WorldBadgeSnapshot badge)
        {
            badge = default;
            if (heldItem == null || hit.collider == null || string.IsNullOrEmpty(heldItem.itemId)) return false;
            string id = heldItem.itemId;
            bool isShovel = heldItem.toolSpecialty == ToolSpecialtyKind.Shovel || id.EndsWith("Shovel");
            bool isPickaxe = heldItem.toolSpecialty == ToolSpecialtyKind.Pickaxe || id.EndsWith("Pickaxe");
            if (!isShovel && !isPickaxe) return false;
            if (hit.collider.GetComponent<TerrainChunkMarker>() == null) return false;

            if (_chunkManager == null) _chunkManager = FindAnyObjectByType<WorldChunkManager>();
            if (_chunkManager == null) return false;

            Vector3 carveCenter = hit.point - hit.normal * 0.55f;
            Vector3 worldHit = _chunkManager.ToWorldPosition(carveCenter);
            VoxelStratumKind stratum = VoxelStrataClassifier.Classify(worldHit, _chunkManager.WorldSeed, out _, out _, out int minPickTier);
            bool isSoft = VoxelStrataClassifier.IsSoftOverburden(stratum);
            float hardness = VoxelStrataClassifier.GetStratumHardness(stratum);
            int toolTier = ResolveToolTier(heldItem);

            float progress = 0f;
            Vector3Int digCell = WorldToDigCell(worldHit);
            int slot = FindCellSlot(digCell);
            if (slot >= 0 && hardness > 0.01f && hardness < 1000f)
            {
                progress = Mathf.Clamp01(_cellRing[slot].damage / hardness);
            }

            int progStep = Mathf.RoundToInt(progress * 20f);
            int depthIntY = Mathf.RoundToInt(worldHit.y);
            if (_hasCachedBadge &&
                _cachedBadgeCell == digCell &&
                _cachedBadgeStratum == stratum &&
                _cachedBadgeToolTier == toolTier &&
                _cachedBadgeIsShovel == isShovel &&
                _cachedBadgeProgressStep == progStep &&
                _cachedBadgeDepthY == depthIntY)
            {
                _cachedBadgeSnapshot.worldPosition = hit.point + hit.normal * 0.28f;
                badge = _cachedBadgeSnapshot;
                return true;
            }

            string subtitle;
            Color accent;
            if (stratum == VoxelStratumKind.Bedrock)
            {
                subtitle = "Unbreakable Bedrock (-128m)";
                accent = new Color(0.75f, 0.25f, 0.25f, 1f);
            }
            else if (isShovel && !isSoft)
            {
                subtitle = "Switch to Pickaxe";
                accent = new Color(0.95f, 0.45f, 0.22f, 1f);
            }
            else if (isPickaxe && !isSoft && toolTier < minPickTier)
            {
                subtitle = $"Needs Tier {minPickTier}+ Pickaxe";
                accent = new Color(0.95f, 0.35f, 0.24f, 1f);
            }
            else
            {
                subtitle = $"Hardness {hardness:F1}  •  {depthIntY}m";
                accent = isSoft ? new Color(0.76f, 0.62f, 0.36f, 1f) : new Color(0.42f, 0.78f, 0.96f, 1f);
            }

            int titleIdx = Mathf.Clamp((int)stratum, 0, StratumTitles.Length - 1);
            badge = new WorldBadgeSnapshot
            {
                visible = true,
                worldPosition = hit.point + hit.normal * 0.28f,
                title = StratumTitles[titleIdx],
                subtitle = subtitle,
                progress = progress,
                showProgress = progress > 0.01f && stratum != VoxelStratumKind.Bedrock,
                accentColor = accent
            };
            _hasCachedBadge = true;
            _cachedBadgeCell = digCell;
            _cachedBadgeStratum = stratum;
            _cachedBadgeToolTier = toolTier;
            _cachedBadgeIsShovel = isShovel;
            _cachedBadgeProgressStep = progStep;
            _cachedBadgeDepthY = depthIntY;
            _cachedBadgeSnapshot = badge;
            return true;
        }

        public bool TryExcavateTerrain(RaycastHit hit, ItemDataSO heldItem, PlayerSurvivalController player, out bool hitBedrock)
        {
            hitBedrock = false;
            LastDigBlockedByRock = false;
            LastHitDealtPartialDamage = false;
            CurrentCellProgress01 = 0f;
            LastImpactImpulse = 0.14f;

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
            float hardness = VoxelStrataClassifier.GetStratumHardness(stratum);
            LastImpactImpulse = Mathf.Clamp(0.09f + hardness * 0.022f, 0.11f, 0.34f);

            if (stratum == VoxelStratumKind.Bedrock)
            {
                hitBedrock = true;
                _vfx?.PlayImpact(ImpactVfxKind.StoneSparks, hit.point, hit.normal);
                _sfx?.PlaySfx(SfxKind.PickaxeHitStone, hit.point, 0.85f);
                _toastChannel?.Raise("Unbreakable Bedrock (-128m)!");
                return false;
            }

            // Shovels bounce off hard rock layers
            if (isShovel && !isSoft)
            {
                LastDigBlockedByRock = true;
                _vfx?.PlayImpact(ImpactVfxKind.StoneSparks, hit.point, hit.normal);
                _sfx?.PlaySfx(SfxKind.PickaxeHitStone, hit.point, 0.82f);
                _toastChannel?.Raise("Hard rock layer — switch to a Pickaxe!");
                return false;
            }

            // Pickaxe tier check on deep Granite/Basalt/DeepRock strata
            if (isPickaxe && !isSoft && toolTier < minPickaxeTier)
            {
                LastDigBlockedByRock = true;
                _vfx?.PlayImpact(ImpactVfxKind.StoneSparks, hit.point, hit.normal);
                _sfx?.PlaySfx(SfxKind.PickaxeHitStone, hit.point, 0.85f);
                _toastChannel?.Raise($"Requires stronger Pickaxe (Tier {minPickaxeTier}+) for {stratum}!");
                return false;
            }

            // v35a Multi-hit cell durability progression (zero GC ring buffer)
            Vector3Int cell = WorldToDigCell(worldHit);
            int slotIdx = FindCellSlot(cell);
            float hitDamage = ComputeHitDamage(isShovel, isSoft, toolTier, heldItem);
            if (slotIdx < 0)
            {
                slotIdx = _ringWriteIdx;
                _ringWriteIdx = (_ringWriteIdx + 1) % _cellRing.Length;
                _cellRing[slotIdx] = new DigCellProgress
                {
                    active = true,
                    cell = cell,
                    damage = 0f,
                    hardness = hardness,
                    lastHitTime = Time.unscaledTime,
                    stratum = stratum
                };
            }

            _cellRing[slotIdx].damage += hitDamage;
            _cellRing[slotIdx].hardness = hardness;
            _cellRing[slotIdx].lastHitTime = Time.unscaledTime;
            _cellRing[slotIdx].stratum = stratum;
            float progress = Mathf.Clamp01(_cellRing[slotIdx].damage / Mathf.Max(0.1f, hardness));
            CurrentCellProgress01 = progress;

            UndergroundOreKind veinKind = UndergroundOreKind.Coal;
            bool nearOreVein = !isSoft && OreStratificationTable.SampleOreVeinAt(worldHit, _chunkManager.WorldSeed, out veinKind, out _);
            if (_cellRing[slotIdx].damage < hardness)
            {
                LastHitDealtPartialDamage = true;
                if (isSoft)
                {
                    _vfx?.PlayImpact(ImpactVfxKind.TreeFallDust, hit.point, hit.normal);
                    _sfx?.PlaySfx(stratum == VoxelStratumKind.Sand ? SfxKind.ShovelDigSand : SfxKind.ShovelDigSoil, hit.point, 0.80f);
                }
                else
                {
                    _vfx?.PlayImpact(ImpactVfxKind.StoneSparks, hit.point, hit.normal);
                    if (nearOreVein)
                    {
                        _sfx?.PlaySfx(OreStratificationTable.IsMetallicOreKind(veinKind) ? SfxKind.PickaxeHitMetalOre : SfxKind.PickaxeBreakCrystal, hit.point, 0.82f);
                    }
                    else
                    {
                        _sfx?.PlaySfx(SfxKind.PickaxeHitStone, hit.point, 0.82f);
                    }
                }
                return true;
            }

            // Cell shattered -> reset ring slot and carve synchronously (collider updated in-frame)
            _cellRing[slotIdx].active = false;
            CurrentCellProgress01 = 1f;
            LastImpactImpulse = Mathf.Clamp(LastImpactImpulse * 1.25f, 0.16f, 0.40f);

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
                    _sfx?.PlaySfx(SfxKind.PickaxeHitStone, hit.point, 0.85f);
                    _toastChannel?.Raise("Unbreakable Bedrock (-128m)!");
                }
                return false;
            }

            // Break feedback tailored to stratum material
            if (isSoft)
            {
                _vfx?.PlayImpact(ImpactVfxKind.TreeFallDust, hit.point, hit.normal);
                _sfx?.PlaySfx(stratum == VoxelStratumKind.Sand ? SfxKind.ShovelDigSand : SfxKind.ShovelDigSoil, hit.point, 0.92f);
            }
            else if (nearOreVein && OreStratificationTable.IsCrystalOreKind(veinKind))
            {
                _vfx?.PlayImpact(ImpactVfxKind.StoneSparks, hit.point, hit.normal);
                _sfx?.PlaySfx(SfxKind.PickaxeBreakCrystal, hit.point, 0.92f);
            }
            else
            {
                _vfx?.PlayImpact(ImpactVfxKind.StoneSparks, hit.point, hit.normal);
                _sfx?.PlaySfx(nearOreVein ? SfxKind.PickaxeHitMetalOre : SfxKind.RockShatter, hit.point, 0.90f);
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
