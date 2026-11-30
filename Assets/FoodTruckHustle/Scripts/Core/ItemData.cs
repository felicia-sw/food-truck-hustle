using UnityEngine;

namespace FoodTruckHustle
{
    /// <summary>How far an ingredient is in its life: set by the cooking stations, read by order validation.</summary>
    public enum FoodState { Raw, Cut, Floured, Cooked, Burnt, Spoiled }

    /// <summary>One kind of item (ingredient, tool, package). Create assets via Create > Food Truck Hustle > Item.</summary>
    [CreateAssetMenu(menuName = "Food Truck Hustle/Item", fileName = "Item_")]
    public class ItemData : ScriptableObject
    {
        public string itemId;
        public string displayName;
        public GameObject prefab;
        public bool needsFridge;   // spoils when left out
    }
}
