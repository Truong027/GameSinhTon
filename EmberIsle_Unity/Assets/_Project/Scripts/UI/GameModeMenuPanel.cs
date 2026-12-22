using UnityEngine;
using UnityEngine.UI;
using EmberIsle.Core;
using EmberIsle.Gameplay;

namespace EmberIsle.UI
{
    public sealed class GameModeMenuPanel : MonoBehaviour
    {
        [SerializeField] private GameObject _root;
        [SerializeField] private GameObject _gameplayHudGroup;
        [SerializeField] private Button[] _modeButtons;
        [SerializeField] private Text[] _modeLabels;
        [SerializeField] private Button _resumeButton;
        [SerializeField] private Text _resumeLabel;
        [SerializeField] private Button _saveButton;
        [SerializeField] private Button _loadButton;
        [SerializeField] private Text _activeModeText;
        [SerializeField] private InputField _seedInput;
        [SerializeField] private Button _randomSeedButton;
        [SerializeField] private Text _seedHintText;
        [SerializeField] private Button _graphicsPresetButton;
        [SerializeField] private Text _graphicsPresetLabel;
        [SerializeField] private Text _hardwareBadgeText;

        private GameSessionManager _session;
        private SaveLoadManager _saveLoad;

        public void Configure(
            GameObject root,
            Button[] modeButtons,
            Text[] modeLabels,
            Button resumeButton,
            Text activeModeText,
            Button saveButton = null,
            Button loadButton = null,
            InputField seedInput = null,
            Button randomSeedButton = null,
            Text seedHintText = null,
            Button graphicsPresetButton = null,
            Text graphicsPresetLabel = null,
            Text hardwareBadgeText = null,
            GameObject gameplayHudGroup = null)
        {
            _root = root;
            _modeButtons = modeButtons;
            _modeLabels = modeLabels;
            _resumeButton = resumeButton;
            _activeModeText = activeModeText;
            _saveButton = saveButton;
            _loadButton = loadButton;
            _seedInput = seedInput;
            _randomSeedButton = randomSeedButton;
            _seedHintText = seedHintText;
            _graphicsPresetButton = graphicsPresetButton;
            _graphicsPresetLabel = graphicsPresetLabel;
            _hardwareBadgeText = hardwareBadgeText;
            _gameplayHudGroup = gameplayHudGroup;
        }

        private void Awake()
        {
            _session = FindAnyObjectByType<GameSessionManager>();
            _saveLoad = FindAnyObjectByType<SaveLoadManager>();
        }

        private void OnEnable()
        {
            if (_session != null) _session.OnSessionUiStateChanged += SyncState;
        }

        private void OnDisable()
        {
            if (_session != null) _session.OnSessionUiStateChanged -= SyncState;
        }

        private void Start()
        {
            if (_modeButtons != null)
            {
                for (int i = 0; i < _modeButtons.Length; i++)
                {
                    int idx = i;
                    if (_modeButtons[i] != null)
                    {
                        _modeButtons[i].onClick.AddListener(() => OnModeSelected(idx));
                    }
                }
            }
            if (_resumeButton != null)
            {
                _resumeLabel = _resumeButton.GetComponentInChildren<Text>();
                _resumeButton.onClick.AddListener(() => _session?.StartOrResumeFromMenu());
            }
            if (_saveButton != null)
            {
                _saveButton.onClick.AddListener(() => _saveLoad?.SaveGame());
            }
            if (_loadButton != null)
            {
                _loadButton.onClick.AddListener(() =>
                {
                    if (_saveLoad != null && _saveLoad.LoadGame())
                    {
                        _session?.ResumeGame();
                    }
                });
            }
            if (_seedInput != null)
            {
                _seedInput.onEndEdit.AddListener(OnSeedEdited);
            }
            if (_randomSeedButton != null)
            {
                _randomSeedButton.onClick.AddListener(OnRandomSeedClicked);
            }
            if (_graphicsPresetButton != null)
            {
                _graphicsPresetButton.onClick.AddListener(() => _session?.OpenGraphicsSettings());
            }

            SyncState();
        }

        private void OnSeedEdited(string raw)
        {
            if (_session == null) return;
            _session.SetPendingSeedText(raw);
        }

        private void OnRandomSeedClicked()
        {
            if (_session == null) return;
            int seed = _session.RandomizeWorldSeed();
            _seedInput?.SetTextWithoutNotify(seed.ToString());
        }

        private void SyncState()
        {
            if (_session == null || _root == null) return;
            _root.SetActive(_session.IsModeMenuOpen);
            if (_gameplayHudGroup != null)
            {
                _gameplayHudGroup.SetActive(!_session.IsTitleScreenActive);
            }

            SurvivalModeConfigSO[] modes = _session.AvailableModes;
            if (modes != null && _modeLabels != null)
            {
                int count = Mathf.Min(modes.Length, _modeLabels.Length);
                for (int i = 0; i < count; i++)
                {
                    if (_modeLabels[i] != null && modes[i] != null)
                    {
                        _modeLabels[i].text = $"{modes[i].displayName.ToUpperInvariant()}  —  {modes[i].summary}";
                    }
                }
            }

            if (_activeModeText != null && _session.ActiveMode != null)
            {
                _activeModeText.text = $"ACTIVE: {_session.ActiveMode.displayName.ToUpperInvariant()}";
            }
            if (_seedInput != null && !_seedInput.isFocused)
            {
                _seedInput.SetTextWithoutNotify(_session.PendingSeedText ?? string.Empty);
            }
            if (_seedHintText != null)
            {
                if (string.IsNullOrEmpty(_session.PendingSeedText))
                {
                    _seedHintText.text = "Blank = Random Seed";
                }
                else if (_session.PendingWorldSeed == WorldTerrainConfig.CanonicalSeed)
                {
                    _seedHintText.text = "Classic Island (133742)";
                }
                else
                {
                    _seedHintText.text = $"Free 8km · {_session.PendingWorldSeed}";
                }
            }
            GraphicsSettingsData gs = _session.CurrentGraphicsSettings;
            if (_graphicsPresetLabel != null)
            {
                _graphicsPresetLabel.text = $"GRAPHICS SETTINGS  ·  {gs.preset.ToString().ToUpperInvariant()} ({gs.detailedChunkRadius}/{gs.lodChunkRadius})";
            }
            if (_hardwareBadgeText != null)
            {
                GraphicsQualityPreset rec = GraphicsSettingsCatalog.DetectRecommendedPreset(SystemInfo.graphicsMemorySize, SystemInfo.processorCount);
                _hardwareBadgeText.text = $"v33c  ·  AUTO: {rec.ToString().ToUpperInvariant()}  ·  8KM × 8KM  (-128..+392)";
            }
            if (_resumeLabel != null)
            {
                _resumeLabel.text = _session.HasCreatedCharacter ? "RESUME SURVIVAL" : "START NEW SURVIVAL";
            }
        }

        private void OnModeSelected(int index)
        {
            if (_session == null || _session.AvailableModes == null) return;
            if (index < 0 || index >= _session.AvailableModes.Length) return;
            if (_seedInput != null) OnSeedEdited(_seedInput.text);
            _session.StartOrResumeFromMenu(_session.AvailableModes[index]);
        }
    }
}
