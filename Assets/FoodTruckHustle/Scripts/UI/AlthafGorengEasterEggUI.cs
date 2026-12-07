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

        static AlthafGorengEasterEggUI active;
        static int lastClosedFrame = -1;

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
        Button replayButton;
        Button closeButton;

        float previousTimeScale = 1f;
        Coroutine playRoutine;

        public static void Trigger()
        {
            if (IsOpen) return;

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

            StartClip();
        }

        void StartClip()
        {
            if (playRoutine != null) StopCoroutine(playRoutine);
            playRoutine = StartCoroutine(PrepareAndPlayRoutine());
        }

        IEnumerator PrepareAndPlayRoutine()
        {
            if (videoPlayer == null || videoFrame == null) yield break;

            if (videoPlayer.isPlaying)
                videoPlayer.Stop();

            ClearRenderTexture();

            string path = Path.Combine(Application.streamingAssetsPath, "Cutscenes", VideoFileName);
            if (!File.Exists(path))
            {
                videoFrame.SetActive(false);
                yield break;
            }

            videoFrame.SetActive(true);
            videoPlayer.source = VideoSource.Url;
            videoPlayer.url = path;
            videoPlayer.isLooping = false;
            videoPlayer.Prepare();

            float wait = 0f;
            while (!videoPlayer.isPrepared && wait < 2.0f)
            {
                wait += Time.unscaledDeltaTime;
                yield return null;
            }

            if (videoPlayer.isPrepared)
                videoPlayer.Play();
            else
                Debug.LogWarning($"[AlthafGorengEasterEggUI] Video prepare timed out: {VideoFileName}");

            playRoutine = null;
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
                Close();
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
            Color bgDark = new Color(0.04f, 0.03f, 0.04f, 0.97f);
            Color newsRed = new Color(0.84f, 0.11f, 0.11f, 1f);
            Color tickerDark = new Color(0.10f, 0.08f, 0.09f, 0.98f);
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

            var bg = new GameObject("Backdrop", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(canvasGo.transform, false);
            Stretch(bg);
            bg.GetComponent<Image>().color = bgDark;

            // Top-left LIVE BREAKING NEWS badge
            var liveBadge = new GameObject("LiveBadge", typeof(RectTransform), typeof(Image));
            liveBadge.transform.SetParent(bg.transform, false);
            AnchorRect(liveBadge, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, -28f), new Vector2(360f, 48f));
            liveBadge.GetComponent<Image>().color = newsRed;
            var liveTxt = CreateText(liveBadge.transform, "LiveLabel", "● LIVE  |  BREAKING NEWS", displayFont, 22, TextAnchor.MiddleCenter, white, FontStyle.Normal);
            Stretch(liveTxt.gameObject);

            // Top-right channel watermark
            var chanBadge = new GameObject("ChannelBadge", typeof(RectTransform), typeof(Image));
            chanBadge.transform.SetParent(bg.transform, false);
            AnchorRect(chanBadge, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-48f, -28f), new Vector2(340f, 48f));
            chanBadge.GetComponent<Image>().color = new Color(0.16f, 0.12f, 0.14f, 0.92f);
            var chanTxt = CreateText(chanBadge.transform, "ChanLabel", "KILAT TV  •  LIPUTAN KHUSUS", displayFont, 19, TextAnchor.MiddleCenter, gold, FontStyle.Normal);
            Stretch(chanTxt.gameObject);

            // Centered 16:9 Broadcast Video Frame
            comp.videoFrame = new GameObject("VideoFrame", typeof(RectTransform), typeof(Image));
            comp.videoFrame.transform.SetParent(bg.transform, false);
            AnchorRect(comp.videoFrame, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 74f), new Vector2(1152f, 648f));
            var frameImg = comp.videoFrame.GetComponent<Image>();
            frameImg.color = Color.black;
            frameImg.raycastTarget = false;
            var frameOut = comp.videoFrame.AddComponent<Outline>();
            frameOut.effectColor = newsRed;
            frameOut.effectDistance = new Vector2(4f, -4f);

            var displayGo = new GameObject("VideoDisplay", typeof(RectTransform), typeof(RawImage));
            displayGo.transform.SetParent(comp.videoFrame.transform, false);
            Stretch(displayGo);
            comp.videoDisplay = displayGo.GetComponent<RawImage>();
            comp.videoDisplay.color = Color.white;
            comp.videoDisplay.raycastTarget = false;

            comp.videoRT = new RenderTexture(1280, 720, 0, RenderTextureFormat.ARGB32);
            comp.videoRT.Create();
            comp.videoDisplay.texture = comp.videoRT;

            comp.videoPlayer = canvasGo.AddComponent<VideoPlayer>();
            comp.videoPlayer.playOnAwake = false;
            comp.videoPlayer.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
            comp.videoPlayer.renderMode = VideoRenderMode.RenderTexture;
            comp.videoPlayer.targetTexture = comp.videoRT;
            comp.videoPlayer.audioOutputMode = VideoAudioOutputMode.None;
            comp.videoPlayer.aspectRatio = VideoAspectRatio.FitInside;

            // Bottom TV Breaking News Chyron Bar
            var chyron = new GameObject("ChyronBar", typeof(RectTransform), typeof(Image));
            chyron.transform.SetParent(bg.transform, false);
            AnchorRect(chyron, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -334f), new Vector2(1480f, 132f));
            chyron.GetComponent<Image>().color = tickerDark;
            var chOut = chyron.AddComponent<Outline>();
            chOut.effectColor = gold;
            chOut.effectDistance = new Vector2(2f, -2f);

            var headlineStrip = new GameObject("HeadlineStrip", typeof(RectTransform), typeof(Image));
            headlineStrip.transform.SetParent(chyron.transform, false);
            AnchorRect(headlineStrip, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 68f));
            headlineStrip.GetComponent<Image>().color = newsRed;

            var headlineTxt = CreateText(
                headlineStrip.transform,
                "Headline",
                "MAHASISWA STRES JUALAN AYAM KOREA NEKAT MENCEBURKAN DIRI KE PENGGORENGAN!",
                displayFont, 24, TextAnchor.MiddleCenter, white, FontStyle.Normal);
            StretchPad(headlineTxt.gameObject, 20f, 4f, -20f, -4f);

            var subTicker = CreateText(
                chyron.transform,
                "SubTicker",
                "Saksi mata mencium aroma renyah dari food truck  •  Status korban: \"Althaf Goreng Crispy\"  •  Easter Egg khusus request Pak Rudi!",
                bodyFont, 19, TextAnchor.MiddleCenter, gold, FontStyle.Normal);
            AnchorRect(subTicker.gameObject, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(-32f, 48f));

            // Bottom action buttons
            comp.replayButton = CreateButton(bg.transform, "ReplayEasterEggBtn", "PUTAR ULANG", displayFont, gold, ink, new Vector2(-150f, 28f), new Vector2(240f, 54f));
            comp.replayButton.onClick.AddListener(() =>
            {
                GameEvents.RaisePlaySfx("click");
                comp.StartClip();
            });

            comp.closeButton = CreateButton(bg.transform, "CloseEasterEggBtn", "KEMBALI MASAK [ESC]", displayFont, newsRed, white, new Vector2(150f, 28f), new Vector2(280f, 54f));
            comp.closeButton.onClick.AddListener(comp.Close);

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
