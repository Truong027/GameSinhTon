using UnityEngine;
using UnityEngine.UI;
using EmberIsle.Core;
using EmberIsle.Gameplay;

namespace EmberIsle.UI
{
    public sealed class GameModeMenuPanel : MonoBehaviour
    {
        [SerializeField] private GameObject _root;
        [SerializeField] private Button[] _modeButtons;
        [SerializeField] private Text[] _modeLabels;
        [SerializeField] private Button _resumeButton;
        [SerializeField] private Text _activeModeText;

        private GameSessionManager _session;

        public void Configure(GameObject root, Button[] modeButtons, Text[] modeLabels, Button resumeButton, Text activeModeText)
        {
            _root = root;
            _modeButtons = modeButtons;
            _modeLabels = modeLabels;
            _resumeButton = resumeButton;
            _activeModeText = activeModeText;
        }

        private void Awake()
        {
            _session = FindFirstObjectByType<GameSessionManager>();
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
                _resumeButton.onClick.AddListener(() => _session?.ResumeGame());
            }

            SyncState();
        }

        private void SyncState()
        {
            if (_session == null || _root == null) return;
            _root.SetActive(_session.IsModeMenuOpen);

            SurvivalModeConfigSO[] modes = _session.AvailableModes;
            if (modes != null && _modeLabels != null)
            {
                int count = Mathf.Min(modes.Length, _modeLabels.Length);
                for (int i = 0; i < count; i++)
                {
                    if (_modeLabels[i] != null && modes[i] != null)
                    {
                        _modeLabels[i].text = $"{modes[i].displayName}\n{modes[i].summary}";
                    }
                }
            }

            if (_activeModeText != null && _session.ActiveMode != null)
            {
                _activeModeText.text = $"Current Mode: {_session.ActiveMode.displayName}";
            }
        }

        private void OnModeSelected(int index)
        {
            if (_session == null || _session.AvailableModes == null) return;
            if (index < 0 || index >= _session.AvailableModes.Length) return;
            _session.SelectAndStartMode(_session.AvailableModes[index]);
        }
    }
}
