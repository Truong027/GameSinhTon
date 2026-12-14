using System;
using System.Collections.Generic;
using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Narrative
{
    public sealed class NarrativeManager : MonoBehaviour
    {
        [Header("Story Asset & Events")]
        [SerializeField] private TextAsset _inkAsset;
        [SerializeField] private NarrativeEventChannelSO _narrativeEventChannel;
        [SerializeField] private ItemDataSO[] _rewardCatalog = Array.Empty<ItemDataSO>();

        private readonly InkStoryRunner _runner = new InkStoryRunner();
        private readonly HashSet<string> _grantedKnots = new HashSet<string>(StringComparer.Ordinal);
        private IItemCollector _activeCollector;

        public bool IsDialogueOpen { get; private set; }

        private void Awake()
        {
            if (_inkAsset != null)
            {
                _runner.Load(_inkAsset.text);
            }
        }

        public void ConfigureRuntime(TextAsset inkAsset, NarrativeEventChannelSO channel, ItemDataSO[] rewardCatalog)
        {
            _inkAsset = inkAsset;
            _narrativeEventChannel = channel;
            _rewardCatalog = rewardCatalog ?? Array.Empty<ItemDataSO>();
            if (_inkAsset != null)
            {
                _runner.Load(_inkAsset.text);
            }
        }

        public void OpenKnot(string knotName, IItemCollector collector)
        {
            if (_inkAsset != null && _runner.Knots.Count == 0)
            {
                _runner.Load(_inkAsset.text);
            }

            _activeCollector = collector;
            InkKnotNode node = _runner.StartKnot(knotName);
            PublishNode(node);
        }

        public void SelectChoice(int choiceIndex)
        {
            if (!IsDialogueOpen) return;
            InkKnotNode next = _runner.Choose(choiceIndex);
            PublishNode(next);
        }

        public void CloseDialogue()
        {
            IsDialogueOpen = false;
            _narrativeEventChannel?.Raise(new NarrativePayload
            {
                isOpen = false,
                speaker = string.Empty,
                bodyText = string.Empty,
                endingId = string.Empty,
                choices = Array.Empty<NarrativeChoiceData>()
            });
        }

        private void PublishNode(InkKnotNode node)
        {
            if (node == null)
            {
                CloseDialogue();
                return;
            }

            IsDialogueOpen = true;
            GrantRewardsOnce(node);

            var choices = new NarrativeChoiceData[node.Choices.Count];
            for (int i = 0; i < node.Choices.Count; i++)
            {
                choices[i] = new NarrativeChoiceData
                {
                    index = i,
                    text = node.Choices[i].Text
                };
            }

            if (choices.Length == 0)
            {
                choices = new[]
                {
                    new NarrativeChoiceData { index = 0, text = "Continue" }
                };
            }

            _narrativeEventChannel?.Raise(new NarrativePayload
            {
                isOpen = true,
                speaker = node.Speaker,
                bodyText = string.Join("\n\n", node.Lines),
                endingId = node.EndingId,
                choices = choices
            });
        }

        private void GrantRewardsOnce(InkKnotNode node)
        {
            if (_activeCollector == null || node.GrantedItems.Count == 0) return;
            if (!_grantedKnots.Add(node.Name)) return;

            for (int i = 0; i < node.GrantedItems.Count; i++)
            {
                (string itemId, int count) grant = node.GrantedItems[i];
                ItemDataSO item = FindItemById(grant.itemId);
                if (item != null)
                {
                    _activeCollector.TryAddItem(item, grant.count);
                }
            }
        }

        private ItemDataSO FindItemById(string itemId)
        {
            if (_rewardCatalog == null) return null;
            for (int i = 0; i < _rewardCatalog.Length; i++)
            {
                if (_rewardCatalog[i] != null && string.Equals(_rewardCatalog[i].itemId, itemId, StringComparison.OrdinalIgnoreCase))
                {
                    return _rewardCatalog[i];
                }
            }
            return null;
        }
    }
}
