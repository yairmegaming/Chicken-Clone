/// <summary>
/// Runtime state for one spirit, including its essence generation rate and Spirit Hall arrival timer.
/// </summary>
public class Spirit
{
    /// <summary>Essence generated per minute before academy-wide upgrades are applied.</summary>
    public decimal essence_generation_rate { get; set; }

    /// <summary>True while this spirit is travelling from the Summoning Gate to a Spirit Hall.</summary>
    public bool is_transit { get; set; }

    /// <summary>Remaining travel time in seconds; zero once the spirit reaches a Spirit Hall.</summary>
    public decimal remaining_transit_seconds { get; set; }

    public Spirit()
    {
        essence_generation_rate = 1m;
    }
}