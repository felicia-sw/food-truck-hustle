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
        Transform haloRing;
        Light beaconLight;
        Material mainMat;
        Material haloMat;
        Material outlineMat;

        // Off-screen HUD directional indicator
        Canvas hudCanvas;
        RectTransform offscreenBadge;
        RectTransform offscreenChevron;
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

            haloMat = new Material(unlit);
            SetMatColor(haloMat, NeonBright);

            outlineMat = new Material(unlit);
            SetMatColor(outlineMat, OutlineCol);

            // 3D Voxel Arrow (bolder, ~1.4x larger, with dark contrast backing rim)
            arrowVisual = new GameObject("ArrowVisual").transform;
            arrowVisual.SetParent(transform, false);

            // Shaft
            AddCube(arrowVisual, mainMat, new Vector3(0f, 0.33f, 0f), new Vector3(0.10f, 0.28f, 0.10f));
            AddCube(arrowVisual, outlineMat, new Vector3(0f, 0.48f, 0f), new Vector3(0.12f, 0.03f, 0.12f));
            // Arrowhead (3 crisp voxel tiers pointing sharply downward)
            AddCube(arrowVisual, mainMat, new Vector3(0f, 0.16f, 0f), new Vector3(0.30f, 0.075f, 0.30f));
            AddCube(arrowVisual, mainMat, new Vector3(0f, 0.09f, 0f), new Vector3(0.19f, 0.07f, 0.19f));
            AddCube(arrowVisual, mainMat, new Vector3(0f, 0.03f, 0f), new Vector3(0.085f, 0.06f, 0.085f));
            // Bright tip cap
            AddCube(arrowVisual, haloMat, new Vector3(0f, -0.01f, 0f), new Vector3(0.055f, 0.04f, 0.055f));

            // Expanding pulsing voxel halo ring hovering near the target top
            haloRing = new GameObject("HaloRing").transform;
            haloRing.SetParent(transform, false);
            const float r = 0.20f;
            const float thick = 0.032f;
            AddCube(haloRing, haloMat, new Vector3(0f, 0f,  r), new Vector3(r * 2f + thick, thick, thick));
            AddCube(haloRing, haloMat, new Vector3(0f, 0f, -r), new Vector3(r * 2f + thick, thick, thick));
            AddCube(haloRing, haloMat, new Vector3( r, 0f, 0f), new Vector3(thick, thick, r * 2f - thick));
            AddCube(haloRing, haloMat, new Vector3(-r, 0f, 0f), new Vector3(thick, thick, r * 2f - thick));

            // Soft neon point light to gently highlight the target station
            var lightGo = new GameObject("BeaconLight");
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 0.12f, 0f);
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
            offscreenBadge.sizeDelta = new Vector2(68f, 68f);

            offscreenBg = badgeGo.GetComponent<Image>();
            offscreenBg.color = NeonMain;
            offscreenBg.raycastTarget = false;

            var outl = badgeGo.GetComponent<Outline>();
            outl.effectColor = OutlineCol;
            outl.effectDistance = new Vector2(3f, -3f);

            var chevGo = new GameObject("Chevron", typeof(RectTransform), typeof(Text));
            chevGo.transform.SetParent(badgeGo.transform, false);
            offscreenChevron = chevGo.GetComponent<RectTransform>();
            offscreenChevron.anchorMin = Vector2.zero;
            offscreenChevron.anchorMax = Vector2.one;
            offscreenChevron.offsetMin = Vector2.zero;
            offscreenChevron.offsetMax = Vector2.zero;

            var txt = chevGo.GetComponent<Text>();
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.text = "▲";
            txt.fontSize = 38;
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
            if (haloMat != null) Destroy(haloMat);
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

            // Counter-rotating pulsing halo ring anchored just above the target surface
            if (haloRing != null)
            {
                haloRing.position = anchor + Vector3.up * 0.10f;
                haloRing.Rotate(0f, -SpinSpeed * 0.7f * Time.unscaledDeltaTime, 0f, Space.World);
                float hs = Mathf.Lerp(0.88f, 1.32f, pulse);
                haloRing.localScale = new Vector3(hs, 1f, hs);
            }

            // Luminous color flash + beacon light pulse
            Color liveCol = Color.Lerp(NeonMain, NeonBright, pulse * 0.75f);
            SetMatColor(mainMat, liveCol);
            SetMatColor(haloMat, Color.Lerp(NeonBright, Color.white, pulse * 0.5f));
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
            offscreenChevron.localRotation = Quaternion.Euler(0f, 0f, angle);

            float badgeScale = Mathf.Lerp(0.95f, 1.14f, pulse);
            offscreenBadge.localScale = new Vector3(badgeScale, badgeScale, 1f);
            if (offscreenBg != null) offscreenBg.color = liveCol;
        }
    }
}
