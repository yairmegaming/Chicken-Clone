using System;
using System.Collections.Generic;

public partial class GameManager
{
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
}
