using UnityEngine;

[AddComponentMenu("Spirit Academy/Game Manager")]
[DisallowMultipleComponent]
public class GameManagerBehaviour : MonoBehaviour
{
    private const float SaveIntervalSeconds = 15f;
    private float saveCountdown = SaveIntervalSeconds;

    [Header("Spirit Academy Sprites (Optional)")]
    [Tooltip("Sprite shown for spirits. Leave empty to use the built-in placeholder.")]
    public Sprite spirit_sprite;

    [Tooltip("Essence sprites ordered by tier: element 0 is tier 1, element 16 is tier 17. Missing entries use a placeholder.")]
    public Sprite[] essence_tier_sprites;

    [Tooltip("Sprite shown for Spirit Halls. Leave empty to use the built-in placeholder.")]
    public Sprite spirit_hall_sprite;

    [Tooltip("Sprite shown for spirit couriers. Leave empty to use the built-in placeholder.")]
    public Sprite courier_sprite;

    [Header("Accounts and Cloud Saves (Optional)")]
    [Tooltip("Create a PlayFabAccountConfig asset and assign your public PlayFab/Google identifiers here.")]
    public PlayFabAccountConfig playfab_account_config;

    // The model owns game rules; this behaviour connects it to Unity's frame and UI lifecycle.
    public GameManager game_manager { get; private set; }
    public GameUIController ui_controller { get; private set; }
    public PlayFabAccountService account_service { get; private set; }

    /// <summary>Creates a fresh academy model and builds the runtime UI.</summary>
    private void Awake()
    {
        game_manager = new GameManager();
        decimal offlineSeconds;
        decimal offlineEarnings;
        string loadError;
        bool loaded = AcademySaveSystem.TryLoad(
            game_manager,
            out offlineSeconds,
            out offlineEarnings,
            out loadError);

        ui_controller = GetComponent<GameUIController>();
        if (ui_controller == null)
        {
            ui_controller = gameObject.AddComponent<GameUIController>();
        }

        account_service = GetComponent<PlayFabAccountService>();
        if (account_service == null)
        {
            account_service = gameObject.AddComponent<PlayFabAccountService>();
        }

        account_service.Initialize(playfab_account_config);
        ui_controller.Initialize(
            this,
            spirit_sprite,
            essence_tier_sprites,
            spirit_hall_sprite,
            courier_sprite);

        if (!string.IsNullOrEmpty(loadError))
        {
            ui_controller.ShowStatusMessage("Save could not be loaded. A new academy was started.");
        }
        else if (loaded && offlineSeconds > 0m)
        {
            ui_controller.ShowStatusMessage(
                "Welcome back. Your academy earned " + offlineEarnings.ToString("0.##")
                    + " while you were away.");
        }
    }

    /// <summary>Advances simulation time and awards passive essence income.</summary>
    private void Update()
    {
        decimal elapsedSeconds = (decimal)Time.deltaTime;
        game_manager.AdvanceTime(elapsedSeconds);
        game_manager.ProcessEssenceSales(game_manager.spirit_count, elapsedSeconds / 60m);
        saveCountdown -= Time.unscaledDeltaTime;
        if (saveCountdown <= 0f)
        {
            AcademySaveSystem.Save(game_manager);
            saveCountdown = SaveIntervalSeconds;
        }
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused && game_manager != null)
        {
            AcademySaveSystem.Save(game_manager);
        }
    }

    private void OnApplicationQuit()
    {
        if (game_manager != null)
        {
            AcademySaveSystem.Save(game_manager);
        }
    }
}
