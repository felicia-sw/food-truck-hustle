using System;
using UnityEngine;

namespace FoodTruckHustle
{
    public enum GameState
    {
        MainMenu,
        Prep,
        Open,
        DayEnd,
        Paused,
        DayFailed
    }

    /// <summary>Lightweight order snapshot shared across HUD, Audio, and Daily Recap without coupling to Person 3's internal classes.</summary>
    public readonly struct OrderEventData
    {
        public readonly string OrderId;
        public readonly ItemData RequestedItem;
        public readonly int RewardPrice;
        public readonly float BasePatience;
        public readonly int TipAmount;
        public readonly string Reason;

        public OrderEventData(
            string orderId,
            ItemData requestedItem,
            int rewardPrice,
            float basePatience,
            int tipAmount = 0,
            string reason = null)
        {
            OrderId = orderId;
            RequestedItem = requestedItem;
            RewardPrice = rewardPrice;
            BasePatience = basePatience;
            TipAmount = tipAmount;
            Reason = reason;
        }
    }

    /// <summary>
    /// Static event hub so Person 1, Person 2, and Person 3 systems communicate without direct MonoBehaviour references.
    /// Preserves all original Person 2 events and automatically bridges them to the expanded HUD/Manager events.
    /// </summary>
    public static class GameEvents
    {
        // --- Game Flow ---

        /// <summary>Broadcast by Person 3's GameManager whenever the game phase changes.</summary>
        public static event Action<GameState> OnGameStateChanged;

        // --- Player Interaction & Economy ---

        /// <summary>Sent by Person 1's raycaster to Person 3's crosshair HUD (prompt text + 0..1 hold progress).</summary>
        public static event Action<string, float> OnInteractPromptChanged;

        /// <summary>Broadcast by Person 3's EconomyManager whenever total money changes.</summary>
        public static event Action<int> OnMoneyChanged;

        // --- Hygiene & Truck Cleanliness ---

        /// <summary>Person 2 hygiene delta event (negative = penalty, positive = recovery). Auto-bridged with OnHygieneDelta.</summary>
        public static event Action<float> HygieneChanged;

        /// <summary>Hygiene delta with optional reason (sent by Person 1 &amp; Person 2, consumed by Person 3's HygieneManager).</summary>
        public static event Action<float, string> OnHygieneDelta;

        /// <summary>Absolute hygiene score 0..100 broadcast by Person 3's HygieneManager to HUD and NPC patience logic.</summary>
        public static event Action<float> OnHygieneChanged;

        /// <summary>Sent by Person 1 when the truck exterior is cleaned/upgraded (true = clean, false = dirty).</summary>
        public static event Action<bool> OnTruckCleanlinessChanged;

        // --- Time of Day ---

        /// <summary>Person 2 time-of-day event (0 = start of shift, 1 = end of day). Auto-bridged with OnTimeOfDayChanged.</summary>
        public static event Action<float> TimeOfDayChanged;

        /// <summary>Time-of-day progress (0..1) plus formatted clock string (e.g. "15:30") for HUD &amp; DayEnd trigger.</summary>
        public static event Action<float, string> OnTimeOfDayChanged;

        // --- Cooking & Orders ---

        /// <summary>Sent by Person 2's AssemblyStation when a meal is packaged.</summary>
        public static event Action<ItemData, FoodState> FoodPrepared;

        public static event Action<OrderEventData> OnOrderCreated;
        public static event Action<OrderEventData> OnOrderCompleted;
        public static event Action<OrderEventData> OnOrderFailed;

        // --- Audio ---

        /// <summary>Trigger a global SFX clip by ID (e.g. "chop", "fry", "trash", "cash", "click") via Person 3's AudioManager.</summary>
        public static event Action<string> OnPlaySfx;

        // --- Raisers ---

        public static void RaiseGameStateChanged(GameState state) => OnGameStateChanged?.Invoke(state);

        public static void RaiseInteractPromptChanged(string prompt, float holdProgress01 = 0f) =>
            OnInteractPromptChanged?.Invoke(prompt ?? string.Empty, Mathf.Clamp01(holdProgress01));

        public static void RaiseMoneyChanged(int total) => OnMoneyChanged?.Invoke(total);

        /// <summary>Person 2 compatibility raiser: emits a hygiene delta and forwards to OnHygieneDelta.</summary>
        public static void RaiseHygieneChanged(float delta)
        {
            HygieneChanged?.Invoke(delta);
            OnHygieneDelta?.Invoke(delta, string.Empty);
        }

        /// <summary>Emits a hygiene delta with a reason and forwards to HygieneChanged.</summary>
        public static void RaiseHygieneDelta(float delta, string reason)
        {
            OnHygieneDelta?.Invoke(delta, reason ?? string.Empty);
            HygieneChanged?.Invoke(delta);
        }

        /// <summary>Called by Person 3's HygieneManager after updating the 0..100 hygiene score.</summary>
        public static void RaiseHygieneScoreChanged(float score0To100) =>
            OnHygieneChanged?.Invoke(Mathf.Clamp(score0To100, 0f, 100f));

        public static void RaiseTruckCleanlinessChanged(bool isClean) =>
            OnTruckCleanlinessChanged?.Invoke(isClean);

        /// <summary>Person 2 compatibility raiser: emits 0..1 progress and forwards formatted clock to OnTimeOfDayChanged.</summary>
        public static void RaiseTimeOfDayChanged(float t01)
        {
            float clamped = Mathf.Clamp01(t01);
            TimeOfDayChanged?.Invoke(clamped);
            OnTimeOfDayChanged?.Invoke(clamped, FormatClock(clamped));
        }

        /// <summary>Emits 0..1 progress and explicit clock string, forwarding to TimeOfDayChanged.</summary>
        public static void RaiseTimeOfDayChanged(float t01, string clock)
        {
            float clamped = Mathf.Clamp01(t01);
            TimeOfDayChanged?.Invoke(clamped);
            OnTimeOfDayChanged?.Invoke(clamped, string.IsNullOrEmpty(clock) ? FormatClock(clamped) : clock);
        }

        public static void RaiseFoodPrepared(ItemData item, FoodState state) =>
            FoodPrepared?.Invoke(item, state);

        public static void RaiseOrderCreated(OrderEventData order) => OnOrderCreated?.Invoke(order);
        public static void RaiseOrderCompleted(OrderEventData order) => OnOrderCompleted?.Invoke(order);
        public static void RaiseOrderFailed(OrderEventData order) => OnOrderFailed?.Invoke(order);

        public static void RaisePlaySfx(string sfxId) => OnPlaySfx?.Invoke(sfxId);

        /// <summary>Maps 0..1 day progress to HH:MM clock text (default 11:00 to 17:00).</summary>
        public static string FormatClock(float t01, int startHour = 11, int endHour = 17)
        {
            float totalMinutes = Mathf.Lerp(startHour * 60f, endHour * 60f, Mathf.Clamp01(t01));
            int hours = Mathf.FloorToInt(totalMinutes / 60f);
            int minutes = Mathf.FloorToInt(totalMinutes % 60f);
            return $"{hours:00}:{minutes:00}";
        }
    }
}
