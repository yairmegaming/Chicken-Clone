using System;

public enum AcademyResearchType
{
    SpiritAttunement,
    EssenceAlchemy,
    CourierRouting
}

/// <summary>Permanent research purchased with Awakening Sigils.</summary>
public class AcademyResearch
{
    public const int MaximumLevel = 65;
    public const int LevelsUnlockedPerRealm = 5;
    public const int FirstUnlockRealm = 4;
    public const long FirstLevelCost = 352L;
    public const decimal LevelCostGrowth = 1.1381m;
    private readonly long firstLevelCost;
    private readonly decimal levelCostGrowth;

    public AcademyResearch() : this(FirstLevelCost, LevelCostGrowth)
    {
    }

    internal AcademyResearch(long firstCost, decimal growth)
    {
        firstLevelCost = firstCost;
        levelCostGrowth = growth;
    }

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

        long cost = firstLevelCost;
        for (int purchasedLevel = 0; purchasedLevel < level; purchasedLevel++)
        {
            cost = decimal.ToInt64(decimal.Ceiling(cost * levelCostGrowth));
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
