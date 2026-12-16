using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

[Serializable]
public class TrialDefinition
{
    [Tooltip("Stable unique ID. Do not change it after players have started this trial.")]
    public string id;
    public string displayName;
    [Tooltip("Difficulty number used in the Awakening Sigil reward formula.")]
    public int realmNumber;
    [Tooltip("Existing realm effect to apply in this trial.")]
    [Range(1, 17)] public int effectTier = 1;
    [Tooltip("Positive base sale value, using a period as the decimal separator.")]
    public string essenceBaseValue;
    [Range(24f, 168f)] public float durationHours;
    public long firstGoal;
    public long secondGoal;
    public long thirdGoal;

    public bool TryValidate(out string error)
    {
        decimal value;
        if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(displayName)
            || realmNumber < 1 || effectTier < 1 || effectTier > Essence.MaximumTier
            || !decimal.TryParse(essenceBaseValue, NumberStyles.Number, CultureInfo.InvariantCulture, out value)
            || value <= 0m || float.IsNaN(durationHours) || float.IsInfinity(durationHours)
            || durationHours < 24f || durationHours > 168f
            || firstGoal <= 0 || secondGoal <= firstGoal || thirdGoal <= secondGoal)
        {
            error = "Trial definitions need a unique ID, positive realm and essence value, 24–168 hours, and three increasing goals.";
            return false;
        }

        error = null;
        return true;
    }

    public decimal BaseValue
    {
        get { return decimal.Parse(essenceBaseValue, NumberStyles.Number, CultureInfo.InvariantCulture); }
    }

    public long SigilReward
    {
        get
        {
            decimal reward = decimal.Floor(realmNumber * ((decimal)durationHours * 60m / 20m - realmNumber));
            return reward <= 1m ? 1L : reward >= long.MaxValue ? long.MaxValue : (long)reward;
        }
    }

    public TrialDefinition Copy()
    {
        return (TrialDefinition)MemberwiseClone();
    }

    public static List<TrialDefinition> CreateDefaults()
    {
        List<TrialDefinition> definitions = new List<TrialDefinition>();
        decimal baseValue = Essence.BaseValue;
        for (int i = 0; i < 20; i++)
        {
            float hours = 168f - 144f * i / 19f;
            long third = (long)Math.Round(hours * 60d * 250d);
            definitions.Add(new TrialDefinition
            {
                id = "realm-" + (i + 1),
                displayName = i < 17 ? "Spirit Essence Tier " + (i + 1) : "Custom Trial Realm " + (i + 1),
                realmNumber = i + 1,
                effectTier = Math.Min(i + 1, Essence.MaximumTier),
                essenceBaseValue = baseValue.ToString(CultureInfo.InvariantCulture),
                durationHours = hours,
                firstGoal = third / 4,
                secondGoal = third / 2,
                thirdGoal = third
            });
            baseValue *= Essence.ValueMultiplierPerTier;
        }

        return definitions;
    }
}

[CreateAssetMenu(fileName = "TrialCatalog", menuName = "Spirit Academy/Trial Catalog")]
public class TrialCatalog : ScriptableObject
{
    public List<TrialDefinition> trials = TrialDefinition.CreateDefaults();
}
