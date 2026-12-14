using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Bridges pointer press-and-hold input on a UI button to the academy's spirit summoning system.
/// </summary>
[AddComponentMenu("Spirit Academy/Spirit Summon Button")]
public class SpiritSummonButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    [Header("References")]
    [Tooltip("The academy manager that receives the hold input. The generated UI assigns this automatically.")]
    [SerializeField] private GameManagerBehaviour game_manager = null;
    private bool is_pressed;

    /// <summary>Connects this button to the active academy manager.</summary>
    public void Initialize(GameManagerBehaviour manager)
    {
        game_manager = manager;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (game_manager == null || game_manager.game_manager == null)
        {
            throw new InvalidOperationException("A GameManagerBehaviour must be assigned before summoning.");
        }

        if (is_pressed)
        {
            return;
        }

        is_pressed = true;
        game_manager.game_manager.PressSpiritSummonButton();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        ReleaseButton();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        // Leaving the button counts as releasing it, preventing a stuck hold state.
        ReleaseButton();
    }

    private void OnDisable()
    {
        ReleaseButton();
    }

    private void ReleaseButton()
    {
        if (is_pressed)
        {
            is_pressed = false;
            if (game_manager != null && game_manager.game_manager != null)
            {
                game_manager.game_manager.ReleaseSpiritSummonButton();
            }
        }
    }
}
