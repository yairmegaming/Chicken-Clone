using System;
using System.Collections.Generic;
using System.Globalization;

/// <summary>Game stat affected by a tiered upgrade.</summary>
public enum UpgradeType
{
    EssenceValue,
    EssenceGenerationRate,
    CourierSpeed,
    CourierCapacity,
    SpiritHallCapacity,
    SpiritHallUpgradeCost,
    EssenceValueAndGenerationRate
}

/// <summary>The percentage or x-multiplier track within a standard upgrade.</summary>
public enum UpgradeTrack
{
    Percentage,
    Multiplier
}

/// <summary>Result returned by an upgrade purchase attempt.</summary>
public enum UpgradePurchaseResult
{
    Purchased,
    TierLocked,
    UpgradeUnavailable,
    MaxLevelReached,
    InsufficientFunds,
    InsufficientSpirits
}

/// <summary>
/// One standard upgrade offer. Percentage levels compound by tier; the independent x track
/// multiplies the percentage result.
/// </summary>
public class TierUpgrade
{
    /// <summary>Maximum number of percentage levels this offer supports.</summary>
    public const int MaximumPercentageLevel = 20;

    private readonly decimal startingCost;
    private int percentageLevel;
    private int multiplierLevel;

    public int tier { get; private set; }
    public UpgradeType type { get; private set; }
    public int percentage_level { get { return percentageLevel; } }
    public int multiplier_level { get { return multiplierLevel; } }
    public int maximum_multiplier_level { get { return Math.Max(1, tier / 2); } }
    public decimal bonus_percentage { get { return percentageLevel * 5m; } }
    public decimal next_bonus_percentage
    {
        get { return Math.Min(percentageLevel + 1, MaximumPercentageLevel) * 5m; }
    }
    public decimal percentage_multiplier { get { return 1m + bonus_percentage / 100m; } }
    public decimal x_multiplier
    {
        get { return multiplierLevel == 0 ? 1m : multiplierLevel * 2m; }
    }
    public decimal multiplier { get { return percentage_multiplier * x_multiplier; } }
    public string bonus_percentage_display
    {
        get { return "+" + bonus_percentage.ToString("0.##", CultureInfo.InvariantCulture) + "%"; }
    }
    public string next_bonus_percentage_display
    {
        get { return "+" + next_bonus_percentage.ToString("0.##", CultureInfo.InvariantCulture) + "%"; }
    }
    public string percentage_multiplier_display
    {
        get { return percentage_multiplier.ToString("0.##", CultureInfo.InvariantCulture) + "x"; }
    }
    public string x_multiplier_display
    {
        get { return x_multiplier.ToString("0.##", CultureInfo.InvariantCulture) + "x"; }
    }
    public string next_x_multiplier_display
    {
        get { return NextXMultiplier().ToString("0.##", CultureInfo.InvariantCulture) + "x"; }
    }
    public string multiplier_display
    {
        get { return multiplier.ToString("0.##", CultureInfo.InvariantCulture) + "x"; }
    }
    public decimal next_percentage_level_cost
    {
        get { return GetNextLevelCost(UpgradeTrack.Percentage); }
    }
    public decimal next_multiplier_level_cost
    {
        get { return GetNextLevelCost(UpgradeTrack.Multiplier); }
    }
    public bool is_percentage_max_level
    {
        get { return percentageLevel >= MaximumPercentageLevel; }
    }
    public bool is_multiplier_max_level
    {
        get { return multiplierLevel >= maximum_multiplier_level; }
    }

    // The catalog builds one offer per available stat and tier.
    public TierUpgrade(int tier, UpgradeType type, decimal firstTierCost = 100m)
    {
        if (tier < 1 || tier > Upgrades.MaximumTier)
        {
            throw new ArgumentOutOfRangeException("tier");
        }

        if (!Enum.IsDefined(typeof(UpgradeType), type))
        {
            throw new ArgumentOutOfRangeException("type");
        }

        this.tier = tier;
        this.type = type;
        startingCost = Upgrades.GetTierUpgradeBaseCost(tier, firstTierCost);
    }

    /// <summary>Gets the next purchase cost for the selected track using that track's cost growth.</summary>
    public decimal GetNextLevelCost(UpgradeTrack track)
    {
        decimal cost = startingCost;
        int currentTrackLevel;
        decimal costIncrease;

        if (track == UpgradeTrack.Percentage)
        {
            currentTrackLevel = percentageLevel;
            costIncrease = 1.25m;
        }
        else if (track == UpgradeTrack.Multiplier)
        {
            currentTrackLevel = multiplierLevel;
            costIncrease = 2.5m;
        }
        else
        {
            throw new ArgumentOutOfRangeException("track");
        }

        for (int purchase = 0; purchase < currentTrackLevel; purchase++)
        {
            cost *= costIncrease;
        }

        return cost;
    }

    internal UpgradePurchaseResult PurchaseNextLevel(UpgradeTrack track, decimal availableFunds)
    {
        bool isMaxLevel;

        if (track == UpgradeTrack.Percentage)
        {
            isMaxLevel = is_percentage_max_level;
        }
        else if (track == UpgradeTrack.Multiplier)
        {
            isMaxLevel = is_multiplier_max_level;
        }
        else
        {
            throw new ArgumentOutOfRangeException("track");
        }

        if (isMaxLevel)
        {
            return UpgradePurchaseResult.MaxLevelReached;
        }

        if (availableFunds < GetNextLevelCost(track))
        {
            return UpgradePurchaseResult.InsufficientFunds;
        }

        if (track == UpgradeTrack.Percentage)
        {
            percentageLevel++;
        }
        else
        {
            multiplierLevel++;
        }

        return UpgradePurchaseResult.Purchased;
    }

    internal void RestoreProgress(int restoredPercentageLevel, int restoredMultiplierLevel)
    {
        if (restoredPercentageLevel < 0 || restoredPercentageLevel > MaximumPercentageLevel
            || restoredMultiplierLevel < 0 || restoredMultiplierLevel > maximum_multiplier_level)
        {
            throw new ArgumentOutOfRangeException("upgrade level");
        }

        percentageLevel = restoredPercentageLevel;
        multiplierLevel = restoredMultiplierLevel;
    }

    private decimal NextXMultiplier()
    {
        if (is_multiplier_max_level)
        {
            return x_multiplier;
        }

        return (multiplierLevel + 1) * 2m;
    }
}

/// <summary>Tiered one-time upgrade that increases the maximum number of couriers.</summary>
public class CourierLicenseUpgrade
{
    private readonly decimal startingCost;
    private int currentLevel;

    public int tier { get; private set; }
    public int maximum_level { get; private set; }
    public int level { get { return currentLevel; } }
    public decimal next_level_cost
    {
        get
        {
            decimal cost = startingCost;
            for (int purchase = 0; purchase < currentLevel; purchase++)
            {
                cost *= 2.5m;
            }

            return cost;
        }
    }
    public bool is_max_level { get { return currentLevel >= maximum_level; } }

    public CourierLicenseUpgrade(int tier, int maximumLevel, decimal firstTierCost = 100m)
    {
        this.tier = tier;
        maximum_level = maximumLevel;
        startingCost = Upgrades.GetTierUpgradeBaseCost(tier, firstTierCost);
    }

    internal UpgradePurchaseResult PurchaseNextLevel(decimal availableFunds)
    {
        if (is_max_level)
        {
            return UpgradePurchaseResult.MaxLevelReached;
        }

        if (availableFunds < next_level_cost)
        {
            return UpgradePurchaseResult.InsufficientFunds;
        }

        currentLevel++;
        return UpgradePurchaseResult.Purchased;
    }

    internal void RestoreLevel(int restoredLevel)
    {
        if (restoredLevel < 0 || restoredLevel > maximum_level)
        {
            throw new ArgumentOutOfRangeException("restoredLevel");
        }

        currentLevel = restoredLevel;
    }
}

/// <summary>One-time upgrade that increases essence value while spirits are in transit.</summary>
public class TransitResonanceUpgrade
{
    private readonly decimal startingCost;

    public int tier { get; private set; }
    public decimal bonus_amount { get; private set; }
    public bool is_purchased { get; private set; }
    public decimal cost { get { return startingCost; } }

    public TransitResonanceUpgrade(int tier, decimal bonusAmount, decimal firstTierCost = 100m)
    {
        this.tier = tier;
        bonus_amount = bonusAmount;
        startingCost = Upgrades.GetTierUpgradeBaseCost(tier, firstTierCost);
    }

    internal UpgradePurchaseResult Purchase(decimal availableFunds)
    {
        if (is_purchased)
        {
            return UpgradePurchaseResult.MaxLevelReached;
        }

        if (availableFunds < startingCost)
        {
            return UpgradePurchaseResult.InsufficientFunds;
        }

        is_purchased = true;
        return UpgradePurchaseResult.Purchased;
    }

    internal void RestorePurchased(bool purchased)
    {
        is_purchased = purchased;
    }
}

/// <summary>One-time percentage increase to the manual spirit summon-pool capacity.</summary>
public class SummoningCapacityUpgrade
{
    private readonly decimal startingCost;

    public int tier { get; private set; }
    public decimal bonus_percentage { get; private set; }
    public bool is_purchased { get; private set; }
    public decimal cost { get { return startingCost; } }

    public SummoningCapacityUpgrade(int tier, decimal bonusPercentage, decimal firstTierCost = 100m)
    {
        this.tier = tier;
        bonus_percentage = bonusPercentage;
        startingCost = Upgrades.GetTierUpgradeBaseCost(tier, firstTierCost);
    }

    internal UpgradePurchaseResult Purchase(decimal availableFunds)
    {
        if (is_purchased)
        {
            return UpgradePurchaseResult.MaxLevelReached;
        }

        if (availableFunds < startingCost)
        {
            return UpgradePurchaseResult.InsufficientFunds;
        }

        is_purchased = true;
        return UpgradePurchaseResult.Purchased;
    }

    internal void RestorePurchased(bool purchased)
    {
        is_purchased = purchased;
    }
}

/// <summary>One-time percentage increase to summon-pool recovery per minute.</summary>
public class SummoningRecoveryUpgrade
{
    private readonly decimal startingCost;

    public int tier { get; private set; }
    public decimal bonus_percentage_per_minute { get; private set; }
    public bool is_purchased { get; private set; }
    public decimal cost { get { return startingCost; } }

    public SummoningRecoveryUpgrade(int tier, decimal bonusPercentagePerMinute, decimal firstTierCost = 100m)
    {
        this.tier = tier;
        bonus_percentage_per_minute = bonusPercentagePerMinute;
        startingCost = Upgrades.GetTierUpgradeBaseCost(tier, firstTierCost);
    }

    internal UpgradePurchaseResult Purchase(decimal availableFunds)
    {
        if (is_purchased)
        {
            return UpgradePurchaseResult.MaxLevelReached;
        }

        if (availableFunds < startingCost)
        {
            return UpgradePurchaseResult.InsufficientFunds;
        }

        is_purchased = true;
        return UpgradePurchaseResult.Purchased;
    }

    internal void RestorePurchased(bool purchased)
    {
        is_purchased = purchased;
    }
}

/// <summary>Unlocks additional +20% capacity levels for tier-11 couriers.</summary>
public class Tier11CourierLevelUnlock
{
    public const int BaseCapacityLevels = 5;
    public const int MaximumCapacityLevels = 10;

    private int unlockedLevels;
    private readonly decimal unlockCost;

    public int level { get { return unlockedLevels; } }
    public int maximum_courier_level { get { return BaseCapacityLevels + unlockedLevels; } }
    public decimal next_level_cost { get { return unlockCost; } }
    public bool is_max_level { get { return unlockedLevels >= MaximumCapacityLevels - BaseCapacityLevels; } }

    public Tier11CourierLevelUnlock(decimal firstTierCost = 100m)
    {
        unlockCost = Upgrades.GetTierUpgradeBaseCost(11, firstTierCost) * 1.5m;
    }

    internal UpgradePurchaseResult PurchaseNextLevel(decimal availableFunds)
    {
        if (is_max_level)
        {
            return UpgradePurchaseResult.MaxLevelReached;
        }

        if (availableFunds < unlockCost)
        {
            return UpgradePurchaseResult.InsufficientFunds;
        }

        unlockedLevels++;
        return UpgradePurchaseResult.Purchased;
    }

    internal void RestoreLevel(int restoredLevel)
    {
        if (restoredLevel < 0 || restoredLevel > MaximumCapacityLevels - BaseCapacityLevels)
        {
            throw new ArgumentOutOfRangeException("restoredLevel");
        }

        unlockedLevels = restoredLevel;
    }
}

/// <summary>
/// Builds the upgrade catalog and tracks tier unlocks. This class contains model data only;
/// <see cref="GameUIController"/> displays the current tier's offers.
/// </summary>
public class Upgrades
{
    // --- Catalog limits and available standard upgrade stats ---
    public const int MaximumTier = 13;
    public const int StartingCourierLimit = 4;
    public const int MaximumCourierLimit = 17;

    private static readonly UpgradeType[] upgradeTypes =
    {
        UpgradeType.EssenceValue,
        UpgradeType.EssenceGenerationRate,
        UpgradeType.CourierSpeed,
        UpgradeType.CourierCapacity,
        UpgradeType.SpiritHallCapacity,
        UpgradeType.SpiritHallUpgradeCost
    };

    private readonly Dictionary<int, List<TierUpgrade>> tierUpgrades =
        new Dictionary<int, List<TierUpgrade>>();

    private readonly Dictionary<int, CourierLicenseUpgrade> courierSlotUpgrades =
        new Dictionary<int, CourierLicenseUpgrade>();

    private readonly Dictionary<int, TransitResonanceUpgrade> transitResonanceUpgrades =
        new Dictionary<int, TransitResonanceUpgrade>();

    private readonly Dictionary<int, SummoningCapacityUpgrade> spiritSummonCapacityUpgrades =
        new Dictionary<int, SummoningCapacityUpgrade>();

    private readonly Dictionary<int, SummoningRecoveryUpgrade> spiritSummonRecoveryUpgrades =
        new Dictionary<int, SummoningRecoveryUpgrade>();

    private int currentTier = 1;

    // Tier-11 capacity levels are special progression, separate from standard stat upgrades.
    public Tier11CourierLevelUnlock tier11_courier_level_unlock { get; private set; }

    public int upgrade_tier
    {
        get { return currentTier; }
    }

    public Upgrades(decimal firstTierCost = 100m)
    {
        // Each tier starts with four of the six standard stats. Tier 6 omits its Spirit Hall cost
        // offer to stay within the six-offer cap; tier 7 combines essence value and generation rate.
        for (int tier = 1; tier <= MaximumTier; tier++)
        {
            List<TierUpgrade> availableUpgrades = new List<TierUpgrade>();
            int firstOmittedType = ((tier - 1) * 2 + 2) % upgradeTypes.Length;
            int secondOmittedType = (firstOmittedType + 1) % upgradeTypes.Length;

            for (int typeIndex = 0; typeIndex < upgradeTypes.Length; typeIndex++)
            {
                if (typeIndex == firstOmittedType || typeIndex == secondOmittedType)
                {
                    continue;
                }

                UpgradeType upgradeType = upgradeTypes[typeIndex];
                if (tier == 6 && upgradeType == UpgradeType.SpiritHallUpgradeCost)
                {
                    continue;
                }

                if (tier == 7 && upgradeType == UpgradeType.EssenceGenerationRate)
                {
                    continue;
                }

                if (tier == 7 && upgradeType == UpgradeType.EssenceValue)
                {
                    upgradeType = UpgradeType.EssenceValueAndGenerationRate;
                }

                availableUpgrades.Add(new TierUpgrade(tier, upgradeType, firstTierCost));
            }

            tierUpgrades.Add(tier, availableUpgrades);
        }

        // Special upgrades are deliberately distributed across the 13 tiers.
        courierSlotUpgrades.Add(3, new CourierLicenseUpgrade(3, 1, firstTierCost));
        courierSlotUpgrades.Add(6, new CourierLicenseUpgrade(6, 4, firstTierCost));
        courierSlotUpgrades.Add(9, new CourierLicenseUpgrade(9, 8, firstTierCost));
        transitResonanceUpgrades.Add(2, new TransitResonanceUpgrade(2, 50m, firstTierCost));
        transitResonanceUpgrades.Add(4, new TransitResonanceUpgrade(4, 75m, firstTierCost));
        transitResonanceUpgrades.Add(6, new TransitResonanceUpgrade(6, 100m, firstTierCost));
        transitResonanceUpgrades.Add(8, new TransitResonanceUpgrade(8, 125m, firstTierCost));
        transitResonanceUpgrades.Add(10, new TransitResonanceUpgrade(10, 149m, firstTierCost));
        spiritSummonCapacityUpgrades.Add(3, new SummoningCapacityUpgrade(3, 50m, firstTierCost));
        spiritSummonCapacityUpgrades.Add(6, new SummoningCapacityUpgrade(6, 150m, firstTierCost));
        spiritSummonCapacityUpgrades.Add(9, new SummoningCapacityUpgrade(9, 300m, firstTierCost));
        spiritSummonRecoveryUpgrades.Add(4, new SummoningRecoveryUpgrade(4, 25m, firstTierCost));
        spiritSummonRecoveryUpgrades.Add(7, new SummoningRecoveryUpgrade(7, 50m, firstTierCost));
        spiritSummonRecoveryUpgrades.Add(10, new SummoningRecoveryUpgrade(10, 100m, firstTierCost));
        tier11_courier_level_unlock = new Tier11CourierLevelUnlock(firstTierCost);
    }

    // --- Standard upgrade pricing, lookup, and combined multiplier calculations ---
    /// <summary>Returns the level-1 cost for a tier, increasing fivefold per tier.</summary>
    public static decimal GetTierUpgradeBaseCost(int tier, decimal firstTierCost = 100m)
    {
        if (tier < 1 || tier > MaximumTier)
        {
            throw new ArgumentOutOfRangeException("tier");
        }
        if (firstTierCost <= 0m || firstTierCost > 1000000000m)
        {
            throw new ArgumentOutOfRangeException("firstTierCost");
        }

        decimal cost = firstTierCost;
        for (int previousTier = 1; previousTier < tier; previousTier++)
        {
            cost *= 5m;
        }

        return cost;
    }

    public IList<TierUpgrade> GetUpgradesForTier(int tier)
    {
        if (tier < 1 || tier > MaximumTier)
        {
            throw new ArgumentOutOfRangeException("tier", "Tier must be between 1 and 13.");
        }

        return tierUpgrades[tier].AsReadOnly();
    }

    public IList<TierUpgrade> GetUpgradesForCurrentTier()
    {
        return GetUpgradesForTier(currentTier);
    }

    public List<TierUpgradeSaveData> CaptureTierProgress()
    {
        List<TierUpgradeSaveData> savedUpgrades = new List<TierUpgradeSaveData>();
        for (int tier = 1; tier <= MaximumTier; tier++)
        {
            foreach (TierUpgrade upgrade in tierUpgrades[tier])
            {
                savedUpgrades.Add(new TierUpgradeSaveData
                {
                    tier = tier,
                    upgrade_type = (int)upgrade.type,
                    percentage_level = upgrade.percentage_level,
                    multiplier_level = upgrade.multiplier_level
                });
            }
        }

        return savedUpgrades;
    }

    public List<SpecialUpgradeSaveData> CaptureSpecialProgress()
    {
        List<SpecialUpgradeSaveData> savedUpgrades = new List<SpecialUpgradeSaveData>();
        for (int tier = 1; tier <= MaximumTier; tier++)
        {
            CourierLicenseUpgrade license = GetCourierLicenseUpgrade(tier);
            if (license != null)
            {
                savedUpgrades.Add(new SpecialUpgradeSaveData
                {
                    category = 0,
                    tier = tier,
                    level = license.level
                });
            }

            TransitResonanceUpgrade resonance = GetTransitResonanceUpgrade(tier);
            if (resonance != null)
            {
                savedUpgrades.Add(new SpecialUpgradeSaveData
                {
                    category = 1,
                    tier = tier,
                    purchased = resonance.is_purchased ? 1 : 0
                });
            }

            SummoningCapacityUpgrade capacity = GetSummoningCapacityUpgrade(tier);
            if (capacity != null)
            {
                savedUpgrades.Add(new SpecialUpgradeSaveData
                {
                    category = 2,
                    tier = tier,
                    purchased = capacity.is_purchased ? 1 : 0
                });
            }

            SummoningRecoveryUpgrade recovery = GetSummoningRecoveryUpgrade(tier);
            if (recovery != null)
            {
                savedUpgrades.Add(new SpecialUpgradeSaveData
                {
                    category = 3,
                    tier = tier,
                    purchased = recovery.is_purchased ? 1 : 0
                });
            }
        }

        savedUpgrades.Add(new SpecialUpgradeSaveData
        {
            category = 4,
            tier = 11,
            level = tier11_courier_level_unlock.level
        });
        return savedUpgrades;
    }

    public void RestoreProgress(
        IList<TierUpgradeSaveData> savedTierUpgrades,
        IList<SpecialUpgradeSaveData> savedSpecialUpgrades)
    {
        HashSet<int> restoredTierUpgradeKeys = new HashSet<int>();
        if (savedTierUpgrades != null)
        {
            foreach (TierUpgradeSaveData saved in savedTierUpgrades)
            {
                if (saved == null)
                {
                    throw new ArgumentException("Save data contains an empty tier upgrade.");
                }

                UpgradeType type = (UpgradeType)saved.upgrade_type;
                TierUpgrade upgrade = GetUpgradeForTier(saved.tier, type);
                int upgradeKey = saved.tier * 16 + saved.upgrade_type;
                if (upgrade == null || !restoredTierUpgradeKeys.Add(upgradeKey))
                {
                    throw new ArgumentException("Save data contains a duplicate or unavailable upgrade.");
                }

                upgrade.RestoreProgress(saved.percentage_level, saved.multiplier_level);
            }
        }

        HashSet<int> restoredSpecialUpgradeKeys = new HashSet<int>();
        if (savedSpecialUpgrades != null)
        {
            foreach (SpecialUpgradeSaveData saved in savedSpecialUpgrades)
            {
                if (saved == null)
                {
                    throw new ArgumentException("Save data contains an empty special upgrade.");
                }

                int specialUpgradeKey = saved.category * 16 + saved.tier;
                if (!restoredSpecialUpgradeKeys.Add(specialUpgradeKey))
                {
                    throw new ArgumentException("Save data contains a duplicate special upgrade.");
                }

                switch (saved.category)
                {
                    case 0:
                        if (GetCourierLicenseUpgrade(saved.tier) == null)
                        {
                            throw new ArgumentException("Save data references an unavailable courier license.");
                        }

                        GetCourierLicenseUpgrade(saved.tier).RestoreLevel(saved.level);
                        break;
                    case 1:
                        if (GetTransitResonanceUpgrade(saved.tier) == null
                            || saved.purchased < 0 || saved.purchased > 1)
                        {
                            throw new ArgumentException("Save data references unavailable Transit Resonance.");
                        }

                        GetTransitResonanceUpgrade(saved.tier).RestorePurchased(saved.purchased != 0);
                        break;
                    case 2:
                        if (GetSummoningCapacityUpgrade(saved.tier) == null
                            || saved.purchased < 0 || saved.purchased > 1)
                        {
                            throw new ArgumentException("Save data references unavailable summoning capacity.");
                        }

                        GetSummoningCapacityUpgrade(saved.tier).RestorePurchased(saved.purchased != 0);
                        break;
                    case 3:
                        if (GetSummoningRecoveryUpgrade(saved.tier) == null
                            || saved.purchased < 0 || saved.purchased > 1)
                        {
                            throw new ArgumentException("Save data references unavailable summoning recovery.");
                        }

                        GetSummoningRecoveryUpgrade(saved.tier).RestorePurchased(saved.purchased != 0);
                        break;
                    case 4:
                        if (saved.tier != 11 || saved.purchased != 0)
                        {
                            throw new ArgumentException("Save data contains an invalid courier level unlock.");
                        }

                        tier11_courier_level_unlock.RestoreLevel(saved.level);
                        break;
                    default:
                        throw new ArgumentException("Save data contains an unknown special upgrade.");
                }
            }
        }

        currentTier = 1;
        UpdateUnlockedTiers();
    }

    public TierUpgrade GetUpgradeForTier(int tier, UpgradeType type)
    {
        if (tier < 1 || tier > MaximumTier)
        {
            throw new ArgumentOutOfRangeException("tier", "Tier must be between 1 and 13.");
        }

        if (!Enum.IsDefined(typeof(UpgradeType), type))
        {
            throw new ArgumentOutOfRangeException("type");
        }

        foreach (TierUpgrade upgrade in tierUpgrades[tier])
        {
            if (upgrade.type == type)
            {
                return upgrade;
            }
        }

        return null;
    }

    public UpgradePurchaseResult PurchaseUpgrade(
        int tier,
        UpgradeType type,
        UpgradeTrack track,
        decimal availableFunds)
    {
        if (tier > currentTier)
        {
            return UpgradePurchaseResult.TierLocked;
        }

        TierUpgrade upgrade = GetUpgradeForTier(tier, type);
        if (upgrade == null)
        {
            return UpgradePurchaseResult.UpgradeUnavailable;
        }

        return RecordUpgradePurchase(upgrade.PurchaseNextLevel(track, availableFunds));
    }

    public decimal GetCombinedMultiplier(UpgradeType type, UpgradeTrack track)
    {
        if (!Enum.IsDefined(typeof(UpgradeType), type))
        {
            throw new ArgumentOutOfRangeException("type");
        }

        if (track != UpgradeTrack.Percentage && track != UpgradeTrack.Multiplier)
        {
            throw new ArgumentOutOfRangeException("track");
        }

        // Multiply each purchased tier's contribution so bonuses compound across tiers.
        decimal combinedMultiplier = 1m;

        for (int tier = 1; tier <= currentTier; tier++)
        {
            foreach (TierUpgrade upgrade in tierUpgrades[tier])
            {
                bool appliesToRequestedType = upgrade.type == type
                    || (upgrade.tier == 7
                        && upgrade.type == UpgradeType.EssenceValueAndGenerationRate
                        && (type == UpgradeType.EssenceValue || type == UpgradeType.EssenceGenerationRate));
                if (appliesToRequestedType)
                {
                    combinedMultiplier *= track == UpgradeTrack.Percentage
                        ? upgrade.percentage_multiplier
                        : upgrade.x_multiplier;
                }
            }
        }

        return combinedMultiplier;
    }

    public decimal GetCombinedMultiplier(UpgradeType type)
    {
        return GetCombinedMultiplier(type, UpgradeTrack.Percentage)
            * GetCombinedMultiplier(type, UpgradeTrack.Multiplier);
    }

    public decimal GetCombinedPercentageBonus(UpgradeType type)
    {
        return (GetCombinedMultiplier(type, UpgradeTrack.Percentage) - 1m) * 100m;
    }

    // --- Special upgrade lookup and purchase operations ---
    public IList<CourierLicenseUpgrade> GetCourierLicenseUpgrades()
    {
        List<CourierLicenseUpgrade> slotUpgrades = new List<CourierLicenseUpgrade>();
        for (int tier = 1; tier <= MaximumTier; tier++)
        {
            CourierLicenseUpgrade slotUpgrade;
            if (courierSlotUpgrades.TryGetValue(tier, out slotUpgrade))
            {
                slotUpgrades.Add(slotUpgrade);
            }
        }

        return slotUpgrades.AsReadOnly();
    }

    public CourierLicenseUpgrade GetCourierLicenseUpgrade(int tier)
    {
        CourierLicenseUpgrade slotUpgrade;
        return courierSlotUpgrades.TryGetValue(tier, out slotUpgrade) ? slotUpgrade : null;
    }

    public int GetMaximumCourierLimit()
    {
        int unlockedSlots = StartingCourierLimit;
        foreach (KeyValuePair<int, CourierLicenseUpgrade> slotUpgrade in courierSlotUpgrades)
        {
            if (slotUpgrade.Key <= currentTier)
            {
                unlockedSlots += slotUpgrade.Value.level;
            }
        }

        return Math.Min(unlockedSlots, MaximumCourierLimit);
    }

    public UpgradePurchaseResult PurchaseCourierLicenseUpgrade(int tier, decimal availableFunds)
    {
        if (tier > currentTier)
        {
            return UpgradePurchaseResult.TierLocked;
        }

        CourierLicenseUpgrade slotUpgrade = GetCourierLicenseUpgrade(tier);
        if (slotUpgrade == null)
        {
            return UpgradePurchaseResult.UpgradeUnavailable;
        }

        return RecordUpgradePurchase(slotUpgrade.PurchaseNextLevel(availableFunds));
    }

    public IList<TransitResonanceUpgrade> GetTransitResonanceUpgrades()
    {
        List<TransitResonanceUpgrade> bonusUpgrades = new List<TransitResonanceUpgrade>();
        for (int tier = 1; tier <= MaximumTier; tier++)
        {
            TransitResonanceUpgrade bonusUpgrade;
            if (transitResonanceUpgrades.TryGetValue(tier, out bonusUpgrade))
            {
                bonusUpgrades.Add(bonusUpgrade);
            }
        }

        return bonusUpgrades.AsReadOnly();
    }

    public TransitResonanceUpgrade GetTransitResonanceUpgrade(int tier)
    {
        TransitResonanceUpgrade bonusUpgrade;
        return transitResonanceUpgrades.TryGetValue(tier, out bonusUpgrade) ? bonusUpgrade : null;
    }

    public decimal GetTransitResonanceBonus()
    {
        decimal bonus = 0m;
        foreach (KeyValuePair<int, TransitResonanceUpgrade> bonusUpgrade in transitResonanceUpgrades)
        {
            if (bonusUpgrade.Key <= currentTier && bonusUpgrade.Value.is_purchased)
            {
                bonus += bonusUpgrade.Value.bonus_amount;
            }
        }

        return Math.Min(bonus, 499m);
    }

    public UpgradePurchaseResult PurchaseTransitResonanceUpgrade(int tier, decimal availableFunds)
    {
        if (tier > currentTier)
        {
            return UpgradePurchaseResult.TierLocked;
        }

        TransitResonanceUpgrade bonusUpgrade = GetTransitResonanceUpgrade(tier);
        if (bonusUpgrade == null)
        {
            return UpgradePurchaseResult.UpgradeUnavailable;
        }

        return RecordUpgradePurchase(bonusUpgrade.Purchase(availableFunds));
    }

    public IList<SummoningCapacityUpgrade> GetSummoningCapacityUpgrades()
    {
        List<SummoningCapacityUpgrade> capacityUpgrades =
            new List<SummoningCapacityUpgrade>();
        for (int tier = 1; tier <= MaximumTier; tier++)
        {
            SummoningCapacityUpgrade capacityUpgrade;
            if (spiritSummonCapacityUpgrades.TryGetValue(tier, out capacityUpgrade))
            {
                capacityUpgrades.Add(capacityUpgrade);
            }
        }

        return capacityUpgrades.AsReadOnly();
    }

    public SummoningCapacityUpgrade GetSummoningCapacityUpgrade(int tier)
    {
        SummoningCapacityUpgrade capacityUpgrade;
        return spiritSummonCapacityUpgrades.TryGetValue(tier, out capacityUpgrade)
            ? capacityUpgrade
            : null;
    }

    public decimal GetSummoningCapacityBonusPercentage()
    {
        decimal bonusPercentage = 0m;
        foreach (KeyValuePair<int, SummoningCapacityUpgrade> capacityUpgrade
            in spiritSummonCapacityUpgrades)
        {
            if (capacityUpgrade.Key <= currentTier && capacityUpgrade.Value.is_purchased)
            {
                bonusPercentage += capacityUpgrade.Value.bonus_percentage;
            }
        }

        return Math.Min(bonusPercentage, 500m);
    }

    public UpgradePurchaseResult PurchaseSummoningCapacityUpgrade(
        int tier,
        decimal availableFunds)
    {
        if (tier > currentTier)
        {
            return UpgradePurchaseResult.TierLocked;
        }

        SummoningCapacityUpgrade capacityUpgrade =
            GetSummoningCapacityUpgrade(tier);
        if (capacityUpgrade == null)
        {
            return UpgradePurchaseResult.UpgradeUnavailable;
        }

        return RecordUpgradePurchase(capacityUpgrade.Purchase(availableFunds));
    }

    public IList<SummoningRecoveryUpgrade> GetSummoningRecoveryUpgrades()
    {
        List<SummoningRecoveryUpgrade> recoveryUpgrades =
            new List<SummoningRecoveryUpgrade>();
        for (int tier = 1; tier <= MaximumTier; tier++)
        {
            SummoningRecoveryUpgrade recoveryUpgrade;
            if (spiritSummonRecoveryUpgrades.TryGetValue(tier, out recoveryUpgrade))
            {
                recoveryUpgrades.Add(recoveryUpgrade);
            }
        }

        return recoveryUpgrades.AsReadOnly();
    }

    public SummoningRecoveryUpgrade GetSummoningRecoveryUpgrade(int tier)
    {
        SummoningRecoveryUpgrade recoveryUpgrade;
        return spiritSummonRecoveryUpgrades.TryGetValue(tier, out recoveryUpgrade)
            ? recoveryUpgrade
            : null;
    }

    public decimal GetSummoningRecoveryBonusPercentagePerMinute()
    {
        decimal bonusPercentage = 0m;
        foreach (KeyValuePair<int, SummoningRecoveryUpgrade> recoveryUpgrade
            in spiritSummonRecoveryUpgrades)
        {
            if (recoveryUpgrade.Key <= currentTier && recoveryUpgrade.Value.is_purchased)
            {
                bonusPercentage += recoveryUpgrade.Value.bonus_percentage_per_minute;
            }
        }

        return bonusPercentage;
    }

    public UpgradePurchaseResult PurchaseSummoningRecoveryUpgrade(
        int tier,
        decimal availableFunds)
    {
        if (tier > currentTier)
        {
            return UpgradePurchaseResult.TierLocked;
        }

        SummoningRecoveryUpgrade recoveryUpgrade =
            GetSummoningRecoveryUpgrade(tier);
        if (recoveryUpgrade == null)
        {
            return UpgradePurchaseResult.UpgradeUnavailable;
        }

        return RecordUpgradePurchase(recoveryUpgrade.Purchase(availableFunds));
    }

    public UpgradePurchaseResult PurchaseTier11CourierLevelUnlock(decimal availableFunds)
    {
        if (currentTier < 11)
        {
            return UpgradePurchaseResult.TierLocked;
        }

        return RecordUpgradePurchase(
            tier11_courier_level_unlock.PurchaseNextLevel(availableFunds));
    }

    // --- Tier unlocking ---
    private UpgradePurchaseResult RecordUpgradePurchase(UpgradePurchaseResult result)
    {
        if (result == UpgradePurchaseResult.Purchased)
        {
            UpdateUnlockedTiers();
        }

        return result;
    }

    private void UpdateUnlockedTiers()
    {
        while (currentTier < MaximumTier
            && HasEnoughUpgradesToUnlockTier(currentTier + 1))
        {
            currentTier++;
        }
    }

    private bool HasEnoughUpgradesToUnlockTier(int tier)
    {
        for (int previousTier = 1; previousTier < tier; previousTier++)
        {
            int totalUpgradeCount = 0;
            int purchasedUpgradeCount = 0;
            foreach (TierUpgrade upgrade in tierUpgrades[previousTier])
            {
                totalUpgradeCount++;
                if (upgrade.percentage_level > 0 || upgrade.multiplier_level > 0)
                {
                    purchasedUpgradeCount++;
                }
            }

            CourierLicenseUpgrade slotUpgrade;
            if (courierSlotUpgrades.TryGetValue(previousTier, out slotUpgrade))
            {
                totalUpgradeCount++;
                if (slotUpgrade.level > 0)
                {
                    purchasedUpgradeCount++;
                }
            }

            TransitResonanceUpgrade transitResonanceUpgrade;
            if (transitResonanceUpgrades.TryGetValue(previousTier, out transitResonanceUpgrade))
            {
                totalUpgradeCount++;
                if (transitResonanceUpgrade.is_purchased)
                {
                    purchasedUpgradeCount++;
                }
            }

            SummoningCapacityUpgrade capacityUpgrade;
            if (spiritSummonCapacityUpgrades.TryGetValue(previousTier, out capacityUpgrade))
            {
                totalUpgradeCount++;
                if (capacityUpgrade.is_purchased)
                {
                    purchasedUpgradeCount++;
                }
            }

            SummoningRecoveryUpgrade recoveryUpgrade;
            if (spiritSummonRecoveryUpgrades.TryGetValue(previousTier, out recoveryUpgrade))
            {
                totalUpgradeCount++;
                if (recoveryUpgrade.is_purchased)
                {
                    purchasedUpgradeCount++;
                }
            }

            if (previousTier == 11)
            {
                totalUpgradeCount++;
                if (tier11_courier_level_unlock.level > 0)
                {
                    purchasedUpgradeCount++;
                }
            }

            int requiredUpgradeCount = (totalUpgradeCount * 3 + 3) / 4;
            if (purchasedUpgradeCount < requiredUpgradeCount)
            {
                return false;
            }
        }

        return true;
    }
}
