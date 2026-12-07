using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.Video;

namespace FoodTruckHustle
{
    /// <summary>
    /// Secret Breaking News TV broadcast Easter Egg ("Althaf Goreng") triggered by pressing [F]
    /// while aiming at a FryerStation. Plays StreamingAssets/Cutscenes/easter_egg_althaf_goreng.mp4
    /// and lets the player replay or resume cooking with zero progress lost.
    /// </summary>
    public class AlthafGorengEasterEggUI : MonoBehaviour
    {
        const string VideoFileName = "easter_egg_althaf_goreng.mp4";
        const string SeenPrefKey = "FTH_EasterEgg_AlthafGoreng_Seen";

        static AlthafGorengEasterEggUI active;
        static int lastClosedFrame = -1;

        public static bool HasBeenTriggered => PlayerPrefs.GetInt(SeenPrefKey, 0) == 1;
        public static bool IsOpen => active != null && active.gameObject.activeInHierarchy;
        public static bool IsOpenOrClosedThisFrame => IsOpen || lastClosedFrame == Time.frameCount;
        public static AlthafGorengEasterEggUI ActiveInstance => active;

        public bool IsVideoPlaying => videoPlayer != null && videoPlayer.isPlaying;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            active = null;
            lastClosedFrame = -1;
        }

        GameObject videoFrame;
        RawImage videoDisplay;
        VideoPlayer videoPlayer;
        RenderTexture videoRT;
        CanvasGroup overlayGroup;
        CanvasGroup actionButtonsGroup;
        RectTransform chyronRect;
        RectTransform tickerTextRect;
        Text liveDotText;
        Text liveClockText;
        Text locationTagText;
        Button replayButton;
        Button closeButton;

        float previousTimeScale = 1f;
        float tickerScrollX;
        float liveBlinkTimer;
        bool clipFinished;
        Coroutine playRoutine;
        Coroutine introRoutine;

        public static void Trigger()
        {
            if (IsOpen) return;

            if (!HasBeenTriggered)
            {
                PlayerPrefs.SetInt(SeenPrefKey, 1);
                PlayerPrefs.Save();
            }

            if (active == null)
                active = BuildOverlay();

            active.OpenInternal();
        }

        public static void CloseIfOpen()
        {
            if (IsOpen)
                active.Close();
        }

        void OpenInternal()
        {
            previousTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f;

            var fps = FindAnyObjectByType<PlayerFPSController>();
            if (fps != null) fps.SetUIModalOpen(true);

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            AudioManager.Instance?.SetOverlayBgmSuppressed("AlthafGorengEasterEgg", true);
            GameEvents.RaisePlaySfx("fail");

            if (closeButton != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(closeButton.gameObject);

            if (locationTagText != null)
            {
                string city = GameManager.Instance != null && !string.IsNullOrEmpty(GameManager.Instance.ActiveDistrict.displayName)
                    ? GameManager.Instance.ActiveDistrict.displayName.ToUpperInvariant()
                    : "YOGYAKARTA";
                locationTagText.text = $"LIPUTAN LANGSUNG  •  {city}";
            }

            clipFinished = false;
            liveBlinkTimer = 0f;
            tickerScrollX = 0f;
            SetActionButtonsVisible(false);

            if (introRoutine != null) StopCoroutine(introRoutine);
            introRoutine = StartCoroutine(PlayBroadcastIntroRoutine());

            StartClip();
        }

        void SetActionButtonsVisible(bool visible)
        {
            if (actionButtonsGroup == null) return;
            actionButtonsGroup.alpha = visible ? 1f : 0f;
            actionButtonsGroup.interactable = visible;
            actionButtonsGroup.blocksRaycasts = visible;
        }

        IEnumerator PlayBroadcastIntroRoutine()
        {
            if (overlayGroup != null) overlayGroup.alpha = 0f;
            Vector2 chyronTarget = new Vector2(0f, 44f);
            Vector2 chyronStart = new Vector2(0f, -150f);
            if (chyronRect != null) chyronRect.anchoredPosition = chyronStart;

            float t = 0f;
            const float fadeDur = 0.32f;
            while (t < fadeDur)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / fadeDur);
                if (overlayGroup != null) overlayGroup.alpha = k;
                yield return null;
            }
            if (overlayGroup != null) overlayGroup.alpha = 1f;

            // Slide lower-third chyron in like an actual TV broadcast
            t = 0f;
            const float slideDur = 0.42f;
            while (t < slideDur)
            {
                t += Time.unscaledDeltaTime;
                float k = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / slideDur), 3f);
                if (chyronRect != null) chyronRect.anchoredPosition = Vector2.Lerp(chyronStart, chyronTarget, k);
                yield return null;
            }
            if (chyronRect != null) chyronRect.anchoredPosition = chyronTarget;
            introRoutine = null;
        }

        void StartClip()
        {
            clipFinished = false;
            SetActionButtonsVisible(false);
            if (playRoutine != null) StopCoroutine(playRoutine);
            playRoutine = StartCoroutine(PrepareAndPlayRoutine());
        }

        IEnumerator PrepareAndPlayRoutine()
        {
            if (videoPlayer == null || videoFrame == null)
            {
                OnClipFinished(null);
                yield break;
            }

            if (videoPlayer.isPlaying)
                videoPlayer.Stop();

            ClearRenderTexture();

            string path = Path.Combine(Application.streamingAssetsPath, "Cutscenes", VideoFileName);
            if (!File.Exists(path))
            {
                videoFrame.SetActive(false);
                OnClipFinished(null);
                yield break;
            }

            videoFrame.SetActive(true);
            videoPlayer.source = VideoSource.Url;
            videoPlayer.url = path;
            videoPlayer.isLooping = false;
            videoPlayer.Prepare();

            float wait = 0f;
            while (!videoPlayer.isPrepared && wait < 2.5f)
            {
                wait += Time.unscaledDeltaTime;
                yield return null;
            }

            if (videoPlayer.isPrepared)
            {
                videoPlayer.Play();
            }
            else
            {
                Debug.LogWarning($"[AlthafGorengEasterEggUI] Video prepare timed out: {VideoFileName}");
                OnClipFinished(null);
            }

            playRoutine = null;
        }

        void OnClipFinished(VideoPlayer _)
        {
            if (clipFinished) return;
            clipFinished = true;
            StartCoroutine(FadeInActionButtonsRoutine());
        }

        IEnumerator FadeInActionButtonsRoutine()
        {
            if (actionButtonsGroup == null) yield break;
            actionButtonsGroup.interactable = true;
            actionButtonsGroup.blocksRaycasts = true;
            float t = 0f;
            const float dur = 0.28f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                actionButtonsGroup.alpha = Mathf.Clamp01(t / dur);
                yield return null;
            }
            actionButtonsGroup.alpha = 1f;
            if (closeButton != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(closeButton.gameObject);
        }

        void ClearRenderTexture()
        {
            if (videoRT == null) return;
            var prev = RenderTexture.active;
            RenderTexture.active = videoRT;
            GL.Clear(true, true, Color.black);
            RenderTexture.active = prev;
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                Close();
                return;
            }

            // Blinking red LIVE indicator dot
            liveBlinkTimer += Time.unscaledDeltaTime;
            if (liveDotText != null)
            {
                float a = Mathf.PingPong(liveBlinkTimer * 2.2f, 1f) > 0.25f ? 1f : 0.18f;
                var c = liveDotText.color;
                c.a = a;
                liveDotText.color = c;
            }

            // Live broadcast clock (WIB)
            if (liveClockText != null)
                liveClockText.text = DateTime.Now.ToString("HH:mm:ss") + " WIB";

            // Smooth horizontal news ticker crawl
            if (tickerTextRect != null)
            {
                tickerScrollX -= 130f * Time.unscaledDeltaTime;
                if (tickerScrollX < -1900f) tickerScrollX = 0f;
                tickerTextRect.anchoredPosition = new Vector2(tickerScrollX, 0f);
            }
        }

        public void Close()
        {
            lastClosedFrame = Time.frameCount;
            GameEvents.RaisePlaySfx("click");

            if (playRoutine != null)
            {
                StopCoroutine(playRoutine);
                playRoutine = null;
            }
            if (introRoutine != null)
            {
                StopCoroutine(introRoutine);
                introRoutine = null;
            }

            if (videoPlayer != null && videoPlayer.isPlaying)
                videoPlayer.Stop();

            AudioManager.Instance?.SetOverlayBgmSuppressed("AlthafGorengEasterEgg", false);
            gameObject.SetActive(false);

            Time.timeScale = previousTimeScale > 0f ? previousTimeScale : 1f;

            var fps = FindAnyObjectByType<PlayerFPSController>();
            if (fps != null) fps.SetUIModalOpen(false);

            var gm = GameManager.Instance;
            bool inGameplay = gm != null && (gm.CurrentState == GameState.Prep || gm.CurrentState == GameState.Open);
            if (inGameplay)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        void OnDisable()
        {
            if (videoPlayer != null && videoPlayer.isPlaying)
                videoPlayer.Stop();
            AudioManager.Instance?.SetOverlayBgmSuppressed("AlthafGorengEasterEgg", false);
        }

        void OnDestroy()
        {
            AudioManager.Instance?.SetOverlayBgmSuppressed("AlthafGorengEasterEgg", false);
            if (active == this) active = null;
            if (videoPlayer != null)
            {
                videoPlayer.loopPointReached -= OnClipFinished;
                videoPlayer.Stop();
                videoPlayer.targetTexture = null;
            }
            if (videoRT != null)
            {
                videoRT.Release();
                Destroy(videoRT);
                videoRT = null;
            }
        }

        static AlthafGorengEasterEggUI BuildOverlay()
        {
            Font displayFont = FindFont("Fredoka");
            Font bodyFont = FindFont("Nunito");
            Color newsRed = new Color(0.84f, 0.11f, 0.11f, 1f);
            Color gold = new Color(0.98f, 0.78f, 0.16f, 1f);
            Color white = new Color(1f, 0.98f, 0.95f, 1f);
            Color ink = new Color(0.12f, 0.07f, 0.05f, 1f);

            var canvasGo = new GameObject("AlthafGoreng_BreakingNewsCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 940;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var comp = canvasGo.AddComponent<AlthafGorengEasterEggUI>();

            var bg = new GameObject("Backdrop", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            bg.transform.SetParent(canvasGo.transform, false);
            Stretch(bg);
            bg.GetComponent<Image>().color = Color.black;
            comp.overlayGroup = bg.GetComponent<CanvasGroup>();

            // Full-bleed cinematic 16:9 Broadcast Video
            comp.videoFrame = new GameObject("VideoFrame", typeof(RectTransform), typeof(Image));
            comp.videoFrame.transform.SetParent(bg.transform, false);
            Stretch(comp.videoFrame);
            var frameImg = comp.videoFrame.GetComponent<Image>();
            frameImg.color = Color.black;
            frameImg.raycastTarget = false;

            var displayGo = new GameObject("VideoDisplay", typeof(RectTransform), typeof(RawImage));
            displayGo.transform.SetParent(comp.videoFrame.transform, false);
            Stretch(displayGo);
            comp.videoDisplay = displayGo.GetComponent<RawImage>();
            comp.videoDisplay.color = Color.white;
            comp.videoDisplay.raycastTarget = false;

            comp.videoRT = new RenderTexture(1920, 1080, 0, RenderTextureFormat.ARGB32);
            comp.videoRT.Create();
            comp.videoDisplay.texture = comp.videoRT;

            comp.videoPlayer = canvasGo.AddComponent<VideoPlayer>();
            comp.videoPlayer.playOnAwake = false;
            comp.videoPlayer.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
            comp.videoPlayer.renderMode = VideoRenderMode.RenderTexture;
            comp.videoPlayer.targetTexture = comp.videoRT;
            comp.videoPlayer.audioOutputMode = VideoAudioOutputMode.None;
            comp.videoPlayer.aspectRatio = VideoAspectRatio.FitOutside;
            comp.videoPlayer.loopPointReached += comp.OnClipFinished;

            // Subtle broadcast top vignette bar for crisp HUD legibility
            var topBarTint = new GameObject("TopBroadcastTint", typeof(RectTransform), typeof(Image));
            topBarTint.transform.SetParent(bg.transform, false);
            AnchorRect(topBarTint, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 96f));
            var topTintImg = topBarTint.GetComponent<Image>();
            topTintImg.color = new Color(0f, 0f, 0f, 0.36f);
            topTintImg.raycastTarget = false;

            // Top-left: Authentic LIVE + Clock broadcast bug
            var liveCluster = new GameObject("LiveCluster", typeof(RectTransform));
            liveCluster.transform.SetParent(bg.transform, false);
            AnchorRect(liveCluster, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(44f, -26f), new Vector2(430f, 44f));

            var livePill = new GameObject("LivePill", typeof(RectTransform), typeof(Image));
            livePill.transform.SetParent(liveCluster.transform, false);
            AnchorRect(livePill, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(118f, 0f));
            livePill.GetComponent<Image>().color = newsRed;

            comp.liveDotText = CreateText(livePill.transform, "LiveDot", "●", displayFont, 18, TextAnchor.MiddleLeft, white, FontStyle.Bold);
            AnchorRect(comp.liveDotText.gameObject, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(24f, 0f));

            var liveWord = CreateText(livePill.transform, "LiveWord", "LIVE", displayFont, 21, TextAnchor.MiddleLeft, white, FontStyle.Bold);
            AnchorRect(liveWord.gameObject, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(16f, 0f), new Vector2(-24f, 0f));

            var clockPill = new GameObject("ClockPill", typeof(RectTransform), typeof(Image));
            clockPill.transform.SetParent(liveCluster.transform, false);
            AnchorRect(clockPill, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(120f, 0f), new Vector2(158f, 0f));
            clockPill.GetComponent<Image>().color = new Color(0.08f, 0.08f, 0.10f, 0.88f);
            comp.liveClockText = CreateText(clockPill.transform, "LiveClock", DateTime.Now.ToString("HH:mm:ss") + " WIB", bodyFont, 19, TextAnchor.MiddleCenter, white, FontStyle.Bold);
            Stretch(comp.liveClockText.gameObject);

            // Top-right: Authentic TV Network Bug (KILAT TV HD + Location)
            var chanCluster = new GameObject("ChannelCluster", typeof(RectTransform));
            chanCluster.transform.SetParent(bg.transform, false);
            AnchorRect(chanCluster, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-44f, -26f), new Vector2(390f, 68f));

            var logoBox = new GameObject("NetworkBug", typeof(RectTransform), typeof(Image));
            logoBox.transform.SetParent(chanCluster.transform, false);
            AnchorRect(logoBox, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(336f, 40f));
            logoBox.GetComponent<Image>().color = new Color(0.09f, 0.09f, 0.12f, 0.90f);

            var logoAccent = new GameObject("LogoAccent", typeof(RectTransform), typeof(Image));
            logoAccent.transform.SetParent(logoBox.transform, false);
            AnchorRect(logoAccent, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(8f, 0f));
            logoAccent.GetComponent<Image>().color = newsRed;

            var chanTxt = CreateText(logoBox.transform, "ChanLabel", "COMPUTER GRAPHIC TV", displayFont, 19, TextAnchor.MiddleLeft, white, FontStyle.Bold);
            StretchPad(chanTxt.gameObject, 18f, 0f, -56f, 0f);

            var hdBadge = new GameObject("HDBadge", typeof(RectTransform), typeof(Image));
            hdBadge.transform.SetParent(logoBox.transform, false);
            AnchorRect(hdBadge, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-8f, 0f), new Vector2(40f, 24f));
            hdBadge.GetComponent<Image>().color = gold;
            var hdTxt = CreateText(hdBadge.transform, "HDText", "HD", displayFont, 15, TextAnchor.MiddleCenter, ink, FontStyle.Bold);
            Stretch(hdTxt.gameObject);

            comp.locationTagText = CreateText(chanCluster.transform, "LocationTag", "LIPUTAN LANGSUNG  •  YOGYAKARTA", bodyFont, 15, TextAnchor.MiddleRight, new Color(0.95f, 0.95f, 0.95f, 0.92f), FontStyle.Bold);
            AnchorRect(comp.locationTagText.gameObject, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(0f, 2f), new Vector2(0f, 24f));

            // Bottom TV Lower-Third Chyron (authentic anchor desk news graphics)
            var chyron = new GameObject("ChyronBar", typeof(RectTransform), typeof(Image));
            chyron.transform.SetParent(bg.transform, false);
            AnchorRect(chyron, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 44f), new Vector2(-88f, 94f));
            chyron.GetComponent<Image>().color = new Color(0.07f, 0.08f, 0.11f, 0.94f);
            comp.chyronRect = chyron.GetComponent<RectTransform>();

            // Gold top trim on lower-third
            var topTrim = new GameObject("ChyronTopTrim", typeof(RectTransform), typeof(Image));
            topTrim.transform.SetParent(chyron.transform, false);
            AnchorRect(topTrim, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 4f));
            topTrim.GetComponent<Image>().color = gold;

            // Left red "BREAKING NEWS" block
            var breakingBlock = new GameObject("BreakingBlock", typeof(RectTransform), typeof(Image));
            breakingBlock.transform.SetParent(chyron.transform, false);
            AnchorRect(breakingBlock, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(0f, -2f), new Vector2(256f, -4f));
            breakingBlock.GetComponent<Image>().color = newsRed;

            var breakingTxt = CreateText(breakingBlock.transform, "BreakingLabel", "BREAKING\nNEWS", displayFont, 24, TextAnchor.MiddleCenter, white, FontStyle.Bold);
            breakingTxt.lineSpacing = 0.92f;
            Stretch(breakingTxt.gameObject);

            // Headline beside BREAKING NEWS block
            var headlineTxt = CreateText(
                chyron.transform,
                "Headline",
                "MAHASISWA STRES JUALAN AYAM KOREA NEKAT MENCEBURKAN DIRI KE PENGGORENGAN!",
                displayFont, 27, TextAnchor.MiddleLeft, white, FontStyle.Bold);
            StretchPad(headlineTxt.gameObject, 280f, 6f, -24f, -8f);

            // Very bottom running news ticker bar (edge-to-edge)
            var tickerStrip = new GameObject("TickerStrip", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
            tickerStrip.transform.SetParent(bg.transform, false);
            AnchorRect(tickerStrip, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 40f));
            tickerStrip.GetComponent<Image>().color = new Color(0.04f, 0.04f, 0.06f, 0.96f);

            string crawl =
                "COMPUTER GRAPHIC TV  •  SIARAN LANGSUNG DARI LOKASI FOOD TRUCK  •  WARGA SEKITAR BERKERUMUN MELIHAT KEJADIAN LANGKA  •  " +
                "TIM REDAKSI TERUS MEMANTAU PERKEMBANGAN DI LAPANGAN  •  " +
                "COMPUTER GRAPHIC TV  •  SIARAN LANGSUNG DARI LOKASI FOOD TRUCK  •  WARGA SEKITAR BERKERUMUN MELIHAT KEJADIAN LANGKA  •  ";

            var tickerTxt = CreateText(tickerStrip.transform, "TickerText", crawl, bodyFont, 19, TextAnchor.MiddleLeft, gold, FontStyle.Bold);
            tickerTxt.horizontalOverflow = HorizontalWrapMode.Overflow;
            AnchorRect(tickerTxt.gameObject, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(4200f, 0f));
            comp.tickerTextRect = tickerTxt.GetComponent<RectTransform>();

            // Subtle [ESC] skip hint on bottom-right above chyron
            var escHint = CreateText(bg.transform, "EscHint", "[ESC] Tutup Siaran", bodyFont, 15, TextAnchor.MiddleRight, new Color(1f, 1f, 1f, 0.58f), FontStyle.Normal);
            AnchorRect(escHint.gameObject, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-46f, 144f), new Vector2(220f, 24f));

            // End-of-broadcast action buttons (fades in cleanly once the clip finishes)
            var btnContainer = new GameObject("ActionButtons", typeof(RectTransform), typeof(CanvasGroup));
            btnContainer.transform.SetParent(bg.transform, false);
            AnchorRect(btnContainer, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 154f), new Vector2(580f, 58f));
            comp.actionButtonsGroup = btnContainer.GetComponent<CanvasGroup>();

            comp.replayButton = CreateButton(btnContainer.transform, "ReplayEasterEggBtn", "PUTAR ULANG", displayFont, gold, ink, new Vector2(-148f, 0f), new Vector2(240f, 52f));
            comp.replayButton.onClick.AddListener(() =>
            {
                GameEvents.RaisePlaySfx("click");
                comp.StartClip();
            });

            comp.closeButton = CreateButton(btnContainer.transform, "CloseEasterEggBtn", "KEMBALI MASAK [ESC]", displayFont, newsRed, white, new Vector2(148f, 0f), new Vector2(276f, 52f));
            comp.closeButton.onClick.AddListener(comp.Close);

            comp.SetActionButtonsVisible(false);

            return comp;
        }

        static Button CreateButton(Transform parent, string name, string label, Font font, Color bgCol, Color txtCol, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            AnchorRect(go, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), pos, size);
            var img = go.GetComponent<Image>();
            img.color = bgCol;
            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0.12f, 0.07f, 0.05f, 1f);
            outline.effectDistance = new Vector2(2f, -2f);

            var lbl = CreateText(go.transform, "Label", label, font, 20, TextAnchor.MiddleCenter, txtCol, FontStyle.Normal);
            Stretch(lbl.gameObject);

            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            return btn;
        }

        static Font FindFont(string hint)
        {
            foreach (var t in FindObjectsByType<Text>())
                if (t != null && t.font != null && t.font.name.IndexOf(hint, StringComparison.OrdinalIgnoreCase) >= 0)
                    return t.font;
            foreach (var f in Resources.FindObjectsOfTypeAll<Font>())
                if (f != null && f.name.IndexOf(hint, StringComparison.OrdinalIgnoreCase) >= 0)
                    return f;
            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        static Text CreateText(Transform parent, string name, string content, Font font, int size, TextAnchor align, Color color, FontStyle style)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var txt = go.GetComponent<Text>();
            txt.font = font;
            txt.fontSize = size;
            txt.fontStyle = style;
            txt.alignment = align;
            txt.color = color;
            txt.text = content;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            return txt;
        }

        static void Stretch(GameObject go)
        {
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        static void StretchPad(GameObject go, float l, float b, float r, float t)
        {
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(l, b);
            rt.offsetMax = new Vector2(r, t);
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
