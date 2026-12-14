using UnityEngine;

namespace EmberIsle.Core
{
    public sealed class DayNightModel
    {
        public int DayCount { get; private set; }
        public float NormalizedTime { get; private set; }

        public bool IsNight => NormalizedTime >= 0.75f || NormalizedTime < 0.25f;

        public DayNightModel(int startDay = 1, float startNormalizedTime = 0.28f)
        {
            DayCount = Mathf.Max(1, startDay);
            NormalizedTime = Mathf.Repeat(startNormalizedTime, 1f);
        }

        public void Reset(int startDay, float startNormalizedTime)
        {
            DayCount = Mathf.Max(1, startDay);
            NormalizedTime = Mathf.Repeat(startNormalizedTime, 1f);
        }

        public bool IsBloodMoon(int bloodMoonIntervalDays)
        {
            return bloodMoonIntervalDays > 0 && IsNight && (DayCount % bloodMoonIntervalDays == 0);
        }

        public float GetAmbientTempCelsius(int bloodMoonIntervalDays)
        {
            // Peaks at 26C at noon (0.5), drops to 9C at midnight (0.0 / 1.0), 4C during Blood Moon
            float sunFactor = 0.5f - 0.5f * Mathf.Cos(NormalizedTime * Mathf.PI * 2f);
            float baseTemp = Mathf.Lerp(9f, 26f, sunFactor);
            if (IsBloodMoon(bloodMoonIntervalDays))
            {
                baseTemp -= 5f;
            }
            return baseTemp;
        }

        public bool Advance(float deltaTime, float dayLengthSeconds, int bloodMoonIntervalDays, out bool enteredNight, out bool enteredBloodMoon)
        {
            enteredNight = false;
            enteredBloodMoon = false;
            if (deltaTime <= 0f || dayLengthSeconds <= 0f) return false;

            bool wasNight = IsNight;
            bool wasBloodMoon = IsBloodMoon(bloodMoonIntervalDays);

            NormalizedTime += deltaTime / dayLengthSeconds;
            while (NormalizedTime >= 1f)
            {
                NormalizedTime -= 1f;
                DayCount++;
            }

            bool nowNight = IsNight;
            bool nowBloodMoon = IsBloodMoon(bloodMoonIntervalDays);

            enteredNight = !wasNight && nowNight;
            enteredBloodMoon = !wasBloodMoon && nowBloodMoon;
            return true;
        }

        public TimeSnapshot ToSnapshot(int bloodMoonIntervalDays)
        {
            return new TimeSnapshot
            {
                dayCount = DayCount,
                normalizedTime = NormalizedTime,
                isNight = IsNight,
                isBloodMoon = IsBloodMoon(bloodMoonIntervalDays),
                ambientTempCelsius = GetAmbientTempCelsius(bloodMoonIntervalDays)
            };
        }
    }
}
