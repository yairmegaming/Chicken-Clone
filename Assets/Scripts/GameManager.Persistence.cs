using System;
using System.Collections.Generic;

public partial class GameManager
{
    public AcademySaveData CaptureSaveData()
    {
        AcademySaveData data = new AcademySaveData
        {
            saved_at_utc_ticks = DateTime.UtcNow.Ticks,
            money = SaveDecimal(money),
            academy_spending = SaveDecimal(academySpending),
            gross_earnings_since_ascension = SaveDecimal(grossEarningsSinceAscension),
            lifetime_academy_spending = SaveDecimal(lifetimeAcademySpending),
            lifetime_earnings = SaveDecimal(lifetimeEarnings),
            lifetime_essence_delivered = SaveDecimal(lifetimeEssenceDelivered),
            lifetime_playtime_seconds = SaveDecimal(lifetimePlaytimeSeconds),
            available_summoning_energy = SaveDecimal(availableSummoningEnergy),
            seconds_until_next_summon = SaveDecimal(secondsUntilNextSummon),
            spirit_base_generation_rate = SaveDecimal(spirit.essence_generation_rate),
            essence_tier = current_essence_tier,
            maximum_essence_tier_reached = maximumEssenceTierReached,
            spirit_hall_purchase_count = spiritHallPurchaseCount,
            awakening_sigil_count = awakeningSigilCount,
            lifetime_spirits_summoned = lifetimeSpiritsSummoned,
            lifetime_ascensions = lifetimeAscensions,
            spirit_generation_level = permanentResearch.spirit_attunement_level,
            essence_alchemy_level = permanentResearch.essence_alchemy_level,
            courier_routing_level = permanentResearch.courier_routing_level,
            academy_marks = academyMarks,
            resonance_shards = resonanceShards,
            crafted_relics = craftedRelicsMask,
            claimed_milestones = claimedMilestonesMask,
            claimed_realm_milestones = claimedRealmMilestonesMask,
            relic_data_version = 1,
            essence_lens_tier = relicTiers[(int)AcademyRelicType.EssenceLens],
            courier_wayfinder_tier = relicTiers[(int)AcademyRelicType.CourierWayfinder],
            summoning_bell_tier = relicTiers[(int)AcademyRelicType.SummoningBell],
            active_trial_type = -1,
            trial_state = (int)AcademyTrialState.NotStarted,
            trial_progress = "0",
            trial_seconds_remaining = "0",
            trial_data_version = trials == null ? 0 : 1,
            trials = trials == null ? null : trials.Capture(),
            expedition_active = expeditionActive ? 1 : 0,
            expedition_spirit_count = expeditionSpiritCount,
            expedition_seconds_remaining = SaveDecimal(expeditionSecondsRemaining),
            tier_upgrades = upgrades.CaptureTierProgress(),
            special_upgrades = upgrades.CaptureSpecialProgress()
        };

        foreach (SpiritHall spiritHall in ownedSpiritHalls)
        {
            data.spirit_hall_tiers.Add(spiritHall.spirit_hall_tier);
        }

        foreach (Courier courier in ownedCouriers)
        {
            data.couriers.Add(new CourierSaveData
            {
                tier = courier.courier_tier,
                tier11_capacity_level = courier.tier11_capacity_level
            });
        }

        foreach (Spirit housedSpirit in spiritsInHalls)
        {
            data.spirits.Add(new SpiritSaveData { location = 0, remaining_transit_seconds = "0" });
        }

        foreach (Spirit travellingSpirit in spiritsInTransit)
        {
            data.spirits.Add(new SpiritSaveData
            {
                location = 1,
                remaining_transit_seconds = SaveDecimal(travellingSpirit.remaining_transit_seconds)
            });
        }

        foreach (Spirit expeditionSpirit in spiritsOnExpedition)
        {
            data.spirits.Add(new SpiritSaveData { location = 2, remaining_transit_seconds = "0" });
        }

        return data;
    }

    public bool TryRestoreSaveData(AcademySaveData data, out string error)
    {
        error = null;
        if (data == null || data.version != AcademySaveData.CurrentVersion)
        {
            error = "Save data is missing or uses an unsupported version.";
            return false;
        }

        decimal savedMoney;
        decimal savedAcademySpending;
        decimal savedGrossEarnings;
        decimal savedLifetimeSpending;
        decimal savedLifetimeEarnings;
        decimal savedLifetimeEssence;
        decimal savedLifetimePlaytime;
        decimal savedSummoningEnergy;
        decimal savedSummonTimer;
        decimal savedSpiritRate;
        decimal savedTrialProgress;
        decimal savedTrialTimer;
        decimal savedExpeditionTimer;
        if (!TryParseSaveDecimal(data.money, out savedMoney)
            || !TryParseSaveDecimal(data.academy_spending, out savedAcademySpending)
            || !TryParseSaveDecimal(data.gross_earnings_since_ascension, out savedGrossEarnings)
            || !TryParseSaveDecimal(data.lifetime_academy_spending, out savedLifetimeSpending)
            || !TryParseSaveDecimal(data.lifetime_earnings, out savedLifetimeEarnings)
            || !TryParseSaveDecimal(data.lifetime_essence_delivered, out savedLifetimeEssence)
            || !TryParseSaveDecimal(data.lifetime_playtime_seconds, out savedLifetimePlaytime)
            || !TryParseSaveDecimal(data.available_summoning_energy, out savedSummoningEnergy)
            || !TryParseSaveDecimal(data.seconds_until_next_summon, out savedSummonTimer)
            || !TryParseSaveDecimal(data.spirit_base_generation_rate, out savedSpiritRate)
            || !TryParseSaveDecimal(data.trial_progress, out savedTrialProgress)
            || !TryParseSaveDecimal(data.trial_seconds_remaining, out savedTrialTimer)
            || !TryParseSaveDecimal(data.expedition_seconds_remaining, out savedExpeditionTimer))
        {
            error = "Save data contains an invalid numeric value.";
            return false;
        }

        bool expeditionIsActive = data.expedition_active != 0;
        AcademyTrialState savedTrialState = (AcademyTrialState)data.trial_state;
        if (savedMoney < 0m || savedAcademySpending < 0m || savedGrossEarnings < 0m
            || savedLifetimeSpending < 0m || savedLifetimeEarnings < 0m || savedLifetimeEssence < 0m
            || savedLifetimePlaytime < 0m || savedSummoningEnergy < 0m || savedSummonTimer < 0m
            || savedSpiritRate <= 0m || savedTrialProgress < 0m || savedTrialTimer < 0m
            || savedExpeditionTimer < 0m || data.essence_tier < 1
            || data.essence_tier > Essence.MaximumTier
            || data.maximum_essence_tier_reached < data.essence_tier
            || data.maximum_essence_tier_reached > Essence.MaximumTier
            || data.spirit_hall_purchase_count < 0
            || data.awakening_sigil_count < 0 || data.lifetime_spirits_summoned < 0
            || data.lifetime_ascensions < 0 || data.academy_marks < 0 || data.resonance_shards < 0
            || data.crafted_relics < 0 || data.crafted_relics > 7
            || data.claimed_milestones < 0 || data.claimed_milestones > 31
            || data.claimed_realm_milestones < 0
            || data.claimed_realm_milestones >= (1 << Essence.MaximumTier)
            || data.relic_data_version < 0 || data.relic_data_version > 1
            || data.spirit_generation_level < 0 || data.spirit_generation_level > AcademyResearch.MaximumLevel
            || data.essence_alchemy_level < 0 || data.essence_alchemy_level > AcademyResearch.MaximumLevel
            || data.courier_routing_level < 0 || data.courier_routing_level > AcademyResearch.MaximumLevel
            || data.spirit_hall_tiers == null || data.spirit_hall_tiers.Count < 1
            || data.spirit_hall_tiers.Count > 4 || data.couriers == null
            || data.couriers.Count < 1 || data.couriers.Count > Upgrades.MaximumCourierLimit
            || data.spirits == null || data.tier_upgrades == null || data.special_upgrades == null
            || !Enum.IsDefined(typeof(AcademyTrialState), savedTrialState)
            || data.expedition_active < 0 || data.expedition_active > 1
            || (data.active_trial_type < -1 || data.active_trial_type >= 3)
            || (savedTrialState == AcademyTrialState.Active && data.active_trial_type < 0)
            || (savedTrialState == AcademyTrialState.Active
                && (savedTrialTimer <= 0m || savedTrialTimer > 600m))
            || (expeditionIsActive && (savedExpeditionTimer <= 0m || savedExpeditionTimer > 604800m
                || data.expedition_spirit_count != 5))
            || (expeditionIsActive != (data.expedition_spirit_count > 0)))
        {
            error = "Save data failed validation.";
            return false;
        }

        int reachableRealmMask = (1 << data.maximum_essence_tier_reached) - 1;
        if ((data.claimed_realm_milestones & ~reachableRealmMask) != 0
            || (isTrialAcademy && data.claimed_realm_milestones != 0))
        {
            error = "Save data contains invalid realm milestones.";
            return false;
        }

        int[] restoredRelicTiers = new int[relicTiers.Length];
        if (data.relic_data_version == 0)
        {
            for (int index = 0; index < restoredRelicTiers.Length; index++)
            {
                restoredRelicTiers[index] = (data.crafted_relics & (1 << index)) != 0 ? 1 : 0;
            }
        }
        else
        {
            restoredRelicTiers[(int)AcademyRelicType.EssenceLens] = data.essence_lens_tier;
            restoredRelicTiers[(int)AcademyRelicType.CourierWayfinder] = data.courier_wayfinder_tier;
            restoredRelicTiers[(int)AcademyRelicType.SummoningBell] = data.summoning_bell_tier;
            for (int index = 0; index < restoredRelicTiers.Length; index++)
            {
                int tier = restoredRelicTiers[index];
                if (tier < 0 || tier > AcademyRelics.MaximumTier
                    || (tier > 0) != ((data.crafted_relics & (1 << index)) != 0)
                    || (!isTrialAcademy && tier > data.maximum_essence_tier_reached))
                {
                    error = "Save data contains invalid relic tiers.";
                    return false;
                }
            }
        }

        if (data.saved_at_utc_ticks <= 0 || data.saved_at_utc_ticks > DateTime.MaxValue.Ticks)
        {
            error = "Save data has an invalid timestamp.";
            return false;
        }

        List<SpiritHall> restoredHalls = new List<SpiritHall>();
        foreach (int tier in data.spirit_hall_tiers)
        {
            if (tier < 1 || tier > SpiritHall.MaximumTier)
            {
                error = "Save data contains an invalid Spirit Hall tier.";
                return false;
            }

            SpiritHall hall = new SpiritHall();
            for (int level = 1; level < tier; level++)
            {
                hall.UpgradeTier();
            }

            restoredHalls.Add(hall);
        }

        List<Courier> restoredCouriers = new List<Courier>();
        foreach (CourierSaveData savedCourier in data.couriers)
        {
            if (savedCourier == null || savedCourier.tier < 1
                || savedCourier.tier > Courier.MaximumTier
                || savedCourier.tier11_capacity_level < 0
                || savedCourier.tier11_capacity_level > Tier11CourierLevelUnlock.MaximumCapacityLevels
                || (savedCourier.tier11_capacity_level > 0 && savedCourier.tier != Courier.MaximumTier))
            {
                error = "Save data contains an invalid courier.";
                return false;
            }

            Courier courier = new Courier();
            for (int level = 1; level < savedCourier.tier; level++)
            {
                courier.UpgradeTier();
            }

            for (int level = 0; level < savedCourier.tier11_capacity_level; level++)
            {
                courier.UpgradeTier11Capacity();
            }

            restoredCouriers.Add(courier);
        }

        List<Spirit> restoredHousedSpirits = new List<Spirit>();
        List<Spirit> restoredTravellingSpirits = new List<Spirit>();
        List<Spirit> restoredExpeditionSpirits = new List<Spirit>();
        foreach (SpiritSaveData savedSpirit in data.spirits)
        {
            if (savedSpirit == null)
            {
                error = "Save data contains an invalid spirit.";
                return false;
            }

            Spirit restoredSpirit = new Spirit();
            restoredSpirit.essence_generation_rate = savedSpiritRate;
            if (savedSpirit.location == 0)
            {
                restoredHousedSpirits.Add(restoredSpirit);
            }
            else if (savedSpirit.location == 1)
            {
                decimal remainingTransit;
                if (!TryParseSaveDecimal(savedSpirit.remaining_transit_seconds, out remainingTransit)
                    || remainingTransit <= 0m || remainingTransit > SpiritTransitSeconds)
                {
                    error = "Save data contains an invalid spirit transit timer.";
                    return false;
                }

                restoredSpirit.is_transit = true;
                restoredSpirit.remaining_transit_seconds = remainingTransit;
                restoredTravellingSpirits.Add(restoredSpirit);
            }
            else if (savedSpirit.location == 2 && expeditionIsActive)
            {
                restoredExpeditionSpirits.Add(restoredSpirit);
            }
            else
            {
                error = "Save data contains an invalid spirit location.";
                return false;
            }
        }

        if (restoredExpeditionSpirits.Count != data.expedition_spirit_count
            || (expeditionIsActive && restoredExpeditionSpirits.Count != 5)
            || (!expeditionIsActive && restoredExpeditionSpirits.Count != 0))
        {
            error = "Save data contains an inconsistent expedition party.";
            return false;
        }

        Upgrades restoredUpgrades = new Upgrades(balance.upgrades.firstTierBaseCost);
        try
        {
            restoredUpgrades.RestoreProgress(data.tier_upgrades, data.special_upgrades);
        }
        catch (ArgumentException exception)
        {
            error = "Save data contains invalid upgrade progress: " + exception.Message;
            return false;
        }

        if (restoredCouriers.Count > restoredUpgrades.GetMaximumCourierLimit())
        {
            error = "Save data contains more couriers than the unlocked limit.";
            return false;
        }

        int restoredSpiritCount = restoredHousedSpirits.Count
            + restoredTravellingSpirits.Count
            + restoredExpeditionSpirits.Count;
        decimal baseHallCapacity = 0m;
        foreach (SpiritHall hall in restoredHalls)
        {
            baseHallCapacity += hall.capacity;
        }

        Essence restoredEssence = new Essence(data.essence_tier);
        decimal effectiveHallCapacity = baseHallCapacity
            * restoredUpgrades.GetCombinedMultiplier(UpgradeType.SpiritHallCapacity)
            * restoredEssence.spirit_hall_capacity_multiplier;
        if (restoredSpiritCount > Math.Floor(effectiveHallCapacity))
        {
            error = "Save data contains more spirits than the unlocked Spirit Hall capacity.";
            return false;
        }

        if (data.trial_data_version < 0 || data.trial_data_version > 1)
        {
            error = "Unsupported trial save version.";
            return false;
        }

        AcademyTrialsSave savedTrials = data.trial_data_version == 1 ? data.trials : null;
        AcademyTrials validatedTrials = null;
        if (trials != null)
        {
            validatedTrials = new AcademyTrials(this);
            if ((data.trial_data_version == 1 && savedTrials == null)
                || !validatedTrials.TryRestore(savedTrials, out error))
            {
                if (error == null) error = "Missing trial save data.";
                return false;
            }
        }
        else if (data.trial_data_version != 0)
        {
            error = "A trial academy cannot contain another trial.";
            return false;
        }

        money = savedMoney;
        academySpending = savedAcademySpending;
        grossEarningsSinceAscension = savedGrossEarnings;
        lifetimeAcademySpending = savedLifetimeSpending;
        lifetimeEarnings = savedLifetimeEarnings;
        lifetimeEssenceDelivered = savedLifetimeEssence;
        lifetimePlaytimeSeconds = savedLifetimePlaytime;
        availableSummoningEnergy = savedSummoningEnergy;
        secondsUntilNextSummon = savedSummonTimer;
        spirit = new Spirit { essence_generation_rate = savedSpiritRate };
        essenceTemplate = restoredEssence;
        maximumEssenceTierReached = data.maximum_essence_tier_reached;
        spiritHallPurchaseCount = data.spirit_hall_purchase_count;
        awakeningSigilCount = data.awakening_sigil_count;
        lifetimeSpiritsSummoned = data.lifetime_spirits_summoned;
        lifetimeAscensions = data.lifetime_ascensions;
        academyMarks = data.academy_marks;
        resonanceShards = data.resonance_shards;
        craftedRelicsMask = data.crafted_relics;
        claimedMilestonesMask = data.claimed_milestones;
        claimedRealmMilestonesMask = data.claimed_realm_milestones;
        Array.Copy(restoredRelicTiers, relicTiers, relicTiers.Length);
        expeditionActive = expeditionIsActive;
        expeditionSpiritCount = data.expedition_spirit_count;
        expeditionSecondsRemaining = savedExpeditionTimer;
        permanentResearch.RestoreLevels(
            data.spirit_generation_level,
            data.essence_alchemy_level,
            data.courier_routing_level);

        ownedSpiritHalls.Clear();
        ownedSpiritHalls.AddRange(restoredHalls);
        ownedCouriers.Clear();
        ownedCouriers.AddRange(restoredCouriers);
        spiritsInHalls.Clear();
        spiritsInHalls.AddRange(restoredHousedSpirits);
        spiritsInTransit.Clear();
        spiritsInTransit.AddRange(restoredTravellingSpirits);
        spiritsOnExpedition.Clear();
        spiritsOnExpedition.AddRange(restoredExpeditionSpirits);
        upgrades = restoredUpgrades;
        if (trials != null && !trials.TryRestore(savedTrials, out error))
        {
            return false;
        }
        summonButtonHeld = false;
        availableSummoningEnergy = Math.Min(availableSummoningEnergy, GetMaximumSummoningEnergy());
        UpdateRealmMilestones();
        return true;
    }
}
