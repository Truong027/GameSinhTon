using UnityEngine;
using EmberIsle.Core;

namespace EmberIsle.Gameplay
{
    public sealed class RespawnBedStation : MonoBehaviour, IInteractable
    {
        public string GetPromptLabel(IItemCollector collector) => "Bind Respawn Bed";
        public string GetPromptSubLabel(IItemCollector collector) => "Sets wake-up point if you fall";
        public bool CanInteract(IItemCollector collector) => collector != null;

        public void Interact(IItemCollector collector)
        {
            collector.BindRespawnPoint(transform.position + Vector3.up * 0.4f);
        }
    }
}
