using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FoodTruckHustle
{
    /// <summary>
    /// Heartwarming victory overlay shown the first time the player reaches the Mother's Medical Treatment goal ($500).
    /// Summarizes days taken, best-earning city, total customers served, and the game's UN SDG 3/8/12 impact.
    /// Allows continuing in Endless mode or returning to the Main Menu.
    /// </summary>
    public class VictoryStoryUI : MonoBehaviour
    {
        static VictoryStoryUI active;

        Button continueBtn;
        Button menuBtn;
        Text titleText;
        Text tierBadgeText;
        Text storyText;
        Text statsText;
        Text sdgText;

        public static bool IsOpen => active != null && active.gameObject.activeInHierarchy;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => active = null;

        public static void Show(
            int daysTaken,
            int balance,
            string bestCityName,
            int bestCityProfit,
            int totalBoxesSold,
            int totalPiecesSold,
            float avgHygieneScore)
        {
            if (active == null)
                active = BuildOverlay();

            if (active == null) return;

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            string cashFormatted = CurrencyFormatter.FormatFull(balance);
            string tierCode;
            string tierTitle;
            string epilogue;

            if (daysTaken <= 3 && avgHygieneScore >= 80f)
            {
                tierCode = "TIER S";
                tierTitle = "SULTAN KOREAN FRIED CHICKEN";
                epilogue =
                    $"REKOR {daysTaken} HARI! Berawal dari modal Rp600rb & truk tua Mama, Althaf resmi jadi Jutawan Muda Ayam Korea " +
                    $"setelah menjual {totalBoxesSold} box ({totalPiecesSold} potong) ayam super higienis! " +
                    "Antrean mengular dari Jogja sampai Surabaya—kerajaan bisnis Althaf resmi dimulai!";
            }
            else if (daysTaken <= 4)
            {
                tierCode = "TIER A";
                tierTitle = "BOS FOOD TRUCK JAWA";
                epilogue =
                    $"Luar biasa! Dalam {daysTaken} hari keliling Pulau Jawa, Althaf resmi jadi Jutawan dengan saldo {cashFormatted} " +
                    $"setelah menjual {totalBoxesSold} box ({totalPiecesSold} potong) Korean Fried Chicken. " +
                    "Resep Althaf mulai viral dan siap naik kelas!";
            }
            else
            {
                tierCode = "TIER B";
                tierTitle = "JUTAWAN RINTISAN";
                epilogue =
                    $"Tepat di hari terakhir! Althaf resmi jadi Jutawan Muda setelah menjual {totalBoxesSold} box ({totalPiecesSold} potong) " +
                    "Korean Fried Chicken. Mama puas, kunci truk resmi jadi milik Althaf, dan bisnis siap melaju lebih jauh!";
            }

            if (active.titleText != null)
                active.titleText.text = $"{tierCode} — {tierTitle}!";

            if (active.storyText != null)
                active.storyText.text = epilogue;

            string bestLine = !string.IsNullOrEmpty(bestCityName)
                ? $"{bestCityName} ({CurrencyFormatter.FormatSignedFull(bestCityProfit)})"
                : "Yogyakarta";

            if (active.statsText != null)
            {
                active.statsText.text =
                    $"Hari Ditempuh      : {daysTaken} / {GameManager.MaxChallengeDays} hari\n" +
                    $"Saldo Akhir        : {cashFormatted} / {CurrencyFormatter.FormatFull(GameManager.VictoryTargetCash)}\n" +
                    $"Total Terjual      : {totalBoxesSold} box ({totalPiecesSold} potong ayam)\n" +
                    $"Rata-rata Hygiene  : {Mathf.RoundToInt(avgHygieneScore)}%   •   Kota Terbaik: {bestLine}";
            }

            if (active.sdgText != null)
            {
                active.sdgText.text =
                    $"SDG 3 (Kesehatan): Kebersihan dapur rata-rata {Mathf.RoundToInt(avgHygieneScore)}% — ayam goreng aman & higienis.\n" +
                    "SDG 8 (Ekonomi UMKM): Dari modal Rp600rb tembus Rp1,5jt lewat riset pasar lintas kota.\n" +
                    "SDG 12 (Kurangi Limbah): Stok kulkas terjaga & kardus dikelola agar bahan tidak mubazir.";
            }

            active.gameObject.SetActive(true);
            active.transform.SetAsLastSibling();
            if (active.continueBtn != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(active.continueBtn.gameObject);
        }

        void OnContinueEndless()
        {
            GameEvents.RaisePlaySfx("click");
            gameObject.SetActive(false);
            if (Application.CanStreamedLevelBeLoaded("MapSelect"))
                GameManager.OpenMapSelect(isNewGame: false);
            else
                GameManager.Instance?.StartNextDay();
        }

        void OnBackToMenu()
        {
            GameEvents.RaisePlaySfx("click");
            gameObject.SetActive(false);
            GameManager.Instance?.ReturnToMainMenu();
        }

        static VictoryStoryUI BuildOverlay()
        {
            var canvasGo = new GameObject("VictoryStoryCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 40;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var comp = canvasGo.AddComponent<VictoryStoryUI>();

            Font displayFont = FindFont("Fredoka");
            Font bodyFont    = FindFont("Nunito");
            Color ink        = new Color(0.13f, 0.07f, 0.05f, 1f);
            Color paper      = new Color(1f, 0.96f, 0.87f, 1f);
            Color red        = new Color(0.85f, 0.22f, 0.12f, 1f);
            Color gold       = new Color(0.94f, 0.64f, 0.13f, 1f);
            Color green      = new Color(0.18f, 0.60f, 0.30f, 1f);
            Color sdgBg      = new Color(0.93f, 0.96f, 0.91f, 1f);

            // Backdrop
            var bg = new GameObject("Backdrop", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(canvasGo.transform, false);
            Stretch(bg.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);
            bg.GetComponent<Image>().color = new Color(0.08f, 0.04f, 0.03f, 0.86f);

            // Card
            var card = new GameObject("VictoryCard", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(bg.transform, false);
            var crt = card.GetComponent<RectTransform>();
            crt.anchorMin = crt.anchorMax = crt.pivot = new Vector2(0.5f, 0.5f);
            crt.sizeDelta = new Vector2(780f, 680f);
            card.GetComponent<Image>().color = paper;
            var outline = card.AddComponent<Outline>();
            outline.effectColor = ink;
            outline.effectDistance = new Vector2(4f, -4f);

            // Header bar
            var header = new GameObject("Header", typeof(RectTransform), typeof(Image));
            header.transform.SetParent(card.transform, false);
            header.GetComponent<Image>().color = green;
            var hrt = header.GetComponent<RectTransform>();
            hrt.anchorMin = new Vector2(0f, 1f);
            hrt.anchorMax = new Vector2(1f, 1f);
            hrt.pivot = new Vector2(0.5f, 1f);
            hrt.anchoredPosition = Vector2.zero;
            hrt.sizeDelta = new Vector2(0f, 76f);

            comp.titleText = MakeText(header.transform, "Title", "ALTHAF RESMI JADI JUTAWAN!", displayFont, 28, TextAnchor.MiddleCenter, paper);
            Stretch(comp.titleText.rectTransform, 16f, 0f, -16f, 0f);

            // Dynamic 3-Tier Epilogue
            comp.storyText = MakeText(card.transform, "Story", "", bodyFont, 19, TextAnchor.UpperLeft, ink);
            comp.storyText.lineSpacing = 1.24f;
            SetTopBox(comp.storyText.rectTransform, 40f, -92f, -40f, 118f);

            // Stats box
            comp.statsText = MakeText(card.transform, "Stats", "", bodyFont, 20, TextAnchor.UpperLeft, ink);
            comp.statsText.lineSpacing = 1.30f;
            SetTopBox(comp.statsText.rectTransform, 40f, -214f, -40f, 140f);

            // SDG impact box
            var sdgBox = new GameObject("SDGBox", typeof(RectTransform), typeof(Image));
            sdgBox.transform.SetParent(card.transform, false);
            sdgBox.GetComponent<Image>().color = sdgBg;
            var srt = sdgBox.GetComponent<RectTransform>();
            srt.anchorMin = new Vector2(0f, 1f);
            srt.anchorMax = new Vector2(1f, 1f);
            srt.pivot = new Vector2(0.5f, 1f);
            srt.offsetMin = new Vector2(36f, -545f);
            srt.offsetMax = new Vector2(-36f, -365f);
            var sdgOut = sdgBox.AddComponent<Outline>();
            sdgOut.effectColor = new Color(0.18f, 0.50f, 0.28f, 0.55f);
            sdgOut.effectDistance = new Vector2(2f, -2f);

            var sdgHead = MakeText(sdgBox.transform, "SDGHeading", "DAMPAK SDG YANG KAMU CAPAI", displayFont, 18, TextAnchor.UpperLeft, green);
            SetTopBox(sdgHead.rectTransform, 18f, -14f, -18f, 28f);

            comp.sdgText = MakeText(sdgBox.transform, "SDGBody", "", bodyFont, 17, TextAnchor.UpperLeft, ink);
            comp.sdgText.lineSpacing = 1.24f;
            SetTopBox(comp.sdgText.rectTransform, 18f, -46f, -18f, 126f);

            // Buttons
            comp.continueBtn = MakeButton(card.transform, "ContinueEndlessBtn", "EKSPANSI KELILING JAWA", displayFont, red, paper, new Vector2(-148f, 44f), new Vector2(300f, 64f));
            comp.continueBtn.onClick.AddListener(comp.OnContinueEndless);

            comp.menuBtn = MakeButton(card.transform, "VictoryMenuBtn", "MENU UTAMA", displayFont, gold, ink, new Vector2(158f, 44f), new Vector2(240f, 64f));
            comp.menuBtn.onClick.AddListener(comp.OnBackToMenu);

            return comp;
        }

        static Text MakeText(Transform parent, string name, string content, Font font, int size, TextAnchor align, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.alignment = align;
            t.color = color;
            t.text = content;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        static Button MakeButton(Transform parent, string name, string label, Font font, Color bgCol, Color txtCol, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.GetComponent<Image>();
            img.color = bgCol;
            var o = go.AddComponent<Outline>();
            o.effectColor = new Color(0.13f, 0.07f, 0.05f, 1f);
            o.effectDistance = new Vector2(3f, -3f);

            var lbl = MakeText(go.transform, "Label", label, font, 21, TextAnchor.MiddleCenter, txtCol);
            Stretch(lbl.rectTransform, 8f, 0f, -8f, 0f);
            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            return btn;
        }

        static Font FindFont(string hint)
        {
            foreach (var t in FindObjectsByType<Text>())
                if (t != null && t.font != null && t.font.name.IndexOf(hint, System.StringComparison.OrdinalIgnoreCase) >= 0)
                    return t.font;
            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        static void SetTopBox(RectTransform rt, float left, float topOffset, float right, float height)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.offsetMin = new Vector2(left, topOffset - height);
            rt.offsetMax = new Vector2(right, topOffset);
        }

        static void Stretch(RectTransform rt, float l, float b, float r, float t)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(l, b);
            rt.offsetMax = new Vector2(r, t);
        }
    }
}
