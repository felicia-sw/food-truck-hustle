using UnityEngine;

namespace FoodTruckHustle
{
    /// <summary>
    /// Tracks kitchen hygiene score (0..100) and exterior truck cleanliness.
    /// Listens to GameEvents.OnHygieneDelta (which auto-bridges Person 2's RaiseHygieneChanged)
    /// and GameEvents.OnTruckCleanlinessChanged (from Person 1's exterior upgrade).
    /// </summary>
    public class HygieneManager : MonoBehaviour
    {
        public static HygieneManager Instance { get; private set; }

        [Header("Hygiene Score")]
        [SerializeField, Range(0f, 100f)] float startingHygiene = 100f;
        [SerializeField] bool startWithCleanTruck;

        [Header("NPC Patience Drain Modifiers")]
        [SerializeField] float dirtyTruckDrainBonus = 0.10f;
        [SerializeField] float lowHygieneThreshold = 50f;
        [SerializeField] float lowHygieneDrainBonus = 0.20f;
        [SerializeField] float criticalHygieneThreshold = 25f;
        [SerializeField] float criticalHygieneDrainBonus = 0.15f;

        public float HygieneScore { get; private set; }
        public bool IsTruckClean { get; private set; }
        public string LastPenaltyReason { get; private set; }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            HygieneScore = Mathf.Clamp(startingHygiene, 0f, 100f);
            IsTruckClean = startWithCleanTruck;
        }

        void OnEnable()
        {
            GameEvents.OnHygieneDelta += HandleHygieneDelta;
            GameEvents.OnTruckCleanlinessChanged += HandleTruckCleanlinessChanged;
        }

        void OnDisable()
        {
            GameEvents.OnHygieneDelta -= HandleHygieneDelta;
            GameEvents.OnTruckCleanlinessChanged -= HandleTruckCleanlinessChanged;
        }

        void Start()
        {
            GameEvents.RaiseHygieneScoreChanged(HygieneScore);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void HandleHygieneDelta(float delta, string reason)
        {
            if (Mathf.Approximately(delta, 0f)) return;

            float next = Mathf.Clamp(HygieneScore + delta, 0f, 100f);
            if (delta < 0f && !string.IsNullOrEmpty(reason))
                LastPenaltyReason = reason;

            HygieneScore = next;
            GameEvents.RaiseHygieneScoreChanged(HygieneScore);
        }

        void HandleTruckCleanlinessChanged(bool isClean)
        {
            IsTruckClean = isClean;
        }

        public void ApplyDelta(float delta, string reason = "")
        {
            HandleHygieneDelta(delta, reason);
        }

        public void ResetForNewDay(float dailyRecovery = 20f)
        {
            HygieneScore = Mathf.Clamp(HygieneScore + dailyRecovery, 0f, 100f);
            LastPenaltyReason = string.Empty;
            GameEvents.RaiseHygieneScoreChanged(HygieneScore);
        }

        public void RestoreForNextDay(float previousScore, bool truckClean, float dailyRecovery = 20f)
        {
            HygieneScore = Mathf.Clamp(previousScore + dailyRecovery, 0f, 100f);
            IsTruckClean = truckClean;
            LastPenaltyReason = string.Empty;
            GameEvents.RaiseHygieneScoreChanged(HygieneScore);
            GameEvents.RaiseTruckCleanlinessChanged(IsTruckClean);
        }

        public void ResetFull()
        {
            HygieneScore = Mathf.Clamp(startingHygiene, 0f, 100f);
            IsTruckClean = startWithCleanTruck;
            LastPenaltyReason = string.Empty;
            GameEvents.RaiseHygieneScoreChanged(HygieneScore);
            GameEvents.RaiseTruckCleanlinessChanged(IsTruckClean);
        }

        /// <summary>Resets hygiene score for a day retry without wiping permanent truck-clean status.</summary>
        public void ResetScorePreserveTruck(float targetScore = 100f)
        {
            HygieneScore = Mathf.Clamp(targetScore, 0f, 100f);
            LastPenaltyReason = string.Empty;
            GameEvents.RaiseHygieneScoreChanged(HygieneScore);
            GameEvents.RaiseTruckCleanlinessChanged(IsTruckClean);
        }

        /// <summary>Multiplier applied to customer patience drain (>= 1.0).</summary>
        public float GetPatienceDrainMultiplier()
        {
            float mult = 1f;
            if (!IsTruckClean) mult += dirtyTruckDrainBonus;
            if (HygieneScore < lowHygieneThreshold) mult += lowHygieneDrainBonus;
            if (HygieneScore < criticalHygieneThreshold) mult += criticalHygieneDrainBonus;
            return mult;
        }

        /// <summary>Letter grade shown on the Daily Recap screen.</summary>
        public string GetGrade()
        {
            if (HygieneScore >= 90f) return "S";
            if (HygieneScore >= 75f) return "A";
            if (HygieneScore >= 60f) return "B";
            if (HygieneScore >= 40f) return "C";
            return "D";
        }
    }
}
