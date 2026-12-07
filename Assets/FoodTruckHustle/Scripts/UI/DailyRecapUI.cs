using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FoodTruckHustle
{
    /// <summary>
    /// End-of-day thermal receipt summary with animated receipt print-in,
    /// rubber-stamp Grade slam effect, and transition to LocationSelectUI for the next day.
    /// </summary>
    public class DailyRecapUI : MonoBehaviour
    {
        [SerializeField] RectTransform receiptRoot;
        [SerializeField] RectTransform gradeStampRect;
        [SerializeField] Text titleText;
        [SerializeField] Text summaryText;
        [SerializeField] Text summaryValuesText;
        [SerializeField] Text netProfitValueText;
        [SerializeField] Image netProfitBg;
        [SerializeField] Text gradeStampText;
        [SerializeField] Button nextDayButton;
        [SerializeField] Button mainMenuButton;
        [SerializeField] LocationSelectUI locationSelectUI;

        Coroutine animRoutine;
        DailyRecapData currentRecap;
        string defaultNextDayLabel;

        public void Configure(
            Text title, Text summary, Button nextDay, Button mainMenu, Text gradeStamp = null,
            RectTransform receipt = null, RectTransform stampRect = null, LocationSelectUI locationUI = null)
        {
            titleText = title;
            summaryText = summary;
            nextDayButton = nextDay;
            mainMenuButton = mainMenu;
            gradeStampText = gradeStamp;
            receiptRoot = receipt;
            gradeStampRect = stampRect;
            locationSelectUI = locationUI;
        }

        void Awake()
        {
            if (nextDayButton != null)
            {
                nextDayButton.onClick.AddListener(OnNextDayClicked);
                var btnText = nextDayButton.GetComponentInChildren<Text>();
                if (btnText != null) defaultNextDayLabel = btnText.text;
            }
            if (mainMenuButton != null) mainMenuButton.onClick.AddListener(OnMainMenuClicked);
        }

        void OnEnable()
        {
            if (nextDayButton != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(nextDayButton.gameObject);
        }

        public void Show(DailyRecapData recap)
        {
            currentRecap = recap;

            if (titleText != null)
            {
                titleText.text = recap.dayFailed
                    ? $"REKAP HARI KE-{recap.dayNumber}/{GameManager.MaxChallengeDays} • GAGAL"
                    : $"REKAP HARI KE-{recap.dayNumber}/{GameManager.MaxChallengeDays}";
            }

            if (nextDayButton != null)
            {
                var btnText = nextDayButton.GetComponentInChildren<Text>();
                if (btnText != null)
                {
                    if (string.IsNullOrEmpty(defaultNextDayLabel))
                        defaultNextDayLabel = btnText.text;
                    btnText.text = recap.dayFailed ? "LIHAT HASIL GAGAL" : defaultNextDayLabel;
                }
            }

            if (gradeStampText != null)
            {
                gradeStampText.text = $"GRADE\n{recap.hygieneGrade}";
                gradeStampText.color = recap.hygieneGrade == "S" || recap.hygieneGrade == "A"
                    ? new Color(0.82f, 0.19f, 0.11f, 1f)
                    : new Color(0.55f, 0.25f, 0.10f, 1f);
            }

            if (summaryText != null && summaryValuesText != null)
            {
                summaryText.text =
                    "Pendapatan Kotor\n" +
                    "Tip Pelanggan\n" +
                    "Belanja & Sewa\n" +
                    "Target Jutawan\n\n" +
                    "Pembeli Puas / Kabur\n" +
                    "Kebersihan Dapur" +
                    BuildWarningNote(recap);

                summaryValuesText.text =
                    $"{CurrencyFormatter.FormatFull(recap.totalRevenue)}\n" +
                    $"{CurrencyFormatter.FormatSignedFull(recap.totalTips)}\n" +
                    $"-{CurrencyFormatter.FormatFull(recap.totalExpenses)}\n" +
                    $"{CurrencyFormatter.FormatFull(recap.currentBalance)} / Rp1,5jt\n\n" +
                    $"{recap.customersServed} / {recap.customersLost} org\n" +
                    $"{Mathf.RoundToInt(recap.finalHygiene)}% ({recap.hygieneGrade})";

                if (netProfitValueText != null)
                {
                    netProfitValueText.text = CurrencyFormatter.FormatSignedFull(recap.netProfit);
                    netProfitValueText.color = recap.netProfit >= 0
                        ? new Color(0.14f, 0.56f, 0.27f, 1f)
                        : new Color(0.82f, 0.19f, 0.11f, 1f);
                }
                if (netProfitBg != null)
                {
                    netProfitBg.color = recap.netProfit >= 0
                        ? new Color(0.86f, 0.96f, 0.87f, 1f)
                        : new Color(0.98f, 0.87f, 0.85f, 1f);
                }
            }
            else if (summaryText != null)
            {
                summaryText.text =
                    $"Pendapatan Kotor : {CurrencyFormatter.FormatFull(recap.totalRevenue)} (Tip {CurrencyFormatter.FormatFull(recap.totalTips)})\n" +
                    $"Belanja & Sewa   : -{CurrencyFormatter.FormatFull(recap.totalExpenses)}\n" +
                    $"Laba Bersih      : {CurrencyFormatter.FormatSignedFull(recap.netProfit)}\n" +
                    $"Saldo Saat Ini   : {CurrencyFormatter.FormatFull(recap.currentBalance)} / Rp1.500.000\n\n" +
                    $"Pelanggan Puas   : {recap.customersServed}\n" +
                    $"Pelanggan Marah  : {recap.customersLost}\n" +
                    $"Skor Kebersihan  : {Mathf.RoundToInt(recap.finalHygiene)}% (Grade {recap.hygieneGrade})" +
                    BuildWarningNote(recap);
            }

            if (animRoutine != null) StopCoroutine(animRoutine);
            animRoutine = StartCoroutine(PlayReceiptAndStampRoutine());
        }

        IEnumerator PlayReceiptAndStampRoutine()
        {
            // 1. Slide receipt down like printing out of thermal printer
            Vector2 targetPos = receiptRoot != null ? receiptRoot.anchoredPosition : Vector2.zero;
            if (receiptRoot != null)
            {
                Vector2 startPos = targetPos + new Vector2(0f, 160f);
                float t = 0f;
                const float slideDur = 0.35f;
                while (t < slideDur)
                {
                    t += Time.unscaledDeltaTime;
                    float k = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / slideDur), 3f);
                    receiptRoot.anchoredPosition = Vector2.Lerp(startPos, targetPos, k);
                    yield return null;
                }
                receiptRoot.anchoredPosition = targetPos;
            }

            // 2. Rubber-stamp slam for Grade badge
            if (gradeStampRect != null)
            {
                gradeStampRect.gameObject.SetActive(true);
                gradeStampRect.localScale = Vector3.one * 2.4f;
                yield return new WaitForSecondsRealtime(0.22f);

                float t = 0f;
                const float slamDur = 0.16f;
                while (t < slamDur)
                {
                    t += Time.unscaledDeltaTime;
                    float k = Mathf.Clamp01(t / slamDur);
                    float scale = Mathf.Lerp(2.4f, 0.88f, k * k);
                    gradeStampRect.localScale = Vector3.one * scale;
                    yield return null;
                }

                GameEvents.RaisePlaySfx("cash");

                // Subtle bounce back to 1.0 + tiny receipt impact jolt
                t = 0f;
                const float bounceDur = 0.10f;
                while (t < bounceDur)
                {
                    t += Time.unscaledDeltaTime;
                    float k = Mathf.Clamp01(t / bounceDur);
                    gradeStampRect.localScale = Vector3.one * Mathf.Lerp(0.88f, 1f, k);
                    if (receiptRoot != null)
                        receiptRoot.anchoredPosition = targetPos + new Vector2(0f, Mathf.Sin(k * Mathf.PI) * -6f);
                    yield return null;
                }
                gradeStampRect.localScale = Vector3.one;
                if (receiptRoot != null) receiptRoot.anchoredPosition = targetPos;
            }

            animRoutine = null;
        }

        static string BuildWarningNote(DailyRecapData recap)
        {
            if (!recap.dayFailed && !recap.graceDayApplied) return string.Empty;

            var reasons = new System.Collections.Generic.List<string>();
            if ((recap.failReasons & DayFailReason.LowHygiene) != 0)
                reasons.Add("Hygiene < 50%");
            if ((recap.failReasons & DayFailReason.NegativeMargin) != 0)
                reasons.Add("Laba minus");
            if ((recap.failReasons & DayFailReason.TooManyFailedOrders) != 0)
                reasons.Add("Pelanggan kabur > puas");
            if (GameManager.Instance != null && GameManager.Instance.ChallengeDeadlineFailed)
                reasons.Add("Target Rp1,5jt belum tercapai");

            if (reasons.Count == 0) return string.Empty;
            string joined = string.Join(", ", reasons);

            if (recap.graceDayApplied)
                return $"\n\n<color=#B45309>⚠ Hari 1 Aman! Besok jangan gagal: {joined}</color>";

            return $"\n\n<color=#DC2626>✕ Gagal karena: {joined}</color>";
        }

        public void OnNextDayClicked()
        {
            GameEvents.RaisePlaySfx("click");
            if (currentRecap.dayFailed)
            {
                GameManager.Instance?.ProceedToDayFailed();
                return;
            }
            if (Application.CanStreamedLevelBeLoaded("MapSelect"))
            {
                GameManager.OpenMapSelect(isNewGame: false);
            }
            else if (locationSelectUI != null)
            {
                gameObject.SetActive(false);
                locationSelectUI.OpenForNextDay();
            }
            else
            {
                GameManager.Instance?.StartNextDay();
            }
        }

        public void OnMainMenuClicked()
        {
            GameEvents.RaisePlaySfx("click");
            GameManager.Instance?.ReturnToMainMenu();
        }
    }
}
