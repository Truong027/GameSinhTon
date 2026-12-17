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

        private PlayerInputReader _input;
        private GameSessionManager _session;
        private PlayerSurvivalController _player;
        private FirstPersonController _fps;
        private DayNightController _dayNight;
        private WeatherController _weather;
        private WorldExplorationManager _exploration;
        private BaseBuildingController _building;
        private ISfxService _sfx;
        private Dictionary<string, ItemDataSO> _itemLookup;

        public string SavePath => Path.Combine(Application.persistentDataPath, "emberisle_save.json");
        public bool HasSaveFile => File.Exists(SavePath);

        public void Configure(ItemDataSO[] allItems, StringEventChannelSO toastChannel)
        {
            _allItems = allItems;
            _toastChannel = toastChannel;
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

            var data = new EmberIsleSaveData
            {
                modeIndex = _session != null ? _session.ActiveModeIndex : 0,
                dayCount = _dayNight != null ? _dayNight.CurrentDay : 1,
                normalizedTime = _dayNight != null ? _dayNight.NormalizedTime : 0.34f,
                weatherState = _weather != null ? (int)_weather.CurrentWeather : 0,
                playerPosition = _player.transform.position,
                playerYaw = _fps != null ? _fps.YawDegrees : 0f,
                respawnPoint = _player.RespawnPoint,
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
                skinToneIndex = _session != null ? _session.ActiveAppearance.skinToneIndex : 1,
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
                data.placedBuildings.Add(new SavedBuildData
                {
                    pieceId = placed[i].pieceId,
                    position = placed[i].transform.position,
                    rotation = placed[i].transform.rotation
                });
            }

            string json = JsonUtility.ToJson(data, true);
            File.WriteAllText(SavePath, json);
            _sfx?.PlayUiSfx(SfxKind.CraftChime, 0.7f);
            _toastChannel?.Raise("Progress Saved (F5)");
            return true;
        }

        public bool LoadGame()
        {
            if (!HasSaveFile || _player == null)
            {
                _toastChannel?.Raise("No saved game found yet. Press [F5] to save.");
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

            if (_fps != null)
            {
                _fps.TeleportTo(data.playerPosition);
                _fps.SetYaw(data.playerYaw);
            }
            else
            {
                _player.transform.position = data.playerPosition;
            }

            _player.RestoreLoadedState(
                data.respawnPoint,
                data.hp,
                data.stamina,
                data.thirst,
                data.warmth,
                data.selectedHotbarIndex,
                data.inventorySlots,
                _itemLookup);

            _exploration?.SetDiscoveredRegions(data.discoveredRegions);
            _building?.ClearAndRestorePlacedPieces(data.placedBuildings);
            if (_session != null && data.hasCreatedCharacter)
            {
                _session.RestoreCharacterAppearance(new CharacterAppearanceData
                {
                    hasCreatedCharacter = data.hasCreatedCharacter,
                    survivorName = data.survivorName,
                    bodyPreset = data.bodyPreset,
                    hairStyle = data.hairStyle,
                    skinToneIndex = data.skinToneIndex,
                    outfitIndex = data.outfitIndex
                });
            }

            _sfx?.PlayUiSfx(SfxKind.PickupPop, 0.75f);
            _toastChannel?.Raise("Save Loaded (F9)");
            return true;
        }
    }
}
