using System;
using System.Collections.Generic;

public partial class GameManager
{
    public UpgradePurchaseResult DispatchExpedition()
    {
        const int requiredSpirits = 5;
        if (expeditionActive)
        {
            return UpgradePurchaseResult.UpgradeUnavailable;
        }

        if (current_essence_tier < 3)
        {
            return UpgradePurchaseResult.TierLocked;
        }

        if (spirit_count < requiredSpirits)
        {
            return UpgradePurchaseResult.InsufficientSpirits;
        }

        for (int index = 0; index < requiredSpirits; index++)
        {
            int spiritIndex = spiritsInHalls.Count - 1;
            spiritsOnExpedition.Add(spiritsInHalls[spiritIndex]);
            spiritsInHalls.RemoveAt(spiritIndex);
        }

        expeditionSpiritCount = requiredSpirits;
        expeditionSecondsRemaining = balance.expeditions.durationSeconds;
        expeditionActive = true;
        return UpgradePurchaseResult.Purchased;
    }

    private void CompleteExpeditionIfReady()
        {
            if (!expeditionActive || expeditionSecondsRemaining > 0m)
            {
                return;
            }

            foreach (Spirit spirit in spiritsOnExpedition)
            {
                spirit.is_transit = false;
                spirit.remaining_transit_seconds = 0m;
                spiritsInHalls.Add(spirit);
            }

            spiritsOnExpedition.Clear();
            long reward = Math.Max(1L, current_essence_tier * 5L);
            resonanceShards = AddSaturating(resonanceShards, reward);
            expeditionActive = false;
            expeditionSpiritCount = 0;
            expeditionSecondsRemaining = 0m;
        }
}
