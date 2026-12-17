using System;
using UnityEngine;

namespace EmberIsle.Core
{
    [CreateAssetMenu(menuName = "EmberIsle/Events/Craft Request Event Channel", fileName = "Ev_CraftRequest")]
    public sealed class CraftRequestEventChannelSO : ScriptableObject
    {
        public event Action<CraftingRecipeSO> Raised;
        public void Raise(CraftingRecipeSO recipe) => Raised?.Invoke(recipe);
    }
}
