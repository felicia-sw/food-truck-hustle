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
        [SerializeField] string headlineCombined = "Roda Truk Terhenti Malam Ini";
        [SerializeField] string headlineOrdersFailed = "Antrean Bubar Sebelum Senja";
        [SerializeField] string headlineNegativeMargin = "Kas Menipis, Modal Terkuras";
        [SerializeField] string headlineLowHygiene = "Dapur Kotor, Jendela Ditutup Paksa";

        [Header("Story Paragraphs (Editable)")]
        [TextArea(2, 5)]
        [SerializeField] string storyOrdersFailed =
            "Satu per satu pelanggan melangkah pergi sambil menggelengkan kepala. " +
            "Di trotoar yang mulai sepi, aroma ayam goreng tak lagi cukup menahan mereka yang terlalu lama menunggu.";

        [TextArea(2, 5)]
        [SerializeField] string storyNegativeMargin =
            "Saat laci kasir dibuka dan bon belanja bahan dihitung ulang, angka merah menatap balik tanpa ampun. " +
            "Hasil jualan hari ini bahkan tidak sanggup menutup modal yang sudah keluar sejak pagi.";

        [TextArea(2, 5)]
        [SerializeField] string storyLowHygiene =
            "Noda minyak, sisa potongan, dan dapur yang tak terawat mulai tercium sampai ke jendela saji. " +
            "Bisik-bisik soal kebersihan menyebar cepat, memaksa truk ini menarik tirai sebelum reputasi hancur total.";

        [TextArea(2, 4)]
        [SerializeField] string storyClosingLine =
            "Lampu kabin meredup dan mesin truk akhirnya dimatikan. " +
            "Namun selama kompor masih bisa dinyalakan esok pagi, cerita food truck ini belum selesai.";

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
            if (chapterLabelText != null)
                chapterLabelText.text = $"HARI KE-{recap.dayNumber}  •  CATATAN MALAM";

            if (headlineText != null)
                headlineText.text = PickHeadline(recap.failReasons);

            fullStoryText = BuildStoryText(recap.failReasons);

            if (statsFootnoteText != null)
            {
                string sign = recap.netProfit >= 0 ? "+" : "-";
                int absProfit = Mathf.Abs(recap.netProfit);
                statsFootnoteText.text =
                    $"Pesanan Gagal: {recap.customersLost} (Puas: {recap.customersServed})   •   " +
                    $"Margin Hari Ini: {sign}${absProfit}   •   " +
                    $"Hygiene Akhir: {Mathf.RoundToInt(recap.finalHygiene)}%";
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
