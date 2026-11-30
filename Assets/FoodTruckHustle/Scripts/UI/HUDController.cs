using UnityEngine;
using UnityEngine.UI;

namespace FoodTruckHustle
{
    /// <summary>
    /// In-game HUD designed with Game UI Designer principles:
    /// - Detached corner badges inside a 90% safe-zone container
    /// - Colorblind-safe status cues (color + symbol + text label)
    /// - Dynamic HUD scaling (0.75x .. 1.25x)
    /// - Contextual crosshair prompt + hold progress bar + visual audio cue toast
    /// </summary>
    public class HUDController : MonoBehaviour
    {
        public static HUDController Instance { get; private set; }

        [Header("Safe Zone & Scaling")]
        [SerializeField] RectTransform safeZoneRoot;

        [Header("Top-Left (Cash & Clock)")]
        [SerializeField] Text moneyText;
        [SerializeField] Text clockText;
        [SerializeField] Text phaseText;

        [Header("Top-Right (Hygiene & Truck)")]
        [SerializeField] Text hygieneText;
        [SerializeField] Image hygieneFill;
        [SerializeField] Text truckStatusText;

        [Header("Crosshair & Interaction")]
        [SerializeField] Text promptText;
        [SerializeField] GameObject promptContainer;
        [SerializeField] Image holdProgressFill;

        [Header("Hanging Order Ticket")]
        [SerializeField] GameObject orderCardContainer;
        [SerializeField] Text orderTitleText;
        [SerializeField] Text orderSubText;
        [SerializeField] Image orderPatienceFill;

        [Header("Feedback & Audio Cue Toast")]
        [SerializeField] GameObject feedbackContainer;
        [SerializeField] Text feedbackText;

        string currentClock = "11:00";
        float lastHygieneScore = 100f;
        bool colorblindMode;
        float hudScale = 1f;

        public bool ColorblindMode
        {
            get => colorblindMode;
            set
            {
                colorblindMode = value;
                HandleHygieneChanged(lastHygieneScore);
            }
        }

        public float HudScale
        {
            get => hudScale;
            set
            {
                hudScale = Mathf.Clamp(value, 0.75f, 1.25f);
                if (safeZoneRoot != null)
                    safeZoneRoot.localScale = Vector3.one * hudScale;
            }
        }

        public void Configure(
            RectTransform safeZone,
            Text money, Text clock, Text phase,
            Text hygiene, Image hygFill, Text truckStatus,
            GameObject promptBox, Text prompt, Image holdFill,
            GameObject orderBox, Text orderTitle, Text orderSub, Image patienceFill,
            GameObject fbBox, Text fbText)
        {
            safeZoneRoot = safeZone;
            moneyText = money;
            clockText = clock;
            phaseText = phase;
            hygieneText = hygiene;
            hygieneFill = hygFill;
            truckStatusText = truckStatus;
            promptContainer = promptBox;
            promptText = prompt;
            holdProgressFill = holdFill;
            orderCardContainer = orderBox;
            orderTitleText = orderTitle;
            orderSubText = orderSub;
            orderPatienceFill = patienceFill;
            feedbackContainer = fbBox;
            feedbackText = fbText;
        }

        void Awake()
        {
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void OnEnable()
        {
            GameEvents.OnMoneyChanged += HandleMoneyChanged;
            GameEvents.OnTimeOfDayChanged += HandleTimeOfDayChanged;
            GameEvents.OnGameStateChanged += HandleGameStateChanged;
            GameEvents.OnHygieneChanged += HandleHygieneChanged;
            GameEvents.OnTruckCleanlinessChanged += HandleTruckCleanlinessChanged;
            GameEvents.OnInteractPromptChanged += HandleInteractPromptChanged;
            GameEvents.OnOrderCreated += HandleOrderCreatedVisualCue;
        }

        void OnDisable()
        {
            GameEvents.OnMoneyChanged -= HandleMoneyChanged;
            GameEvents.OnTimeOfDayChanged -= HandleTimeOfDayChanged;
            GameEvents.OnGameStateChanged -= HandleGameStateChanged;
            GameEvents.OnHygieneChanged -= HandleHygieneChanged;
            GameEvents.OnTruckCleanlinessChanged -= HandleTruckCleanlinessChanged;
            GameEvents.OnInteractPromptChanged -= HandleInteractPromptChanged;
            GameEvents.OnOrderCreated -= HandleOrderCreatedVisualCue;
        }

        void Start()
        {
            if (EconomyManager.Instance != null) HandleMoneyChanged(EconomyManager.Instance.Balance);
            if (HygieneManager.Instance != null)
            {
                HandleHygieneChanged(HygieneManager.Instance.HygieneScore);
                HandleTruckCleanlinessChanged(HygieneManager.Instance.IsTruckClean);
            }
            if (GameManager.Instance != null) HandleGameStateChanged(GameManager.Instance.CurrentState);
            HandleInteractPromptChanged(string.Empty, 0f);
        }

        void Update()
        {
            RefreshActiveOrder();
            RefreshFeedbackToast();
        }

        void HandleMoneyChanged(int total)
        {
            if (moneyText != null) moneyText.text = $"${total}";
        }

        void HandleTimeOfDayChanged(float _, string clock)
        {
            currentClock = string.IsNullOrEmpty(clock) ? "11:00" : clock;
            RefreshClock();
        }

        void HandleGameStateChanged(GameState state)
        {
            if (phaseText != null)
            {
                phaseText.text = state switch
                {
                    GameState.Prep => "PERSIAPAN • BUKA SHUTTER",
                    GameState.Open => "BUKA",
                    GameState.Paused => "DIJEDA",
                    _ => state.ToString().ToUpperInvariant()
                };
            }
            RefreshClock();
        }

        void RefreshClock()
        {
            if (clockText == null) return;
            int day = GameManager.Instance != null ? GameManager.Instance.CurrentDay : 1;
            clockText.text = $"HARI {day} • {currentClock}";
        }

        void HandleHygieneChanged(float score)
        {
            lastHygieneScore = score;
            float t = Mathf.Clamp01(score / 100f);
            string symbol = score >= 70f ? "✓" : score >= 40f ? "!" : "✕";

            if (hygieneText != null)
                hygieneText.text = $"{symbol} {Mathf.RoundToInt(score)}%";

            if (hygieneFill != null)
            {
                hygieneFill.fillAmount = t;
                hygieneFill.color = GetStatusColor(t);
            }
        }

        void HandleTruckCleanlinessChanged(bool isClean)
        {
            if (truckStatusText != null)
            {
                truckStatusText.text = isClean ? "TRUK: ✓ BERSIH" : "TRUK: ! KUSAM";
                truckStatusText.color = isClean
                    ? (colorblindMode ? new Color(0.45f, 0.85f, 1f) : new Color(0.55f, 0.95f, 0.65f))
                    : new Color(0.99f, 0.80f, 0.32f);
            }
        }

        void HandleInteractPromptChanged(string prompt, float holdProgress01)
        {
            bool visible = !string.IsNullOrEmpty(prompt);
            if (promptContainer != null) promptContainer.SetActive(visible);
            if (promptText != null) promptText.text = prompt;
            if (holdProgressFill != null)
            {
                holdProgressFill.gameObject.SetActive(holdProgress01 > 0.001f);
                holdProgressFill.fillAmount = Mathf.Clamp01(holdProgress01);
            }
        }

        void HandleOrderCreatedVisualCue(OrderEventData order)
        {
            // Audio accessibility: visual cue paired with bell SFX
            KitchenFeedback.Say($"[Bel] Pesanan baru: {order.RequestedItem?.displayName ?? "Menu"}");
        }

        void RefreshActiveOrder()
        {
            if (orderCardContainer == null) return;
            var orders = OrderManager.Instance != null ? OrderManager.Instance.ActiveOrders : null;
            if (orders == null || orders.Count == 0)
            {
                orderCardContainer.SetActive(false);
                return;
            }

            var first = orders[0];
            orderCardContainer.SetActive(true);
            float p = first.Patience01;
            string urgency = p < 0.25f ? " [!]" : string.Empty;

            if (orderTitleText != null) orderTitleText.text = $"{first.DisplayName}{urgency}";
            if (orderSubText != null)
                orderSubText.text = $"{first.OrderId} • ${first.RewardPrice} • {Mathf.CeilToInt(first.RemainingPatience)}d";

            if (orderPatienceFill != null)
            {
                orderPatienceFill.fillAmount = p;
                Color baseCol = GetStatusColor(p);
                if (p < 0.25f)
                {
                    float pulse = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 10f);
                    baseCol *= pulse;
                    baseCol.a = 1f;
                }
                orderPatienceFill.color = baseCol;
            }
        }

        void RefreshFeedbackToast()
        {
            if (feedbackContainer == null || feedbackText == null) return;
            string msg = KitchenFeedback.Message;
            bool hasMsg = !string.IsNullOrEmpty(msg);
            feedbackContainer.SetActive(hasMsg);
            if (hasMsg) feedbackText.text = msg;
        }

        Color GetStatusColor(float t)
        {
            if (colorblindMode)
            {
                // Protanopia/Deuteranopia-safe palette (Blue -> Gold -> Deep Orange)
                if (t >= 0.55f) return new Color(0.15f, 0.55f, 0.90f);
                if (t >= 0.25f) return new Color(0.95f, 0.75f, 0.15f);
                return new Color(0.88f, 0.35f, 0.08f);
            }

            if (t >= 0.55f) return new Color(0.18f, 0.55f, 0.28f); // Scallion green
            if (t >= 0.25f) return new Color(0.96f, 0.62f, 0.04f); // Crispy amber
            return new Color(0.85f, 0.22f, 0.12f);                 // Gochujang red
        }
    }
}
