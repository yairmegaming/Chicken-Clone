using System;
using System.Collections.Generic;

public partial class GameManager
{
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

    public decimal GetCourierPurchaseCost()
    {
        return balance.couriers.newCourierCost;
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

    private Courier GetCourierAt(int courierIndex)
    {
        if (courierIndex < 0 || courierIndex >= ownedCouriers.Count)
        {
            throw new ArgumentOutOfRangeException("courierIndex");
        }

        return ownedCouriers[courierIndex];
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
