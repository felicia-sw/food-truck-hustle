using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace FoodTruckHustle
{
    /// <summary>
    /// Minimalist text-only storytelling screen shown when a shift ends in GameState.DayFailed.
    /// Composes narrative paragraphs based on which fail conditions triggered
    /// (more failed orders than served, negative daily margin, and/or low hygiene).
    /// All narrative lines are Inspector-editable so the team can refine the story anytime.
    /// </summary>
    public class DayFailedStoryUI : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] Text chapterLabelText;
        [SerializeField] Text headlineText;
        [SerializeField] Text storyBodyText;
        [SerializeField] Text statsFootnoteText;
        [SerializeField] Text skipHintText;
        [SerializeField] Button retryDayButton;
        [SerializeField] Button mainMenuButton;

        [Header("Typewriter Animation")]
        [SerializeField] bool useTypewriterEffect = true;
        [SerializeField] float charactersPerSecond = 48f;

        [Header("Story Headlines (Editable)")]
        [SerializeField] string headlineCombined = "Hari Ini Berat";
        [SerializeField] string headlineOrdersFailed = "Banyak Pembeli Kabur";
        [SerializeField] string headlineNegativeMargin = "Hari Ini Masih Rugi";
        [SerializeField] string headlineLowHygiene = "Dapur Terlalu Kotor";

        [Header("Story Paragraphs (Editable)")]
        [TextArea(2, 5)]
        [SerializeField] string storyOrdersFailed =
            "Antrean kelamaan nunggu, jadi banyak pembeli yang batal pesan.";

        [TextArea(2, 5)]
        [SerializeField] string storyNegativeMargin =
            "Uang masuk hari ini belum nutup modal belanja bahan. Besok atur stok biar nggak kebanyakan sisa.";

        [TextArea(2, 5)]
        [SerializeField] string storyLowHygiene =
            "Dapur berantakan bikin pembeli ragu. Besok sempatkan cuci tangan dan buang sampah kardus.";

        [TextArea(2, 4)]
        [SerializeField] string storyClosingLine =
            "Istirahat dulu. Besok Althaf coba lagi dari pagi biar truk Mama aman!";

        string fullStoryText = string.Empty;
        bool isTyping;
        Coroutine typingRoutine;

        public void Configure(
            Text chapterLabel,
            Text headline,
            Text storyBody,
            Text statsFootnote,
            Text skipHint,
            Button retryDay,
            Button mainMenu)
        {
            chapterLabelText = chapterLabel;
            headlineText = headline;
            storyBodyText = storyBody;
            statsFootnoteText = statsFootnote;
            skipHintText = skipHint;
            retryDayButton = retryDay;
            mainMenuButton = mainMenu;
        }

        void Awake()
        {
            if (retryDayButton != null) retryDayButton.onClick.AddListener(OnRetryDayClicked);
            if (mainMenuButton != null) mainMenuButton.onClick.AddListener(OnMainMenuClicked);
        }

        void OnEnable()
        {
            if (retryDayButton != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(retryDayButton.gameObject);
        }

        void Update()
        {
            if (!isTyping) return;

            bool skipPressed =
                (Keyboard.current != null && (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame)) ||
                (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);

            if (skipPressed)
                FinishTypingImmediately();
        }

        public void Show(DailyRecapData recap)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            var gm = GameManager.Instance;
            bool deadlineFailed = gm != null && gm.ChallengeDeadlineFailed;

            if (chapterLabelText != null)
            {
                chapterLabelText.text = deadlineFailed
                    ? $"HARI KE-{recap.dayNumber}/{GameManager.MaxChallengeDays}  •  BATAS WAKTU HABIS"
                    : $"HARI KE-{recap.dayNumber}/{GameManager.MaxChallengeDays}  •  CATATAN MALAM";
            }

            if (headlineText != null)
            {
                headlineText.text = deadlineFailed
                    ? "Tantangan 5 Hari Althaf Belum Tercapai"
                    : PickHeadline(recap.failReasons);
            }

            if (deadlineFailed)
            {
                string cashFormatted = CurrencyFormatter.FormatFull(recap.currentBalance);
                int boxes = gm != null ? gm.TotalBoxesSold : recap.customersServed;
                int pieces = gm != null ? gm.TotalPiecesSold : boxes * 2;
                fullStoryText =
                    $"Waktu 5 hari habis! Saldo akhir Althaf baru {cashFormatted} dari target Rp1.500.000 " +
                    $"(terjual {boxes} box / {pieces} potong). " +
                    "Truk tua masuk garasi dulu, tapi Althaf nggak menyerah! " +
                    "Baca lagi catatan Riwayat Kota, cari kota paling cuan, dan ulangi pembuktianmu!";
            }
            else
            {
                fullStoryText = BuildStoryText(recap.failReasons);
            }

            if (retryDayButton != null)
            {
                var btnLabel = retryDayButton.GetComponentInChildren<Text>(true);
                if (btnLabel != null)
                    btnLabel.text = deadlineFailed ? "MAIN LAGI (HARI 1)" : "ULANGI HARI INI";
            }

            if (statsFootnoteText != null)
            {
                statsFootnoteText.text =
                    $"Saldo: {CurrencyFormatter.FormatFull(recap.currentBalance)} / Rp1.500.000   •   " +
                    $"Margin Hari Ini: {CurrencyFormatter.FormatSignedFull(recap.netProfit)}   •   " +
                    $"Hygiene: {Mathf.RoundToInt(recap.finalHygiene)}%";
            }

            if (typingRoutine != null) StopCoroutine(typingRoutine);

            if (useTypewriterEffect && storyBodyText != null && gameObject.activeInHierarchy)
            {
                typingRoutine = StartCoroutine(TypeStoryRoutine());
            }
            else
            {
                FinishTypingImmediately();
            }
        }

        string PickHeadline(DayFailReason reasons)
        {
            bool manyFailed = (reasons & DayFailReason.TooManyFailedOrders) != 0;
            bool negMargin = (reasons & DayFailReason.NegativeMargin) != 0;
            bool lowHyg = (reasons & DayFailReason.LowHygiene) != 0;

            int count = (manyFailed ? 1 : 0) + (negMargin ? 1 : 0) + (lowHyg ? 1 : 0);
            if (count >= 2 || count == 0) return headlineCombined;
            if (manyFailed) return headlineOrdersFailed;
            if (negMargin) return headlineNegativeMargin;
            return headlineLowHygiene;
        }

        string BuildStoryText(DayFailReason reasons)
        {
            var sb = new StringBuilder();

            if ((reasons & DayFailReason.TooManyFailedOrders) != 0 && !string.IsNullOrWhiteSpace(storyOrdersFailed))
                sb.AppendLine(storyOrdersFailed.Trim()).AppendLine();

            if ((reasons & DayFailReason.NegativeMargin) != 0 && !string.IsNullOrWhiteSpace(storyNegativeMargin))
                sb.AppendLine(storyNegativeMargin.Trim()).AppendLine();

            if ((reasons & DayFailReason.LowHygiene) != 0 && !string.IsNullOrWhiteSpace(storyLowHygiene))
                sb.AppendLine(storyLowHygiene.Trim()).AppendLine();

            if (!string.IsNullOrWhiteSpace(storyClosingLine))
                sb.Append(storyClosingLine.Trim());

            return sb.ToString().Trim();
        }

        IEnumerator TypeStoryRoutine()
        {
            isTyping = true;
            if (skipHintText != null) skipHintText.gameObject.SetActive(true);
            storyBodyText.text = string.Empty;

            float charAccumulator = 0f;
            int shownChars = 0;
            float cps = Mathf.Max(10f, charactersPerSecond);

            while (shownChars < fullStoryText.Length)
            {
                charAccumulator += Time.unscaledDeltaTime * cps;
                int nextCount = Mathf.Min(fullStoryText.Length, Mathf.FloorToInt(charAccumulator));
                if (nextCount > shownChars)
                {
                    shownChars = nextCount;
                    storyBodyText.text = fullStoryText.Substring(0, shownChars);
                }
                yield return null;
            }

            FinishTypingImmediately();
        }

        void FinishTypingImmediately()
        {
            if (typingRoutine != null)
            {
                StopCoroutine(typingRoutine);
                typingRoutine = null;
            }
            isTyping = false;
            if (storyBodyText != null) storyBodyText.text = fullStoryText;
            if (skipHintText != null) skipHintText.gameObject.SetActive(false);
        }

        public void OnRetryDayClicked()
        {
            GameEvents.RaisePlaySfx("click");
            GameManager.Instance?.RestartDay();
        }

        public void OnMainMenuClicked()
        {
            GameEvents.RaisePlaySfx("click");
            GameManager.Instance?.ReturnToMainMenu();
        }
    }
}
