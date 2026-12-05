using UnityEngine;

namespace FoodTruckHustle
{
    /// <summary>
    /// One deep-fryer basket (EQP-01). Items sit in the basket (they follow its animation). Interact dips the
    /// basket into the oil (cooking starts) or lifts and shakes it (cooking stops). Items can only be added or
    /// taken while the basket is up.
    /// </summary>
    public class FryerStation : Cooker
    {
        [SerializeField] FryerBasketAnimator basket;
        [SerializeField] ChefHandsAnimator hands;

        float busyUntil;

        public bool IsDown { get; private set; }

        protected override bool Heating => IsDown && Time.time >= busyUntil;   // starts once the basket is in the oil
        public override bool CanTake => !IsDown && Time.time >= busyUntil;

        public override string Prompt =>
            IsDown ? "Angkat keranjang" : Items.Count > 0 ? "Celupkan keranjang ke minyak" : "";

        public override bool CanInteract(GameObject player) => Time.time >= busyUntil && (IsDown || Items.Count > 0);

        public override bool Accepts(FoodItem item) => base.Accepts(item) && CanTake;

        public override void Interact(GameObject player)
        {
            if (!CanInteract(player)) return;
            float t;
            if (!IsDown)
            {
                t = basket != null ? basket.Dip() : 0f;
                if (hands != null) hands.Place();
                IsDown = true;
                KitchenFeedback.Say("Ayam masuk minyak panas");
            }
            else
            {
                t = basket != null ? basket.LiftShake() : 0f;
                if (hands != null) hands.BasketLiftShake();
                IsDown = false;
            }
            busyUntil = Time.time + t;
        }

        /// <summary>Lifts the basket if still submerged and clears burnt smoke between days or retries.</summary>
        public void ResetStation()
        {
            if (IsDown)
            {
                if (basket != null) basket.LiftShake();
                IsDown = false;
            }
            busyUntil = 0f;
            StopSmokeIfClean();
        }
    }
}
