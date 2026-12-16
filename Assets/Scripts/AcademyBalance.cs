using System;
using UnityEngine;

[Serializable]
public sealed class AcademyBalance
{
    [Serializable]
    public sealed class SummoningSettings
    {
        [Tooltip("Percentage of base summon capacity recovered per minute (0-10000).")]
        public float recoveryPercentPerMinute = (float)GameManager.BaseSummoningRecoveryPercentPerMinute;
        [Tooltip("Time between held summons in seconds (0.01-86400).")]
        public float repeatSeconds = (float)GameManager.SpiritSummonRepeatSeconds;
    }

    [Serializable]
    public sealed class EconomySettings
    {
        [Tooltip("Base essence per spirit per minute for new or reset academies (0.01-1000000).")]
        public float baseEssencePerSpiritPerMinute = 1f;
    }

    [Serializable]
    public sealed class RealmSettings
    {
        [Tooltip("Academy Value needed for the first realm advance (1-1000000000).")]
        public int firstAcademyValue = (int)GameManager.FirstEssenceTierUpgradeAcademyValue;
        [Tooltip("Multiplier applied to each subsequent realm requirement (1-10).")]
        public float requirementMultiplier = (float)GameManager.EssenceTierUpgradeAcademyValueMultiplier;
        [Tooltip("Gross earnings required for each ascension Sigil (at least 1).")]
        public int earningsPerSigil = (int)GameManager.AwakeningSigilEarningsThreshold;
    }

    [Serializable]
    public sealed class ExpeditionSettings
    {
        [Tooltip("Duration in seconds for new expeditions (1-604800).")]
        public int durationSeconds = 600;
    }

    [Serializable]
    public sealed class SpiritHallSettings
    {
        [Tooltip("Base price of a new hall before purchase modifiers (1-1000000000).")]
        public int newHallBaseCost = 100;
    }

    [Serializable]
    public sealed class CourierSettings
    {
        [Tooltip("Price of a new courier (1-1000000000).")]
        public int newCourierCost = 100;
    }

    [Serializable]
    public sealed class UpgradeSettings
    {
        [Tooltip("Starting upgrade price in tier 1 before tier growth (1-1000000000).")]
        public int firstTierBaseCost = 100;
    }

    [Serializable]
    public sealed class ResearchSettings
    {
        [Tooltip("Sigil cost of the first level in each branch (1-1000000000).")]
        public int firstLevelSigils = (int)AcademyResearch.FirstLevelCost;
        [Tooltip("Multiplier for each subsequent research price (1-1.3).")]
        public float costGrowth = (float)AcademyResearch.LevelCostGrowth;
    }

    [Serializable]
    public sealed class RelicSettings
    {
        [Tooltip("Extra Marks added per four relic tiers (0-1000000).")]
        public int extraMarksEveryFourTiers = 1;
        [Tooltip("Extra Shards added per relic tier (0-1000000).")]
        public int extraShardsPerTier = 5;
    }

    [Serializable]
    public sealed class MilestoneSettings
    {
        [Tooltip("Marks awarded per realm number (0-1000000).")]
        public int marksPerRealm = 2;
        [Tooltip("Shards awarded per realm number (0-1000000).")]
        public int shardsPerRealm = 5;
        [Tooltip("One Sigil is awarded at each multiple of this realm interval (1-17).")]
        public int sigilEveryRealms = 4;
    }

    [Serializable]
    public sealed class SavingSettings
    {
        [Tooltip("Seconds between autosaves (1-86400).")]
        public float autosaveSeconds = 15f;
        [Tooltip("Maximum main-academy offline simulation in seconds (0-604800).")]
        public int maximumOfflineSeconds = (int)AcademySaveSystem.MaximumOfflineSeconds;
    }

    public SummoningSettings summoning = new SummoningSettings();
    public EconomySettings economy = new EconomySettings();
    public RealmSettings realms = new RealmSettings();
    public ExpeditionSettings expeditions = new ExpeditionSettings();
    public SpiritHallSettings spiritHalls = new SpiritHallSettings();
    public CourierSettings couriers = new CourierSettings();
    public UpgradeSettings upgrades = new UpgradeSettings();
    public ResearchSettings research = new ResearchSettings();
    public RelicSettings relics = new RelicSettings();
    public MilestoneSettings milestones = new MilestoneSettings();
    public SavingSettings saving = new SavingSettings();

    public AcademyBalance Snapshot()
    {
        if (summoning == null || economy == null || realms == null || expeditions == null || saving == null
            || spiritHalls == null || couriers == null || upgrades == null || research == null
            || relics == null || milestones == null)
        {
            throw new InvalidOperationException("An academy balance settings group is missing.");
        }

        ValidateRange(summoning.recoveryPercentPerMinute, 0f, 10000f, "Summoning recovery percent per minute");
        ValidateRange(summoning.repeatSeconds, 0.01f, 86400f, "Summoning repeat seconds");
        ValidateRange(economy.baseEssencePerSpiritPerMinute, 0.01f, 1000000f, "Base essence generation per spirit");
        ValidateRange(realms.firstAcademyValue, 1, 1000000000, "First realm Academy Value");
        ValidateRange(realms.requirementMultiplier, 1f, 10f, "Realm requirement multiplier");
        ValidateRange(realms.earningsPerSigil, 1, int.MaxValue, "Earnings per Sigil");
        ValidateRange(expeditions.durationSeconds, 1, 604800, "Expedition duration seconds");
        ValidateRange(spiritHalls.newHallBaseCost, 1, 1000000000, "New Spirit Hall base cost");
        ValidateRange(couriers.newCourierCost, 1, 1000000000, "New courier cost");
        ValidateRange(upgrades.firstTierBaseCost, 1, 1000000000, "First upgrade tier base cost");
        ValidateRange(research.firstLevelSigils, 1, 1000000000, "First research level Sigils");
        ValidateRange(research.costGrowth, 1f, 1.3f, "Research cost growth");
        ValidateRange(relics.extraMarksEveryFourTiers, 0, 1000000, "Relic extra Marks every four tiers");
        ValidateRange(relics.extraShardsPerTier, 0, 1000000, "Relic extra Shards per tier");
        ValidateRange(milestones.marksPerRealm, 0, 1000000, "Milestone Marks per realm");
        ValidateRange(milestones.shardsPerRealm, 0, 1000000, "Milestone Shards per realm");
        ValidateRange(milestones.sigilEveryRealms, 1, 17, "Milestone Sigil interval");
        ValidateRange(saving.autosaveSeconds, 1f, 86400f, "Autosave seconds");
        ValidateRange(saving.maximumOfflineSeconds, 0, 604800, "Maximum offline seconds");

        return new AcademyBalance
        {
            summoning = new SummoningSettings
            {
                recoveryPercentPerMinute = summoning.recoveryPercentPerMinute,
                repeatSeconds = summoning.repeatSeconds
            },
            economy = new EconomySettings { baseEssencePerSpiritPerMinute = economy.baseEssencePerSpiritPerMinute },
            realms = new RealmSettings
            {
                firstAcademyValue = realms.firstAcademyValue,
                requirementMultiplier = realms.requirementMultiplier,
                earningsPerSigil = realms.earningsPerSigil
            },
            expeditions = new ExpeditionSettings { durationSeconds = expeditions.durationSeconds },
            spiritHalls = new SpiritHallSettings { newHallBaseCost = spiritHalls.newHallBaseCost },
            couriers = new CourierSettings { newCourierCost = couriers.newCourierCost },
            upgrades = new UpgradeSettings { firstTierBaseCost = upgrades.firstTierBaseCost },
            research = new ResearchSettings
            {
                firstLevelSigils = research.firstLevelSigils,
                costGrowth = research.costGrowth
            },
            relics = new RelicSettings
            {
                extraMarksEveryFourTiers = relics.extraMarksEveryFourTiers,
                extraShardsPerTier = relics.extraShardsPerTier
            },
            milestones = new MilestoneSettings
            {
                marksPerRealm = milestones.marksPerRealm,
                shardsPerRealm = milestones.shardsPerRealm,
                sigilEveryRealms = milestones.sigilEveryRealms
            },
            saving = new SavingSettings
            {
                autosaveSeconds = saving.autosaveSeconds,
                maximumOfflineSeconds = saving.maximumOfflineSeconds
            }
        };
    }

    private static void ValidateRange(float value, float minimum, float maximum, string name)
    {
        if (float.IsNaN(value) || float.IsInfinity(value) || value < minimum || value > maximum)
        {
            throw new InvalidOperationException(name + " must be between " + minimum + " and " + maximum + ".");
        }
    }

    private static void ValidateRange(int value, int minimum, int maximum, string name)
    {
        if (value < minimum || value > maximum)
        {
            throw new InvalidOperationException(name + " must be between " + minimum + " and " + maximum + ".");
        }
    }
}
