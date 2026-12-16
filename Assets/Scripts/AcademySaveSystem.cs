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

        bool restored = TryRestoreSerializedSave(
            game,
            PlayerPrefs.GetString(SaveKey),
            out offlineSeconds,
            out offlineEarnings,
            out error);
        if (!restored)
        {
            Debug.LogError("Could not load the academy save: " + error);
        }

        return restored;
    }

    public static void Save(GameManager game)
    {
        if (game == null)
        {
            throw new ArgumentNullException("game");
        }

        PlayerPrefs.SetString(SaveKey, GetSerializedSave(game));
        PlayerPrefs.Save();
    }

    public static string GetSerializedSave(GameManager game)
    {
        if (game == null)
        {
            throw new ArgumentNullException("game");
        }

        return JsonUtility.ToJson(game.CaptureSaveData());
    }

    public static bool TryRestoreSerializedSave(
        GameManager game,
        string serializedSave,
        out decimal offlineSeconds,
        out decimal offlineEarnings,
        out string error)
    {
        offlineSeconds = 0m;
        offlineEarnings = 0m;
        error = null;
        if (game == null)
        {
            throw new ArgumentNullException("game");
        }

        AcademySaveData data;
        try
        {
            data = JsonUtility.FromJson<AcademySaveData>(serializedSave);
        }
        catch (ArgumentException exception)
        {
            error = "Could not read the academy save: " + exception.Message;
            return false;
        }

        GameManager validator = new GameManager(game.balance);
        if (!validator.TryRestoreSaveData(data, out error))
        {
            return false;
        }

        DateTime savedAt;
        try
        {
            savedAt = new DateTime(data.saved_at_utc_ticks, DateTimeKind.Utc);
        }
        catch (ArgumentOutOfRangeException)
        {
            error = "Save data contains an invalid timestamp.";
            return false;
        }

        if (!game.TryRestoreSaveData(data, out error))
        {
            return false;
        }

        TimeSpan elapsed = DateTime.UtcNow - savedAt;
        if (elapsed.TotalSeconds > 0d)
        {
            offlineSeconds = Math.Min((decimal)elapsed.TotalSeconds, game.balance.saving.maximumOfflineSeconds);
            offlineEarnings = game.SimulateOfflineProgress(offlineSeconds);
        }

        if (game.trials != null)
        {
            game.trials.Advance(DateTime.UtcNow);
        }

        return true;
    }
}
