/// <summary>
/// Defines one Spirit Essence tier and its permanent base value.
/// </summary>
public class Essence
{
    /// <summary>Number of essence tiers available in the game.</summary>
    public const int MaximumTier = 17;

    /// <summary>Tier 1 base sale value, before permanent multipliers.</summary>
    public const decimal BaseValue = 0.25m;

    /// <summary>Each successive essence tier is worth five times the previous tier's base value.</summary>
    public const decimal ValueMultiplierPerTier = 5m;

    /// <summary>Current Spirit Essence tier, from 1 through <see cref="MaximumTier"/>.</summary>
    public int essence_tier { get; private set; }

    /// <summary>Display name shown in the essence progression menu.</summary>
    public string name { get; set; }

    /// <summary>Base value before essence-value upgrades, Awakening Sigils, and transit bonuses.</summary>
    public decimal base_value { get; set; }

    public Essence()
        : this(1)
    {
    }

    public Essence(int tier)
    {
        if (tier < 1 || tier > MaximumTier)
        {
            throw new System.ArgumentOutOfRangeException("tier");
        }

        essence_tier = tier;
        name = "Spirit Essence Tier " + tier;
        base_value = GetBaseValue(tier);
    }

    public static decimal GetBaseValue(int tier)
    {
        if (tier < 1 || tier > MaximumTier)
        {
            throw new System.ArgumentOutOfRangeException("tier");
        }

        // Calculate from the base rather than storing a separate value for every tier.
        decimal baseValue = BaseValue;
        for (int previousTier = 1; previousTier < tier; previousTier++)
        {
            baseValue *= ValueMultiplierPerTier;
        }

        return baseValue;
    }
}