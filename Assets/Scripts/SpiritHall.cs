/// <summary>
/// Data for one Spirit Hall. Each tier doubles its spirit capacity and next-tier cost.
/// </summary>
public class SpiritHall
{
    /// <summary>Highest purchasable Spirit Hall tier.</summary>
    public const int MaximumTier = 20;

    /// <summary>Display name used by the Spirit Halls menu.</summary>
    public string name { get; set; }
    /// <summary>Maximum number of spirits this Spirit Hall can hold before global upgrades.</summary>
    public int capacity { get; set; }
    /// <summary>Cost of the next tier; also used as the base cost when buying a Spirit Hall.</summary>
    public decimal upgrade_cost { get; set; }
    /// <summary>Current tier, from 1 through <see cref="MaximumTier"/>.</summary>
    public int spirit_hall_tier { get; set; }

    public SpiritHall()
    {
        capacity = 250;
        upgrade_cost = 100m;
        spirit_hall_tier = 1;
    }

    internal void UpgradeTier()
    {
        // Keep capacity and cost progression in step with the Spirit Hall's tier.
        spirit_hall_tier++;
        capacity *= 2;
        upgrade_cost *= 2m;
    }
}