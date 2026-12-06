using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace FoodTruckHustle
{
    /// <summary>
    /// Minecraft-style tutorial toast in the top-right corner: dark tooltip box with notched corners and a purple
    /// border, an inventory slot showing the step number, yellow title and white body with hard drop shadows,
    /// and an XP-bar progress strip. Built from plain Images in code, so it needs no sprites and no scene edits.
    /// </summary>
    public class TutorialPanel : MonoBehaviour
    {
        // Warm Street-Food Voxel UI palette (matches HUD & StorySubtitle).
        static readonly Color TooltipBg = new Color(0.13f, 0.08f, 0.05f, 0.94f);
        static readonly Color TooltipBorder = new Color(0.94f, 0.64f, 0.13f, 0.92f);
        static readonly Color SlotFill = new Color(0.85f, 0.22f, 0.12f, 1f);
        static readonly Color SlotDark = new Color(0.55f, 0.12f, 0.06f, 1f);
        static readonly Color Yellow = new Color(0.98f, 0.78f, 0.22f, 1f);
        static readonly Color Gray = new Color(0.84f, 0.76f, 0.66f, 0.92f);
        static readonly Color XpGreen = new Color(0.24f, 0.76f, 0.40f, 1f);

        const float Px = 3f;              // one "Minecraft pixel" in reference-resolution units
        const float Width = 640f, Height = 160f;
        const float SlideSeconds = 0.25f;

        RectTransform toast;
        CanvasGroup group;
        Text slotNumber, title, body;
        RectTransform xpFill;

        public static TutorialPanel Create(Transform parent, Font font)
        {
            var go = new GameObject("TutorialCanvas", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 40;   // above the HUD; the panel hides itself outside Prep/Open (menus, pause, recap)
            canvas.pixelPerfect = true;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var panel = go.AddComponent<TutorialPanel>();
            Font resolvedFont = ResolveReadableFont(font);
            panel.Build(resolvedFont);
            panel.Hide();
            return panel;
        }

        static Font ResolveReadableFont(Font requested)
        {
            if (requested != null && requested.name.IndexOf("Pixelify", System.StringComparison.OrdinalIgnoreCase) >= 0)
                return requested;
            foreach (var txt in FindObjectsByType<Text>())
            {
                if (txt != null && txt.font != null && txt.font.name.IndexOf("Pixelify", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    return txt.font;
            }
            return requested != null ? requested : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        void Build(Font font)
        {
            toast = Rect("Toast", transform, new Vector2(1f, 1f), new Vector2(1f, 1f));
            toast.sizeDelta = new Vector2(Width, Height);
            toast.anchoredPosition = new Vector2(-24f, -250f);   // below the hygiene card and the truck badge under it
            group = toast.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;   // never eat clicks meant for the phone or the HUD under it
            group.interactable = false;

            // Tooltip body: two overlapping rectangles leave the 1-pixel corner notches Minecraft tooltips have.
            Fill(toast, "BgWide", TooltipBg, new Vector4(0, Px, 0, Px));
            Fill(toast, "BgTall", TooltipBg, new Vector4(Px, 0, Px, 0));
            Frame(toast, "Border", TooltipBorder, inset: Px, thickness: Px);

            // Inventory slot with the step number.
            var slot = Rect("Slot", toast, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f));
            slot.sizeDelta = new Vector2(96f, 96f);
            slot.anchoredPosition = new Vector2(18f, 4f);   // pivot is the slot's left edge
            Fill(slot, "SlotDarkEdge", SlotDark, Vector4.zero);                       // top-left shade
            Fill(slot, "SlotLightEdge", Color.white, new Vector4(Px, 0, 0, Px));      // bottom-right highlight
            Fill(slot, "SlotFill", SlotFill, new Vector4(Px, Px, Px, Px));
            slotNumber = Label(slot, "Number", font, 44, Color.white, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // Text column, right of the slot: title on top, body below, key hints and XP bar along the bottom.
            const float left = 132f, right = 18f;
            // Unity hides a line that does not fit its rect's height, so the title row is tall and may overflow.
            title = Label(toast, "Title", font, 30, Yellow, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(left, -54f), new Vector2(-right, -12f));
            title.verticalOverflow = VerticalWrapMode.Overflow;
            body = Label(toast, "Body", font, 22, Color.white, TextAnchor.UpperLeft,
                Vector2.zero, Vector2.one, new Vector2(left, 38f), new Vector2(-right, -58f));
            body.horizontalOverflow = HorizontalWrapMode.Wrap;
            body.verticalOverflow = VerticalWrapMode.Overflow;
            var keys = Label(toast, "Keys", font, 16, Gray, TextAnchor.LowerRight,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(left, 14f), new Vector2(-right, 36f));
            keys.text = "Enter: lewati   F1: tutup tutorial";

            var bar = Rect("XpBar", toast, new Vector2(0f, 0f), new Vector2(1f, 0f));
            bar.offsetMin = new Vector2(left, Px * 2);
            bar.offsetMax = new Vector2(-right, Px * 4);
            Fill(bar, "XpBack", Color.black, Vector4.zero);
            xpFill = Fill(bar, "XpFill", XpGreen, Vector4.zero).rectTransform;
        }

        public void Show(string stepTitle, string stepBody, int number, int total)
        {
            gameObject.SetActive(true);
            slotNumber.text = number.ToString();
            title.text = stepTitle;
            body.text = stepBody;
            xpFill.anchorMax = new Vector2(total > 0 ? (float)number / total : 0f, 1f);
            StopAllCoroutines();
            StartCoroutine(SlideIn());
        }

        public void Hide() => gameObject.SetActive(false);

        /// <summary>Hides the toast while another screen (the phone) is in front, without losing the step.</summary>
        public void SetCovered(bool covered) => group.alpha = covered ? 0f : 1f;

        // Toasts come in from the right edge with a plain ease-out, no bounce.
        IEnumerator SlideIn()
        {
            var end = new Vector2(-24f, toast.anchoredPosition.y);
            var start = new Vector2(Width + 24f, end.y);
            for (float t = 0f; t < SlideSeconds; t += Time.unscaledDeltaTime)
            {
                float k = 1f - Mathf.Pow(1f - t / SlideSeconds, 3f);
                toast.anchoredPosition = Vector2.LerpUnclamped(start, end, k);
                yield return null;
            }
            toast.anchoredPosition = end;
        }

        // ------------------------------------------------------------------ building blocks

        static RectTransform Rect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = anchorMin == anchorMax ? anchorMin : new Vector2(0.5f, 0.5f);
            return rt;
        }

        /// Stretched image inset by (left, bottom, right, top).
        static Image Fill(RectTransform parent, string name, Color color, Vector4 inset)
        {
            var rt = Rect(name, parent, Vector2.zero, Vector2.one);
            rt.offsetMin = new Vector2(inset.x, inset.y);
            rt.offsetMax = new Vector2(-inset.z, -inset.w);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        /// Hollow rectangle, `thickness` wide, `inset` in from the parent's edges.
        static void Frame(RectTransform parent, string name, Color color, float inset, float thickness)
        {
            float o = inset, i = inset + thickness;
            Strip(parent, name + "Top", color, new Vector2(0, 1), new Vector2(1, 1), new Vector2(o, -i), new Vector2(-o, -o));
            Strip(parent, name + "Bottom", color, new Vector2(0, 0), new Vector2(1, 0), new Vector2(o, o), new Vector2(-o, i));
            Strip(parent, name + "Left", color, new Vector2(0, 0), new Vector2(0, 1), new Vector2(o, i), new Vector2(i, -i));
            Strip(parent, name + "Right", color, new Vector2(1, 0), new Vector2(1, 1), new Vector2(-i, i), new Vector2(-o, -i));
        }

        static void Strip(RectTransform parent, string name, Color color,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var rt = Rect(name, parent, anchorMin, anchorMax);
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
        }

        /// Text with Minecraft's hard drop shadow (same hue at 25% brightness, offset one pixel).
        static Text Label(RectTransform parent, string name, Font font, int size, Color color, TextAnchor anchor,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var rt = Rect(name, parent, anchorMin, anchorMax);
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            var t = rt.gameObject.AddComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.color = color;
            t.alignment = anchor;
            t.raycastTarget = false;
            var shadow = rt.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(color.r * 0.25f, color.g * 0.25f, color.b * 0.25f, 1f);
            shadow.effectDistance = new Vector2(2f, -2f);
            return t;
        }
    }
}
