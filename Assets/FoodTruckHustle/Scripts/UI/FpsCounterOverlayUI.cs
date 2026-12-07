using UnityEngine;
using UnityEngine.UI;

namespace FoodTruckHustle
{
    /// <summary>
    /// Lightweight persistent FPS counter pill toggled via GameSettings.ShowFpsCounter.
    /// Zero per-frame cost when hidden.
    /// </summary>
    public class FpsCounterOverlayUI : MonoBehaviour
    {
        static FpsCounterOverlayUI instance;

        Canvas canvas;
        GameObject pillRoot;
        Text fpsText;
        float accumTime;
        int accumFrames;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            RefreshVisibility();
        }

        public static void RefreshVisibility()
        {
            bool show = GameSettings.ShowFpsCounter;
            if (!show)
            {
                if (instance != null && instance.pillRoot != null)
                    instance.pillRoot.SetActive(false);
                return;
            }

            if (instance == null)
                instance = BuildOverlay();

            if (instance != null && instance.pillRoot != null)
                instance.pillRoot.SetActive(true);
        }

        static FpsCounterOverlayUI BuildOverlay()
        {
            var go = new GameObject("FpsCounterOverlayCanvas");
            DontDestroyOnLoad(go);

            var comp = go.AddComponent<FpsCounterOverlayUI>();
            comp.canvas = go.AddComponent<Canvas>();
            comp.canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            comp.canvas.sortingOrder = 500;

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var pill = new GameObject("FpsPill", typeof(RectTransform), typeof(Image));
            pill.transform.SetParent(go.transform, false);
            var rt = pill.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(1f, 0f);
            rt.anchoredPosition = new Vector2(-18f, 78f);
            rt.sizeDelta = new Vector2(128f, 34f);

            var bg = pill.GetComponent<Image>();
            bg.color = new Color(0.11f, 0.08f, 0.06f, 0.84f);
            bg.raycastTarget = false;

            var outline = pill.AddComponent<Outline>();
            outline.effectColor = new Color(0.95f, 0.72f, 0.24f, 0.65f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);

            var txtGo = new GameObject("FpsText", typeof(RectTransform), typeof(Text));
            txtGo.transform.SetParent(pill.transform, false);
            var trt = txtGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;

            var txt = txtGo.GetComponent<Text>();
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.fontSize = 18;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = new Color(0.45f, 0.96f, 0.55f, 1f);
            txt.text = "60 FPS";
            txt.raycastTarget = false;

            comp.pillRoot = pill;
            comp.fpsText = txt;
            return comp;
        }

        void Update()
        {
            if (pillRoot == null || !pillRoot.activeSelf || fpsText == null) return;

            accumTime += Time.unscaledDeltaTime;
            accumFrames++;

            if (accumTime >= 0.35f)
            {
                int fps = Mathf.RoundToInt(accumFrames / accumTime);
                fpsText.text = $"{fps} FPS";
                fpsText.color = fps >= 50
                    ? new Color(0.45f, 0.96f, 0.55f, 1f)
                    : (fps >= 30 ? new Color(0.98f, 0.82f, 0.28f, 1f) : new Color(0.98f, 0.38f, 0.34f, 1f));
                accumTime = 0f;
                accumFrames = 0;
            }
        }
    }
}
