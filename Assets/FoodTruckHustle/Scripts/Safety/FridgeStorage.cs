using UnityEngine;

namespace FoodTruckHustle
{
    /// <summary>
    /// Fridge (EQP-05). Items inside do not spoil. Interact opens or closes the door; items can only go in or
    /// out while it is open. Person 1's unpacking puts ingredients here with TryPlace.
    /// </summary>
    public class FridgeStorage : ItemHolder, IInteractable
    {
        [SerializeField] OpenCloseAnimator door;

        public bool IsOpen => door == null || door.IsOpen;
        public OpenCloseAnimator Door => door;

        public override bool CanTake => IsOpen;
        public override bool Accepts(FoodItem item) => base.Accepts(item) && IsOpen;

        public string Prompt => door == null ? "" : door.IsOpen ? "Tutup kulkas" : "Buka kulkas";

        public bool CanInteract(GameObject player) => door != null;

        public void Interact(GameObject player)
        {
            if (CanInteract(player)) door.Toggle();
        }
    }
}
