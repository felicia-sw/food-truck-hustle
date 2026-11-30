using System;

namespace FoodTruckHustle
{
    /// <summary>Static event hub so the three systems do not reference each other directly.</summary>
    public static class GameEvents
    {
        /// <summary>Hygiene score change, negative = penalty (burnt food, spoiled item, box clutter).</summary>
        public static event Action<float> HygieneChanged;

        /// <summary>Time of day, 0 = morning, 1 = end of the day.</summary>
        public static event Action<float> TimeOfDayChanged;

        /// <summary>A station finished an item: Person 3 matches this against the current order.</summary>
        public static event Action<ItemData, FoodState> FoodPrepared;

        public static void RaiseHygieneChanged(float delta) => HygieneChanged?.Invoke(delta);
        public static void RaiseTimeOfDayChanged(float t) => TimeOfDayChanged?.Invoke(t);
        public static void RaiseFoodPrepared(ItemData item, FoodState state) => FoodPrepared?.Invoke(item, state);
    }
}
