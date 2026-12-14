using System;
using System.Collections.Generic;

/// <summary>Outcome of attempting to advance to the next essence tier.</summary>
public enum EssenceTierUpgradeResult
{
    Upgraded,
    AcademyValueTooLow,
    MaxEssenceTierReached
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
    public const decimal EarningsBonusPerAwakeningSigil = 2m;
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

    public GameManager()
    {
        ownedSpiritHalls = new List<SpiritHall>();
        ownedCouriers = new List<Courier>();
        spiritsInHalls = new List<Spirit>();
        spiritsInTransit = new List<Spirit>();
        availableSummoningEnergy = BaseSummoningCapacity;
        essenceTemplate = new Essence();
        AddStarterAcademy();
    }

    // --- Multipliers, academy value, and essence progression ---
    public decimal GetEssenceGenerationRatePerSpirit()
    {
        return spirit.essence_generation_rate
            * upgrades.GetCombinedMultiplier(UpgradeType.EssenceGenerationRate);
    }

    public decimal GetEssenceValueMultiplier()
    {
        return upgrades.GetCombinedMultiplier(UpgradeType.EssenceValue);
    }

    public decimal GetAwakeningSigilMultiplier()
    {
        return 1m + awakeningSigilCount * EarningsBonusPerAwakeningSigil;
    }

    /// <summary>
    /// Values each current or travelling spirit at 1% of permanent essence value, plus
    /// all money spent on this academy. Temporary transit bonuses are excluded.
    /// </summary>
    public decimal GetAcademyValue()
    {
        int totalSpiritCount = spirit_count + pending_spirit_count;
        return academySpending + totalSpiritCount * GetSpiritAcademyContributionPerSpirit();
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
        if (current_essence_tier < MinimumEssenceTierForAscension)
        {
            return UpgradePurchaseResult.TierLocked;
        }

        long reward = GetAwakeningSigilsForAscension();
        awakeningSigilCount = long.MaxValue - awakeningSigilCount < reward
            ? long.MaxValue
            : awakeningSigilCount + reward;

        lifetimeAscensions++;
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
        return BaseSummoningCapacity * totalRecoveryPercentage / 100m;
    }

    public decimal GetCourierSpeedMultiplier()
    {
        return upgrades.GetCombinedMultiplier(UpgradeType.CourierSpeed);
    }

    public decimal GetCourierCapacityMultiplier()
    {
        return upgrades.GetCombinedMultiplier(UpgradeType.CourierCapacity);
    }

    public decimal GetSpiritHallCapacityMultiplier()
    {
        return upgrades.GetCombinedMultiplier(UpgradeType.SpiritHallCapacity);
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

            decimal flatCapacity = courier.capacity * GetCourierCapacityMultiplier();
            decimal speedCapacity = courier.speed_contribution
                * courier.speed
                * GetCourierSpeedMultiplier();

            totalCapacity += (flatCapacity + speedCapacity) * capacityMultiplier;
        }

        return totalCapacity;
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
            value *= GetTransitResonanceMultiplier();
        }

        return value;
    }

    private decimal GetPermanentEssenceValue()
    {
        return essenceTemplate.base_value
            * GetEssenceValueMultiplier()
            * GetAwakeningSigilMultiplier();
    }

    public decimal GetRevenuePerMinute(int spiritCount)
    {
        return GetEssenceDeliveredPerMinute(spiritCount) * GetEssenceSaleValue();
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

            if (secondsUntilNextSummon > 0m)
            {
                secondsUntilNextSummon -= timeStep;
            }

            remainingTime -= timeStep;
            ProcessArrivals();

            if (summonButtonHeld && secondsUntilNextSummon <= 0m)
            {
                TrySummonSpirit();
                secondsUntilNextSummon = SpiritSummonRepeatSeconds;
            }
        }

        lifetimePlaytimeSeconds += elapsedSeconds;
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
        decimal earned = essenceDelivered * GetEssenceSaleValue();
        money += earned;
        grossEarningsSinceAscension += earned;
        lifetimeEarnings += earned;
        lifetimeEssenceDelivered += essenceDelivered;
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
        if (spirit_count + pending_spirit_count >= GetEffectiveSpiritHallCapacity())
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
}
