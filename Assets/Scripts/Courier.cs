/// <summary>
/// Data for one spirit courier. Its capacity is the payload per trip; trips per minute
/// determine how quickly that payload can be delivered.
/// </summary>
public class Courier
{
    /// <summary>Highest standard courier tier; tier 11 has separate capacity levels.</summary>
    public const int MaximumTier = 11;

    /// <summary>Display name used by the courier menu.</summary>
    public string name { get; set; }
    /// <summary>Courier trips completed per minute before academy-wide speed upgrades.</summary>
    public decimal trips_per_minute { get; set; }
    /// <summary>Spirit Essence payload delivered per trip before capacity upgrades.</summary>
    public int capacity { get; set; }
    /// <summary>Cost of the next standard courier tier.</summary>
    public decimal upgrade_cost { get; set; }
    /// <summary>Current standard tier, from 1 through <see cref="MaximumTier"/>.</summary>
    public int courier_tier { get; set; }
    /// <summary>Purchased +20% capacity levels for a tier-11 courier.</summary>
    public int tier11_capacity_level { get; private set; }

    public Courier()
    {
        trips_per_minute = 1m;
        capacity = 1000;
        upgrade_cost = 100m;
        courier_tier = 1;
    }

    internal void UpgradeTier()
    {
        // Tier upgrades increase payload; speed upgrades independently increase trip frequency.
        courier_tier++;
        capacity *= 2;
        upgrade_cost *= 2m;
    }

    internal void UpgradeTier11Capacity()
    {
        tier11_capacity_level++;
    }
}