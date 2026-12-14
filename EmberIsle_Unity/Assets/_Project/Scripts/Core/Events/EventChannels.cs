using System;
using UnityEngine;

namespace EmberIsle.Core
{
    [CreateAssetMenu(menuName = "EmberIsle/Events/Void Event Channel", fileName = "Ev_Void")]
    public sealed class VoidEventChannelSO : ScriptableObject
    {
        public event Action Raised;
        public void Raise() => Raised?.Invoke();
    }

    [CreateAssetMenu(menuName = "EmberIsle/Events/Float Event Channel", fileName = "Ev_Float")]
    public sealed class FloatEventChannelSO : ScriptableObject
    {
        public event Action<float> Raised;
        public void Raise(float value) => Raised?.Invoke(value);
    }

    [CreateAssetMenu(menuName = "EmberIsle/Events/String Event Channel", fileName = "Ev_String")]
    public sealed class StringEventChannelSO : ScriptableObject
    {
        public event Action<string> Raised;
        public void Raise(string value) => Raised?.Invoke(value);
    }

    [CreateAssetMenu(menuName = "EmberIsle/Events/Item Event Channel", fileName = "Ev_Item")]
    public sealed class ItemEventChannelSO : ScriptableObject
    {
        public event Action<ItemDataSO> Raised;
        public void Raise(ItemDataSO item) => Raised?.Invoke(item);
    }

    [Serializable]
    public struct FoodSlotSnapshot
    {
        public ItemDataSO food;
        public float remainingRatio;
    }

    [Serializable]
    public struct VitalsSnapshot
    {
        public float hp;
        public float maxHp;
        public float stamina;
        public float maxStamina;
        public float thirst;
        public float maxThirst;
        public float warmth;
        public float maxWarmth;
        public bool isSheltered;
        public bool isRested;
        public FoodSlotSnapshot slot0;
        public FoodSlotSnapshot slot1;
        public FoodSlotSnapshot slot2;
    }

    [CreateAssetMenu(menuName = "EmberIsle/Events/Vitals Event Channel", fileName = "Ev_Vitals")]
    public sealed class VitalsEventChannelSO : ScriptableObject
    {
        public event Action<VitalsSnapshot> Raised;
        public void Raise(VitalsSnapshot snapshot) => Raised?.Invoke(snapshot);
    }

    [Serializable]
    public struct TimeSnapshot
    {
        public int dayCount;
        public float normalizedTime;
        public bool isNight;
        public bool isBloodMoon;
        public float ambientTempCelsius;
    }

    [CreateAssetMenu(menuName = "EmberIsle/Events/Time Event Channel", fileName = "Ev_Time")]
    public sealed class TimeEventChannelSO : ScriptableObject
    {
        public event Action<TimeSnapshot> Raised;
        public void Raise(TimeSnapshot snapshot) => Raised?.Invoke(snapshot);
    }

    [Serializable]
    public struct InteractionPromptData
    {
        public bool visible;
        public string actionKey;
        public string label;
        public string subLabel;
    }

    [CreateAssetMenu(menuName = "EmberIsle/Events/Interaction Prompt Event Channel", fileName = "Ev_InteractPrompt")]
    public sealed class InteractionPromptEventChannelSO : ScriptableObject
    {
        public event Action<InteractionPromptData> Raised;
        public void Raise(InteractionPromptData data) => Raised?.Invoke(data);
    }

    [Serializable]
    public struct NarrativeChoiceData
    {
        public int index;
        public string text;
    }

    [Serializable]
    public sealed class NarrativePayload
    {
        public bool isOpen;
        public string speaker;
        public string bodyText;
        public string endingId;
        public NarrativeChoiceData[] choices = Array.Empty<NarrativeChoiceData>();
    }

    [CreateAssetMenu(menuName = "EmberIsle/Events/Narrative Event Channel", fileName = "Ev_Narrative")]
    public sealed class NarrativeEventChannelSO : ScriptableObject
    {
        public event Action<NarrativePayload> Raised;
        public void Raise(NarrativePayload payload) => Raised?.Invoke(payload);
    }
}
