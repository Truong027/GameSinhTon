using System.Collections.Generic;
using System.IO;
using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Gameplay
{
    public sealed class SaveLoadManager : MonoBehaviour
    {
        [SerializeField] private ItemDataSO[] _allItems;
        [SerializeField] private StringEventChannelSO _toastChannel;
        [SerializeField] private GameObject _woodenRaftPrefab;
        [SerializeField] private GameObject _explorerSailboatPrefab;

        private PlayerInputReader _input;
        private GameSessionManager _session;
        private PlayerSurvivalController _player;
        private FirstPersonController _fps;
        private DayNightController _dayNight;
        private WeatherController _weather;
        private WorldExplorationManager _exploration;
        private BaseBuildingController _building;
        private WorldChunkManager _chunkManager;
        private ChunkVegetationStreamer _vegStreamer;
        private FloatingOriginManager _floatingOrigin;
        private ISfxService _sfx;
        private Dictionary<string, ItemDataSO> _itemLookup;

        public string SavePath => Path.Combine(Application.persistentDataPath, "emberisle_save.json");
        public bool HasSaveFile => File.Exists(SavePath);

        public void Configure(ItemDataSO[] allItems, StringEventChannelSO toastChannel, GameObject woodenRaftPrefab = null, GameObject explorerSailboatPrefab = null)
        {
            _allItems = allItems;
            _toastChannel = toastChannel;
            _woodenRaftPrefab = woodenRaftPrefab;
            _explorerSailboatPrefab = explorerSailboatPrefab;
            RebuildItemLookup();
        }

        private void Awake()
        {
            _input = FindAnyObjectByType<PlayerInputReader>();
            _session = FindAnyObjectByType<GameSessionManager>();
            _player = FindAnyObjectByType<PlayerSurvivalController>();
            _fps = FindAnyObjectByType<FirstPersonController>();
            _dayNight = FindAnyObjectByType<DayNightController>();
            _weather = FindAnyObjectByType<WeatherController>();
            _exploration = FindAnyObjectByType<WorldExplorationManager>();
            _building = FindAnyObjectByType<BaseBuildingController>();
            _chunkManager = FindAnyObjectByType<WorldChunkManager>();
            _vegStreamer = FindAnyObjectByType<ChunkVegetationStreamer>();
            _floatingOrigin = FindAnyObjectByType<FloatingOriginManager>();
            _sfx = FindAnyObjectByType<AudioManager>();
            RebuildItemLookup();
        }

        private void RebuildItemLookup()
        {
            _itemLookup = new Dictionary<string, ItemDataSO>();
            if (_allItems == null) return;
            for (int i = 0; i < _allItems.Length; i++)
            {
                if (_allItems[i] != null && !string.IsNullOrEmpty(_allItems[i].itemId))
                {
                    _itemLookup[_allItems[i].itemId] = _allItems[i];
                }
            }
        }

        private void Update()
        {
            if (_input == null) return;
            if (_input.QuickSavePressed)
            {
                SaveGame();
            }
            else if (_input.QuickLoadPressed)
            {
                LoadGame();
            }
        }

        public bool SaveGame()
        {
            if (_player == null) return false;

            Vector3 wPlayerPos = _floatingOrigin != null ? _floatingOrigin.ToWorldPosition(_player.transform.position) : _player.transform.position;
            Vector3 wRespawnPos = _floatingOrigin != null ? _floatingOrigin.ToWorldPosition(_player.RespawnPoint) : _player.RespawnPoint;
            var data = new EmberIsleSaveData
            {
                worldSeed = _chunkManager != null ? _chunkManager.WorldSeed : WorldTerrainConfig.CanonicalSeed,
                modeIndex = _session != null ? _session.ActiveModeIndex : 0,
                dayCount = _dayNight != null ? _dayNight.CurrentDay : 1,
                normalizedTime = _dayNight != null ? _dayNight.NormalizedTime : 0.34f,
                weatherState = _weather != null ? (int)_weather.CurrentWeather : 0,
                playerPosition = wPlayerPos,
                playerYaw = _fps != null ? _fps.YawDegrees : 0f,
                respawnPoint = wRespawnPos,
                hp = _player.Vitals.Hp,
                stamina = _player.Vitals.Stamina,
                thirst = _player.Vitals.Thirst,
                warmth = _player.Vitals.Warmth,
                restedSeconds = _player.Vitals.RestedRemainingSeconds,
                selectedHotbarIndex = _player.SelectedHotbarIndex,
                hasCreatedCharacter = _session != null && _session.HasCreatedCharacter,
                survivorName = _session != null ? _session.ActiveAppearance.survivorName : "Castaway",
                bodyPreset = _session != null ? _session.ActiveAppearance.bodyPreset : 0,
                hairStyle = _session != null ? _session.ActiveAppearance.hairStyle : 0,
                hairColorIndex = _session != null ? _session.ActiveAppearance.hairColorIndex : 1,
                skinToneIndex = _session != null ? _session.ActiveAppearance.skinToneIndex : 2,
                eyeColorIndex = _session != null ? _session.ActiveAppearance.eyeColorIndex : 0,
                facialHairIndex = _session != null ? _session.ActiveAppearance.facialHairIndex : 0,
                accessoryIndex = _session != null ? _session.ActiveAppearance.accessoryIndex : 0,
                outfitIndex = _session != null ? _session.ActiveAppearance.outfitIndex : 0
            };

            for (int i = 0; i < _player.Inventory.SlotCount; i++)
            {
                ItemStack s = _player.Inventory.GetSlot(i);
                data.inventorySlots.Add(new SavedSlotData
                {
                    itemId = s.IsEmpty ? string.Empty : s.item.itemId,
                    count = s.IsEmpty ? 0 : s.count,
                    durability = s.IsEmpty ? 0f : s.durability
                });
            }

            if (_exploration != null)
            {
                data.discoveredRegions = _exploration.GetDiscoveredRegionIds();
            }

            PlacedBuildPieceMarker[] placed = FindObjectsByType<PlacedBuildPieceMarker>();
            for (int i = 0; i < placed.Length; i++)
            {
                if (placed[i] == null || string.IsNullOrEmpty(placed[i].pieceId)) continue;
                Vector3 wBuildPos = _floatingOrigin != null ? _floatingOrigin.ToWorldPosition(placed[i].transform.position) : placed[i].transform.position;
                data.placedBuildings.Add(new SavedBuildData
                {
                    pieceId = placed[i].pieceId,
                    position = wBuildPos,
                    rotation = placed[i].transform.rotation
                });
            }

            if (_chunkManager != null)
            {
                _chunkManager.ExportVoxelEdits(data.voxelEdits);
            }
            if (_vegStreamer != null)
            {
                _vegStreamer.ExportHarvestedHashes(data.harvestedNodeHashes);
                _vegStreamer.ExportHarvestedFoliageHashes(data.harvestedFoliageHashes);
            }

            for (int i = 0; i < StorageChestStation.AllChests.Count; i++)
            {
                StorageChestStation ch = StorageChestStation.AllChests[i];
                if (ch == null || ch.IsOwnedByBoat) continue;
                Vector3 wPos = _floatingOrigin != null ? _floatingOrigin.ToWorldPosition(ch.transform.position) : ch.transform.position;
                var scd = new SavedChestData
                {
                    chestKey = ch.GetPersistenceKey(_floatingOrigin),
                    worldPosition = wPos,
                    slotCount = ch.SlotCount
                };
                ch.Model.ExportSlots(scd.slots);
                data.savedChests.Add(scd);
            }

            for (int i = 0; i < BoatController.AllBoats.Count; i++)
            {
                BoatController b = BoatController.AllBoats[i];
                if (b == null) continue;
                Vector3 wPos = _floatingOrigin != null ? _floatingOrigin.ToWorldPosition(b.transform.position) : b.transform.position;
                var sbd = new SavedBoatData
                {
                    boatKind = (int)b.Kind,
                    boatId = b.BoatId,
                    worldPosition = wPos,
                    rotation = b.transform.rotation,
                    bowTorchLit = b.IsBowTorchLit
                };
                if (b.BoatChest != null)
                {
                    b.BoatChest.Model.ExportSlots(sbd.chestSlots);
                }
                data.placedBoats.Add(sbd);
            }

            string json = JsonUtility.ToJson(data, true);
            File.WriteAllText(SavePath, json);
            _sfx?.PlayUiSfx(SfxKind.CraftChime, 0.7f);
            _toastChannel?.Raise("Progress Saved (F6)");
            return true;
        }

        public bool LoadGame()
        {
            if (!HasSaveFile || _player == null)
            {
                _toastChannel?.Raise("No saved game found yet. Press [F6] to save.");
                return false;
            }

            string json = File.ReadAllText(SavePath);
            EmberIsleSaveData data = JsonUtility.FromJson<EmberIsleSaveData>(json);
            if (data == null) return false;

            if (_itemLookup == null || _itemLookup.Count == 0) RebuildItemLookup();

            _session?.SetModeSilent(data.modeIndex);
            _dayNight?.RestoreTime(data.dayCount, data.normalizedTime);
            if (_weather != null && System.Enum.IsDefined(typeof(WeatherState), data.weatherState))
            {
                _weather.SetWeatherImmediate((WeatherState)data.weatherState);
            }

            if (_chunkManager != null)
            {
                int seed = data.worldSeed != 0 ? data.worldSeed : WorldTerrainConfig.CanonicalSeed;
                _chunkManager.RestoreWorld(seed, data.voxelEdits);
                _vegStreamer?.ResetForSeed(seed, data.harvestedNodeHashes, data.harvestedFoliageHashes);
                _exploration?.RefreshForSeed(seed);
            }

            Vector3 targetLocalPlayer = _floatingOrigin != null ? _floatingOrigin.ToLocalPosition(data.playerPosition) : data.playerPosition;
            if (_fps != null)
            {
                _fps.TeleportTo(targetLocalPlayer);
                _fps.SetYaw(data.playerYaw);
            }
            else
            {
                _player.transform.position = targetLocalPlayer;
            }

            Vector3 targetLocalRespawn = _floatingOrigin != null ? _floatingOrigin.ToLocalPosition(data.respawnPoint) : data.respawnPoint;
            _player.RestoreLoadedState(
                targetLocalRespawn,
                data.hp,
                data.stamina,
                data.thirst,
                data.warmth,
                data.selectedHotbarIndex,
                data.inventorySlots,
                _itemLookup);

            _exploration?.SetDiscoveredRegions(data.discoveredRegions);
            _building?.ClearAndRestorePlacedPieces(data.placedBuildings);

            // Restore non-boat Storage Chest contents
            if (data.savedChests != null && data.savedChests.Count > 0)
            {
                for (int i = 0; i < StorageChestStation.AllChests.Count; i++)
                {
                    StorageChestStation ch = StorageChestStation.AllChests[i];
                    if (ch == null || ch.IsOwnedByBoat) continue;
                    string key = ch.GetPersistenceKey(_floatingOrigin);
                    for (int k = 0; k < data.savedChests.Count; k++)
                    {
                        SavedChestData scd = data.savedChests[k];
                        if (scd == null) continue;
                        bool matchKey = !string.IsNullOrEmpty(scd.chestKey) && scd.chestKey == key;
                        Vector3 chW = _floatingOrigin != null ? _floatingOrigin.ToWorldPosition(ch.transform.position) : ch.transform.position;
                        if (matchKey || (chW - scd.worldPosition).sqrMagnitude < 4.0f)
                        {
                            ch.Model.RestoreSlots(scd.slots, _itemLookup);
                            break;
                        }
                    }
                }
            }

            // Restore deployed Boats & Boat Chest contents
            if (data.placedBoats != null && (_woodenRaftPrefab != null || _explorerSailboatPrefab != null))
            {
                for (int i = BoatController.AllBoats.Count - 1; i >= 0; i--)
                {
                    BoatController existing = BoatController.AllBoats[i];
                    if (existing != null)
                    {
                        if (existing.IsPiloted) existing.Disembark();
                        Destroy(existing.gameObject);
                    }
                }
                for (int i = 0; i < data.placedBoats.Count; i++)
                {
                    SavedBoatData sbd = data.placedBoats[i];
                    if (sbd == null) continue;
                    BoatKind kind = (BoatKind)sbd.boatKind;
                    GameObject prefab = kind == BoatKind.ExplorerSailboat ? _explorerSailboatPrefab : _woodenRaftPrefab;
                    if (prefab == null) continue;
                    Vector3 lPos = _floatingOrigin != null ? _floatingOrigin.ToLocalPosition(sbd.worldPosition) : sbd.worldPosition;
                    GameObject go = Instantiate(prefab, lPos, sbd.rotation);
                    BoatController bc = go.GetComponent<BoatController>();
                    if (bc != null)
                    {
                        bc.InitializeId(sbd.boatId);
                        bc.SetBowTorchLit(sbd.bowTorchLit, isManual: true);
                        if (bc.BoatChest != null)
                        {
                            bc.BoatChest.Model.RestoreSlots(sbd.chestSlots, _itemLookup);
                        }
                    }
                }
            }
            if (_session != null)
            {
                CharacterAppearanceData restored = data.hasCreatedCharacter
                    ? new CharacterAppearanceData
                    {
                        hasCreatedCharacter = true,
                        survivorName = data.survivorName,
                        bodyPreset = data.bodyPreset,
                        hairStyle = data.hairStyle,
                        hairColorIndex = data.hairColorIndex,
                        skinToneIndex = data.skinToneIndex,
                        eyeColorIndex = data.eyeColorIndex,
                        facialHairIndex = data.facialHairIndex,
                        accessoryIndex = data.accessoryIndex,
                        outfitIndex = data.outfitIndex
                    }
                    : new CharacterAppearanceData
                    {
                        hasCreatedCharacter = false,
                        survivorName = "Castaway",
                        bodyPreset = 0,
                        hairStyle = 0,
                        hairColorIndex = 1,
                        skinToneIndex = 2,
                        eyeColorIndex = 0,
                        facialHairIndex = 0,
                        accessoryIndex = 0,
                        outfitIndex = 0
                    };
                _session.RestoreCharacterAppearance(restored);
            }

            _sfx?.PlayUiSfx(SfxKind.PickupPop, 0.75f);
            _toastChannel?.Raise("Save Loaded (F9)");
            return true;
        }
    }
}
