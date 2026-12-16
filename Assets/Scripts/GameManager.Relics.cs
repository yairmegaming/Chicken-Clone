using System;
using System.Collections.Generic;

public partial class GameManager
{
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

    public long GetRelicMarkCost(AcademyRelicType type)
    {
        int nextTier = GetRelicTier(type) + 1;
        return nextTier > AcademyRelics.MaximumTier ? 0L
            : AcademyRelics.GetMarkCost(type, nextTier, balance.relics.extraMarksEveryFourTiers);
    }

    public long GetRelicShardCost(AcademyRelicType type)
    {
        int nextTier = GetRelicTier(type) + 1;
        return nextTier > AcademyRelics.MaximumTier ? 0L
            : AcademyRelics.GetShardCost(type, nextTier, balance.relics.extraShardsPerTier);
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
}
