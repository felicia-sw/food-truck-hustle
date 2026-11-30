using UnityEngine;
using UnityEngine.UI;

namespace FoodTruckHustle
{
    /// <summary>
    /// In-game HUD showing money, day &amp; clock, game phase, hygiene bar, truck cleanliness,
    /// crosshair interaction prompt + hold progress, active order patience card, and KitchenFeedback toast.
    /// </summary>
    public class HUDController : MonoBehaviour
    {
        [Header("Top Bar")]
        [SerializeField] Text moneyText;
        [SerializeField] Text clockText;
        [SerializeField] Text phaseText;
        [SerializeField] Text hygieneText;
        [SerializeField] Image hygieneFill;
        [SerializeField] Text truckStatusText;

        [Header("Crosshair & Interaction")]
        [SerializeField] Text promptText;
        [SerializeField] GameObject promptContainer;
        [SerializeField] Image holdProgressFill;

        [Header("Active Order Panel")]
        [SerializeField] GameObject orderCardContainer;
        [SerializeField] Text orderTitleText;
        [SerializeField] Text orderSubText;
        [SerializeField] Image orderPatienceFill;

        [Header("Feedback Toast")]
        [SerializeField] GameObject feedbackContainer;
        [SerializeField] Text feedbackText;

        string currentClock = "11:00";

        public void Configure(
            Text money, Text clock, Text phase,
            Text hygiene, Image hygFill, Text truckStatus,
            GameObject promptBox, Text prompt, Image holdFill,
            GameObject orderBox, Text orderTitle, Text orderSub, Image patienceFill,
            GameObject fbBox, Text fbText)
        {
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

        void OnEnable()
        {
            GameEvents.OnMoneyChanged += HandleMoneyChanged;
            GameEvents.OnTimeOfDayChanged += HandleTimeOfDayChanged;
            GameEvents.OnGameStateChanged += HandleGameStateChanged;
            GameEvents.OnHygieneChanged += HandleHygieneChanged;
            GameEvents.OnTruckCleanlinessChanged += HandleTruckCleanlinessChanged;
            GameEvents.OnInteractPromptChanged += HandleInteractPromptChanged;
        }

        void OnDisable()
        {
            GameEvents.OnMoneyChanged -= HandleMoneyChanged;
            GameEvents.OnTimeOfDayChanged -= HandleTimeOfDayChanged;
            GameEvents.OnGameStateChanged -= HandleGameStateChanged;
            GameEvents.OnHygieneChanged -= HandleHygieneChanged;
            GameEvents.OnTruckCleanlinessChanged -= HandleTruckCleanlinessChanged;
            GameEvents.OnInteractPromptChanged -= HandleInteractPromptChanged;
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
                    GameState.Prep => "PREP (Buka Shutter untuk Mulai)",
                    GameState.Open => "OPEN",
                    GameState.Paused => "PAUSED",
                    _ => state.ToString().ToUpperInvariant()
                };
            }
            RefreshClock();
        }

        void RefreshClock()
        {
            if (clockText == null) return;
            int day = GameManager.Instance != null ? GameManager.Instance.CurrentDay : 1;
            clockText.text = $"Hari {day}  •  {currentClock}";
        }

        void HandleHygieneChanged(float score)
        {
            float t = Mathf.Clamp01(score / 100f);
            if (hygieneText != null) hygieneText.text = $"Hygiene {Mathf.RoundToInt(score)}%";
            if (hygieneFill != null)
            {
                hygieneFill.fillAmount = t;
                hygieneFill.color = score >= 70f
                    ? new Color(0.18f, 0.78f, 0.35f)
                    : score >= 40f
                        ? new Color(0.95f, 0.75f, 0.15f)
                        : new Color(0.90f, 0.24f, 0.22f);
            }
        }

        void HandleTruckCleanlinessChanged(bool isClean)
        {
            if (truckStatusText != null)
            {
                truckStatusText.text = isClean ? "Truk: Bersih" : "Truk: Kusam";
                truckStatusText.color = isClean ? new Color(0.55f, 0.95f, 0.65f) : new Color(0.98f, 0.76f, 0.42f);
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
            if (orderTitleText != null) orderTitleText.text = $"Pesanan: {first.DisplayName}";
            if (orderSubText != null)
                orderSubText.text = $"{first.OrderId}  •  ${first.RewardPrice}  •  Sisa {Mathf.CeilToInt(first.RemainingPatience)}d";

            if (orderPatienceFill != null)
            {
                float p = first.Patience01;
                orderPatienceFill.fillAmount = p;
                orderPatienceFill.color = p >= 0.5f
                    ? new Color(0.22f, 0.80f, 0.42f)
                    : p >= 0.25f
                        ? new Color(0.96f, 0.72f, 0.18f)
                        : new Color(0.92f, 0.24f, 0.22f);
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
    }
}
