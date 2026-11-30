using UnityEngine;

namespace FoodTruckHustle
{
    /// <summary>Anything the player can aim at and press the interact key on (station, item, door).</summary>
    public interface IInteractable
    {
        /// <summary>Crosshair prompt, e.g. "Hold E to chop". Empty hides the prompt.</summary>
        string Prompt { get; }

        bool CanInteract(GameObject player);

        void Interact(GameObject player);
    }
}
