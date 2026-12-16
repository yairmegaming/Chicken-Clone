using System;
using System.Collections.Generic;

[Serializable]
public class AcademySaveData
{
    public const int CurrentVersion = 1;

    public int version = CurrentVersion;
    public long saved_at_utc_ticks;
    public string money;
    public string academy_spending;
    public string gross_earnings_since_ascension;
    public string lifetime_academy_spending;
    public string lifetime_earnings;
    public string lifetime_essence_delivered;
    public string lifetime_playtime_seconds;
    public string available_summoning_energy;
    public string seconds_until_next_summon;
    public string spirit_base_generation_rate;
    public int essence_tier;
    public int maximum_essence_tier_reached;
    public int spirit_hall_purchase_count;
    public long awakening_sigil_count;
    public long lifetime_spirits_summoned;
    public long lifetime_ascensions;
    public int summoning_button_held;
    public int spirit_generation_level;
    public int essence_alchemy_level;
    public int courier_routing_level;
    public long academy_marks;
    public long resonance_shards;
    public int crafted_relics;
    public int claimed_milestones;
    public int claimed_realm_milestones;
    public int relic_data_version;
    public int essence_lens_tier;
    public int courier_wayfinder_tier;
    public int summoning_bell_tier;
    public int active_trial_type = -1;
    public int trial_state;
    public string trial_progress;
    public string trial_seconds_remaining;
    public int trial_data_version;
    public AcademyTrialsSave trials;
    public int expedition_active;
    public int expedition_spirit_count;
    public string expedition_seconds_remaining;
    public List<int> spirit_hall_tiers = new List<int>();
    public List<CourierSaveData> couriers = new List<CourierSaveData>();
    public List<SpiritSaveData> spirits = new List<SpiritSaveData>();
    public List<TierUpgradeSaveData> tier_upgrades = new List<TierUpgradeSaveData>();
    public List<SpecialUpgradeSaveData> special_upgrades = new List<SpecialUpgradeSaveData>();
}

[Serializable]
public class CourierSaveData
{
    public int tier;
    public int tier11_capacity_level;
}

[Serializable]
public class SpiritSaveData
{
    public int location;
    public string remaining_transit_seconds;
}

[Serializable]
public class TierUpgradeSaveData
{
    public int tier;
    public int upgrade_type;
    public int percentage_level;
    public int multiplier_level;
}

[Serializable]
public class SpecialUpgradeSaveData
{
    public int category;
    public int tier;
    public int level;
    public int purchased;
}
