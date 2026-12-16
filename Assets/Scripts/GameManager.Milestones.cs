using System;
using System.Collections.Generic;

public partial class GameManager
{
    public bool IsRealmMilestoneClaimed(int realm)
    {
        if (realm < 1 || realm > Essence.MaximumTier)
        {
            throw new ArgumentOutOfRangeException("realm");
        }

        return (claimedRealmMilestonesMask & (1 << (realm - 1))) != 0;
    }

    public long GetRealmMilestoneMarkReward(int realm)
    {
        return AcademyRealmMilestones.GetMarkReward(realm, balance.milestones.marksPerRealm);
    }

    public long GetRealmMilestoneShardReward(int realm)
    {
        return AcademyRealmMilestones.GetShardReward(realm, balance.milestones.shardsPerRealm);
    }

    public long GetRealmMilestoneSigilReward(int realm)
    {
        return AcademyRealmMilestones.GetSigilReward(realm, balance.milestones.sigilEveryRealms);
    }

    private void UpdateMilestones()
        {
            AwardMilestone(0, lifetimeSpiritsSummoned >= 10);
            AwardMilestone(1, lifetimeSpiritsSummoned >= 100);
            AwardMilestone(2, lifetimeEssenceDelivered >= 1000m);
            AwardMilestone(3, maximumEssenceTierReached >= 5);
            AwardMilestone(4, lifetimeAscensions >= 1);
        }

    private void UpdateRealmMilestones()
    {
        if (isTrialAcademy)
        {
            return;
        }

        for (int realm = 1; realm <= maximumEssenceTierReached; realm++)
        {
            int bit = 1 << (realm - 1);
            if ((claimedRealmMilestonesMask & bit) != 0)
            {
                continue;
            }

            claimedRealmMilestonesMask |= bit;
            academyMarks = AddSaturating(academyMarks, GetRealmMilestoneMarkReward(realm));
            resonanceShards = AddSaturating(resonanceShards, GetRealmMilestoneShardReward(realm));
            awakeningSigilCount = AddSaturating(awakeningSigilCount, GetRealmMilestoneSigilReward(realm));
        }
    }

    private void AwardMilestone(int index, bool achieved)
        {
            int milestoneBit = 1 << index;
            if (achieved && (claimedMilestonesMask & milestoneBit) == 0)
            {
                claimedMilestonesMask |= milestoneBit;
                academyMarks = AddSaturating(academyMarks, 1L);
            }
        }
}
