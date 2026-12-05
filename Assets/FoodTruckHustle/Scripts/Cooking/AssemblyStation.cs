using UnityEngine;

namespace FoodTruckHustle
{
    /// <summary>
    /// Takeout box (KFC-08). Cooked pieces are placed inside; Interact checks them against the menu and closes
    /// the lid (OpenCloseAnimator: Close = shut). Dirty hands, burnt or spoiled food block packaging.
    /// Person 3 hands the meal to the customer with TakePackedMeal(), which empties the box and reopens it.
    /// </summary>
    public class AssemblyStation : ItemHolder, IInteractable
    {
        [SerializeField] OpenCloseAnimator takeoutLid;
        [SerializeField] MenuRecipe[] menu;
        [SerializeField] ChefHandsAnimator hands;
        [SerializeField] float dirtyHandsPenalty = 5f;

        public MenuRecipe Packed { get; private set; }
        public SauceType SelectedSauce { get; private set; } = SauceType.None;
        public SauceType PackedSauce { get; private set; } = SauceType.None;
        public MenuRecipe[] Menu => menu;

        public override bool CanTake => Packed == null;

        public string Prompt
        {
            get
            {
                if (Packed != null)
                {
                    string sauceTag = PackedSauce != SauceType.None ? $" + {SauceUtility.GetDisplayName(PackedSauce)}" : "";
                    return $"{Packed.displayName}{sauceTag} siap disajikan";
                }
                if (Items.Count > 0)
                {
                    string sauceTag = SelectedSauce != SauceType.None
                        ? $"{SauceUtility.GetDisplayName(SelectedSauce)} (+${SauceUtility.GetBonusPrice(SelectedSauce)})"
                        : "Original";
                    return $"Tutup kemasan ({sauceTag})";
                }
                return "";
            }
        }

        public bool CanInteract(GameObject player) => Packed == null && Items.Count > 0;

        public void CycleSauce()
        {
            if (Packed != null || Items.Count == 0) return;
            SelectedSauce = SauceUtility.Next(SelectedSauce);
            GameEvents.RaisePlaySfx("sauce");
            int bonus = SauceUtility.GetBonusPrice(SelectedSauce);
            string bonusTxt = bonus > 0 ? $" (+${bonus} bonus)" : "";
            KitchenFeedback.Say($"Pilihan saus: {SauceUtility.GetDisplayName(SelectedSauce)}{bonusTxt}");
        }

        public override bool Accepts(FoodItem item) => base.Accepts(item) && Packed == null && !item.IsWhole;

        public void Interact(GameObject player)
        {
            if (!CanInteract(player)) return;
            if (HandHygiene.Dirty)
            {
                GameEvents.RaiseHygieneChanged(-dirtyHandsPenalty);
                KitchenFeedback.Say("Tangan kotor setelah pegang ayam mentah! Cuci tangan dulu di wastafel");
                return;
            }
            foreach (var item in Items)
            {
                if (item.State == FoodState.Burnt || item.State == FoodState.Spoiled)
                {
                    KitchenFeedback.Say($"{item.DisplayName} {(item.State == FoodState.Burnt ? "gosong" : "basi")}, buang dulu");
                    return;
                }
                if (item.State != FoodState.Cooked)
                {
                    KitchenFeedback.Say($"{item.DisplayName} belum matang");
                    return;
                }
            }
            MenuRecipe recipe = null;
            if (menu != null)
                foreach (var r in menu)
                    if (r != null && r.Matches(Items)) { recipe = r; break; }
            if (recipe == null)
            {
                KitchenFeedback.Say("Isi kemasan tidak cocok dengan menu mana pun");
                return;
            }

            Packed = recipe;
            PackedSauce = SelectedSauce;
            if (takeoutLid != null) takeoutLid.Close();
            if (hands != null) hands.Place();
            GameEvents.RaiseFoodPrepared(recipe.packagedItem, FoodState.Cooked);
            string sauceSuffix = PackedSauce != SauceType.None ? $" + {SauceUtility.GetDisplayName(PackedSauce)}" : "";
            KitchenFeedback.Say($"{recipe.displayName}{sauceSuffix} dikemas");
        }

        /// <summary>Hands over the packed meal: empties the box and opens it for the next order.</summary>
        public MenuRecipe TakePackedMeal()
        {
            if (Packed == null) return null;
            var meal = Packed;
            Packed = null;
            SelectedSauce = SauceType.None;
            DestroyAll();
            if (takeoutLid != null) takeoutLid.Open();
            return meal;
        }

        public MenuRecipe TakePackedMeal(out SauceType sauce)
        {
            sauce = PackedSauce;
            PackedSauce = SauceType.None;
            return TakePackedMeal();
        }
    }
}
