using UnityEngine;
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

        private PlayerInputReader _input;
        private PlayerSurvivalController _player;
        private DayNightController _dayNight;
        private NarrativeManager _narrative;
        private WorldExplorationManager _exploration;
        private Vector3 _initialSpawnPos;
        private CharacterAppearanceData _activeAppearance;

        public SurvivalModeConfigSO[] AvailableModes => _availableModes;
        public SurvivalModeConfigSO ActiveMode { get; private set; }
        public int ActiveModeIndex { get; private set; }
        public bool IsModeMenuOpen { get; private set; }
        public bool IsCharacterCreatorOpen { get; private set; }
        public bool IsInventoryOpen { get; private set; }
        public bool IsCookingPotOpen { get; private set; }
        public bool IsRadialWheelOpen { get; private set; }
        public bool HasCreatedCharacter => _activeAppearance.hasCreatedCharacter;
        public CharacterAppearanceData ActiveAppearance => _activeAppearance;
        public bool IsPaused => IsModeMenuOpen || IsCharacterCreatorOpen;
        public bool IsInventoryOrPauseOpen => IsModeMenuOpen || IsCharacterCreatorOpen || IsInventoryOpen || IsCookingPotOpen || IsRadialWheelOpen || (_narrative != null && _narrative.IsDialogueOpen) || (_exploration != null && _exploration.IsMapOpen);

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

        private void Awake()
        {
            _input = FindAnyObjectByType<PlayerInputReader>();
            _player = FindAnyObjectByType<PlayerSurvivalController>();
            _dayNight = FindAnyObjectByType<DayNightController>();
            _narrative = FindAnyObjectByType<NarrativeManager>();
            _exploration = FindAnyObjectByType<WorldExplorationManager>();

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
        }

        private void OnDisable()
        {
            if (_confirmCharacterEvent != null) _confirmCharacterEvent.Raised -= ConfirmCharacterCreation;
        }

        private void Start()
        {
            IsModeMenuOpen = true;
            IsCharacterCreatorOpen = false;
            ApplyModeAndReset(ActiveMode);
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
                if (_exploration != null && _exploration.IsMapOpen)
                {
                    _exploration.SetMapOpen(false);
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
                if (IsCookingPotOpen)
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

        public void SelectAndStartMode(SurvivalModeConfigSO mode)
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
            IsModeMenuOpen = false;
            IsInventoryOpen = false;
            _exploration?.SetMapOpen(false);
            ApplyModeAndReset(ActiveMode);
            SyncCursorState();
            OnSessionUiStateChanged?.Invoke();
        }

        public void SetModeSilent(int index)
        {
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
            SyncCursorState();
            OnSessionUiStateChanged?.Invoke();
        }

        public void SetCookingPotOpen(bool open)
        {
            IsCookingPotOpen = open;
            if (open)
            {
                IsInventoryOpen = false;
                _exploration?.SetMapOpen(false);
            }
            else
            {
                CookingPotStation.CloseActivePotWithoutSession();
            }
            SyncCursorState();
            OnSessionUiStateChanged?.Invoke();
        }

        private void ApplyModeAndReset(SurvivalModeConfigSO mode)
        {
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
