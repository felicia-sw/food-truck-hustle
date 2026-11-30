using UnityEngine;

namespace FoodTruckHustle
{
    /// <summary>
    /// Fresh ingredients (ItemData.needsFridge) go bad after `secondsOutside` in total outside the fridge.
    /// Time in a fridge or in a hot cooker does not count. Spoiling costs hygiene and the item must be binned.
    /// </summary>
    [RequireComponent(typeof(FoodItem))]
    public class Spoilage : MonoBehaviour
    {
        [SerializeField] float secondsOutside = 90f;
        [SerializeField] float penalty = 10f;

        FoodItem item;
        float outside;

        /// <summary>1 = fresh, 0 = spoiled.</summary>
        public float Freshness01 => Mathf.Clamp01(1f - outside / secondsOutside);

        void Awake() => item = GetComponent<FoodItem>();

        void Update()
        {
            if (item.Data == null || !item.Data.needsFridge) return;
            var s = item.State;
            if (s == FoodState.Cooked || s == FoodState.Burnt || s == FoodState.Spoiled) return;
            if (item.Holder is FridgeStorage || item.Holder is Cooker) return;

            outside += Time.deltaTime;
            if (outside < secondsOutside) return;
            item.SetState(FoodState.Spoiled);
            GameEvents.RaiseHygieneChanged(-penalty);
            KitchenFeedback.Say($"{item.DisplayName} basi, terlalu lama di luar kulkas. Buang!");
        }
    }
}
