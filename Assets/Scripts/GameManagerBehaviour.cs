using UnityEngine;

[AddComponentMenu("Spirit Academy/Game Manager")]
[DisallowMultipleComponent]
public class GameManagerBehaviour : MonoBehaviour
{
    [Header("Spirit Academy Sprites (Optional)")]
    [Tooltip("Sprite shown for spirits. Leave empty to use the built-in placeholder.")]
    public Sprite spirit_sprite;

    [Tooltip("Essence sprites ordered by tier: element 0 is tier 1, element 16 is tier 17. Missing entries use a placeholder.")]
    public Sprite[] essence_tier_sprites;

    [Tooltip("Sprite shown for Spirit Halls. Leave empty to use the built-in placeholder.")]
    public Sprite spirit_hall_sprite;

    [Tooltip("Sprite shown for spirit couriers. Leave empty to use the built-in placeholder.")]
    public Sprite courier_sprite;

    // The model owns game rules; this behaviour connects it to Unity's frame and UI lifecycle.
    public GameManager game_manager { get; private set; }
    public GameUIController ui_controller { get; private set; }

    /// <summary>Creates a fresh academy model and builds the runtime UI.</summary>
    private void Awake()
    {
        game_manager = new GameManager();

        ui_controller = GetComponent<GameUIController>();
        if (ui_controller == null)
        {
            ui_controller = gameObject.AddComponent<GameUIController>();
        }

        ui_controller.Initialize(
            this,
            spirit_sprite,
            essence_tier_sprites,
            spirit_hall_sprite,
            courier_sprite);
    }

    /// <summary>Advances simulation time and awards passive essence income.</summary>
    private void Update()
    {
        decimal elapsedSeconds = (decimal)Time.deltaTime;
        game_manager.AdvanceTime(elapsedSeconds);
        game_manager.ProcessEssenceSales(game_manager.spirit_count, elapsedSeconds / 60m);
    }
}
