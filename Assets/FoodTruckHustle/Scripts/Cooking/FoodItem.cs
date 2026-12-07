using System;
using UnityEngine;

namespace FoodTruckHustle
{
    /// <summary>
    /// One ingredient in the world: its kind (ItemData), its FoodState and how long it has been heated.
    /// Swaps the meat material to match the state (raw, half cooked, golden, burnt, spoiled).
    /// Other material slots, such as the drumstick bone, are left alone.
    /// </summary>
    public class FoodItem : MonoBehaviour
    {
        [SerializeField] ItemData data;
        [SerializeField] FoodState state = FoodState.Raw;

        [Header("Cooking")]
        [SerializeField] float cookSeconds = 8f;    // heat needed to become Cooked
        [SerializeField] float burnSeconds = 6f;    // extra heat after Cooked before it burns

        [Header("Cutting (whole ingredients only)")]
        [SerializeField] FoodItem[] cutResults;     // prefabs spawned when this is chopped

        [Header("Meat material per state")]
        [SerializeField] Material raw;              // also marks which slots are meat
        [SerializeField] Material floured;
        [SerializeField] Material halfCooked;
        [SerializeField] Material cooked;
        [SerializeField] Material burnt;
        [SerializeField] Material spoiled;

        Renderer[] renderers;
        int[][] meatSlots;
        Material shown;
        float heat;

        public ItemData Data => data;
        public FoodState State => state;
        public float Heat => heat;
        public ItemHolder Holder { get; internal set; }
        public FoodItem[] CutResults => cutResults;
        public bool IsWhole => cutResults != null && cutResults.Length > 0;
        /// <summary>0..1 toward Cooked, then 1..2 toward Burnt.</summary>
        public float Doneness => heat < cookSeconds ? heat / cookSeconds : 1f + (heat - cookSeconds) / burnSeconds;
        public string DisplayName => data != null && !string.IsNullOrEmpty(data.displayName) ? data.displayName : name;

        public event Action<FoodItem> StateChanged;

        void Awake()
        {
            renderers = GetComponentsInChildren<Renderer>();
            meatSlots = new int[renderers.Length][];
            for (int r = 0; r < renderers.Length; r++)
            {
                var mats = renderers[r].sharedMaterials;
                var slots = new System.Collections.Generic.List<int>();
                for (int i = 0; i < mats.Length; i++)
                    if (raw == null || mats[i] == raw) slots.Add(i);
                meatSlots[r] = slots.ToArray();
            }
            ApplyLook();
        }

        void OnDestroy()
        {
            if (Holder != null) Holder.Forget(this);
        }

        public void SetState(FoodState value)
        {
            if (state == value) return;
            state = value;
            ApplyLook();
            StateChanged?.Invoke(this);
        }

        public void RestoreHeat(float savedHeat)
        {
            heat = Mathf.Max(0f, savedHeat);
            ApplyLook();
        }

        /// <summary>Called every frame by a hot cooker. Moves the item to Cooked, then Burnt.</summary>
        public void AddHeat(float seconds)
        {
            if (state == FoodState.Burnt || state == FoodState.Spoiled) return;
            heat += seconds;
            if (heat >= cookSeconds + burnSeconds) SetState(FoodState.Burnt);
            else if (heat >= cookSeconds) SetState(FoodState.Cooked);
            else ApplyLook();
        }

        Material Look()
        {
            switch (state)
            {
                case FoodState.Cooked: return cooked;
                case FoodState.Burnt: return burnt;
                case FoodState.Spoiled: return spoiled;
            }
            if (heat >= cookSeconds * 0.5f) return halfCooked;
            return state == FoodState.Floured ? floured : raw;
        }

        void ApplyLook()
        {
            if (renderers == null) return;   // before Awake
            var m = Look();
            if (m == null || m == shown) return;
            shown = m;
            for (int r = 0; r < renderers.Length; r++)
            {
                if (meatSlots[r].Length == 0) continue;
                var mats = renderers[r].sharedMaterials;
                foreach (int i in meatSlots[r]) mats[i] = m;
                renderers[r].sharedMaterials = mats;
            }
        }
    }
}
