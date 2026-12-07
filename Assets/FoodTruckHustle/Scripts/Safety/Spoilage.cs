using UnityEngine;

namespace FoodTruckHustle
{
    /// <summary>
    /// Fresh ingredients (ItemData.needsFridge) go bad after `secondsOutside` in total outside the fridge.
    /// Time in a fridge or in a hot cooker does not count. Spoiling costs hygiene and the item must be binned.
    /// The player is warned `warnSecondsLeft` before, so leftover cut pieces can still go back in the fridge.
    /// </summary>
    [RequireComponent(typeof(FoodItem))]
    public class Spoilage : MonoBehaviour
    {
        // One warning per this many seconds across all items, so a board of pieces does not flood the feedback line.
        const float WarnCooldown = 5f;
        static float lastWarnTime = float.NegativeInfinity;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => lastWarnTime = float.NegativeInfinity;   // Time.time restarts at 0 each play

        [SerializeField] float secondsOutside = 90f;
        [SerializeField] float penalty = 10f;
        [Tooltip("Hygiene cost of one spoiled cut piece. A whole ingredient makes several pieces, so each costs less.")]
        [SerializeField] float cutPiecePenalty = 3f;
        [SerializeField] float warnSecondsLeft = 30f;

        FoodItem item;
        float outside;
        bool warned;

        /// <summary>1 = fresh, 0 = spoiled.</summary>
        public float Freshness01 => Mathf.Clamp01(1f - outside / secondsOutside);

        /// <summary>True when this raw/cut item is outside the fridge/cooker and inside the spoil warning window.</summary>
        public bool IsExposedAndWarning
        {
            get
            {
                if (item == null || item.Data == null || !item.Data.needsFridge) return false;
                var s = item.State;
                if (s == FoodState.Cooked || s == FoodState.Burnt || s == FoodState.Spoiled) return false;
                if (item.Holder is FridgeStorage || item.Holder is Cooker) return false;
                return outside >= secondsOutside - warnSecondsLeft && outside < secondsOutside;
            }
        }

        /// <summary>1 = warning just started, 0 = about to spoil right now.</summary>
        public float WarningRemaining01 => warnSecondsLeft > 0.01f
            ? Mathf.Clamp01((secondsOutside - outside) / warnSecondsLeft)
            : Freshness01;

        void Awake()
        {
            item = GetComponent<FoodItem>();
            if (GetComponent<SpoilageProgressUI>() == null)
                gameObject.AddComponent<SpoilageProgressUI>();
        }

        void Update()
        {
            if (GameManager.Instance != null
                && GameManager.Instance.CurrentState != GameState.Prep
                && GameManager.Instance.CurrentState != GameState.Open)
                return;

            if (item.Data == null || !item.Data.needsFridge) return;
            var s = item.State;
            if (s == FoodState.Cooked || s == FoodState.Burnt || s == FoodState.Spoiled) return;
            if (item.Holder is FridgeStorage || item.Holder is Cooker) return;

            outside += Time.deltaTime;

            if (!warned && outside >= secondsOutside - warnSecondsLeft)
            {
                warned = true;
                if (Time.time - lastWarnTime >= WarnCooldown)
                {
                    lastWarnTime = Time.time;
                    KitchenFeedback.Say($"{item.DisplayName} hampir basi! Simpan di kulkas.");
                }
            }

            if (outside < secondsOutside) return;
            float cost = s == FoodState.Cut ? cutPiecePenalty : penalty;
            item.SetState(FoodState.Spoiled);
            GameEvents.RaiseHygieneChanged(-cost);
            KitchenFeedback.Say($"{item.DisplayName} basi, terlalu lama di luar kulkas. Buang!");
        }
    }
}
