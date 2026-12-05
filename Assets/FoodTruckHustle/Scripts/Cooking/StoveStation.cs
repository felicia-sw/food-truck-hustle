using UnityEngine;

namespace FoodTruckHustle
{
    /// <summary>
    /// Gas stove burner (EQP-03) with a pan (KFC-07) on it. Interact turns the knob (OpenCloseAnimator: Open = on).
    /// While on, items in the pan cook and the burner glow light flickers softly.
    /// The flame particles are driven by the knob's own OpenCloseAnimator effect slot.
    /// </summary>
    public class StoveStation : Cooker
    {
        [SerializeField] OpenCloseAnimator knob;
        [SerializeField] Light glow;
        [SerializeField] float glowFlicker = 0.15f;

        float glowBase;

        protected override bool Heating => knob != null && knob.IsOpen;

        public override string Prompt => knob == null ? "" : knob.IsOpen ? "Matikan kompor" : "Nyalakan kompor";

        public override bool CanInteract(GameObject player) => knob != null;

        void Awake()
        {
            if (glow != null) glowBase = glow.intensity;
        }

        public override void Interact(GameObject player)
        {
            if (!CanInteract(player)) return;
            knob.Toggle();
            KitchenFeedback.Say(knob.IsOpen ? "Kompor menyala" : "Kompor mati");
        }

        protected override void Update()
        {
            base.Update();
            if (glow == null) return;
            glow.enabled = Heating;   // follows the knob even when other code turns it
            if (glow.enabled)
                glow.intensity = glowBase * (1f - glowFlicker + glowFlicker * Mathf.PerlinNoise(Time.time * 8f, 0f));
        }

        /// <summary>Turns off the burner and clears burnt smoke between days or retries.</summary>
        public void ResetStation()
        {
            if (knob != null && knob.IsOpen) knob.Close();
            if (glow != null) glow.enabled = false;
            StopSmokeIfClean();
        }
    }
}
