using System;

public enum AcademyRelicType
{
    EssenceLens,
    CourierWayfinder,
    SummoningBell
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

    public static long GetMarkCost(AcademyRelicType type, int tier, int increment = 1)
    {
        ValidateTier(tier);
        if (increment < 0) throw new ArgumentOutOfRangeException("increment");
        return GetBaseMarkCost(type) + (long)((tier - 1) / 4) * increment;
    }

    public static long GetShardCost(AcademyRelicType type, int tier, int increment = 5)
    {
        ValidateTier(tier);
        if (increment < 0) throw new ArgumentOutOfRangeException("increment");
        return GetBaseMarkCost(type) * 5L - 5L + (long)increment * (tier - 1);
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
