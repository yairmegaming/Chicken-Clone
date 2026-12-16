using System;
using System.Collections.Generic;

public partial class GameManager
{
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

        decimal requirement = balance.realms.firstAcademyValue;
        for (int tier = 2; tier <= current_essence_tier; tier++)
        {
            requirement *= (decimal)balance.realms.requirementMultiplier;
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

    /// <summary>Returns Sigils based on gross earnings since the last ascension.</summary>
    public long GetAwakeningSigilsForAscension()
    {
        decimal reward = decimal.Floor(grossEarningsSinceAscension / balance.realms.earningsPerSigil);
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

        spirit = new Spirit { essence_generation_rate = (decimal)balance.economy.baseEssencePerSpiritPerMinute };
        spiritHallTemplate = new SpiritHall();
        courierTemplate = new Courier();
        essenceTemplate = new Essence(essenceTier);
        upgrades = new Upgrades(balance.upgrades.firstTierBaseCost);

        if (resetAscensionEarnings)
        {
            grossEarningsSinceAscension = 0m;
        }

        AddStarterAcademy();
    }
}
