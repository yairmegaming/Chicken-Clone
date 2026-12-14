using System;
using UnityEngine;

public static class AcademySaveSystem
{
    private const string SaveKey = "SpiritAcademy.Save.v1";
    public const decimal MaximumOfflineSeconds = 86400m;

    public static bool TryLoad(
        GameManager game,
        out decimal offlineSeconds,
        out decimal offlineEarnings,
        out string error)
    {
        offlineSeconds = 0m;
        offlineEarnings = 0m;
        error = null;
        if (!PlayerPrefs.HasKey(SaveKey))
        {
            return false;
        }

        AcademySaveData data;
        try
        {
            data = JsonUtility.FromJson<AcademySaveData>(PlayerPrefs.GetString(SaveKey));
        }
        catch (ArgumentException exception)
        {
            error = "Could not read the academy save: " + exception.Message;
            Debug.LogError(error);
            return false;
        }

        if (!game.TryRestoreSaveData(data, out error))
        {
            Debug.LogError("Could not load the academy save: " + error);
            return false;
        }

        DateTime savedAt = new DateTime(data.saved_at_utc_ticks, DateTimeKind.Utc);
        TimeSpan elapsed = DateTime.UtcNow - savedAt;
        if (elapsed.TotalSeconds > 0d)
        {
            offlineSeconds = Math.Min((decimal)elapsed.TotalSeconds, MaximumOfflineSeconds);
            offlineEarnings = game.SimulateOfflineProgress(offlineSeconds);
        }

        return true;
    }

    public static void Save(GameManager game)
    {
        if (game == null)
        {
            throw new ArgumentNullException("game");
        }

        PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(game.CaptureSaveData()));
        PlayerPrefs.Save();
    }
}
