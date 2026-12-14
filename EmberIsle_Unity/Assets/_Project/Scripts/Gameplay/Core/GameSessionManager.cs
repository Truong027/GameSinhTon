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

        private PlayerInputReader _input;
        private PlayerSurvivalController _player;
        private DayNightController _dayNight;
        private NarrativeManager _narrative;
        private Vector3 _initialSpawnPos;

        public SurvivalModeConfigSO[] AvailableModes => _availableModes;
        public SurvivalModeConfigSO ActiveMode { get; private set; }
        public bool IsModeMenuOpen { get; private set; }
        public bool IsInventoryOpen { get; private set; }
        public bool IsPaused => IsModeMenuOpen;
        public bool IsInventoryOrPauseOpen => IsModeMenuOpen || IsInventoryOpen || (_narrative != null && _narrative.IsDialogueOpen);

        public event System.Action OnSessionUiStateChanged;

        public void Configure(SurvivalModeConfigSO[] modes, ItemDataSO[] starterItems)
        {
            _availableModes = modes;
            _starterItems = starterItems;
        }

        private void Awake()
        {
            _input = FindFirstObjectByType<PlayerInputReader>();
            _player = FindFirstObjectByType<PlayerSurvivalController>();
            _dayNight = FindFirstObjectByType<DayNightController>();
            _narrative = FindFirstObjectByType<NarrativeManager>();

            if (_player != null) _initialSpawnPos = _player.transform.position;
            if (_availableModes != null && _availableModes.Length > 0)
            {
                ActiveMode = _availableModes[Mathf.Clamp(_defaultModeIndex, 0, _availableModes.Length - 1)];
            }
        }

        private void Start()
        {
            IsModeMenuOpen = true;
            ApplyModeAndReset(ActiveMode);
            SyncCursorState();
            OnSessionUiStateChanged?.Invoke();
        }

        private void Update()
        {
            if (_input == null) return;

            if (_input.PausePressed)
            {
                if (IsInventoryOpen)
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
            else if (_input.ToggleInventoryPressed && !IsModeMenuOpen && (_narrative == null || !_narrative.IsDialogueOpen))
            {
                IsInventoryOpen = !IsInventoryOpen;
                SyncCursorState();
                OnSessionUiStateChanged?.Invoke();
            }
            else
            {
                SyncCursorState();
            }
        }

        public void SelectAndStartMode(SurvivalModeConfigSO mode)
        {
            if (mode != null) ActiveMode = mode;
            IsModeMenuOpen = false;
            IsInventoryOpen = false;
            ApplyModeAndReset(ActiveMode);
            SyncCursorState();
            OnSessionUiStateChanged?.Invoke();
        }

        public void ResumeGame()
        {
            IsModeMenuOpen = false;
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
