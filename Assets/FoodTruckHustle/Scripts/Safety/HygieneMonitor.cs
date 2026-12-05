using UnityEngine;

namespace FoodTruckHustle
{
    /// <summary>
    /// Every `interval` seconds, charges a hygiene penalty for each piece of clutter above `maxClutter`
    /// (empty boxes piling up in the truck).
    /// </summary>
    public class HygieneMonitor : MonoBehaviour
    {
        [SerializeField] int maxClutter = 1;
        [SerializeField] float interval = 10f;
        [SerializeField] float penaltyPerItem = 2f;

        float timer;

        public int ClutterCount
        {
            get
            {
                int n = 0;
                foreach (var c in ClutterItem.All) if (c.IsClutter) n++;
                return n;
            }
        }

        void Update()
        {
            if (GameManager.Instance != null
                && GameManager.Instance.CurrentState != GameState.Prep
                && GameManager.Instance.CurrentState != GameState.Open)
                return;

            timer += Time.deltaTime;
            if (timer < interval) return;
            timer = 0f;
            int count = ClutterCount;
            int extra = count - maxClutter;
            if (extra <= 0) return;
            GameEvents.RaiseHygieneChanged(-extra * penaltyPerItem);
            KitchenFeedback.Say($"{count} kardus kosong menumpuk, buang ke tempat sampah");
        }
    }
}
