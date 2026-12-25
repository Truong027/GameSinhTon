using UnityEngine;
using UnityEngine.UI;
using EmberIsle.Core;

namespace EmberIsle.UI
{
    /// <summary>
    /// Pure Event-Channel Graphics Settings Panel (Obsidian Slate &amp; Warm Ember).
    /// Zero dependency on EmberIsle.Gameplay; applies presets, chunk radii, render scale, MSAA,
    /// shadows, foliage density, post-FX, VSync &amp; target FPS live through SO Event Channels.
    /// </summary>
    public sealed class GraphicsSettingsPanel : MonoBehaviour
    {
        [Header("Event Channels (Pure SO)")]
        [SerializeField] private GraphicsSettingsSnapshotEventChannelSO _snapshotEvent;
        [SerializeField] private GraphicsSettingsActionEventChannelSO _actionEvent;

        [Header("Root & Labels")]
        [SerializeField] private GameObject _panelRoot;
        [SerializeField] private Text _hardwareBadgeText;
        [SerializeField] private Text _statusText;

        [Header("Preset Buttons (0=Low, 1=Medium, 2=High, 3=Ultra)")]
        [SerializeField] private Button[] _presetButtons;
        [SerializeField] private Image[] _presetBackgrounds;

        [Header("Sliders & Readouts")]
        [SerializeField] private Slider _renderDistanceSlider;
        [SerializeField] private Text _renderDistanceValue;
        [SerializeField] private Slider _renderScaleSlider;
        [SerializeField] private Text _renderScaleValue;
        [SerializeField] private Slider _shadowDistanceSlider;
        [SerializeField] private Text _shadowDistanceValue;
        [SerializeField] private Slider _foliageDensitySlider;
        [SerializeField] private Text _foliageDensityValue;

        [Header("Cycle / Toggle Buttons & Readouts")]
        [SerializeField] private Button _msaaButton;
        [SerializeField] private Text _msaaValue;
        [SerializeField] private Button _shadowQualityButton;
        [SerializeField] private Text _shadowQualityValue;
        [SerializeField] private Button _postFxButton;
        [SerializeField] private Text _postFxValue;
        [SerializeField] private Button _vSyncButton;
        [SerializeField] private Text _vSyncValue;
        [SerializeField] private Button _targetFpsButton;
        [SerializeField] private Text _targetFpsValue;

        [Header("v35b Audio Mixer Bus Sliders (0..100%)")]
        [SerializeField] private Slider _masterVolSlider;
        [SerializeField] private Text _masterVolValue;
        [SerializeField] private Slider _musicVolSlider;
        [SerializeField] private Text _musicVolValue;
        [SerializeField] private Slider _sfxVolSlider;
        [SerializeField] private Text _sfxVolValue;
        [SerializeField] private Slider _ambienceVolSlider;
        [SerializeField] private Text _ambienceVolValue;
        [SerializeField] private Slider _uiVolSlider;
        [SerializeField] private Text _uiVolValue;

        [Header("Footer Buttons")]
        [SerializeField] private Button _resetAutoButton;
        [SerializeField] private Button _applyButton;
        [SerializeField] private Button _closeButton;

        private GraphicsSettingsData _draft;
        private bool _suppressCallbacks;

        private static readonly Color PresetIdleCol = new Color(0.11f, 0.16f, 0.24f, 0.96f);
        private static readonly Color PresetActiveCol = new Color(0.84f, 0.46f, 0.14f, 0.98f);

        public void Configure(
            GraphicsSettingsSnapshotEventChannelSO snapshotEvent,
            GraphicsSettingsActionEventChannelSO actionEvent,
            GameObject panelRoot,
            Text hardwareBadgeText,
            Text statusText,
            Button[] presetButtons,
            Image[] presetBackgrounds,
            Slider renderDistanceSlider, Text renderDistanceValue,
            Slider renderScaleSlider, Text renderScaleValue,
            Slider shadowDistanceSlider, Text shadowDistanceValue,
            Slider foliageDensitySlider, Text foliageDensityValue,
            Button msaaButton, Text msaaValue,
            Button shadowQualityButton, Text shadowQualityValue,
            Button postFxButton, Text postFxValue,
            Button vSyncButton, Text vSyncValue,
            Button targetFpsButton, Text targetFpsValue,
            Button resetAutoButton, Button applyButton, Button closeButton,
            Slider masterVolSlider = null, Text masterVolValue = null,
            Slider musicVolSlider = null, Text musicVolValue = null,
            Slider sfxVolSlider = null, Text sfxVolValue = null,
            Slider ambienceVolSlider = null, Text ambienceVolValue = null,
            Slider uiVolSlider = null, Text uiVolValue = null)
        {
            _snapshotEvent = snapshotEvent;
            _actionEvent = actionEvent;
            _panelRoot = panelRoot;
            _hardwareBadgeText = hardwareBadgeText;
            _statusText = statusText;
            _presetButtons = presetButtons;
            _presetBackgrounds = presetBackgrounds;
            _renderDistanceSlider = renderDistanceSlider; _renderDistanceValue = renderDistanceValue;
            _renderScaleSlider = renderScaleSlider; _renderScaleValue = renderScaleValue;
            _shadowDistanceSlider = shadowDistanceSlider; _shadowDistanceValue = shadowDistanceValue;
            _foliageDensitySlider = foliageDensitySlider; _foliageDensityValue = foliageDensityValue;
            _msaaButton = msaaButton; _msaaValue = msaaValue;
            _shadowQualityButton = shadowQualityButton; _shadowQualityValue = shadowQualityValue;
            _postFxButton = postFxButton; _postFxValue = postFxValue;
            _vSyncButton = vSyncButton; _vSyncValue = vSyncValue;
            _targetFpsButton = targetFpsButton; _targetFpsValue = targetFpsValue;
            _masterVolSlider = masterVolSlider; _masterVolValue = masterVolValue;
            _musicVolSlider = musicVolSlider; _musicVolValue = musicVolValue;
            _sfxVolSlider = sfxVolSlider; _sfxVolValue = sfxVolValue;
            _ambienceVolSlider = ambienceVolSlider; _ambienceVolValue = ambienceVolValue;
            _uiVolSlider = uiVolSlider; _uiVolValue = uiVolValue;
            _resetAutoButton = resetAutoButton;
            _applyButton = applyButton;
            _closeButton = closeButton;
        }

        private void OnEnable()
        {
            if (_snapshotEvent != null) _snapshotEvent.Raised += HandleSnapshot;
        }

        private void OnDisable()
        {
            if (_snapshotEvent != null) _snapshotEvent.Raised -= HandleSnapshot;
        }

        private void Start()
        {
            if (_presetButtons != null)
            {
                for (int i = 0; i < _presetButtons.Length; i++)
                {
                    int presetIdx = i;
                    if (_presetButtons[i] != null)
                    {
                        _presetButtons[i].onClick.AddListener(() => SelectPreset((GraphicsQualityPreset)presetIdx));
                    }
                }
            }

            if (_renderDistanceSlider != null) _renderDistanceSlider.onValueChanged.AddListener(OnRenderDistanceChanged);
            if (_renderScaleSlider != null) _renderScaleSlider.onValueChanged.AddListener(OnRenderScaleChanged);
            if (_shadowDistanceSlider != null) _shadowDistanceSlider.onValueChanged.AddListener(OnShadowDistanceChanged);
            if (_foliageDensitySlider != null) _foliageDensitySlider.onValueChanged.AddListener(OnFoliageDensityChanged);

            if (_masterVolSlider != null) _masterVolSlider.onValueChanged.AddListener(v => OnVolumeChanged(0, v));
            if (_musicVolSlider != null) _musicVolSlider.onValueChanged.AddListener(v => OnVolumeChanged(1, v));
            if (_sfxVolSlider != null) _sfxVolSlider.onValueChanged.AddListener(v => OnVolumeChanged(2, v));
            if (_ambienceVolSlider != null) _ambienceVolSlider.onValueChanged.AddListener(v => OnVolumeChanged(3, v));
            if (_uiVolSlider != null) _uiVolSlider.onValueChanged.AddListener(v => OnVolumeChanged(4, v));

            if (_msaaButton != null) _msaaButton.onClick.AddListener(CycleMsaa);
            if (_shadowQualityButton != null) _shadowQualityButton.onClick.AddListener(CycleShadowQuality);
            if (_postFxButton != null) _postFxButton.onClick.AddListener(TogglePostFx);
            if (_vSyncButton != null) _vSyncButton.onClick.AddListener(ToggleVSync);
            if (_targetFpsButton != null) _targetFpsButton.onClick.AddListener(CycleTargetFps);

            if (_resetAutoButton != null) _resetAutoButton.onClick.AddListener(() => Raise(GraphicsSettingsActionKind.ResetAutoDetect));
            if (_applyButton != null) _applyButton.onClick.AddListener(() => Raise(GraphicsSettingsActionKind.ApplySettings));
            if (_closeButton != null) _closeButton.onClick.AddListener(() => Raise(GraphicsSettingsActionKind.ClosePanel));

            if (_panelRoot != null) _panelRoot.SetActive(false);
        }

        private void Raise(GraphicsSettingsActionKind kind)
        {
            _actionEvent?.Raise(new GraphicsSettingsAction { kind = kind, data = _draft.Sanitized() });
        }

        private void HandleSnapshot(GraphicsSettingsSnapshot snap)
        {
            if (snap == null) return;
            if (_panelRoot != null) _panelRoot.SetActive(snap.isOpen);
            if (!snap.isOpen) return;

            _draft = snap.current.Sanitized();
            if (_hardwareBadgeText != null) _hardwareBadgeText.text = snap.hardwareSummary ?? string.Empty;
            if (_statusText != null) _statusText.text = snap.statusMessage ?? string.Empty;
            SyncControlsFromDraft();
        }

        private void SelectPreset(GraphicsQualityPreset preset)
        {
            float m = _draft.masterVolume, mu = _draft.musicVolume, sx = _draft.sfxVolume, am = _draft.ambienceVolume, ui = _draft.uiVolume;
            bool hadAudio = _draft.hasAudioVolumes;
            _draft = GraphicsSettingsCatalog.ForPreset(preset);
            if (hadAudio)
            {
                _draft.hasAudioVolumes = true;
                _draft.masterVolume = m;
                _draft.musicVolume = mu;
                _draft.sfxVolume = sx;
                _draft.ambienceVolume = am;
                _draft.uiVolume = ui;
            }
            if (_statusText != null) _statusText.text = $"Preset {preset.ToString().ToUpperInvariant()} staged — click APPLY";
            SyncControlsFromDraft();
        }

        private void OnVolumeChanged(int busIdx, float raw)
        {
            if (_suppressCallbacks) return;
            int pct = Mathf.Clamp(Mathf.RoundToInt(raw), 0, 100);
            float norm = pct / 100f;
            _draft.hasAudioVolumes = true;
            switch (busIdx)
            {
                case 0: _draft.masterVolume = norm; if (_masterVolValue != null) _masterVolValue.text = $"{pct}%"; break;
                case 1: _draft.musicVolume = norm; if (_musicVolValue != null) _musicVolValue.text = $"{pct}%"; break;
                case 2: _draft.sfxVolume = norm; if (_sfxVolValue != null) _sfxVolValue.text = $"{pct}%"; break;
                case 3: _draft.ambienceVolume = norm; if (_ambienceVolValue != null) _ambienceVolValue.text = $"{pct}%"; break;
                case 4: _draft.uiVolume = norm; if (_uiVolValue != null) _uiVolValue.text = $"{pct}%"; break;
            }
            if (_statusText != null) _statusText.text = "Audio mix updated — click APPLY to save";
        }

        private void MarkCustomDirty()
        {
            _draft.preset = GraphicsQualityPreset.Custom;
            if (_statusText != null) _statusText.text = "Unsaved changes — click APPLY";
            RefreshPresetHighlight();
        }

        private void OnRenderDistanceChanged(float raw)
        {
            if (_suppressCallbacks) return;
            int detailed = Mathf.Clamp(Mathf.RoundToInt(raw), 3, 7);
            _draft.detailedChunkRadius = detailed;
            _draft.lodChunkRadius = Mathf.Clamp(detailed * 2 + 2, 7, 16);
            if (_renderDistanceValue != null)
            {
                _renderDistanceValue.text = $"{_draft.detailedChunkRadius} / {_draft.lodChunkRadius} CHUNKS ({_draft.lodChunkRadius * 32}m)";
            }
            MarkCustomDirty();
        }

        private void OnRenderScaleChanged(float raw)
        {
            if (_suppressCallbacks) return;
            int pct = Mathf.Clamp(Mathf.RoundToInt(raw), 50, 100);
            _draft.renderScale = pct / 100f;
            if (_renderScaleValue != null) _renderScaleValue.text = $"{pct}%";
            MarkCustomDirty();
        }

        private void OnShadowDistanceChanged(float raw)
        {
            if (_suppressCallbacks) return;
            int dist = Mathf.Clamp(Mathf.RoundToInt(raw), 35, 140);
            _draft.shadowDistance = dist;
            if (_shadowDistanceValue != null) _shadowDistanceValue.text = $"{dist} m";
            MarkCustomDirty();
        }

        private void OnFoliageDensityChanged(float raw)
        {
            if (_suppressCallbacks) return;
            int pct = Mathf.Clamp(Mathf.RoundToInt(raw), 25, 100);
            _draft.foliageDensity = pct / 100f;
            if (_foliageDensityValue != null) _foliageDensityValue.text = $"{pct}%";
            MarkCustomDirty();
        }

        private void CycleMsaa()
        {
            _draft.msaaSamples = _draft.msaaSamples <= 1 ? 2 : (_draft.msaaSamples == 2 ? 4 : 1);
            MarkCustomDirty();
            RefreshValueLabels();
        }

        private void CycleShadowQuality()
        {
            _draft.shadowQuality = (_draft.shadowQuality + 1) % 4;
            MarkCustomDirty();
            RefreshValueLabels();
        }

        private void TogglePostFx()
        {
            _draft.postProcessingEnabled = !_draft.postProcessingEnabled;
            MarkCustomDirty();
            RefreshValueLabels();
        }

        private void ToggleVSync()
        {
            _draft.vSyncCount = _draft.vSyncCount > 0 ? 0 : 1;
            MarkCustomDirty();
            RefreshValueLabels();
        }

        private void CycleTargetFps()
        {
            _draft.targetFrameRate = _draft.targetFrameRate switch
            {
                30 => 60,
                60 => 120,
                120 => -1,
                _ => 30
            };
            MarkCustomDirty();
            RefreshValueLabels();
        }

        private void SyncControlsFromDraft()
        {
            _suppressCallbacks = true;
            if (_renderDistanceSlider != null) _renderDistanceSlider.SetValueWithoutNotify(_draft.detailedChunkRadius);
            if (_renderScaleSlider != null) _renderScaleSlider.SetValueWithoutNotify(Mathf.RoundToInt(_draft.renderScale * 100f));
            if (_shadowDistanceSlider != null) _shadowDistanceSlider.SetValueWithoutNotify(Mathf.RoundToInt(_draft.shadowDistance));
            if (_foliageDensitySlider != null) _foliageDensitySlider.SetValueWithoutNotify(Mathf.RoundToInt(_draft.foliageDensity * 100f));
            if (_masterVolSlider != null) _masterVolSlider.SetValueWithoutNotify(Mathf.RoundToInt(_draft.masterVolume * 100f));
            if (_musicVolSlider != null) _musicVolSlider.SetValueWithoutNotify(Mathf.RoundToInt(_draft.musicVolume * 100f));
            if (_sfxVolSlider != null) _sfxVolSlider.SetValueWithoutNotify(Mathf.RoundToInt(_draft.sfxVolume * 100f));
            if (_ambienceVolSlider != null) _ambienceVolSlider.SetValueWithoutNotify(Mathf.RoundToInt(_draft.ambienceVolume * 100f));
            if (_uiVolSlider != null) _uiVolSlider.SetValueWithoutNotify(Mathf.RoundToInt(_draft.uiVolume * 100f));
            _suppressCallbacks = false;
            RefreshPresetHighlight();
            RefreshValueLabels();
        }

        private void RefreshPresetHighlight()
        {
            if (_presetBackgrounds == null) return;
            for (int i = 0; i < _presetBackgrounds.Length; i++)
            {
                if (_presetBackgrounds[i] == null) continue;
                bool active = (int)_draft.preset == i;
                _presetBackgrounds[i].color = active ? PresetActiveCol : PresetIdleCol;
            }
        }

        private void RefreshValueLabels()
        {
            if (_renderDistanceValue != null)
            {
                _renderDistanceValue.text = $"{_draft.detailedChunkRadius} / {_draft.lodChunkRadius} CHUNKS ({_draft.lodChunkRadius * 32}m)";
            }
            if (_renderScaleValue != null) _renderScaleValue.text = $"{Mathf.RoundToInt(_draft.renderScale * 100f)}%";
            if (_shadowDistanceValue != null) _shadowDistanceValue.text = $"{Mathf.RoundToInt(_draft.shadowDistance)} m";
            if (_foliageDensityValue != null) _foliageDensityValue.text = $"{Mathf.RoundToInt(_draft.foliageDensity * 100f)}%";
            if (_msaaValue != null) _msaaValue.text = _draft.msaaSamples >= 4 ? "4X" : (_draft.msaaSamples >= 2 ? "2X" : "OFF");
            if (_shadowQualityValue != null)
            {
                _shadowQualityValue.text = _draft.shadowQuality switch
                {
                    0 => "OFF",
                    1 => "LOW",
                    2 => "MEDIUM",
                    _ => "HIGH"
                };
            }
            if (_postFxValue != null) _postFxValue.text = _draft.postProcessingEnabled ? "ON" : "OFF";
            if (_vSyncValue != null) _vSyncValue.text = _draft.vSyncCount > 0 ? "ON" : "OFF";
            if (_targetFpsValue != null)
            {
                _targetFpsValue.text = _draft.targetFrameRate < 0 ? "UNLIMITED" : $"{_draft.targetFrameRate} FPS";
            }
            if (_masterVolValue != null) _masterVolValue.text = $"{Mathf.RoundToInt(_draft.masterVolume * 100f)}%";
            if (_musicVolValue != null) _musicVolValue.text = $"{Mathf.RoundToInt(_draft.musicVolume * 100f)}%";
            if (_sfxVolValue != null) _sfxVolValue.text = $"{Mathf.RoundToInt(_draft.sfxVolume * 100f)}%";
            if (_ambienceVolValue != null) _ambienceVolValue.text = $"{Mathf.RoundToInt(_draft.ambienceVolume * 100f)}%";
            if (_uiVolValue != null) _uiVolValue.text = $"{Mathf.RoundToInt(_draft.uiVolume * 100f)}%";
        }
    }
}
