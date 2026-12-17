using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Gameplay
{
    public sealed class WorkbenchStation : MonoBehaviour, IStationProvider, IInteractable
    {
        public CraftingStationType StationType => CraftingStationType.Workbench;
        public string GetPromptLabel(IItemCollector collector) => "Workbench (Open [Tab] near bench)";
        public string GetPromptSubLabel(IItemCollector collector) => "Unlocks Bow, Pickaxe, Soup & Tools";
        public bool CanInteract(IItemCollector collector) => true;

        public void Interact(IItemCollector collector)
        {
            if (collector is PlayerSurvivalController psc)
            {
                psc.ShowToast("Press [Tab] beside Workbench to craft Tier-2 gear!");
            }
        }
    }
}
