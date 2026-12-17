using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Gameplay
{
    public sealed class JournalRelicInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string _knotName = "castaway_journal_1";
        [SerializeField] private string _promptTitle = "Inspect Castaway Journal";
        [SerializeField] private string _subTitle = "Read survivor notes";

        public void Configure(string knotName, string promptTitle, string subTitle)
        {
            _knotName = knotName;
            _promptTitle = promptTitle;
            _subTitle = subTitle;
        }

        public string GetPromptLabel(IItemCollector collector) => _promptTitle;
        public string GetPromptSubLabel(IItemCollector collector) => _subTitle;
        public bool CanInteract(IItemCollector collector) => collector != null;
        public void Interact(IItemCollector collector) => collector.OpenNarrativeKnot(_knotName);
    }
}
