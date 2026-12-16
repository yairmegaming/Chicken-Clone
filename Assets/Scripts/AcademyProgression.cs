using System;
using System.Collections.Generic;

public enum AcademyResearchType
{
    SpiritAttunement,
    EssenceAlchemy,
    CourierRouting
}

public enum AcademyRelicType
{
    EssenceLens,
    CourierWayfinder,
    SummoningBell
}

public static class AcademyRealmMilestones
{
    public static long GetMarkReward(int realm)
    {
        ValidateRealm(realm);
        return 2L * realm;
    }

    public static long GetShardReward(int realm)
    {
        ValidateRealm(realm);
        return 5L * realm;
    }

    public static long GetSigilReward(int realm)
    {
        ValidateRealm(realm);
        return realm % 4 == 0 ? 1L : 0L;
    }

    private static void ValidateRealm(int realm)
    {
        if (realm < 1 || realm > Essence.MaximumTier)
        {
            throw new ArgumentOutOfRangeException("realm");
        }
    }
}

public static class AcademyRelics
{
    public const int MaximumTier = Essence.MaximumTier;

    public static decimal GetMultiplier(int tier)
    {
        if (tier < 0 || tier > MaximumTier)
        {
            throw new ArgumentOutOfRangeException("tier");
        }

        decimal multiplier = 1m;
        for (int level = 0; level < tier; level++)
        {
            multiplier *= 1.10m;
        }

        return multiplier;
    }

    public static long GetMarkCost(AcademyRelicType type, int tier)
    {
        ValidateTier(tier);
        return GetBaseMarkCost(type) + (tier - 1) / 4;
    }

    public static long GetShardCost(AcademyRelicType type, int tier)
    {
        ValidateTier(tier);
        return GetBaseMarkCost(type) * 5L - 5L + 5L * (tier - 1);
    }

    private static long GetBaseMarkCost(AcademyRelicType type)
    {
        switch (type)
        {
            case AcademyRelicType.EssenceLens: return 2L;
            case AcademyRelicType.CourierWayfinder: return 3L;
            case AcademyRelicType.SummoningBell: return 4L;
            default: throw new ArgumentOutOfRangeException("type");
        }
    }

    private static void ValidateTier(int tier)
    {
        if (tier < 1 || tier > MaximumTier)
        {
            throw new ArgumentOutOfRangeException("tier");
        }
    }
}

/// <summary>Permanent research purchased with Awakening Sigils.</summary>
public class AcademyResearch
{
    public const int MaximumLevel = 65;
    public const int LevelsUnlockedPerRealm = 5;
    public const int FirstUnlockRealm = 4;
    public const long FirstLevelCost = 352L;
    public const decimal LevelCostGrowth = 1.1381m;

    public int spirit_attunement_level { get; private set; }
    public int essence_alchemy_level { get; private set; }
    public int courier_routing_level { get; private set; }

    public decimal spirit_generation_multiplier
    {
        get { return 1m + spirit_attunement_level * 0.05m; }
    }

    public decimal essence_value_multiplier
    {
        get { return 1m + essence_alchemy_level * 0.05m; }
    }

    public decimal courier_trip_multiplier
    {
        get { return 1m + courier_routing_level * 0.05m; }
    }

    public int GetLevel(AcademyResearchType type)
    {
        switch (type)
        {
            case AcademyResearchType.SpiritAttunement:
                return spirit_attunement_level;
            case AcademyResearchType.EssenceAlchemy:
                return essence_alchemy_level;
            case AcademyResearchType.CourierRouting:
                return courier_routing_level;
            default:
                throw new ArgumentOutOfRangeException("type");
        }
    }

    public long GetNextLevelCost(AcademyResearchType type)
    {
        int level = GetLevel(type);
        if (level >= MaximumLevel)
        {
            return 0L;
        }

        long cost = FirstLevelCost;
        for (int purchasedLevel = 0; purchasedLevel < level; purchasedLevel++)
        {
            cost = decimal.ToInt64(decimal.Ceiling(cost * LevelCostGrowth));
        }

        return cost;
    }

    public static int GetUnlockedLevelCap(int essenceTier)
    {
        int unlockedLevels = (essenceTier - FirstUnlockRealm + 1) * LevelsUnlockedPerRealm;
        return Math.Max(0, Math.Min(MaximumLevel, unlockedLevels));
    }

    public static int GetRealmRequiredForLevel(int level)
    {
        if (level < 1 || level > MaximumLevel)
        {
            throw new ArgumentOutOfRangeException("level");
        }

        return FirstUnlockRealm + (level - 1) / LevelsUnlockedPerRealm;
    }

    internal void Purchase(AcademyResearchType type)
    {
        switch (type)
        {
            case AcademyResearchType.SpiritAttunement:
                spirit_attunement_level++;
                break;
            case AcademyResearchType.EssenceAlchemy:
                essence_alchemy_level++;
                break;
            case AcademyResearchType.CourierRouting:
                courier_routing_level++;
                break;
            default:
                throw new ArgumentOutOfRangeException("type");
        }
    }

    internal void RestoreLevels(int spiritAttunement, int essenceAlchemy, int courierRouting)
    {
        if (spiritAttunement < 0 || spiritAttunement > MaximumLevel
            || essenceAlchemy < 0 || essenceAlchemy > MaximumLevel
            || courierRouting < 0 || courierRouting > MaximumLevel)
        {
            throw new ArgumentOutOfRangeException("research level");
        }

        spirit_attunement_level = spiritAttunement;
        essence_alchemy_level = essenceAlchemy;
        courier_routing_level = courierRouting;
    }
}

[Serializable]
public class AcademySaveData
{
    public const int CurrentVersion = 1;

    public int version = CurrentVersion;
    public long saved_at_utc_ticks;
    public string money;
    public string academy_spending;
    public string gross_earnings_since_ascension;
    public string lifetime_academy_spending;
    public string lifetime_earnings;
    public string lifetime_essence_delivered;
    public string lifetime_playtime_seconds;
    public string available_summoning_energy;
    public string seconds_until_next_summon;
    public string spirit_base_generation_rate;
    public int essence_tier;
    public int maximum_essence_tier_reached;
    public int spirit_hall_purchase_count;
    public long awakening_sigil_count;
    public long lifetime_spirits_summoned;
    public long lifetime_ascensions;
    public int summoning_button_held;
    public int spirit_generation_level;
    public int essence_alchemy_level;
    public int courier_routing_level;
    public long academy_marks;
    public long resonance_shards;
    public int crafted_relics;
    public int claimed_milestones;
    public int claimed_realm_milestones;
    public int relic_data_version;
    public int essence_lens_tier;
    public int courier_wayfinder_tier;
    public int summoning_bell_tier;
    public int active_trial_type = -1;
    public int trial_state;
    public string trial_progress;
    public string trial_seconds_remaining;
    public int trial_data_version;
    public AcademyTrialsSave trials;
    public int expedition_active;
    public int expedition_spirit_count;
    public string expedition_seconds_remaining;
    public List<int> spirit_hall_tiers = new List<int>();
    public List<CourierSaveData> couriers = new List<CourierSaveData>();
    public List<SpiritSaveData> spirits = new List<SpiritSaveData>();
    public List<TierUpgradeSaveData> tier_upgrades = new List<TierUpgradeSaveData>();
    public List<SpecialUpgradeSaveData> special_upgrades = new List<SpecialUpgradeSaveData>();
}

[Serializable]
public class CourierSaveData
{
    public int tier;
    public int tier11_capacity_level;
}

[Serializable]
public class SpiritSaveData
{
    public int location;
    public string remaining_transit_seconds;
}

[Serializable]
public class TierUpgradeSaveData
{
    public int tier;
    public int upgrade_type;
    public int percentage_level;
    public int multiplier_level;
}

[Serializable]
public class SpecialUpgradeSaveData
{
    public int category;
    public int tier;
    public int level;
    public int purchased;
}
