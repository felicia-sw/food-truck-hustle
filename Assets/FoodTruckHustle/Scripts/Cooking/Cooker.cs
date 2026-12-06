using UnityEngine;

namespace FoodTruckHustle
{
    /// <summary>
    /// Shared heat logic for the deep fryer and the stove pan: while Heating, every held item gains heat and
    /// goes Raw/Cut -> half cooked -> Cooked -> Burnt. Burning costs hygiene and starts the smoke effect.
    /// </summary>
    public abstract class Cooker : ItemHolder, IInteractable
    {
        [SerializeField] float burntPenalty = 5f;
        [SerializeField] ParticleSystem burntSmoke;

        protected abstract bool Heating { get; }
        public bool IsHeating => Heating;

        protected virtual void Start()
        {
            if (GetComponent<CookerProgressUI>() == null)
                gameObject.AddComponent<CookerProgressUI>();
        }

        public abstract string Prompt { get; }
        public abstract bool CanInteract(GameObject player);
        public abstract void Interact(GameObject player);

        public override bool Accepts(FoodItem item) =>
            base.Accepts(item) && !item.IsWhole
            && item.State != FoodState.Burnt && item.State != FoodState.Spoiled;

        protected virtual void Update()
        {
            if (GameManager.Instance != null
                && GameManager.Instance.CurrentState != GameState.Prep
                && GameManager.Instance.CurrentState != GameState.Open)
                return;

            if (!Heating) return;
            for (int i = Items.Count - 1; i >= 0; i--)
            {
                var item = Items[i];
                var before = item.State;
                item.AddHeat(Time.deltaTime);
                if (item.State == before) continue;
                if (item.State == FoodState.Cooked) KitchenFeedback.Say($"{item.DisplayName} matang, angkat sekarang");
                else if (item.State == FoodState.Burnt) OnBurnt(item);
            }
        }

        void OnBurnt(FoodItem item)
        {
            KitchenFeedback.Say($"{item.DisplayName} gosong! Buang ke tempat sampah");
            GameEvents.RaiseHygieneChanged(-burntPenalty);
            if (burntSmoke != null && !burntSmoke.isPlaying) burntSmoke.Play();
        }

        protected override void OnRemoved(FoodItem item) => StopSmokeIfClean();

        protected void StopSmokeIfClean()
        {
            if (burntSmoke == null) return;
            foreach (var i in Items) if (i.State == FoodState.Burnt) return;
            burntSmoke.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }
}
