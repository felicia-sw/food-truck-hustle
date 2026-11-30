using UnityEngine;

namespace FoodTruckHustle
{
    public enum InteractionMode
    {
        Tap,
        Hold
    }

    /// <summary>
    /// Anything the player can aim at and interact with (cooking station, item, fridge, sink, shutter, serving window, trash bin).
    /// Person 2 stations only need to implement Prompt, CanInteract, and Interact; Mode/HoldDuration/GetPrompt have defaults.
    /// </summary>
    public interface IInteractable
    {
        /// <summary>Crosshair prompt, e.g. "Hold E to chop". Empty hides the prompt.</summary>
        string Prompt { get; }

        /// <summary>Tap (instant) or Hold (requires holding interact for HoldDuration seconds).</summary>
        InteractionMode Mode => InteractionMode.Tap;

        /// <summary>Seconds to hold when Mode == InteractionMode.Hold (0 when Tap).</summary>
        float HoldDuration => 0f;

        /// <summary>Context-aware crosshair prompt. Defaults to Prompt.</summary>
        string GetPrompt(GameObject player) => Prompt;

        bool CanInteract(GameObject player);

        void Interact(GameObject player);
    }

    /// <summary>
    /// Player hand / carry contract implemented by Person 1 on PF_PlayerFPS.
    /// Stations or ServingWindow can retrieve it via player.GetComponent&lt;IPlayerHand&gt;().
    /// </summary>
    public interface IPlayerHand
    {
        ItemInstance HeldItem { get; }
        bool HasItem { get; }
        GameObject HeldObject => HeldItem != null ? HeldItem.gameObject : null;

        bool TryGiveItem(ItemInstance item);
        ItemInstance TakeItem();
        void ClearItem();
    }
}
