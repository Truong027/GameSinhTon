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
        private PlayerSurvivalController _player;
        private PlayerInputReader _input;
        private GameSessionManager _session;
        private ISfxService _sfx;
        private float _checkTimer;

        public RegionId CurrentRegion { get; private set; } = RegionId.CastawayCove;
        public bool IsMapOpen { get; private set; }
        public int DiscoveredCount => _discoveredRegions.Count;

        public event Action<IslandRegionInfo> OnRegionDiscovered;
        public event Action<IslandRegionInfo> OnRegionChanged;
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
            _sfx = FindAnyObjectByType<AudioManager>();
            _discoveredRegions.Add(RegionId.CastawayCove);
        }

        private void Start()
        {
            if (_player != null)
            {
                IslandRegionInfo initial = IslandRegionCatalog.GetRegionAt(_player.transform.position);
                CurrentRegion = initial.id;
                _discoveredRegions.Add(initial.id);
                OnRegionChanged?.Invoke(initial);
            }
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
                IslandRegionInfo info = IslandRegionCatalog.GetRegionAt(_player.transform.position);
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
                IslandRegionInfo info = IslandRegionCatalog.GetRegionAt(_player.transform.position);
                CurrentRegion = info.id;
                OnRegionChanged?.Invoke(info);
            }
        }
    }
}
