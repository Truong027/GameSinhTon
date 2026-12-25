using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using EmberIsle.Core;
using EmberIsle.Narrative;

namespace EmberIsle.Gameplay
{
    public sealed class GameSessionManager : MonoBehaviour
    {
        [Header("Modes & Starter Kit")]
        [SerializeField] private SurvivalModeConfigSO[] _availableModes;
        [SerializeField] private int _defaultModeIndex;
        [SerializeField] private ItemDataSO[] _starterItems;

        [Header("Character Creation")]
        [SerializeField] private CharacterProfileSO _characterProfile;
        [SerializeField] private CharacterProfileEventChannelSO _profileEvent;
        [SerializeField] private CharacterProfileEventChannelSO _confirmCharacterEvent;
        [SerializeField] private CharacterCreatorStateEventChannelSO _creatorStateEvent;

        [Header("Procedural Starter Camp")]
        [SerializeField] private GameObject _starterCampfirePrefab;
        [SerializeField] private GameObject _starterChestPrefab;
        [SerializeField] private ItemDataSO[] _starterChestItems;
        [SerializeField] private int[] _starterChestCounts;

        [Header("Graphics Settings Event Channels")]
        [SerializeField] private GraphicsSettingsSnapshotEventChannelSO _gfxSnapshotEvent;
        [SerializeField] private GraphicsSettingsActionEventChannelSO _gfxActionEvent;

        private PlayerInputReader _input;
        private PlayerSurvivalController _player;
        private DayNightController _dayNight;
        private NarrativeManager _narrative;
        private WorldExplorationManager _exploration;
        private WorldChunkManager _chunkManager;
        private ChunkVegetationStreamer _vegStreamer;
        private ChunkStructureStreamer _structStreamer;
        private FloatingOriginManager _floatingOrigin;
        private Volume _globalVolume;
        private Transform _proceduralStarterCampRoot;
        private Vector3 _initialSpawnPos;
        private CharacterAppearanceData _activeAppearance;

        public SurvivalModeConfigSO[] AvailableModes => _availableModes;
        public SurvivalModeConfigSO ActiveMode { get; private set; }
        public int ActiveModeIndex { get; private set; }
        public string PendingSeedText { get; private set; } = string.Empty;
        public int PendingWorldSeed { get; private set; }
        public GraphicsSettingsData CurrentGraphicsSettings { get; private set; }
        public bool HasStartedSessionOnce { get; private set; }
        public bool FreeProceduralNewGame { get; set; } = true;
        public bool IsTitleScreenActive => IsModeMenuOpen && !HasStartedSessionOnce;
        public bool IsModeMenuOpen { get; private set; }
        public bool IsCharacterCreatorOpen { get; private set; }
        public bool IsInventoryOpen { get; private set; }
        public bool IsCookingPotOpen { get; private set; }
        public bool IsChestOpen { get; private set; }
        public bool IsGraphicsSettingsOpen { get; private set; }
        public bool IsRadialWheelOpen { get; private set; }
        public int ActiveWorldSeed => _chunkManager != null ? _chunkManager.WorldSeed : PendingWorldSeed;
        public bool HasCreatedCharacter => _activeAppearance.hasCreatedCharacter;
        public CharacterAppearanceData ActiveAppearance => _activeAppearance;
        public bool IsPaused => IsModeMenuOpen || IsCharacterCreatorOpen || IsGraphicsSettingsOpen;
        public bool IsInventoryOrPauseOpen => IsModeMenuOpen || IsCharacterCreatorOpen || IsGraphicsSettingsOpen || IsInventoryOpen || IsCookingPotOpen || IsChestOpen || IsRadialWheelOpen || (_narrative != null && _narrative.IsDialogueOpen) || (_exploration != null && _exploration.IsMapOpen);

        public event System.Action OnSessionUiStateChanged;

        public void Configure(SurvivalModeConfigSO[] modes, ItemDataSO[] starterItems)
        {
            _availableModes = modes;
            _starterItems = starterItems;
        }

        public void ConfigureCharacterCreation(
            CharacterProfileSO profile,
            CharacterProfileEventChannelSO profileEvent,
            CharacterProfileEventChannelSO confirmCharacterEvent,
            CharacterCreatorStateEventChannelSO creatorStateEvent)
        {
            _characterProfile = profile;
            _profileEvent = profileEvent;
            _confirmCharacterEvent = confirmCharacterEvent;
            _creatorStateEvent = creatorStateEvent;
        }

        public void ConfigureProceduralStarterCamp(
            GameObject campfirePrefab,
            GameObject chestPrefab,
            ItemDataSO[] starterChestItems,
            int[] starterChestCounts)
        {
            _starterCampfirePrefab = campfirePrefab;
            _starterChestPrefab = chestPrefab;
            _starterChestItems = starterChestItems;
            _starterChestCounts = starterChestCounts;
        }

        public void ConfigureGraphicsEvents(
            GraphicsSettingsSnapshotEventChannelSO snapshotEvent,
            GraphicsSettingsActionEventChannelSO actionEvent)
        {
            _gfxSnapshotEvent = snapshotEvent;
            _gfxActionEvent = actionEvent;
        }

        private void Awake()
        {
            _input = FindAnyObjectByType<PlayerInputReader>();
            _player = FindAnyObjectByType<PlayerSurvivalController>();
            _dayNight = FindAnyObjectByType<DayNightController>();
            _narrative = FindAnyObjectByType<NarrativeManager>();
            _exploration = FindAnyObjectByType<WorldExplorationManager>();
            _chunkManager = FindAnyObjectByType<WorldChunkManager>();
            _vegStreamer = FindAnyObjectByType<ChunkVegetationStreamer>();
            _structStreamer = FindAnyObjectByType<ChunkStructureStreamer>();
            _floatingOrigin = FindAnyObjectByType<FloatingOriginManager>();
            _globalVolume = FindAnyObjectByType<Volume>();
            CurrentGraphicsSettings = GraphicsSettingsCatalog.LoadOrDetect();
            PendingSeedText = string.Empty;
            PendingWorldSeed = 0;

            if (_player != null) _initialSpawnPos = _player.transform.position;
            if (_availableModes != null && _availableModes.Length > 0)
            {
                ActiveModeIndex = Mathf.Clamp(_defaultModeIndex, 0, _availableModes.Length - 1);
                ActiveMode = _availableModes[ActiveModeIndex];
            }
            if (_characterProfile != null)
            {
                _activeAppearance = _characterProfile.Sanitize(_characterProfile.activeAppearance);
            }
            else
            {
                _activeAppearance = new CharacterAppearanceData { survivorName = "Castaway" };
            }
        }

        private void OnEnable()
        {
            if (_confirmCharacterEvent != null) _confirmCharacterEvent.Raised += ConfirmCharacterCreation;
            if (_gfxActionEvent != null) _gfxActionEvent.Raised += HandleGraphicsAction;
        }

        private void OnDisable()
        {
            if (_confirmCharacterEvent != null) _confirmCharacterEvent.Raised -= ConfirmCharacterCreation;
            if (_gfxActionEvent != null) _gfxActionEvent.Raised -= HandleGraphicsAction;
        }

        private void Start()
        {
            IsModeMenuOpen = true;
            IsCharacterCreatorOpen = false;
            ApplyModeAndReset(ActiveMode);
            var initAudio = FindAnyObjectByType<AudioManager>();
            initAudio?.ApplyAudioVolumes(CurrentGraphicsSettings.masterVolume, CurrentGraphicsSettings.musicVolume, CurrentGraphicsSettings.sfxVolume, CurrentGraphicsSettings.ambienceVolume, CurrentGraphicsSettings.uiVolume);
            var initSoundscape = FindAnyObjectByType<DynamicSoundscapeManager>();
            initSoundscape?.ApplyAudioVolumes(CurrentGraphicsSettings.masterVolume, CurrentGraphicsSettings.musicVolume, CurrentGraphicsSettings.ambienceVolume);
            _profileEvent?.Raise(_activeAppearance);
            SyncCursorState();
            OnSessionUiStateChanged?.Invoke();
        }

        private void Update()
        {
            if (_input == null) return;

            if (_input.PausePressed)
            {
                if (IsCharacterCreatorOpen)
                {
                    if (!_activeAppearance.hasCreatedCharacter) return;
                    CloseCharacterCreation();
                    return;
                }
                if (IsGraphicsSettingsOpen)
                {
                    SetGraphicsSettingsOpen(false);
                    return;
                }
                if (_exploration != null && _exploration.IsMapOpen)
                {
                    _exploration.SetMapOpen(false);
                }
                else if (IsChestOpen)
                {
                    SetChestOpen(false);
                    return;
                }
                else if (IsCookingPotOpen)
                {
                    SetCookingPotOpen(false);
                    return;
                }
                else if (IsRadialWheelOpen)
                {
                    SetRadialWheelOpen(false);
                    return;
                }
                else if (IsInventoryOpen)
                {
                    IsInventoryOpen = false;
                }
                else
                {
                    IsModeMenuOpen = !IsModeMenuOpen;
                }
                SyncCursorState();
                OnSessionUiStateChanged?.Invoke();
            }
            else if (_input.ToggleInventoryPressed && !IsModeMenuOpen && !IsCharacterCreatorOpen && (_narrative == null || !_narrative.IsDialogueOpen))
            {
                if (IsChestOpen)
                {
                    SetChestOpen(false);
                }
                else if (IsCookingPotOpen)
                {
                    SetCookingPotOpen(false);
                }
                else
                {
                    IsInventoryOpen = !IsInventoryOpen;
                    SyncCursorState();
                    OnSessionUiStateChanged?.Invoke();
                }
            }
            else
            {
                SyncCursorState();
            }
        }

        public void SetRadialWheelOpen(bool open)
        {
            if (IsRadialWheelOpen == open) return;
            IsRadialWheelOpen = open;
            SyncCursorState();
            OnSessionUiStateChanged?.Invoke();
        }

        public void OpenGraphicsSettings()
        {
            SetGraphicsSettingsOpen(true);
        }

        public void SetGraphicsSettingsOpen(bool open)
        {
            IsGraphicsSettingsOpen = open;
            if (open)
            {
                IsInventoryOpen = false;
                IsCookingPotOpen = false;
                IsChestOpen = false;
                _exploration?.SetMapOpen(false);
            }
            PublishGraphicsSnapshot(open ? "Adjust settings and click APPLY" : string.Empty);
            SyncCursorState();
            OnSessionUiStateChanged?.Invoke();
        }

        private void HandleGraphicsAction(GraphicsSettingsAction action)
        {
            switch (action.kind)
            {
                case GraphicsSettingsActionKind.OpenPanel:
                    SetGraphicsSettingsOpen(true);
                    break;
                case GraphicsSettingsActionKind.ClosePanel:
                    SetGraphicsSettingsOpen(false);
                    break;
                case GraphicsSettingsActionKind.ApplySettings:
                    ApplyGraphicsSettingsImmediate(action.data);
                    PublishGraphicsSnapshot($"Applied {CurrentGraphicsSettings.preset.ToString().ToUpperInvariant()} settings & saved!");
                    break;
                case GraphicsSettingsActionKind.ResetAutoDetect:
                    GraphicsSettingsData rec = GraphicsSettingsCatalog.DetectRecommended();
                    ApplyGraphicsSettingsImmediate(rec);
                    PublishGraphicsSnapshot($"Reset to auto-detected {rec.preset.ToString().ToUpperInvariant()} preset!");
                    break;
            }
        }

        private void PublishGraphicsSnapshot(string status)
        {
            if (_gfxSnapshotEvent == null) return;
            GraphicsQualityPreset rec = GraphicsSettingsCatalog.DetectRecommendedPreset(SystemInfo.graphicsMemorySize, SystemInfo.processorCount);
            _gfxSnapshotEvent.Raise(new GraphicsSettingsSnapshot
            {
                isOpen = IsGraphicsSettingsOpen,
                current = CurrentGraphicsSettings,
                hardwareRecommended = rec,
                hardwareSummary = $"{SystemInfo.graphicsDeviceName}  ·  {SystemInfo.graphicsMemorySize} MB VRAM  ·  {SystemInfo.processorCount} CPU  ·  AUTO: {rec.ToString().ToUpperInvariant()}",
                statusMessage = status
            });
        }

        public GraphicsQualityPreset CycleLobbyGraphicsPreset()
        {
            GraphicsQualityPreset next = GraphicsSettingsCatalog.NextPreset(CurrentGraphicsSettings.preset);
            GraphicsSettingsData data = GraphicsSettingsCatalog.ForPreset(next);
            ApplyGraphicsSettingsImmediate(data);
            return next;
        }

        public void ApplyGraphicsSettingsImmediate(GraphicsSettingsData data)
        {
            data = data.Sanitized();
            CurrentGraphicsSettings = data;
            GraphicsSettingsCatalog.Save(data);

            // 1. Live URP Pipeline Asset properties
            var urp = (GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset)
                ?? (QualitySettings.renderPipeline as UniversalRenderPipelineAsset);
            if (urp != null)
            {
                urp.renderScale = data.renderScale;
                urp.msaaSampleCount = data.msaaSamples;
                urp.shadowDistance = data.shadowDistance;
                urp.shadowCascadeCount = data.shadowQuality >= 3 ? 4 : (data.shadowQuality == 2 ? 3 : (data.shadowQuality == 1 ? 2 : 1));
            }

            // 2. Main Sun Directional Light shadow quality
            Light sun = RenderSettings.sun;
            if (sun != null)
            {
                if (data.shadowQuality <= 0)
                {
                    sun.shadows = LightShadows.None;
                }
                else if (data.shadowQuality == 1)
                {
                    sun.shadows = LightShadows.Hard;
                    sun.shadowResolution = LightShadowResolution.Low;
                }
                else if (data.shadowQuality == 2)
                {
                    sun.shadows = LightShadows.Soft;
                    sun.shadowResolution = LightShadowResolution.Medium;
                }
                else
                {
                    sun.shadows = LightShadows.Soft;
                    sun.shadowResolution = LightShadowResolution.VeryHigh;
                }
            }

            // 3. Global Post-Processing Volume & Camera Far Clip
            if (_globalVolume == null) _globalVolume = FindAnyObjectByType<Volume>();
            if (_globalVolume != null) _globalVolume.enabled = data.postProcessingEnabled;
            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                UniversalAdditionalCameraData camData = mainCam.GetUniversalAdditionalCameraData();
                if (camData != null) camData.renderPostProcessing = data.postProcessingEnabled;
                mainCam.farClipPlane = Mathf.Max(650f, data.lodChunkRadius * 64f + 220f);
            }

            // 4. VSync, Target FPS & World Streaming distances
            QualitySettings.vSyncCount = data.vSyncCount;
            Application.targetFrameRate = data.targetFrameRate;
            _chunkManager?.ApplyRuntimeDistances(data.detailedChunkRadius, data.lodChunkRadius);

            // 5. v35b Live Audio Mixer Bus Volumes (Master / Music / SFX / Ambience / UI)
            var audioMgr = FindAnyObjectByType<AudioManager>();
            audioMgr?.ApplyAudioVolumes(data.masterVolume, data.musicVolume, data.sfxVolume, data.ambienceVolume, data.uiVolume);
            var soundscape = FindAnyObjectByType<DynamicSoundscapeManager>();
            soundscape?.ApplyAudioVolumes(data.masterVolume, data.musicVolume, data.ambienceVolume);
            _vegStreamer?.ApplyFoliageDensity(data.foliageDensity, Mathf.Clamp(data.detailedChunkRadius - 1, 2, 5));
            OnSessionUiStateChanged?.Invoke();
        }

        public void StartFreeProceduralRun(int seed, SurvivalModeConfigSO mode = null)
        {
            if (mode != null)
            {
                ActiveMode = mode;
                if (_availableModes != null)
                {
                    for (int i = 0; i < _availableModes.Length; i++)
                    {
                        if (_availableModes[i] == mode) { ActiveModeIndex = i; break; }
                    }
                }
            }
            bool isFree = seed != WorldTerrainConfig.CanonicalSeed;
            PendingWorldSeed = seed != 0 ? seed : WorldSeedUtility.GenerateFreshRandomSeed();
            HasStartedSessionOnce = true;
            IsModeMenuOpen = false;
            IsInventoryOpen = false;
            IsChestOpen = false;
            _exploration?.SetMapOpen(false);

            if (_chunkManager != null)
            {
                _chunkManager.ConfigureFreeProceduralMode(isFree, PendingWorldSeed);
            }
            Vector3 spawnW = isFree
                ? WorldDensitySampler.FindSafeProceduralSpawnPoint(PendingWorldSeed)
                : _initialSpawnPos;
            Vector3 spawnLocal = _chunkManager != null ? _chunkManager.ToLocalPosition(spawnW + Vector3.up * 1.2f) : spawnW + Vector3.up * 1.2f;
            if (_player != null)
            {
                FirstPersonController fps = _player.GetComponent<FirstPersonController>();
                if (fps != null) fps.TeleportTo(spawnLocal);
                _player.ResetStarterKit(_starterItems);
                _player.ApplyModeConfig(ActiveMode);
            }
            if (isFree)
            {
                EnsureProceduralStarterCamp(spawnW, PendingWorldSeed);
            }
            else if (_proceduralStarterCampRoot != null)
            {
                _proceduralStarterCampRoot.gameObject.SetActive(false);
            }
            _vegStreamer?.ResetForSeed(PendingWorldSeed, null);
            _structStreamer?.ResetForSeed(PendingWorldSeed);
            _exploration?.RefreshForSeed(PendingWorldSeed);
            _dayNight?.ResetToMode(ActiveMode);
            SyncCursorState();
            OnSessionUiStateChanged?.Invoke();
        }

        private void EnsureProceduralStarterCamp(Vector3 spawnW, int seed)
        {
            if (_starterCampfirePrefab == null && _starterChestPrefab == null) return;
            if (_proceduralStarterCampRoot == null)
            {
                var campGo = new GameObject("EmberIsle_ProceduralStarterCamp");
                _proceduralStarterCampRoot = campGo.transform;
            }
            _proceduralStarterCampRoot.gameObject.SetActive(true);
            for (int i = _proceduralStarterCampRoot.childCount - 1; i >= 0; i--)
            {
                Destroy(_proceduralStarterCampRoot.GetChild(i).gameObject);
            }

            Vector3 campLocalBase = _chunkManager != null ? _chunkManager.ToLocalPosition(spawnW) : spawnW;
            _proceduralStarterCampRoot.position = Vector3.zero;

            if (_starterCampfirePrefab != null)
            {
                Vector3 fw = spawnW + new Vector3(3.4f, 0f, 3.2f);
                fw.y = WorldDensitySampler.SampleSurfaceHeight(fw.x, fw.z, seed);
                Vector3 fl = _chunkManager != null ? _chunkManager.ToLocalPosition(fw) : fw;
                GameObject fire = Instantiate(_starterCampfirePrefab, fl, Quaternion.identity, _proceduralStarterCampRoot);
                fire.name = "ProceduralStarter_Campfire";
            }
            if (_starterChestPrefab != null)
            {
                Vector3 cw = spawnW + new Vector3(5.0f, 0f, 1.8f);
                cw.y = WorldDensitySampler.SampleSurfaceHeight(cw.x, cw.z, seed);
                Vector3 cl = _chunkManager != null ? _chunkManager.ToLocalPosition(cw) : cw;
                GameObject chestGo = Instantiate(_starterChestPrefab, cl, Quaternion.Euler(0f, -135f, 0f), _proceduralStarterCampRoot);
                chestGo.name = "ProceduralStarter_StorageChest";
                StorageChestStation st = chestGo.GetComponent<StorageChestStation>();
                if (st != null)
                {
                    st.SeedStarterSupplies(_starterChestItems, _starterChestCounts);
                }
            }
            _floatingOrigin?.RegisterExtraWorldRoot(_proceduralStarterCampRoot);
            _ = campLocalBase;
        }

        public void SelectAndStartMode(SurvivalModeConfigSO mode)
        {
            if (FreeProceduralNewGame && mode != null && IsTitleScreenActive)
            {
                StartFreeProceduralRun(PendingWorldSeed, mode);
                return;
            }
            HasStartedSessionOnce = true;
            if (mode != null)
            {
                ActiveMode = mode;
                if (_availableModes != null)
                {
                    for (int i = 0; i < _availableModes.Length; i++)
                    {
                        if (_availableModes[i] == mode) { ActiveModeIndex = i; break; }
                    }
                }
            }
            IsModeMenuOpen = false;
            IsInventoryOpen = false;
            _exploration?.SetMapOpen(false);
            ApplyModeAndReset(ActiveMode);
            SyncCursorState();
            OnSessionUiStateChanged?.Invoke();
        }

        public void SetModeSilent(int index)
        {
            HasStartedSessionOnce = true;
            if (_availableModes == null || _availableModes.Length == 0) return;
            ActiveModeIndex = Mathf.Clamp(index, 0, _availableModes.Length - 1);
            ActiveMode = _availableModes[ActiveModeIndex];
            IsModeMenuOpen = false;
            IsInventoryOpen = false;
            _exploration?.SetMapOpen(false);
            _player?.ApplyModeConfig(ActiveMode);
            SyncCursorState();
            OnSessionUiStateChanged?.Invoke();
        }

        public void StartOrResumeFromMenu(SurvivalModeConfigSO mode = null)
        {
            if (!HasStartedSessionOnce)
            {
                int resolvedSeed = WorldSeedUtility.ResolveSeed(PendingSeedText, out bool wasRandom);
                if (FreeProceduralNewGame || mode != null || wasRandom || resolvedSeed != WorldTerrainConfig.CanonicalSeed)
                {
                    StartFreeProceduralRun(resolvedSeed, mode ?? ActiveMode);
                }
                else
                {
                    SelectAndStartMode(mode ?? ActiveMode);
                }
                _player?.ShowToast(wasRandom
                    ? $"Generated Random World (Seed: {resolvedSeed})"
                    : $"Loaded World Seed: {resolvedSeed}");
                if (!HasCreatedCharacter)
                {
                    OpenCharacterCreation(isFirstTime: true);
                }
                return;
            }

            if (mode != null)
            {
                SelectAndStartMode(mode);
                if (!HasCreatedCharacter)
                {
                    OpenCharacterCreation(isFirstTime: true);
                }
                return;
            }

            if (!HasCreatedCharacter)
            {
                OpenCharacterCreation(isFirstTime: true);
            }
            else
            {
                ResumeGame();
            }
        }

        public void OpenCharacterCreationFromItem() => OpenCharacterCreation(isFirstTime: false);
        public void OpenCharacterCreationForTest() => OpenCharacterCreation(isFirstTime: false);

        private void OpenCharacterCreation(bool isFirstTime)
        {
            IsModeMenuOpen = false;
            IsInventoryOpen = false;
            IsCharacterCreatorOpen = true;
            _exploration?.SetMapOpen(false);
            SyncCursorState();
            _creatorStateEvent?.Raise(new CharacterCreatorState
            {
                isOpen = true,
                modeDisplayName = ActiveMode != null ? ActiveMode.displayName : "Survival",
                isFirstTimeRun = isFirstTime,
                initialAppearance = _activeAppearance
            });
            OnSessionUiStateChanged?.Invoke();
        }

        public void CloseCharacterCreation()
        {
            IsCharacterCreatorOpen = false;
            _creatorStateEvent?.Raise(new CharacterCreatorState { isOpen = false });
            SyncCursorState();
            OnSessionUiStateChanged?.Invoke();
        }

        public void ConfirmCharacterCreation(CharacterAppearanceData data)
        {
            if (_characterProfile != null)
            {
                data = _characterProfile.Sanitize(data);
            }
            data.hasCreatedCharacter = true;
            _activeAppearance = data;
            if (_characterProfile != null)
            {
                _characterProfile.activeAppearance = data;
            }

            IsCharacterCreatorOpen = false;
            IsModeMenuOpen = false;
            _profileEvent?.Raise(_activeAppearance);
            _creatorStateEvent?.Raise(new CharacterCreatorState { isOpen = false });
            SyncCursorState();
            OnSessionUiStateChanged?.Invoke();
        }

        public void RestoreCharacterAppearance(CharacterAppearanceData data)
        {
            if (_characterProfile != null)
            {
                data = _characterProfile.Sanitize(data);
                _characterProfile.activeAppearance = data;
            }
            _activeAppearance = data;
            _profileEvent?.Raise(_activeAppearance);
        }

        public void ResumeGame()
        {
            HasStartedSessionOnce = true;
            IsModeMenuOpen = false;
            IsCharacterCreatorOpen = false;
            SyncCursorState();
            OnSessionUiStateChanged?.Invoke();
        }

        public void RestartCurrentMode()
        {
            SelectAndStartMode(ActiveMode);
        }

        public void SetInventoryOpen(bool open)
        {
            IsInventoryOpen = open;
            if (open && IsCookingPotOpen)
            {
                IsCookingPotOpen = false;
                CookingPotStation.CloseActivePotWithoutSession();
            }
            if (open && IsChestOpen)
            {
                IsChestOpen = false;
                StorageChestStation.CloseActiveChestWithoutSession();
            }
            SyncCursorState();
            OnSessionUiStateChanged?.Invoke();
        }

        public void SetChestOpen(bool open)
        {
            IsChestOpen = open;
            if (open)
            {
                IsInventoryOpen = false;
                if (IsCookingPotOpen)
                {
                    IsCookingPotOpen = false;
                    CookingPotStation.CloseActivePotWithoutSession();
                }
                _exploration?.SetMapOpen(false);
            }
            else
            {
                StorageChestStation.CloseActiveChestWithoutSession();
            }
            SyncCursorState();
            OnSessionUiStateChanged?.Invoke();
        }

        public void SetCookingPotOpen(bool open)
        {
            IsCookingPotOpen = open;
            if (open)
            {
                IsInventoryOpen = false;
                if (IsChestOpen)
                {
                    IsChestOpen = false;
                    StorageChestStation.CloseActiveChestWithoutSession();
                }
                _exploration?.SetMapOpen(false);
            }
            else
            {
                CookingPotStation.CloseActivePotWithoutSession();
            }
            SyncCursorState();
            OnSessionUiStateChanged?.Invoke();
        }

        public void SetPendingSeedText(string raw)
        {
            PendingSeedText = string.IsNullOrWhiteSpace(raw) ? string.Empty : raw.Trim();
            if (string.IsNullOrEmpty(PendingSeedText))
            {
                PendingWorldSeed = 0;
            }
            else
            {
                PendingWorldSeed = WorldSeedUtility.ResolveSeed(PendingSeedText, out _);
            }
            OnSessionUiStateChanged?.Invoke();
        }

        public void SetPendingWorldSeed(int seed)
        {
            PendingWorldSeed = seed != 0 ? seed : WorldTerrainConfig.CanonicalSeed;
            PendingSeedText = PendingWorldSeed.ToString();
            OnSessionUiStateChanged?.Invoke();
        }

        public int RandomizeWorldSeed()
        {
            int seed = WorldSeedUtility.GenerateFreshRandomSeed();
            PendingWorldSeed = seed;
            PendingSeedText = seed.ToString();
            OnSessionUiStateChanged?.Invoke();
            return seed;
        }

        public void ApplyNewWorldSeedAndReset(int seed)
        {
            PendingWorldSeed = seed != 0 ? seed : WorldSeedUtility.GenerateFreshRandomSeed();
            PendingSeedText = PendingWorldSeed.ToString();
            ApplyModeAndReset(ActiveMode);
            OnSessionUiStateChanged?.Invoke();
        }

        private void ApplyModeAndReset(SurvivalModeConfigSO mode)
        {
            int targetSeed = PendingWorldSeed != 0 ? PendingWorldSeed : WorldTerrainConfig.CanonicalSeed;
            if (_chunkManager != null && _chunkManager.WorldSeed != targetSeed)
            {
                _chunkManager.RestoreWorld(targetSeed, null);
                _vegStreamer?.ResetForSeed(targetSeed, null);
                _exploration?.RefreshForSeed(targetSeed);
            }
            if (_player != null)
            {
                FirstPersonController fps = _player.GetComponent<FirstPersonController>();
                if (fps != null) fps.TeleportTo(_initialSpawnPos);
                _player.ResetStarterKit(_starterItems);
                _player.ApplyModeConfig(mode);
            }
            _dayNight?.ResetToMode(mode);
        }

        private void SyncCursorState()
        {
            bool unlocked = IsInventoryOrPauseOpen;
            Cursor.lockState = unlocked ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = unlocked;
        }
    }
}
