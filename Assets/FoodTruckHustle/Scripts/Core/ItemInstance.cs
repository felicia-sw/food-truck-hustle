using UnityEngine;

namespace FoodTruckHustle
{
    /// <summary>
    /// Runtime component attached to world item GameObjects (packaged meals, supply boxes, trash, carried items).
    /// Lives in its own file so Unity allows attaching it directly to prefabs in the Inspector.
    /// </summary>
    public class ItemInstance : MonoBehaviour
    {
        public ItemData data;
        public FoodState foodState = FoodState.Raw;
        public string menuRecipeId;
        public bool isPackaged;
        public SauceType sauce = SauceType.None;

        public bool isSpoiled => foodState == FoodState.Spoiled;
        public bool isBurnt => foodState == FoodState.Burnt;
        public bool isCooked => foodState == FoodState.Cooked;
    }
}
