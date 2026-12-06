using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace FoodTruckHustle
{
    /// <summary>
    /// Full-screen black cinematic story intro played when starting a New Game from MainMenuUI.
    /// Presents the emotional storyline hook (Mother's $500 treatment, old family food truck,
    /// 4 Java cities, and SDG 3/8/12 themes) with typewriter text, click/Space advance, and ESC skip.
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

            public IntroSlide(string tag, string visualBadge, string body, string sfxId, float autoHoldSeconds = 4.0f)
            {
                this.tag = tag;
                this.visualBadge = visualBadge;
                this.body = body;
                this.sfxId = sfxId;
                this.autoHoldSeconds = autoHoldSeconds;
            }
        }

        static readonly IntroSlide[] Slides =
        {
            new IntroSlide(
                "BEAT 1  •  KEBIASAAN ALTHAF",
                "[ KOTAK AYAM GORENG KOSONG ]",
                "Althaf makan <b>Korean Fried Chicken</b> hampir tiap hari…\n\nsampai suatu malam…",
                "click",
                4.2f),
            new IntroSlide(
                "BEAT 2  •  AHA MOMENT!",
                "[ IDE BRILIAN MENYALA ]",
                "<b>AHA!</b> Ketemu resep ayam goreng paling gacor se-Pulau Jawa!",
                "bell",
                4.2f),
            new IntroSlide(
                "BEAT 3  •  TANTANGAN 5 HARI MAMA",
                "[ TRUK TUA KELUARGA  •  MODAL Rp600.000 ]",
                "Mama: <i>\"Nih modal <b>Rp600.000</b> dan kunci truk lama. Buktikan dalam <b>5 hari</b> saldo tembus <b>Rp1.500.000</b>—kalau gagal, truknya Mama jual!\"</i>",
                "click",
                6.5f),
            new IntroSlide(
                "BEAT 4  •  SAATNYA TES OMBAK!",
                "[ SHUTTER TRUK TERBUKA  •  4 KOTA JAWA ]",
                "Althaf pun siap keliling Pulau Jawa buat tes ombak.\n\nWaktunya jadi <b>Jutawan KFC</b>!",
                "open",
                4.2f)
        };

        static StoryIntroOverlayUI active;
        public static bool IsPlaying => active != null && active.gameObject.activeInHierarchy;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => active = null;

        CanvasGroup rootGroup;
        CanvasGroup textGroup;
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
            active.gameObject.SetActive(true);
            active.transform.SetAsLastSibling();
            active.StopAllCoroutines();
            active.StartCoroutine(active.PlaySequenceRoutine());
        }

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
            yield return FadeGroup(rootGroup, 0f, 1f, 0.45f);
            yield return WaitUnscaledInterruptible(0.25f);

            // 2. Play each story hook slide
            for (int i = 0; i < Slides.Length && !skipRequested; i++)
            {
                var slide = Slides[i];
                tagText.text = $"{slide.tag}   •   {slide.visualBadge}";
                progressText.text = $"{i + 1} / {Slides.Length}";
                bodyText.text = string.Empty;
                hintText.text = "[Klik / Spasi] Lanjut";
                advanceRequested = false;

                if (!string.IsNullOrEmpty(slide.sfxId))
                    GameEvents.RaisePlaySfx(slide.sfxId);

                yield return FadeGroup(textGroup, 0f, 1f, 0.25f);

                // Typewriter reveal (handles simple <b>...</b> rich text tags cleanly)
                yield return TypeRichText(slide.body, 42f);
                bodyText.text = slide.body;

                if (skipRequested) break;

                hintText.text = i == Slides.Length - 1
                    ? "[Klik / Spasi] Mulai Perjalanan"
                    : "[Klik / Spasi] Berikutnya";

                // Wait for click/Space or gentle auto-advance
                advanceRequested = false;
                float elapsed = 0f;
                while (elapsed < slide.autoHoldSeconds && !advanceRequested && !skipRequested)
                {
                    elapsed += Time.unscaledDeltaTime;
                    yield return null;
                }

                GameEvents.RaisePlaySfx("click");

                if (i < Slides.Length - 1 && !skipRequested)
                    yield return FadeGroup(textGroup, 1f, 0f, 0.22f);
            }

            finishing = true;
            GameManager.HasSeenPrologue = true;
            yield return FadeGroup(textGroup, textGroup.alpha, 0f, 0.25f);

            var cb = onCompleted;
            onCompleted = null;
            gameObject.SetActive(false);
            cb?.Invoke();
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
            var sb = new System.Text.StringBuilder(s.Length + 16);
            int shown = 0;
            bool inTag = false;
            bool boldOpen = false;

            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c == '<')
                {
                    inTag = true;
                    if (i + 2 < s.Length && s[i + 1] == 'b' && s[i + 2] == '>') boldOpen = true;
                    else if (i + 3 < s.Length && s[i + 1] == '/' && s[i + 2] == 'b' && s[i + 3] == '>') boldOpen = false;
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
            Font font = FindPixelFont();
            Color cream = new Color(1f, 0.96f, 0.89f, 1f);
            Color amber = new Color(0.96f, 0.68f, 0.14f, 1f);
            Color muted = new Color(0.76f, 0.70f, 0.62f, 0.80f);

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

            // Centered story text container
            var textContainer = new GameObject("StoryTextContainer", typeof(RectTransform), typeof(CanvasGroup));
            textContainer.transform.SetParent(bg.transform, false);
            AnchorRect(textContainer, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1180f, 460f));
            overlay.textGroup = textContainer.GetComponent<CanvasGroup>();

            overlay.tagText = CreateText(textContainer.transform, "Tag", "PROLOG", font, 22, TextAnchor.MiddleCenter, amber, FontStyle.Bold);
            AnchorRect(overlay.tagText.gameObject, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(900f, 34f));

            var rule = new GameObject("AccentRule", typeof(RectTransform), typeof(Image));
            rule.transform.SetParent(textContainer.transform, false);
            rule.GetComponent<Image>().color = new Color(0.96f, 0.68f, 0.14f, 0.45f);
            AnchorRect(rule, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -54f), new Vector2(180f, 2f));

            overlay.bodyText = CreateText(textContainer.transform, "Body", "", font, 34, TextAnchor.MiddleCenter, cream, FontStyle.Normal);
            overlay.bodyText.supportRichText = true;
            overlay.bodyText.lineSpacing = 1.38f;
            AnchorRect(overlay.bodyText.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), new Vector2(1120f, 280f));

            // Bottom progress & hint
            overlay.progressText = CreateText(bg.transform, "Progress", "1 / 4", font, 18, TextAnchor.MiddleCenter, muted, FontStyle.Bold);
            AnchorRect(overlay.progressText.gameObject, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 76f), new Vector2(200f, 28f));

            overlay.hintText = CreateText(bg.transform, "Hint", "[Klik / Spasi] Lanjut", font, 18, TextAnchor.MiddleCenter, muted, FontStyle.Normal);
            AnchorRect(overlay.hintText.gameObject, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(460f, 30f));

            // Top-right Skip button
            var skipGo = new GameObject("SkipIntroButton", typeof(RectTransform), typeof(Image), typeof(Button));
            skipGo.transform.SetParent(bg.transform, false);
            AnchorRect(skipGo, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-36f, -32f), new Vector2(220f, 44f));
            var skipImg = skipGo.GetComponent<Image>();
            skipImg.color = new Color(1f, 1f, 1f, 0.10f);
            var skipLbl = CreateText(skipGo.transform, "Label", "[ESC] Lewati Prolog", font, 17, TextAnchor.MiddleCenter, muted, FontStyle.Bold);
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

        static Font FindPixelFont()
        {
            foreach (var t in FindObjectsByType<Text>())
                if (t != null && t.font != null && t.font.name.IndexOf("Pixelify", StringComparison.OrdinalIgnoreCase) >= 0)
                    return t.font;
            foreach (var f in Resources.FindObjectsOfTypeAll<Font>())
                if (f != null && f.name.IndexOf("Pixelify", StringComparison.OrdinalIgnoreCase) >= 0)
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
