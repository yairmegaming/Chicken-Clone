using System;
using System.Collections.Generic;

public partial class GameManager
{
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

    public decimal GetTransitResonanceMultiplier()
    {
        return 1m + GetTransitResonanceBonus();
    }

    public decimal GetTransitResonanceBonus()
    {
        return upgrades.GetTransitResonanceBonus();
    }

    public decimal GetEssenceProductionPerMinute()
    {
        return spirit_count * GetEssenceGenerationRatePerSpirit();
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
}
