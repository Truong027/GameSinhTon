using System;
using UnityEngine;

namespace EmberIsle.Core
{
    [CreateAssetMenu(menuName = "EmberIsle/Events/Graphics Settings Action Event Channel", fileName = "Ev_GraphicsSettingsAction")]
    public sealed class GraphicsSettingsActionEventChannelSO : ScriptableObject
    {
        public event Action<GraphicsSettingsAction> Raised;
        public void Raise(GraphicsSettingsAction action) => Raised?.Invoke(action);
    }
}
