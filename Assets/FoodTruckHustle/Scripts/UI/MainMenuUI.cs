using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace FoodTruckHustle
{
    /// <summary>
    /// Playful indie-arcade Title Screen showcasing the live 3D Food Truck exterior on the sunny street,
    /// festive swaying bunting flags, chunky tilted comic logo + sticker stamp, juicy arcade buttons
    /// (Continue / New Game + compact Slot / Settings / How-To-Play / Quit row), and a BGM Jukebox pill.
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

        // Playful animated UI references
        RectTransform logoGroupRt;
        RectTransform stickerRt;
        RectTransform[] buntingFlags;
        Text continueSubLabel;
        Text nowPlayingLabel;

        // Live 3D exterior showcase camera (active ONLY while MainMenu is open)
        Camera titleCam;
        Camera cachedPlayerCam;
        bool playerCamWasEnabled;

        // Backdrop panels are moved behind the truck (relative to the title camera) while the title is open
        Transform backdropCenter;
        Transform[] backdropSides;
        Vector3 savedCenterPos, savedCenterScale;
        Quaternion savedCenterRot;
        bool backdropMoved;

        static readonly Vector3 TruckCamBasePos = new Vector3(4.65f, 2.20f, -4.95f);
        static readonly Vector3 TruckCamLookAt = new Vector3(-0.15f, 1.22f, -0.35f);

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
            BuildFunTitleScreen();

            if (continueButton != null) continueButton.onClick.AddListener(OnContinueClicked);
            if (playButton != null) playButton.onClick.AddListener(OnPlayClicked);
            if (saveLoadButton != null) saveLoadButton.onClick.AddListener(OnSaveLoadClicked);
            if (settingsButton != null) settingsButton.onClick.AddListener(OnSettingsClicked);
            if (howToPlayButton != null) howToPlayButton.onClick.AddListener(OnHowToPlayClicked);
            if (quitButton != null) quitButton.onClick.AddListener(OnQuitClicked);
            if (muteButton != null) muteButton.onClick.AddListener(OnMuteToggle);
            if (volumeSlider != null) volumeSlider.onValueChanged.AddListener(OnVolumeChanged);
        }

        void BuildFunTitleScreen()
        {
            if (titleDecorBuilt) return;
            titleDecorBuilt = true;

            Font displayFont = FindFont("Fredoka");
            Font bodyFont = FindFont("Nunito");

            // Hide the old stiff centered MenuBoard visual while keeping serialized buttons intact
            var oldBoard = transform.Find("MenuBoard");
            if (oldBoard != null)
                oldBoard.gameObject.SetActive(false);

            // Create clean root container for our playful Title Screen UI
            var stage = new GameObject("FunTitleStage", typeof(RectTransform));
            stage.transform.SetParent(transform, false);
            stage.transform.SetAsFirstSibling();
            Stretch(stage);

            // 1. Festive Carnival Bunting Flags along the top edge (sunny & fun, no muddy dark scrim!)
            var garland = new GameObject("CarnivalBunting", typeof(RectTransform));
            garland.transform.SetParent(stage.transform, false);
            AnchorRect(garland, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 0f), new Vector2(0f, 70f));

            var stringLine = new GameObject("GarlandString", typeof(RectTransform), typeof(Image));
            stringLine.transform.SetParent(garland.transform, false);
            AnchorRect(stringLine, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -6f), new Vector2(0f, 4f));
            var strImg = stringLine.GetComponent<Image>();
            strImg.color = new Color(0.24f, 0.13f, 0.07f, 0.85f);
            strImg.raycastTarget = false;

            Color[] flagColors =
            {
                new Color(0.90f, 0.22f, 0.18f, 1f), // Chili Red
                new Color(1.00f, 0.74f, 0.12f, 1f), // Crispy Gold
                new Color(1.00f, 0.96f, 0.85f, 1f), // Warm Cream
                new Color(0.16f, 0.64f, 0.58f, 1f), // Mint Teal
            };
            Sprite pennantSprite = CreatePennantSprite();
            const int flagCount = 22;
            buntingFlags = new RectTransform[flagCount];
            for (int i = 0; i < flagCount; i++)
            {
                float nx = (i + 0.5f) / flagCount;
                float sagY = -10f - Mathf.Sin(nx * Mathf.PI) * 18f;
                var flag = new GameObject($"Flag_{i}", typeof(RectTransform), typeof(Image));
                flag.transform.SetParent(garland.transform, false);
                AnchorRect(flag, new Vector2(nx, 1f), new Vector2(nx, 1f), new Vector2(0.5f, 1f), new Vector2(0f, sagY), new Vector2(56f, 48f));
                var fImg = flag.GetComponent<Image>();
                fImg.sprite = pennantSprite;
                fImg.color = flagColors[i % flagColors.Length];
                fImg.raycastTarget = false;
                buntingFlags[i] = flag.GetComponent<RectTransform>();
            }

            // 2. Chunky Tilted Indie-Arcade Logo (Top-Left, leaving right 60% wide open for the 3D Food Truck!)
            var logoGroup = new GameObject("ArcadeLogoGroup", typeof(RectTransform));
            logoGroup.transform.SetParent(stage.transform, false);
            AnchorRect(logoGroup, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(68f, -86f), new Vector2(720f, 270f));
            logoGroup.transform.localRotation = Quaternion.Euler(0f, 0f, 2.5f);
            logoGroupRt = logoGroup.GetComponent<RectTransform>();

            // Line 1: "FOOD TRUCK" (Chunky warm cream with thick chocolate ink outline)
            var line1 = CreateOutlinedLogoText(logoGroup.transform, "LogoLine1", "FOOD TRUCK", displayFont, 76,
                new Color(1f, 0.97f, 0.88f, 1f), new Color(0.22f, 0.10f, 0.04f, 1f), new Vector2(5f, -5f));
            AnchorRect(line1.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(700f, 96f));

            // Line 2: "HUSTLE!" (Sizzling crispy gold with bold chili outline, oversized!)
            var line2 = CreateOutlinedLogoText(logoGroup.transform, "LogoLine2", "HUSTLE!", displayFont, 108,
                new Color(1f, 0.78f, 0.10f, 1f), new Color(0.68f, 0.14f, 0.06f, 1f), new Vector2(6f, -6f));
            AnchorRect(line2.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(6f, -82f), new Vector2(640f, 128f));

            // Playful tilted food-truck sticker stamp ("AYAM KOREA ALTHAF!")
            var sticker = new GameObject("StickerBadge", typeof(RectTransform), typeof(Image), typeof(Outline), typeof(Shadow));
            sticker.transform.SetParent(logoGroup.transform, false);
            AnchorRect(sticker, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(619f, -152f), new Vector2(304f, 52f));
            sticker.transform.localRotation = Quaternion.Euler(0f, 0f, -9f);
            sticker.GetComponent<Image>().color = new Color(0.88f, 0.20f, 0.14f, 1f);
            var stOut = sticker.GetComponent<Outline>();
            stOut.effectColor = new Color(1f, 0.96f, 0.86f, 1f);
            stOut.effectDistance = new Vector2(3f, -3f);
            var stSh = sticker.GetComponent<Shadow>();
            stSh.effectColor = new Color(0.12f, 0.05f, 0.02f, 0.55f);
            stSh.effectDistance = new Vector2(4f, -5f);
            var stTxt = CreateText(sticker.transform, "StampText", "AYAM KOREA ALTHAF!", displayFont, 20, TextAnchor.MiddleCenter, new Color(1f, 0.98f, 0.90f, 1f));
            Stretch(stTxt.gameObject);
            stickerRt = sticker.GetComponent<RectTransform>();

            // 3. Playful Lower-Left Action Dock (Juicy 3D Arcade Buttons + Compact Pill Row)
            var dock = new GameObject("ActionDock", typeof(RectTransform));
            dock.transform.SetParent(stage.transform, false);
            AnchorRect(dock, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(68f, 72f), new Vector2(540f, 310f));

            // Primary Continue Button (tall juicy green arcade button with sub-caption)
            continueButton = CreateArcadeButton(dock.transform, "ContinueArcadeBtn", "▶  LANJUTKAN", displayFont, 28,
                new Color(0.16f, 0.64f, 0.36f, 1f), new Color(0.09f, 0.38f, 0.20f, 1f), Color.white, new Vector2(450f, 82f), out var contMainLbl);
            AnchorRect(continueButton.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(450f, 82f));
            continueButton.transform.localRotation = Quaternion.Euler(0f, 0f, 1.0f);
            if (contMainLbl != null)
            {
                var rt = contMainLbl.GetComponent<RectTransform>();
                rt.offsetMin = new Vector2(16f, 24f);
                rt.offsetMax = new Vector2(-16f, -4f);
            }
            continueSubLabel = CreateText(continueButton.transform, "SubLabel", "", bodyFont, 15, TextAnchor.MiddleCenter, new Color(0.88f, 1f, 0.90f, 1f));
            continueSubLabel.fontStyle = FontStyle.Bold;
            AnchorRect(continueSubLabel.gameObject, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 9f), new Vector2(-20f, 24f));

            // Primary New Game Button (juicy chili-orange arcade button)
            playButton = CreateArcadeButton(dock.transform, "PlayArcadeBtn", "★  MULAI BARU", displayFont, 26,
                new Color(0.92f, 0.30f, 0.14f, 1f), new Color(0.56f, 0.14f, 0.05f, 1f), Color.white, new Vector2(450f, 68f), out _);
            AnchorRect(playButton.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -98f), new Vector2(450f, 68f));
            playButton.transform.localRotation = Quaternion.Euler(0f, 0f, -0.8f);

            // Compact 2x2 Utility Grid underneath (Slot, Pengaturan, Cara Main, Keluar)
            saveLoadButton = CreateArcadeButton(dock.transform, "SlotPillBtn", "MUAT SLOT", displayFont, 18,
                new Color(0.98f, 0.72f, 0.14f, 1f), new Color(0.68f, 0.44f, 0.04f, 1f), new Color(0.22f, 0.12f, 0.04f, 1f), new Vector2(218f, 52f), out _);
            AnchorRect(saveLoadButton.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -182f), new Vector2(218f, 52f));

            settingsButton = CreateArcadeButton(dock.transform, "SettingsPillBtn", "PENGATURAN", displayFont, 18,
                new Color(0.20f, 0.52f, 0.78f, 1f), new Color(0.11f, 0.30f, 0.48f, 1f), Color.white, new Vector2(218f, 52f), out _);
            AnchorRect(settingsButton.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(232f, -182f), new Vector2(218f, 52f));

            howToPlayButton = CreateArcadeButton(dock.transform, "HelpPillBtn", "CARA MAIN", displayFont, 18,
                new Color(1f, 0.95f, 0.84f, 1f), new Color(0.72f, 0.62f, 0.48f, 1f), new Color(0.22f, 0.13f, 0.06f, 1f), new Vector2(218f, 52f), out _);
            AnchorRect(howToPlayButton.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -246f), new Vector2(218f, 52f));

            quitButton = CreateArcadeButton(dock.transform, "QuitPillBtn", "KELUAR", displayFont, 18,
                new Color(0.26f, 0.18f, 0.14f, 1f), new Color(0.12f, 0.07f, 0.05f, 1f), new Color(1f, 0.92f, 0.84f, 1f), new Vector2(218f, 52f), out _);
            AnchorRect(quitButton.gameObject, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(232f, -246f), new Vector2(218f, 52f));

            // 4. Compact Jukebox Pill at Bottom-Right (next to Volume slider)
            var jukebox = new GameObject("JukeboxPill", typeof(RectTransform), typeof(Image), typeof(Outline));
            jukebox.transform.SetParent(stage.transform, false);
            AnchorRect(jukebox, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-318f, 24f), new Vector2(310f, 44f));
            jukebox.GetComponent<Image>().color = new Color(0.16f, 0.10f, 0.06f, 0.88f);
            var jbOut = jukebox.GetComponent<Outline>();
            jbOut.effectColor = new Color(1f, 0.78f, 0.22f, 0.85f);
            jbOut.effectDistance = new Vector2(2f, -2f);

            nowPlayingLabel = CreateText(jukebox.transform, "TrackText", "♫ Cozy Kitchen", bodyFont, 15, TextAnchor.MiddleLeft, new Color(1f, 0.95f, 0.82f, 1f));
            nowPlayingLabel.fontStyle = FontStyle.Bold;
            AnchorRect(nowPlayingLabel.gameObject, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(-88f, 0f));

            var nextBtnGo = new GameObject("NextTrackBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            nextBtnGo.transform.SetParent(jukebox.transform, false);
            AnchorRect(nextBtnGo, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-8f, 0f), new Vector2(68f, 30f));
            var ntImg = nextBtnGo.GetComponent<Image>();
            ntImg.color = new Color(0.90f, 0.28f, 0.14f, 1f);
            var ntBtn = nextBtnGo.GetComponent<Button>();
            ntBtn.targetGraphic = ntImg;
            var ntLbl = CreateText(nextBtnGo.transform, "Lbl", "GANTI", displayFont, 13, TextAnchor.MiddleCenter, Color.white);
            Stretch(ntLbl.gameObject);
            ntBtn.onClick.AddListener(OnQuickNextBgmClicked);
        }

        void RefreshContinueButtonLayout()
        {
            bool hasSave = SaveSystem.Load(out var save);
            if (continueButton != null)
            {
                continueButton.gameObject.SetActive(hasSave);
                if (hasSave && continueSubLabel != null)
                {
                    var dist = SaveSystem.FindDistrictById(save.activeDistrictId);
                    string city = !string.IsNullOrEmpty(dist.displayName) ? dist.displayName : "Yogyakarta";
                    continueSubLabel.text = $"Hari {save.currentDay}/{GameManager.MaxChallengeDays}  •  {city}  •  {CurrencyFormatter.FormatCompact(save.balance)}";
                }
            }

            if (playButton != null)
            {
                var lbl = playButton.transform.Find("Label")?.GetComponent<Text>();
                if (lbl != null)
                    lbl.text = hasSave ? "★  MULAI BARU" : "▶  MULAI JUALAN!";

                var prt = playButton.GetComponent<RectTransform>();
                prt.anchoredPosition = new Vector2(0f, hasSave ? -98f : -12f);
            }

            float gridTop = hasSave ? -182f : -104f;
            SetY(saveLoadButton, gridTop);
            SetY(settingsButton, gridTop);
            SetY(howToPlayButton, gridTop - 64f);
            SetY(quitButton, gridTop - 64f);

            RefreshNowPlaying();
        }

        static void SetY(Button btn, float y)
        {
            if (btn == null) return;
            var rt = btn.GetComponent<RectTransform>();
            rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, y);
        }

        void RefreshNowPlaying()
        {
            if (nowPlayingLabel != null)
                nowPlayingLabel.text = $"♫ {AudioManager.GetBgmTrackName(GameSettings.BgmTrackIndex)}";

            float vol = AudioManager.Instance != null ? AudioManager.Instance.MasterVolume : GameSettings.MasterVolume;
            if (volumeSlider != null) volumeSlider.SetValueWithoutNotify(vol);
            RefreshMuteIcon(vol);
        }

        void ActivateExteriorTitleCamera()
        {
            if (cachedPlayerCam == null)
            {
                var fps = FindAnyObjectByType<PlayerFPSController>();
                if (fps != null) cachedPlayerCam = fps.GetComponentInChildren<Camera>(true);
            }

            if (cachedPlayerCam != null)
            {
                playerCamWasEnabled = cachedPlayerCam.enabled;
                cachedPlayerCam.enabled = false;
            }

            if (titleCam == null)
            {
                var camGo = new GameObject("TitleExteriorShowcaseCamera");
                titleCam = camGo.AddComponent<Camera>();
                titleCam.fieldOfView = 46f;
                titleCam.nearClipPlane = 0.1f;
                titleCam.farClipPlane = 200f;
                titleCam.depth = 5f;
            }

            titleCam.transform.position = TruckCamBasePos;
            titleCam.transform.LookAt(TruckCamLookAt);
            titleCam.gameObject.SetActive(true);
            MoveBackdropBehindTruck();
        }

        void MoveBackdropBehindTruck()
        {
            if (backdropMoved) return;
            var rig = GameObject.Find("Exterior_Backdrop_Rig");
            if (rig == null) return;

            backdropCenter = rig.transform.Find("Backdrop_Center");
            var left = rig.transform.Find("Backdrop_Left");
            var right = rig.transform.Find("Backdrop_Right");
            if (backdropCenter == null) return;

            savedCenterPos = backdropCenter.position;
            savedCenterRot = backdropCenter.rotation;
            savedCenterScale = backdropCenter.localScale;

            // Place panel square to the title camera's sightline behind the truck so it fills the whole background
            Vector3 viewXZ = TruckCamLookAt - TruckCamBasePos;
            viewXZ.y = 0f;
            viewXZ.Normalize();
            Vector3 centerPos = TruckCamBasePos + viewXZ * 15.5f;
            centerPos.y = 3.4f;
            backdropCenter.position = centerPos;
            backdropCenter.rotation = Quaternion.LookRotation(viewXZ, Vector3.up);
            backdropCenter.localScale = new Vector3(32f, 18f, 1f);

            backdropSides = new[] { left, right };
            foreach (var s in backdropSides)
                if (s != null) s.gameObject.SetActive(false);

            backdropMoved = true;
        }

        void RestoreBackdrop()
        {
            if (!backdropMoved) return;
            if (backdropCenter != null)
            {
                backdropCenter.position = savedCenterPos;
                backdropCenter.rotation = savedCenterRot;
                backdropCenter.localScale = savedCenterScale;
            }
            if (backdropSides != null)
                foreach (var s in backdropSides)
                    if (s != null) s.gameObject.SetActive(true);
            backdropMoved = false;
        }

        void DeactivateExteriorTitleCamera()
        {
            if (titleCam != null)
                titleCam.gameObject.SetActive(false);

            RestoreBackdrop();

            if (cachedPlayerCam != null && playerCamWasEnabled)
                cachedPlayerCam.enabled = true;
        }

        void OnEnable()
        {
            GameSettings.OnSettingsChanged += RefreshNowPlaying;
            SettingsModalUI.HideIfOpen();
            SaveLoadModalUI.HideIfOpen();
            HowToPlayModalUI.HideIfOpen();

            RefreshContinueButtonLayout();
            ActivateExteriorTitleCamera();

            if (continueButton != null && continueButton.gameObject.activeSelf)
                StartCoroutine(UIJuiceAnimator.PopScale(continueButton.GetComponent<RectTransform>(), 0.80f, 0.25f, 0.06f));
            if (playButton != null)
                StartCoroutine(UIJuiceAnimator.PopScale(playButton.GetComponent<RectTransform>(), 0.80f, 0.25f, 0.12f));

            var defaultFocus = (continueButton != null && continueButton.gameObject.activeSelf) ? continueButton : playButton;
            if (defaultFocus != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(defaultFocus.gameObject);
        }

        void OnDisable()
        {
            GameSettings.OnSettingsChanged -= RefreshNowPlaying;
            DeactivateExteriorTitleCamera();
        }

        void OnDestroy()
        {
            RestoreBackdrop();
            if (titleCam != null) Destroy(titleCam.gameObject);
        }

        void Update()
        {
            float t = Time.unscaledTime;

            // Playful bouncy tilt on logo & sticker
            if (logoGroupRt != null)
            {
                float s = 1f + Mathf.Sin(t * 2.4f) * 0.016f;
                logoGroupRt.localScale = new Vector3(s, s, 1f);
                logoGroupRt.localRotation = Quaternion.Euler(0f, 0f, 2.5f + Mathf.Sin(t * 1.3f) * 0.8f);
            }
            if (stickerRt != null)
            {
                float ss = 1f + Mathf.Sin(t * 3.8f) * 0.03f;
                stickerRt.localScale = new Vector3(ss, ss, 1f);
            }

            // Gentle breeze sway on carnival bunting flags
            if (buntingFlags != null)
            {
                for (int i = 0; i < buntingFlags.Length; i++)
                {
                    if (buntingFlags[i] == null) continue;
                    float sway = Mathf.Sin(t * 2.2f + i * 0.55f) * 6.5f;
                    buntingFlags[i].localRotation = Quaternion.Euler(0f, 0f, sway);
                }
            }

            // Gentle cinematic exterior handheld drift looking at the 3D Food Truck
            if (titleCam != null && titleCam.gameObject.activeSelf)
            {
                Vector3 offset = new Vector3(
                    Mathf.Sin(t * 0.42f) * 0.35f,
                    Mathf.Sin(t * 0.65f) * 0.08f,
                    Mathf.Cos(t * 0.36f) * 0.22f);
                titleCam.transform.position = TruckCamBasePos + offset;
                titleCam.transform.LookAt(TruckCamLookAt);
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

        static Button CreateArcadeButton(Transform parent, string name, string label, Font font, int size, Color topColor, Color lipColor, Color textColor, Vector2 dims, out Text labelText)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline), typeof(Shadow));
            go.transform.SetParent(parent, false);

            // Chunky dark ink outline + arcade bottom drop-shadow
            var img = go.GetComponent<Image>();
            img.color = topColor;
            var outl = go.GetComponent<Outline>();
            outl.effectColor = new Color(0.18f, 0.09f, 0.04f, 1f);
            outl.effectDistance = new Vector2(3f, -3f);
            var sh = go.GetComponent<Shadow>();
            sh.effectColor = lipColor;
            sh.effectDistance = new Vector2(0f, -7f);

            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            var cb = btn.colors;
            cb.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
            cb.pressedColor = new Color(0.86f, 0.86f, 0.86f, 1f);
            btn.colors = cb;

            // Glossy top highlight strip for playful arcade button feel
            var shine = new GameObject("TopShine", typeof(RectTransform), typeof(Image));
            shine.transform.SetParent(go.transform, false);
            AnchorRect(shine, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -3f), new Vector2(-10f, 7f));
            var sImg = shine.GetComponent<Image>();
            sImg.color = new Color(1f, 1f, 1f, 0.22f);
            sImg.raycastTarget = false;

            labelText = CreateText(go.transform, "Label", label, font, size, TextAnchor.MiddleCenter, textColor);
            Stretch(labelText.gameObject);
            return btn;
        }

        static Text CreateOutlinedLogoText(Transform parent, string name, string content, Font font, int size, Color fill, Color outlineColor, Vector2 outlineDist)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(Outline), typeof(Shadow));
            go.transform.SetParent(parent, false);
            var txt = go.GetComponent<Text>();
            txt.font = font;
            txt.fontSize = size;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleLeft;
            txt.color = fill;
            txt.text = content;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;

            var outl = go.GetComponent<Outline>();
            outl.effectColor = outlineColor;
            outl.effectDistance = outlineDist;

            var sh = go.GetComponent<Shadow>();
            sh.effectColor = new Color(0.10f, 0.04f, 0.02f, 0.80f);
            sh.effectDistance = new Vector2(8f, -9f);
            return txt;
        }

        static Sprite CreatePennantSprite()
        {
            const int w = 64;
            const int h = 64;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            var pixels = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                // Triangle pointing down: y=h-1 is top (full width), y=0 is tip (center)
                float v = (float)y / (h - 1); // 0 at bottom tip, 1 at top
                float halfW = (w * 0.5f) * v;
                float cx = (w - 1) * 0.5f;
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Abs(x - cx);
                    bool inside = dx <= halfW;
                    bool border = inside && (dx >= halfW - 3f || y >= h - 4);
                    pixels[y * w + x] = !inside
                        ? Color.clear
                        : (border ? new Color(0.22f, 0.12f, 0.06f, 0.9f) : Color.white);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 1f));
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
