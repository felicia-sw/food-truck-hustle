using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FoodTruckHustle
{
    /// <summary>
    /// Eye-catching Title Screen with animated Hero Showcase (Left), Save Preview Card,
    /// Continue / New Game / Save-Load / Settings / How-To-Play / Quit menu (Right),
    /// floating golden ember/steam motes, gentle camera sway, and a live BGM Now-Playing pill.
    /// </summary>
    public class MainMenuUI : MonoBehaviour
    {
        [SerializeField] Button continueButton;
        [SerializeField] Button playButton;
        [SerializeField] Button saveLoadButton;
        [SerializeField] Button settingsButton;
        [SerializeField] Button howToPlayButton;
        [SerializeField] Button quitButton;
        [SerializeField] Button muteButton;
        [SerializeField] Text muteIconText;
        [SerializeField] Slider volumeSlider;

        float volumeBeforeMute = 0.8f;
        bool titleDecorBuilt;

        // Animated title elements
        RectTransform heroTitleRt;
        RectTransform[] floatingMotes;
        Vector2[] moteVelocities;
        Text saveCardTitle;
        Text saveCardBody;
        Text nowPlayingLabel;

        // Subtle camera sway while on Title Screen
        Camera swayCamera;
        Quaternion savedCamLocalRot;
        bool hasSavedCamRot;

        public void Configure(Button play, Button quit, Button mute, Text muteIcon, Slider volume)
        {
            playButton = play;
            quitButton = quit;
            muteButton = mute;
            muteIconText = muteIcon;
            volumeSlider = volume;
        }

        void Awake()
        {
            EnsureExtraButtons();
            BuildEyeCatchingTitleDecor();

            if (continueButton != null) continueButton.onClick.AddListener(OnContinueClicked);
            if (playButton != null) playButton.onClick.AddListener(OnPlayClicked);
            if (saveLoadButton != null) saveLoadButton.onClick.AddListener(OnSaveLoadClicked);
            if (settingsButton != null) settingsButton.onClick.AddListener(OnSettingsClicked);
            if (howToPlayButton != null) howToPlayButton.onClick.AddListener(OnHowToPlayClicked);
            if (quitButton != null) quitButton.onClick.AddListener(OnQuitClicked);
            if (muteButton != null) muteButton.onClick.AddListener(OnMuteToggle);
            if (volumeSlider != null) volumeSlider.onValueChanged.AddListener(OnVolumeChanged);
        }

        void EnsureExtraButtons()
        {
            if (continueButton == null && playButton != null)
            {
                var contClone = Instantiate(playButton.gameObject, playButton.transform.parent);
                contClone.name = "ContinueButton";
                continueButton = contClone.GetComponent<Button>();
                continueButton.onClick = new Button.ButtonClickedEvent();
                var contImg = contClone.GetComponent<Image>();
                if (contImg != null) contImg.color = new Color(0.18f, 0.56f, 0.28f, 1f);
            }

            if (saveLoadButton == null && playButton != null)
            {
                var loadClone = Instantiate(playButton.gameObject, playButton.transform.parent);
                loadClone.name = "SaveLoadButton";
                saveLoadButton = loadClone.GetComponent<Button>();
                saveLoadButton.onClick = new Button.ButtonClickedEvent();
                var lbl = loadClone.GetComponentInChildren<Text>(true);
                if (lbl != null) { lbl.text = "MUAT PROGRES (SLOT)"; lbl.color = Color.white; }
                var img = loadClone.GetComponent<Image>();
                if (img != null) img.color = new Color(0.76f, 0.42f, 0.12f, 1f);
            }

            if (settingsButton == null && playButton != null)
            {
                var setClone = Instantiate(playButton.gameObject, playButton.transform.parent);
                setClone.name = "SettingsButton";
                settingsButton = setClone.GetComponent<Button>();
                settingsButton.onClick = new Button.ButtonClickedEvent();
                var lbl = setClone.GetComponentInChildren<Text>(true);
                if (lbl != null) { lbl.text = "PENGATURAN"; lbl.color = Color.white; }
                var img = setClone.GetComponent<Image>();
                if (img != null) img.color = new Color(0.22f, 0.44f, 0.68f, 1f);
            }

            if (howToPlayButton == null && quitButton != null)
            {
                var helpClone = Instantiate(quitButton.gameObject, quitButton.transform.parent);
                helpClone.name = "HowToPlayButton";
                howToPlayButton = helpClone.GetComponent<Button>();
                howToPlayButton.onClick = new Button.ButtonClickedEvent();

                var label = helpClone.GetComponentInChildren<Text>(true);
                if (label != null)
                {
                    label.text = "CARA MAIN / KONTROL";
                    label.color = new Color(0.23f, 0.14f, 0.08f, 1f);
                }

                var img = helpClone.GetComponent<Image>();
                if (img != null) img.color = new Color(0.96f, 0.68f, 0.10f, 1f);
            }
        }

        void BuildEyeCatchingTitleDecor()
        {
            if (titleDecorBuilt) return;
            titleDecorBuilt = true;

            Font displayFont = FindFont("Fredoka");
            Font bodyFont = FindFont("Nunito");

            // 1. Warm atmospheric twilight/amber backdrop scrim behind MenuBoard
            var backdrop = new GameObject("TitleBackdropScrim", typeof(RectTransform), typeof(Image));
            backdrop.transform.SetParent(transform, false);
            backdrop.transform.SetAsFirstSibling();
            Stretch(backdrop);
            var bgImg = backdrop.GetComponent<Image>();
            bgImg.color = new Color(0.09f, 0.05f, 0.03f, 0.62f);
            bgImg.raycastTarget = false;

            // Warm bottom glow accent strip
            var glowBar = new GameObject("WarmGlowBand", typeof(RectTransform), typeof(Image));
            glowBar.transform.SetParent(backdrop.transform, false);
            AnchorRect(glowBar, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 190f));
            var glowImg = glowBar.GetComponent<Image>();
            glowImg.color = new Color(0.92f, 0.42f, 0.08f, 0.14f);
            glowImg.raycastTarget = false;

            // 2. Floating golden spice/steam motes for lively motion
            floatingMotes = new RectTransform[14];
            moteVelocities = new Vector2[14];
            for (int i = 0; i < floatingMotes.Length; i++)
            {
                var mote = new GameObject($"Mote_{i}", typeof(RectTransform), typeof(Image));
                mote.transform.SetParent(backdrop.transform, false);
                float size = 8f + (i % 4) * 5f;
                float rx = -840f + (i * 128f);
                float ry = -460f + ((i * 173) % 900);
                AnchorRect(mote, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(rx, ry), new Vector2(size, size));
                var mImg = mote.GetComponent<Image>();
                mImg.color = new Color(1f, 0.78f + (i % 3) * 0.07f, 0.25f, 0.16f + (i % 3) * 0.07f);
                mImg.raycastTarget = false;
                floatingMotes[i] = mote.GetComponent<RectTransform>();
                moteVelocities[i] = new Vector2(((i % 2 == 0) ? 1f : -1f) * (6f + (i % 3) * 4f), 22f + (i % 5) * 9f);
            }

            // 3. Left Hero Showcase Container (Title + Ribbons + Live Save Preview Card)
            var hero = new GameObject("HeroShowcase", typeof(RectTransform));
            hero.transform.SetParent(transform, false);
            hero.transform.SetSiblingIndex(1);
            AnchorRect(hero, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-360f, 20f), new Vector2(780f, 640f));

            // Top Ribbon Pill
            var ribbon = new GameObject("RibbonPill", typeof(RectTransform), typeof(Image), typeof(Outline));
            ribbon.transform.SetParent(hero.transform, false);
            AnchorRect(ribbon, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(10f, -20f), new Vector2(465f, 44f));
            ribbon.GetComponent<Image>().color = new Color(0.84f, 0.24f, 0.10f, 0.96f);
            var ribOut = ribbon.GetComponent<Outline>();
            ribOut.effectColor = new Color(1f, 0.80f, 0.28f, 0.95f);
            ribOut.effectDistance = new Vector2(2f, -2f);
            var ribTxt = CreateText(ribbon.transform, "RibbonText", "KOREAN FRIED CHICKEN  •  PULAU JAWA", displayFont, 18, TextAnchor.MiddleCenter, new Color(1f, 0.96f, 0.86f, 1f));
            Stretch(ribTxt.gameObject);

            // Oversized Hero Title with warm gold outline & shadow
            var titleGo = new GameObject("HeroTitle", typeof(RectTransform), typeof(Text), typeof(Shadow), typeof(Outline));
            titleGo.transform.SetParent(hero.transform, false);
            AnchorRect(titleGo, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(6f, -82f), new Vector2(740f, 210f));
            var heroTxt = titleGo.GetComponent<Text>();
            heroTxt.font = displayFont;
            heroTxt.fontSize = 84;
            heroTxt.fontStyle = FontStyle.Bold;
            heroTxt.lineSpacing = 0.94f;
            heroTxt.alignment = TextAnchor.UpperLeft;
            heroTxt.color = new Color(1f, 0.95f, 0.82f, 1f);
            heroTxt.text = "FOOD TRUCK\nHUSTLE!";
            heroTxt.raycastTarget = false;
            var titleOut = titleGo.GetComponent<Outline>();
            titleOut.effectColor = new Color(0.62f, 0.16f, 0.06f, 1f);
            titleOut.effectDistance = new Vector2(4f, -4f);
            var titleShadow = titleGo.GetComponent<Shadow>();
            titleShadow.effectColor = new Color(0.08f, 0.03f, 0.01f, 0.85f);
            titleShadow.effectDistance = new Vector2(7f, -7f);
            heroTitleRt = titleGo.GetComponent<RectTransform>();

            // Campaign Challenge Tagline Strip
            var tagBg = new GameObject("ChallengeBadge", typeof(RectTransform), typeof(Image));
            tagBg.transform.SetParent(hero.transform, false);
            AnchorRect(tagBg, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(10f, -304f), new Vector2(660f, 44f));
            tagBg.GetComponent<Image>().color = new Color(0.14f, 0.09f, 0.05f, 0.88f);
            var tagTxt = CreateText(tagBg.transform, "TagText", "Tantangan 5 Hari: Modal Rp600rb  →  Target Rp1,5jt  •  4 Kota", bodyFont, 18, TextAnchor.MiddleCenter, new Color(1f, 0.82f, 0.34f, 1f));
            tagTxt.fontStyle = FontStyle.Bold;
            Stretch(tagTxt.gameObject);

            // Live Save Preview Card
            var saveCard = new GameObject("SavePreviewCard", typeof(RectTransform), typeof(Image), typeof(Outline));
            saveCard.transform.SetParent(hero.transform, false);
            AnchorRect(saveCard, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(10f, -370f), new Vector2(660f, 148f));
            saveCard.GetComponent<Image>().color = new Color(0.99f, 0.95f, 0.87f, 0.95f);
            var scOut = saveCard.GetComponent<Outline>();
            scOut.effectColor = new Color(0.32f, 0.18f, 0.08f, 1f);
            scOut.effectDistance = new Vector2(2.5f, -2.5f);

            var accentLeft = new GameObject("AccentLeft", typeof(RectTransform), typeof(Image));
            accentLeft.transform.SetParent(saveCard.transform, false);
            AnchorRect(accentLeft, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(10f, 0f));
            accentLeft.GetComponent<Image>().color = new Color(0.18f, 0.56f, 0.28f, 1f);

            saveCardTitle = CreateText(saveCard.transform, "SaveCardTitle", "SIAP MERINTIS BISNIS KFC!", displayFont, 21, TextAnchor.MiddleLeft, new Color(0.18f, 0.10f, 0.05f, 1f));
            AnchorRect(saveCardTitle.gameObject, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(26f, -16f), new Vector2(-40f, 32f));

            saveCardBody = CreateText(saveCard.transform, "SaveCardBody", "", bodyFont, 16, TextAnchor.UpperLeft, new Color(0.32f, 0.22f, 0.14f, 1f));
            saveCardBody.lineSpacing = 1.25f;
            AnchorRect(saveCardBody.gameObject, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(26f, -54f), new Vector2(-42f, -68f));

            // 4. Bottom-Left Live BGM Now-Playing Pill with quick Next Track button
            var bgmPill = new GameObject("NowPlayingPill", typeof(RectTransform), typeof(Image), typeof(Outline));
            bgmPill.transform.SetParent(transform, false);
            AnchorRect(bgmPill, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(26f, 24f), new Vector2(360f, 44f));
            bgmPill.GetComponent<Image>().color = new Color(0.13f, 0.08f, 0.05f, 0.88f);
            var bpOut = bgmPill.GetComponent<Outline>();
            bpOut.effectColor = new Color(0.95f, 0.72f, 0.24f, 0.6f);
            bpOut.effectDistance = new Vector2(1.5f, -1.5f);

            nowPlayingLabel = CreateText(bgmPill.transform, "TrackText", "♫ Cozy Kitchen", bodyFont, 16, TextAnchor.MiddleLeft, new Color(1f, 0.92f, 0.74f, 1f));
            nowPlayingLabel.fontStyle = FontStyle.Bold;
            AnchorRect(nowPlayingLabel.gameObject, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, 0.5f), new Vector2(16f, 0f), new Vector2(-92f, 0f));

            var nextTrackGo = new GameObject("NextTrackBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            nextTrackGo.transform.SetParent(bgmPill.transform, false);
            AnchorRect(nextTrackGo, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-8f, 0f), new Vector2(72f, 30f));
            var ntImg = nextTrackGo.GetComponent<Image>();
            ntImg.color = new Color(0.84f, 0.25f, 0.11f, 1f);
            var ntBtn = nextTrackGo.GetComponent<Button>();
            ntBtn.targetGraphic = ntImg;
            var ntLbl = CreateText(nextTrackGo.transform, "Lbl", "GANTI", displayFont, 13, TextAnchor.MiddleCenter, Color.white);
            Stretch(ntLbl.gameObject);
            ntBtn.onClick.AddListener(OnQuickNextBgmClicked);
        }

        void RefreshContinueButtonLayout()
        {
            bool hasSave = SaveSystem.Load(out var save);
            if (continueButton != null)
            {
                continueButton.gameObject.SetActive(hasSave);
                if (hasSave)
                {
                    var lbl = continueButton.GetComponentInChildren<Text>(true);
                    if (lbl != null)
                        lbl.text = $"LANJUTKAN (HARI {save.currentDay}/{GameManager.MaxChallengeDays} • {CurrencyFormatter.FormatCompact(save.balance)})";
                }
            }

            var playLbl = playButton != null ? playButton.GetComponentInChildren<Text>(true) : null;
            if (playLbl != null)
                playLbl.text = hasSave ? "MULAI BARU" : "MULAI JUALAN";

            // Update Save Preview Card on Hero Showcase
            if (saveCardTitle != null && saveCardBody != null)
            {
                if (hasSave)
                {
                    var dist = SaveSystem.FindDistrictById(save.activeDistrictId);
                    string city = !string.IsNullOrEmpty(dist.displayName) ? dist.displayName : "Yogyakarta";
                    string ts = string.IsNullOrEmpty(save.savedAt) ? "Baru saja" : save.savedAt;
                    saveCardTitle.text = $"PROGRES TERSIMPAN  •  HARI {save.currentDay}/{GameManager.MaxChallengeDays}";
                    saveCardBody.text =
                        $"Kota Aktif : {city}   |   Saldo : {CurrencyFormatter.FormatFull(save.balance)}\n" +
                        $"Hygiene    : {Mathf.RoundToInt(save.hygieneScore)}%   |   Box Terjual : {save.totalBoxesSold} box\n" +
                        $"Disimpan   : {ts}";
                }
                else
                {
                    saveCardTitle.text = "SIAP MERINTIS TRUK KFC MAMA!";
                    saveCardBody.text =
                        "Jelajahi 4 kota Pulau Jawa: Yogyakarta, Bandung, Jakarta, dan Surabaya.\n" +
                        "Kelola stok kulkas, jaga kebersihan dapur, dan kejar saldo Rp1.500.000\n" +
                        "dalam 5 hari agar food truck keluarga tetap aman!";
                }
            }

            RefreshNowPlaying();

            // Position MenuBoard on the right side for balanced split-hero layout
            var board = transform.Find("MenuBoard") as RectTransform;
            var ordered = new[]
            {
                (hasSave && continueButton != null) ? continueButton.GetComponent<RectTransform>() : null,
                playButton != null ? playButton.GetComponent<RectTransform>() : null,
                saveLoadButton != null ? saveLoadButton.GetComponent<RectTransform>() : null,
                settingsButton != null ? settingsButton.GetComponent<RectTransform>() : null,
                howToPlayButton != null ? howToPlayButton.GetComponent<RectTransform>() : null,
                quitButton != null ? quitButton.GetComponent<RectTransform>() : null,
            };

            const float topHeaderBottom = 162f; // Awning + Title inside MenuBoard
            const float titleToFirstGap = 14f;
            const float btnH = 56f;
            const float buttonGap = 11f;
            const float bottomPadding = 30f;

            int count = 0;
            foreach (var rt in ordered) if (rt != null) count++;
            float totalHeight = topHeaderBottom + titleToFirstGap + (count * btnH) + (Mathf.Max(0, count - 1) * buttonGap) + bottomPadding;

            if (board != null)
            {
                board.anchoredPosition = new Vector2(395f, 10f);
                board.sizeDelta = new Vector2(Mathf.Max(board.sizeDelta.x, 460f), totalHeight);
            }

            float y = (totalHeight * 0.5f) - topHeaderBottom - titleToFirstGap - (btnH * 0.5f);
            foreach (var rt in ordered)
            {
                if (rt == null) continue;
                rt.sizeDelta = new Vector2(rt.sizeDelta.x, btnH);
                rt.anchoredPosition = new Vector2(0f, y);
                y -= (btnH + buttonGap);
            }
        }

        void RefreshNowPlaying()
        {
            if (nowPlayingLabel != null)
            {
                int idx = GameSettings.BgmTrackIndex;
                nowPlayingLabel.text = $"♫ BGM: {AudioManager.GetBgmTrackName(idx)}";
            }

            float vol = AudioManager.Instance != null ? AudioManager.Instance.MasterVolume : GameSettings.MasterVolume;
            if (volumeSlider != null) volumeSlider.SetValueWithoutNotify(vol);
            RefreshMuteIcon(vol);
        }

        void OnEnable()
        {
            GameSettings.OnSettingsChanged += RefreshNowPlaying;
            SettingsModalUI.HideIfOpen();
            SaveLoadModalUI.HideIfOpen();
            HowToPlayModalUI.HideIfOpen();

            RefreshContinueButtonLayout();

            // Cache camera for subtle breathing sway on Title Screen
            swayCamera = Camera.main;
            if (swayCamera != null)
            {
                savedCamLocalRot = swayCamera.transform.localRotation;
                hasSavedCamRot = true;
            }

            var board = transform.Find("MenuBoard") as RectTransform;
            if (board != null) StartCoroutine(UIJuiceAnimator.SlideIn(board, new Vector2(120f, 0f), 0.34f));
            if (continueButton != null && continueButton.gameObject.activeSelf)
                StartCoroutine(UIJuiceAnimator.PopScale(continueButton.GetComponent<RectTransform>(), 0.80f, 0.24f, 0.08f));
            if (playButton != null) StartCoroutine(UIJuiceAnimator.PopScale(playButton.GetComponent<RectTransform>(), 0.80f, 0.24f, 0.12f));
            if (saveLoadButton != null) StartCoroutine(UIJuiceAnimator.PopScale(saveLoadButton.GetComponent<RectTransform>(), 0.80f, 0.24f, 0.16f));
            if (settingsButton != null) StartCoroutine(UIJuiceAnimator.PopScale(settingsButton.GetComponent<RectTransform>(), 0.80f, 0.24f, 0.20f));
            if (howToPlayButton != null) StartCoroutine(UIJuiceAnimator.PopScale(howToPlayButton.GetComponent<RectTransform>(), 0.80f, 0.24f, 0.24f));
            if (quitButton != null) StartCoroutine(UIJuiceAnimator.PopScale(quitButton.GetComponent<RectTransform>(), 0.80f, 0.24f, 0.28f));

            var defaultFocus = (continueButton != null && continueButton.gameObject.activeSelf) ? continueButton : playButton;
            if (defaultFocus != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(defaultFocus.gameObject);
        }

        void OnDisable()
        {
            GameSettings.OnSettingsChanged -= RefreshNowPlaying;
            if (hasSavedCamRot && swayCamera != null)
            {
                swayCamera.transform.localRotation = savedCamLocalRot;
                hasSavedCamRot = false;
            }
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            float t = Time.unscaledTime;

            // Gentle floating pulse on Hero Title
            if (heroTitleRt != null)
            {
                float s = 1f + Mathf.Sin(t * 2.1f) * 0.014f;
                heroTitleRt.localScale = new Vector3(s, s, 1f);
            }

            // Animate floating golden motes
            if (floatingMotes != null)
            {
                for (int i = 0; i < floatingMotes.Length; i++)
                {
                    var rt = floatingMotes[i];
                    if (rt == null) continue;
                    Vector2 p = rt.anchoredPosition + moteVelocities[i] * dt;
                    if (p.y > 560f) p.y = -560f;
                    if (p.x > 960f) p.x = -960f;
                    if (p.x < -960f) p.x = 960f;
                    rt.anchoredPosition = p;
                }
            }

            // Subtle breathing sway on camera while viewing Title Screen
            if (hasSavedCamRot && swayCamera != null)
            {
                float yaw = Mathf.Sin(t * 0.45f) * 2.2f;
                float pitch = Mathf.Cos(t * 0.35f) * 1.1f;
                swayCamera.transform.localRotation = savedCamLocalRot * Quaternion.Euler(pitch, yaw, 0f);
            }
        }

        public void OnContinueClicked()
        {
            GameEvents.RaisePlaySfx("click");
            if (SaveSystem.Load(out var save) && save.needsCityPick && Application.CanStreamedLevelBeLoaded("MapSelect"))
            {
                GameManager.OpenMapSelectFromSave(save);
                return;
            }
            if (GameManager.Instance != null && !GameManager.Instance.LoadSavedGame())
                OnPlayClicked();
        }

        public void OnSaveLoadClicked()
        {
            GameEvents.RaisePlaySfx("click");
            SaveLoadModalUI.Show(transform.root, allowSave: false, onChanged: RefreshContinueButtonLayout);
        }

        public void OnSettingsClicked()
        {
            GameEvents.RaisePlaySfx("click");
            SettingsModalUI.Show(transform.root);
        }

        public void OnHowToPlayClicked()
        {
            GameEvents.RaisePlaySfx("click");
            HowToPlayModalUI.Show(transform.root);
        }

        void OnQuickNextBgmClicked()
        {
            int next = (GameSettings.BgmTrackIndex + 1) % AudioManager.BgmTrackCount;
            GameSettings.BgmTrackIndex = next;
            GameEvents.RaisePlaySfx("click");
            RefreshNowPlaying();
        }

        public void OnPlayClicked()
        {
            if (StoryIntroOverlayUI.IsPlaying) return;
            GameEvents.RaisePlaySfx("click");

            void BeginNewRun()
            {
                if (Application.CanStreamedLevelBeLoaded("MapSelect"))
                    GameManager.OpenMapSelect(isNewGame: true);
                else
                    GameManager.Instance?.StartNewGame();
            }

            // Play the 5-beat Althaf prologue on New Game (can be skipped anytime via Skip button or ESC)
            StoryIntroOverlayUI.Play(BeginNewRun);
        }

        public void OnMuteToggle()
        {
            float cur = volumeSlider != null ? volumeSlider.value : GameSettings.MasterVolume;
            if (cur > 0.01f)
            {
                volumeBeforeMute = cur;
                SetVolume(0f);
            }
            else
            {
                SetVolume(volumeBeforeMute > 0.05f ? volumeBeforeMute : 0.8f);
            }
        }

        public void OnVolumeChanged(float value)
        {
            GameSettings.MasterVolume = value;
            RefreshMuteIcon(value);
        }

        void SetVolume(float value)
        {
            GameSettings.MasterVolume = value;
            if (volumeSlider != null) volumeSlider.SetValueWithoutNotify(value);
            RefreshMuteIcon(value);
        }

        void RefreshMuteIcon(float vol)
        {
            if (muteIconText != null)
                muteIconText.text = vol <= 0.01f ? "MUTE" : "VOL";
        }

        public void OnQuitClicked()
        {
            GameEvents.RaisePlaySfx("click");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        static Text CreateText(Transform parent, string name, string content, Font font, int size, TextAnchor align, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var txt = go.GetComponent<Text>();
            txt.font = font;
            txt.fontSize = size;
            txt.alignment = align;
            txt.color = color;
            txt.text = content;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;
            return txt;
        }

        static Font FindFont(string hint)
        {
            foreach (var t in FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (t != null && t.font != null && t.font.name.IndexOf(hint, StringComparison.OrdinalIgnoreCase) >= 0)
                    return t.font;
            foreach (var f in Resources.FindObjectsOfTypeAll<Font>())
                if (f != null && f.name.IndexOf(hint, StringComparison.OrdinalIgnoreCase) >= 0)
                    return f;
            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        static void Stretch(GameObject go)
        {
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        static void AnchorRect(GameObject go, Vector2 min, Vector2 max, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }
    }
}
