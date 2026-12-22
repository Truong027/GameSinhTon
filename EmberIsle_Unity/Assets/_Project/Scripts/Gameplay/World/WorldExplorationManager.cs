using System;
using System.Collections.Generic;
using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Gameplay
{
    public sealed class WorldExplorationManager : MonoBehaviour
    {
        [SerializeField] private StringEventChannelSO _toastChannel;

        private readonly HashSet<RegionId> _discoveredRegions = new HashSet<RegionId>();
        private readonly Dictionary<string, Vector3> _canonicalLandmarkPositions = new Dictionary<string, Vector3>();
        private static readonly string[] RelocatedLandmarkNames =
        {
            "Landmark_RadioTower",
            "RadioTower_BeaconLight",
            "CoastalRadio_Transceiver",
            "AncientConduit_Shrine",
            "CalderaTablet_Relic",
            "Caldera_MagmaGlowLight",
            "Landmark_ShipwreckHull",
            "ShipwreckLog_Relic",
            "Landmark_StoneBridge",
            "Build_Campfire",
            "Build_CookingPot",
            "CastawayJournal_Relic"
        };

        private PlayerSurvivalController _player;
        private PlayerInputReader _input;
        private GameSessionManager _session;
        private WorldChunkManager _chunkManager;
        private FloatingOriginManager _floatingOrigin;
        private ISfxService _sfx;
        private float _checkTimer;

        public RegionId CurrentRegion { get; private set; } = RegionId.CastawayCove;
        public OpenWorldBiome CurrentBiome { get; private set; } = OpenWorldBiome.TropicalCoast;
        public bool IsMapOpen { get; private set; }
        public int DiscoveredCount => _discoveredRegions.Count;
        public WorldLandmarkInfo[] ActiveLandmarks { get; private set; }
        public WorldLandmarkInfo[] OuterPois { get; private set; }

        public event Action<IslandRegionInfo> OnRegionDiscovered;
        public event Action<IslandRegionInfo> OnRegionChanged;
        public event Action<OpenWorldBiome> OnBiomeChanged;
        public event Action<int> OnSeedRefreshed;
        public event Action<bool> OnMapToggled;

        public void Configure(StringEventChannelSO toastChannel)
        {
            _toastChannel = toastChannel;
        }

        private void Awake()
        {
            _player = FindAnyObjectByType<PlayerSurvivalController>();
            _input = FindAnyObjectByType<PlayerInputReader>();
            _session = FindAnyObjectByType<GameSessionManager>();
            _chunkManager = FindAnyObjectByType<WorldChunkManager>();
            _floatingOrigin = FindAnyObjectByType<FloatingOriginManager>();
            _sfx = FindAnyObjectByType<AudioManager>();
            _discoveredRegions.Add(RegionId.CastawayCove);
            CacheCanonicalLandmarkPositions();
        }

        private void OnEnable()
        {
            if (_chunkManager != null) _chunkManager.OnWorldSeedChanged += RefreshForSeed;
        }

        private void OnDisable()
        {
            if (_chunkManager != null) _chunkManager.OnWorldSeedChanged -= RefreshForSeed;
        }

        private void Start()
        {
            int seed = _chunkManager != null ? _chunkManager.WorldSeed : WorldTerrainConfig.CanonicalSeed;
            RefreshForSeed(seed);
            if (_player != null)
            {
                Vector3 wPos = ToWorldPosition(_player.transform.position);
                IslandRegionInfo initial = WorldLandmarkRegistry.GetRegionAt(wPos, seed, ActiveLandmarks);
                CurrentRegion = initial.id;
                CurrentBiome = BiomeFieldSampler.Sample(wPos.x, wPos.z, seed).biome;
                _discoveredRegions.Add(initial.id);
                OnRegionChanged?.Invoke(initial);
                OnBiomeChanged?.Invoke(CurrentBiome);
            }
        }

        private Vector3 ToWorldPosition(Vector3 localPos)
        {
            return _floatingOrigin != null ? _floatingOrigin.ToWorldPosition(localPos) : localPos;
        }

        private void Update()
        {
            if (_input != null && _input.ToggleMapPressed)
            {
                bool blockedByMenu = _session != null && (_session.IsModeMenuOpen || _session.IsInventoryOpen);
                if (!blockedByMenu)
                {
                    SetMapOpen(!IsMapOpen);
                }
            }

            _checkTimer += Time.deltaTime;
            if (_checkTimer >= 0.25f && _player != null)
            {
                _checkTimer = 0f;
                int seed = _chunkManager != null ? _chunkManager.WorldSeed : WorldTerrainConfig.CanonicalSeed;
                Vector3 wPos = ToWorldPosition(_player.transform.position);

                OpenWorldBiome biome = BiomeFieldSampler.Sample(wPos.x, wPos.z, seed).biome;
                if (biome != CurrentBiome)
                {
                    CurrentBiome = biome;
                    OnBiomeChanged?.Invoke(biome);
                }

                IslandRegionInfo info = WorldLandmarkRegistry.GetRegionAt(wPos, seed, ActiveLandmarks);
                if (info.id != CurrentRegion)
                {
                    CurrentRegion = info.id;
                    OnRegionChanged?.Invoke(info);
                    if (_discoveredRegions.Add(info.id))
                    {
                        _sfx?.PlayUiSfx(SfxKind.RegionDiscover, 0.72f);
                        OnRegionDiscovered?.Invoke(info);
                        _toastChannel?.Raise($"Region Discovered: {info.displayName}");
                    }
                }
            }
        }

        public void RefreshForSeed(int seed)
        {
            int effectiveSeed = seed != 0 ? seed : WorldTerrainConfig.CanonicalSeed;
            ActiveLandmarks = WorldLandmarkRegistry.ResolveForSeed(effectiveSeed);
            OuterPois = WorldLandmarkRegistry.GetOuterWorldPois(effectiveSeed);
            RelocateSeededLandmarks(effectiveSeed);
            OnSeedRefreshed?.Invoke(effectiveSeed);
        }

        private void CacheCanonicalLandmarkPositions()
        {
            _canonicalLandmarkPositions.Clear();
            for (int i = 0; i < RelocatedLandmarkNames.Length; i++)
            {
                string n = RelocatedLandmarkNames[i];
                GameObject go = GameObject.Find(n);
                if (go != null)
                {
                    _canonicalLandmarkPositions[n] = go.transform.localPosition;
                }
            }
        }

        private void RelocateSeededLandmarks(int seed)
        {
            if (ActiveLandmarks == null || ActiveLandmarks.Length == 0) return;

            if (seed == WorldTerrainConfig.CanonicalSeed)
            {
                foreach (var kv in _canonicalLandmarkPositions)
                {
                    GameObject go = GameObject.Find(kv.Key);
                    if (go != null) go.transform.localPosition = kv.Value;
                }
                return;
            }

            Vector3 origin = _floatingOrigin != null ? _floatingOrigin.WorldOriginOffset : Vector3.zero;
            WorldLandmarkInfo GetLandmark(RegionId id)
            {
                for (int i = 0; i < ActiveLandmarks.Length; i++)
                {
                    if (ActiveLandmarks[i].regionId == id) return ActiveLandmarks[i];
                }
                return ActiveLandmarks[0];
            }

            void MoveObj(string name, Vector2 targetXZ, Vector2 canonicalOffsetXZ, float extraY = 0f)
            {
                GameObject go = GameObject.Find(name);
                if (go == null) return;
                float wx = targetXZ.x + canonicalOffsetXZ.x;
                float wz = targetXZ.y + canonicalOffsetXZ.y;
                float wy = WorldDensitySampler.SampleSurfaceHeight(wx, wz, seed) + extraY;
                go.transform.position = new Vector3(wx - origin.x, wy - origin.y, wz - origin.z);
            }

            WorldLandmarkInfo signal = GetLandmark(RegionId.SignalCliffs);
            MoveObj("Landmark_RadioTower", signal.worldXZ, Vector2.zero);
            MoveObj("RadioTower_BeaconLight", signal.worldXZ, Vector2.zero, 21.0f);
            MoveObj("CoastalRadio_Transceiver", signal.worldXZ, new Vector2(2.2f, -1.5f), 0.25f);

            WorldLandmarkInfo caldera = GetLandmark(RegionId.AshenCaldera);
            MoveObj("AncientConduit_Shrine", caldera.worldXZ, Vector2.zero);
            MoveObj("CalderaTablet_Relic", caldera.worldXZ, new Vector2(8f, -7f), 0.25f);
            MoveObj("Caldera_MagmaGlowLight", caldera.worldXZ, Vector2.zero, 2.5f);

            WorldLandmarkInfo reef = GetLandmark(RegionId.ShipwreckReef);
            MoveObj("Landmark_ShipwreckHull", reef.worldXZ, new Vector2(1f, -2f), -0.2f);
            MoveObj("ShipwreckLog_Relic", reef.worldXZ, new Vector2(-3f, 1f), 0.25f);

            WorldLandmarkInfo lagoon = GetLandmark(RegionId.EmeraldLagoon);
            MoveObj("Landmark_StoneBridge", lagoon.worldXZ, new Vector2(10f, -8f));

            if (WorldTerrainConfig.IsFreeProcedural(seed))
            {
                WorldLandmarkInfo cove = GetLandmark(RegionId.CastawayCove);
                MoveObj("Build_Campfire", cove.worldXZ, new Vector2(3.5f, 3.0f), -0.02f);
                MoveObj("Build_CookingPot", cove.worldXZ, new Vector2(1.4f, 5.2f), -0.02f);
                MoveObj("CastawayJournal_Relic", cove.worldXZ, new Vector2(-2.8f, 2.0f), 0.25f);
            }
        }

        public void SetMapOpen(bool open)
        {
            if (IsMapOpen == open) return;
            IsMapOpen = open;
            OnMapToggled?.Invoke(IsMapOpen);
        }

        public bool IsRegionDiscovered(RegionId id) => _discoveredRegions.Contains(id);

        public List<int> GetDiscoveredRegionIds()
        {
            var list = new List<int>(_discoveredRegions.Count);
            foreach (RegionId r in _discoveredRegions) list.Add((int)r);
            return list;
        }

        public void SetDiscoveredRegions(List<int> regionIds)
        {
            _discoveredRegions.Clear();
            _discoveredRegions.Add(RegionId.CastawayCove);
            if (regionIds != null)
            {
                for (int i = 0; i < regionIds.Count; i++)
                {
                    if (Enum.IsDefined(typeof(RegionId), regionIds[i]))
                    {
                        _discoveredRegions.Add((RegionId)regionIds[i]);
                    }
                }
            }
            if (_player != null)
            {
                int seed = _chunkManager != null ? _chunkManager.WorldSeed : WorldTerrainConfig.CanonicalSeed;
                Vector3 wPos = ToWorldPosition(_player.transform.position);
                IslandRegionInfo info = WorldLandmarkRegistry.GetRegionAt(wPos, seed, ActiveLandmarks);
                CurrentRegion = info.id;
                CurrentBiome = BiomeFieldSampler.Sample(wPos.x, wPos.z, seed).biome;
                OnRegionChanged?.Invoke(info);
                OnBiomeChanged?.Invoke(CurrentBiome);
            }
        }
    }
}
