/// <summary>
/// Data for one spirit courier. Tier upgrades double its capacity, speed contribution,
/// and next-tier cost.
/// </summary>
public class Courier
{
    /// <summary>Highest standard courier tier; tier 11 has separate capacity levels.</summary>
    public const int MaximumTier = 11;

    /// <summary>Display name used by the courier menu.</summary>
    public string name { get; set; }
    /// <summary>Courier speed before academy-wide speed upgrades.</summary>
    public decimal speed { get; set; }
    /// <summary>Flat essence capacity contributed per minute before capacity upgrades.</summary>
    public int capacity { get; set; }
    /// <summary>Additional per-minute capacity affected by courier speed upgrades.</summary>
    public decimal speed_contribution { get; set; }
    /// <summary>Cost of the next standard courier tier.</summary>
    public decimal upgrade_cost { get; set; }
    /// <summary>Current standard tier, from 1 through <see cref="MaximumTier"/>.</summary>
    public int courier_tier { get; set; }
    /// <summary>Purchased +20% capacity levels for a tier-11 courier.</summary>
    public int tier11_capacity_level { get; private set; }

    public Courier()
    {
        speed = 1m;
        capacity = 750;
        speed_contribution = 250m;
        upgrade_cost = 100m;
        courier_tier = 1;
    }

    internal void UpgradeTier()
    {
        // Standard tiers double all three courier progression values.
        courier_tier++;
        capacity *= 2;
        speed_contribution *= 2m;
        upgrade_cost *= 2m;
    }

    internal void UpgradeTier11Capacity()
    {
        tier11_capacity_level++;
    }
}