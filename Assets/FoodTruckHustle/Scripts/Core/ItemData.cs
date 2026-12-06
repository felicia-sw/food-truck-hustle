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

    /// <summary>Optional Korean Fried Chicken glaze sauce added at AssemblyStation before sealing the box.</summary>
    public enum SauceType
    {
        None,
        Yangnyeom,
        SoyGarlic,
        HoneyButter
    }

    public static class SauceUtility
    {
        public static string GetDisplayName(SauceType sauce) => sauce switch
        {
            SauceType.Yangnyeom   => "Saus Yangnyeom",
            SauceType.SoyGarlic   => "Saus Soy Garlic",
            SauceType.HoneyButter => "Saus Honey Butter",
            _                     => "Original"
        };

        public static int GetBonusPrice(SauceType sauce) => sauce switch
        {
            SauceType.Yangnyeom   => 5000,
            SauceType.SoyGarlic   => 5000,
            SauceType.HoneyButter => 8000,
            _                     => 0
        };

        public static SauceType Next(SauceType current) => current switch
        {
            SauceType.None        => SauceType.Yangnyeom,
            SauceType.Yangnyeom   => SauceType.SoyGarlic,
            SauceType.SoyGarlic   => SauceType.HoneyButter,
            _                     => SauceType.None
        };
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
