using System;
using System.Collections.Generic;
using System.Text;

namespace EmberIsle.Core
{
    public sealed class CropGrowthModel
    {
        public bool IsPlanted { get; private set; }
        public bool IsWatered { get; private set; }
        public float Elapsed { get; private set; }
        public float GrowDuration { get; private set; } = 40f;

        public bool IsMature => IsPlanted && Elapsed >= GrowDuration;
        public float Progress => !IsPlanted ? 0f : (GrowDuration <= 0.01f ? 1f : UnityEngine.Mathf.Clamp01(Elapsed / GrowDuration));

        public void Plant(float durationSeconds)
        {
            IsPlanted = true;
            IsWatered = false;
            Elapsed = 0f;
            GrowDuration = UnityEngine.Mathf.Max(1f, durationSeconds);
        }

        public bool Water()
        {
            if (!IsPlanted || IsWatered || IsMature) return false;
            IsWatered = true;
            return true;
        }

        public void Tick(float deltaTime)
        {
            if (!IsPlanted || IsMature || deltaTime <= 0f) return;
            float speed = IsWatered ? 2f : 1f;
            Elapsed = UnityEngine.Mathf.Min(GrowDuration, Elapsed + deltaTime * speed);
        }

        public void Reset()
        {
            IsPlanted = false;
            IsWatered = false;
            Elapsed = 0f;
        }
    }

    public static class FishingRegionResolver
    {
        private static readonly string[] CoveShallowDay = { "CoastalTrout", "SilverSardine", "CoastalMackerel", "SandFlounder", "SpottedMullet", "GreenKelp", "SeaGrapes", "SandDollarClam" };
        private static readonly string[] CoveShallowNight = { "SilverSardine", "TidepoolGoby", "TigerPrawn", "RazorClam", "MantisShrimp", "NoriSheet", "SeaCucumber", "SandFlounder" };
        private static readonly string[] LagoonShallowDay = { "LagoonPerch", "LagoonBream", "GoldenSnapper", "SeaBass", "EmeraldCatfish", "WakameFrond", "RedDulse", "CoastalScallop" };
        private static readonly string[] LagoonShallowNight = { "LagoonPerch", "EmeraldCatfish", "RedGrouper", "TidepoolGoby", "BlueMussel", "SpottedAbalone", "SeaGrapes", "SeaCucumber" };
        private static readonly string[] ReefShallowDay = { "CoastalTrout", "ReefParrotfish", "BlueTang", "ClownWrasse", "StripedTriggerfish", "CoralGrouper", "SunsetAngelfish", "RockOyster", "BlueMussel", "GiantClam" };
        private static readonly string[] ReefShallowNight = { "Lionfish", "MorayEel", "SpottedPuffer", "BarredBarracuda", "ReefOctopus", "SeaUrchin", "SpinyLobster", "TigerPrawn", "SpottedAbalone", "NoriSheet" };
        private static readonly string[] DeepDay = { "BluefinTuna", "IslandSalmon", "SilverSwordfish", "MahiMahi", "DeepCod", "KingHalibut", "KingCrab", "SpinyLobster", "GoldenCaviar" };
        private static readonly string[] DeepNight = { "BluefinTuna", "SilverSwordfish", "MoonlightLanternfish", "ObsidianSquid", "AbyssalAngler", "CrimsonOarfish", "KingCrab", "GoldenCaviar", "GiantClam" };

        private static readonly string[] AllCatchableIds =
        {
            "CoastalTrout", "LagoonPerch",
            "SilverSardine", "CoastalMackerel", "SandFlounder", "LagoonBream", "SpottedMullet",
            "GoldenSnapper", "SeaBass", "RedGrouper", "EmeraldCatfish", "TidepoolGoby",
            "ReefParrotfish", "BlueTang", "ClownWrasse", "Lionfish", "MorayEel",
            "StripedTriggerfish", "CoralGrouper", "SpottedPuffer", "BarredBarracuda", "SunsetAngelfish",
            "BluefinTuna", "IslandSalmon", "SilverSwordfish", "MahiMahi", "DeepCod",
            "MoonlightLanternfish", "ObsidianSquid", "KingHalibut", "AbyssalAngler", "CrimsonOarfish",
            "TigerPrawn", "KingCrab", "SpinyLobster", "RockOyster", "BlueMussel",
            "GiantClam", "CoastalScallop", "ReefOctopus", "SeaUrchin", "SpottedAbalone",
            "GreenKelp", "NoriSheet", "RedDulse", "SeaGrapes", "WakameFrond",
            "SeaCucumber", "SandDollarClam", "RazorClam", "MantisShrimp", "GoldenCaviar"
        };

        public static string ResolveFishId(RegionId region)
        {
            return region == RegionId.EmeraldLagoon ? "LagoonPerch" : "CoastalTrout";
        }

        public static string[] GetAllCatchableIds() => AllCatchableIds;

        public static string ResolveWeightedCatchId(RegionId region, bool isDeepWater, bool isNight, float luckBonus, float roll01)
        {
            string[] pool;
            if (isDeepWater)
            {
                pool = isNight ? DeepNight : DeepDay;
            }
            else if (region == RegionId.EmeraldLagoon)
            {
                pool = isNight ? LagoonShallowNight : LagoonShallowDay;
            }
            else if (region == RegionId.ShipwreckReef)
            {
                pool = isNight ? ReefShallowNight : ReefShallowDay;
            }
            else if (region == RegionId.SignalCliffs || region == RegionId.AshenCaldera)
            {
                pool = isNight ? DeepNight : DeepDay;
            }
            else
            {
                pool = isNight ? CoveShallowNight : CoveShallowDay;
            }

            float clamped = UnityEngine.Mathf.Clamp01(roll01);
            // Higher AnglerLuck shifts cumulative probability gently toward rarer later entries in each pool
            float exponent = UnityEngine.Mathf.Clamp(1.0f - luckBonus * 0.48f, 0.52f, 1.0f);
            float biased = UnityEngine.Mathf.Pow(clamped, exponent);
            int idx = UnityEngine.Mathf.Clamp(UnityEngine.Mathf.FloorToInt(biased * pool.Length), 0, pool.Length - 1);
            return pool[idx];
        }
    }

    public sealed class TrapDurabilityModel
    {
        public int MaxCharges { get; }
        public int RemainingCharges { get; private set; }
        public bool IsArmed { get; private set; }
        public bool IsBroken => RemainingCharges <= 0;

        public TrapDurabilityModel(int maxCharges = 4)
        {
            MaxCharges = maxCharges < 1 ? 1 : maxCharges;
            RemainingCharges = MaxCharges;
            IsArmed = true;
        }

        public bool TryTrigger(out bool brokeNow)
        {
            brokeNow = false;
            if (!IsArmed || IsBroken) return false;
            IsArmed = false;
            RemainingCharges = RemainingCharges > 0 ? RemainingCharges - 1 : 0;
            brokeNow = RemainingCharges <= 0;
            return true;
        }

        public bool TryRearm()
        {
            if (IsArmed || IsBroken) return false;
            IsArmed = true;
            return true;
        }

        public void Repair()
        {
            RemainingCharges = MaxCharges;
            IsArmed = true;
        }
    }

    [Serializable]
    public sealed class BlueprintRequirementState
    {
        public ItemDataSO item;
        public int requiredCount;
        public int deliveredCount;

        public int Remaining => requiredCount > deliveredCount ? requiredCount - deliveredCount : 0;
        public bool IsSatisfied => deliveredCount >= requiredCount;
    }

    public sealed class BlueprintProgressModel
    {
        private readonly List<BlueprintRequirementState> _requirements = new List<BlueprintRequirementState>(4);

        public IReadOnlyList<BlueprintRequirementState> Requirements => _requirements;

        public int TotalRequired
        {
            get
            {
                int sum = 0;
                for (int i = 0; i < _requirements.Count; i++) sum += _requirements[i].requiredCount;
                return sum;
            }
        }

        public int TotalDelivered
        {
            get
            {
                int sum = 0;
                for (int i = 0; i < _requirements.Count; i++) sum += _requirements[i].deliveredCount;
                return sum;
            }
        }

        public bool IsComplete
        {
            get
            {
                for (int i = 0; i < _requirements.Count; i++)
                {
                    if (!_requirements[i].IsSatisfied) return false;
                }
                return true;
            }
        }

        public float Progress
        {
            get
            {
                int req = TotalRequired;
                return req <= 0 ? 1f : UnityEngine.Mathf.Clamp01((float)TotalDelivered / req);
            }
        }

        public BlueprintProgressModel(IngredientAmount[] cost)
        {
            if (cost == null) return;
            for (int i = 0; i < cost.Length; i++)
            {
                if (cost[i].item == null || cost[i].count <= 0) continue;
                _requirements.Add(new BlueprintRequirementState
                {
                    item = cost[i].item,
                    requiredCount = cost[i].count,
                    deliveredCount = 0
                });
            }
        }

        public bool NeedsItem(ItemDataSO item)
        {
            if (item == null) return false;
            for (int i = 0; i < _requirements.Count; i++)
            {
                if (_requirements[i].item == item && !_requirements[i].IsSatisfied) return true;
            }
            return false;
        }

        public bool TryContribute(ItemDataSO item)
        {
            if (item == null) return false;
            for (int i = 0; i < _requirements.Count; i++)
            {
                BlueprintRequirementState req = _requirements[i];
                if (req.item == item && !req.IsSatisfied)
                {
                    req.deliveredCount++;
                    return true;
                }
            }
            return false;
        }

        public ItemDataSO GetNextMissingItem()
        {
            for (int i = 0; i < _requirements.Count; i++)
            {
                if (!_requirements[i].IsSatisfied) return _requirements[i].item;
            }
            return null;
        }

        public string GetSummaryText()
        {
            if (_requirements.Count == 0) return "Ready";
            var sb = new StringBuilder(64);
            for (int i = 0; i < _requirements.Count; i++)
            {
                if (i > 0) sb.Append(" | ");
                BlueprintRequirementState req = _requirements[i];
                string label = req.item != null ? req.item.displayName : "Material";
                sb.Append(label).Append(' ').Append(req.deliveredCount).Append('/').Append(req.requiredCount);
            }
            return sb.ToString();
        }
    }
}
