using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace FoodTruckHustle
{
    public struct StoryBeat
    {
        public string speaker;
        public string text;
        public Color accentColor;
        public float holdSeconds;

        public StoryBeat(string speaker, string text, Color accentColor, float holdSeconds = 5.5f)
        {
            this.speaker = speaker;
            this.text = text;
            this.accentColor = accentColor;
            this.holdSeconds = holdSeconds;
        }
    }

    /// <summary>
    /// Minecraft Story Mode-style bottom narrative subtitle bar.
    /// Tells the story of a young chef who started a Korean fried chicken food truck using an old truck
    /// to pay for their sick mother's treatment, traveling city-to-city to discover where sales &amp; profit peak.
    /// Non-blocking so players can cook/drive while reading, with Space to skip/advance.
    /// </summary>
    public class StorySubtitleController : MonoBehaviour
    {
        public static StorySubtitleController Instance { get; private set; }

        static readonly HashSet<string> triggeredMilestones = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        static readonly Color GoldAccent   = new Color(0.96f, 0.72f, 0.16f, 1f);
        static readonly Color RedAccent    = new Color(0.88f, 0.25f, 0.15f, 1f);
        static readonly Color MomAccent    = new Color(1.00f, 0.62f, 0.56f, 1f);
        static readonly Color GreenAccent  = new Color(0.28f, 0.80f, 0.45f, 1f);

        const float CharsPerSecond = 44f;

        readonly Queue<StoryBeat> queue = new Queue<StoryBeat>();

        GameObject boxRoot;
        RectTransform boxRect;
        Image accentBar;
        Text speakerText;
        Text bodyText;
        Text hintText;
        Image timerBarFill;
        CanvasGroup canvasGroup;

        bool hasActiveBeat;
        StoryBeat currentBeat;
        float typeTimer;
        float holdTimer;
        bool finishedTyping;
        int lastVisibleChars = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Instance = null;
            triggeredMilestones.Clear();
        }

        public static void ResetStoryForNewGame()
        {
            triggeredMilestones.Clear();
            if (Instance != null) Instance.ClearQueue();
        }

        public static StorySubtitleController EnsureInstance()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("StorySubtitleSystem");
            return go.AddComponent<StorySubtitleController>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            BuildUI();
            if (boxRoot != null) boxRoot.SetActive(false);
        }

        void OnEnable()
        {
            GameEvents.OnGameStateChanged += HandleGameStateChanged;
            GameEvents.OnOrderCompleted += HandleOrderCompleted;
            GameEvents.OnMoneyChanged += HandleMoneyChanged;
            GameEvents.OnTruckCleanlinessChanged += HandleTruckCleaned;
        }

        void OnDisable()
        {
            GameEvents.OnGameStateChanged -= HandleGameStateChanged;
            GameEvents.OnOrderCompleted -= HandleOrderCompleted;
            GameEvents.OnMoneyChanged -= HandleMoneyChanged;
            GameEvents.OnTruckCleanlinessChanged -= HandleTruckCleaned;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            // Hide story box on MainMenu, DayFailed, Victory, Breaking News Easter Egg, or while Phone/HowToPlay modal is open
            bool modalBlocking = HowToPlayModalUI.IsOpen || VictoryStoryUI.IsOpen || AlthafGorengEasterEggUI.IsOpen || (SupplierUIController.Instance != null && SupplierUIController.Instance.IsOpen);
            if (modalBlocking || (GameManager.Instance != null && (GameManager.Instance.CurrentState == GameState.MainMenu || GameManager.Instance.CurrentState == GameState.DayFailed)))
            {
                if (boxRoot != null && boxRoot.activeSelf)
                    boxRoot.SetActive(false);
                return;
            }

            if (!hasActiveBeat)
            {
                if (queue.Count > 0)
                    BeginBeat(queue.Dequeue());
                return;
            }

            if (boxRoot != null && !boxRoot.activeSelf)
                boxRoot.SetActive(true);

            // Fade in smoothly
            if (canvasGroup != null && canvasGroup.alpha < 1f)
                canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, 1f, Time.unscaledDeltaTime * 5f);

            // Space advances/skips the current subtitle line (only when not on MapSelect where Space confirms city)
            bool allowSpaceSkip = GameManager.Instance != null
                && (GameManager.Instance.CurrentState == GameState.Prep || GameManager.Instance.CurrentState == GameState.Open || GameManager.Instance.CurrentState == GameState.DayEnd)
                && !HowToPlayModalUI.IsOpen
                && (SupplierUIController.Instance == null || !SupplierUIController.Instance.IsOpen);

            if (allowSpaceSkip && Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
            {
                if (!finishedTyping)
                {
                    FinishTypingNow();
                    return;
                }
                AdvanceOrHide();
                return;
            }

            if (!finishedTyping)
            {
                typeTimer += Time.unscaledDeltaTime * CharsPerSecond;
                int visible = Mathf.Min(currentBeat.text.Length, Mathf.FloorToInt(typeTimer));
                if (visible != lastVisibleChars)
                {
                    lastVisibleChars = visible;
                    if (bodyText != null)
                        bodyText.text = currentBeat.text.Substring(0, visible);
                }

                if (visible >= currentBeat.text.Length)
                    FinishTypingNow();
            }
            else
            {
                holdTimer -= Time.unscaledDeltaTime;
                if (timerBarFill != null && currentBeat.holdSeconds > 0.01f)
                    timerBarFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(holdTimer / currentBeat.holdSeconds), 0f);

                if (holdTimer <= 0f)
                    AdvanceOrHide();
            }
        }

        // --- Story Trigger API ---

        static readonly string[] MorningChats =
        {
            "Mama: Modal Rp600rb & kunci truk udah Mama kasih ya, Thaf. 5 hari harus tembus Rp1,5jt!",
            "Althaf: Bosen nih di tempat yang sama, coba cek Riwayat Kota atau tes ombak ke kota lain ah!",
            "Mama: Udah hari ke-3 nih Thaf! Gimana omzetnya? Jangan lupa jaga kebersihan dapur & stok kulkas!",
            "Althaf: Tinggal 2 hari lagi! Saatnya gas ke kota yang paling cuan dan manfaatin upgrade!",
            "Mama: HARI TERAKHIR, Thaf! Jam 17:00 sore ini Mama cek saldomu. Semangat jadi jutawan!"
        };

        public static string GetMorningChatForDay(int dayNumber)
        {
            int idx = Mathf.Clamp(dayNumber - 1, 0, MorningChats.Length - 1);
            return MorningChats[idx];
        }

        public void TriggerMapSelectIntro()
        {
            int day = GameManager.PendingDisplayDay;
            string key = $"map_chat_day_{day}";
            if (!TryMarkMilestone(key)) return;

            string chat = GetMorningChatForDay(day);
            bool isMama = chat.StartsWith("Mama:");
            string speaker = isMama ? "Mama" : "Althaf";
            string body = chat.Substring(chat.IndexOf(':') + 1).Trim();
            Enqueue(new StoryBeat(speaker, body, isMama ? MomAccent : GoldAccent, 5.8f));
        }

        public void TriggerDayOpening(int dayNumber, DistrictOption district)
        {
            string dayKey = $"day_chat_{dayNumber}";
            if (TryMarkMilestone(dayKey))
            {
                string chat = GetMorningChatForDay(dayNumber);
                bool isMama = chat.StartsWith("Mama:");
                string speaker = isMama ? "Mama" : "Althaf";
                string body = chat.Substring(chat.IndexOf(':') + 1).Trim();
                Enqueue(new StoryBeat(speaker, body, isMama ? MomAccent : GoldAccent, 5.2f));
            }

            string cityId = string.IsNullOrEmpty(district.districtId) ? "default" : district.districtId;
            bool alreadyVisitedCity = HasPriorCityVisit(cityId);
            string cityKey = "city_" + cityId;
            if (!alreadyVisitedCity && TryMarkMilestone(cityKey))
            {
                string cityLine = cityId.ToLowerInvariant() switch
                {
                    "yogyakarta" => dayNumber <= 1
                        ? "Mulai dari Jogja dulu, sewa tempatnya gratis. Kita tes ombak menu apa yang paling laris di sini."
                        : "Mampir ke Jogja — sewa tempatnya gratis, cocok buat jaga margin dan cari untung aman.",
                    "bandung"    => "Sampai di Bandung. Suasananya beda, cek pesanan pembeli dan bandingkan labanya nanti malam.",
                    "jakarta"    => "Jakarta ramai banget dan pembelinya buru-buru. Kita lihat omzetnya nutup sewa Rp65rb atau nggak.",
                    "surabaya"   => "Sewa di Surabaya Rp95rb, paling mahal. Harus teliti lihat omzet dan laba bersih di Riwayat Kota.",
                    _            => $"Hari ke-{dayNumber} di {district.displayName}. Amati pesanan pembeli biar tahu strategi terbaik."
                };
                Enqueue(new StoryBeat(district.displayName, cityLine, GoldAccent, 5.2f));
            }
        }

        static bool HasPriorCityVisit(string cityId)
        {
            if (GameManager.Instance == null || string.IsNullOrEmpty(cityId)) return false;
            var records = GameManager.Instance.ExportCityRecords();
            if (records == null) return false;
            for (int i = 0; i < records.Length; i++)
            {
                if (string.Equals(records[i].cityId, cityId, StringComparison.OrdinalIgnoreCase) && records[i].visits > 0)
                    return true;
            }
            return false;
        }

        void HandleOrderCompleted(OrderEventData _)
        {
            if (TryMarkMilestone("first_sale"))
            {
                Enqueue(new StoryBeat("Althaf",
                    "Akhirnya pecah telur! Pembeli pertama doyan resep rahasiaku, gas menuju Rp1,5jt!",
                    GreenAccent, 4.8f));
            }
        }

        void HandleTruckCleaned(bool isClean)
        {
            if (!isClean) return;
            if (TryMarkMilestone("truck_cleaned"))
            {
                Enqueue(new StoryBeat("Althaf",
                    "Truk tua Mama udah kinclong lagi! Pembeli makin betah dan tip naik Rp5.000/order.",
                    GoldAccent, 4.8f));
            }
        }

        void HandleMoneyChanged(int total)
        {
            if (GameManager.Instance == null || (GameManager.Instance.CurrentState != GameState.Prep && GameManager.Instance.CurrentState != GameState.Open))
                return;

            if (total >= 1000000 && TryMarkMilestone("milestone_1m"))
            {
                Enqueue(new StoryBeat("Mama",
                    "\"Wah udah tembus Rp1 juta nih, Thaf! Sedikit lagi resmi jadi Jutawan Ayam Korea!\"",
                    MomAccent, 5.6f));
            }
            else if (total >= GameManager.VictoryTargetCash && TryMarkMilestone("milestone_1500k"))
            {
                Enqueue(new StoryBeat("Althaf",
                    "YES! Saldo tembus Rp1.500.000! Truk tua aman dan Althaf resmi jadi Jutawan Muda Ayam Korea!",
                    GreenAccent, 5.6f));
            }
        }

        void HandleGameStateChanged(GameState state)
        {
            if (state == GameState.DayEnd && TryMarkMilestone("first_day_win"))
            {
                Enqueue(new StoryBeat("Catatan",
                    "Hari pertama beres. Besok coba pindah kota lain di peta buat bandingin mana yang paling untung.",
                    GoldAccent, 5.2f));
            }
        }

        public void Enqueue(params StoryBeat[] beats)
        {
            if (beats == null) return;
            foreach (var b in beats)
            {
                if (!string.IsNullOrEmpty(b.text))
                    queue.Enqueue(b);
            }
        }

        public void ClearQueue()
        {
            queue.Clear();
            hasActiveBeat = false;
            if (boxRoot != null) boxRoot.SetActive(false);
        }

        static bool TryMarkMilestone(string key) => triggeredMilestones.Add(key);

        void BeginBeat(StoryBeat beat)
        {
            currentBeat = beat;
            hasActiveBeat = true;
            finishedTyping = false;
            typeTimer = 0f;
            holdTimer = Mathf.Max(2.5f, beat.holdSeconds);
            lastVisibleChars = -1;

            if (accentBar != null) accentBar.color = beat.accentColor;
            if (speakerText != null)
            {
                speakerText.text = beat.speaker;
                speakerText.color = beat.accentColor;
            }
            if (bodyText != null) bodyText.text = string.Empty;
            if (timerBarFill != null)
            {
                timerBarFill.color = beat.accentColor;
                timerBarFill.rectTransform.anchorMax = new Vector2(1f, 0f);
            }
            if (hintText != null)
            {
                bool inGameplay = GameManager.Instance != null;
                hintText.text = inGameplay ? "[Spasi] Lanjut ▶" : "";
            }
            if (canvasGroup != null) canvasGroup.alpha = 0f;
            if (boxRoot != null) boxRoot.SetActive(true);
        }

        void FinishTypingNow()
        {
            finishedTyping = true;
            lastVisibleChars = currentBeat.text.Length;
            if (bodyText != null) bodyText.text = currentBeat.text;
        }

        void AdvanceOrHide()
        {
            if (queue.Count > 0)
            {
                BeginBeat(queue.Dequeue());
            }
            else
            {
                hasActiveBeat = false;
                if (boxRoot != null) boxRoot.SetActive(false);
            }
        }

        void BuildUI()
        {
            // Dedicated overlay canvas so it renders cleanly in both Test_FullGame and MapSelect
            var canvasGo = new GameObject("StorySubtitleCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);

            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 25;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // Inherit crisp Nunito/Fredoka from the scene UI (never blurry PixelifySans or default Arial!)
            Font bodyFont = FindSceneFont("Nunito") ?? FindSceneFont("Fredoka");
            Font displayFont = FindSceneFont("Fredoka") ?? bodyFont;

            boxRoot = new GameObject("SubtitleBox", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            boxRoot.transform.SetParent(canvasGo.transform, false);
            canvasGroup = boxRoot.GetComponent<CanvasGroup>();
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;

            boxRect = boxRoot.GetComponent<RectTransform>();
            boxRect.anchorMin = new Vector2(0.5f, 0f);
            boxRect.anchorMax = new Vector2(0.5f, 0f);
            boxRect.pivot = new Vector2(0.5f, 0f);
            // Sits cleanly above FeedbackToast / MapSelect bottom bar and well below PromptBox!
            boxRect.anchoredPosition = new Vector2(0f, 98f);
            boxRect.sizeDelta = new Vector2(1020f, 124f);

            var bgImg = boxRoot.GetComponent<Image>();
            bgImg.color = new Color(0.09f, 0.05f, 0.04f, 0.92f);
            bgImg.raycastTarget = false;

            var outline = boxRoot.AddComponent<Outline>();
            outline.effectColor = new Color(0.14f, 0.08f, 0.05f, 1f);
            outline.effectDistance = new Vector2(3f, -3f);

            var shadow = boxRoot.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.55f);
            shadow.effectDistance = new Vector2(0f, -6f);

            // Left Story-Mode Accent Strip
            var accentGo = new GameObject("AccentBar", typeof(RectTransform), typeof(Image));
            accentGo.transform.SetParent(boxRoot.transform, false);
            accentBar = accentGo.GetComponent<Image>();
            accentBar.color = GoldAccent;
            accentBar.raycastTarget = false;
            var art = accentBar.rectTransform;
            art.anchorMin = new Vector2(0f, 0f);
            art.anchorMax = new Vector2(0f, 1f);
            art.pivot = new Vector2(0f, 0.5f);
            art.anchoredPosition = Vector2.zero;
            art.sizeDelta = new Vector2(10f, 0f);

            // Speaker Header Tag
            var spkGo = new GameObject("SpeakerTag", typeof(RectTransform), typeof(Text));
            spkGo.transform.SetParent(boxRoot.transform, false);
            speakerText = spkGo.GetComponent<Text>();
            speakerText.font = displayFont;
            speakerText.fontSize = 19;
            speakerText.fontStyle = FontStyle.Normal;
            speakerText.alignment = TextAnchor.MiddleLeft;
            speakerText.color = GoldAccent;
            speakerText.raycastTarget = false;
            var srt = speakerText.rectTransform;
            srt.anchorMin = new Vector2(0f, 1f);
            srt.anchorMax = new Vector2(0.75f, 1f);
            srt.pivot = new Vector2(0f, 1f);
            srt.offsetMin = new Vector2(28f, -34f);
            srt.offsetMax = new Vector2(0f, -8f);

            // Skip Hint (top-right inside subtitle bar)
            var hintGo = new GameObject("SkipHint", typeof(RectTransform), typeof(Text));
            hintGo.transform.SetParent(boxRoot.transform, false);
            hintText = hintGo.GetComponent<Text>();
            hintText.font = bodyFont;
            hintText.fontSize = 16;
            hintText.fontStyle = FontStyle.Normal;
            hintText.alignment = TextAnchor.MiddleRight;
            hintText.color = new Color(0.80f, 0.72f, 0.62f, 0.85f);
            hintText.raycastTarget = false;
            var hrt = hintText.rectTransform;
            hrt.anchorMin = new Vector2(0.72f, 1f);
            hrt.anchorMax = new Vector2(1f, 1f);
            hrt.pivot = new Vector2(1f, 1f);
            hrt.offsetMin = new Vector2(0f, -34f);
            hrt.offsetMax = new Vector2(-22f, -8f);

            // Subtitle Narrative Body
            var bodyGo = new GameObject("SubtitleBody", typeof(RectTransform), typeof(Text));
            bodyGo.transform.SetParent(boxRoot.transform, false);
            bodyText = bodyGo.GetComponent<Text>();
            bodyText.font = bodyFont;
            bodyText.fontSize = 24;
            bodyText.fontStyle = FontStyle.Normal;
            bodyText.lineSpacing = 1.18f;
            bodyText.alignment = TextAnchor.UpperLeft;
            bodyText.color = new Color(1f, 0.96f, 0.89f, 1f);
            bodyText.raycastTarget = false;
            var brt = bodyText.rectTransform;
            brt.anchorMin = new Vector2(0f, 0f);
            brt.anchorMax = new Vector2(1f, 1f);
            brt.offsetMin = new Vector2(28f, 14f);
            brt.offsetMax = new Vector2(-24f, -38f);

            // Subtle countdown progress bar along the bottom edge (anchor-driven, works with no sprite)
            var barGo = new GameObject("TimerBar", typeof(RectTransform), typeof(Image));
            barGo.transform.SetParent(boxRoot.transform, false);
            timerBarFill = barGo.GetComponent<Image>();
            timerBarFill.color = GoldAccent;
            timerBarFill.raycastTarget = false;
            var trt = timerBarFill.rectTransform;
            trt.anchorMin = new Vector2(0f, 0f);
            trt.anchorMax = new Vector2(1f, 0f);
            trt.pivot = new Vector2(0f, 0f);
            trt.offsetMin = new Vector2(10f, 0f);
            trt.offsetMax = new Vector2(0f, 4f);
        }

        static Font FindSceneFont(string preferredName)
        {
            foreach (var txt in FindObjectsByType<Text>())
            {
                if (txt != null && txt.font != null && txt.font.name.IndexOf(preferredName, StringComparison.OrdinalIgnoreCase) >= 0)
                    return txt.font;
            }
            foreach (var txt in FindObjectsByType<Text>())
            {
                if (txt != null && txt.font != null)
                    return txt.font;
            }
            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }
    }
}
