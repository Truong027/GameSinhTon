using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using EmberIsle.Core;

namespace EmberIsle.UI
{
    public sealed class CharacterCreationPanel : MonoBehaviour
    {
        [Header("Event Channels (Pure SO)")]
        [SerializeField] private CharacterCreatorStateEventChannelSO _creatorStateEvent;
        [SerializeField] private CharacterProfileEventChannelSO _liveProfileEvent;
        [SerializeField] private CharacterProfileEventChannelSO _confirmCharacterEvent;
        [SerializeField] private CharacterProfileSO _profile;

        [Header("UI Controls")]
        [SerializeField] private GameObject _root;
        [SerializeField] private Text _modeSubtitleText;
        [SerializeField] private InputField _nameInputField;
        [SerializeField] private Button[] _bodyButtons;
        [SerializeField] private Button[] _hairButtons;
        [SerializeField] private Button[] _hairColorButtons;
        [SerializeField] private Button[] _skinButtons;
        [SerializeField] private Button[] _eyeButtons;
        [SerializeField] private Button[] _facialHairButtons;
        [SerializeField] private Button[] _accessoryButtons;
        [SerializeField] private Button[] _outfitButtons;
        [SerializeField] private Button _rotateLeftBtn;
        [SerializeField] private Button _rotateRightBtn;
        [SerializeField] private Button _randomizeBtn;
        [SerializeField] private Button _confirmButton;
        [SerializeField] private CharacterPreviewStageController _previewStage;

        private CharacterAppearanceData _draft;
        private readonly System.Random _rng = new System.Random();

        private static readonly Color SelectedBg = new Color(0.96f, 0.58f, 0.14f, 0.90f);
        private static readonly Color IdleBg = new Color(0.11f, 0.16f, 0.24f, 0.90f);

        public void Configure(
            CharacterCreatorStateEventChannelSO creatorStateEvent,
            CharacterProfileEventChannelSO liveProfileEvent,
            CharacterProfileEventChannelSO confirmCharacterEvent,
            CharacterProfileSO profile,
            GameObject root,
            Text modeSubtitleText,
            InputField nameInputField,
            Button[] bodyButtons,
            Button[] hairButtons,
            Button[] hairColorButtons,
            Button[] skinButtons,
            Button[] eyeButtons,
            Button[] facialHairButtons,
            Button[] accessoryButtons,
            Button[] outfitButtons,
            Button rotateLeftBtn,
            Button rotateRightBtn,
            Button randomizeBtn,
            Button confirmButton,
            CharacterPreviewStageController previewStage)
        {
            _creatorStateEvent = creatorStateEvent;
            _liveProfileEvent = liveProfileEvent;
            _confirmCharacterEvent = confirmCharacterEvent;
            _profile = profile;
            _root = root;
            _modeSubtitleText = modeSubtitleText;
            _nameInputField = nameInputField;
            _bodyButtons = bodyButtons;
            _hairButtons = hairButtons;
            _hairColorButtons = hairColorButtons;
            _skinButtons = skinButtons;
            _eyeButtons = eyeButtons;
            _facialHairButtons = facialHairButtons;
            _accessoryButtons = accessoryButtons;
            _outfitButtons = outfitButtons;
            _rotateLeftBtn = rotateLeftBtn;
            _rotateRightBtn = rotateRightBtn;
            _randomizeBtn = randomizeBtn;
            _confirmButton = confirmButton;
            _previewStage = previewStage;
        }

        private void OnEnable()
        {
            if (_creatorStateEvent != null) _creatorStateEvent.Raised += HandleCreatorState;
        }

        private void OnDisable()
        {
            if (_creatorStateEvent != null) _creatorStateEvent.Raised -= HandleCreatorState;
        }

        private void Start()
        {
            WireControls();
            if (_root != null) _root.SetActive(false);
        }

        private void WireControls()
        {
            if (_nameInputField != null)
            {
                _nameInputField.onValueChanged.AddListener(val =>
                {
                    _draft.survivorName = val;
                    PushLivePreview();
                });
            }

            BindArray(_bodyButtons, SelectBody);
            BindArray(_hairButtons, SelectHair);
            BindArray(_hairColorButtons, SelectHairColor);
            BindArray(_skinButtons, SelectSkin);
            BindArray(_eyeButtons, SelectEyeColor);
            BindArray(_facialHairButtons, SelectFacialHair);
            BindArray(_accessoryButtons, SelectAccessory);
            BindArray(_outfitButtons, SelectOutfit);

            _rotateLeftBtn?.onClick.AddListener(() => _previewStage?.RotateBy(-30f));
            _rotateRightBtn?.onClick.AddListener(() => _previewStage?.RotateBy(30f));
            _randomizeBtn?.onClick.AddListener(RandomizeAppearance);
            _confirmButton?.onClick.AddListener(ConfirmSelection);
        }

        private static void BindArray(Button[] buttons, System.Action<int> handler)
        {
            if (buttons == null) return;
            for (int i = 0; i < buttons.Length; i++)
            {
                int idx = i;
                buttons[i]?.onClick.AddListener(() => handler(idx));
            }
        }

        private void HandleCreatorState(CharacterCreatorState state)
        {
            if (_root != null) _root.SetActive(state.isOpen);
            _previewStage?.SetCameraEnabled(state.isOpen);
            if (!state.isOpen) return;

            _draft = _profile != null ? _profile.Sanitize(state.initialAppearance) : state.initialAppearance;
            if (_modeSubtitleText != null)
                _modeSubtitleText.text = $"MODE: {state.modeDisplayName?.ToUpperInvariant() ?? "SURVIVAL"}";
            if (_nameInputField != null)
                _nameInputField.text = string.IsNullOrEmpty(_draft.survivorName) ? "Castaway" : _draft.survivorName;

            RefreshHighlights();
            PushLivePreview();
        }

        private void Update()
        {
            if (_root == null || !_root.activeSelf) return;

            Gamepad pad = Gamepad.current;
            if (pad != null)
            {
                float rx = pad.rightStick.ReadValue().x;
                if (Mathf.Abs(rx) > 0.12f) _previewStage?.RotateBy(-rx * 130f * Time.unscaledDeltaTime);
            }
        }

        public void SelectBody(int idx) { _draft.bodyPreset = idx; RefreshHighlights(); PushLivePreview(); }
        public void SelectHair(int idx) { _draft.hairStyle = idx; RefreshHighlights(); PushLivePreview(); }
        public void SelectHairColor(int idx) { _draft.hairColorIndex = idx; RefreshHighlights(); PushLivePreview(); }
        public void SelectSkin(int idx) { _draft.skinToneIndex = idx; RefreshHighlights(); PushLivePreview(); }
        public void SelectEyeColor(int idx) { _draft.eyeColorIndex = idx; RefreshHighlights(); PushLivePreview(); }
        public void SelectFacialHair(int idx) { _draft.facialHairIndex = idx; RefreshHighlights(); PushLivePreview(); }
        public void SelectAccessory(int idx) { _draft.accessoryIndex = idx; RefreshHighlights(); PushLivePreview(); }
        public void SelectOutfit(int idx) { _draft.outfitIndex = idx; RefreshHighlights(); PushLivePreview(); }

        public void RandomizeAppearance()
        {
            if (_profile == null) return;
            string nm = _nameInputField != null ? _nameInputField.text : _draft.survivorName;
            _draft = _profile.CreateRandom(_rng, nm);
            RefreshHighlights();
            PushLivePreview();
        }

        public void ConfirmSelection()
        {
            _draft.survivorName = _nameInputField != null ? _nameInputField.text : _draft.survivorName;
            if (_profile != null) _draft = _profile.Sanitize(_draft);
            _draft.hasCreatedCharacter = true;
            _confirmCharacterEvent?.Raise(_draft);
        }

        private void PushLivePreview()
        {
            _previewStage?.ApplyAppearance(_draft);
            _liveProfileEvent?.Raise(_draft);
        }

        private void RefreshHighlights()
        {
            HighlightArray(_bodyButtons, _draft.bodyPreset);
            HighlightArray(_hairButtons, _draft.hairStyle);
            HighlightArray(_facialHairButtons, _draft.facialHairIndex);
            HighlightArray(_accessoryButtons, _draft.accessoryIndex);
            HighlightArray(_outfitButtons, _draft.outfitIndex);

            HighlightSwatches(_skinButtons, _draft.skinToneIndex, i => _profile != null ? _profile.GetSkinColor(i) : Color.white);
            HighlightSwatches(_hairColorButtons, _draft.hairColorIndex, i => _profile != null ? _profile.GetHairColor(i) : Color.white);
            HighlightSwatches(_eyeButtons, _draft.eyeColorIndex, i => _profile != null ? _profile.GetEyeColor(i) : Color.white);
        }

        private static void HighlightSwatches(Button[] btns, int selectedIdx, System.Func<int, Color> colorLookup)
        {
            if (btns == null) return;
            for (int i = 0; i < btns.Length; i++)
            {
                if (btns[i] == null) continue;
                Color sw = colorLookup(i);
                Image img = btns[i].GetComponent<Image>();
                if (img != null) img.color = sw;
                UiMicroInteraction micro = btns[i].GetComponent<UiMicroInteraction>();
                if (micro != null) micro.SetBaseColor(sw);

                Outline ol = btns[i].GetComponent<Outline>();
                if (ol != null)
                {
                    ol.effectColor = i == selectedIdx ? new Color(0.96f, 0.62f, 0.14f, 1f) : new Color(1f, 1f, 1f, 0.25f);
                    ol.effectDistance = i == selectedIdx ? new Vector2(3f, -3f) : new Vector2(1f, -1f);
                }
            }
        }

        private static void HighlightArray(Button[] btns, int selectedIdx)
        {
            if (btns == null) return;
            for (int i = 0; i < btns.Length; i++)
            {
                if (btns[i] == null) continue;
                Color col = i == selectedIdx ? SelectedBg : IdleBg;
                Image img = btns[i].GetComponent<Image>();
                if (img != null) img.color = col;
                UiMicroInteraction micro = btns[i].GetComponent<UiMicroInteraction>();
                if (micro != null) micro.SetBaseColor(col);
            }
        }
    }

    public sealed class CharacterTurntableDrag : MonoBehaviour, IDragHandler
    {
        [SerializeField] private CharacterPreviewStageController _stage;
        public void Configure(CharacterPreviewStageController stage) => _stage = stage;
        public void OnDrag(PointerEventData eventData) => _stage?.RotateBy(-eventData.delta.x * 0.6f);
    }
}
