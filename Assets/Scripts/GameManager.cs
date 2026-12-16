using System;
using System.Collections.Generic;
using System.Globalization;

/// <summary>Outcome of attempting to advance to the next essence tier.</summary>
public enum EssenceTierUpgradeResult
{
    Upgraded,
    AcademyValueTooLow,
    MaxEssenceTierReached,
    UpgradeUnavailable
}

/// <summary>
/// Owns the current academy's economy and progression. This is a plain C# model; Unity-facing
/// lifecycle and Inspector references belong in <see cref="GameManagerBehaviour"/>.
/// </summary>
public partial class GameManager
{
    // Default values; configured values are captured in balance when the academy is created.
    public const decimal BaseSummoningCapacity = 250m;
    public const decimal BaseSummoningRecoveryPercentPerMinute = 25m;
    public const decimal SpiritTransitSeconds = 30m;
    public const decimal SpiritSummonRepeatSeconds = 0.5m;
    public const decimal FirstEssenceTierUpgradeAcademyValue = 10000m;
    public const decimal EssenceTierUpgradeAcademyValueMultiplier = 5m;
    public const decimal AwakeningSigilEarningsThreshold = 1000000m;
    public const decimal SpiritAcademyValuePercentageOfEssenceValue = 1m;
    public const int MinimumEssenceTierForAscension = 4;

    // --- Active academy objects and upgrade state ---
    public Essence essenceTemplate = new Essence();
    public Spirit spirit;
    public SpiritHall spiritHallTemplate = new SpiritHall();
    public Courier courierTemplate = new Courier();
    public Upgrades upgrades;

    private readonly List<SpiritHall> ownedSpiritHalls;
    private readonly List<Courier> ownedCouriers;
    private readonly List<Spirit> spiritsInHalls;
    private readonly List<Spirit> spiritsInTransit;
    private readonly List<Spirit> spiritsOnExpedition;
    private int spiritHallPurchaseCount;
    private bool summonButtonHeld;
    private decimal secondsUntilNextSummon;
    private decimal availableSummoningEnergy;
    private decimal academySpending;
    private decimal grossEarningsSinceAscension;
    private decimal lifetimeAcademySpending;
    private decimal lifetimeEarnings;
    private decimal lifetimeEssenceDelivered;
    private decimal lifetimePlaytimeSeconds;
    private long awakeningSigilCount;
    private long lifetimeSpiritsSummoned;
    private long lifetimeAscensions;
    private int maximumEssenceTierReached = 1;
    private readonly AcademyResearch permanentResearch;
    private int craftedRelicsMask;
    private int claimedMilestonesMask;
    private int claimedRealmMilestonesMask;
    private readonly int[] relicTiers = new int[3];
    private readonly bool isTrialAcademy;
    private bool expeditionActive;
    private int expeditionSpiritCount;
    private decimal expeditionSecondsRemaining;
    private long academyMarks;
    private long resonanceShards;
    internal readonly AcademyBalance balance;

    // --- Read-only state exposed to the UI ---
    /// <summary>Current spendable academy currency.</summary>
    public decimal money { get; set; }
    public IList<SpiritHall> spiritHalls { get { return ownedSpiritHalls.AsReadOnly(); } }
    public IList<Courier> couriers { get { return ownedCouriers.AsReadOnly(); } }
    public IList<Spirit> spirits { get { return spiritsInHalls.AsReadOnly(); } }
    public IList<Spirit> spirits_in_transit { get { return spiritsInTransit.AsReadOnly(); } }
    public int spirit_count { get { return spiritsInHalls.Count; } }
    public int pending_spirit_count { get { return spiritsInTransit.Count; } }
    public decimal available_summoning_energy { get { return availableSummoningEnergy; } }
    public decimal maximum_summoning_energy { get { return GetMaximumSummoningEnergy(); } }
    public int current_essence_tier { get { return essenceTemplate.essence_tier; } }
    public decimal academy_spending { get { return academySpending; } }
    public decimal gross_earnings_since_ascension { get { return grossEarningsSinceAscension; } }
    public long awakening_sigil_count { get { return awakeningSigilCount; } }
    public decimal lifetime_academy_spending { get { return lifetimeAcademySpending; } }
    public decimal lifetime_earnings { get { return lifetimeEarnings; } }
    public decimal lifetime_essence_delivered { get { return lifetimeEssenceDelivered; } }
    public decimal lifetime_playtime_seconds { get { return lifetimePlaytimeSeconds; } }
    public long lifetime_spirits_summoned { get { return lifetimeSpiritsSummoned; } }
    public long lifetime_ascensions { get { return lifetimeAscensions; } }
    public int maximum_essence_tier_reached { get { return maximumEssenceTierReached; } }
    public AcademyResearch permanent_research { get { return permanentResearch; } }
    public long academy_marks { get { return academyMarks; } }
    public long resonance_shards { get { return resonanceShards; } }
    public bool expedition_active { get { return expeditionActive; } }
    public int expedition_spirit_count { get { return expeditionSpiritCount; } }
    public decimal expedition_seconds_remaining { get { return expeditionSecondsRemaining; } }
    public AcademyTrials trials { get; private set; }
    public bool is_trial_academy { get { return isTrialAcademy; } }
    public int crafted_relics_mask { get { return craftedRelicsMask; } }
    public int completed_milestones { get { return CountSetBits(claimedRealmMilestonesMask); } }
    public int total_milestones { get { return Essence.MaximumTier; } }
    public int completed_legacy_milestones { get { return CountSetBits(claimedMilestonesMask); } }

    public GameManager() : this(true, new AcademyBalance())
    {
    }

    public GameManager(AcademyBalance configuredBalance) : this(true, configuredBalance)
    {
    }

    internal GameManager(bool enableTrials, AcademyBalance configuredBalance)
    {
        if (configuredBalance == null)
        {
            throw new ArgumentNullException("configuredBalance");
        }

        balance = configuredBalance.Snapshot();
        spirit = new Spirit { essence_generation_rate = (decimal)balance.economy.baseEssencePerSpiritPerMinute };
        permanentResearch = new AcademyResearch(
            balance.research.firstLevelSigils, (decimal)balance.research.costGrowth);
        upgrades = new Upgrades(balance.upgrades.firstTierBaseCost);
        isTrialAcademy = !enableTrials;
        ownedSpiritHalls = new List<SpiritHall>();
        ownedCouriers = new List<Courier>();
        spiritsInHalls = new List<Spirit>();
        spiritsInTransit = new List<Spirit>();
        spiritsOnExpedition = new List<Spirit>();
        availableSummoningEnergy = BaseSummoningCapacity;
        essenceTemplate = new Essence();
        AddStarterAcademy();
        if (enableTrials)
        {
            trials = new AcademyTrials(this);
            UpdateRealmMilestones();
        }
    }

    public decimal SimulateOfflineProgress(decimal elapsedSeconds)
    {
        if (elapsedSeconds < 0m)
        {
            throw new ArgumentOutOfRangeException("elapsedSeconds");
        }

        decimal startingMoney = money;
        decimal remainingTime = elapsedSeconds;
        decimal previousPlaytime = lifetimePlaytimeSeconds;
        while (remainingTime > 0m)
        {
            decimal step = Math.Min(60m, remainingTime);
            foreach (Spirit spiritInTransit in spiritsInTransit)
            {
                if (spiritInTransit.remaining_transit_seconds < step)
                {
                    step = spiritInTransit.remaining_transit_seconds;
                }
            }

            if (expeditionActive && expeditionSecondsRemaining < step)
            {
                step = expeditionSecondsRemaining;
            }

            if (step <= 0m)
            {
                ProcessArrivals();
                CompleteExpeditionIfReady();
                continue;
            }

            ProcessEssenceSales(spirit_count, step / 60m);
            AdvanceTime(step);
            remainingTime -= step;
        }

        lifetimePlaytimeSeconds = previousPlaytime;
        return money - startingMoney;
    }

    // --- Manual spirit summoning and simulation time ---

    /// <summary>
    /// Advances transit, summon-token recovery, and hold-to-summon timers by elapsed seconds.
    /// The simulation steps at arrival and summon boundaries so large frame times stay accurate.
    /// </summary>
    public void AdvanceTime(decimal elapsedSeconds)
    {
        if (elapsedSeconds < 0m)
        {
            throw new ArgumentOutOfRangeException("elapsedSeconds");
        }

        decimal remainingTime = elapsedSeconds;
        while (remainingTime > 0m)
        {
            ProcessArrivals();
            CompleteExpeditionIfReady();
            if (summonButtonHeld && secondsUntilNextSummon <= 0m)
            {
                TrySummonSpirit();
                secondsUntilNextSummon = (decimal)balance.summoning.repeatSeconds;
            }

            decimal timeStep = remainingTime;
            if (secondsUntilNextSummon > 0m && secondsUntilNextSummon < timeStep)
            {
                timeStep = secondsUntilNextSummon;
            }

            foreach (Spirit spiritInTransit in spiritsInTransit)
            {
                if (spiritInTransit.remaining_transit_seconds < timeStep)
                {
                    timeStep = spiritInTransit.remaining_transit_seconds;
                }
            }

            if (expeditionActive && expeditionSecondsRemaining < timeStep)
            {
                timeStep = expeditionSecondsRemaining;
            }

            if (timeStep <= 0m)
            {
                ProcessArrivals();
                continue;
            }

            foreach (Spirit spiritInTransit in spiritsInTransit)
            {
                spiritInTransit.remaining_transit_seconds -= timeStep;
            }

            RecoverSummoningEnergy(timeStep);

            if (expeditionActive)
            {
                expeditionSecondsRemaining -= timeStep;
            }

            if (secondsUntilNextSummon > 0m)
            {
                secondsUntilNextSummon -= timeStep;
            }

            remainingTime -= timeStep;
            ProcessArrivals();
            CompleteExpeditionIfReady();

            if (summonButtonHeld && secondsUntilNextSummon <= 0m)
            {
                TrySummonSpirit();
                secondsUntilNextSummon = (decimal)balance.summoning.repeatSeconds;
            }
        }

        lifetimePlaytimeSeconds = AddSaturating(lifetimePlaytimeSeconds, elapsedSeconds);
    }

    private void SpendAcademyMoney(decimal amount)
    {
        money -= amount;
        academySpending += amount;
        lifetimeAcademySpending += amount;
    }

    private void AddStarterAcademy()
    {
        SpiritHall starterSpiritHall = new SpiritHall();
        starterSpiritHall.name = "Spirit Hall 1";
        ownedSpiritHalls.Add(starterSpiritHall);

        Courier starterCourier = new Courier();
        starterCourier.name = "Courier 1";
        ownedCouriers.Add(starterCourier);
    }

    private static decimal MultiplySaturating(decimal left, decimal right)
        {
            if (left == 0m || right == 0m)
            {
                return 0m;
            }

            if (left > 0m && right > 1m && left > decimal.MaxValue / right)
            {
                return decimal.MaxValue;
            }

            return left * right;
        }

        private static string SaveDecimal(decimal value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }

        private static bool TryParseSaveDecimal(string value, out decimal parsed)
        {
            parsed = 0m;
            return !string.IsNullOrEmpty(value)
                && decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out parsed);
        }

    private static decimal AddSaturating(decimal left, decimal right)
        {
            return left > decimal.MaxValue - right ? decimal.MaxValue : left + right;
        }

    private static long AddSaturating(long left, long right)
    {
        return left > long.MaxValue - right ? long.MaxValue : left + right;
    }

    private static int CountSetBits(int value)
    {
        int count = 0;
        while (value != 0)
        {
            count += value & 1;
            value >>= 1;
        }

        return count;
    }
}
