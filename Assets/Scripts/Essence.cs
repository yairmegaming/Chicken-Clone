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

    public string unique_effect_description { get; private set; }
    public decimal spirit_generation_multiplier { get; private set; }
    public decimal courier_trip_multiplier { get; private set; }
    public decimal essence_value_multiplier { get; private set; }
    public decimal spirit_hall_capacity_multiplier { get; private set; }
    public decimal summoning_recovery_multiplier { get; private set; }
    public decimal academy_production_multiplier { get; private set; }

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
        SetTierEffect(tier);
    }

    private void SetTierEffect(int tier)
    {
        spirit_generation_multiplier = 1m;
        courier_trip_multiplier = 1m;
        essence_value_multiplier = 1m;
        spirit_hall_capacity_multiplier = 1m;
        summoning_recovery_multiplier = 1m;
        academy_production_multiplier = 1m;
        unique_effect_description = "No unique academy effect";

        switch (tier)
        {
            case 3:
                spirit_generation_multiplier = 1.10m;
                unique_effect_description = "+10% spirit essence generation";
                break;
            case 6:
                courier_trip_multiplier = 1.10m;
                unique_effect_description = "+10% courier trips per minute";
                break;
            case 9:
                essence_value_multiplier = 1.10m;
                unique_effect_description = "+10% permanent essence value";
                break;
            case 12:
                spirit_hall_capacity_multiplier = 1.10m;
                unique_effect_description = "+10% Spirit Hall capacity";
                break;
            case 15:
                summoning_recovery_multiplier = 1.10m;
                unique_effect_description = "+10% summoning energy recovery";
                break;
            case 17:
                academy_production_multiplier = 1.10m;
                unique_effect_description = "+10% generation, value, and delivery";
                break;
        }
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