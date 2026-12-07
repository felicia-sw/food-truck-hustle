using UnityEngine;
using UnityEngine.UI;

namespace FoodTruckHustle
{
    /// <summary>
    /// Crisp world-space cooking gauge floating above FryerStation and StoveStation while heating.
    /// Reads FoodItem.Doneness: amber MASAK... until the slowest piece is cooked, then green ANGKAT!, pulsing red
    /// ANGKAT SEKARANG! / HAMPIR GOSONG! once the fastest piece passes 1.5, and GOSONG! when one burns.
    /// Automatically attached by Cooker.Start() so no scene edits are required.
    /// </summary>
    public class CookerProgressUI : MonoBehaviour
    {
        [SerializeField] float heightAboveItems = 0.30f;
        [SerializeField] float worldScale = 0.0018f;   // 220 px wide -> 0.40 m, narrower than the 0.5 m basket spacing

        Cooker cooker;
        Camera cachedCam;
        Vector3 barPosition;
        Canvas worldCanvas;
        Image fillImage;
        Text statusLabel;
        bool playedReadyDing;
        string lastLabel = string.Empty;

        static readonly Color AmberCol  = new Color(0.95f, 0.65f, 0.14f, 1f);
        static readonly Color ReadyCol  = new Color(0.20f, 0.78f, 0.36f, 1f);
        static readonly Color WarnCol   = new Color(0.92f, 0.22f, 0.14f, 1f);
        static readonly Color BurntCol  = new Color(0.28f, 0.12f, 0.10f, 1f);

        void Awake()
        {
            cooker = GetComponent<Cooker>();
            BuildWorldBar();
        }

        void Start()
        {
            cachedCam = Camera.main;
            // Measured once while the basket is still up, so the bar does not sink with the dipped basket. The
            // first collider is the station's big interaction box, which put the bar at eye level.
            var anchor = cooker != null ? cooker.ItemsAnchor : transform;
            barPosition = anchor.position + Vector3.up * heightAboveItems;
            UpdateBarPosition();
        }

        void UpdateBarPosition()
        {
            if (worldCanvas != null) worldCanvas.transform.position = barPosition;
        }

        void LateUpdate()
        {
            if (cooker == null || worldCanvas == null) return;

            bool show = cooker.IsHeating && cooker.Items.Count > 0;
            if (!show)
            {
                if (worldCanvas.gameObject.activeSelf)
                    worldCanvas.gameObject.SetActive(false);
                playedReadyDing = false;
                return;
            }

            if (!worldCanvas.gameObject.activeSelf)
            {
                worldCanvas.gameObject.SetActive(true);
                UpdateBarPosition();
            }

            // Mixed baskets cook at different speeds: progress follows the slowest piece (ready only when all are
            // cooked), the burn warning follows the fastest one.
            float maxDone = 0f;
            float minDone = float.MaxValue;
            bool anyBurnt = false;
            for (int i = 0; i < cooker.Items.Count; i++)
            {
                var fi = cooker.Items[i];
                if (fi == null) continue;
                if (fi.State == FoodState.Burnt) anyBurnt = true;
                if (fi.Doneness > maxDone) maxDone = fi.Doneness;
                if (fi.Doneness < minDone) minDone = fi.Doneness;
            }
            if (minDone == float.MaxValue) minDone = 0f;

            string label;
            Color barCol;
            float fill;

            if (anyBurnt || maxDone >= 2f)
            {
                label = "GOSONG!";
                barCol = BurntCol;
                fill = 1f;
            }
            else if (minDone >= 1f)
            {
                // Everything is cooked: lift now. Turns urgent red once the fastest piece is close to burning.
                bool urgent = maxDone >= 1.50f;
                label = urgent ? "ANGKAT SEKARANG!" : "ANGKAT!";
                if (urgent)
                {
                    float pulse = 0.68f + 0.32f * Mathf.Abs(Mathf.Sin(Time.time * 12f));
                    barCol = new Color(WarnCol.r, WarnCol.g * pulse, WarnCol.b * pulse, 1f);
                    fill = Mathf.Clamp01(2f - maxDone);
                }
                else
                {
                    barCol = ReadyCol;
                    fill = 1f;
                }
                if (!playedReadyDing)
                {
                    playedReadyDing = true;
                    GameEvents.RaisePlaySfx("bell");
                }
            }
            else if (maxDone >= 1.50f)
            {
                // A fast piece is about to burn while a slower one is still raw.
                label = "HAMPIR GOSONG!";
                float pulse = 0.68f + 0.32f * Mathf.Abs(Mathf.Sin(Time.time * 12f));
                barCol = new Color(WarnCol.r, WarnCol.g * pulse, WarnCol.b * pulse, 1f);
                fill = Mathf.Clamp01(2f - maxDone);
            }
            else
            {
                label = "MASAK...";
                barCol = AmberCol;
                fill = Mathf.Clamp01(minDone);
            }

            if (fillImage != null)
            {
                var frt = fillImage.rectTransform;
                frt.anchorMax = new Vector2(Mathf.Clamp01(fill), 1f);
                fillImage.color = barCol;
            }

            // Subtle lively scale pulse when food is ready to lift or about to burn
            bool shouldPulse = !anyBurnt && (minDone >= 1f || maxDone >= 1.50f);
            float scalePulse = shouldPulse
                ? (1f + 0.09f * Mathf.Sin(Time.time * (maxDone >= 1.50f ? 14f : 7f)))
                : 1f;
            worldCanvas.transform.localScale = Vector3.one * (worldScale * scalePulse);

            if (statusLabel != null && label != lastLabel)
            {
                lastLabel = label;
                statusLabel.text = label;
                statusLabel.color = (label == "ANGKAT!") ? new Color(0.75f, 1f, 0.78f, 1f)
                    : (label == "HAMPIR GOSONG!" || label == "ANGKAT SEKARANG!" || label == "GOSONG!") ? new Color(1f, 0.80f, 0.76f, 1f)
                    : new Color(1f, 0.96f, 0.88f, 1f);
            }

            if (cachedCam == null) cachedCam = Camera.main;
            if (cachedCam != null)
                worldCanvas.transform.rotation = cachedCam.transform.rotation;
        }

        void BuildWorldBar()
        {
            var go = new GameObject("CookerProgressCanvas", typeof(RectTransform), typeof(Canvas));
            go.transform.SetParent(transform, false);
            go.transform.localScale = Vector3.one * worldScale;

            worldCanvas = go.GetComponent<Canvas>();
            worldCanvas.renderMode = RenderMode.WorldSpace;
            worldCanvas.sortingOrder = 10;

            var rootRt = go.GetComponent<RectTransform>();
            rootRt.sizeDelta = new Vector2(220f, 54f);

            // Dark espresso backing pill
            var bgGo = new GameObject("BG", typeof(RectTransform), typeof(Image));
            bgGo.transform.SetParent(go.transform, false);
            var bgImg = bgGo.GetComponent<Image>();
            bgImg.color = new Color(0.13f, 0.08f, 0.05f, 0.92f);
            bgImg.raycastTarget = false;
            Stretch(bgGo.GetComponent<RectTransform>(), 0f, 0f, 0f, 0f);

            // Label
            var lblGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            lblGo.transform.SetParent(bgGo.transform, false);
            statusLabel = lblGo.GetComponent<Text>();
            statusLabel.font = FindUiFont();
            statusLabel.fontSize = 17;
            statusLabel.alignment = TextAnchor.MiddleCenter;
            statusLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            statusLabel.color = new Color(1f, 0.96f, 0.88f, 1f);
            statusLabel.raycastTarget = false;
            var lrt = statusLabel.rectTransform;
            lrt.anchorMin = new Vector2(0f, 0.45f);
            lrt.anchorMax = new Vector2(1f, 1f);
            lrt.offsetMin = new Vector2(4f, 0f);
            lrt.offsetMax = new Vector2(-4f, -2f);

            // Track
            var trackGo = new GameObject("Track", typeof(RectTransform), typeof(Image));
            trackGo.transform.SetParent(bgGo.transform, false);
            var trackImg = trackGo.GetComponent<Image>();
            trackImg.color = new Color(0.24f, 0.15f, 0.10f, 1f);
            trackImg.raycastTarget = false;
            var trt = trackGo.GetComponent<RectTransform>();
            trt.anchorMin = new Vector2(0f, 0f);
            trt.anchorMax = new Vector2(1f, 0.42f);
            trt.offsetMin = new Vector2(8f, 6f);
            trt.offsetMax = new Vector2(-8f, -2f);

            // Fill (anchor-driven so it renders cleanly without requiring a sprite)
            var fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(trackGo.transform, false);
            fillImage = fillGo.GetComponent<Image>();
            fillImage.color = AmberCol;
            fillImage.raycastTarget = false;
            var frt = fillGo.GetComponent<RectTransform>();
            frt.anchorMin = new Vector2(0f, 0f);
            frt.anchorMax = new Vector2(0f, 1f);
            frt.offsetMin = Vector2.zero;
            frt.offsetMax = Vector2.zero;

            go.SetActive(false);
        }

        static Font FindUiFont()
        {
            foreach (var t in FindObjectsByType<Text>())
            {
                if (t != null && t.font != null && t.font.name.IndexOf("Nunito", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    return t.font;
            }
            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        static void Stretch(RectTransform rt, float l, float b, float r, float t)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(l, b);
            rt.offsetMax = new Vector2(r, t);
        }
    }
}
