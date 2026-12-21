using System;
using UnityEngine;

namespace EmberIsle.Core
{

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
        public string activeBuffsSummary;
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

    [Serializable]
    public struct InteractionPromptData
    {
        public bool visible;
        public string actionKey;
        public string label;
        public string subLabel;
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
}
