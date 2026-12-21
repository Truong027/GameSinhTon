using System;
using UnityEngine;

namespace EmberIsle.Core
{
    [CreateAssetMenu(menuName = "EmberIsle/Events/Cooking Pot Action Event Channel", fileName = "Ev_CookingPotAction")]
    public sealed class CookingPotActionEventChannelSO : ScriptableObject
    {
        public event Action<CookingPotAction> Raised;
        public void Raise(CookingPotAction action) => Raised?.Invoke(action);
    }
}
