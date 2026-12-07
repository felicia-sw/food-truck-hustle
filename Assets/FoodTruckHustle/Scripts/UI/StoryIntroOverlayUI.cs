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
    /// Full-screen black cinematic story intro played when starting a New Game from MainMenuUI.
    /// Plays 5 3D Blender cutscene MP4s from StreamingAssets/Cutscenes/ paired with typewriter subtitles,
    /// click/Space advance, and ESC skip.
    /// </summary>
    public class StoryIntroOverlayUI : MonoBehaviour
    {
        struct IntroSlide
        {
            public string tag;
            public string visualBadge;
            public string body;
            public string sfxId;
            public float autoHoldSeconds;
            public string videoFileName;
            public bool loopVideo;

            public IntroSlide(
                string tag,
                string visualBadge,
                string body,
                string sfxId,
                float autoHoldSeconds,
                string videoFileName,
                bool loopVideo = false)
            {
                this.tag = tag;
                this.visualBadge = visualBadge;
                this.body = body;
                this.sfxId = sfxId;
                this.autoHoldSeconds = autoHoldSeconds;
                this.videoFileName = videoFileName;
                this.loopVideo = loopVideo;
            }
        }

        static readonly IntroSlide[] Slides =
        {
            new IntroSlide(
                "BEAT 1  •  KEBIASAAN ALTHAF",
                "[ KOTAK AYAM GORENG KOSONG ]",
                "Althaf saking sukanya makan <b>Korean Fried Chicken</b> hampir tiap hari…\nsampai suatu malam…",
                "click",
                5.5f,
                "beat1_eating_kfc.mp4",
                loopVideo: false),
            new IntroSlide(
                "BEAT 2  •  AHA MOMENT!",
                "[ IDE BRILIAN MENYALA ]",
                "<b>AHA!</b> Ketemu resep ayam goreng Korea paling gacor se-Pulau Jawa!",
                "bell",
                5.5f,
                "beat2_aha_idea.mp4",
                loopVideo: false),
            new IntroSlide(
                "BEAT 3  •  TANTANGAN 5 HARI MAMA",
                "[ TRUK TUA KELUARGA  •  MODAL Rp600.000 ]",
                "Mama: <i>\"Nih modal <b>Rp600.000</b> dan kunci truk lama. Buktikan dalam <b>5 hari</b> saldo tembus <b>Rp1.500.000</b>, kalau gagal truknya Mama jual!\"</i>",
                "click",
                8.5f,
                "beat3_mama_key.mp4",
                loopVideo: false),
            new IntroSlide(
                "BEAT 4  •  SHUTTER TERBUKA",
                "[ DAPUR SIAP NYALA ]",
                "Shutter truk tua perlahan naik. Dapur siap nyala, waktunya mulai merintis!",
                "open",
                3.2f,
                "beat4_shutter_open.mp4",
                loopVideo: false),
            new IntroSlide(
                "BEAT 5  •  SAATNYA TES OMBAK!",
                "[ 4 KOTA PULAU JAWA ]",
                "Karena gampang bosan di satu tempat, Althaf keliling 4 kota Pulau Jawa buat tes ombak.\nWaktunya jadi <b>Jutawan Ayam Korea</b>!",
                "cash",
                4.5f,
                "beat5_java_map_tour.mp4",
                loopVideo: true)
        };

        static StoryIntroOverlayUI active;
        public static bool IsPlaying => active != null && active.gameObject.activeInHierarchy;
        public static StoryIntroOverlayUI ActiveInstance => active;

        public bool IsVideoPlaying => videoPlayer != null && videoPlayer.isPlaying;
        public int CurrentSlideIndex { get; private set; }
        public string CurrentVideoUrl => videoPlayer != null ? videoPlayer.url : string.Empty;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => active = null;

        CanvasGroup rootGroup;
        CanvasGroup videoGroup;
        CanvasGroup textGroup;
        GameObject videoFrame;
        RawImage videoDisplay;
        VideoPlayer videoPlayer;
        RenderTexture videoRT;
        Text tagText;
        Text bodyText;
        Text progressText;
        Text hintText;
        Button skipButton;

        Action onCompleted;
        bool advanceRequested;
        bool skipRequested;
        bool finishing;

        public static void Play(Action onComplete)
        {
            if (IsPlaying) return;

            if (active == null)
                active = BuildOverlay();

            active.onCompleted = onComplete;
            active.advanceRequested = false;
            active.skipRequested = false;
            active.finishing = false;
            active.CurrentSlideIndex = 0;
            AudioManager.Instance?.SetOverlayBgmSuppressed("StoryIntroOverlay", true);
            active.gameObject.SetActive(true);
            active.transform.SetAsLastSibling();
            active.StopAllCoroutines();
            active.StartCoroutine(active.PlaySequenceRoutine());
        }

        public void RequestAdvance() => advanceRequested = true;
        public void RequestSkip() => skipRequested = true;

        void Update()
        {
            if (finishing) return;

            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                skipRequested = true;
                return;
            }

            bool clickAdvance =
                (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame)) ||
                (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && !IsPointerOverSkipButton());

            if (clickAdvance)
                advanceRequested = true;
        }

        void OnDisable()
        {
            if (videoPlayer != null && videoPlayer.isPlaying)
                videoPlayer.Stop();
            AudioManager.Instance?.SetOverlayBgmSuppressed("StoryIntroOverlay", false);
        }

        void OnDestroy()
        {
            AudioManager.Instance?.SetOverlayBgmSuppressed("StoryIntroOverlay", false);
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

        bool IsPointerOverSkipButton()
        {
            if (skipButton == null || EventSystem.current == null) return false;
            var selected = EventSystem.current.currentSelectedGameObject;
            return selected == skipButton.gameObject && Mouse.current != null &&
                   RectTransformUtility.RectangleContainsScreenPoint(
                       skipButton.GetComponent<RectTransform>(),
                       Mouse.current.position.ReadValue());
        }

        IEnumerator PlaySequenceRoutine()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            // 1. Fade to pure black
            textGroup.alpha = 0f;
            if (videoGroup != null) videoGroup.alpha = 0f;
            yield return FadeGroup(rootGroup, 0f, 1f, 0.35f);
            yield return WaitUnscaledInterruptible(0.15f);

            // 2. Play each story hook slide with its cutscene video
            for (int i = 0; i < Slides.Length && !skipRequested; i++)
            {
                CurrentSlideIndex = i;
                var slide = Slides[i];
                tagText.text = slide.tag;
                progressText.text = $"{i + 1} / {Slides.Length}";
                bodyText.text = string.Empty;
                hintText.text = "[Klik / Spasi] Lanjut";
                advanceRequested = false;

                yield return PrepareAndPlayVideo(slide.videoFileName, slide.loopVideo);
                if (skipRequested) break;

                // The "[ … ]" badge stands in for the picture, so show it only when this beat has no video
                if (videoFrame == null || !videoFrame.activeSelf)
                    tagText.text = $"{slide.tag}   •   {slide.visualBadge}";

                if (!string.IsNullOrEmpty(slide.sfxId))
                    GameEvents.RaisePlaySfx(slide.sfxId);

                yield return FadeGroups(videoGroup, textGroup, 0f, 1f, 0.25f);

                // Typewriter reveal (handles <b> and <i> rich text tags cleanly)
                yield return TypeRichText(slide.body, 42f);
                bodyText.text = slide.body;

                if (skipRequested) break;

                hintText.text = i == Slides.Length - 1
                    ? "[Klik / Spasi] Mulai Perjalanan"
                    : "[Klik / Spasi] Berikutnya";

                // Wait for click/Space, or auto-advance once both hold time & non-looping clip finish
                advanceRequested = false;
                float elapsed = 0f;
                float maxWait = Mathf.Max(slide.autoHoldSeconds, 12f);
                while (!advanceRequested && !skipRequested && elapsed < maxWait)
                {
                    bool videoDone = slide.loopVideo || videoPlayer == null || !videoPlayer.isPlaying;
                    if (elapsed >= slide.autoHoldSeconds && videoDone)
                        break;
                    elapsed += Time.unscaledDeltaTime;
                    yield return null;
                }

                GameEvents.RaisePlaySfx("click");

                if (i < Slides.Length - 1 && !skipRequested)
                    yield return FadeGroups(videoGroup, textGroup, 1f, 0f, 0.22f);
            }

            finishing = true;
            GameManager.HasSeenPrologue = true;
            yield return FadeGroups(videoGroup, textGroup, textGroup.alpha, 0f, 0.22f);

            if (videoPlayer != null && videoPlayer.isPlaying)
                videoPlayer.Stop();

            var cb = onCompleted;
            onCompleted = null;
            gameObject.SetActive(false);
            cb?.Invoke();
        }

        IEnumerator PrepareAndPlayVideo(string fileName, bool loop)
        {
            if (videoPlayer == null || videoFrame == null) yield break;

            if (videoPlayer.isPlaying)
                videoPlayer.Stop();

            ClearRenderTexture();

            string path = string.IsNullOrEmpty(fileName)
                ? string.Empty
                : Path.Combine(Application.streamingAssetsPath, "Cutscenes", fileName);

            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                videoFrame.SetActive(false);
                yield break;
            }

            videoFrame.SetActive(true);
            videoPlayer.source = VideoSource.Url;
            videoPlayer.url = path;
            videoPlayer.isLooping = loop;
            videoPlayer.Prepare();

            float wait = 0f;
            while (!videoPlayer.isPrepared && wait < 2.0f && !skipRequested)
            {
                wait += Time.unscaledDeltaTime;
                yield return null;
            }

            if (skipRequested) yield break;

            if (videoPlayer.isPrepared)
            {
                videoPlayer.Play();
            }
            else
            {
                Debug.LogWarning($"[StoryIntroOverlayUI] Video prepare timed out: {fileName}");
                videoFrame.SetActive(false);
            }
        }

        void ClearRenderTexture()
        {
            if (videoRT == null) return;
            var prev = RenderTexture.active;
            RenderTexture.active = videoRT;
            GL.Clear(true, true, Color.black);
            RenderTexture.active = prev;
        }

        IEnumerator TypeRichText(string full, float charsPerSecond)
        {
            int visibleTarget = 0;
            float accum = 0f;
            int totalVisible = CountVisibleChars(full);

            while (visibleTarget < totalVisible && !advanceRequested && !skipRequested)
            {
                accum += Time.unscaledDeltaTime * charsPerSecond;
                int next = Mathf.Min(totalVisible, Mathf.FloorToInt(accum));
                if (next > visibleTarget)
                {
                    visibleTarget = next;
                    bodyText.text = SubstringRichText(full, visibleTarget);
                }
                yield return null;
            }

            // Consume the advance tap that skipped typing so it doesn't skip the slide too
            if (advanceRequested)
                advanceRequested = false;
        }

        static int CountVisibleChars(string s)
        {
            int count = 0;
            bool inTag = false;
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] == '<') { inTag = true; continue; }
                if (s[i] == '>') { inTag = false; continue; }
                if (!inTag) count++;
            }
            return count;
        }

        static string SubstringRichText(string s, int visibleCount)
        {
            var sb = new System.Text.StringBuilder(s.Length + 24);
            int shown = 0;
            bool inTag = false;
            bool boldOpen = false;
            bool italicOpen = false;

            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c == '<')
                {
                    inTag = true;
                    if (i + 2 < s.Length && s[i + 1] == 'b' && s[i + 2] == '>') boldOpen = true;
                    else if (i + 3 < s.Length && s[i + 1] == '/' && s[i + 2] == 'b' && s[i + 3] == '>') boldOpen = false;
                    else if (i + 2 < s.Length && s[i + 1] == 'i' && s[i + 2] == '>') italicOpen = true;
                    else if (i + 3 < s.Length && s[i + 1] == '/' && s[i + 2] == 'i' && s[i + 3] == '>') italicOpen = false;
                    sb.Append(c);
                    continue;
                }
                if (c == '>')
                {
                    inTag = false;
                    sb.Append(c);
                    continue;
                }
                if (inTag)
                {
                    sb.Append(c);
                    continue;
                }

                if (shown >= visibleCount) break;
                sb.Append(c);
                shown++;
            }

            if (boldOpen) sb.Append("</b>");
            if (italicOpen) sb.Append("</i>");
            return sb.ToString();
        }

        IEnumerator FadeGroup(CanvasGroup group, float from, float to, float duration)
        {
            if (group == null) yield break;
            float t = 0f;
            group.alpha = from;
            while (t < duration && !skipRequested)
            {
                t += Time.unscaledDeltaTime;
                group.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(t / duration));
                yield return null;
            }
            group.alpha = to;
        }

        IEnumerator FadeGroups(CanvasGroup gA, CanvasGroup gB, float from, float to, float duration)
        {
            float t = 0f;
            if (gA != null) gA.alpha = from;
            if (gB != null) gB.alpha = from;
            while (t < duration && !skipRequested)
            {
                t += Time.unscaledDeltaTime;
                float a = Mathf.Lerp(from, to, Mathf.Clamp01(t / duration));
                if (gA != null) gA.alpha = a;
                if (gB != null) gB.alpha = a;
                yield return null;
            }
            if (gA != null) gA.alpha = to;
            if (gB != null) gB.alpha = to;
        }

        IEnumerator WaitUnscaledInterruptible(float seconds)
        {
            float t = 0f;
            while (t < seconds && !advanceRequested && !skipRequested)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        static StoryIntroOverlayUI BuildOverlay()
        {
            Font displayFont = FindFont("Fredoka");
            Font bodyFont = FindFont("Nunito");
            Color cream = new Color(1f, 0.96f, 0.89f, 1f);
            Color amber = new Color(0.96f, 0.68f, 0.14f, 1f);
            Color muted = new Color(0.76f, 0.70f, 0.62f, 0.85f);

            var canvasGo = new GameObject("StoryIntro_Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 950;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var overlay = canvasGo.AddComponent<StoryIntroOverlayUI>();
            overlay.rootGroup = canvasGo.AddComponent<CanvasGroup>();

            // Pure black full-screen background
            var bg = new GameObject("BlackBackdrop", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(canvasGo.transform, false);
            Stretch(bg);
            bg.GetComponent<Image>().color = new Color(0.03f, 0.02f, 0.02f, 1f);

            // Centered 16:9 Cinema Video Frame
            overlay.videoFrame = new GameObject("VideoFrame", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            overlay.videoFrame.transform.SetParent(bg.transform, false);
            AnchorRect(overlay.videoFrame, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 125f), new Vector2(1120f, 630f));
            var frameImg = overlay.videoFrame.GetComponent<Image>();
            frameImg.color = Color.black;
            frameImg.raycastTarget = false;
            var frameOutline = overlay.videoFrame.AddComponent<Outline>();
            frameOutline.effectColor = amber;
            frameOutline.effectDistance = new Vector2(3f, -3f);
            overlay.videoGroup = overlay.videoFrame.GetComponent<CanvasGroup>();

            var displayGo = new GameObject("VideoDisplay", typeof(RectTransform), typeof(RawImage));
            displayGo.transform.SetParent(overlay.videoFrame.transform, false);
            Stretch(displayGo);
            overlay.videoDisplay = displayGo.GetComponent<RawImage>();
            overlay.videoDisplay.color = Color.white;
            overlay.videoDisplay.raycastTarget = false;

            overlay.videoRT = new RenderTexture(1280, 720, 0, RenderTextureFormat.ARGB32);
            overlay.videoRT.Create();
            overlay.videoDisplay.texture = overlay.videoRT;

            overlay.videoPlayer = canvasGo.AddComponent<VideoPlayer>();
            overlay.videoPlayer.playOnAwake = false;
            overlay.videoPlayer.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
            overlay.videoPlayer.renderMode = VideoRenderMode.RenderTexture;
            overlay.videoPlayer.targetTexture = overlay.videoRT;
            overlay.videoPlayer.audioOutputMode = VideoAudioOutputMode.None;
            overlay.videoPlayer.aspectRatio = VideoAspectRatio.FitInside;

            // Bottom cinema subtitle container
            var textContainer = new GameObject("StoryTextContainer", typeof(RectTransform), typeof(CanvasGroup));
            textContainer.transform.SetParent(bg.transform, false);
            AnchorRect(textContainer, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -300f), new Vector2(1280f, 210f));
            overlay.textGroup = textContainer.GetComponent<CanvasGroup>();

            overlay.tagText = CreateText(textContainer.transform, "Tag", "PROLOG", displayFont, 21, TextAnchor.MiddleCenter, amber, FontStyle.Normal);
            AnchorRect(overlay.tagText.gameObject, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -6f), new Vector2(1040f, 30f));

            var rule = new GameObject("AccentRule", typeof(RectTransform), typeof(Image));
            rule.transform.SetParent(textContainer.transform, false);
            rule.GetComponent<Image>().color = new Color(0.96f, 0.68f, 0.14f, 0.45f);
            AnchorRect(rule, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -38f), new Vector2(180f, 2f));

            overlay.bodyText = CreateText(textContainer.transform, "Body", "", bodyFont, 28, TextAnchor.MiddleCenter, cream, FontStyle.Normal);
            overlay.bodyText.supportRichText = true;
            overlay.bodyText.lineSpacing = 1.28f;
            AnchorRect(overlay.bodyText.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -18f), new Vector2(1220f, 145f));

            // Bottom progress & hint
            overlay.progressText = CreateText(bg.transform, "Progress", "1 / 5", displayFont, 18, TextAnchor.MiddleCenter, muted, FontStyle.Normal);
            AnchorRect(overlay.progressText.gameObject, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 66f), new Vector2(200f, 26f));

            overlay.hintText = CreateText(bg.transform, "Hint", "[Klik / Spasi] Lanjut", bodyFont, 17, TextAnchor.MiddleCenter, muted, FontStyle.Normal);
            AnchorRect(overlay.hintText.gameObject, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 32f), new Vector2(460f, 28f));

            // Top-right Skip button
            var skipGo = new GameObject("SkipIntroButton", typeof(RectTransform), typeof(Image), typeof(Button));
            skipGo.transform.SetParent(bg.transform, false);
            AnchorRect(skipGo, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-36f, -32f), new Vector2(230f, 44f));
            var skipImg = skipGo.GetComponent<Image>();
            skipImg.color = new Color(1f, 1f, 1f, 0.12f);
            var skipLbl = CreateText(skipGo.transform, "Label", "[ESC] Lewati Prolog", displayFont, 17, TextAnchor.MiddleCenter, muted, FontStyle.Normal);
            Stretch(skipLbl.gameObject);

            overlay.skipButton = skipGo.GetComponent<Button>();
            overlay.skipButton.targetGraphic = skipImg;
            overlay.skipButton.onClick.AddListener(() =>
            {
                GameEvents.RaisePlaySfx("click");
                overlay.skipRequested = true;
            });

            return overlay;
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
