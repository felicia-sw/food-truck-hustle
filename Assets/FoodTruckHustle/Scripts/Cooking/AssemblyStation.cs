using System.Collections.Generic;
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
        [Header("Box Layout (anchor-local: X = short side, Z = long side)")]
        [SerializeField] float pieceScale = 0.65f;
        [SerializeField] float interiorWidth = 0.108f;   // usable depth along local X (front-to-back)
        [SerializeField] float interiorLength = 0.21f;   // usable width along local Z (left-to-right)
        [SerializeField] float rowGap = 0.006f;

        readonly Dictionary<FoodItem, Vector3> originalScales = new Dictionary<FoodItem, Vector3>();
        MaterialPropertyBlock glazeMpb;
        static readonly int BaseColorProp = Shader.PropertyToID("_BaseColor");
        static readonly int ColorProp = Shader.PropertyToID("_Color");
        static readonly int SmoothnessProp = Shader.PropertyToID("_Smoothness");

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
                    // Pieces in the box are scaled down and hard to see, so name a bad piece here first.
                    foreach (var item in Items)
                    {
                        if (item.State == FoodState.Spoiled) return $"{item.DisplayName} BASI! Ambil lalu buang dulu";
                        if (item.State == FoodState.Burnt) return $"{item.DisplayName} GOSONG! Ambil lalu buang dulu";
                    }
                    foreach (var item in Items)
                        if (item.State != FoodState.Cooked) return $"{item.DisplayName} belum matang, masak dulu";

                    string sauceTag = SelectedSauce != SauceType.None
                        ? $"{SauceUtility.GetDisplayName(SelectedSauce)} (+{CurrencyFormatter.FormatCompact(SauceUtility.GetBonusPrice(SelectedSauce))})"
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
            ApplySauceGlazeToContents();
            GameEvents.RaisePlaySfx("sauce");
            int bonus = SauceUtility.GetBonusPrice(SelectedSauce);
            string bonusTxt = bonus > 0 ? $" (+{CurrencyFormatter.FormatCompact(bonus)} bonus)" : "";
            KitchenFeedback.Say($"Pilihan saus: {SauceUtility.GetDisplayName(SelectedSauce)}{bonusTxt}");
        }

        void ApplySauceGlazeToContents()
        {
            bool hasSauce = SelectedSauce != SauceType.None;
            Color glaze = SauceUtility.GetGlazeColor(SelectedSauce);
            foreach (var item in Items)
            {
                if (item == null) continue;
                ApplyGlazeToItem(item, hasSauce, glaze);
            }
        }

        void ApplyGlazeToItem(FoodItem item, bool hasSauce, Color glaze)
        {
            if (glazeMpb == null) glazeMpb = new MaterialPropertyBlock();
            foreach (var r in item.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null) continue;
                if (!hasSauce)
                {
                    r.SetPropertyBlock(null);
                    continue;
                }
                r.GetPropertyBlock(glazeMpb);
                glazeMpb.SetColor(BaseColorProp, glaze);
                glazeMpb.SetColor(ColorProp, glaze);
                glazeMpb.SetFloat(SmoothnessProp, 0.78f);
                r.SetPropertyBlock(glazeMpb);
            }
        }

        public override bool Accepts(FoodItem item) => base.Accepts(item) && Packed == null && !item.IsWhole;

        protected override void OnPlaced(FoodItem item)
        {
            if (item != null && SelectedSauce != SauceType.None)
                ApplyGlazeToItem(item, true, SauceUtility.GetGlazeColor(SelectedSauce));
        }

        protected override void OnRemoved(FoodItem item)
        {
            if (item != null)
            {
                ApplyGlazeToItem(item, false, Color.white);
                if (originalScales.TryGetValue(item, out var s))
                {
                    item.transform.localScale = s;
                    originalScales.Remove(item);
                }
            }
            if (Items.Count == 0)
                SelectedSauce = SauceType.None;
        }

        static int Rank(FoodItem f)
        {
            string id = f != null && f.Data != null ? f.Data.itemId : "";
            return id == "drumstick" ? 0 : id == "wing" ? 1 : 2;
        }

        static Bounds LocalBounds(FoodItem item, Transform root)
        {
            var rends = item.GetComponentsInChildren<Renderer>();
            bool first = true;
            var b = new Bounds();
            foreach (var r in rends)
            {
                var wb = r.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var c = wb.center + Vector3.Scale(wb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var lp = root.InverseTransformPoint(c);
                    if (first) { b = new Bounds(lp, Vector3.zero); first = false; }
                    else b.Encapsulate(lp);
                }
            }
            return b;
        }

        /// <summary>
        /// Packs pieces flat inside the box horizontally first (along local Z, left-to-right) then into rows
        /// (along local X, front-to-back) so players can clearly inspect every piece before closing the lid.
        /// </summary>
        protected override void Layout()
        {
            var root = Anchor;
            var list = new List<FoodItem>(Items);
            list.Sort((a, b) => Rank(a).CompareTo(Rank(b)));

            // 1. Lay every piece flat; align its longest side along local X if it fits interiorWidth, else along Z.
            var sizes = new List<Vector3>(list.Count);
            foreach (var item in list)
            {
                var t = item.transform;
                if (!originalScales.ContainsKey(item)) originalScales[item] = t.localScale;
                t.SetParent(root, false);
                t.localScale = originalScales[item] * pieceScale;
                t.localRotation = Quaternion.identity;
                t.localPosition = Vector3.zero;

                var s = LocalBounds(item, root).size;
                if (s.y > s.x && s.y > s.z) t.localRotation = Quaternion.Euler(0f, 0f, 90f);       // tall -> lay flat along X
                else if (s.z > s.x) t.localRotation = Quaternion.Euler(0f, 90f, 0f);               // long on Z -> turn to X

                s = LocalBounds(item, root).size;
                if (s.x > interiorWidth && s.z <= interiorWidth)
                {
                    t.localRotation = Quaternion.Euler(0f, 90f, 0f) * t.localRotation;             // too long for X -> orient along Z
                    s = LocalBounds(item, root).size;
                }
                sizes.Add(s);
            }

            // 2. First-fit shelf packing: fill horizontally along local Z (left-to-right) first, then rows along local X.
            const float itemGap = 0.006f;
            var rowZ = new List<float>();
            var rowDepthX = new List<float>();
            var rowOf = new int[list.Count];
            var zOf = new float[list.Count];
            for (int i = 0; i < list.Count; i++)
            {
                int row = -1;
                for (int r = 0; r < rowZ.Count; r++)
                    if (rowZ[r] + sizes[i].z <= interiorLength + 0.0001f) { row = r; break; }
                if (row < 0) { rowZ.Add(0f); rowDepthX.Add(0f); row = rowZ.Count - 1; }
                zOf[i] = rowZ[row] + sizes[i].z * 0.5f;
                rowZ[row] += sizes[i].z + itemGap;
                rowDepthX[row] = Mathf.Max(rowDepthX[row], sizes[i].x);
                rowOf[i] = row;
            }

            float totalDepthX = (rowDepthX.Count - 1) * rowGap;
            foreach (var d in rowDepthX) totalDepthX += d;
            var rowCenterX = new float[rowDepthX.Count];
            float x = -totalDepthX * 0.5f;
            for (int r = 0; r < rowDepthX.Count; r++)
            {
                rowCenterX[r] = x + rowDepthX[r] * 0.5f;
                x += rowDepthX[r] + rowGap;
            }

            // 3. Place each piece on the box floor, arranged left-to-right (Z) per row and centered front-to-back (X).
            for (int i = 0; i < list.Count; i++)
            {
                int r = rowOf[i];
                float usedZ = rowZ[r] - itemGap;
                float targetZ = -usedZ * 0.5f + zOf[i];
                var b = LocalBounds(list[i], root);
                var pos = list[i].transform.localPosition;
                pos.x += rowCenterX[r] - b.center.x;
                pos.z += targetZ - b.center.z;
                pos.y += -b.min.y;
                list[i].transform.localPosition = pos;
            }
        }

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
            PackedSauce = SauceType.None;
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
