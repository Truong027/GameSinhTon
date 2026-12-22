using System.Collections.Generic;
using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Gameplay
{
    /// <summary>
    /// Pooled, deterministic procedural structure scattering across the 8km x 8km world.
    /// Spawns max 1 structure per frame outside the immediate spawn clearing, synced with FloatingOriginManager.
    /// </summary>
    public sealed class ChunkStructureStreamer : MonoBehaviour
    {
        [Header("Biome Structure Prefabs (0=Watchtower,1=HunterCamp,2=Shipwreck,3=TempleRuins,4=MineOutpost,5=DarkAltar,6=SacredShrine)")]
        [SerializeField] private GameObject[] _structurePrefabs;
        [SerializeField] private int _radiusChunks = 5;

        private WorldChunkManager _chunkManager;
        private FloatingOriginManager _floatingOrigin;
        private Transform _structRoot;
        private Transform _playerTransform;

        private Stack<GameObject>[] _pools;
        private readonly Dictionary<Vector2Int, GameObject> _activeByChunk = new Dictionary<Vector2Int, GameObject>(64);
        private readonly Dictionary<Vector2Int, int> _activePrefabIdx = new Dictionary<Vector2Int, int>(64);
        private readonly HashSet<Vector2Int> _evaluatedChunks = new HashSet<Vector2Int>();
        private readonly Queue<Vector2Int> _pendingQueue = new Queue<Vector2Int>(64);
        private readonly List<Vector2Int> _removeScratch = new List<Vector2Int>(32);

        private int _worldSeed = WorldTerrainConfig.CanonicalSeed;
        private Vector2Int _lastCenterChunkXZ = new Vector2Int(int.MinValue, int.MinValue);

        public int ActiveStructureCount => _activeByChunk.Count;

        public void Configure(GameObject[] structurePrefabs)
        {
            _structurePrefabs = structurePrefabs;
        }

        private void Awake()
        {
            _chunkManager = FindAnyObjectByType<WorldChunkManager>();
            _floatingOrigin = FindAnyObjectByType<FloatingOriginManager>();
            PlayerSurvivalController p = FindAnyObjectByType<PlayerSurvivalController>();
            if (p != null) _playerTransform = p.transform;

            var go = new GameObject("EmberIsle_ProceduralStructures");
            _structRoot = go.transform;
            _structRoot.position = _floatingOrigin != null ? -_floatingOrigin.WorldOriginOffset : Vector3.zero;
            _floatingOrigin?.RegisterManagedRoots(null, null);

            if (_structurePrefabs != null && _structurePrefabs.Length > 0)
            {
                _pools = new Stack<GameObject>[_structurePrefabs.Length];
                for (int i = 0; i < _structurePrefabs.Length; i++)
                {
                    _pools[i] = new Stack<GameObject>(8);
                }
            }

            if (_chunkManager != null)
            {
                _worldSeed = _chunkManager.WorldSeed;
                _chunkManager.OnWorldSeedChanged += HandleSeedChanged;
            }
            if (_floatingOrigin != null)
            {
                _floatingOrigin.OnOriginShifted += HandleOriginShifted;
            }
        }

        private void OnDestroy()
        {
            if (_chunkManager != null) _chunkManager.OnWorldSeedChanged -= HandleSeedChanged;
            if (_floatingOrigin != null) _floatingOrigin.OnOriginShifted -= HandleOriginShifted;
        }

        private void HandleOriginShifted(Vector3 localDelta)
        {
            if (_structRoot != null)
            {
                _structRoot.position = _floatingOrigin != null ? -_floatingOrigin.WorldOriginOffset : Vector3.zero;
            }
        }

        private void HandleSeedChanged(int newSeed)
        {
            ResetForSeed(newSeed);
        }

        public void ResetForSeed(int newSeed)
        {
            _worldSeed = newSeed != 0 ? newSeed : WorldTerrainConfig.CanonicalSeed;
            foreach (var kv in _activeByChunk)
            {
                Recycle(kv.Key, kv.Value);
            }
            _activeByChunk.Clear();
            _activePrefabIdx.Clear();
            _evaluatedChunks.Clear();
            _pendingQueue.Clear();
            _lastCenterChunkXZ = new Vector2Int(int.MinValue, int.MinValue);
            if (_structRoot != null)
            {
                _structRoot.position = _floatingOrigin != null ? -_floatingOrigin.WorldOriginOffset : Vector3.zero;
            }
        }

        private void Update()
        {
            if (_playerTransform == null || _pools == null || _pools.Length == 0) return;

            Vector3 wPos = _floatingOrigin != null ? _floatingOrigin.ToWorldPosition(_playerTransform.position) : _playerTransform.position;
            Vector2Int cXZ = new Vector2Int(
                Mathf.FloorToInt(wPos.x / WorldTerrainConfig.ChunkSizeXZ),
                Mathf.FloorToInt(wPos.z / WorldTerrainConfig.ChunkSizeXZ));

            if (cXZ != _lastCenterChunkXZ)
            {
                _lastCenterChunkXZ = cXZ;
                RefreshTargets(cXZ);
            }

            if (_pendingQueue.Count > 0)
            {
                Vector2Int next = _pendingQueue.Dequeue();
                TrySpawnStructureInChunk(next);
            }
        }

        private void RefreshTargets(Vector2Int centerXZ)
        {
            _removeScratch.Clear();
            foreach (var kv in _activeByChunk)
            {
                if (Mathf.Abs(kv.Key.x - centerXZ.x) > _radiusChunks + 2 ||
                    Mathf.Abs(kv.Key.y - centerXZ.y) > _radiusChunks + 2)
                {
                    _removeScratch.Add(kv.Key);
                }
            }
            for (int i = 0; i < _removeScratch.Count; i++)
            {
                Vector2Int k = _removeScratch[i];
                Recycle(k, _activeByChunk[k]);
                _activeByChunk.Remove(k);
                _activePrefabIdx.Remove(k);
                _evaluatedChunks.Remove(k);
            }

            bool freeMode = WorldTerrainConfig.IsFreeProcedural(_worldSeed);
            for (int dz = -_radiusChunks; dz <= _radiusChunks; dz++)
            {
                for (int dx = -_radiusChunks; dx <= _radiusChunks; dx++)
                {
                    var key = new Vector2Int(centerXZ.x + dx, centerXZ.y + dz);
                    if (_evaluatedChunks.Contains(key)) continue;
                    if (!freeMode)
                    {
                        float cx = key.x * 32f + 16f;
                        float cz = key.y * 32f + 16f;
                        if (cx * cx + cz * cz < 190f * 190f)
                        {
                            _evaluatedChunks.Add(key);
                            continue;
                        }
                    }
                    _evaluatedChunks.Add(key);
                    _pendingQueue.Enqueue(key);
                }
            }
        }

        private void TrySpawnStructureInChunk(Vector2Int cCoord)
        {
            if (_activeByChunk.ContainsKey(cCoord)) return;

            float wx = cCoord.x * WorldTerrainConfig.ChunkSizeXZ + 16f;
            float wz = cCoord.y * WorldTerrainConfig.ChunkSizeXZ + 16f;
            BiomeSample s = BiomeFieldSampler.Sample(wx, wz, _worldSeed);
            if (s.biome == OpenWorldBiome.Ocean || s.elevation < 0.6f) return;

            float roll = WorldDensitySampler.Hash01(cCoord.x * 13, 7, cCoord.y * 29, _worldSeed + 6421);
            float chance = s.biome == OpenWorldBiome.AncientTemple ? 0.28f
                         : (s.biome == OpenWorldBiome.SacredHeavenLand || s.biome == OpenWorldBiome.DarkCursedLand ? 0.18f : 0.08f);
            if (roll > chance) return;

            // Keep spawn camp clear
            if (WorldTerrainConfig.IsFreeProcedural(_worldSeed))
            {
                Vector3 sp = WorldDensitySampler.FindSafeProceduralSpawnPoint(_worldSeed);
                float dx = wx - sp.x, dz = wz - sp.z;
                if (dx * dx + dz * dz < 28f * 28f) return;
            }

            float hx = WorldDensitySampler.SampleSurfaceHeight(wx + 4f, wz, _worldSeed)
                     - WorldDensitySampler.SampleSurfaceHeight(wx - 4f, wz, _worldSeed);
            float hz = WorldDensitySampler.SampleSurfaceHeight(wx, wz + 4f, _worldSeed)
                     - WorldDensitySampler.SampleSurfaceHeight(wx, wz - 4f, _worldSeed);
            if (Mathf.Abs(hx) > 2.4f || Mathf.Abs(hz) > 2.4f) return;

            int prefabIdx = ChoosePrefabIndex(s.biome);
            if (prefabIdx < 0 || prefabIdx >= _structurePrefabs.Length || _structurePrefabs[prefabIdx] == null) return;

            GameObject go = _pools[prefabIdx].Count > 0
                ? _pools[prefabIdx].Pop()
                : Instantiate(_structurePrefabs[prefabIdx], _structRoot);

            float yaw = WorldDensitySampler.Hash01(cCoord.y, 19, cCoord.x, _worldSeed + 8011) * 360f;
            go.transform.SetParent(_structRoot, false);
            go.transform.localPosition = new Vector3(wx, s.elevation - 0.15f, wz);
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.SetActive(true);
            StorageChestStation[] chests = go.GetComponentsInChildren<StorageChestStation>(true);
            for (int i = 0; i < chests.Length; i++)
            {
                if (chests[i] != null) chests[i].SeedWildernessLoot(_worldSeed, cCoord);
            }
            _activeByChunk[cCoord] = go;
            _activePrefabIdx[cCoord] = prefabIdx;
        }

        private static int ChoosePrefabIndex(OpenWorldBiome biome)
        {
            switch (biome)
            {
                case OpenWorldBiome.DenseForest: return 0; // Watchtower
                case OpenWorldBiome.BeachMeadow:
                case OpenWorldBiome.Desert: return 1;      // HunterCamp
                case OpenWorldBiome.TropicalCoast: return 2; // Shipwreck
                case OpenWorldBiome.AncientTemple: return 3; // TempleRuins
                case OpenWorldBiome.HighlandPeaks: return 4; // MineOutpost
                case OpenWorldBiome.DarkCursedLand: return 5; // DarkAltar
                case OpenWorldBiome.SacredHeavenLand: return 6; // SacredShrine
                default: return 1;
            }
        }

        private void Recycle(Vector2Int key, GameObject go)
        {
            if (go == null) return;
            go.SetActive(false);
            if (_activePrefabIdx.TryGetValue(key, out int idx) && idx >= 0 && idx < _pools.Length)
            {
                _pools[idx].Push(go);
            }
        }
    }
}
