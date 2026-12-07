using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace FoodTruckHustle
{
    /// <summary>
    /// Expressive cozy-cooking In-Game HUD:
    /// - Top-Left: Wallet + floating +/-$ popup, Clock + Sun-to-Sunset shift progress bar, OPEN/PREP badge
    /// - Top-Center: Hanging Kitchen Order Rail with recipe ingredients, price ribbon, and urgency pulse
    /// - Top-Right: Hygiene meter with live S/A/B/C/D grade badge + Truck cleanliness bonus indicator
    /// - Center: Crosshair ring + contextual [E] prompt + hold progress bar
    /// - Bottom-Left: Subtle keycap shortcut hints | Bottom-Center: Feedback & visual audio cue toast
    /// </summary>
    public class HUDController : MonoBehaviour
    {
        public static HUDController Instance { get; private set; }

        [Header("Safe Zone & Scaling")]
        [SerializeField] RectTransform safeZoneRoot;

        [Header("Top-Left (Cash, Popup & Shift Progress)")]
        [SerializeField] Text moneyText;
        [SerializeField] Text moneyDeltaText;
        [SerializeField] Text clockText;
        [SerializeField] Text phaseText;
        [SerializeField] Image dayProgressFill;

        [Header("Top-Right (Hygiene, Grade & Truck)")]
        [SerializeField] Text hygieneText;
        [SerializeField] Text hygieneGradeText;
        [SerializeField] Image hygieneFill;
        [SerializeField] Text truckStatusText;

        [Header("Crosshair & Interaction")]
        [SerializeField] Text promptText;
        [SerializeField] GameObject promptContainer;
        [SerializeField] Image holdProgressFill;

        [Header("Top-Center Order Rail Ticket")]
        [SerializeField] GameObject orderCardContainer;
        [SerializeField] Text orderTitleText;
        [SerializeField] Text orderSubText;
        [SerializeField] Text orderRecipeHintText;
        [SerializeField] Image orderPatienceFill;

        [Header("Feedback & Audio Cue Toast")]
        [SerializeField] GameObject feedbackContainer;
        [SerializeField] Text feedbackText;

        string currentClock = "11:00";
        GameObject dayBanner;
        int bannerDay;
        float lastHygieneScore = 100f;
        int lastMoney = -1;
        float moneyPopupTimer;
        string activeFeedbackMsg;
        float feedbackTimer;
        bool colorblindMode;
        float hudScale = 1f;
        Image crosshairImage;
        Vector3 crosshairBaseScale = Vector3.one;
        Color crosshairBaseColor = Color.white;
        bool interactTargetActive;
        GameObject streakBadge;
        Text streakBadgeText;
        int lastDisplayedStreak;
        GameObject closingBanner;
        Image closingBannerBg;
        Text closingBannerText;
        Coroutine closingBannerRoutine;
        float currentTime01;
        bool showedOneHourBanner;
        bool showedHalfHourBanner;
        bool orderCardLayoutNormalized;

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
            GameObject fbBox, Text fbText,
            Image dayFill = null, Text moneyDelta = null, Text hygGrade = null, Text recipeHint = null)
        {
            safeZoneRoot = safeZone;
            moneyText = money;
            moneyDeltaText = moneyDelta;
            clockText = clock;
            phaseText = phase;
            dayProgressFill = dayFill;
            hygieneText = hygiene;
            hygieneGradeText = hygGrade;
            hygieneFill = hygFill;
            truckStatusText = truckStatus;
            promptContainer = promptBox;
            promptText = prompt;
            holdProgressFill = holdFill;
            orderCardContainer = orderBox;
            orderTitleText = orderTitle;
            orderSubText = orderSub;
            orderRecipeHintText = recipeHint;
            orderPatienceFill = patienceFill;
            feedbackContainer = fbBox;
            feedbackText = fbText;
        }

        static Sprite runtimeBarFillSprite;

        void Awake()
        {
            Instance = this;
            EnsureEdgeToEdgeBar(dayProgressFill);
            EnsureEdgeToEdgeBar(hygieneFill);
            EnsureEdgeToEdgeBar(orderPatienceFill);
            EnsureEdgeToEdgeBar(holdProgressFill);
        }

        static void EnsureEdgeToEdgeBar(Image fill)
        {
            if (fill == null) return;

            if (fill.sprite == null || fill.sprite.name == "UISprite")
                fill.sprite = GetOrCreateBarFillSprite();

            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = (int)Image.OriginHorizontal.Left;

            var rt = fill.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(3f, 2f);
            rt.offsetMax = new Vector2(-3f, -2f);

            var parent = fill.transform.parent;
            if (parent != null && parent.GetComponent<Image>() != null && parent.GetComponent<Mask>() == null)
            {
                var mask = parent.gameObject.AddComponent<Mask>();
                mask.showMaskGraphic = true;
            }
        }

        static Sprite GetOrCreateBarFillSprite()
        {
            if (runtimeBarFillSprite != null) return runtimeBarFillSprite;
            const int w = 4, h = 32;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < h; y++)
            {
                float k = (float)y / (h - 1);
                float shade = k > 0.68f ? 1.0f : (k < 0.22f ? 0.84f : 0.94f);
                var col = new Color(shade, shade, shade, 1f);
                for (int x = 0; x < w; x++) tex.SetPixel(x, y, col);
            }
            tex.Apply();
            runtimeBarFillSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
            runtimeBarFillSprite.name = "RuntimeBarFill";
            return runtimeBarFillSprite;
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
            GameEvents.OnHygieneDelta += HandleHygieneDeltaReason;
            GameEvents.OnTruckCleanlinessChanged += HandleTruckCleanlinessChanged;
            GameEvents.OnInteractPromptChanged += HandleInteractPromptChanged;
            GameEvents.OnOrderCreated += HandleOrderCreatedVisualCue;
            HandHygiene.Changed += HandleHandHygieneChanged;
            KitchenFeedback.Message += HandleKitchenFeedback;

            // The HUD is hidden between days, so it missed every event raised meanwhile.
            RefreshFromManagers();
        }

        void OnDisable()
        {
            GameEvents.OnMoneyChanged -= HandleMoneyChanged;
            GameEvents.OnTimeOfDayChanged -= HandleTimeOfDayChanged;
            GameEvents.OnGameStateChanged -= HandleGameStateChanged;
            GameEvents.OnHygieneChanged -= HandleHygieneChanged;
            GameEvents.OnHygieneDelta -= HandleHygieneDeltaReason;
            GameEvents.OnTruckCleanlinessChanged -= HandleTruckCleanlinessChanged;
            GameEvents.OnInteractPromptChanged -= HandleInteractPromptChanged;
            GameEvents.OnOrderCreated -= HandleOrderCreatedVisualCue;
            HandHygiene.Changed -= HandleHandHygieneChanged;
            KitchenFeedback.Message -= HandleKitchenFeedback;
            bannerDay = 0;
            if (dayBanner != null) dayBanner.SetActive(false);
            ClearTransientOverlays();
        }

        void RefreshFromManagers()
        {
            if (EconomyManager.Instance != null)
            {
                lastMoney = EconomyManager.Instance.Balance;
                if (moneyText != null) moneyText.text = CurrencyFormatter.FormatCompact(lastMoney);
            }
            if (HygieneManager.Instance != null)
            {
                HandleHygieneChanged(HygieneManager.Instance.HygieneScore);
                HandleTruckCleanlinessChanged(HygieneManager.Instance.IsTruckClean);
            }
            RefreshDirtyHandsBadge(HandHygiene.Dirty);
            if (GameManager.Instance != null) HandleGameStateChanged(GameManager.Instance.CurrentState);
        }

        void Start()
        {
            if (moneyDeltaText != null) moneyDeltaText.gameObject.SetActive(false);
            FitMoneyTextInsideTile();
            RefreshFromManagers();
            HandleTimeOfDayChanged(0f, "11:00");
            HandleInteractPromptChanged(string.Empty, 0f);
            PositionOrderCardClearOfWindow();
        }

        void FitMoneyTextInsideTile()
        {
            if (moneyText == null) return;
            // Rupiah strings (e.g. "Rp545,1rb", "Rp1,25jt") are wider than old "$500" strings.
            // Enable BestFit with Wrap so Unity shrinks font size to stay strictly inside CashTag's cream box.
            moneyText.horizontalOverflow = HorizontalWrapMode.Wrap;
            moneyText.verticalOverflow = VerticalWrapMode.Truncate;
            moneyText.resizeTextForBestFit = true;
            moneyText.resizeTextMinSize = 18;
            moneyText.resizeTextMaxSize = 36;
            var rt = moneyText.rectTransform;
            if (rt != null)
            {
                rt.offsetMax = new Vector2(Mathf.Min(rt.offsetMax.x, -14f), rt.offsetMax.y);
            }
        }

        void PositionOrderCardClearOfWindow()
        {
            if (orderCardContainer == null) return;
            var rt = orderCardContainer.GetComponent<RectTransform>();
            if (rt == null) return;

            // Default prefab places the order card at top-center (0.5, 1.0), which overlaps the customer's head
            // through the serving window. Dock it cleanly at top-left under the Cash/Clock pills instead.
            if (Mathf.Approximately(rt.anchorMin.x, 0.5f) && Mathf.Approximately(rt.anchorMax.x, 0.5f))
            {
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 1f);
                rt.anchoredPosition = new Vector2(0f, -104f);
            }
        }

        void Update()
        {
            RefreshActiveOrder();
            RefreshFeedbackToast();
            TickMoneyPopup();
            TickDayUrgencyPulse();
            TickCrosshairJuice();
            RefreshStreakBadge();
        }

        void RefreshStreakBadge()
        {
            int streak = OrderManager.Instance != null ? OrderManager.Instance.CurrentStreak : 0;
            if (streak < 2)
            {
                if (streakBadge != null && streakBadge.activeSelf) streakBadge.SetActive(false);
                lastDisplayedStreak = streak;
                return;
            }

            if (streakBadge == null)
            {
                streakBadge = new GameObject("StreakBadge", typeof(RectTransform), typeof(Image));
                streakBadge.transform.SetParent(transform, false);
                var rt = streakBadge.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 1f);
                rt.anchoredPosition = new Vector2(24f, -156f);
                rt.sizeDelta = new Vector2(182f, 34f);

                var bg = streakBadge.GetComponent<Image>();
                bg.color = new Color(0.86f, 0.24f, 0.10f, 0.94f);
                var outline = streakBadge.AddComponent<Outline>();
                outline.effectColor = new Color(0.98f, 0.80f, 0.18f, 1f);
                outline.effectDistance = new Vector2(2f, -2f);

                var txtGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
                txtGo.transform.SetParent(streakBadge.transform, false);
                var trt = txtGo.GetComponent<RectTransform>();
                trt.anchorMin = Vector2.zero;
                trt.anchorMax = Vector2.one;
                trt.offsetMin = Vector2.zero;
                trt.offsetMax = Vector2.zero;

                streakBadgeText = txtGo.GetComponent<Text>();
                streakBadgeText.font = clockText != null ? clockText.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                streakBadgeText.fontSize = 17;
                streakBadgeText.fontStyle = FontStyle.Bold;
                streakBadgeText.alignment = TextAnchor.MiddleCenter;
                streakBadgeText.color = new Color(1f, 0.96f, 0.84f, 1f);
            }

            if (!streakBadge.activeSelf) streakBadge.SetActive(true);
            if (streak != lastDisplayedStreak)
            {
                lastDisplayedStreak = streak;
                string bonusTag = streak >= 3 ? " +TIP" : string.Empty;
                streakBadgeText.text = $"★ STREAK x{streak}{bonusTag}";
                if (isActiveAndEnabled)
                    StartCoroutine(UIJuiceAnimator.PunchScale(streakBadge.transform, 1.25f, 0.24f));
            }
        }

        void EnsureCrosshairRef()
        {
            if (crosshairImage != null) return;
            foreach (var img in GetComponentsInChildren<Image>(true))
            {
                if (img != null && img.name.IndexOf("Crosshair", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    crosshairImage = img;
                    crosshairBaseScale = img.rectTransform.localScale;
                    crosshairBaseColor = img.color;
                    break;
                }
            }
        }

        void TickCrosshairJuice()
        {
            EnsureCrosshairRef();
            if (crosshairImage == null) return;
            Vector3 targetScale = interactTargetActive ? crosshairBaseScale * 1.35f : crosshairBaseScale;
            Color targetColor = interactTargetActive ? new Color(1f, 0.84f, 0.24f, 1f) : crosshairBaseColor;
            float lerp = 1f - Mathf.Exp(-16f * Time.unscaledDeltaTime);
            crosshairImage.rectTransform.localScale = Vector3.Lerp(crosshairImage.rectTransform.localScale, targetScale, lerp);
            crosshairImage.color = Color.Lerp(crosshairImage.color, targetColor, lerp);
        }

        void TickDayUrgencyPulse()
        {
            if (clockText == null || GameManager.Instance == null) return;
            int day = GameManager.Instance.CurrentDay;
            bool closingUrgent = GameManager.Instance.CurrentState == GameState.Open && currentTime01 >= 11f / 12f && currentTime01 < 1f;
            if (closingUrgent || (day >= GameManager.MaxChallengeDays && !GameManager.Instance.VictoryReached))
            {
                float pulse = 0.72f + 0.28f * Mathf.Sin(Time.unscaledTime * 7f);
                clockText.color = new Color(1f, 0.26f * pulse, 0.22f * pulse, 1f);
            }
        }

        void HandleMoneyChanged(int total)
        {
            if (moneyText != null)
            {
                moneyText.text = CurrencyFormatter.FormatCompact(total);
                if (lastMoney >= 0 && total != lastMoney && isActiveAndEnabled)
                    StartCoroutine(UIJuiceAnimator.PunchScale(moneyText.transform, 1.24f, 0.22f));
            }

            if (lastMoney >= 0 && total != lastMoney && moneyDeltaText != null)
            {
                int delta = total - lastMoney;
                moneyDeltaText.text = CurrencyFormatter.FormatSignedCompact(delta);
                moneyDeltaText.color = delta > 0 ? new Color(0.18f, 0.72f, 0.34f) : new Color(0.85f, 0.22f, 0.12f);
                moneyDeltaText.gameObject.SetActive(true);
                moneyPopupTimer = 1.6f;
            }
            lastMoney = total;
        }

        void TickMoneyPopup()
        {
            if (moneyDeltaText == null || moneyPopupTimer <= 0f) return;
            moneyPopupTimer -= Time.unscaledDeltaTime;
            if (moneyPopupTimer <= 0f)
                moneyDeltaText.gameObject.SetActive(false);
        }

        void HandleTimeOfDayChanged(float t01, string clock)
        {
            currentTime01 = Mathf.Clamp01(t01);
            currentClock = string.IsNullOrEmpty(clock) ? "11:00" : clock;
            RefreshClock();
            if (dayProgressFill != null)
            {
                dayProgressFill.fillAmount = currentTime01;
                dayProgressFill.color = Color.Lerp(
                    new Color(0.24f, 0.72f, 0.96f), // Noon sky blue
                    new Color(0.95f, 0.45f, 0.14f), // Evening sunset orange
                    currentTime01);
            }

            if (currentTime01 < 0.5f)
            {
                showedOneHourBanner = false;
                showedHalfHourBanner = false;
                if (closingBanner != null && closingBanner.activeSelf) closingBanner.SetActive(false);
                return;
            }

            bool isOpen = GameManager.Instance == null || GameManager.Instance.CurrentState == GameState.Open;
            if (!isOpen) return;

            if (!showedOneHourBanner && currentTime01 >= 5f / 6f && currentTime01 < 11f / 12f)
            {
                showedOneHourBanner = true;
                ShowClosingNotification(
                    "<b>1 JAM LAGI TUTUP (17:00)</b>\n<size=15>Pastikan Hygiene ≥ 50% & selesaikan pesanan!</size>",
                    new Color(0.84f, 0.46f, 0.08f, 0.96f));
            }
            else if (!showedHalfHourBanner && currentTime01 >= 11f / 12f && currentTime01 < 1f)
            {
                showedHalfHourBanner = true;
                ShowClosingNotification(
                    "<b>⚠ 30 MENIT LAGI TUTUP (17:00)!</b>\n<size=15>Segera selesaikan pesanan & cuci tangan jika kotor!</size>",
                    new Color(0.84f, 0.16f, 0.12f, 0.96f));
            }
        }

        void ShowClosingNotification(string message, Color bgColor)
        {
            if (closingBanner == null)
            {
                closingBanner = new GameObject("ClosingNotificationBanner", typeof(RectTransform), typeof(Image));
                closingBanner.transform.SetParent(transform, false);
                var rt = closingBanner.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 1f);
                rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, -148f);
                rt.sizeDelta = new Vector2(540f, 66f);

                closingBannerBg = closingBanner.GetComponent<Image>();
                var outline = closingBanner.AddComponent<Outline>();
                outline.effectColor = new Color(1f, 0.88f, 0.40f, 1f);
                outline.effectDistance = new Vector2(2f, -2f);

                var txtGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
                txtGo.transform.SetParent(closingBanner.transform, false);
                var trt = txtGo.GetComponent<RectTransform>();
                trt.anchorMin = Vector2.zero;
                trt.anchorMax = Vector2.one;
                trt.offsetMin = new Vector2(16f, 4f);
                trt.offsetMax = new Vector2(-16f, -4f);

                closingBannerText = txtGo.GetComponent<Text>();
                closingBannerText.font = clockText != null ? clockText.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                closingBannerText.fontSize = 20;
                closingBannerText.lineSpacing = 1.1f;
                closingBannerText.alignment = TextAnchor.MiddleCenter;
                closingBannerText.color = Color.white;
                closingBannerText.supportRichText = true;
            }

            closingBannerBg.color = bgColor;
            closingBannerText.text = message;
            closingBanner.SetActive(true);
            GameEvents.RaisePlaySfx("bell");

            if (isActiveAndEnabled)
            {
                StartCoroutine(UIJuiceAnimator.PunchScale(closingBanner.transform, 1.12f, 0.28f));
                if (closingBannerRoutine != null) StopCoroutine(closingBannerRoutine);
                closingBannerRoutine = StartCoroutine(HideClosingBannerAfterDelay(4.5f));
            }
        }

        IEnumerator HideClosingBannerAfterDelay(float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
            if (closingBanner != null) closingBanner.SetActive(false);
            closingBannerRoutine = null;
        }

        void HandleGameStateChanged(GameState state)
        {
            if (phaseText != null)
            {
                phaseText.text = state switch
                {
                    GameState.Prep => "PERSIAPAN • BUKA JENDELA",
                    GameState.Open => "● BUKA",
                    GameState.Paused => "DIJEDA",
                    GameState.DayEnd => "HARI SELESAI",
                    GameState.DayFailed => "HARI GAGAL",
                    GameState.MainMenu => "MENU UTAMA",
                    _ => state.ToString().ToUpperInvariant()
                };
            }
            RefreshClock();
            if (state == GameState.Prep)
            {
                HandleTimeOfDayChanged(0f, "11:00");   // Prep is always the start of the shift
                ShowDayBanner();
            }
            else if (state == GameState.DayFailed)
            {
                ClearTransientOverlays();
            }
        }

        void ClearTransientOverlays()
        {
            activeFeedbackMsg = null;
            feedbackTimer = 0f;
            if (feedbackContainer != null) feedbackContainer.SetActive(false);
            if (dayBanner != null) dayBanner.SetActive(false);
            if (dirtyHandsBadge != null) dirtyHandsBadge.SetActive(false);
            HandleInteractPromptChanged(string.Empty, 0f);
        }

        /// <summary>
        /// Short strip under the top bar once per morning: which day, which city, and its popular menu. It stays off the
        /// crosshair and leaves step-by-step instructions to the tutorial, so the player never gets two at once.
        /// </summary>
        void ShowDayBanner()
        {
            var gm = GameManager.Instance;
            if (gm == null || feedbackContainer == null || bannerDay == gm.CurrentDay || !isActiveAndEnabled) return;
            bannerDay = gm.CurrentDay;

            if (dayBanner == null)
            {
                dayBanner = Instantiate(feedbackContainer, feedbackContainer.transform.parent);
                dayBanner.name = "DayBanner";
                var rt = dayBanner.GetComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, -112f);   // just under the money / clock / hygiene tiles
                rt.sizeDelta = new Vector2(840f, 110f);

                var bannerLabel = dayBanner.GetComponentInChildren<Text>(true);
                if (bannerLabel != null)
                {
                    var lrt = bannerLabel.rectTransform;
                    lrt.anchorMin = Vector2.zero;
                    lrt.anchorMax = Vector2.one;
                    lrt.offsetMin = new Vector2(28f, 12f);
                    lrt.offsetMax = new Vector2(-28f, -12f);
                }
            }

            var label = dayBanner.GetComponentInChildren<Text>(true);
            label.resizeTextForBestFit = false;
            label.supportRichText = true;
            label.alignment = TextAnchor.MiddleCenter;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            string rentNote = gm.ActiveDistrict.rentCost > 0
                ? $"Sewa Lokasi: -{CurrencyFormatter.FormatFull(gm.ActiveDistrict.rentCost)}"
                : "Sewa Gratis";
            int daysLeft = Mathf.Max(0, GameManager.MaxChallengeDays - gm.CurrentDay);
            string dayHeader = gm.VictoryReached
                ? $"HARI KE-{gm.CurrentDay} (MODE BEBAS) • {gm.ActiveDistrict.displayName.ToUpperInvariant()}"
                : $"HARI KE-{gm.CurrentDay}/{GameManager.MaxChallengeDays} (Sisa {daysLeft} Hari) • {gm.ActiveDistrict.displayName.ToUpperInvariant()}";
            label.fontSize = 20;
            label.lineSpacing = 1.2f;
            label.text = $"<size=30><b>{dayHeader}</b></size>\n" +
                         $"{rentNote}  •  Target Jutawan: Rp1.500.000";
            dayBanner.SetActive(true);
            StartCoroutine(HideDayBanner());
        }

        IEnumerator HideDayBanner()
        {
            yield return new WaitForSeconds(4f);
            dayBanner.SetActive(false);
        }

        void RefreshClock()
        {
            if (clockText == null) return;
            var gm = GameManager.Instance;
            int day = gm != null ? gm.CurrentDay : 1;
            bool endless = gm != null && gm.VictoryReached;
            clockText.text = endless
                ? $"HARI {day} • {currentClock}/17:00"
                : $"HARI {day}/{GameManager.MaxChallengeDays} • {currentClock}/17:00";

            if (!endless && day == GameManager.MaxChallengeDays - 1)
                clockText.color = new Color(1f, 0.72f, 0.18f, 1f); // Day 4 amber warning
            else if (!endless && day >= GameManager.MaxChallengeDays)
                clockText.color = new Color(1f, 0.28f, 0.22f, 1f); // Day 5 red urgency
            else
                clockText.color = new Color(1f, 0.96f, 0.89f, 1f); // Day 1-3 normal cream
        }

        void HandleHygieneChanged(float score)
        {
            bool dropped = score < lastHygieneScore - 0.1f;
            lastHygieneScore = score;
            float t = Mathf.Clamp01(score / 100f);
            string symbol = score >= 70f ? "✓" : score >= 40f ? "!" : "✕";

            if (hygieneText != null)
                hygieneText.text = $"{symbol} {Mathf.RoundToInt(score)}%";

            if (hygieneGradeText != null)
            {
                string nextGrade = HygieneManager.Instance != null ? HygieneManager.Instance.GetGrade() : "A";
                if (hygieneGradeText.text != nextGrade && isActiveAndEnabled)
                    StartCoroutine(UIJuiceAnimator.PunchScale(hygieneGradeText.transform.parent, 1.28f, 0.24f));
                hygieneGradeText.text = nextGrade;
            }

            if (hygieneFill != null)
            {
                hygieneFill.fillAmount = t;
                hygieneFill.color = GetStatusColor(t);
                if (dropped && isActiveAndEnabled && hygieneFill.transform.parent != null)
                    StartCoroutine(UIJuiceAnimator.ShakeHorizontal(hygieneFill.transform.parent as RectTransform, 8f, 0.28f));
            }
        }

        GameObject dirtyHandsBadge;

        void HandleHygieneDeltaReason(float delta, string reason)
        {
            if (Mathf.Abs(delta) < 0.5f || string.IsNullOrEmpty(reason)) return;
            string sign = delta > 0f ? "+" : "";
            HandleKitchenFeedback($"Hygiene {sign}{Mathf.RoundToInt(delta)}%: {reason}");
        }

        void HandleHandHygieneChanged(bool dirty)
        {
            RefreshDirtyHandsBadge(dirty);
            if (dirty)
                HandleKitchenFeedback("Tangan kotor kena ayam mentah, cuci di wastafel sebelum mengemas!");
        }

        void RefreshDirtyHandsBadge(bool dirty)
        {
            if (!dirty)
            {
                if (dirtyHandsBadge != null) dirtyHandsBadge.SetActive(false);
                return;
            }

            EnsureDirtyHandsBadge();
            if (dirtyHandsBadge != null)
            {
                dirtyHandsBadge.SetActive(true);
                if (isActiveAndEnabled)
                    StartCoroutine(UIJuiceAnimator.ShakeHorizontal(dirtyHandsBadge.GetComponent<RectTransform>(), 6f, 0.25f));
            }
        }

        void EnsureDirtyHandsBadge()
        {
            if (dirtyHandsBadge != null) return;

            Transform parent = transform;
            float topOffset = -148f;
            if (truckStatusText != null && truckStatusText.transform.parent != null)
            {
                var truckRect = truckStatusText.transform.parent as RectTransform;
                if (truckRect != null && truckRect.parent != null)
                {
                    parent = truckRect.parent;
                    topOffset = truckRect.anchoredPosition.y - truckRect.sizeDelta.y - 8f;
                }
            }

            dirtyHandsBadge = new GameObject("DirtyHandsBadge", typeof(RectTransform), typeof(Image));
            dirtyHandsBadge.transform.SetParent(parent, false);
            var rt = dirtyHandsBadge.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-24f, topOffset);
            rt.sizeDelta = new Vector2(310f, 34f);

            var img = dirtyHandsBadge.GetComponent<Image>();
            img.color = new Color(0.76f, 0.16f, 0.12f, 0.96f);
            var shadow = dirtyHandsBadge.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.16f, 0.05f, 0.03f, 0.65f);
            shadow.effectDistance = new Vector2(0f, -3f);

            var lblGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            lblGo.transform.SetParent(dirtyHandsBadge.transform, false);
            var lrt = lblGo.GetComponent<RectTransform>();
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = new Vector2(10f, 2f);
            lrt.offsetMax = new Vector2(-10f, -2f);

            var txt = lblGo.GetComponent<Text>();
            txt.font = truckStatusText != null && truckStatusText.font != null
                ? truckStatusText.font
                : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.fontSize = 15;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = new Color(1f, 0.96f, 0.88f, 1f);
            txt.text = "! TANGAN KOTOR • CUCI DI WASTAFEL";
        }

        void HandleTruckCleanlinessChanged(bool isClean)
        {
            if (truckStatusText != null)
            {
                truckStatusText.text = isClean ? "TRUK: ✓ BERSIH (+TIP)" : "TRUK: ! KUSAM";
                truckStatusText.color = isClean
                    ? (colorblindMode ? new Color(0.45f, 0.85f, 1f) : new Color(0.55f, 0.95f, 0.65f))
                    : new Color(0.99f, 0.80f, 0.32f);
            }
        }

        void HandleInteractPromptChanged(string prompt, float holdProgress01)
        {
            bool visible = !string.IsNullOrEmpty(prompt);
            interactTargetActive = visible;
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
            KitchenFeedback.Say($"[Bel] Pesanan baru: {order.RequestedItem?.displayName ?? "Menu"}");
            if (orderCardContainer != null && isActiveAndEnabled)
                StartCoroutine(UIJuiceAnimator.SlideIn(orderCardContainer.GetComponent<RectTransform>(), new Vector2(0f, 80f), 0.30f));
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
            NormalizeOrderCardLayout();
            float p = first.Patience01;
            string urgency = p < 0.25f ? " [!]" : string.Empty;

            string menuTitle = first.RequestedItem != null ? first.RequestedItem.displayName : "Menu";
            string sauceShort = first.RequestedSauce switch
            {
                SauceType.Yangnyeom   => "<color=#C82214><b>Yangnyeom</b></color>",
                SauceType.SoyGarlic   => "<color=#5A2D12><b>Soy Garlic</b></color>",
                SauceType.HoneyButter => "<color=#C47A00><b>Honey Butter</b></color>",
                _                     => "<b>Original</b>"
            };

            if (orderTitleText != null) orderTitleText.text = $"{menuTitle}{urgency}";
            if (orderSubText != null)
            {
                orderSubText.supportRichText = true;
                orderSubText.text = $"{sauceShort} • {CurrencyFormatter.FormatCompact(first.RewardPrice)} • {FormatPatience(first.RemainingPatience)}";
            }
            if (orderRecipeHintText != null)
                orderRecipeHintText.text = GetRecipeHint(first.ItemId);

            if (orderPatienceFill != null)
            {
                orderPatienceFill.fillAmount = p;
                Color baseCol = GetStatusColor(p);
                if (p < 0.25f)
                {
                    float pulse = 0.72f + 0.28f * Mathf.Sin(Time.unscaledTime * 10f);
                    baseCol *= pulse;
                    baseCol.a = 1f;
                }
                orderPatienceFill.color = baseCol;
            }
        }

        static string FormatPatience(float seconds)
        {
            int s = Mathf.Max(0, Mathf.CeilToInt(seconds));
            if (s >= 60)
                return $"{s / 60}:{s % 60:00}";
            return $"{s} dtk";
        }

        void NormalizeOrderCardLayout()
        {
            if (orderCardLayoutNormalized) return;
            orderCardLayoutNormalized = true;

            if (orderTitleText != null)
            {
                orderTitleText.alignment = TextAnchor.MiddleLeft;
                var rt = orderTitleText.rectTransform;
                rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, -38f);
                rt.sizeDelta = new Vector2(rt.sizeDelta.x, 28f);
            }

            if (orderSubText != null)
            {
                orderSubText.alignment = TextAnchor.MiddleLeft;
                orderSubText.lineSpacing = 1f;
                var rt = orderSubText.rectTransform;
                rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, -66f);
                rt.sizeDelta = new Vector2(rt.sizeDelta.x, 22f);
            }

            if (orderRecipeHintText != null)
            {
                orderRecipeHintText.alignment = TextAnchor.MiddleLeft;
                orderRecipeHintText.lineSpacing = 0.95f;
                orderRecipeHintText.resizeTextForBestFit = true;
                orderRecipeHintText.resizeTextMinSize = 11;
                orderRecipeHintText.resizeTextMaxSize = 14;
                var rt = orderRecipeHintText.rectTransform;
                rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, -90f);
                rt.sizeDelta = new Vector2(rt.sizeDelta.x, 22f);
            }
        }

        static string GetRecipeHint(string itemId) => itemId switch
        {
            "box_drumstick" => "Isi: 2x Drumstick Goreng",
            "box_wings"     => "Isi: 2x Sayap Goreng",
            "box_boneless"  => "Isi: 2x Boneless Goreng",
            "box_combo"     => "2x Drumstick + 2x Sayap + 2x Boneless",
            _               => "Kemas di Kotak Takeout"
        };

        void HandleKitchenFeedback(string msg)
        {
            if (string.IsNullOrEmpty(msg)) return;
            if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.DayFailed) return;
            activeFeedbackMsg = msg;
            feedbackTimer = 3.0f;
        }

        void RefreshFeedbackToast()
        {
            if (feedbackContainer == null || feedbackText == null) return;
            if (feedbackTimer > 0f)
            {
                feedbackTimer -= Time.unscaledDeltaTime;
                if (feedbackTimer <= 0f)
                    activeFeedbackMsg = null;
            }
            bool hasMsg = !string.IsNullOrEmpty(activeFeedbackMsg);
            feedbackContainer.SetActive(hasMsg);
            if (hasMsg) feedbackText.text = activeFeedbackMsg;
        }

        Color GetStatusColor(float t)
        {
            if (colorblindMode)
            {
                if (t >= 0.55f) return new Color(0.15f, 0.55f, 0.90f);
                if (t >= 0.25f) return new Color(0.95f, 0.75f, 0.15f);
                return new Color(0.88f, 0.35f, 0.08f);
            }

            if (t >= 0.55f) return new Color(0.18f, 0.55f, 0.28f);
            if (t >= 0.25f) return new Color(0.96f, 0.62f, 0.04f);
            return new Color(0.85f, 0.22f, 0.12f);
        }
    }
}
