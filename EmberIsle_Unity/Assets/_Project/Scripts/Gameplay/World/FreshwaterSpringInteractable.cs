using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Gameplay
{
    public sealed class FreshwaterSpringInteractable : MonoBehaviour, IInteractable
    {
        private ISfxService _sfx;

        private void Awake()
        {
            _sfx = FindAnyObjectByType<AudioManager>();
        }

        public string GetPromptLabel(IItemCollector collector) => "Drink from Freshwater Spring";
        public string GetPromptSubLabel(IItemCollector collector) => "Emerald Lagoon (+40 Thirst)";
        public bool CanInteract(IItemCollector collector) => collector is PlayerSurvivalController;

        public void Interact(IItemCollector collector)
        {
            if (collector is PlayerSurvivalController psc)
            {
                _sfx?.PlaySfx(SfxKind.WaterSplash, transform.position, 0.75f);
                psc.DrinkFreshwater(40f);
            }
        }
    }
}
