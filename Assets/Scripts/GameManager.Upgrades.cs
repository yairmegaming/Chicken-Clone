using System;
using System.Collections.Generic;

public partial class GameManager
{
    public decimal GetPercentageBonus(UpgradeType type)
    {
        return upgrades.GetCombinedPercentageBonus(type);
    }

    public decimal GetMultiplierTrackValue(UpgradeType type)
    {
        return upgrades.GetCombinedMultiplier(type, UpgradeTrack.Multiplier);
    }

    public IList<TierUpgrade> GetUpgradesForTier(int tier)
    {
        return upgrades.GetUpgradesForTier(tier);
    }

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
}
