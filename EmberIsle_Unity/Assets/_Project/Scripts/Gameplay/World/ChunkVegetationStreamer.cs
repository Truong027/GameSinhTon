using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering;
using EmberIsle.Core;

namespace EmberIsle.Gameplay
{
    /// <summary>
    /// Deterministic, zero-GC open-world vegetation streamer for chunks outside the starter island (r &gt; 170m):
    /// 1) Pooled interactive ResourceNodes weighted by the 7-biome BiomeFieldSampler (harvested hashes persisted).
    /// 2) Dense wind-swaying GPU-instanced decorative tufts (Grass, Fern, DryGrass) via Graphics.RenderMeshInstanced.
    /// </summary>
    public sealed class ChunkVegetationStreamer : MonoBehaviour
    {
        private const int MaxBatchInstances = 1023;
        private const int FoliageLayerCount = 3;
        private const float MinScatterRadius = 170f;
        private const float MinFoliageRadius = 165f;

        private static readonly ProfilerMarker InstancedDrawMarker = new ProfilerMarker("EmberIsle.GpuFoliageInstanced");

        [Header("Streamed Resource Nodes (Matched by Index)")]
        [SerializeField] private GameObject[] _nodePrefabs;
        [SerializeField] private int _nodeRadiusChunks = 3;

        [Header("GPU-Instanced Foliage Layers (0=Grass, 1=Fern, 2=DryGrass)")]
        [SerializeField] private Mesh[] _foliageMeshes = new Mesh[FoliageLayerCount];
        [SerializeField] private Material[] _foliageMaterials = new Material[FoliageLayerCount];
        [SerializeField] private int _foliageRadiusChunks = 3;

        private sealed class NodeChunkBucket
        {
            public Vector2Int coord;
            public readonly List<ResourceNode> nodes = new List<ResourceNode>(16);
        }

        private sealed class FoliageChunkBucket
        {
            public Vector2Int coord;
            public readonly List<Matrix4x4>[] layerMatrices =
            {
                new List<Matrix4x4>(48),
                new List<Matrix4x4>(32),
                new List<Matrix4x4>(32)
            };
        }

        private WorldChunkManager _chunkManager;
        private FloatingOriginManager _floatingOrigin;
        private Transform _vegRoot;

        private Stack<ResourceNode>[] _nodePools;
        private readonly Dictionary<Vector2Int, NodeChunkBucket> _activeNodeChunks = new Dictionary<Vector2Int, NodeChunkBucket>(128);
        private readonly Stack<NodeChunkBucket> _nodeBucketPool = new Stack<NodeChunkBucket>(64);
        private readonly List<NodeChunkBucket> _activeNodeChunkList = new List<NodeChunkBucket>(128);
        private readonly List<Vector2Int> _removeChunkScratch = new List<Vector2Int>(32);

        private readonly Dictionary<Vector2Int, FoliageChunkBucket> _activeFoliageChunks = new Dictionary<Vector2Int, FoliageChunkBucket>(128);
        private readonly Stack<FoliageChunkBucket> _foliageBucketPool = new Stack<FoliageChunkBucket>(64);
        private readonly List<FoliageChunkBucket> _activeFoliageChunkList = new List<FoliageChunkBucket>(128);

        private readonly HashSet<long> _harvestedHashes = new HashSet<long>();
        private readonly Matrix4x4[] _batchMatrices = new Matrix4x4[MaxBatchInstances];
        private RenderParams[] _renderParams = new RenderParams[FoliageLayerCount];
        private bool _paramsReady;

        private int _worldSeed = WorldTerrainConfig.CanonicalSeed;
        private float _foliageDensityScale = 1.0f;
        private Vector2Int _lastCenterChunkXZ = new Vector2Int(int.MinValue, int.MinValue);
        private Transform _playerTransform;

        public int ActiveNodeChunks => _activeNodeChunkList.Count;
        public int ActiveStreamedNodes { get; private set; }
        public int ActiveGpuInstanceCount { get; private set; }
        public int HarvestedHashCount => _harvestedHashes.Count;
        public float FoliageDensityScale => _foliageDensityScale;

        public void ApplyFoliageDensity(float density01, int nodeRadius)
        {
            float clamped = Mathf.Clamp(density01, 0.25f, 1.0f);
            int clampedNodeRad = Mathf.Clamp(nodeRadius, 2, 5);
            if (Mathf.Abs(clamped - _foliageDensityScale) < 0.01f && clampedNodeRad == _nodeRadiusChunks) return;
            _foliageDensityScale = clamped;
            _nodeRadiusChunks = clampedNodeRad;
            _foliageRadiusChunks = clamped >= 0.70f ? 3 : 2;
            ResetForSeed(_worldSeed, null);
        }

        public void Configure(GameObject[] nodePrefabs, Mesh[] foliageMeshes, Material[] foliageMaterials)
        {
            _nodePrefabs = nodePrefabs;
            _foliageMeshes = foliageMeshes;
            _foliageMaterials = foliageMaterials;
        }

        private void Awake()
        {
            _chunkManager = FindAnyObjectByType<WorldChunkManager>();
            _floatingOrigin = FindAnyObjectByType<FloatingOriginManager>();
            PlayerSurvivalController p = FindAnyObjectByType<PlayerSurvivalController>();
            if (p != null) _playerTransform = p.transform;

            var rootGo = new GameObject("EmberIsle_StreamedVegetation");
            _vegRoot = rootGo.transform;
            _vegRoot.position = _floatingOrigin != null ? -_floatingOrigin.WorldOriginOffset : Vector3.zero;
            _floatingOrigin?.RegisterManagedRoots(null, _vegRoot);

            if (_nodePrefabs != null && _nodePrefabs.Length > 0)
            {
                _nodePools = new Stack<ResourceNode>[_nodePrefabs.Length];
                for (int i = 0; i < _nodePrefabs.Length; i++)
                {
                    _nodePools[i] = new Stack<ResourceNode>(32);
                }
            }

            InitializeRenderParams();
            if (_chunkManager != null)
            {
                _worldSeed = _chunkManager.WorldSeed;
                _chunkManager.OnWorldSeedChanged += HandleWorldSeedChanged;
            }
            if (_floatingOrigin != null)
            {
                _floatingOrigin.OnOriginShifted += HandleOriginShifted;
            }
        }

        private void Start()
        {
            if (_playerTransform != null)
            {
                EnsureVegetationReadyAround(_playerTransform.position);
            }
        }

        private void OnDestroy()
        {
            if (_chunkManager != null) _chunkManager.OnWorldSeedChanged -= HandleWorldSeedChanged;
            if (_floatingOrigin != null) _floatingOrigin.OnOriginShifted -= HandleOriginShifted;
        }

        private void InitializeRenderParams()
        {
            _paramsReady = false;
            if (_foliageMeshes == null || _foliageMaterials == null) return;
            _renderParams = new RenderParams[FoliageLayerCount];
            int readyCount = 0;
            for (int i = 0; i < FoliageLayerCount; i++)
            {
                Material mat = i < _foliageMaterials.Length ? _foliageMaterials[i] : null;
                Mesh mesh = i < _foliageMeshes.Length ? _foliageMeshes[i] : null;
                if (mat != null && mesh != null)
                {
                    mat.enableInstancing = true;
                    _renderParams[i] = new RenderParams(mat)
                    {
                        worldBounds = new Bounds(Vector3.zero, new Vector3(1600f, 1200f, 1600f)),
                        shadowCastingMode = ShadowCastingMode.Off,
                        receiveShadows = true,
                        motionVectorMode = MotionVectorGenerationMode.ForceNoMotion
                    };
                    readyCount++;
                }
            }
            _paramsReady = readyCount > 0;
        }

        private void HandleOriginShifted(Vector3 localDelta)
        {
            if (_vegRoot != null)
            {
                _vegRoot.position = _floatingOrigin != null ? -_floatingOrigin.WorldOriginOffset : Vector3.zero;
            }
        }

        private void HandleWorldSeedChanged(int newSeed)
        {
            ResetForSeed(newSeed, null);
        }

        private void Update()
        {
            if (_playerTransform == null) return;
            Vector3 wPos = _floatingOrigin != null ? _floatingOrigin.ToWorldPosition(_playerTransform.position) : _playerTransform.position;
            Vector2Int cXZ = WorldToChunkXZ(wPos);
            if (cXZ != _lastCenterChunkXZ)
            {
                _lastCenterChunkXZ = cXZ;
                RefreshChunksAround(cXZ, maxNewNodeChunks: 1, maxNewFoliageChunks: 1);
            }
            else if (_activeNodeChunkList.Count < (_nodeRadiusChunks * 2 + 1) * (_nodeRadiusChunks * 2 + 1))
            {
                RefreshChunksAround(cXZ, maxNewNodeChunks: 1, maxNewFoliageChunks: 1);
            }
        }

        private void LateUpdate()
        {
            SubmitInstancedFoliageNow();
        }

        public void SubmitInstancedFoliageNow()
        {
            if (!_paramsReady || _activeFoliageChunkList.Count == 0) return;
            using var _m = InstancedDrawMarker.Auto();

            Vector3 origin = _floatingOrigin != null ? _floatingOrigin.WorldOriginOffset : Vector3.zero;
            float ox = origin.x;
            float oy = origin.y;
            float oz = origin.z;

            for (int layer = 0; layer < FoliageLayerCount; layer++)
            {
                if (layer >= _foliageMeshes.Length || layer >= _foliageMaterials.Length) break;
                Mesh mesh = _foliageMeshes[layer];
                Material mat = _foliageMaterials[layer];
                if (mesh == null || mat == null) continue;

                int batchCount = 0;
                for (int c = 0; c < _activeFoliageChunkList.Count; c++)
                {
                    List<Matrix4x4> mats = _activeFoliageChunkList[c].layerMatrices[layer];
                    int count = mats.Count;
                    for (int i = 0; i < count; i++)
                    {
                        Matrix4x4 m = mats[i];
                        m.m03 -= ox;
                        m.m13 -= oy;
                        m.m23 -= oz;
                        _batchMatrices[batchCount++] = m;
                        if (batchCount == MaxBatchInstances)
                        {
                            Graphics.RenderMeshInstanced(_renderParams[layer], mesh, 0, _batchMatrices, batchCount);
                            batchCount = 0;
                        }
                    }
                }
                if (batchCount > 0)
                {
                    Graphics.RenderMeshInstanced(_renderParams[layer], mesh, 0, _batchMatrices, batchCount);
                }
            }
        }

        public void EnsureVegetationReadyAround(Vector3 localPos)
        {
            if (_vegRoot != null)
            {
                _vegRoot.position = _floatingOrigin != null ? -_floatingOrigin.WorldOriginOffset : Vector3.zero;
            }
            Vector3 wPos = _floatingOrigin != null ? _floatingOrigin.ToWorldPosition(localPos) : localPos;
            Vector2Int cXZ = WorldToChunkXZ(wPos);
            _lastCenterChunkXZ = cXZ;
            RefreshChunksAround(cXZ, maxNewNodeChunks: 200, maxNewFoliageChunks: 200);
        }

        public void ResetForSeed(int newSeed, List<long> harvestedHashes = null)
        {
            _worldSeed = newSeed != 0 ? newSeed : WorldTerrainConfig.CanonicalSeed;
            ClearAllActive();
            _harvestedHashes.Clear();
            if (harvestedHashes != null)
            {
                for (int i = 0; i < harvestedHashes.Count; i++)
                {
                    _harvestedHashes.Add(harvestedHashes[i]);
                }
            }
            _lastCenterChunkXZ = new Vector2Int(int.MinValue, int.MinValue);
            if (_vegRoot != null)
            {
                _vegRoot.position = _floatingOrigin != null ? -_floatingOrigin.WorldOriginOffset : Vector3.zero;
            }
            if (_playerTransform != null)
            {
                EnsureVegetationReadyAround(_playerTransform.position);
            }
        }

        public void ExportHarvestedHashes(List<long> dst)
        {
            if (dst == null) return;
            dst.Clear();
            foreach (long h in _harvestedHashes)
            {
                dst.Add(h);
            }
        }

        public void ImportHarvestedHashes(List<long> src)
        {
            _harvestedHashes.Clear();
            if (src == null) return;
            for (int i = 0; i < src.Count; i++) _harvestedHashes.Add(src[i]);
        }

        private void ClearAllActive()
        {
            for (int i = 0; i < _activeNodeChunkList.Count; i++)
            {
                RecycleNodeBucket(_activeNodeChunkList[i]);
            }
            _activeNodeChunkList.Clear();
            _activeNodeChunks.Clear();
            ActiveStreamedNodes = 0;

            for (int i = 0; i < _activeFoliageChunkList.Count; i++)
            {
                RecycleFoliageBucket(_activeFoliageChunkList[i]);
            }
            _activeFoliageChunkList.Clear();
            _activeFoliageChunks.Clear();
            ActiveGpuInstanceCount = 0;
        }

        private void RefreshChunksAround(Vector2Int centerXZ, int maxNewNodeChunks, int maxNewFoliageChunks)
        {
            // 1. Prune out-of-range node chunks
            _removeChunkScratch.Clear();
            for (int i = 0; i < _activeNodeChunkList.Count; i++)
            {
                Vector2Int k = _activeNodeChunkList[i].coord;
                if (Mathf.Abs(k.x - centerXZ.x) > _nodeRadiusChunks + 1 ||
                    Mathf.Abs(k.y - centerXZ.y) > _nodeRadiusChunks + 1)
                {
                    _removeChunkScratch.Add(k);
                }
            }
            for (int i = 0; i < _removeChunkScratch.Count; i++)
            {
                Vector2Int k = _removeChunkScratch[i];
                if (_activeNodeChunks.TryGetValue(k, out NodeChunkBucket b))
                {
                    _activeNodeChunks.Remove(k);
                    _activeNodeChunkList.Remove(b);
                    RecycleNodeBucket(b);
                }
            }

            // 2. Populate nearby node chunks
            int createdNodes = 0;
            if (_nodePools != null && _nodePools.Length > 0)
            {
                for (int dz = -_nodeRadiusChunks; dz <= _nodeRadiusChunks && createdNodes < maxNewNodeChunks; dz++)
                {
                    for (int dx = -_nodeRadiusChunks; dx <= _nodeRadiusChunks && createdNodes < maxNewNodeChunks; dx++)
                    {
                        var key = new Vector2Int(centerXZ.x + dx, centerXZ.y + dz);
                        if (_activeNodeChunks.ContainsKey(key)) continue;
                        PopulateNodeChunk(key);
                        createdNodes++;
                    }
                }
            }

            // 3. Prune out-of-range foliage chunks
            _removeChunkScratch.Clear();
            for (int i = 0; i < _activeFoliageChunkList.Count; i++)
            {
                Vector2Int k = _activeFoliageChunkList[i].coord;
                if (Mathf.Abs(k.x - centerXZ.x) > _foliageRadiusChunks + 1 ||
                    Mathf.Abs(k.y - centerXZ.y) > _foliageRadiusChunks + 1)
                {
                    _removeChunkScratch.Add(k);
                }
            }
            for (int i = 0; i < _removeChunkScratch.Count; i++)
            {
                Vector2Int k = _removeChunkScratch[i];
                if (_activeFoliageChunks.TryGetValue(k, out FoliageChunkBucket fb))
                {
                    _activeFoliageChunks.Remove(k);
                    _activeFoliageChunkList.Remove(fb);
                    RecycleFoliageBucket(fb);
                }
            }

            // 4. Populate nearby GPU-instanced foliage chunks
            int createdFoliage = 0;
            for (int dz = -_foliageRadiusChunks; dz <= _foliageRadiusChunks && createdFoliage < maxNewFoliageChunks; dz++)
            {
                for (int dx = -_foliageRadiusChunks; dx <= _foliageRadiusChunks && createdFoliage < maxNewFoliageChunks; dx++)
                {
                    var key = new Vector2Int(centerXZ.x + dx, centerXZ.y + dz);
                    if (_activeFoliageChunks.ContainsKey(key)) continue;
                    PopulateFoliageChunk(key);
                    createdFoliage++;
                }
            }
        }

        private void PopulateNodeChunk(Vector2Int cCoord)
        {
            NodeChunkBucket bucket = _nodeBucketPool.Count > 0 ? _nodeBucketPool.Pop() : new NodeChunkBucket();
            bucket.coord = cCoord;
            bucket.nodes.Clear();

            float baseX = cCoord.x * WorldTerrainConfig.ChunkSizeXZ;
            float baseZ = cCoord.y * WorldTerrainConfig.ChunkSizeXZ;
            float centerX = baseX + 16f;
            float centerZ = baseZ + 16f;
            float centerR = Mathf.Sqrt(centerX * centerX + centerZ * centerZ);

            // Fast skip completely inside starter island ONLY when running legacy canonical island mode
            bool freeMode = WorldTerrainConfig.IsFreeProcedural(_worldSeed);
            if (freeMode || centerR > MinScatterRadius - 24f)
            {
                BiomeSample centerSample = BiomeFieldSampler.Sample(centerX, centerZ, _worldSeed);
                int attempts = centerSample.biome == OpenWorldBiome.DenseForest ? 14
                             : (centerSample.biome == OpenWorldBiome.Swamp ? 12
                             : (centerSample.biome == OpenWorldBiome.Ocean ? 0 : 9));
                Vector3 freeSpawn = freeMode ? WorldDensitySampler.FindSafeProceduralSpawnPoint(_worldSeed) : Vector3.zero;

                for (int i = 0; i < attempts; i++)
                {
                    float rx = WorldDensitySampler.Hash01(cCoord.x * 31 + i, 17, cCoord.y * 19 + i, _worldSeed + 3301);
                    float rz = WorldDensitySampler.Hash01(cCoord.x * 13 + i, 41, cCoord.y * 29 + i, _worldSeed + 5107);
                    float wx = baseX + rx * WorldTerrainConfig.ChunkSizeXZ;
                    float wz = baseZ + rz * WorldTerrainConfig.ChunkSizeXZ;

                    if (!freeMode && wx * wx + wz * wz <= MinScatterRadius * MinScatterRadius) continue;
                    if (freeMode)
                    {
                        float sdx = wx - freeSpawn.x, sdz = wz - freeSpawn.z;
                        if (sdx * sdx + sdz * sdz < 8.5f * 8.5f) continue;
                    }

                    BiomeSample sample = BiomeFieldSampler.Sample(wx, wz, _worldSeed);
                    if (sample.biome == OpenWorldBiome.Ocean || sample.elevation < 0.28f) continue;

                    // Finite-difference slope guard so trees/grass do not cling sideways on cliffs
                    float hx = WorldDensitySampler.SampleSurfaceHeight(wx + 2f, wz, _worldSeed)
                             - WorldDensitySampler.SampleSurfaceHeight(wx - 2f, wz, _worldSeed);
                    float hz = WorldDensitySampler.SampleSurfaceHeight(wx, wz + 2f, _worldSeed)
                             - WorldDensitySampler.SampleSurfaceHeight(wx, wz - 2f, _worldSeed);
                    float slope = Mathf.Sqrt(hx * hx + hz * hz) / 4f;
                    if (slope > 0.42f) continue;

                    long nodeHash = ComputeNodeHash(_worldSeed, cCoord.x, cCoord.y, i);
                    if (_harvestedHashes.Contains(nodeHash)) continue;

                    float pickRoll = WorldDensitySampler.Hash01(cCoord.x, i * 7 + 3, cCoord.y, _worldSeed + 8819);
                    int prefabIdx = ChooseNodePrefabIndex(sample.biome, sample.elevation, pickRoll);
                    if (prefabIdx < 0 || prefabIdx >= _nodePrefabs.Length || _nodePrefabs[prefabIdx] == null) continue;

                    ResourceNode node = ObtainPooledNode(prefabIdx);
                    if (node == null) continue;

                    float yaw = WorldDensitySampler.Hash01(i, cCoord.x, cCoord.y, _worldSeed + 9913) * 360f;
                    float scaleVar = prefabIdx == 0
                        ? Mathf.Lerp(0.84f, 1.28f, WorldDensitySampler.Hash01(cCoord.y, i, cCoord.x, _worldSeed + 4441))
                        : Mathf.Lerp(0.88f, 1.18f, WorldDensitySampler.Hash01(cCoord.y, i, cCoord.x, _worldSeed + 4441));

                    Vector3 localPos = new Vector3(wx, sample.elevation - 0.06f, wz);
                    node.transform.SetParent(_vegRoot, false);
                    node.ResetForPool(localPos + _vegRoot.position, Quaternion.Euler(0f, yaw, 0f), Vector3.one * scaleVar, nodeHash);
                    node.gameObject.SetActive(true);
                    bucket.nodes.Add(node);
                    ActiveStreamedNodes++;
                }
            }

            _activeNodeChunks[cCoord] = bucket;
            _activeNodeChunkList.Add(bucket);
        }

        private void PopulateFoliageChunk(Vector2Int cCoord)
        {
            FoliageChunkBucket bucket = _foliageBucketPool.Count > 0 ? _foliageBucketPool.Pop() : new FoliageChunkBucket();
            bucket.coord = cCoord;
            for (int l = 0; l < FoliageLayerCount; l++) bucket.layerMatrices[l].Clear();

            float baseX = cCoord.x * WorldTerrainConfig.ChunkSizeXZ;
            float baseZ = cCoord.y * WorldTerrainConfig.ChunkSizeXZ;
            float centerX = baseX + 16f;
            float centerZ = baseZ + 16f;
            float centerR = Mathf.Sqrt(centerX * centerX + centerZ * centerZ);

            bool freeMode = WorldTerrainConfig.IsFreeProcedural(_worldSeed);
            if (freeMode || centerR > MinFoliageRadius - 24f)
            {
                BiomeSample centerSample = BiomeFieldSampler.Sample(centerX, centerZ, _worldSeed);
                int count = 0;
                switch (centerSample.biome)
                {
                    case OpenWorldBiome.Swamp: count = 84; break;
                    case OpenWorldBiome.DenseForest: count = 80; break;
                    case OpenWorldBiome.BeachMeadow: count = 64; break;
                    case OpenWorldBiome.TropicalCoast: count = 48; break;
                    case OpenWorldBiome.Ocean: count = 44; break;
                    case OpenWorldBiome.Desert: count = 18; break;
                    case OpenWorldBiome.AncientTemple: count = 32; break;
                    case OpenWorldBiome.DarkCursedLand: count = 14; break;
                    case OpenWorldBiome.SacredHeavenLand: count = 56; break;
                    case OpenWorldBiome.HighlandPeaks: count = centerSample.elevation < 130f ? 20 : 0; break;
                    case OpenWorldBiome.AshenCaldera: count = 12; break;
                    default: count = 0; break;
                }
                count = Mathf.RoundToInt(count * _foliageDensityScale);

                for (int i = 0; i < count; i++)
                {
                    float rx = WorldDensitySampler.Hash01(cCoord.x * 43 + i, 9, cCoord.y * 23 + i, _worldSeed + 6131);
                    float rz = WorldDensitySampler.Hash01(cCoord.x * 17 + i, 27, cCoord.y * 37 + i, _worldSeed + 7247);
                    float wx = baseX + rx * WorldTerrainConfig.ChunkSizeXZ;
                    float wz = baseZ + rz * WorldTerrainConfig.ChunkSizeXZ;
                    if (!freeMode && wx * wx + wz * wz <= MinFoliageRadius * MinFoliageRadius) continue;

                    BiomeSample s = BiomeFieldSampler.Sample(wx, wz, _worldSeed);
                    if (s.biome == OpenWorldBiome.Ocean || s.elevation < 0.22f || s.elevation > 128f) continue;

                    float roll = WorldDensitySampler.Hash01(cCoord.x + i, cCoord.y, i * 11, _worldSeed + 8329);
                    int layer;
                    if (s.biome == OpenWorldBiome.Swamp) layer = roll < 0.40f ? 1 : (roll < 0.72f ? 2 : 0);
                    else if (s.biome == OpenWorldBiome.DenseForest) layer = roll < 0.45f ? 0 : (roll < 0.80f ? 1 : 2);
                    else if (s.biome == OpenWorldBiome.TropicalCoast) layer = roll < 0.65f ? 2 : 0;
                    else layer = roll < 0.55f ? 0 : 2;

                    float yaw = WorldDensitySampler.Hash01(i * 3, cCoord.x, cCoord.y, _worldSeed + 9127) * 360f;
                    float scaleXZ = Mathf.Lerp(1.05f, 1.75f, WorldDensitySampler.Hash01(i, cCoord.y, cCoord.x, _worldSeed + 2203));
                    float scaleY = Mathf.Lerp(0.90f, 1.50f, WorldDensitySampler.Hash01(cCoord.x, i * 5, cCoord.y, _worldSeed + 3491));

                    Matrix4x4 m = Matrix4x4.TRS(
                        new Vector3(wx, s.elevation - 0.08f, wz),
                        Quaternion.Euler(0f, yaw, 0f),
                        new Vector3(scaleXZ, scaleY, scaleXZ));
                    bucket.layerMatrices[layer].Add(m);
                    ActiveGpuInstanceCount++;
                }
            }

            _activeFoliageChunks[cCoord] = bucket;
            _activeFoliageChunkList.Add(bucket);
        }

        private int ChooseNodePrefabIndex(OpenWorldBiome biome, float elevation, float r)
        {
            switch (biome)
            {
                case OpenWorldBiome.Swamp:
                    if (r < 0.32f) return 0; // PineTree
                    if (r < 0.64f) return 10; // DryGrass
                    if (r < 0.82f) return 4; // MushroomCluster
                    if (r < 0.92f) return 7; // WildHerbPatch
                    return 3; // BerryBush

                case OpenWorldBiome.DenseForest:
                    if (r < 0.45f) return 0; // PineTree
                    if (r < 0.63f) return 10; // DryGrass
                    if (r < 0.77f) return 3; // BerryBush
                    if (r < 0.87f) return 4; // MushroomCluster
                    if (r < 0.95f) return 7; // WildHerbPatch
                    return 1; // FlintBoulder

                case OpenWorldBiome.BeachMeadow:
                case OpenWorldBiome.TropicalCoast:
                    if (r < 0.34f) return 10; // DryGrass
                    if (r < 0.56f) return 8; // WildFlowerPatch
                    if (r < 0.72f) return 9; // AloeCluster
                    if (r < 0.86f) return 1; // FlintBoulder
                    return 0; // PineTree

                case OpenWorldBiome.HighlandPeaks:
                    if (elevation < 140f)
                    {
                        if (r < 0.25f) return 0; // PineTree
                        if (r < 0.50f) return 2; // IronVein
                        if (r < 0.70f) return 5; // CopperVein
                        if (r < 0.85f) return 6; // CoalVein
                        return 1; // FlintBoulder
                    }
                    if (r < 0.38f) return 2; // IronVein
                    if (r < 0.66f) return 5; // CopperVein
                    if (r < 0.86f) return 6; // CoalVein
                    return 1; // FlintBoulder

                case OpenWorldBiome.AshenCaldera:
                    if (r < 0.32f) return 6; // CoalVein
                    if (r < 0.60f) return 2; // IronVein
                    if (r < 0.85f) return 1; // FlintBoulder
                    return 4; // MushroomCluster

                case OpenWorldBiome.Desert:
                    if (r < 0.44f) return 9;  // AloeCluster (cactus/desert flora)
                    if (r < 0.70f) return 10; // DryGrass
                    if (r < 0.90f) return 1;  // FlintBoulder
                    return 8;                 // WildFlowerPatch (oasis bloom)

                case OpenWorldBiome.AncientTemple:
                    if (r < 0.32f) return 1;  // FlintBoulder
                    if (r < 0.58f) return 5;  // CopperVein
                    if (r < 0.80f) return 2;  // IronVein
                    if (r < 0.92f) return 7;  // WildHerbPatch
                    return 10;                // DryGrass

                case OpenWorldBiome.DarkCursedLand:
                    if (r < 0.32f) return 6;  // CoalVein
                    if (r < 0.62f) return 2;  // IronVein
                    if (r < 0.84f) return 4;  // MushroomCluster
                    return 1;                 // FlintBoulder

                case OpenWorldBiome.SacredHeavenLand:
                    if (r < 0.34f) return 8;  // WildFlowerPatch
                    if (r < 0.64f) return 7;  // WildHerbPatch
                    if (r < 0.84f) return 9;  // AloeCluster
                    return 4;                 // MushroomCluster

                default:
                    return -1;
            }
        }

        private ResourceNode ObtainPooledNode(int prefabIdx)
        {
            Stack<ResourceNode> pool = _nodePools[prefabIdx];
            if (pool.Count > 0)
            {
                return pool.Pop();
            }

            GameObject go = Instantiate(_nodePrefabs[prefabIdx], _vegRoot);
            ResourceNode rn = go.GetComponent<ResourceNode>();
            if (rn == null)
            {
                Destroy(go);
                return null;
            }
            rn.PoolPrefabIndex = prefabIdx;
            rn.OnNodeDepleted += HandlePooledNodeDepleted;
            return rn;
        }

        private void HandlePooledNodeDepleted(ResourceNode node)
        {
            if (node != null && node.ProceduralNodeHash != 0)
            {
                _harvestedHashes.Add(node.ProceduralNodeHash);
            }
        }

        private void RecycleNodeBucket(NodeChunkBucket bucket)
        {
            for (int i = 0; i < bucket.nodes.Count; i++)
            {
                ResourceNode rn = bucket.nodes[i];
                if (rn == null) continue;
                rn.gameObject.SetActive(false);
                if (rn.PoolPrefabIndex >= 0 && rn.PoolPrefabIndex < _nodePools.Length)
                {
                    _nodePools[rn.PoolPrefabIndex].Push(rn);
                }
                ActiveStreamedNodes = Mathf.Max(0, ActiveStreamedNodes - 1);
            }
            bucket.nodes.Clear();
            _nodeBucketPool.Push(bucket);
        }

        private void RecycleFoliageBucket(FoliageChunkBucket bucket)
        {
            for (int l = 0; l < FoliageLayerCount; l++)
            {
                ActiveGpuInstanceCount = Mathf.Max(0, ActiveGpuInstanceCount - bucket.layerMatrices[l].Count);
                bucket.layerMatrices[l].Clear();
            }
            _foliageBucketPool.Push(bucket);
        }

        private static Vector2Int WorldToChunkXZ(Vector3 worldPos)
        {
            return new Vector2Int(
                Mathf.FloorToInt(worldPos.x / WorldTerrainConfig.ChunkSizeXZ),
                Mathf.FloorToInt(worldPos.z / WorldTerrainConfig.ChunkSizeXZ));
        }

        private static long ComputeNodeHash(int seed, int cx, int cz, int idx)
        {
            unchecked
            {
                long h = seed * 1099511628211L;
                h = (h ^ cx) * 6364136223846793005L;
                h = (h ^ cz) * 1442695040888963407L;
                h = (h ^ idx) * 2862933555777941757L;
                return h == 0 ? 1L : h;
            }
        }
    }
}
