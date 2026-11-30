using System;
using System.Collections.Generic;
using UnityEngine;

namespace FoodTruckHustle
{
    /// <summary>One menu box: which cooked items go in it, and the packaged item it becomes.</summary>
    [CreateAssetMenu(menuName = "Food Truck Hustle/Menu Recipe", fileName = "Recipe_")]
    public class MenuRecipe : ScriptableObject
    {
        [Serializable]
        public struct Ingredient
        {
            public ItemData item;
            public int count;
        }

        public string displayName;
        public ItemData packagedItem;   // what GameEvents.FoodPrepared reports, and what orders ask for
        public Ingredient[] ingredients;

        /// <summary>True when `items` are all Cooked and match the ingredient list exactly.</summary>
        public bool Matches(IReadOnlyList<FoodItem> items)
        {
            var counts = new Dictionary<ItemData, int>();
            foreach (var food in items)
            {
                if (food.State != FoodState.Cooked || food.Data == null) return false;
                counts.TryGetValue(food.Data, out int n);
                counts[food.Data] = n + 1;
            }
            int expected = 0;
            foreach (var ing in ingredients)
            {
                if (ing.item == null || ing.count <= 0) continue;
                if (!counts.TryGetValue(ing.item, out int have) || have != ing.count) return false;
                expected += ing.count;
            }
            return expected > 0 && expected == items.Count;
        }
    }
}
