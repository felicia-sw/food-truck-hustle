using UnityEngine;

namespace FoodTruckHustle
{
    /// <summary>
    /// Voxel-style arrow (stacked cubes) that bobs and spins above the object the current tutorial step needs.
    /// Has no colliders, so it never blocks the player's interaction raycast.
    /// </summary>
    public class TutorialArrow : MonoBehaviour
    {
        const float HoverHeight = 0.28f;
        const float BobHeight = 0.06f;
        const float BobSpeed = 3f;
        const float SpinSpeed = 90f;

        Transform target;
        Vector3 anchor;   // top-centre of the target's visible bounds
        Material ownedMaterial;   // made at runtime when the prefab gave none; destroyed with the arrow

        /// <param name="material">Arrow material (from the tutorial prefab, so builds keep the shader).
        /// When null, a URP Unlit material is made at runtime.</param>
        public static TutorialArrow Create(Transform parent, Material material)
        {
            var root = new GameObject("TutorialArrow");
            root.transform.SetParent(parent, false);
            var mat = material;
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                mat.SetColor("_BaseColor", new Color(0.96f, 0.62f, 0.04f));
            }

            // Shaft on top, then a widening point made of two flat layers, pointing down.
            AddCube(root.transform, mat, new Vector3(0f, 0.24f, 0f), new Vector3(0.075f, 0.21f, 0.075f));
            AddCube(root.transform, mat, new Vector3(0f, 0.105f, 0f), new Vector3(0.21f, 0.06f, 0.21f));
            AddCube(root.transform, mat, new Vector3(0f, 0.045f, 0f), new Vector3(0.12f, 0.06f, 0.12f));

            var arrow = root.AddComponent<TutorialArrow>();
            if (material == null) arrow.ownedMaterial = mat;
            root.SetActive(false);
            return arrow;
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

        /// <summary>Point at <paramref name="newTarget"/>, or hide the arrow when it is null.</summary>
        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
            gameObject.SetActive(target != null);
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
            if (ownedMaterial != null) Destroy(ownedMaterial);
        }

        void LateUpdate()
        {
            if (target == null) { gameObject.SetActive(false); return; }
            float bob = Mathf.Sin(Time.unscaledTime * BobSpeed) * BobHeight;
            transform.position = anchor + Vector3.up * (HoverHeight + bob);
            transform.Rotate(0f, SpinSpeed * Time.unscaledDeltaTime, 0f, Space.World);
        }
    }
}
