using System;
using System.Collections.Generic;

public partial class GameManager
{
    public decimal GetMaximumSummoningEnergy()
    {
        decimal bonusPercentage = upgrades.GetSummoningCapacityBonusPercentage();
        return BaseSummoningCapacity * (1m + bonusPercentage / 100m);
    }

    public decimal GetSummoningEnergyRecoveryPerMinute()
    {
        decimal totalRecoveryPercentage = (decimal)balance.summoning.recoveryPercentPerMinute
            + upgrades.GetSummoningRecoveryBonusPercentagePerMinute();
        decimal relicMultiplier = GetRelicMultiplier(AcademyRelicType.SummoningBell);
        return BaseSummoningCapacity
            * totalRecoveryPercentage / 100m
            * essenceTemplate.summoning_recovery_multiplier
            * relicMultiplier;
    }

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
            secondsUntilNextSummon = (decimal)balance.summoning.repeatSeconds;
        }
    }

    public void ReleaseSpiritSummonButton()
    {
        summonButtonHeld = false;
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
}
