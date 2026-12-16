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
public class GameManager
{
    // --- Core gameplay balance ---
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
    public Spirit spirit = new Spirit();
    public SpiritHall spiritHallTemplate = new SpiritHall();
    public Courier courierTemplate = new Courier();
    public Upgrades upgrades = new Upgrades();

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
    private readonly AcademyResearch permanentResearch = new AcademyResearch();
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

    public GameManager() : this(true)
    {
    }

    internal GameManager(bool enableTrials)
    {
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

    internal GameManager CreateTrialAcademy(TrialDefinition definition)
    {
        GameManager trial = new GameManager(false);
        trial.awakeningSigilCount = awakeningSigilCount;
        trial.craftedRelicsMask = craftedRelicsMask;
        Array.Copy(relicTiers, trial.relicTiers, relicTiers.Length);
        trial.permanentResearch.RestoreLevels(
            permanentResearch.spirit_attunement_level,
            permanentResearch.essence_alchemy_level,
            permanentResearch.courier_routing_level);
        trial.ApplyTrialRealm(definition);
        return trial;
    }

    internal void ApplyTrialRealm(TrialDefinition definition)
    {
        essenceTemplate = new Essence(definition.effectTier);
        essenceTemplate.name = definition.displayName;
        essenceTemplate.base_value = definition.BaseValue;
        maximumEssenceTierReached = Math.Max(maximumEssenceTierReached, definition.effectTier);
    }

    internal void AddTrialRewards(long sigils, long shards, long marks)
    {
        awakeningSigilCount = AddSaturating(awakeningSigilCount, sigils);
        resonanceShards = AddSaturating(resonanceShards, shards);
        academyMarks = AddSaturating(academyMarks, marks);
    }

    // --- Multipliers, academy value, and essence progression ---
    public decimal GetEssenceGenerationRatePerSpirit()
    {
        return spirit.essence_generation_rate
            * upgrades.GetCombinedMultiplier(UpgradeType.EssenceGenerationRate)
            * permanentResearch.spirit_generation_multiplier
            * essenceTemplate.spirit_generation_multiplier
            * essenceTemplate.academy_production_multiplier;
    }

    public decimal GetEssenceValueMultiplier()
    {
        decimal relicMultiplier = GetRelicMultiplier(AcademyRelicType.EssenceLens);
        return upgrades.GetCombinedMultiplier(UpgradeType.EssenceValue)
            * permanentResearch.essence_value_multiplier
            * essenceTemplate.essence_value_multiplier
            * essenceTemplate.academy_production_multiplier
            * relicMultiplier;
    }

    public decimal GetAwakeningSigilMultiplier()
    {
        decimal multiplier = 1m;
        int doublings = (int)Math.Min(awakeningSigilCount, 96L);
        for (int index = 0; index < doublings; index++)
        {
            if (multiplier >= decimal.MaxValue / 2m)
            {
                return decimal.MaxValue;
            }

            multiplier *= 2m;
        }

        return multiplier;
    }

    /// <summary>
    /// Values each current or travelling spirit at 1% of permanent essence value, plus
    /// all money spent on this academy. Temporary transit bonuses are excluded.
    /// </summary>
    public decimal GetAcademyValue()
    {
        int totalSpiritCount = spirit_count + pending_spirit_count + spiritsOnExpedition.Count;
        return AddSaturating(
            academySpending,
            MultiplySaturating(totalSpiritCount, GetSpiritAcademyContributionPerSpirit()));
    }

    public decimal GetSpiritAcademyContributionPerSpirit()
    {
        return GetPermanentEssenceValue() * SpiritAcademyValuePercentageOfEssenceValue / 100m;
    }

    public decimal GetNextEssenceTierAcademyValueRequirement()
    {
        if (current_essence_tier >= Essence.MaximumTier)
        {
            return 0m;
        }

        decimal requirement = FirstEssenceTierUpgradeAcademyValue;
        for (int tier = 2; tier <= current_essence_tier; tier++)
        {
            requirement *= EssenceTierUpgradeAcademyValueMultiplier;
        }

        return requirement;
    }

    /// <summary>Resets the academy into the next essence tier when its value requirement is met.</summary>
    public EssenceTierUpgradeResult AdvanceEssenceTier()
    {
        if (isTrialAcademy)
        {
            return EssenceTierUpgradeResult.UpgradeUnavailable;
        }
        if (current_essence_tier >= Essence.MaximumTier)
        {
            return EssenceTierUpgradeResult.MaxEssenceTierReached;
        }

        if (GetAcademyValue() < GetNextEssenceTierAcademyValueRequirement())
        {
            return EssenceTierUpgradeResult.AcademyValueTooLow;
        }

        int nextEssenceTier = current_essence_tier + 1;
        ResetAcademy(nextEssenceTier, false);
        maximumEssenceTierReached = Math.Max(maximumEssenceTierReached, nextEssenceTier);
        UpdateMilestones();
        UpdateRealmMilestones();
        return EssenceTierUpgradeResult.Upgraded;
    }

    /// <summary>Returns one Awakening Sigil per million gross earnings since the last ascension.</summary>
    public long GetAwakeningSigilsForAscension()
    {
        decimal reward = decimal.Floor(grossEarningsSinceAscension / AwakeningSigilEarningsThreshold);
        if (reward >= long.MaxValue)
        {
            return long.MaxValue;
        }

        return decimal.ToInt64(reward);
    }

    /// <summary>Resets to tier 1 and awards Awakening Sigils when ascension is unlocked.</summary>
    public UpgradePurchaseResult Ascend()
    {
        if (isTrialAcademy)
        {
            return UpgradePurchaseResult.UpgradeUnavailable;
        }
        if (current_essence_tier < MinimumEssenceTierForAscension)
        {
            return UpgradePurchaseResult.TierLocked;
        }

        long reward = GetAwakeningSigilsForAscension();
        awakeningSigilCount = long.MaxValue - awakeningSigilCount < reward
            ? long.MaxValue
            : awakeningSigilCount + reward;

        lifetimeAscensions++;
        UpdateMilestones();
        ResetAcademy(1, true);
        return UpgradePurchaseResult.Purchased;
    }

    public decimal GetTransitResonanceMultiplier()
    {
        return 1m + GetTransitResonanceBonus();
    }

    public decimal GetTransitResonanceBonus()
    {
        return upgrades.GetTransitResonanceBonus();
    }

    public decimal GetMaximumSummoningEnergy()
    {
        decimal bonusPercentage = upgrades.GetSummoningCapacityBonusPercentage();
        return BaseSummoningCapacity * (1m + bonusPercentage / 100m);
    }

    public decimal GetSummoningEnergyRecoveryPerMinute()
    {
        decimal totalRecoveryPercentage = BaseSummoningRecoveryPercentPerMinute
            + upgrades.GetSummoningRecoveryBonusPercentagePerMinute();
        decimal relicMultiplier = GetRelicMultiplier(AcademyRelicType.SummoningBell);
        return BaseSummoningCapacity
            * totalRecoveryPercentage / 100m
            * essenceTemplate.summoning_recovery_multiplier
            * relicMultiplier;
    }

    public decimal GetCourierSpeedMultiplier()
    {
        decimal relicMultiplier = GetRelicMultiplier(AcademyRelicType.CourierWayfinder);
        return upgrades.GetCombinedMultiplier(UpgradeType.CourierSpeed)
            * permanentResearch.courier_trip_multiplier
            * essenceTemplate.courier_trip_multiplier
            * essenceTemplate.academy_production_multiplier
            * relicMultiplier;
    }

    public decimal GetCourierCapacityMultiplier()
    {
        return upgrades.GetCombinedMultiplier(UpgradeType.CourierCapacity);
    }

    public decimal GetSpiritHallCapacityMultiplier()
    {
        return upgrades.GetCombinedMultiplier(UpgradeType.SpiritHallCapacity)
            * essenceTemplate.spirit_hall_capacity_multiplier;
    }

    public decimal GetSpiritHallUpgradeCostMultiplier()
    {
        return upgrades.GetCombinedMultiplier(UpgradeType.SpiritHallUpgradeCost);
    }

    public decimal GetPercentageBonus(UpgradeType type)
    {
        return upgrades.GetCombinedPercentageBonus(type);
    }

    public decimal GetMultiplierTrackValue(UpgradeType type)
    {
        return upgrades.GetCombinedMultiplier(type, UpgradeTrack.Multiplier);
    }

    // --- Spirit Hall and courier purchases ---
    public int GetEffectiveSpiritHallCapacity()
    {
        decimal baseCapacity = 0m;
        foreach (SpiritHall spiritHall in ownedSpiritHalls)
        {
            baseCapacity += spiritHall.capacity;
        }

        decimal capacity = baseCapacity * GetSpiritHallCapacityMultiplier();
        if (capacity >= int.MaxValue)
        {
            return int.MaxValue;
        }

        return Math.Max(0, decimal.ToInt32(decimal.Floor(capacity)));
    }

    public IList<TierUpgrade> GetUpgradesForTier(int tier)
    {
        return upgrades.GetUpgradesForTier(tier);
    }

    public UpgradePurchaseResult PurchaseResearch(AcademyResearchType type)
    {
        if (isTrialAcademy)
        {
            return UpgradePurchaseResult.UpgradeUnavailable;
        }
        if (!Enum.IsDefined(typeof(AcademyResearchType), type))
        {
            throw new ArgumentOutOfRangeException("type");
        }

        long cost = permanentResearch.GetNextLevelCost(type);
        if (cost == 0L)
        {
            return UpgradePurchaseResult.MaxLevelReached;
        }

        if (permanentResearch.GetLevel(type)
            >= AcademyResearch.GetUnlockedLevelCap(current_essence_tier))
        {
            return UpgradePurchaseResult.TierLocked;
        }

        if (awakeningSigilCount < cost)
        {
            return UpgradePurchaseResult.InsufficientFunds;
        }

        awakeningSigilCount -= cost;
        permanentResearch.Purchase(type);
        return UpgradePurchaseResult.Purchased;
    }

    public UpgradePurchaseResult CraftRelic(AcademyRelicType type)
    {
        if (isTrialAcademy)
        {
            return UpgradePurchaseResult.UpgradeUnavailable;
        }
        if (!Enum.IsDefined(typeof(AcademyRelicType), type))
        {
            throw new ArgumentOutOfRangeException("type");
        }

        int nextTier = GetRelicTier(type) + 1;
        if (nextTier > AcademyRelics.MaximumTier)
        {
            return UpgradePurchaseResult.MaxLevelReached;
        }

        if (nextTier > maximumEssenceTierReached)
        {
            return UpgradePurchaseResult.TierLocked;
        }

        long markCost = GetRelicMarkCost(type);
        long shardCost = GetRelicShardCost(type);
        if (academyMarks < markCost || resonanceShards < shardCost)
        {
            return UpgradePurchaseResult.InsufficientFunds;
        }

        academyMarks -= markCost;
        resonanceShards -= shardCost;
        relicTiers[(int)type] = nextTier;
        craftedRelicsMask |= 1 << (int)type;
        return UpgradePurchaseResult.Purchased;
    }

    public UpgradePurchaseResult DispatchExpedition()
    {
        const int requiredSpirits = 5;
        if (expeditionActive)
        {
            return UpgradePurchaseResult.UpgradeUnavailable;
        }

        if (current_essence_tier < 3)
        {
            return UpgradePurchaseResult.TierLocked;
        }

        if (spirit_count < requiredSpirits)
        {
            return UpgradePurchaseResult.InsufficientSpirits;
        }

        for (int index = 0; index < requiredSpirits; index++)
        {
            int spiritIndex = spiritsInHalls.Count - 1;
            spiritsOnExpedition.Add(spiritsInHalls[spiritIndex]);
            spiritsInHalls.RemoveAt(spiritIndex);
        }

        expeditionSpiritCount = requiredSpirits;
        expeditionSecondsRemaining = 600m;
        expeditionActive = true;
        return UpgradePurchaseResult.Purchased;
    }

    public decimal GetSpiritHallPurchaseCost()
    {
        return spiritHallTemplate.upgrade_cost
            * (1m + spiritHallPurchaseCount * 0.25m)
            * GetSpiritHallUpgradeCostMultiplier();
    }

    public decimal GetEffectiveSpiritHallUpgradeCost()
    {
        return GetSpiritHallPurchaseCost();
    }

    public decimal GetSpiritHallTierUpgradeCost(int spiritHallIndex)
    {
        SpiritHall spiritHall = GetSpiritHallAt(spiritHallIndex);
        if (spiritHall.spirit_hall_tier >= SpiritHall.MaximumTier)
        {
            throw new InvalidOperationException("This Spirit Hall is already at maximum tier.");
        }

        return spiritHall.upgrade_cost
            * (1m + spiritHallPurchaseCount * 0.25m)
            * GetSpiritHallUpgradeCostMultiplier();
    }

    public UpgradePurchaseResult BuySpiritHall()
    {
        if (ownedSpiritHalls.Count >= 4)
        {
            return UpgradePurchaseResult.MaxLevelReached;
        }

        decimal cost = GetSpiritHallPurchaseCost();
        if (money < cost)
        {
            return UpgradePurchaseResult.InsufficientFunds;
        }

        SpendAcademyMoney(cost);
        spiritHallPurchaseCount++;

        SpiritHall spiritHall = new SpiritHall();
        spiritHall.name = "Spirit Hall " + (ownedSpiritHalls.Count + 1);
        ownedSpiritHalls.Add(spiritHall);
        return UpgradePurchaseResult.Purchased;
    }

    public UpgradePurchaseResult UpgradeSpiritHallTier(int spiritHallIndex)
    {
        SpiritHall spiritHall = GetSpiritHallAt(spiritHallIndex);
        if (spiritHall.spirit_hall_tier >= SpiritHall.MaximumTier)
        {
            return UpgradePurchaseResult.MaxLevelReached;
        }

        decimal cost = GetSpiritHallTierUpgradeCost(spiritHallIndex);
        if (money < cost)
        {
            return UpgradePurchaseResult.InsufficientFunds;
        }

        SpendAcademyMoney(cost);
        spiritHallPurchaseCount++;
        spiritHall.UpgradeTier();
        return UpgradePurchaseResult.Purchased;
    }

    public decimal GetCourierPurchaseCost()
    {
        return courierTemplate.upgrade_cost;
    }

    public UpgradePurchaseResult BuyCourier()
    {
        if (ownedCouriers.Count >= upgrades.GetMaximumCourierLimit())
        {
            return UpgradePurchaseResult.MaxLevelReached;
        }

        decimal cost = GetCourierPurchaseCost();
        if (money < cost)
        {
            return UpgradePurchaseResult.InsufficientFunds;
        }

        SpendAcademyMoney(cost);
        Courier courier = new Courier();
        courier.name = "Courier " + (ownedCouriers.Count + 1);
        ownedCouriers.Add(courier);
        return UpgradePurchaseResult.Purchased;
    }

    public decimal GetCourierTierUpgradeCost(int courierIndex)
    {
        Courier courier = GetCourierAt(courierIndex);
        if (courier.courier_tier >= Courier.MaximumTier)
        {
            throw new InvalidOperationException("This courier is already at maximum tier.");
        }

        return courier.upgrade_cost;
    }

    public UpgradePurchaseResult UpgradeCourierTier(int courierIndex)
    {
        Courier courier = GetCourierAt(courierIndex);
        if (courier.courier_tier >= Courier.MaximumTier)
        {
            return UpgradePurchaseResult.MaxLevelReached;
        }

        decimal cost = GetCourierTierUpgradeCost(courierIndex);
        if (money < cost)
        {
            return UpgradePurchaseResult.InsufficientFunds;
        }

        SpendAcademyMoney(cost);
        courier.UpgradeTier();
        return UpgradePurchaseResult.Purchased;
    }

    public int GetMaximumCourierCount()
    {
        return upgrades.GetMaximumCourierLimit();
    }

    public IList<CourierLicenseUpgrade> GetCourierLicenseUpgrades()
    {
        return upgrades.GetCourierLicenseUpgrades();
    }

    public UpgradePurchaseResult PurchaseCourierLicenseUpgrade(int tier)
    {
        CourierLicenseUpgrade slotUpgrade = upgrades.GetCourierLicenseUpgrade(tier);
        if (tier > upgrades.upgrade_tier)
        {
            return UpgradePurchaseResult.TierLocked;
        }

        if (slotUpgrade == null)
        {
            return UpgradePurchaseResult.UpgradeUnavailable;
        }

        decimal cost = slotUpgrade.next_level_cost;
        UpgradePurchaseResult result = upgrades.PurchaseCourierLicenseUpgrade(tier, money);
        if (result == UpgradePurchaseResult.Purchased)
        {
            SpendAcademyMoney(cost);
        }

        return result;
    }

    public Tier11CourierLevelUnlock GetTier11CourierLevelUnlock()
    {
        return upgrades.tier11_courier_level_unlock;
    }

    public UpgradePurchaseResult PurchaseTier11CourierLevelUnlock()
    {
        decimal cost = upgrades.tier11_courier_level_unlock.next_level_cost;
        UpgradePurchaseResult result =
            upgrades.PurchaseTier11CourierLevelUnlock(money);

        if (result == UpgradePurchaseResult.Purchased)
        {
            SpendAcademyMoney(cost);
        }

        return result;
    }

    public decimal GetTier11CourierCapacityUpgradeCost()
    {
        return GetCourierTierBaseCost(Courier.MaximumTier) * 0.20m;
    }

    public UpgradePurchaseResult UpgradeTier11CourierCapacity(int courierIndex)
    {
        Courier courier = GetCourierAt(courierIndex);
        if (courier.courier_tier != Courier.MaximumTier)
        {
            return UpgradePurchaseResult.UpgradeUnavailable;
        }

        int maximumLevel = upgrades.tier11_courier_level_unlock.maximum_courier_level;
        if (courier.tier11_capacity_level >= maximumLevel)
        {
            return maximumLevel == Tier11CourierLevelUnlock.MaximumCapacityLevels
                ? UpgradePurchaseResult.MaxLevelReached
                : UpgradePurchaseResult.TierLocked;
        }

        decimal cost = GetTier11CourierCapacityUpgradeCost();
        if (money < cost)
        {
            return UpgradePurchaseResult.InsufficientFunds;
        }

        SpendAcademyMoney(cost);
        courier.UpgradeTier11Capacity();
        return UpgradePurchaseResult.Purchased;
    }

    // --- Delivery limits, essence sales, and passive income ---
    public decimal GetCourierCapacityPerMinute()
    {
        decimal totalCapacity = 0m;
        foreach (Courier courier in ownedCouriers)
        {
            decimal capacityMultiplier = 1m;
            if (courier.courier_tier == Courier.MaximumTier)
            {
                capacityMultiplier += courier.tier11_capacity_level * 0.20m;
            }

            decimal payloadCapacity = courier.capacity * GetCourierCapacityMultiplier();

            totalCapacity += payloadCapacity
                * courier.trips_per_minute
                * GetCourierSpeedMultiplier()
                * capacityMultiplier;
        }

        return totalCapacity;
    }

    public decimal GetEssenceProductionPerMinute()
    {
        return spirit_count * GetEssenceGenerationRatePerSpirit();
    }

    public long GetRelicMarkCost(AcademyRelicType type)
    {
        int nextTier = GetRelicTier(type) + 1;
        return nextTier > AcademyRelics.MaximumTier ? 0L : AcademyRelics.GetMarkCost(type, nextTier);
    }

    public long GetRelicShardCost(AcademyRelicType type)
    {
        int nextTier = GetRelicTier(type) + 1;
        return nextTier > AcademyRelics.MaximumTier ? 0L : AcademyRelics.GetShardCost(type, nextTier);
    }

    public bool IsRelicCrafted(AcademyRelicType type)
    {
        return GetRelicTier(type) > 0;
    }

    public int GetRelicTier(AcademyRelicType type)
    {
        if (!Enum.IsDefined(typeof(AcademyRelicType), type))
        {
            throw new ArgumentOutOfRangeException("type");
        }

        return relicTiers[(int)type];
    }

    public decimal GetRelicMultiplier(AcademyRelicType type)
    {
        return AcademyRelics.GetMultiplier(GetRelicTier(type));
    }

    public bool IsRealmMilestoneClaimed(int realm)
    {
        if (realm < 1 || realm > Essence.MaximumTier)
        {
            throw new ArgumentOutOfRangeException("realm");
        }

        return (claimedRealmMilestonesMask & (1 << (realm - 1))) != 0;
    }

    public AcademySaveData CaptureSaveData()
    {
        AcademySaveData data = new AcademySaveData
        {
            saved_at_utc_ticks = DateTime.UtcNow.Ticks,
            money = SaveDecimal(money),
            academy_spending = SaveDecimal(academySpending),
            gross_earnings_since_ascension = SaveDecimal(grossEarningsSinceAscension),
            lifetime_academy_spending = SaveDecimal(lifetimeAcademySpending),
            lifetime_earnings = SaveDecimal(lifetimeEarnings),
            lifetime_essence_delivered = SaveDecimal(lifetimeEssenceDelivered),
            lifetime_playtime_seconds = SaveDecimal(lifetimePlaytimeSeconds),
            available_summoning_energy = SaveDecimal(availableSummoningEnergy),
            seconds_until_next_summon = SaveDecimal(secondsUntilNextSummon),
            spirit_base_generation_rate = SaveDecimal(spirit.essence_generation_rate),
            essence_tier = current_essence_tier,
            maximum_essence_tier_reached = maximumEssenceTierReached,
            spirit_hall_purchase_count = spiritHallPurchaseCount,
            awakening_sigil_count = awakeningSigilCount,
            lifetime_spirits_summoned = lifetimeSpiritsSummoned,
            lifetime_ascensions = lifetimeAscensions,
            spirit_generation_level = permanentResearch.spirit_attunement_level,
            essence_alchemy_level = permanentResearch.essence_alchemy_level,
            courier_routing_level = permanentResearch.courier_routing_level,
            academy_marks = academyMarks,
            resonance_shards = resonanceShards,
            crafted_relics = craftedRelicsMask,
            claimed_milestones = claimedMilestonesMask,
            claimed_realm_milestones = claimedRealmMilestonesMask,
            relic_data_version = 1,
            essence_lens_tier = relicTiers[(int)AcademyRelicType.EssenceLens],
            courier_wayfinder_tier = relicTiers[(int)AcademyRelicType.CourierWayfinder],
            summoning_bell_tier = relicTiers[(int)AcademyRelicType.SummoningBell],
            active_trial_type = -1,
            trial_state = (int)AcademyTrialState.NotStarted,
            trial_progress = "0",
            trial_seconds_remaining = "0",
            trial_data_version = trials == null ? 0 : 1,
            trials = trials == null ? null : trials.Capture(),
            expedition_active = expeditionActive ? 1 : 0,
            expedition_spirit_count = expeditionSpiritCount,
            expedition_seconds_remaining = SaveDecimal(expeditionSecondsRemaining),
            tier_upgrades = upgrades.CaptureTierProgress(),
            special_upgrades = upgrades.CaptureSpecialProgress()
        };

        foreach (SpiritHall spiritHall in ownedSpiritHalls)
        {
            data.spirit_hall_tiers.Add(spiritHall.spirit_hall_tier);
        }

        foreach (Courier courier in ownedCouriers)
        {
            data.couriers.Add(new CourierSaveData
            {
                tier = courier.courier_tier,
                tier11_capacity_level = courier.tier11_capacity_level
            });
        }

        foreach (Spirit housedSpirit in spiritsInHalls)
        {
            data.spirits.Add(new SpiritSaveData { location = 0, remaining_transit_seconds = "0" });
        }

        foreach (Spirit travellingSpirit in spiritsInTransit)
        {
            data.spirits.Add(new SpiritSaveData
            {
                location = 1,
                remaining_transit_seconds = SaveDecimal(travellingSpirit.remaining_transit_seconds)
            });
        }

        foreach (Spirit expeditionSpirit in spiritsOnExpedition)
        {
            data.spirits.Add(new SpiritSaveData { location = 2, remaining_transit_seconds = "0" });
        }

        return data;
    }

    public bool TryRestoreSaveData(AcademySaveData data, out string error)
    {
        error = null;
        if (data == null || data.version != AcademySaveData.CurrentVersion)
        {
            error = "Save data is missing or uses an unsupported version.";
            return false;
        }

        decimal savedMoney;
        decimal savedAcademySpending;
        decimal savedGrossEarnings;
        decimal savedLifetimeSpending;
        decimal savedLifetimeEarnings;
        decimal savedLifetimeEssence;
        decimal savedLifetimePlaytime;
        decimal savedSummoningEnergy;
        decimal savedSummonTimer;
        decimal savedSpiritRate;
        decimal savedTrialProgress;
        decimal savedTrialTimer;
        decimal savedExpeditionTimer;
        if (!TryParseSaveDecimal(data.money, out savedMoney)
            || !TryParseSaveDecimal(data.academy_spending, out savedAcademySpending)
            || !TryParseSaveDecimal(data.gross_earnings_since_ascension, out savedGrossEarnings)
            || !TryParseSaveDecimal(data.lifetime_academy_spending, out savedLifetimeSpending)
            || !TryParseSaveDecimal(data.lifetime_earnings, out savedLifetimeEarnings)
            || !TryParseSaveDecimal(data.lifetime_essence_delivered, out savedLifetimeEssence)
            || !TryParseSaveDecimal(data.lifetime_playtime_seconds, out savedLifetimePlaytime)
            || !TryParseSaveDecimal(data.available_summoning_energy, out savedSummoningEnergy)
            || !TryParseSaveDecimal(data.seconds_until_next_summon, out savedSummonTimer)
            || !TryParseSaveDecimal(data.spirit_base_generation_rate, out savedSpiritRate)
            || !TryParseSaveDecimal(data.trial_progress, out savedTrialProgress)
            || !TryParseSaveDecimal(data.trial_seconds_remaining, out savedTrialTimer)
            || !TryParseSaveDecimal(data.expedition_seconds_remaining, out savedExpeditionTimer))
        {
            error = "Save data contains an invalid numeric value.";
            return false;
        }

        bool expeditionIsActive = data.expedition_active != 0;
        AcademyTrialState savedTrialState = (AcademyTrialState)data.trial_state;
        if (savedMoney < 0m || savedAcademySpending < 0m || savedGrossEarnings < 0m
            || savedLifetimeSpending < 0m || savedLifetimeEarnings < 0m || savedLifetimeEssence < 0m
            || savedLifetimePlaytime < 0m || savedSummoningEnergy < 0m || savedSummonTimer < 0m
            || savedSpiritRate <= 0m || savedTrialProgress < 0m || savedTrialTimer < 0m
            || savedExpeditionTimer < 0m || data.essence_tier < 1
            || data.essence_tier > Essence.MaximumTier
            || data.maximum_essence_tier_reached < data.essence_tier
            || data.maximum_essence_tier_reached > Essence.MaximumTier
            || data.spirit_hall_purchase_count < 0
            || data.awakening_sigil_count < 0 || data.lifetime_spirits_summoned < 0
            || data.lifetime_ascensions < 0 || data.academy_marks < 0 || data.resonance_shards < 0
            || data.crafted_relics < 0 || data.crafted_relics > 7
            || data.claimed_milestones < 0 || data.claimed_milestones > 31
            || data.claimed_realm_milestones < 0
            || data.claimed_realm_milestones >= (1 << Essence.MaximumTier)
            || data.relic_data_version < 0 || data.relic_data_version > 1
            || data.spirit_generation_level < 0 || data.spirit_generation_level > AcademyResearch.MaximumLevel
            || data.essence_alchemy_level < 0 || data.essence_alchemy_level > AcademyResearch.MaximumLevel
            || data.courier_routing_level < 0 || data.courier_routing_level > AcademyResearch.MaximumLevel
            || data.spirit_hall_tiers == null || data.spirit_hall_tiers.Count < 1
            || data.spirit_hall_tiers.Count > 4 || data.couriers == null
            || data.couriers.Count < 1 || data.couriers.Count > Upgrades.MaximumCourierLimit
            || data.spirits == null || data.tier_upgrades == null || data.special_upgrades == null
            || !Enum.IsDefined(typeof(AcademyTrialState), savedTrialState)
            || data.expedition_active < 0 || data.expedition_active > 1
            || (data.active_trial_type < -1 || data.active_trial_type >= 3)
            || (savedTrialState == AcademyTrialState.Active && data.active_trial_type < 0)
            || (savedTrialState == AcademyTrialState.Active
                && (savedTrialTimer <= 0m || savedTrialTimer > 600m))
            || (expeditionIsActive && (savedExpeditionTimer <= 0m || savedExpeditionTimer > 600m
                || data.expedition_spirit_count != 5))
            || (expeditionIsActive != (data.expedition_spirit_count > 0)))
        {
            error = "Save data failed validation.";
            return false;
        }

        int reachableRealmMask = (1 << data.maximum_essence_tier_reached) - 1;
        if ((data.claimed_realm_milestones & ~reachableRealmMask) != 0
            || (isTrialAcademy && data.claimed_realm_milestones != 0))
        {
            error = "Save data contains invalid realm milestones.";
            return false;
        }

        int[] restoredRelicTiers = new int[relicTiers.Length];
        if (data.relic_data_version == 0)
        {
            for (int index = 0; index < restoredRelicTiers.Length; index++)
            {
                restoredRelicTiers[index] = (data.crafted_relics & (1 << index)) != 0 ? 1 : 0;
            }
        }
        else
        {
            restoredRelicTiers[(int)AcademyRelicType.EssenceLens] = data.essence_lens_tier;
            restoredRelicTiers[(int)AcademyRelicType.CourierWayfinder] = data.courier_wayfinder_tier;
            restoredRelicTiers[(int)AcademyRelicType.SummoningBell] = data.summoning_bell_tier;
            for (int index = 0; index < restoredRelicTiers.Length; index++)
            {
                int tier = restoredRelicTiers[index];
                if (tier < 0 || tier > AcademyRelics.MaximumTier
                    || (tier > 0) != ((data.crafted_relics & (1 << index)) != 0)
                    || (!isTrialAcademy && tier > data.maximum_essence_tier_reached))
                {
                    error = "Save data contains invalid relic tiers.";
                    return false;
                }
            }
        }

        if (data.saved_at_utc_ticks <= 0 || data.saved_at_utc_ticks > DateTime.MaxValue.Ticks)
        {
            error = "Save data has an invalid timestamp.";
            return false;
        }

        List<SpiritHall> restoredHalls = new List<SpiritHall>();
        foreach (int tier in data.spirit_hall_tiers)
        {
            if (tier < 1 || tier > SpiritHall.MaximumTier)
            {
                error = "Save data contains an invalid Spirit Hall tier.";
                return false;
            }

            SpiritHall hall = new SpiritHall();
            for (int level = 1; level < tier; level++)
            {
                hall.UpgradeTier();
            }

            restoredHalls.Add(hall);
        }

        List<Courier> restoredCouriers = new List<Courier>();
        foreach (CourierSaveData savedCourier in data.couriers)
        {
            if (savedCourier == null || savedCourier.tier < 1
                || savedCourier.tier > Courier.MaximumTier
                || savedCourier.tier11_capacity_level < 0
                || savedCourier.tier11_capacity_level > Tier11CourierLevelUnlock.MaximumCapacityLevels
                || (savedCourier.tier11_capacity_level > 0 && savedCourier.tier != Courier.MaximumTier))
            {
                error = "Save data contains an invalid courier.";
                return false;
            }

            Courier courier = new Courier();
            for (int level = 1; level < savedCourier.tier; level++)
            {
                courier.UpgradeTier();
            }

            for (int level = 0; level < savedCourier.tier11_capacity_level; level++)
            {
                courier.UpgradeTier11Capacity();
            }

            restoredCouriers.Add(courier);
        }

        List<Spirit> restoredHousedSpirits = new List<Spirit>();
        List<Spirit> restoredTravellingSpirits = new List<Spirit>();
        List<Spirit> restoredExpeditionSpirits = new List<Spirit>();
        foreach (SpiritSaveData savedSpirit in data.spirits)
        {
            if (savedSpirit == null)
            {
                error = "Save data contains an invalid spirit.";
                return false;
            }

            Spirit restoredSpirit = new Spirit();
            restoredSpirit.essence_generation_rate = savedSpiritRate;
            if (savedSpirit.location == 0)
            {
                restoredHousedSpirits.Add(restoredSpirit);
            }
            else if (savedSpirit.location == 1)
            {
                decimal remainingTransit;
                if (!TryParseSaveDecimal(savedSpirit.remaining_transit_seconds, out remainingTransit)
                    || remainingTransit <= 0m || remainingTransit > SpiritTransitSeconds)
                {
                    error = "Save data contains an invalid spirit transit timer.";
                    return false;
                }

                restoredSpirit.is_transit = true;
                restoredSpirit.remaining_transit_seconds = remainingTransit;
                restoredTravellingSpirits.Add(restoredSpirit);
            }
            else if (savedSpirit.location == 2 && expeditionIsActive)
            {
                restoredExpeditionSpirits.Add(restoredSpirit);
            }
            else
            {
                error = "Save data contains an invalid spirit location.";
                return false;
            }
        }

        if (restoredExpeditionSpirits.Count != data.expedition_spirit_count
            || (expeditionIsActive && restoredExpeditionSpirits.Count != 5)
            || (!expeditionIsActive && restoredExpeditionSpirits.Count != 0))
        {
            error = "Save data contains an inconsistent expedition party.";
            return false;
        }

        Upgrades restoredUpgrades = new Upgrades();
        try
        {
            restoredUpgrades.RestoreProgress(data.tier_upgrades, data.special_upgrades);
        }
        catch (ArgumentException exception)
        {
            error = "Save data contains invalid upgrade progress: " + exception.Message;
            return false;
        }

        if (restoredCouriers.Count > restoredUpgrades.GetMaximumCourierLimit())
        {
            error = "Save data contains more couriers than the unlocked limit.";
            return false;
        }

        int restoredSpiritCount = restoredHousedSpirits.Count
            + restoredTravellingSpirits.Count
            + restoredExpeditionSpirits.Count;
        decimal baseHallCapacity = 0m;
        foreach (SpiritHall hall in restoredHalls)
        {
            baseHallCapacity += hall.capacity;
        }

        Essence restoredEssence = new Essence(data.essence_tier);
        decimal effectiveHallCapacity = baseHallCapacity
            * restoredUpgrades.GetCombinedMultiplier(UpgradeType.SpiritHallCapacity)
            * restoredEssence.spirit_hall_capacity_multiplier;
        if (restoredSpiritCount > Math.Floor(effectiveHallCapacity))
        {
            error = "Save data contains more spirits than the unlocked Spirit Hall capacity.";
            return false;
        }

        if (data.trial_data_version < 0 || data.trial_data_version > 1)
        {
            error = "Unsupported trial save version.";
            return false;
        }

        AcademyTrialsSave savedTrials = data.trial_data_version == 1 ? data.trials : null;
        AcademyTrials validatedTrials = null;
        if (trials != null)
        {
            validatedTrials = new AcademyTrials(this);
            if ((data.trial_data_version == 1 && savedTrials == null)
                || !validatedTrials.TryRestore(savedTrials, out error))
            {
                if (error == null) error = "Missing trial save data.";
                return false;
            }
        }
        else if (data.trial_data_version != 0)
        {
            error = "A trial academy cannot contain another trial.";
            return false;
        }

        money = savedMoney;
        academySpending = savedAcademySpending;
        grossEarningsSinceAscension = savedGrossEarnings;
        lifetimeAcademySpending = savedLifetimeSpending;
        lifetimeEarnings = savedLifetimeEarnings;
        lifetimeEssenceDelivered = savedLifetimeEssence;
        lifetimePlaytimeSeconds = savedLifetimePlaytime;
        availableSummoningEnergy = savedSummoningEnergy;
        secondsUntilNextSummon = savedSummonTimer;
        spirit = new Spirit { essence_generation_rate = savedSpiritRate };
        essenceTemplate = restoredEssence;
        maximumEssenceTierReached = data.maximum_essence_tier_reached;
        spiritHallPurchaseCount = data.spirit_hall_purchase_count;
        awakeningSigilCount = data.awakening_sigil_count;
        lifetimeSpiritsSummoned = data.lifetime_spirits_summoned;
        lifetimeAscensions = data.lifetime_ascensions;
        academyMarks = data.academy_marks;
        resonanceShards = data.resonance_shards;
        craftedRelicsMask = data.crafted_relics;
        claimedMilestonesMask = data.claimed_milestones;
        claimedRealmMilestonesMask = data.claimed_realm_milestones;
        Array.Copy(restoredRelicTiers, relicTiers, relicTiers.Length);
        expeditionActive = expeditionIsActive;
        expeditionSpiritCount = data.expedition_spirit_count;
        expeditionSecondsRemaining = savedExpeditionTimer;
        permanentResearch.RestoreLevels(
            data.spirit_generation_level,
            data.essence_alchemy_level,
            data.courier_routing_level);

        ownedSpiritHalls.Clear();
        ownedSpiritHalls.AddRange(restoredHalls);
        ownedCouriers.Clear();
        ownedCouriers.AddRange(restoredCouriers);
        spiritsInHalls.Clear();
        spiritsInHalls.AddRange(restoredHousedSpirits);
        spiritsInTransit.Clear();
        spiritsInTransit.AddRange(restoredTravellingSpirits);
        spiritsOnExpedition.Clear();
        spiritsOnExpedition.AddRange(restoredExpeditionSpirits);
        upgrades = restoredUpgrades;
        if (trials != null && !trials.TryRestore(savedTrials, out error))
        {
            return false;
        }
        summonButtonHeld = false;
        availableSummoningEnergy = Math.Min(availableSummoningEnergy, GetMaximumSummoningEnergy());
        UpdateRealmMilestones();
        return true;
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

    public decimal GetEssenceDeliveredPerMinute(int spiritCount)
    {
        int effectiveSpiritCount = Math.Max(0, Math.Min(spiritCount, GetEffectiveSpiritHallCapacity()));
        decimal layingRate = effectiveSpiritCount * GetEssenceGenerationRatePerSpirit();

        return Math.Min(layingRate, GetCourierCapacityPerMinute());
    }

    /// <summary>
    /// Returns essence sale value after permanent multipliers and the temporary transit bonus,
    /// which applies while at least one spirit is in transit.
    /// </summary>
    public decimal GetEssenceSaleValue()
    {
        decimal value = GetPermanentEssenceValue();

        if (spiritsInTransit.Count > 0)
        {
            value = MultiplySaturating(value, GetTransitResonanceMultiplier());
        }

        return value;
    }

    private decimal GetPermanentEssenceValue()
    {
        return MultiplySaturating(
            MultiplySaturating(essenceTemplate.base_value, GetEssenceValueMultiplier()),
            GetAwakeningSigilMultiplier());
    }

    public decimal GetRevenuePerMinute(int spiritCount)
    {
        return MultiplySaturating(GetEssenceDeliveredPerMinute(spiritCount), GetEssenceSaleValue());
    }

    public decimal GetEssenceDeliveredPerMinute()
    {
        return GetEssenceDeliveredPerMinute(spirit_count);
    }

    public decimal GetRevenuePerMinute()
    {
        return GetRevenuePerMinute(spirit_count);
    }

    // --- Manual spirit summoning and simulation time ---
    public void PressSpiritSummonButton()
    {
        if (summonButtonHeld)
        {
            return;
        }

        summonButtonHeld = true;
        if (secondsUntilNextSummon <= 0m)
        {
            TrySummonSpirit();
            secondsUntilNextSummon = SpiritSummonRepeatSeconds;
        }
    }

    public void ReleaseSpiritSummonButton()
    {
        summonButtonHeld = false;
    }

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
                secondsUntilNextSummon = SpiritSummonRepeatSeconds;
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
                secondsUntilNextSummon = SpiritSummonRepeatSeconds;
            }
        }

        lifetimePlaytimeSeconds = AddSaturating(lifetimePlaytimeSeconds, elapsedSeconds);
    }

    // --- Upgrade catalog access and purchase handling ---
    public IList<TransitResonanceUpgrade> GetTransitResonanceUpgrades()
    {
        return upgrades.GetTransitResonanceUpgrades();
    }

    public IList<SummoningCapacityUpgrade> GetSummoningCapacityUpgrades()
    {
        return upgrades.GetSummoningCapacityUpgrades();
    }

    public UpgradePurchaseResult PurchaseSummoningCapacityUpgrade(int tier)
    {
        SummoningCapacityUpgrade capacityUpgrade =
            upgrades.GetSummoningCapacityUpgrade(tier);
        if (tier > upgrades.upgrade_tier)
        {
            return UpgradePurchaseResult.TierLocked;
        }

        if (capacityUpgrade == null)
        {
            return UpgradePurchaseResult.UpgradeUnavailable;
        }

        UpgradePurchaseResult result = upgrades.PurchaseSummoningCapacityUpgrade(
            tier,
            money);
        if (result == UpgradePurchaseResult.Purchased)
        {
            SpendAcademyMoney(capacityUpgrade.cost);
        }

        return result;
    }

    public IList<SummoningRecoveryUpgrade> GetSummoningRecoveryUpgrades()
    {
        return upgrades.GetSummoningRecoveryUpgrades();
    }

    public UpgradePurchaseResult PurchaseSummoningRecoveryUpgrade(int tier)
    {
        SummoningRecoveryUpgrade recoveryUpgrade =
            upgrades.GetSummoningRecoveryUpgrade(tier);
        if (tier > upgrades.upgrade_tier)
        {
            return UpgradePurchaseResult.TierLocked;
        }

        if (recoveryUpgrade == null)
        {
            return UpgradePurchaseResult.UpgradeUnavailable;
        }

        UpgradePurchaseResult result = upgrades.PurchaseSummoningRecoveryUpgrade(
            tier,
            money);
        if (result == UpgradePurchaseResult.Purchased)
        {
            SpendAcademyMoney(recoveryUpgrade.cost);
        }

        return result;
    }

    public UpgradePurchaseResult PurchaseTransitResonanceUpgrade(int tier)
    {
        TransitResonanceUpgrade bonusUpgrade = upgrades.GetTransitResonanceUpgrade(tier);
        if (tier > upgrades.upgrade_tier)
        {
            return UpgradePurchaseResult.TierLocked;
        }

        if (bonusUpgrade == null)
        {
            return UpgradePurchaseResult.UpgradeUnavailable;
        }

        UpgradePurchaseResult result = upgrades.PurchaseTransitResonanceUpgrade(tier, money);
        if (result == UpgradePurchaseResult.Purchased)
        {
            SpendAcademyMoney(bonusUpgrade.cost);
        }

        return result;
    }

    public IList<TierUpgrade> GetUpgradesForCurrentTier()
    {
        return upgrades.GetUpgradesForCurrentTier();
    }

    public UpgradePurchaseResult PurchaseUpgrade(int tier, UpgradeType type)
    {
        return PurchaseUpgrade(tier, type, UpgradeTrack.Percentage);
    }

    public UpgradePurchaseResult PurchaseUpgrade(int tier, UpgradeType type, UpgradeTrack track)
    {
        TierUpgrade upgrade = upgrades.GetUpgradeForTier(tier, type);

        if (tier > upgrades.upgrade_tier)
        {
            return UpgradePurchaseResult.TierLocked;
        }

        if (upgrade == null)
        {
            return UpgradePurchaseResult.UpgradeUnavailable;
        }

        decimal cost = upgrade.GetNextLevelCost(track);
        UpgradePurchaseResult result = upgrades.PurchaseUpgrade(
            tier,
            type,
            track,
            money);

        if (result == UpgradePurchaseResult.Purchased)
        {
            SpendAcademyMoney(cost);
            if (tier <= upgrades.upgrade_tier)
            {
                UpdateMilestones();
            }
        }

        return result;
    }

    // --- Earnings, academy resets, and internal helpers ---
    /// <summary>Sells essences for the requested interval and records current and lifetime totals.</summary>
    public void ProcessEssenceSales(int spiritCount, decimal elapsedMinutes)
    {
        if (elapsedMinutes < 0m)
        {
            throw new ArgumentOutOfRangeException("elapsedMinutes");
        }

        decimal essenceDelivered = GetEssenceDeliveredPerMinute(spiritCount) * elapsedMinutes;
        decimal earned = MultiplySaturating(essenceDelivered, GetEssenceSaleValue());
        money = AddSaturating(money, earned);
        grossEarningsSinceAscension = AddSaturating(grossEarningsSinceAscension, earned);
        lifetimeEarnings = AddSaturating(lifetimeEarnings, earned);
        lifetimeEssenceDelivered += essenceDelivered;
        UpdateMilestones();
    }

    private void SpendAcademyMoney(decimal amount)
    {
        money -= amount;
        academySpending += amount;
        lifetimeAcademySpending += amount;
    }

    private void ResetAcademy(int essenceTier, bool resetAscensionEarnings)
    {
        // An academy reset clears current progress but preserves lifetime statistics and
        // Awakening Sigils; full ascension also starts a new earnings-since-ascension period.
        money = 0m;
        academySpending = 0m;
        spiritHallPurchaseCount = 0;
        summonButtonHeld = false;
        secondsUntilNextSummon = 0m;
        availableSummoningEnergy = BaseSummoningCapacity;
        ownedSpiritHalls.Clear();
        ownedCouriers.Clear();
        spiritsInHalls.Clear();
        spiritsInTransit.Clear();
        spiritsOnExpedition.Clear();
        expeditionActive = false;
        expeditionSpiritCount = 0;
        expeditionSecondsRemaining = 0m;

        spirit = new Spirit();
        spiritHallTemplate = new SpiritHall();
        courierTemplate = new Courier();
        essenceTemplate = new Essence(essenceTier);
        upgrades = new Upgrades();

        if (resetAscensionEarnings)
        {
            grossEarningsSinceAscension = 0m;
        }

        AddStarterAcademy();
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

    private SpiritHall GetSpiritHallAt(int spiritHallIndex)
    {
        if (spiritHallIndex < 0 || spiritHallIndex >= ownedSpiritHalls.Count)
        {
            throw new ArgumentOutOfRangeException("spiritHallIndex");
        }

        return ownedSpiritHalls[spiritHallIndex];
    }

    private Courier GetCourierAt(int courierIndex)
    {
        if (courierIndex < 0 || courierIndex >= ownedCouriers.Count)
        {
            throw new ArgumentOutOfRangeException("courierIndex");
        }

        return ownedCouriers[courierIndex];
    }

    private void TrySummonSpirit()
    {
        if (spirit_count + pending_spirit_count + expeditionSpiritCount >= GetEffectiveSpiritHallCapacity())
        {
            return;
        }

        if (availableSummoningEnergy < 1m)
        {
            return;
        }

        availableSummoningEnergy -= 1m;
        Spirit newSpirit = new Spirit();
        newSpirit.essence_generation_rate = spirit.essence_generation_rate;
        newSpirit.is_transit = true;
        newSpirit.remaining_transit_seconds = SpiritTransitSeconds;
        spiritsInTransit.Add(newSpirit);
        lifetimeSpiritsSummoned++;
        UpdateMilestones();
    }

    private void RecoverSummoningEnergy(decimal elapsedSeconds)
    {
        decimal recovered = GetSummoningEnergyRecoveryPerMinute() * elapsedSeconds / 60m;
        decimal maximumCapacity = GetMaximumSummoningEnergy();
        availableSummoningEnergy = Math.Min(
            maximumCapacity,
            availableSummoningEnergy + recovered);
    }

    private void ProcessArrivals()
    {
        for (int index = spiritsInTransit.Count - 1; index >= 0; index--)
        {
            Spirit spiritInTransit = spiritsInTransit[index];
            if (spiritInTransit.remaining_transit_seconds <= 0m)
            {
                spiritInTransit.remaining_transit_seconds = 0m;
                spiritInTransit.is_transit = false;
                spiritsInHalls.Add(spiritInTransit);
                spiritsInTransit.RemoveAt(index);
            }
        }
    }

    private void CompleteExpeditionIfReady()
        {
            if (!expeditionActive || expeditionSecondsRemaining > 0m)
            {
                return;
            }

            foreach (Spirit spirit in spiritsOnExpedition)
            {
                spirit.is_transit = false;
                spirit.remaining_transit_seconds = 0m;
                spiritsInHalls.Add(spirit);
            }

            spiritsOnExpedition.Clear();
            long reward = Math.Max(1L, current_essence_tier * 5L);
            resonanceShards = AddSaturating(resonanceShards, reward);
            expeditionActive = false;
            expeditionSpiritCount = 0;
            expeditionSecondsRemaining = 0m;
        }

    private void UpdateMilestones()
        {
            AwardMilestone(0, lifetimeSpiritsSummoned >= 10);
            AwardMilestone(1, lifetimeSpiritsSummoned >= 100);
            AwardMilestone(2, lifetimeEssenceDelivered >= 1000m);
            AwardMilestone(3, maximumEssenceTierReached >= 5);
            AwardMilestone(4, lifetimeAscensions >= 1);
        }

    private void UpdateRealmMilestones()
    {
        if (isTrialAcademy)
        {
            return;
        }

        for (int realm = 1; realm <= maximumEssenceTierReached; realm++)
        {
            int bit = 1 << (realm - 1);
            if ((claimedRealmMilestonesMask & bit) != 0)
            {
                continue;
            }

            claimedRealmMilestonesMask |= bit;
            academyMarks = AddSaturating(academyMarks, AcademyRealmMilestones.GetMarkReward(realm));
            resonanceShards = AddSaturating(resonanceShards, AcademyRealmMilestones.GetShardReward(realm));
            awakeningSigilCount = AddSaturating(awakeningSigilCount, AcademyRealmMilestones.GetSigilReward(realm));
        }
    }

    private void AwardMilestone(int index, bool achieved)
        {
            int milestoneBit = 1 << index;
            if (achieved && (claimedMilestonesMask & milestoneBit) == 0)
            {
                claimedMilestonesMask |= milestoneBit;
                academyMarks = AddSaturating(academyMarks, 1L);
            }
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

    private static decimal GetCourierTierBaseCost(int tier)
    {
        if (tier < 1 || tier > Courier.MaximumTier)
        {
            throw new ArgumentOutOfRangeException("tier");
        }

        decimal cost = 100m;
        for (int previousTier = 1; previousTier < tier; previousTier++)
        {
            cost *= 2m;
        }

        return cost;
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
