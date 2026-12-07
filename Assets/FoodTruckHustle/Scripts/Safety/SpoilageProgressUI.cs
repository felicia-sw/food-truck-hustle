using UnityEngine;
using UnityEngine.UI;

namespace FoodTruckHustle
{
    /// <summary>
    /// Compact world-space spoilage warning bar floating above raw/cut chicken (needsFridge)
    /// when it has been left outside the fridge and is about to spoil.
    /// Automatically attached by <see cref="Spoilage"/> so no scene or prefab edits are required.
    /// </summary>
    public class SpoilageProgressUI : MonoBehaviour
    {
        const float WorldScale = 0.00105f;   // 104 px -> ~0.11 m wide so adjacent cut pieces stay tidy
        const float VerticalPadding = 0.085f;

        Spoilage spoilage;
        Renderer[] renderers;
        Camera cachedCam;
        Canvas worldCanvas;
        Image fillImage;
        Image borderImage;

        static readonly Color BgCol     = new Color(0.10f, 0.07f, 0.05f, 0.88f);
        static readonly Color TrackCol  = new Color(0.24f, 0.17f, 0.13f, 0.95f);
        static readonly Color AmberCol  = new Color(0.95f, 0.64f, 0.14f, 1f);
        static readonly Color UrgentCol = new Color(0.92f, 0.22f, 0.15f, 1f);

        void Awake()
        {
            spoilage = GetComponent<Spoilage>();
            renderers = GetComponentsInChildren<Renderer>(true);
            BuildMiniBar();
        }

        void LateUpdate()
        {
            if (spoilage == null || worldCanvas == null) return;

            bool heldInHand = GetComponentInParent<PlayerHand>() != null;
            bool show = !heldInHand && spoilage.IsExposedAndWarning;
            if (!show)
            {
                if (worldCanvas.gameObject.activeSelf)
                    worldCanvas.gameObject.SetActive(false);
                return;
            }

            if (!worldCanvas.gameObject.activeSelf)
                worldCanvas.gameObject.SetActive(true);

            // Position cleanly above the item's visual top regardless of piece height or parent scale
            worldCanvas.transform.position = ComputeTopAnchor();

            // Keep crisp uniform world size even if parent has non-uniform scale
            var parentScale = transform.lossyScale;
            float sx = Mathf.Abs(parentScale.x) > 0.0001f ? WorldScale / parentScale.x : WorldScale;
            float sy = Mathf.Abs(parentScale.y) > 0.0001f ? WorldScale / parentScale.y : WorldScale;
            float sz = Mathf.Abs(parentScale.z) > 0.0001f ? WorldScale / parentScale.z : WorldScale;
            worldCanvas.transform.localScale = new Vector3(sx, sy, sz);

            float remaining = spoilage.WarningRemaining01;
            bool urgent = remaining <= 0.45f;
            Color barCol;
            if (urgent)
            {
                float pulse = 0.62f + 0.38f * Mathf.Abs(Mathf.Sin(Time.time * 11f));
                barCol = new Color(UrgentCol.r, UrgentCol.g * pulse, UrgentCol.b * pulse, 1f);
            }
            else
            {
                barCol = Color.Lerp(UrgentCol, AmberCol, Mathf.InverseLerp(0.45f, 1f, remaining));
            }

            if (fillImage != null)
            {
                fillImage.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(remaining), 1f);
                fillImage.color = barCol;
            }
            if (borderImage != null)
            {
                borderImage.color = urgent ? new Color(barCol.r, barCol.g, barCol.b, 0.9f) : BgCol;
            }

            if (cachedCam == null) cachedCam = Camera.main;
            if (cachedCam != null)
                worldCanvas.transform.rotation = cachedCam.transform.rotation;
        }

        Vector3 ComputeTopAnchor()
        {
            if (renderers != null && renderers.Length > 0)
            {
                bool hasBounds = false;
                Bounds b = default;
                for (int i = 0; i < renderers.Length; i++)
                {
                    var r = renderers[i];
                    if (r == null || !r.enabled) continue;
                    if (!hasBounds) { b = r.bounds; hasBounds = true; }
                    else b.Encapsulate(r.bounds);
                }
                if (hasBounds)
                    return new Vector3(b.center.x, b.max.y + VerticalPadding, b.center.z);
            }
            return transform.position + Vector3.up * (VerticalPadding + 0.08f);
        }

        void BuildMiniBar()
        {
            var canvasGo = new GameObject("SpoilageMiniBarCanvas", typeof(RectTransform), typeof(Canvas));
            canvasGo.transform.SetParent(transform, false);
            canvasGo.transform.localScale = Vector3.one * WorldScale;

            worldCanvas = canvasGo.GetComponent<Canvas>();
            worldCanvas.renderMode = RenderMode.WorldSpace;
            worldCanvas.sortingOrder = 55;

            var canvasRt = canvasGo.GetComponent<RectTransform>();
            canvasRt.sizeDelta = new Vector2(104f, 20f);

            // Outer frame
            var bgGo = new GameObject("Frame", typeof(RectTransform), typeof(Image));
            bgGo.transform.SetParent(canvasGo.transform, false);
            var bgRt = bgGo.GetComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;
            borderImage = bgGo.GetComponent<Image>();
            borderImage.color = BgCol;
            borderImage.raycastTarget = false;

            // Inner track
            var trackGo = new GameObject("Track", typeof(RectTransform), typeof(Image));
            trackGo.transform.SetParent(bgGo.transform, false);
            var trackRt = trackGo.GetComponent<RectTransform>();
            trackRt.anchorMin = Vector2.zero;
            trackRt.anchorMax = Vector2.one;
            trackRt.offsetMin = new Vector2(4f, 4f);
            trackRt.offsetMax = new Vector2(-4f, -4f);
            var trackImg = trackGo.GetComponent<Image>();
            trackImg.color = TrackCol;
            trackImg.raycastTarget = false;

            // Fill bar
            var fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(trackGo.transform, false);
            var fillRt = fillGo.GetComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;
            fillImage = fillGo.GetComponent<Image>();
            fillImage.color = AmberCol;
            fillImage.raycastTarget = false;

            canvasGo.SetActive(false);
        }
    }
}
