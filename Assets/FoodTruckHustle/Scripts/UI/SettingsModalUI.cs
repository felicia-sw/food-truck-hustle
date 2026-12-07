using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace FoodTruckHustle
{
    /// <summary>
    /// Tabbed Settings modal accessible from both the Title Screen and Pause Menu.
    /// Covers Audio & BGM selection (4 tracks), Controls & Camera (Sensitivity, Invert Y, FOV, HUD Scale),
    /// and Graphics & Performance (Target FPS, V-Sync, FPS Counter, Fullscreen, Quality, Colorblind).
    /// </summary>
    public class SettingsModalUI : MonoBehaviour
    {
        static SettingsModalUI instance;
        static int lastClosedFrame = -10;

        public static bool IsOpen => instance != null && instance.gameObject.activeInHierarchy;
        public static bool IsOpenOrClosedThisFrame => IsOpen || Time.frameCount == lastClosedFrame;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            instance = null;
            lastClosedFrame = -10;
        }

        // Tabs
        GameObject[] tabPanels;
        Image[] tabBgImages;
        Text[] tabLabels;
        int activeTab;

        // Audio controls
        Slider masterSlider;
        Text masterVal;
        Slider musicSlider;
        Text musicVal;
        Slider sfxSlider;
        Text sfxVal;
        Text bgmTrackLabel;

        // Controls & Camera
        Slider sensSlider;
        Text sensVal;
        Button invertYBtn;
        Text invertYLabel;
        Slider fovSlider;
        Text fovVal;
        Slider hudScaleSlider;
        Text hudScaleVal;

        // Graphics & FPS
        Text fpsCapLabel;
        Button vsyncBtn;
        Text vsyncLabel;
        Button showFpsBtn;
        Text showFpsLabel;
        Button fullscreenBtn;
        Text fullscreenLabel;
        Text qualityLabel;
        Button colorblindBtn;
        Text colorblindLabel;

        Button closeButton;

        static readonly Color TabActiveBg = new Color(0.84f, 0.25f, 0.11f, 1f);
        static readonly Color TabIdleBg = new Color(0.91f, 0.84f, 0.72f, 1f);
        static readonly Color ToggleOnBg = new Color(0.18f, 0.56f, 0.28f, 1f);
        static readonly Color ToggleOffBg = new Color(0.42f, 0.34f, 0.28f, 1f);

        public static void Show(Transform canvasRoot)
        {
            if (instance == null)
                instance = BuildModal(canvasRoot);

            instance.SyncFromSettings();
            instance.SelectTab(instance.activeTab);
            instance.gameObject.SetActive(true);
            instance.transform.SetAsLastSibling();
            if (instance.closeButton != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(instance.closeButton.gameObject);
        }

        public static void HideIfOpen()
        {
            if (instance != null && instance.gameObject.activeSelf)
                instance.Close();
        }

        void Update()
        {
            if (!gameObject.activeInHierarchy) return;
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
                Close();
        }

        void Close()
        {
            lastClosedFrame = Time.frameCount;
            PlayerPrefs.Save();
            GameEvents.RaisePlaySfx("click");
            gameObject.SetActive(false);
        }

        void SelectTab(int idx)
        {
            activeTab = Mathf.Clamp(idx, 0, tabPanels.Length - 1);
            for (int i = 0; i < tabPanels.Length; i++)
            {
                bool on = i == activeTab;
                if (tabPanels[i] != null) tabPanels[i].SetActive(on);
                if (tabBgImages[i] != null) tabBgImages[i].color = on ? TabActiveBg : TabIdleBg;
                if (tabLabels[i] != null) tabLabels[i].color = on ? Color.white : new Color(0.24f, 0.15f, 0.08f, 1f);
            }
        }

        void SyncFromSettings()
        {
            if (masterSlider != null) masterSlider.SetValueWithoutNotify(GameSettings.MasterVolume);
            if (masterVal != null) masterVal.text = $"{Mathf.RoundToInt(GameSettings.MasterVolume * 100f)}%";

            if (musicSlider != null) musicSlider.SetValueWithoutNotify(GameSettings.MusicVolume);
            if (musicVal != null) musicVal.text = $"{Mathf.RoundToInt(GameSettings.MusicVolume * 100f)}%";

            if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(GameSettings.SfxVolume);
            if (sfxVal != null) sfxVal.text = $"{Mathf.RoundToInt(GameSettings.SfxVolume * 100f)}%";

            int trk = GameSettings.BgmTrackIndex;
            if (bgmTrackLabel != null)
                bgmTrackLabel.text = $"{trk + 1}/{AudioManager.BgmTrackCount}  •  {AudioManager.GetBgmTrackName(trk)}";

            if (sensSlider != null) sensSlider.SetValueWithoutNotify(GameSettings.MouseSensitivity);
            if (sensVal != null) sensVal.text = $"{GameSettings.MouseSensitivity:F2}x";

            ApplyToggleVisual(invertYBtn, invertYLabel, GameSettings.InvertY);

            if (fovSlider != null) fovSlider.SetValueWithoutNotify(GameSettings.FieldOfView);
            if (fovVal != null) fovVal.text = $"{Mathf.RoundToInt(GameSettings.FieldOfView)}°";

            if (hudScaleSlider != null) hudScaleSlider.SetValueWithoutNotify(GameSettings.HudScale);
            if (hudScaleVal != null) hudScaleVal.text = $"{Mathf.RoundToInt(GameSettings.HudScale * 100f)}%";

            if (fpsCapLabel != null) fpsCapLabel.text = GameSettings.FormatFpsLabel(GameSettings.TargetFps);
            ApplyToggleVisual(vsyncBtn, vsyncLabel, GameSettings.VSync);
            ApplyToggleVisual(showFpsBtn, showFpsLabel, GameSettings.ShowFpsCounter);
            ApplyToggleVisual(fullscreenBtn, fullscreenLabel, GameSettings.Fullscreen);

            string[] qNames = QualitySettings.names;
            int qIdx = Mathf.Clamp(GameSettings.QualityLevel, 0, Mathf.Max(0, qNames.Length - 1));
            if (qualityLabel != null) qualityLabel.text = qNames.Length > 0 ? qNames[qIdx] : "Default";

            ApplyToggleVisual(colorblindBtn, colorblindLabel, GameSettings.ColorblindMode);
        }

        static void ApplyToggleVisual(Button btn, Text lbl, bool on)
        {
            if (btn != null && btn.targetGraphic is Image img)
                img.color = on ? ToggleOnBg : ToggleOffBg;
            if (lbl != null)
                lbl.text = on ? "AKTIF" : "NONAKTIF";
        }

        void StepBgmTrack(int delta)
        {
            int count = AudioManager.BgmTrackCount;
            int next = (GameSettings.BgmTrackIndex + delta + count) % count;
            GameSettings.BgmTrackIndex = next;
            GameEvents.RaisePlaySfx("click");
            SyncFromSettings();
        }

        void StepFpsCap(int delta)
        {
            var opts = GameSettings.FpsOptions;
            int cur = System.Array.IndexOf(opts, GameSettings.TargetFps);
            if (cur < 0) cur = 1; // default 60
            int next = (cur + delta + opts.Length) % opts.Length;
            GameSettings.TargetFps = opts[next];
            GameEvents.RaisePlaySfx("click");
            SyncFromSettings();
        }

        void StepQuality(int delta)
        {
            int count = Mathf.Max(1, QualitySettings.names.Length);
            int next = (GameSettings.QualityLevel + delta + count) % count;
            GameSettings.QualityLevel = next;
            GameEvents.RaisePlaySfx("click");
            SyncFromSettings();
        }

        static SettingsModalUI BuildModal(Transform parentCanvas)
        {
            Font displayFont = FindFont("Fredoka");
            Font bodyFont = FindFont("Nunito");

            var rootGo = new GameObject("SettingsModal_Overlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            if (parentCanvas != null) rootGo.transform.SetParent(parentCanvas, false);

            var canvas = rootGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = 120;

            var scaler = rootGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var modal = rootGo.AddComponent<SettingsModalUI>();

            var scrim = new GameObject("Scrim", typeof(RectTransform), typeof(Image));
            scrim.transform.SetParent(rootGo.transform, false);
            Stretch(scrim);
            scrim.GetComponent<Image>().color = new Color(0.06f, 0.04f, 0.03f, 0.78f);

            var card = new GameObject("SettingsCard", typeof(RectTransform), typeof(Image), typeof(Outline));
            card.transform.SetParent(scrim.transform, false);
            AnchorRect(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960f, 670f));
            card.GetComponent<Image>().color = new Color(0.99f, 0.95f, 0.88f, 1f);
            var outl = card.GetComponent<Outline>();
            outl.effectColor = new Color(0.24f, 0.14f, 0.07f, 1f);
            outl.effectDistance = new Vector2(3f, -3f);

            // Header
            var header = new GameObject("Header", typeof(RectTransform), typeof(Image));
            header.transform.SetParent(card.transform, false);
            AnchorRect(header, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 70f));
            header.GetComponent<Image>().color = new Color(0.24f, 0.14f, 0.08f, 1f);
            var titleTxt = CreateText(header.transform, "Title", "PENGATURAN PERMAINAN", displayFont, 27, TextAnchor.MiddleCenter, new Color(1f, 0.92f, 0.72f, 1f));
            Stretch(titleTxt.gameObject);

            // Tab Strip
            string[] tabTitles = { "AUDIO & MUSIK", "KONTROL & KAMERA", "GRAFIS & FPS" };
            modal.tabPanels = new GameObject[3];
            modal.tabBgImages = new Image[3];
            modal.tabLabels = new Text[3];

            for (int i = 0; i < 3; i++)
            {
                int tabIdx = i;
                var tabBtn = CreateButton(card.transform, $"Tab_{i}", tabTitles[i], displayFont, 18, TabIdleBg, new Color(0.24f, 0.15f, 0.08f, 1f));
                float x = -302f + (i * 302f);
                AnchorRect(tabBtn.gameObject, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(x, -86f), new Vector2(286f, 46f));
                tabBtn.onClick.AddListener(() => { GameEvents.RaisePlaySfx("click"); modal.SelectTab(tabIdx); });
                modal.tabBgImages[i] = tabBtn.GetComponent<Image>();
                modal.tabLabels[i] = tabBtn.GetComponentInChildren<Text>(true);

                var panel = new GameObject($"TabPanel_{i}", typeof(RectTransform));
                panel.transform.SetParent(card.transform, false);
                AnchorRect(panel, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(880f, 420f));
                modal.tabPanels[i] = panel;
            }

            // --- TAB 0: AUDIO & MUSIK ---
            var p0 = modal.tabPanels[0].transform;
            BuildSliderRow(p0, "Master Volume", 0, 0f, 1f, displayFont, bodyFont, out modal.masterSlider, out modal.masterVal,
                v => { GameSettings.MasterVolume = v; modal.masterVal.text = $"{Mathf.RoundToInt(v * 100f)}%"; });
            BuildSliderRow(p0, "Volume Musik (BGM)", 1, 0f, 1f, displayFont, bodyFont, out modal.musicSlider, out modal.musicVal,
                v => { GameSettings.MusicVolume = v; modal.musicVal.text = $"{Mathf.RoundToInt(v * 100f)}%"; });
            BuildSliderRow(p0, "Volume Efek (SFX)", 2, 0f, 1f, displayFont, bodyFont, out modal.sfxSlider, out modal.sfxVal,
                v => { GameSettings.SfxVolume = v; modal.sfxVal.text = $"{Mathf.RoundToInt(v * 100f)}%"; });
            BuildCycleRow(p0, "Pilih Musik BGM (4 Lagu)", 3, displayFont, bodyFont, out modal.bgmTrackLabel,
                () => modal.StepBgmTrack(-1), () => modal.StepBgmTrack(1));

            var bgmNote = CreateText(p0, "BgmHint", "Tip: Musik langsung berganti saat dipilih agar kamu bisa dengar preview-nya!", bodyFont, 15, TextAnchor.MiddleCenter, new Color(0.48f, 0.34f, 0.20f, 1f));
            AnchorRect(bgmNote.gameObject, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -334f), new Vector2(820f, 28f));

            // Easter Egg replay row in Settings
            var eeRow = CreateRowBg(p0, "Row_EasterEggReplay", 4, rowSpacing: 82f, rowHeight: 56f);
            var eeRt = eeRow.GetComponent<RectTransform>();
            eeRt.anchoredPosition = new Vector2(0f, -372f);
            var eeLbl = CreateText(eeRow.transform, "Label", "Easter Egg: Computer Graphic TV", displayFont, 18, TextAnchor.MiddleLeft, new Color(0.22f, 0.13f, 0.08f, 1f));
            AnchorRect(eeLbl.gameObject, new Vector2(0f, 0f), new Vector2(0.62f, 1f), new Vector2(0f, 0.5f), new Vector2(20f, 0f), new Vector2(-20f, 0f));
            var eeBtn = CreateButton(eeRow.transform, "ReplayEasterEggSettingsBtn", "PUTAR ULANG", displayFont, 16, new Color(0.84f, 0.16f, 0.12f, 1f), Color.white);
            AnchorRect(eeBtn.gameObject, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-18f, 0f), new Vector2(190f, 38f));
            eeBtn.onClick.AddListener(() =>
            {
                GameEvents.RaisePlaySfx("click");
                modal.Close();
                AlthafGorengEasterEggUI.Trigger();
            });

            // --- TAB 1: KONTROL & KAMERA ---
            var p1 = modal.tabPanels[1].transform;
            BuildSliderRow(p1, "Sensitivitas Mouse", 0, 0.2f, 3.0f, displayFont, bodyFont, out modal.sensSlider, out modal.sensVal,
                v => { GameSettings.MouseSensitivity = v; modal.sensVal.text = $"{v:F2}x"; });
            BuildToggleRow(p1, "Balik Sumbu Y (Invert Y)", 1, displayFont, out modal.invertYBtn, out modal.invertYLabel,
                () => { GameSettings.InvertY = !GameSettings.InvertY; GameEvents.RaisePlaySfx("click"); modal.SyncFromSettings(); });
            BuildSliderRow(p1, "Sudut Pandang (FOV)", 2, 55f, 90f, displayFont, bodyFont, out modal.fovSlider, out modal.fovVal,
                v => { GameSettings.FieldOfView = v; modal.fovVal.text = $"{Mathf.RoundToInt(v)}°"; });
            BuildSliderRow(p1, "Skala HUD", 3, 0.8f, 1.2f, displayFont, bodyFont, out modal.hudScaleSlider, out modal.hudScaleVal,
                v => { GameSettings.HudScale = v; modal.hudScaleVal.text = $"{Mathf.RoundToInt(v * 100f)}%"; });

            // --- TAB 2: GRAFIS & FPS ---
            var p2 = modal.tabPanels[2].transform;
            BuildCycleRow(p2, "Batas FPS (Target FPS)", 0, displayFont, bodyFont, out modal.fpsCapLabel,
                () => modal.StepFpsCap(-1), () => modal.StepFpsCap(1), rowSpacing: 64f, rowHeight: 56f);
            BuildToggleRow(p2, "V-Sync", 1, displayFont, out modal.vsyncBtn, out modal.vsyncLabel,
                () => { GameSettings.VSync = !GameSettings.VSync; GameEvents.RaisePlaySfx("click"); modal.SyncFromSettings(); }, rowSpacing: 64f, rowHeight: 56f);
            BuildToggleRow(p2, "Tampilkan Penghitung FPS", 2, displayFont, out modal.showFpsBtn, out modal.showFpsLabel,
                () => { GameSettings.ShowFpsCounter = !GameSettings.ShowFpsCounter; GameEvents.RaisePlaySfx("click"); modal.SyncFromSettings(); }, rowSpacing: 64f, rowHeight: 56f);
            BuildToggleRow(p2, "Layar Penuh (Fullscreen)", 3, displayFont, out modal.fullscreenBtn, out modal.fullscreenLabel,
                () => { GameSettings.Fullscreen = !GameSettings.Fullscreen; GameEvents.RaisePlaySfx("click"); modal.SyncFromSettings(); }, rowSpacing: 64f, rowHeight: 56f);
            BuildCycleRow(p2, "Kualitas Grafis", 4, displayFont, bodyFont, out modal.qualityLabel,
                () => modal.StepQuality(-1), () => modal.StepQuality(1), rowSpacing: 64f, rowHeight: 56f);
            BuildToggleRow(p2, "Mode Ramah Buta Warna", 5, displayFont, out modal.colorblindBtn, out modal.colorblindLabel,
                () => { GameSettings.ColorblindMode = !GameSettings.ColorblindMode; GameEvents.RaisePlaySfx("click"); modal.SyncFromSettings(); }, rowSpacing: 64f, rowHeight: 56f);

            // Footer buttons
            var resetBtn = CreateButton(card.transform, "ResetBtn", "RESET DEFAULT", displayFont, 18, new Color(0.84f, 0.45f, 0.12f, 1f), Color.white);
            AnchorRect(resetBtn.gameObject, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-135f, 22f), new Vector2(230f, 48f));
            resetBtn.onClick.AddListener(() =>
            {
                GameSettings.ResetToDefaults();
                GameEvents.RaisePlaySfx("click");
                modal.SyncFromSettings();
            });

            modal.closeButton = CreateButton(card.transform, "CloseBtn", "TUTUP [ESC]", displayFont, 18, new Color(0.24f, 0.15f, 0.09f, 1f), Color.white);
            AnchorRect(modal.closeButton.gameObject, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(135f, 22f), new Vector2(230f, 48f));
            modal.closeButton.onClick.AddListener(modal.Close);

            return modal;
        }

        static GameObject CreateRowBg(Transform parent, string name, int rowIdx, float rowSpacing = 82f, float rowHeight = 68f)
        {
            var row = new GameObject(name, typeof(RectTransform), typeof(Image));
            row.transform.SetParent(parent, false);
            AnchorRect(row, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -rowIdx * rowSpacing), new Vector2(860f, rowHeight));
            row.GetComponent<Image>().color = new Color(0.95f, 0.89f, 0.78f, 1f);
            return row;
        }

        static void BuildSliderRow(Transform parent, string label, int rowIdx, float min, float max, Font displayFont, Font bodyFont, out Slider slider, out Text valText, Action<float> onChanged)
        {
            var row = CreateRowBg(parent, $"Row_{label}", rowIdx);
            var lbl = CreateText(row.transform, "Label", label, displayFont, 19, TextAnchor.MiddleLeft, new Color(0.22f, 0.14f, 0.08f, 1f));
            AnchorRect(lbl.gameObject, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(22f, 0f), new Vector2(310f, 40f));

            slider = CreateSlider(row.transform, min, max);
            AnchorRect(slider.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(85f, 0f), new Vector2(340f, 28f));
            slider.onValueChanged.AddListener(v => onChanged(v));

            valText = CreateText(row.transform, "Value", "", bodyFont, 18, TextAnchor.MiddleRight, new Color(0.24f, 0.14f, 0.08f, 1f));
            valText.fontStyle = FontStyle.Bold;
            AnchorRect(valText.gameObject, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-22f, 0f), new Vector2(110f, 36f));
        }

        static void BuildToggleRow(Transform parent, string label, int rowIdx, Font displayFont, out Button btn, out Text btnLabel, Action onClick, float rowSpacing = 82f, float rowHeight = 68f)
        {
            var row = CreateRowBg(parent, $"Row_{label}", rowIdx, rowSpacing, rowHeight);
            var lbl = CreateText(row.transform, "Label", label, displayFont, 19, TextAnchor.MiddleLeft, new Color(0.22f, 0.14f, 0.08f, 1f));
            AnchorRect(lbl.gameObject, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(22f, 0f), new Vector2(460f, 40f));

            btn = CreateButton(row.transform, "ToggleBtn", "NONAKTIF", displayFont, 17, ToggleOffBg, Color.white);
            AnchorRect(btn.gameObject, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-24f, 0f), new Vector2(180f, 40f));
            btn.onClick.AddListener(() => onClick());
            btnLabel = btn.GetComponentInChildren<Text>(true);
        }

        static void BuildCycleRow(Transform parent, string label, int rowIdx, Font displayFont, Font bodyFont, out Text valueText, Action onPrev, Action onNext, float rowSpacing = 82f, float rowHeight = 68f)
        {
            var row = CreateRowBg(parent, $"Row_{label}", rowIdx, rowSpacing, rowHeight);
            var lbl = CreateText(row.transform, "Label", label, displayFont, 19, TextAnchor.MiddleLeft, new Color(0.22f, 0.14f, 0.08f, 1f));
            AnchorRect(lbl.gameObject, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(22f, 0f), new Vector2(330f, 40f));

            var prevBtn = CreateButton(row.transform, "PrevBtn", "<", displayFont, 22, new Color(0.24f, 0.15f, 0.09f, 1f), Color.white);
            AnchorRect(prevBtn.gameObject, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-396f, 0f), new Vector2(48f, 40f));
            prevBtn.onClick.AddListener(() => onPrev());

            var valBg = new GameObject("ValueBox", typeof(RectTransform), typeof(Image));
            valBg.transform.SetParent(row.transform, false);
            AnchorRect(valBg, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-80f, 0f), new Vector2(308f, 40f));
            valBg.GetComponent<Image>().color = new Color(1f, 0.98f, 0.93f, 1f);

            valueText = CreateText(valBg.transform, "ValueLabel", "", bodyFont, 16, TextAnchor.MiddleCenter, new Color(0.18f, 0.11f, 0.06f, 1f));
            valueText.fontStyle = FontStyle.Bold;
            Stretch(valueText.gameObject);

            var nextBtn = CreateButton(row.transform, "NextBtn", ">", displayFont, 22, new Color(0.24f, 0.15f, 0.09f, 1f), Color.white);
            AnchorRect(nextBtn.gameObject, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-24f, 0f), new Vector2(48f, 40f));
            nextBtn.onClick.AddListener(() => onNext());
        }

        static Slider CreateSlider(Transform parent, float min, float max)
        {
            var go = new GameObject("Slider", typeof(RectTransform), typeof(Slider));
            go.transform.SetParent(parent, false);
            var slider = go.GetComponent<Slider>();
            slider.minValue = min;
            slider.maxValue = max;

            var bg = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(go.transform, false);
            AnchorRect(bg, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 12f));
            bg.GetComponent<Image>().color = new Color(0.76f, 0.67f, 0.55f, 1f);

            var fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(go.transform, false);
            Stretch(fillArea);
            var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fill.transform.SetParent(fillArea.transform, false);
            AnchorRect(fill, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 12f));
            fill.GetComponent<Image>().color = new Color(0.84f, 0.25f, 0.11f, 1f);

            var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
            handleArea.transform.SetParent(go.transform, false);
            Stretch(handleArea);
            var handle = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            handle.transform.SetParent(handleArea.transform, false);
            AnchorRect(handle, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(22f, 28f));
            handle.GetComponent<Image>().color = new Color(0.24f, 0.14f, 0.08f, 1f);

            slider.fillRect = fill.GetComponent<RectTransform>();
            slider.handleRect = handle.GetComponent<RectTransform>();
            slider.targetGraphic = handle.GetComponent<Image>();
            return slider;
        }

        static Button CreateButton(Transform parent, string name, string label, Font font, int size, Color bg, Color fg)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = bg;
            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            var txt = CreateText(go.transform, "Label", label, font, size, TextAnchor.MiddleCenter, fg);
            Stretch(txt.gameObject);
            return btn;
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
