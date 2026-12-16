using System;
using System.Collections.Generic;

public partial class GameManager
{
    internal GameManager CreateTrialAcademy(TrialDefinition definition)
    {
        GameManager trial = new GameManager(false, balance);
        trial.awakeningSigilCount = awakeningSigilCount;
        trial.craftedRelicsMask = craftedRelicsMask;
        Array.Copy(relicTiers, trial.relicTiers, relicTiers.Length);
        trial.permanentResearch.RestoreLevels(
            permanentResearch.spirit_attunement_level,
            permanentResearch.essence_alchemy_level,
            permanentResearch.courier_routing_level);
        trial.ApplyTrialRealm(definition);
        return trial;
    }

    internal void ApplyTrialRealm(TrialDefinition definition)
    {
        essenceTemplate = new Essence(definition.effectTier);
        essenceTemplate.name = definition.displayName;
        essenceTemplate.base_value = definition.BaseValue;
        maximumEssenceTierReached = Math.Max(maximumEssenceTierReached, definition.effectTier);
    }

    internal void AddTrialRewards(long sigils, long shards, long marks)
    {
        awakeningSigilCount = AddSaturating(awakeningSigilCount, sigils);
        resonanceShards = AddSaturating(resonanceShards, shards);
        academyMarks = AddSaturating(academyMarks, marks);
    }
}
