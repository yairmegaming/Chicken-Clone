using System;
using System.Collections.Generic;

public partial class GameManager
{
    public decimal GetSpiritHallCapacityMultiplier()
    {
        return upgrades.GetCombinedMultiplier(UpgradeType.SpiritHallCapacity)
            * essenceTemplate.spirit_hall_capacity_multiplier;
    }

    public decimal GetSpiritHallUpgradeCostMultiplier()
    {
        return upgrades.GetCombinedMultiplier(UpgradeType.SpiritHallUpgradeCost);
    }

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
        return balance.spiritHalls.newHallBaseCost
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

    private SpiritHall GetSpiritHallAt(int spiritHallIndex)
    {
        if (spiritHallIndex < 0 || spiritHallIndex >= ownedSpiritHalls.Count)
        {
            throw new ArgumentOutOfRangeException("spiritHallIndex");
        }

        return ownedSpiritHalls[spiritHallIndex];
    }
}
