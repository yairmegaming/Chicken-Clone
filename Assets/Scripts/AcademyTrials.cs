using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

// Kept for reading saves created before the monthly trial system.
public enum AcademyTrialState
{
    NotStarted,
    Active,
    Completed,
    Failed
}

[Serializable]
public class TrialMonthSave
{
    public int month;
    public List<TrialDefinition> trials = new List<TrialDefinition>();
}

[Serializable]
public class TrialRewardSave
{
    public int month;
    public string id;
    public int claimed;
}

[Serializable]
public class AcademyTrialsSave
{
    public List<TrialMonthSave> months = new List<TrialMonthSave>();
    public List<TrialRewardSave> rewards = new List<TrialRewardSave>();
    public int isActive;
    public TrialDefinition activeTrial;
    public int activeMonth;
    public long lastUpdateTicks;
    public string remainingSeconds;
    public string academyJson;
    public int balanceVersion;
    public AcademyBalance activeBalance;
}

public sealed class AcademyTrials
{
    private readonly GameManager main;
    private List<TrialDefinition> catalog;
    private List<TrialMonthSave> months = new List<TrialMonthSave>();
    private List<TrialRewardSave> rewards = new List<TrialRewardSave>();
    private TrialDefinition activeTrial;
    private int activeMonth;
    private DateTime lastUpdate;
    private decimal remainingSeconds;
    private GameManager academy;
    private bool clockWarningIssued;
    private string pendingMessage;

    public AcademyTrials(GameManager main)
    {
        this.main = main;
        Configure(null);
    }

    public TrialDefinition ActiveTrial { get { return activeTrial; } }
    public GameManager Academy { get { return academy; } }
    public decimal RemainingSeconds { get { return remainingSeconds; } }
    public decimal Progress { get { return academy == null ? 0m : academy.lifetime_essence_delivered; } }
    public bool IsActive { get { return activeTrial != null; } }
    public int ClaimedActive { get { return IsActive ? Claimed(activeMonth, activeTrial.id) : 0; } }

    public string ConsumeMessage()
    {
        string message = pendingMessage;
        pendingMessage = null;
        return message;
    }

    public void Configure(TrialCatalog source)
    {
        List<TrialDefinition> definitions = source == null ? TrialDefinition.CreateDefaults() : source.trials;
        if (definitions == null || definitions.Count < 15)
        {
            throw new InvalidOperationException("The trial catalog must contain at least 15 definitions.");
        }

        HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
        List<TrialDefinition> checkedDefinitions = new List<TrialDefinition>();
        foreach (TrialDefinition definition in definitions)
        {
            string error = null;
            if (definition == null || !definition.TryValidate(out error)
                || !ids.Add(definition.id))
            {
                throw new InvalidOperationException("Invalid trial catalog: " + (error ?? "duplicate or missing trial ID"));
            }

            checkedDefinitions.Add(definition.Copy());
        }

        checkedDefinitions.Sort(delegate(TrialDefinition a, TrialDefinition b)
        {
            return string.CompareOrdinal(a.id, b.id);
        });
        catalog = checkedDefinitions;
    }

    private static int Month(DateTime utc)
    {
        return utc.Year * 12 + utc.Month - 1;
    }

    public IList<TrialDefinition> GetCurrentTrials(DateTime utc)
    {
        int month = Month(utc);
        foreach (TrialMonthSave saved in months)
        {
            if (saved.month == month)
            {
                return saved.trials.AsReadOnly();
            }
        }

        TrialMonthSave created = new TrialMonthSave { month = month };
        int start = (int)(((long)month * 5) % catalog.Count);
        for (int attempt = 0; attempt < catalog.Count; attempt++)
        {
            created.trials.Clear();
            for (int index = 0; index < 5; index++)
            {
                created.trials.Add(catalog[(start + attempt + index) % catalog.Count].Copy());
            }

            if (!MatchesRecentMonth(created))
            {
                months.Add(created);
                return created.trials.AsReadOnly();
            }
        }

        throw new InvalidOperationException("Could not select five trials without repeating a recent group.");
    }

    private bool MatchesRecentMonth(TrialMonthSave candidate)
    {
        foreach (TrialMonthSave previous in months)
        {
            if (previous.month < candidate.month - 2 || previous.month >= candidate.month)
            {
                continue;
            }

            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (TrialDefinition trial in previous.trials) ids.Add(trial.id);
            bool matches = true;
            foreach (TrialDefinition trial in candidate.trials) matches &= ids.Contains(trial.id);
            if (matches) return true;
        }

        return false;
    }

    public int Claimed(int month, string id)
    {
        foreach (TrialRewardSave record in rewards)
        {
            if (record.month == month && record.id == id) return record.claimed;
        }

        return 0;
    }

    public int CurrentClaimed(string id, DateTime utc)
    {
        return Claimed(Month(utc), id);
    }

    public bool Start(string id, DateTime utc, out string error)
    {
        if (IsActive)
        {
            error = "A trial is already active.";
            return false;
        }

        TrialDefinition selected = null;
        foreach (TrialDefinition trial in GetCurrentTrials(utc))
        {
            if (trial.id == id) selected = trial;
        }

        if (selected == null)
        {
            error = "That trial is not available this month.";
            return false;
        }

        int month = Month(utc);
        if (Claimed(month, id) == 7)
        {
            error = "All rewards for this trial have already been claimed this month.";
            return false;
        }

        activeTrial = selected.Copy();
        activeMonth = month;
        remainingSeconds = (decimal)activeTrial.durationHours * 3600m;
        lastUpdate = utc;
        academy = main.CreateTrialAcademy(activeTrial);
        error = null;
        return true;
    }

    public void Advance(DateTime utc)
    {
        if (!IsActive) return;
        decimal elapsed = (decimal)(utc - lastUpdate).TotalSeconds;
        if (elapsed < 0m)
        {
            if (!clockWarningIssued)
            {
                Debug.LogWarning("System clock moved backwards; trial progress is paused until it catches up.");
                clockWarningIssued = true;
            }
            return;
        }

        clockWarningIssued = false;
        decimal step = Math.Min(remainingSeconds, elapsed);
        if (step > 0m)
        {
            academy.SimulateOfflineProgress(step);
            remainingSeconds -= step;
            lastUpdate = utc;
            AwardReachedGoals();
        }

        if (remainingSeconds <= 0m || Claimed(activeMonth, activeTrial.id) == 7)
        {
            pendingMessage = string.IsNullOrEmpty(pendingMessage)
                ? "Trial ended. Claimed milestone rewards are saved."
                : pendingMessage + " Trial ended.";
            activeTrial = null;
            academy = null;
            remainingSeconds = 0m;
        }
    }

    private void AwardReachedGoals()
    {
        TrialRewardSave record = null;
        foreach (TrialRewardSave item in rewards)
        {
            if (item.month == activeMonth && item.id == activeTrial.id) record = item;
        }

        if (record == null)
        {
            record = new TrialRewardSave { month = activeMonth, id = activeTrial.id };
            rewards.Add(record);
        }

        decimal sold = academy.lifetime_essence_delivered;
        if (sold >= activeTrial.firstGoal && (record.claimed & 1) == 0)
        {
            main.AddTrialRewards(activeTrial.SigilReward, 0, 0);
            record.claimed |= 1;
            pendingMessage = "Trial milestone 1: " + activeTrial.SigilReward + " Awakening Sigils.";
        }
        if (sold >= activeTrial.secondGoal && (record.claimed & 2) == 0)
        {
            main.AddTrialRewards(0, 2, 0);
            record.claimed |= 2;
            pendingMessage = (pendingMessage ?? string.Empty) + " Trial milestone 2: 2 Resonance Shards.";
        }
        if (sold >= activeTrial.thirdGoal && (record.claimed & 4) == 0)
        {
            main.AddTrialRewards(0, 0, 3);
            record.claimed |= 4;
            pendingMessage = (pendingMessage ?? string.Empty) + " Trial milestone 3: 3 Academy Marks.";
        }
    }

    public AcademyTrialsSave Capture()
    {
        return new AcademyTrialsSave
        {
            months = months,
            rewards = rewards,
            isActive = IsActive ? 1 : 0,
            activeTrial = activeTrial,
            activeMonth = activeMonth,
            lastUpdateTicks = IsActive ? lastUpdate.Ticks : 0L,
            remainingSeconds = remainingSeconds.ToString(CultureInfo.InvariantCulture),
            academyJson = academy == null ? null : JsonUtility.ToJson(academy.CaptureSaveData()),
            balanceVersion = academy == null ? 0 : 1,
            activeBalance = academy == null ? null : academy.balance.Snapshot()
        };
    }

    public bool TryRestore(AcademyTrialsSave saved, out string error)
    {
        error = null;
        if (saved == null)
        {
            months = new List<TrialMonthSave>();
            rewards = new List<TrialRewardSave>();
            activeTrial = null;
            academy = null;
            remainingSeconds = 0m;
            pendingMessage = null;
            clockWarningIssued = false;
            return true;
        }
        decimal remaining;
        if (saved.months == null || saved.rewards == null || saved.isActive < 0 || saved.isActive > 1
            || saved.balanceVersion < 0 || saved.balanceVersion > 1
            || !decimal.TryParse(saved.remainingSeconds, NumberStyles.Number, CultureInfo.InvariantCulture, out remaining)
            || remaining < 0m)
        {
            error = "Invalid trial save data.";
            return false;
        }

        Dictionary<int, HashSet<string>> monthIds = new Dictionary<int, HashSet<string>>();
        foreach (TrialMonthSave month in saved.months)
        {
            if (month == null || month.month < 12 || month.month > 119999 || monthIds.ContainsKey(month.month)
                || month.trials == null || month.trials.Count != 5)
            {
                error = "Invalid trial rotation.";
                return false;
            }
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (TrialDefinition definition in month.trials)
            {
                string problem;
                if (definition == null || !definition.TryValidate(out problem) || !ids.Add(definition.id))
                {
                    error = "Invalid trial in rotation.";
                    return false;
                }
            }
            monthIds.Add(month.month, ids);
        }
        HashSet<string> rewardIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (TrialRewardSave reward in saved.rewards)
        {
            HashSet<string> availableIds;
            if (reward == null || !monthIds.TryGetValue(reward.month, out availableIds)
                || string.IsNullOrEmpty(reward.id) || !availableIds.Contains(reward.id)
                || (reward.claimed != 0 && reward.claimed != 1 && reward.claimed != 3 && reward.claimed != 7)
                || !rewardIds.Add(reward.month + ":" + reward.id))
            {
                error = "Invalid trial rewards.";
                return false;
            }
        }

        GameManager restored = null;
        if (saved.isActive == 1)
        {
            string problem;
            HashSet<string> availableIds;
            if (saved.activeTrial == null || !saved.activeTrial.TryValidate(out problem) || saved.activeMonth < 12
                || !monthIds.TryGetValue(saved.activeMonth, out availableIds)
                || !availableIds.Contains(saved.activeTrial.id)
                || saved.lastUpdateTicks <= 0 || saved.lastUpdateTicks > DateTime.MaxValue.Ticks
                || remaining <= 0m || remaining > (decimal)saved.activeTrial.durationHours * 3600m
                || string.IsNullOrEmpty(saved.academyJson))
            {
                error = "Invalid active trial.";
                return false;
            }
            AcademySaveData data;
            try
            {
                data = JsonUtility.FromJson<AcademySaveData>(saved.academyJson);
            }
            catch (ArgumentException exception)
            {
                error = "Invalid trial academy: " + exception.Message;
                return false;
            }
            AcademyBalance trialBalance = saved.balanceVersion == 0 ? new AcademyBalance() : saved.activeBalance;
            if (trialBalance == null)
            {
                error = "Missing active trial balance.";
                return false;
            }
            try
            {
                restored = new GameManager(false, trialBalance);
            }
            catch (InvalidOperationException exception)
            {
                error = "Invalid active trial balance: " + exception.Message;
                return false;
            }
            if (data == null || data.essence_tier != saved.activeTrial.effectTier
                || !restored.TryRestoreSaveData(data, out error))
            {
                if (error == null) error = "Invalid trial academy.";
                return false;
            }
            restored.ApplyTrialRealm(saved.activeTrial);
        }
        else if (remaining != 0m)
        {
            error = "Inactive trial has a remaining timer.";
            return false;
        }

        months = saved.months;
        rewards = saved.rewards;
        activeTrial = saved.isActive == 1 ? saved.activeTrial : null;
        activeMonth = saved.activeMonth;
        remainingSeconds = remaining;
        lastUpdate = activeTrial == null ? DateTime.MinValue : new DateTime(saved.lastUpdateTicks, DateTimeKind.Utc);
        academy = restored;
        pendingMessage = null;
        clockWarningIssued = false;
        return true;
    }
}
