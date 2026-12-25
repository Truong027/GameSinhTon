using System;
using System.Collections.Generic;
using System.Diagnostics;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;
using UnityEngine.Rendering;
using EmberIsle.Core;

namespace EmberIsle.Gameplay
{
    /// <summary>
    /// Streams an 8km x 8km (-128..+392) 3D Marching Cubes terrain world around the player using:
    /// - Off-thread Unity Job System density sampling (SampleSubChunkDensityJob)
    /// - Off-thread Physics.BakeMesh collider pre-baking (BakeMeshColliderJob)
    /// - Camera-frustum + distance priority queue
    /// - Strict Main-Thread frame budget (&lt;= 2.2 ms/frame, max 1-2 sub-chunks &amp; 1 collider swap/frame)
    /// - Hardware-aware runtime Render Distance + Free Procedural / Canonical mode toggle.
    /// Zero per-frame GC allocation when steady inside the current chunk.
    /// </summary>
    public sealed class WorldChunkManager : MonoBehaviour
    {
        private const int DensitySampleCount = WorldTerrainConfig.SamplesPerAxis * WorldTerrainConfig.SamplesPerAxis * WorldTerrainConfig.SamplesPerAxis;
        private const int MaxEditsPerJob = 128;
        private const float MainThreadBudgetMs = 2.2f;

        [Header("Terrain & Streaming")]
        [SerializeField] private Material _terrainMaterial;
        [SerializeField] private GameObject _legacyStaticTerrain;
        [SerializeField] private Transform _oceanTransform;
        [SerializeField] private GameObject[] _undergroundOrePrefabs;
        [SerializeField] private int _worldSeed = WorldTerrainConfig.CanonicalSeed;
        [SerializeField] private int _detailedRadiusChunks = 4;
        [SerializeField] private int _lodRadiusChunks = 10;

        private sealed class SubChunkSlot
        {
            public GameObject go;
            public MeshFilter mf;
            public MeshRenderer mr;
            public MeshCollider col;
            public TerrainChunkMarker marker;
            public Mesh mesh;
            public Vector3Int coord;
        }

        private sealed class LodChunkSlot
        {
            public GameObject go;
            public MeshFilter mf;
            public MeshRenderer mr;
            public Mesh mesh;
            public Vector2Int coord;
        }

        private readonly VoxelEditStore _editStore = new VoxelEditStore();
        private readonly MarchingCubesScratch _scratch = new MarchingCubesScratch();
        private readonly Dictionary<Vector3Int, SubChunkSlot> _activeDetailed = new Dictionary<Vector3Int, SubChunkSlot>(256);
        private readonly Stack<SubChunkSlot> _detailedPool = new Stack<SubChunkSlot>(128);
        private readonly Dictionary<Vector2Int, LodChunkSlot> _activeLod = new Dictionary<Vector2Int, LodChunkSlot>(256);
        private readonly Stack<LodChunkSlot> _lodPool = new Stack<LodChunkSlot>(128);

        private readonly List<Vector3Int> _pendingDetailed = new List<Vector3Int>(256);
        private readonly HashSet<Vector3Int> _detailedQueuedSet = new HashSet<Vector3Int>();
        private readonly Queue<Vector2Int> _lodQueue = new Queue<Vector2Int>(256);
        private readonly HashSet<Vector2Int> _lodQueuedSet = new HashSet<Vector2Int>();

        private readonly List<Vector3Int> _removeDetScratch = new List<Vector3Int>(128);
        private readonly List<Vector2Int> _removeLodScratch = new List<Vector2Int>(128);
        private readonly List<Vector3Int> _affectedScratch = new List<Vector3Int>(16);
        private readonly Dictionary<Vector3Int, int> _spawnedOreCount = new Dictionary<Vector3Int, int>(64);
        private readonly Dictionary<Vector3Int, List<GameObject>> _subChunkOreObjects = new Dictionary<Vector3Int, List<GameObject>>(64);
        private readonly Stack<List<GameObject>> _oreListPool = new Stack<List<GameObject>>(64);
        private static readonly Vector3[] OreProbeDirections =
        {
            new Vector3(0f, -1f, 0f),
            new Vector3(1f, 0f, 0f),
            new Vector3(-1f, 0f, 0f),
            new Vector3(0f, 0f, 1f),
            new Vector3(0f, 0f, -1f),
            new Vector3(0f, 1f, 0f)
        };
        private int _activeUndergroundOreCount;
        private readonly Stopwatch _frameBudgetWatch = new Stopwatch();

        // Off-thread Job System reusable native buffers (0 per-chunk GC; disposed in OnDestroy)
        private NativeArray<float> _jobDensities;
        private NativeArray<int> _jobFlags;
        private NativeArray<SavedVoxelEditOp> _jobEdits;
        private bool _nativeReady;

        private bool _densityJobInFlight;
        private JobHandle _densityJobHandle;
        private Vector3Int _densityJobCoord;

        private bool _bakeJobInFlight;
        private JobHandle _bakeJobHandle;
        private SubChunkSlot _bakeJobSlot;

        private Transform _chunkRoot;
        private Transform _undergroundAccentsRoot;
        private Transform _playerTransform;
        private Camera _mainCam;
        private FloatingOriginManager _floatingOrigin;
        private Texture2D _biomeMapTex;
        private Color32[] _biomeMapPixels;
        private static readonly int BiomeMapTexId = Shader.PropertyToID("_BiomeMapTex");
        private static readonly int HasBiomeMapId = Shader.PropertyToID("_HasBiomeMap");
        private Vector2Int _lastPlayerChunkXZ = new Vector2Int(int.MinValue, int.MinValue);
        private List<SavedVoxelEditOp> _activeEditBucket;
        private Func<Vector3, float> _editDeltaDelegate;
        private bool _initialized;

        public event Action<int> OnWorldSeedChanged;

        public int WorldSeed => _worldSeed;
        public bool IsFreeProceduralMode { get; private set; }
        public int EditCount => _editStore.Count;
        public int ActiveDetailedSubChunks => _activeDetailed.Count;
        public int ActiveLodChunks => _activeLod.Count;
        public int DetailedRadiusChunks => _detailedRadiusChunks;
        public int LodRadiusChunks => _lodRadiusChunks;
        public int PendingDetailedCount => _pendingDetailed.Count;
        public int ActiveUndergroundOreCount => _activeUndergroundOreCount;
        public float LastFrameChunkBuildMs { get; private set; }
        public FloatingOriginManager OriginManager => _floatingOrigin;

        public void Configure(
            Material terrainMaterial,
            GameObject legacyStaticTerrain,
            Transform oceanTransform,
            GameObject[] undergroundOrePrefabs,
            int worldSeed = WorldTerrainConfig.CanonicalSeed)
        {
            _terrainMaterial = terrainMaterial;
            _legacyStaticTerrain = legacyStaticTerrain;
            _oceanTransform = oceanTransform;
            _undergroundOrePrefabs = undergroundOrePrefabs;
            _worldSeed = worldSeed;
        }

        public void ApplyRuntimeDistances(int detailedRadius, int lodRadius)
        {
            int newDet = Mathf.Clamp(detailedRadius, 3, 7);
            int newLod = Mathf.Clamp(Mathf.Max(lodRadius, newDet + 3), 7, 16);
            if (newDet == _detailedRadiusChunks && newLod == _lodRadiusChunks) return;
            _detailedRadiusChunks = newDet;
            _lodRadiusChunks = newLod;
            if (_initialized && _playerTransform != null)
            {
                RefreshStreamingTargets(_playerTransform.position);
            }
        }

        private void Awake()
        {
            _editDeltaDelegate = EvaluateActiveBucket;
            _floatingOrigin = FindAnyObjectByType<FloatingOriginManager>();
            PlayerSurvivalController p = FindAnyObjectByType<PlayerSurvivalController>();
            if (p != null) _playerTransform = p.transform;
            _mainCam = Camera.main;

            var rootGo = new GameObject("WorldChunks_Root");
            rootGo.transform.SetParent(transform, false);
            _chunkRoot = rootGo.transform;

            var accentGo = new GameObject("UndergroundAccents_Root");
            accentGo.transform.SetParent(_chunkRoot, false);
            _undergroundAccentsRoot = accentGo.transform;

            _floatingOrigin?.RegisterManagedRoots(_chunkRoot, null);

            // Auto-detect device recommended render distances (user can override via Settings!)
            GraphicsSettingsData gs = GraphicsSettingsCatalog.LoadOrDetect();
            _detailedRadiusChunks = gs.detailedChunkRadius;
            _lodRadiusChunks = gs.lodChunkRadius;

            IsFreeProceduralMode = WorldTerrainConfig.IsFreeProcedural(_worldSeed);
            Shader.SetGlobalFloat("_WorldSeedOffset", (_worldSeed % 1024) * 13.7f);
            Shader.SetGlobalFloat("_FreeProceduralWorld", IsFreeProceduralMode ? 1f : 0f);

            _jobDensities = new NativeArray<float>(DensitySampleCount, Allocator.Persistent);
            _jobFlags = new NativeArray<int>(2, Allocator.Persistent);
            _jobEdits = new NativeArray<SavedVoxelEditOp>(MaxEditsPerJob, Allocator.Persistent);
            _nativeReady = true;

            RebuildGlobalBiomeMapTexture(_worldSeed);

            if (_floatingOrigin != null)
            {
                _floatingOrigin.OnOriginShifted += HandleOriginShifted;
            }
        }

        private void RebuildGlobalBiomeMapTexture(int seed)
        {
            const int res = 128;
            if (_biomeMapTex == null)
            {
                _biomeMapTex = new Texture2D(res, res, TextureFormat.RGBA32, false)
                {
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear
                };
                _biomeMapPixels = new Color32[res * res];
            }
            float half = WorldTerrainConfig.WorldHalfSize;
            for (int y = 0; y < res; y++)
            {
                float wz = Mathf.Lerp(-half, half, y / (float)(res - 1));
                for (int x = 0; x < res; x++)
                {
                    float wx = Mathf.Lerp(-half, half, x / (float)(res - 1));
                    OpenWorldBiome b = BiomeFieldSampler.Sample(wx, wz, seed).biome;
                    byte r = (byte)(b == OpenWorldBiome.Desert ? 255 : 0);
                    byte g = (byte)(b == OpenWorldBiome.AncientTemple ? 255 : 0);
                    byte bl = (byte)(b == OpenWorldBiome.DarkCursedLand ? 255 : 0);
                    byte a = (byte)(b == OpenWorldBiome.SacredHeavenLand ? 255 : 0);
                    _biomeMapPixels[y * res + x] = new Color32(r, g, bl, a);
                }
            }
            _biomeMapTex.SetPixels32(_biomeMapPixels);
            _biomeMapTex.Apply(false, false);
            Shader.SetGlobalTexture(BiomeMapTexId, _biomeMapTex);
            Shader.SetGlobalFloat(HasBiomeMapId, 1f);
        }

        private void OnDestroy()
        {
            CompleteAllInFlightJobs();
            if (_biomeMapTex != null) { Destroy(_biomeMapTex); _biomeMapTex = null; }
            Shader.SetGlobalFloat(HasBiomeMapId, 0f);
            if (_nativeReady)
            {
                if (_jobDensities.IsCreated) _jobDensities.Dispose();
                if (_jobFlags.IsCreated) _jobFlags.Dispose();
                if (_jobEdits.IsCreated) _jobEdits.Dispose();
                _nativeReady = false;
            }
            if (_floatingOrigin != null)
            {
                _floatingOrigin.OnOriginShifted -= HandleOriginShifted;
            }
        }

        private void CompleteAllInFlightJobs()
        {
            if (_densityJobInFlight)
            {
                _densityJobHandle.Complete();
                _densityJobInFlight = false;
            }
            if (_bakeJobInFlight)
            {
                _bakeJobHandle.Complete();
                _bakeJobInFlight = false;
                if (_bakeJobSlot != null && _bakeJobSlot.go.activeSelf && _bakeJobSlot.mesh != null)
                {
                    _bakeJobSlot.col.enabled = false;
                    _bakeJobSlot.col.sharedMesh = null;
                    _bakeJobSlot.col.sharedMesh = _bakeJobSlot.mesh;
                    _bakeJobSlot.col.enabled = true;
                    if (_bakeJobSlot.coord.y < 0)
                    {
                        PopulateSubChunkOreVeins(_bakeJobSlot.coord);
                    }
                }
                _bakeJobSlot = null;
            }
        }

        private void Start()
        {
            if (_legacyStaticTerrain != null)
            {
                MeshRenderer lr = _legacyStaticTerrain.GetComponent<MeshRenderer>();
                if (lr != null) lr.enabled = false;
                MeshCollider lc = _legacyStaticTerrain.GetComponent<MeshCollider>();
                if (lc != null) lc.enabled = false;
            }

            if (_playerTransform == null)
            {
                FirstPersonController fps = FindAnyObjectByType<FirstPersonController>();
                if (fps != null) _playerTransform = fps.transform;
            }
            if (_mainCam == null) _mainCam = Camera.main;

            _initialized = true;
            Vector3 center = _playerTransform != null ? _playerTransform.position : new Vector3(0f, 2f, -95f);
            int initRad = IsFreeProceduralMode ? 2 : Mathf.Max(_detailedRadiusChunks, 6);
            EnsureChunksReadyAround(ref center, detailedRadius: initRad, includeUnderground: false);
            RefreshStreamingTargets(center);
            Physics.SyncTransforms();
            if (!IsFreeProceduralMode) SnapStarterNodesToMarchingCubes();
        }

        private static void SnapStarterNodesToMarchingCubes()
        {
            ResourceNode[] nodes = FindObjectsByType<ResourceNode>();
            for (int i = 0; i < nodes.Length; i++)
            {
                ResourceNode node = nodes[i];
                if (node == null) continue;
                Vector3 pos = node.transform.position;
                RaycastHit[] hits = Physics.RaycastAll(new Ray(new Vector3(pos.x, pos.y + 4.0f, pos.z), Vector3.down), 12.0f, ~0, QueryTriggerInteraction.Ignore);
                float bestY = float.NegativeInfinity;
                for (int h = 0; h < hits.Length; h++)
                {
                    if (hits[h].collider == null || hits[h].collider.GetComponent<TerrainChunkMarker>() == null) continue;
                    if (hits[h].point.y > bestY) bestY = hits[h].point.y;
                }
                if (bestY > float.NegativeInfinity)
                {
                    float diff = Mathf.Abs(pos.y - bestY);
                    if (diff > 0.08f && diff < 2.0f)
                    {
                        node.transform.position = new Vector3(pos.x, bestY - 0.04f, pos.z);
                    }
                }
            }
            Physics.SyncTransforms();
        }

        private void Update()
        {
            LastFrameChunkBuildMs = 0f;
            if (!_initialized || _playerTransform == null) return;

            if (_floatingOrigin != null)
            {
                _floatingOrigin.CheckAndShiftIfNeeded(_playerTransform);
            }

            if (_oceanTransform != null)
            {
                float step = WorldTerrainConfig.ChunkSizeXZ;
                float ox = Mathf.Round(_playerTransform.position.x / step) * step;
                float oz = Mathf.Round(_playerTransform.position.z / step) * step;
                Vector3 op = _oceanTransform.position;
                if (Mathf.Abs(op.x - ox) > 0.1f || Mathf.Abs(op.z - oz) > 0.1f)
                {
                    _oceanTransform.position = new Vector3(ox, WorldTerrainConfig.WaterLevel, oz);
                }
            }

            Vector2Int curChunk = WorldToChunkXZ(ToWorldPosition(_playerTransform.position));
            if (curChunk != _lastPlayerChunkXZ)
            {
                RefreshStreamingTargets(_playerTransform.position);
            }

            _frameBudgetWatch.Restart();

            // 1. Finalize at most 1 completed async MeshCollider bake per frame (zero hitch!)
            if (_bakeJobInFlight && _bakeJobHandle.IsCompleted)
            {
                _bakeJobHandle.Complete();
                _bakeJobInFlight = false;
                if (_bakeJobSlot != null && _bakeJobSlot.go.activeSelf && _bakeJobSlot.mesh != null)
                {
                    _bakeJobSlot.col.enabled = false;
                    _bakeJobSlot.col.sharedMesh = null;
                    _bakeJobSlot.col.sharedMesh = _bakeJobSlot.mesh;
                    _bakeJobSlot.col.enabled = true;
                    if (_bakeJobSlot.coord.y < 0)
                    {
                        PopulateSubChunkOreVeins(_bakeJobSlot.coord);
                    }
                }
                _bakeJobSlot = null;
            }

            // 2. Finalize completed off-thread Density Job -> extract MC mesh -> kick off async BakeMeshColliderJob
            if (_densityJobInFlight && _densityJobHandle.IsCompleted)
            {
                _densityJobHandle.Complete();
                _densityJobInFlight = false;
                FinalizeDensityJobAndScheduleBake(_densityJobCoord);
            }

            // 3. Schedule next priority Density Job (camera frustum + distance weighted)
            if (!_densityJobInFlight && !_bakeJobInFlight && _pendingDetailed.Count > 0 && _frameBudgetWatch.Elapsed.TotalMilliseconds < MainThreadBudgetMs)
            {
                Vector3Int nextCoord = PopBestPendingDetailed();
                if (!_activeDetailed.ContainsKey(nextCoord))
                {
                    ScheduleDensityJob(nextCoord);
                }
            }

            // 4. Build at most 1 outer LOD chunk if frame budget allows
            if (_lodQueue.Count > 0 && _frameBudgetWatch.Elapsed.TotalMilliseconds < MainThreadBudgetMs * 0.75)
            {
                Vector2Int lodCoord = _lodQueue.Dequeue();
                _lodQueuedSet.Remove(lodCoord);
                if (!_activeLod.ContainsKey(lodCoord) && !IsInsideDetailedXZ(lodCoord, curChunk))
                {
                    BuildAndAttachLod(lodCoord);
                }
            }

            _frameBudgetWatch.Stop();
            LastFrameChunkBuildMs = (float)_frameBudgetWatch.Elapsed.TotalMilliseconds;
        }

        private void ScheduleDensityJob(Vector3Int coord)
        {
            if (!_nativeReady) return;
            List<SavedVoxelEditOp> bucket = _editStore.GetOpsForSubChunk(coord);
            int editCount = 0;
            if (bucket != null)
            {
                editCount = Mathf.Min(bucket.Count, MaxEditsPerJob);
                for (int i = 0; i < editCount; i++) _jobEdits[i] = bucket[i];
            }

            var job = new SampleSubChunkDensityJob
            {
                SubChunkCoord = coord,
                Seed = _worldSeed,
                Edits = _jobEdits,
                EditCount = editCount,
                OutDensities = _jobDensities,
                OutFlags = _jobFlags
            };
            _densityJobCoord = coord;
            _densityJobHandle = job.Schedule();
            _densityJobInFlight = true;
        }

        private void FinalizeDensityJobAndScheduleBake(Vector3Int coord)
        {
            if (_activeDetailed.ContainsKey(coord)) return;
            bool anySolid = _jobFlags[0] != 0;
            bool anyAir = _jobFlags[1] != 0;
            if (!anySolid || !anyAir) return;

            _jobDensities.CopyTo(_scratch.Densities);
            MarchingCubesMesher.BuildSubChunkFromDensities(_scratch.Densities, anySolid, anyAir, _scratch, out bool hasGeom);
            if (!hasGeom) return;

            SubChunkSlot slot = ObtainDetailedSlot();
            slot.coord = coord;
            slot.marker.SubChunkCoord = coord;
            slot.go.transform.localPosition = new Vector3(
                coord.x * WorldTerrainConfig.ChunkSizeXZ,
                coord.y * WorldTerrainConfig.SubChunkSizeY,
                coord.z * WorldTerrainConfig.ChunkSizeXZ);
            slot.go.name = $"Chunk_{coord.x}_{coord.y}_{coord.z}";

            slot.mesh.Clear();
            slot.mesh.SetVertices(_scratch.Vertices);
            slot.mesh.SetNormals(_scratch.Normals);
            slot.mesh.SetTriangles(_scratch.Triangles, 0, true);
            slot.mesh.RecalculateBounds();

            slot.mf.sharedMesh = slot.mesh;
            slot.go.SetActive(true);
            _activeDetailed[coord] = slot;

            // Off-thread Physics.BakeMesh keeps main-thread collider swap hitch-free
            var bakeJob = new BakeMeshColliderJob { MeshEntityId = slot.mesh.GetEntityId() };
            _bakeJobSlot = slot;
            _bakeJobHandle = bakeJob.Schedule();
            _bakeJobInFlight = true;
        }

        private Vector3Int PopBestPendingDetailed()
        {
            if (_pendingDetailed.Count == 1)
            {
                Vector3Int only = _pendingDetailed[0];
                _pendingDetailed.RemoveAt(0);
                _detailedQueuedSet.Remove(only);
                return only;
            }

            Vector3 camWPos = ToWorldPosition(_mainCam != null ? _mainCam.transform.position : _playerTransform.position);
            Vector3 camFwd = _mainCam != null ? _mainCam.transform.forward : Vector3.forward;
            camFwd.y = 0f;
            if (camFwd.sqrMagnitude > 0.001f) camFwd.Normalize();

            int bestIdx = 0;
            float bestScore = float.MaxValue;
            for (int i = 0; i < _pendingDetailed.Count; i++)
            {
                Vector3Int c = _pendingDetailed[i];
                Vector3 center = new Vector3(c.x * 32f + 16f, c.y * 32f + 16f, c.z * 32f + 16f);
                Vector3 delta = center - camWPos;
                float distSq = delta.sqrMagnitude;
                float dot = 0f;
                if (distSq > 16f)
                {
                    Vector2 hDir = new Vector2(delta.x, delta.z).normalized;
                    dot = hDir.x * camFwd.x + hDir.y * camFwd.z;
                }
                // Strongly favor chunks right under player or inside forward camera view
                float score = distSq * (1.28f - dot * 0.45f);
                if (score < bestScore)
                {
                    bestScore = score;
                    bestIdx = i;
                }
            }

            Vector3Int chosen = _pendingDetailed[bestIdx];
            int last = _pendingDetailed.Count - 1;
            _pendingDetailed[bestIdx] = _pendingDetailed[last];
            _pendingDetailed.RemoveAt(last);
            _detailedQueuedSet.Remove(chosen);
            return chosen;
        }

        public Vector3 ToWorldPosition(Vector3 localPos)
        {
            return _floatingOrigin != null ? _floatingOrigin.ToWorldPosition(localPos) : localPos;
        }

        public Vector3 ToLocalPosition(Vector3 worldPos)
        {
            return _floatingOrigin != null ? _floatingOrigin.ToLocalPosition(worldPos) : worldPos;
        }

        public bool IsSubmergedAtLocal(Vector3 localPos)
        {
            return WorldDensitySampler.IsSubmergedInWater(ToWorldPosition(localPos), _worldSeed);
        }

        public float SampleSurfaceHeightAtLocal(Vector3 localPos)
        {
            Vector3 w = ToWorldPosition(localPos);
            return WorldDensitySampler.SampleSurfaceHeight(w.x, w.z, _worldSeed);
        }

        public void ExportVoxelEdits(List<SavedVoxelEditOp> dest) => _editStore.ExportTo(dest);

        public void ConfigureFreeProceduralMode(bool freeProcedural, int seed)
        {
            WorldTerrainConfig.FreeProceduralWorld = freeProcedural;
            IsFreeProceduralMode = freeProcedural;
            Shader.SetGlobalFloat("_FreeProceduralWorld", freeProcedural ? 1f : 0f);
            if (_floatingOrigin != null && _floatingOrigin.StarterWorldRoot != null)
            {
                _floatingOrigin.StarterWorldRoot.gameObject.SetActive(!freeProcedural);
            }
            RestoreWorld(seed, null);
        }

        public void RestoreWorld(int seed, List<SavedVoxelEditOp> edits)
        {
            CompleteAllInFlightJobs();
            _worldSeed = seed != 0 ? seed : WorldTerrainConfig.CanonicalSeed;
            IsFreeProceduralMode = WorldTerrainConfig.IsFreeProcedural(_worldSeed);
            Shader.SetGlobalFloat("_WorldSeedOffset", (_worldSeed % 1024) * 13.7f);
            Shader.SetGlobalFloat("_FreeProceduralWorld", IsFreeProceduralMode ? 1f : 0f);
            RebuildGlobalBiomeMapTexture(_worldSeed);
            if (_floatingOrigin != null && _floatingOrigin.StarterWorldRoot != null)
            {
                _floatingOrigin.StarterWorldRoot.gameObject.SetActive(!IsFreeProceduralMode);
            }

            _editStore.LoadFrom(edits);
            _spawnedOreCount.Clear();
            ClearAllTrackedOreVeins();

            if (_undergroundAccentsRoot != null)
            {
                for (int i = _undergroundAccentsRoot.childCount - 1; i >= 0; i--)
                {
                    Destroy(_undergroundAccentsRoot.GetChild(i).gameObject);
                }
            }
            _activeUndergroundOreCount = 0;

            _floatingOrigin?.ResetOrigin();
            ClearAllActiveChunks();
            if (_chunkRoot != null) _chunkRoot.position = Vector3.zero;
            _lastPlayerChunkXZ = new Vector2Int(int.MinValue, int.MinValue);

            Vector3 center = _playerTransform != null ? _playerTransform.position : new Vector3(0f, 2f, -95f);
            EnsureChunksReadyAround(ref center, detailedRadius: 3, includeUnderground: center.y < -2f);
            RefreshStreamingTargets(center);
            Physics.SyncTransforms();
            OnWorldSeedChanged?.Invoke(_worldSeed);
        }

        public void EnsureChunksReadyAround(Vector3 localPos, int detailedRadius = 2, bool includeUnderground = false)
        {
            EnsureChunksReadyAround(ref localPos, detailedRadius, includeUnderground);
        }

        public void EnsureChunksReadyAround(ref Vector3 localPos, int detailedRadius = 2, bool includeUnderground = false)
        {
            CompleteAllInFlightJobs();
            if (_floatingOrigin != null)
            {
                float step = WorldTerrainConfig.ChunkSizeXZ;
                Vector3 wPosCheck = ToWorldPosition(localPos);
                if (Mathf.Abs(localPos.x) > FloatingOriginManager.ShiftThreshold || Mathf.Abs(localPos.z) > FloatingOriginManager.ShiftThreshold)
                {
                    float shiftX = Mathf.Round(wPosCheck.x / step) * step;
                    float shiftZ = Mathf.Round(wPosCheck.z / step) * step;
                    Vector3 delta = new Vector3(shiftX, 0f, shiftZ) - _floatingOrigin.WorldOriginOffset;
                    _floatingOrigin.ApplyShift(delta, _playerTransform);
                    localPos -= delta;
                }
            }

            Vector3 wCenter = ToWorldPosition(localPos);
            Vector2Int cXZ = WorldToChunkXZ(wCenter);
            int centerSubY = Mathf.Clamp(Mathf.FloorToInt(wCenter.y / WorldTerrainConfig.SubChunkSizeY), WorldTerrainConfig.MinSubChunkY, WorldTerrainConfig.MaxSubChunkY);

            int yMin = Mathf.Max(WorldTerrainConfig.MinSubChunkY, centerSubY - 1);
            int yMax = Mathf.Min(WorldTerrainConfig.MaxSubChunkY, centerSubY + 1);

            for (int dz = -detailedRadius; dz <= detailedRadius; dz++)
            {
                for (int dx = -detailedRadius; dx <= detailedRadius; dx++)
                {
                    int cx = cXZ.x + dx;
                    int cz = cXZ.y + dz;
                    float surfH = WorldDensitySampler.SampleSurfaceHeight(cx * 32f + 16f, cz * 32f + 16f, _worldSeed);
                    int surfSubY = Mathf.Clamp(Mathf.FloorToInt(surfH / WorldTerrainConfig.SubChunkSizeY), WorldTerrainConfig.MinSubChunkY, WorldTerrainConfig.MaxSubChunkY);

                    int localMinY = includeUnderground ? yMin : Mathf.Min(yMin, surfSubY - 1);
                    int localMaxY = Mathf.Min(WorldTerrainConfig.MaxSubChunkY, Mathf.Max(yMax, surfSubY + 1));
                    for (int cy = localMinY; cy <= localMaxY; cy++)
                    {
                        var key = new Vector3Int(cx, cy, cz);
                        if (!_activeDetailed.TryGetValue(key, out SubChunkSlot existing))
                        {
                            BuildAndAttachDetailedSync(key);
                        }
                        else if (existing.col.sharedMesh == null && existing.mesh != null)
                        {
                            existing.go.SetActive(true);
                            existing.col.enabled = false;
                            existing.col.sharedMesh = existing.mesh;
                            existing.col.enabled = true;
                        }
                    }

                    var lodKey = new Vector2Int(cx, cz);
                    if (_activeLod.TryGetValue(lodKey, out LodChunkSlot lod))
                    {
                        RecycleLod(lod);
                        _activeLod.Remove(lodKey);
                    }
                }
            }

            int quickLod = Mathf.Min(_lodRadiusChunks, detailedRadius + 4);
            for (int dz = -quickLod; dz <= quickLod; dz++)
            {
                for (int dx = -quickLod; dx <= quickLod; dx++)
                {
                    if (Mathf.Abs(dx) <= detailedRadius && Mathf.Abs(dz) <= detailedRadius) continue;
                    var lk = new Vector2Int(cXZ.x + dx, cXZ.y + dz);
                    if (!_activeLod.ContainsKey(lk))
                    {
                        BuildAndAttachLod(lk);
                    }
                }
            }

            _lastPlayerChunkXZ = cXZ;
            Physics.SyncTransforms();
        }

        public bool CarveSphere(Vector3 localCenter, float radius, float strength, out bool hitBedrock)
        {
            hitBedrock = false;
            Vector3 wCenter = ToWorldPosition(localCenter);
            if (wCenter.y <= WorldTerrainConfig.BedrockY + 0.5f)
            {
                hitBedrock = true;
                return false;
            }

            CompleteAllInFlightJobs();
            var op = new SavedVoxelEditOp
            {
                worldCenter = wCenter,
                radius = Mathf.Clamp(radius, 0.8f, 6.0f),
                strength = Mathf.Clamp(strength, 1.5f, 18.0f)
            };
            _editStore.AddOp(op, _affectedScratch);

            for (int i = 0; i < _affectedScratch.Count; i++)
            {
                Vector3Int coord = _affectedScratch[i];
                if (_activeDetailed.TryGetValue(coord, out SubChunkSlot slot))
                {
                    RecycleDetailed(slot);
                    _activeDetailed.Remove(coord);
                }
                BuildAndAttachDetailedSync(coord);
            }

            TrySpawnUndergroundAccent(wCenter, localCenter);
            Physics.SyncTransforms();
            return true;
        }

        private static readonly RaycastHit[] AccentFloorHits = new RaycastHit[8];

        private void ClearAllTrackedOreVeins()
        {
            foreach (var kv in _subChunkOreObjects)
            {
                List<GameObject> list = kv.Value;
                if (list != null)
                {
                    for (int i = 0; i < list.Count; i++)
                    {
                        if (list[i] != null) Destroy(list[i]);
                    }
                    list.Clear();
                    _oreListPool.Push(list);
                }
            }
            _subChunkOreObjects.Clear();
            _activeUndergroundOreCount = 0;
        }

        private void ReleaseOreVeinsForSubChunk(Vector3Int coord)
        {
            if (!_subChunkOreObjects.TryGetValue(coord, out List<GameObject> list)) return;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] != null)
                {
                    Destroy(list[i]);
                    _activeUndergroundOreCount = Mathf.Max(0, _activeUndergroundOreCount - 1);
                }
            }
            list.Clear();
            _oreListPool.Push(list);
            _subChunkOreObjects.Remove(coord);
            _spawnedOreCount.Remove(coord);
        }

        private void TrackOreObject(Vector3Int subKey, GameObject go)
        {
            if (!_subChunkOreObjects.TryGetValue(subKey, out List<GameObject> list))
            {
                list = _oreListPool.Count > 0 ? _oreListPool.Pop() : new List<GameObject>(4);
                _subChunkOreObjects[subKey] = list;
            }
            list.Add(go);
            _activeUndergroundOreCount++;
        }

        private void PopulateSubChunkOreVeins(Vector3Int coord)
        {
            if (coord.y >= 0 || _undergroundOrePrefabs == null || _undergroundOrePrefabs.Length == 0) return;
            if (_subChunkOreObjects.ContainsKey(coord)) return;
            if (!_activeDetailed.TryGetValue(coord, out SubChunkSlot slot) || slot.col == null || !slot.col.enabled) return;

            float baseX = coord.x * WorldTerrainConfig.ChunkSizeXZ;
            float baseY = coord.y * WorldTerrainConfig.SubChunkSizeY;
            float baseZ = coord.z * WorldTerrainConfig.ChunkSizeXZ;
            Vector3 originOffset = _floatingOrigin != null ? _floatingOrigin.WorldOriginOffset : Vector3.zero;
            Transform parent = _undergroundAccentsRoot != null ? _undergroundAccentsRoot : _chunkRoot;

            int spawnedHere = 0;
            const int maxPerSubChunk = 4;
            for (int probe = 0; probe < 12 && spawnedHere < maxPerSubChunk; probe++)
            {
                float fx = WorldDensitySampler.Hash01(coord.x, coord.y * 13 + probe, coord.z, _worldSeed + 8111);
                float fy = WorldDensitySampler.Hash01(coord.x * 7 + probe, coord.y, coord.z, _worldSeed + 8221);
                float fz = WorldDensitySampler.Hash01(coord.x, coord.y, coord.z * 11 + probe, _worldSeed + 8353);

                Vector3 worldSample = new Vector3(
                    baseX + 3f + fx * (WorldTerrainConfig.ChunkSizeXZ - 6f),
                    baseY + 3f + fy * (WorldTerrainConfig.SubChunkSizeY - 6f),
                    baseZ + 3f + fz * (WorldTerrainConfig.ChunkSizeXZ - 6f));
                if (worldSample.y > -5f || worldSample.y <= WorldTerrainConfig.BedrockY + 1.5f) continue;

                // Only attach veins inside or along natural cave pockets (air adjacent to solid rock)
                if (WorldDensitySampler.SampleBaseDensity(worldSample.x, worldSample.y, worldSample.z, _worldSeed) > 0f)
                {
                    continue;
                }

                if (!OreStratificationTable.SampleOreVeinAt(worldSample, _worldSeed, out UndergroundOreKind oreKind, out float richness))
                {
                    continue;
                }

                int prefabIdx = OreStratificationTable.GetPrefabIndexForOreKind(oreKind) % _undergroundOrePrefabs.Length;
                GameObject prefab = _undergroundOrePrefabs[prefabIdx];
                if (prefab == null) continue;

                Vector3 localSample = worldSample - originOffset;
                bool foundAnchor = false;
                Vector3 anchorPos = localSample;
                Vector3 anchorNormal = Vector3.up;

                for (int d = 0; d < OreProbeDirections.Length; d++)
                {
                    Vector3 dir = OreProbeDirections[(probe + d) % OreProbeDirections.Length];
                    if (slot.col.Raycast(new Ray(localSample, dir), out RaycastHit directHit, 6.5f))
                    {
                        anchorPos = directHit.point;
                        anchorNormal = directHit.normal;
                        foundAnchor = true;
                        break;
                    }
                }

                if (!foundAnchor) continue;
                Quaternion rot = Quaternion.FromToRotation(Vector3.up, anchorNormal) * Quaternion.Euler(0f, fx * 360f, 0f);
                Vector3 placePos = anchorPos - anchorNormal * 0.08f;
                GameObject go = Instantiate(prefab, placePos, rot);
                float scale = Mathf.Lerp(0.88f, 1.28f, richness);
                go.transform.localScale = Vector3.one * scale;
                if (parent != null) go.transform.SetParent(parent, worldPositionStays: true);
                TrackOreObject(coord, go);
                spawnedHere++;
            }

            if (spawnedHere > 0)
            {
                _spawnedOreCount[coord] = spawnedHere;
            }
        }

        private void TrySpawnUndergroundAccent(Vector3 worldCenter, Vector3 localCenter)
        {
            if (worldCenter.y > -5f || _undergroundOrePrefabs == null || _undergroundOrePrefabs.Length == 0) return;
            var subKey = new Vector3Int(
                Mathf.FloorToInt(worldCenter.x / WorldTerrainConfig.ChunkSizeXZ),
                Mathf.FloorToInt(worldCenter.y / WorldTerrainConfig.SubChunkSizeY),
                Mathf.FloorToInt(worldCenter.z / WorldTerrainConfig.ChunkSizeXZ));

            _spawnedOreCount.TryGetValue(subKey, out int existing);
            if (existing >= 4) return;

            int prefabIdx;
            if (OreStratificationTable.SampleOreVeinAt(worldCenter, _worldSeed, out UndergroundOreKind veinKind, out float richness))
            {
                prefabIdx = OreStratificationTable.GetPrefabIndexForOreKind(veinKind) % _undergroundOrePrefabs.Length;
            }
            else
            {
                float roll = WorldDensitySampler.Hash01(Mathf.FloorToInt(worldCenter.x), Mathf.FloorToInt(worldCenter.y), Mathf.FloorToInt(worldCenter.z), _worldSeed + 7717);
                if (roll > OreStratificationTable.GetRarityChanceForDepth(worldCenter.y)) return;
                int tier = OreStratificationTable.GetTierIndexForDepth(worldCenter.y);
                int maxIdx = tier <= 0 ? 2 : (tier == 1 ? 4 : _undergroundOrePrefabs.Length);
                int minIdx = tier >= 3 ? 4 : (tier == 2 ? 2 : 0);
                int span = Mathf.Max(1, Mathf.Min(maxIdx, _undergroundOrePrefabs.Length) - Mathf.Min(minIdx, _undergroundOrePrefabs.Length - 1));
                prefabIdx = Mathf.Min(_undergroundOrePrefabs.Length - 1, minIdx + (Mathf.Abs(Mathf.FloorToInt(worldCenter.x * 3f + worldCenter.y * 7f + worldCenter.z * 5f)) % span));
                richness = 0.5f;
            }

            GameObject prefab = _undergroundOrePrefabs[prefabIdx];
            if (prefab == null) return;

            float latAng = WorldDensitySampler.Hash01(Mathf.FloorToInt(worldCenter.z), Mathf.FloorToInt(worldCenter.x), existing, _worldSeed + 6029) * Mathf.PI * 2f;
            float latDist = 1.25f + 0.65f * richness;
            Vector3 localOffsetPos = localCenter + new Vector3(Mathf.Cos(latAng) * latDist, 0f, Mathf.Sin(latAng) * latDist);

            Vector3 spawnPos = localOffsetPos + Vector3.down * 1.15f;
            Vector3 surfaceNormal = Vector3.up;
            int hitCount = Physics.RaycastNonAlloc(new Ray(localOffsetPos + Vector3.up * 1.2f, Vector3.down), AccentFloorHits, 6.0f, ~0, QueryTriggerInteraction.Ignore);
            float bestFloorY = float.NegativeInfinity;
            for (int h = 0; h < hitCount; h++)
            {
                if (AccentFloorHits[h].collider == null || AccentFloorHits[h].collider.GetComponent<TerrainChunkMarker>() == null) continue;
                if (AccentFloorHits[h].point.y > bestFloorY)
                {
                    bestFloorY = AccentFloorHits[h].point.y;
                    surfaceNormal = AccentFloorHits[h].normal;
                }
            }
            if (bestFloorY > float.NegativeInfinity)
            {
                spawnPos = new Vector3(localOffsetPos.x, bestFloorY - 0.08f, localOffsetPos.z);
            }

            Transform parent = _undergroundAccentsRoot != null ? _undergroundAccentsRoot : _chunkRoot;
            Quaternion rot = Quaternion.FromToRotation(Vector3.up, surfaceNormal) * Quaternion.Euler(0f, latAng * Mathf.Rad2Deg, 0f);
            GameObject go = Instantiate(prefab, spawnPos, rot);
            if (parent != null) go.transform.SetParent(parent, worldPositionStays: true);
            TrackOreObject(subKey, go);
            _spawnedOreCount[subKey] = existing + 1;
        }

        public bool ForceSpawnGroundedUndergroundOreForTest(Vector3 localCenter, int prefabIndex = 1)
        {
            if (_undergroundOrePrefabs == null || _undergroundOrePrefabs.Length == 0) return false;
            int idx = Mathf.Clamp(prefabIndex, 0, _undergroundOrePrefabs.Length - 1);
            GameObject prefab = _undergroundOrePrefabs[idx];
            if (prefab == null) return false;

            Physics.SyncTransforms();
            Vector3 spawnPos = localCenter + Vector3.down * 1.2f;
            int hitCount = Physics.RaycastNonAlloc(new Ray(localCenter + Vector3.up * 1.6f, Vector3.down), AccentFloorHits, 8.0f, ~0, QueryTriggerInteraction.Ignore);
            float bestFloorY = float.NegativeInfinity;
            for (int h = 0; h < hitCount; h++)
            {
                if (AccentFloorHits[h].collider == null || AccentFloorHits[h].collider.GetComponent<TerrainChunkMarker>() == null) continue;
                if (AccentFloorHits[h].point.y > bestFloorY) bestFloorY = AccentFloorHits[h].point.y;
            }
            if (bestFloorY > float.NegativeInfinity)
            {
                spawnPos = new Vector3(localCenter.x, bestFloorY - 0.06f, localCenter.z);
            }

            Transform parent = _undergroundAccentsRoot != null ? _undergroundAccentsRoot : _chunkRoot;
            GameObject go = Instantiate(prefab, spawnPos, Quaternion.identity);
            if (parent != null) go.transform.SetParent(parent, worldPositionStays: true);
            return bestFloorY > float.NegativeInfinity;
        }

        private void HandleOriginShifted(Vector3 localDelta)
        {
            if (_chunkRoot != null)
            {
                _chunkRoot.position = _floatingOrigin != null ? -_floatingOrigin.WorldOriginOffset : Vector3.zero;
            }
            if (_oceanTransform != null) _oceanTransform.position += localDelta;
        }

        private void RefreshStreamingTargets(Vector3 localPos)
        {
            Vector3 wPos = ToWorldPosition(localPos);
            Vector2Int cXZ = WorldToChunkXZ(wPos);
            _lastPlayerChunkXZ = cXZ;

            _removeDetScratch.Clear();
            foreach (var kv in _activeDetailed)
            {
                if (Mathf.Abs(kv.Key.x - cXZ.x) > _detailedRadiusChunks + 1 ||
                    Mathf.Abs(kv.Key.z - cXZ.y) > _detailedRadiusChunks + 1)
                {
                    _removeDetScratch.Add(kv.Key);
                }
            }
            for (int i = 0; i < _removeDetScratch.Count; i++)
            {
                Vector3Int k = _removeDetScratch[i];
                SubChunkSlot s = _activeDetailed[k];
                if (_bakeJobSlot == s) { _bakeJobHandle.Complete(); _bakeJobInFlight = false; _bakeJobSlot = null; }
                ReleaseOreVeinsForSubChunk(k);
                RecycleDetailed(s);
                _activeDetailed.Remove(k);
            }

            _removeLodScratch.Clear();
            foreach (var kv in _activeLod)
            {
                if (Mathf.Abs(kv.Key.x - cXZ.x) > _lodRadiusChunks + 1 ||
                    Mathf.Abs(kv.Key.y - cXZ.y) > _lodRadiusChunks + 1 ||
                    IsInsideDetailedXZ(kv.Key, cXZ))
                {
                    _removeLodScratch.Add(kv.Key);
                }
            }
            for (int i = 0; i < _removeLodScratch.Count; i++)
            {
                Vector2Int k = _removeLodScratch[i];
                RecycleLod(_activeLod[k]);
                _activeLod.Remove(k);
            }

            int curSubY = Mathf.Clamp(Mathf.FloorToInt(wPos.y / WorldTerrainConfig.SubChunkSizeY), WorldTerrainConfig.MinSubChunkY, WorldTerrainConfig.MaxSubChunkY);
            for (int dz = -_detailedRadiusChunks; dz <= _detailedRadiusChunks; dz++)
            {
                for (int dx = -_detailedRadiusChunks; dx <= _detailedRadiusChunks; dx++)
                {
                    int cx = cXZ.x + dx;
                    int cz = cXZ.y + dz;
                    float surfH = WorldDensitySampler.SampleSurfaceHeight(cx * 32f + 16f, cz * 32f + 16f, _worldSeed);
                    int surfSubY = Mathf.Clamp(Mathf.FloorToInt(surfH / WorldTerrainConfig.SubChunkSizeY), WorldTerrainConfig.MinSubChunkY, WorldTerrainConfig.MaxSubChunkY);

                    int minY = Mathf.Max(WorldTerrainConfig.MinSubChunkY, Mathf.Min(surfSubY - 1, curSubY - 1));
                    int maxY = Mathf.Min(WorldTerrainConfig.MaxSubChunkY, Mathf.Max(surfSubY + 1, curSubY + 1));
                    for (int cy = minY; cy <= maxY; cy++)
                    {
                        var key = new Vector3Int(cx, cy, cz);
                        if (!_activeDetailed.ContainsKey(key) && _detailedQueuedSet.Add(key))
                        {
                            _pendingDetailed.Add(key);
                        }
                    }
                }
            }

            for (int dz = -_lodRadiusChunks; dz <= _lodRadiusChunks; dz++)
            {
                for (int dx = -_lodRadiusChunks; dx <= _lodRadiusChunks; dx++)
                {
                    if (Mathf.Abs(dx) <= _detailedRadiusChunks && Mathf.Abs(dz) <= _detailedRadiusChunks) continue;
                    var lk = new Vector2Int(cXZ.x + dx, cXZ.y + dz);
                    if (!_activeLod.ContainsKey(lk) && _lodQueuedSet.Add(lk))
                    {
                        _lodQueue.Enqueue(lk);
                    }
                }
            }
        }

        private bool IsInsideDetailedXZ(Vector2Int chunkXZ, Vector2Int centerXZ)
        {
            return Mathf.Abs(chunkXZ.x - centerXZ.x) <= _detailedRadiusChunks &&
                   Mathf.Abs(chunkXZ.y - centerXZ.y) <= _detailedRadiusChunks;
        }

        private static Vector2Int WorldToChunkXZ(Vector3 worldPos)
        {
            return new Vector2Int(
                Mathf.FloorToInt(worldPos.x / WorldTerrainConfig.ChunkSizeXZ),
                Mathf.FloorToInt(worldPos.z / WorldTerrainConfig.ChunkSizeXZ));
        }

        private float EvaluateActiveBucket(Vector3 worldPos)
        {
            return VoxelEditStore.EvaluateDelta(worldPos, _activeEditBucket);
        }

        private void BuildAndAttachDetailedSync(Vector3Int coord)
        {
            _activeEditBucket = _editStore.GetOpsForSubChunk(coord);
            MarchingCubesMesher.BuildSubChunk(coord, _worldSeed, _activeEditBucket != null ? _editDeltaDelegate : null, _scratch, out bool hasGeom);
            if (!hasGeom) return;

            SubChunkSlot slot = ObtainDetailedSlot();
            slot.coord = coord;
            slot.marker.SubChunkCoord = coord;
            slot.go.transform.localPosition = new Vector3(
                coord.x * WorldTerrainConfig.ChunkSizeXZ,
                coord.y * WorldTerrainConfig.SubChunkSizeY,
                coord.z * WorldTerrainConfig.ChunkSizeXZ);
            slot.go.name = $"Chunk_{coord.x}_{coord.y}_{coord.z}";

            slot.mesh.Clear();
            slot.mesh.SetVertices(_scratch.Vertices);
            slot.mesh.SetNormals(_scratch.Normals);
            slot.mesh.SetTriangles(_scratch.Triangles, 0, true);
            slot.mesh.RecalculateBounds();

            slot.mf.sharedMesh = slot.mesh;
            slot.go.SetActive(true);
            slot.col.enabled = false;
            slot.col.sharedMesh = null;
            slot.col.sharedMesh = slot.mesh;
            slot.col.enabled = true;
            _activeDetailed[coord] = slot;
            if (coord.y < 0)
            {
                PopulateSubChunkOreVeins(coord);
            }
        }

        private void BuildAndAttachLod(Vector2Int lodCoord)
        {
            MarchingCubesMesher.BuildLodSurfaceChunk(lodCoord.x, lodCoord.y, _worldSeed, WorldTerrainConfig.ChunkSizeXZ, gridRes: 4, skirtDepth: 22f, _scratch);
            LodChunkSlot slot = ObtainLodSlot();
            slot.coord = lodCoord;
            slot.go.transform.localPosition = new Vector3(
                lodCoord.x * WorldTerrainConfig.ChunkSizeXZ,
                0f,
                lodCoord.y * WorldTerrainConfig.ChunkSizeXZ);
            slot.go.name = $"Lod_{lodCoord.x}_{lodCoord.y}";

            slot.mesh.Clear(false);
            slot.mesh.SetVertices(_scratch.Vertices);
            slot.mesh.SetNormals(_scratch.Normals);
            slot.mesh.SetTriangles(_scratch.Triangles, 0, true);
            slot.mesh.RecalculateBounds();

            slot.mf.sharedMesh = slot.mesh;
            slot.go.SetActive(true);
            _activeLod[lodCoord] = slot;
        }

        private SubChunkSlot ObtainDetailedSlot()
        {
            if (_detailedPool.Count > 0) return _detailedPool.Pop();
            var go = new GameObject("Chunk_Pooled");
            go.transform.SetParent(_chunkRoot, false);
            var mf = go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _terrainMaterial;
            mr.shadowCastingMode = ShadowCastingMode.On;
            mr.receiveShadows = true;
            var col = go.AddComponent<MeshCollider>();
            var marker = go.AddComponent<TerrainChunkMarker>();
            var mesh = new Mesh { name = "MC_SubChunk" };
            mesh.MarkDynamic();
            return new SubChunkSlot { go = go, mf = mf, mr = mr, col = col, marker = marker, mesh = mesh };
        }

        private LodChunkSlot ObtainLodSlot()
        {
            if (_lodPool.Count > 0) return _lodPool.Pop();
            var go = new GameObject("Lod_Pooled");
            go.transform.SetParent(_chunkRoot, false);
            var mf = go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _terrainMaterial;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = true;
            var mesh = new Mesh { name = "LOD_Chunk" };
            mesh.MarkDynamic();
            return new LodChunkSlot { go = go, mf = mf, mr = mr, mesh = mesh };
        }

        private void RecycleDetailed(SubChunkSlot slot)
        {
            slot.go.SetActive(false);
            slot.col.sharedMesh = null;
            _detailedPool.Push(slot);
        }

        private void RecycleLod(LodChunkSlot slot)
        {
            slot.go.SetActive(false);
            _lodPool.Push(slot);
        }

        private void ClearAllActiveChunks()
        {
            CompleteAllInFlightJobs();
            ClearAllTrackedOreVeins();
            foreach (var kv in _activeDetailed) RecycleDetailed(kv.Value);
            _activeDetailed.Clear();
            foreach (var kv in _activeLod) RecycleLod(kv.Value);
            _activeLod.Clear();
            _pendingDetailed.Clear();
            _detailedQueuedSet.Clear();
            _lodQueue.Clear();
            _lodQueuedSet.Clear();
            if (_chunkRoot != null) _chunkRoot.localPosition = Vector3.zero;
        }
    }
}
