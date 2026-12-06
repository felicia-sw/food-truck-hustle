using UnityEngine;
using UnityEngine.UI;

namespace FoodTruckHustle
{
    /// <summary>
    /// Crisp world-space cooking gauge floating above FryerStation and StoveStation while heating.
    /// Reads FoodItem.Doneness (0..1 cooking amber -> 1..1.55 green ANGKAT! -> 1.55..2 pulsing red HAMPIR GOSONG!).
    /// Automatically attached by Cooker.Start() so no scene edits are required.
    /// </summary>
    public class CookerProgressUI : MonoBehaviour
    {
        [SerializeField] float heightAboveCollider = 0.22f;

        Cooker cooker;
        Camera cachedCam;
        Collider cachedCollider;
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
            cachedCollider = GetComponentInChildren<Collider>();
            UpdateBarPosition();
        }

        void UpdateBarPosition()
        {
            if (worldCanvas == null) return;
            if (cachedCollider != null)
            {
                var b = cachedCollider.bounds;
                worldCanvas.transform.position = new Vector3(b.center.x, b.max.y + heightAboveCollider, b.center.z);
            }
            else
            {
                worldCanvas.transform.position = transform.position + new Vector3(0f, 1.35f, 0f);
            }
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

            // Track highest doneness in the basket/pan so player sees the item closest to burning
            float maxDone = 0f;
            bool anyBurnt = false;
            bool allCooked = true;
            for (int i = 0; i < cooker.Items.Count; i++)
            {
                var fi = cooker.Items[i];
                if (fi == null) continue;
                if (fi.State == FoodState.Burnt) anyBurnt = true;
                if (fi.State != FoodState.Cooked) allCooked = false;
                if (fi.Doneness > maxDone) maxDone = fi.Doneness;
            }

            string label;
            Color barCol;
            float fill;

            if (anyBurnt || maxDone >= 2f)
            {
                label = "GOSONG!";
                barCol = BurntCol;
                fill = 1f;
            }
            else if (maxDone >= 1.50f)
            {
                label = "HAMPIR GOSONG!";
                float pulse = 0.68f + 0.32f * Mathf.Abs(Mathf.Sin(Time.time * 12f));
                barCol = new Color(WarnCol.r, WarnCol.g * pulse, WarnCol.b * pulse, 1f);
                fill = Mathf.Clamp01(2f - maxDone);
            }
            else if (allCooked || maxDone >= 1f)
            {
                label = "ANGKAT!";
                barCol = ReadyCol;
                fill = 1f;
                if (!playedReadyDing)
                {
                    playedReadyDing = true;
                    GameEvents.RaisePlaySfx("bell");
                }
            }
            else
            {
                label = "MASAK...";
                barCol = AmberCol;
                fill = Mathf.Clamp01(maxDone);
            }

            if (fillImage != null)
            {
                var frt = fillImage.rectTransform;
                frt.anchorMax = new Vector2(Mathf.Clamp01(fill), 1f);
                fillImage.color = barCol;
            }
            if (statusLabel != null && label != lastLabel)
            {
                lastLabel = label;
                statusLabel.text = label;
                statusLabel.color = (label == "ANGKAT!") ? new Color(0.75f, 1f, 0.78f, 1f)
                    : (label == "HAMPIR GOSONG!" || label == "GOSONG!") ? new Color(1f, 0.80f, 0.76f, 1f)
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
            go.transform.localScale = Vector3.one * 0.0028f;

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
