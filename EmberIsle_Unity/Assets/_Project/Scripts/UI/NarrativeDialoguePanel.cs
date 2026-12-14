using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using EmberIsle.Core;
using EmberIsle.Narrative;

namespace EmberIsle.UI
{
    public sealed class NarrativeDialoguePanel : MonoBehaviour
    {
        [SerializeField] private NarrativeEventChannelSO _narrativeEvent;
        [SerializeField] private GameObject _root;
        [SerializeField] private Text _speakerText;
        [SerializeField] private Text _bodyText;
        [SerializeField] private Button[] _choiceButtons;
        [SerializeField] private Text[] _choiceTexts;

        private NarrativeManager _manager;
        private int _activeChoiceCount;

        public void Configure(
            NarrativeEventChannelSO narrativeEvent,
            GameObject root,
            Text speakerText,
            Text bodyText,
            Button[] choiceButtons,
            Text[] choiceTexts)
        {
            _narrativeEvent = narrativeEvent;
            _root = root;
            _speakerText = speakerText;
            _bodyText = bodyText;
            _choiceButtons = choiceButtons;
            _choiceTexts = choiceTexts;
        }

        private void Awake()
        {
            _manager = FindFirstObjectByType<NarrativeManager>();
        }

        private void OnEnable()
        {
            if (_narrativeEvent != null) _narrativeEvent.Raised += HandleNarrative;
        }

        private void OnDisable()
        {
            if (_narrativeEvent != null) _narrativeEvent.Raised -= HandleNarrative;
        }

        private void Start()
        {
            if (_root != null) _root.SetActive(false);
            if (_choiceButtons != null)
            {
                for (int i = 0; i < _choiceButtons.Length; i++)
                {
                    int idx = i;
                    if (_choiceButtons[i] != null)
                    {
                        _choiceButtons[i].onClick.AddListener(() => _manager?.SelectChoice(idx));
                    }
                }
            }
        }

        private void Update()
        {
            if (_root == null || !_root.activeSelf || _manager == null) return;
            Keyboard kb = Keyboard.current;
            if (kb == null) return;

            if (_activeChoiceCount >= 1 && kb.digit1Key.wasPressedThisFrame) _manager.SelectChoice(0);
            else if (_activeChoiceCount >= 2 && kb.digit2Key.wasPressedThisFrame) _manager.SelectChoice(1);
            else if (_activeChoiceCount >= 3 && kb.digit3Key.wasPressedThisFrame) _manager.SelectChoice(2);
            else if (_activeChoiceCount >= 4 && kb.digit4Key.wasPressedThisFrame) _manager.SelectChoice(3);
        }

        private void HandleNarrative(NarrativePayload payload)
        {
            if (_root == null) return;
            _root.SetActive(payload != null && payload.isOpen);
            if (payload == null || !payload.isOpen) return;

            if (_speakerText != null) _speakerText.text = payload.speaker;
            if (_bodyText != null) _bodyText.text = payload.bodyText;

            _activeChoiceCount = payload.choices != null ? payload.choices.Length : 0;
            if (_choiceButtons != null)
            {
                for (int i = 0; i < _choiceButtons.Length; i++)
                {
                    bool visible = i < _activeChoiceCount;
                    if (_choiceButtons[i] != null) _choiceButtons[i].gameObject.SetActive(visible);
                    if (visible && _choiceTexts != null && i < _choiceTexts.Length && _choiceTexts[i] != null)
                    {
                        _choiceTexts[i].text = $"[{i + 1}] {payload.choices[i].text}";
                    }
                }
            }
        }
    }
}
