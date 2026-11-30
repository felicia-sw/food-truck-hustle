using UnityEngine;

namespace FoodTruckHustle
{
    /// <summary>How far an ingredient is in its life: set by cooking stations, read by order validation.</summary>
    public enum FoodState
    {
        Raw,
        Cut,
        Floured,
        Cooked,
        Burnt,
        Spoiled
    }

    /// <summary>High-level item category used by Supplier UI, Trash Bin, and Order system.</summary>
    public enum ItemCategory
    {
        Ingredient,
        CookedFood,
        PackagedMeal,
        SupplyBox,
        Trash
    }

    /// <summary>One kind of item (ingredient, packaged meal, supply box, trash). Create via Create &gt; Food Truck Hustle &gt; Item.</summary>
    [CreateAssetMenu(menuName = "Food Truck Hustle/Item", fileName = "Item_")]
    public class ItemData : ScriptableObject
    {
        public string itemId;
        public string displayName;
        public ItemCategory category;
        public int buyPrice;
        public int sellPrice;
        public Sprite icon;
        public GameObject prefab;
        public bool needsFridge; // spoils when left out
    }
}
