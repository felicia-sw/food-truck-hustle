using UnityEngine;
using UnityEngine.UI;

namespace FoodTruckHustle
{
    /// <summary>
    /// High-visibility voxel tutorial marker:
    /// 1. Large pulsing neon emerald-cyan 3D voxel arrow + expanding halo ring + subtle point light above the target.
    /// 2. Screen-edge directional HUD chevron whenever the target is outside the player's field of view so players
    ///    never miss where to look next.
    /// Has no colliders, so it never blocks the player's interaction raycast.
    /// </summary>
    public class TutorialArrow : MonoBehaviour
    {
        const float HoverHeight = 0.34f;
        const float BobHeight = 0.09f;
        const float BobSpeed = 4.6f;
        const float SpinSpeed = 125f;

        static readonly Color NeonMain  = new Color(0.05f, 1.00f, 0.52f, 1f); // electric emerald-green
        static readonly Color NeonBright = new Color(0.62f, 1.00f, 0.84f, 1f); // bright mint flash
        static readonly Color OutlineCol = new Color(0.02f, 0.14f, 0.10f, 1f); // crisp dark contrast rim

        Transform target;
        Vector3 anchor;

        Transform arrowVisual;
        Light beaconLight;
        Material mainMat;
        Material tipMat;
        Material outlineMat;

        // Off-screen HUD directional indicator
        Canvas hudCanvas;
        RectTransform offscreenBadge;
        Image offscreenBg;

        /// <param name="material">Optional material from the tutorial prefab (used to preserve the Unlit shader in builds).</param>
        public static TutorialArrow Create(Transform parent, Material material)
        {
            var root = new GameObject("TutorialArrow");
            root.transform.SetParent(parent, false);

            var arrow = root.AddComponent<TutorialArrow>();
            arrow.BuildVisuals(material);
            arrow.BuildOffscreenIndicator();
            root.SetActive(false);
            return arrow;
        }

        void BuildVisuals(Material sourceMat)
        {
            Shader unlit = (sourceMat != null && sourceMat.shader != null)
                ? sourceMat.shader
                : (Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color"));

            mainMat = new Material(unlit);
            SetMatColor(mainMat, NeonMain);

            tipMat = new Material(unlit);
            SetMatColor(tipMat, NeonBright);

            outlineMat = new Material(unlit);
            SetMatColor(outlineMat, OutlineCol);

            // 3D Voxel Arrow: sleek green rectangle shaft + elongated isosceles triangle arrowhead pointing down
            arrowVisual = new GameObject("ArrowVisual").transform;
            arrowVisual.SetParent(transform, false);

            // Rectangular shaft
            AddCube(arrowVisual, mainMat, new Vector3(0f, 0.40f, 0f), new Vector3(0.085f, 0.24f, 0.085f));
            AddCube(arrowVisual, outlineMat, new Vector3(0f, 0.53f, 0f), new Vector3(0.105f, 0.025f, 0.105f));

            // Tall isosceles arrowhead (5 tapered rectangular steps from base to sharp tip)
            AddCube(arrowVisual, mainMat, new Vector3(0f, 0.255f, 0f), new Vector3(0.24f, 0.055f, 0.095f));
            AddCube(arrowVisual, mainMat, new Vector3(0f, 0.200f, 0f), new Vector3(0.19f, 0.055f, 0.090f));
            AddCube(arrowVisual, mainMat, new Vector3(0f, 0.145f, 0f), new Vector3(0.14f, 0.055f, 0.085f));
            AddCube(arrowVisual, mainMat, new Vector3(0f, 0.090f, 0f), new Vector3(0.09f, 0.055f, 0.080f));
            AddCube(arrowVisual, tipMat,  new Vector3(0f, 0.035f, 0f), new Vector3(0.045f, 0.055f, 0.065f));

            // Soft neon point light to gently highlight the target station
            var lightGo = new GameObject("BeaconLight");
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 0.14f, 0f);
            beaconLight = lightGo.AddComponent<Light>();
            beaconLight.type = LightType.Point;
            beaconLight.color = NeonMain;
            beaconLight.range = 1.9f;
            beaconLight.intensity = 1.6f;
            beaconLight.shadows = LightShadows.None;
        }

        void BuildOffscreenIndicator()
        {
            var canvasGo = new GameObject("TutorialArrow_OffscreenHUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);
            hudCanvas = canvasGo.GetComponent<Canvas>();
            hudCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            hudCanvas.sortingOrder = 140;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var badgeGo = new GameObject("OffscreenBadge", typeof(RectTransform), typeof(Image), typeof(Outline));
            badgeGo.transform.SetParent(canvasGo.transform, false);
            offscreenBadge = badgeGo.GetComponent<RectTransform>();
            offscreenBadge.sizeDelta = new Vector2(52f, 80f); // taller green rectangle for isosceles pointer

            offscreenBg = badgeGo.GetComponent<Image>();
            offscreenBg.color = NeonMain;
            offscreenBg.raycastTarget = false;

            var outl = badgeGo.GetComponent<Outline>();
            outl.effectColor = OutlineCol;
            outl.effectDistance = new Vector2(3f, -3f);

            var chevGo = new GameObject("Chevron", typeof(RectTransform), typeof(Text));
            chevGo.transform.SetParent(badgeGo.transform, false);
            var chevRt = chevGo.GetComponent<RectTransform>();
            chevRt.anchorMin = Vector2.zero;
            chevRt.anchorMax = Vector2.one;
            chevRt.offsetMin = Vector2.zero;
            chevRt.offsetMax = Vector2.zero;
            chevRt.localScale = new Vector3(0.72f, 1.30f, 1f); // tall sharp isosceles triangle silhouette

            var txt = chevGo.GetComponent<Text>();
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.text = "▲";
            txt.fontSize = 44;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = OutlineCol;
            txt.raycastTarget = false;

            badgeGo.SetActive(false);
        }

        static void AddCube(Transform parent, Material mat, Vector3 pos, Vector3 size)
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(cube.GetComponent<Collider>());
            cube.transform.SetParent(parent, false);
            cube.transform.localPosition = pos;
            cube.transform.localScale = size;
            var r = cube.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        static void SetMatColor(Material m, Color col)
        {
            if (m == null) return;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            if (m.HasProperty("_Color")) m.SetColor("_Color", col);
        }

        /// <summary>Point at <paramref name="newTarget"/>, or hide the arrow when it is null.</summary>
        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
            gameObject.SetActive(target != null);
            if (offscreenBadge != null) offscreenBadge.gameObject.SetActive(false);
            if (target == null) return;

            // Hover above the centre-top of the target. Stations are fitted with interaction colliders around
            // the visible machine (their own meshes can be tiny or offset), so prefer colliders, then meshes.
            if (TryBounds(target.GetComponentsInChildren<Collider>(), out var bounds) ||
                TryBounds(target.GetComponentsInChildren<Renderer>(), out bounds))
                anchor = new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);
            else
                anchor = target.position;
        }

        static bool TryBounds(Collider[] colliders, out Bounds bounds)
        {
            bounds = default;
            bool any = false;
            foreach (var c in colliders)
            {
                if (!c.enabled) continue;
                if (!any) { bounds = c.bounds; any = true; } else bounds.Encapsulate(c.bounds);
            }
            return any;
        }

        static bool TryBounds(Renderer[] renderers, out Bounds bounds)
        {
            bounds = default;
            if (renderers.Length == 0) return false;
            bounds = renderers[0].bounds;
            foreach (var r in renderers) bounds.Encapsulate(r.bounds);
            return true;
        }

        void OnDestroy()
        {
            if (mainMat != null) Destroy(mainMat);
            if (tipMat != null) Destroy(tipMat);
            if (outlineMat != null) Destroy(outlineMat);
        }

        void LateUpdate()
        {
            if (target == null) { gameObject.SetActive(false); return; }

            float t = Time.unscaledTime;

            // Snappy downward bounce (emphasizes pointing down at the target)
            float wave = Mathf.Sin(t * BobSpeed);
            float bob = wave * BobHeight;
            transform.position = anchor + Vector3.up * (HoverHeight + bob);

            // Spin + energetic pulse on arrow visual
            float pulse = 0.5f + 0.5f * Mathf.Sin(t * 7.5f);
            if (arrowVisual != null)
            {
                arrowVisual.Rotate(0f, SpinSpeed * Time.unscaledDeltaTime, 0f, Space.World);
                float s = Mathf.Lerp(1.0f, 1.15f, pulse);
                arrowVisual.localScale = new Vector3(s, s, s);
            }

            // Luminous color flash + beacon light pulse
            Color liveCol = Color.Lerp(NeonMain, NeonBright, pulse * 0.75f);
            SetMatColor(mainMat, liveCol);
            SetMatColor(tipMat, Color.Lerp(NeonBright, Color.white, pulse * 0.5f));
            if (beaconLight != null)
                beaconLight.intensity = Mathf.Lerp(1.0f, 2.4f, pulse);

            UpdateOffscreenIndicator(liveCol, pulse);
        }

        void UpdateOffscreenIndicator(Color liveCol, float pulse)
        {
            if (offscreenBadge == null) return;

            var cam = Camera.main;
            if (cam == null || !cam.enabled)
            {
                offscreenBadge.gameObject.SetActive(false);
                return;
            }

            Vector3 worldPoint = anchor + Vector3.up * (HoverHeight + 0.15f);
            Vector3 vp = cam.WorldToViewportPoint(worldPoint);
            bool inFront = vp.z > 0f;
            bool onScreen = inFront && vp.x >= 0.06f && vp.x <= 0.94f && vp.y >= 0.08f && vp.y <= 0.92f;

            if (onScreen)
            {
                if (offscreenBadge.gameObject.activeSelf)
                    offscreenBadge.gameObject.SetActive(false);
                return;
            }

            if (!offscreenBadge.gameObject.activeSelf)
                offscreenBadge.gameObject.SetActive(true);

            // Direction from screen center toward target (flipped when target is behind the camera)
            Vector2 dir = new Vector2(vp.x - 0.5f, vp.y - 0.5f);
            if (!inFront) dir = -dir;
            if (dir.sqrMagnitude < 0.0001f) dir = Vector2.down;
            dir.Normalize();

            // Clamp smoothly to an inset rectangle around the screen edges
            float maxX = 0.43f;
            float maxY = 0.39f;
            float scale = Mathf.Min(
                Mathf.Abs(dir.x) > 0.0001f ? maxX / Mathf.Abs(dir.x) : float.MaxValue,
                Mathf.Abs(dir.y) > 0.0001f ? maxY / Mathf.Abs(dir.y) : float.MaxValue);
            Vector2 clamped = new Vector2(0.5f, 0.5f) + dir * scale;

            offscreenBadge.anchorMin = clamped;
            offscreenBadge.anchorMax = clamped;
            offscreenBadge.anchoredPosition = Vector2.zero;

            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
            offscreenBadge.localRotation = Quaternion.Euler(0f, 0f, angle);

            float badgeScale = Mathf.Lerp(0.95f, 1.14f, pulse);
            offscreenBadge.localScale = new Vector3(badgeScale, badgeScale, 1f);
            if (offscreenBg != null) offscreenBg.color = liveCol;
        }
    }
}
