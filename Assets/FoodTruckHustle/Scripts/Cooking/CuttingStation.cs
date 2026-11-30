using System.Collections;
using UnityEngine;

namespace FoodTruckHustle
{
    /// <summary>
    /// Cutting board (PRP-09). Each Interact is one knife chop (Hands_Knife_Chop); after `chopsNeeded` chops the
    /// whole ingredient is replaced by its cut pieces. Presses during a chop are ignored, so calling Interact
    /// every frame while the key is held works as "hold to chop". Touching raw chicken makes the hands dirty.
    /// </summary>
    public class CuttingStation : ItemHolder, IInteractable
    {
        [SerializeField] ChefHandsAnimator hands;
        [SerializeField] int chopsNeeded = 3;
        [SerializeField] float minChopSeconds = 0.5f;   // used when no hands are assigned

        int chops;
        bool busy;

        FoodItem Target
        {
            get
            {
                foreach (var item in Items)
                    if (item.IsWhole && item.State != FoodState.Spoiled) return item;
                return null;
            }
        }

        public float Progress01 => Target == null ? 0f : (float)chops / chopsNeeded;

        public string Prompt => Target == null ? "" : $"Potong {Target.DisplayName} ({chops}/{chopsNeeded})";

        public bool CanInteract(GameObject player) => !busy && Target != null;

        public override bool Accepts(FoodItem item) =>
            base.Accepts(item) && (item.State == FoodState.Raw || item.State == FoodState.Cut);

        public void Interact(GameObject player)
        {
            if (!CanInteract(player)) return;
            var target = Target;
            if (target.State == FoodState.Raw) HandHygiene.MarkDirty();
            float t = hands != null ? hands.KnifeChop() : 0f;
            StartCoroutine(Chop(target, Mathf.Max(t, minChopSeconds)));
        }

        IEnumerator Chop(FoodItem target, float seconds)
        {
            busy = true;
            yield return new WaitForSeconds(seconds);
            busy = false;
            if (target == null || target.Holder != this) { chops = 0; yield break; }
            chops++;
            if (chops >= chopsNeeded) Cut(target);
        }

        void Cut(FoodItem whole)
        {
            chops = 0;
            var pieces = whole.CutResults;
            string wholeName = whole.DisplayName;
            Remove(whole);
            Destroy(whole.gameObject);
            int placed = 0;
            foreach (var prefab in pieces)
            {
                if (prefab == null) continue;
                var piece = Instantiate(prefab, transform.position, Quaternion.identity);
                piece.SetState(FoodState.Cut);
                if (TryPlace(piece)) placed++;
                else Destroy(piece.gameObject);   // board full: never leave loose pieces in the air
            }
            KitchenFeedback.Say($"{wholeName} dipotong jadi {placed} bagian");
        }

        protected override void OnRemoved(FoodItem item)
        {
            if (Target == null) chops = 0;   // the ingredient being cut was taken away
        }

        void OnDisable() => busy = false;
    }
}
