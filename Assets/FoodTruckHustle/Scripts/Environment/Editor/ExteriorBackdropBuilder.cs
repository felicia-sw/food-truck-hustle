using UnityEditor;
using UnityEngine;

namespace FoodTruckHustle.EditorTools
{
    /// <summary>
    /// Adds the lightweight panoramic PNG street backdrop (with DayNightCycle tinting)
    /// plus textured asphalt road and sidewalk paving to the currently open scene.
    /// </summary>
    public static class ExteriorBackdropBuilder
    {
        const string EnvTexDir = "Assets/FoodTruckHustle/Textures/Env/";
        const string MatDir = "Assets/FoodTruckHustle/Materials/";

        [MenuItem("Food Truck Hustle/Add Exterior PNG Backdrop & World Textures")]
        public static void BuildInCurrentScene()
        {
            var existing = GameObject.Find("Exterior_Backdrop_Rig");
            if (existing != null) Object.DestroyImmediate(existing);

            var root = new GameObject("Exterior_Backdrop_Rig");

            // 1. Load or create URP Unlit backdrop material using T_Exterior_StreetBackdrop.png
            var backdropTex = AssetDatabase.LoadAssetAtPath<Texture2D>(EnvTexDir + "T_Exterior_StreetBackdrop.png");
            var backdropMat = EnsureMaterial(MatDir + "M_Exterior_StreetBackdrop.mat", "Universal Render Pipeline/Unlit", backdropTex, Vector2.one);

            // Panels form part of a polygon around the serving window: each faces the truck and shares an edge with
            // its neighbour, so no sky gap shows at the sides. Side panels are mirrored so the picture continues.
            // The picture's kerb line (30% up) sits on the ground, so shop fronts and landmarks fill the window.
            const float panelWidth = 17f, panelDistance = 11.5f, kerb = 0.30f;
            float panelHeight = panelWidth * 768f / 1376f;
            float step = 2f * Mathf.Atan(panelWidth * 0.5f / panelDistance) * Mathf.Rad2Deg;
            Renderer Panel(string name, float angle, float mirror)
            {
                var outward = Quaternion.Euler(0f, 180f + angle, 0f);
                var pos = new Vector3(0f, -0.1f + panelHeight * (0.5f - kerb), -1.25f) + outward * Vector3.forward * panelDistance;
                return CreateBackdropQuad(root.transform, name, pos, outward.eulerAngles, new Vector3(panelWidth * mirror, panelHeight, 1f), backdropMat);
            }
            var rCenter = Panel("Backdrop_Center", 0f, 1f);
            var rLeft = Panel("Backdrop_Left", step, -1f);
            var rRight = Panel("Backdrop_Right", -step, -1f);

            var tint = root.AddComponent<ExteriorBackdropTint>();
            var jktTex = AssetDatabase.LoadAssetAtPath<Texture2D>(EnvTexDir + "T_Backdrop_Jakarta.png");
            var sbyTex = AssetDatabase.LoadAssetAtPath<Texture2D>(EnvTexDir + "T_Backdrop_Surabaya.png");
            var bdgTex = AssetDatabase.LoadAssetAtPath<Texture2D>(EnvTexDir + "T_Backdrop_Bandung.png");
            var yogTex = AssetDatabase.LoadAssetAtPath<Texture2D>(EnvTexDir + "T_Backdrop_Yogyakarta.png");

            tint.Configure(
                new[] { rCenter, rLeft, rRight },
                backdropTex,
                new[]
                {
                    new ExteriorBackdropTint.CityBackdropSet { districtId = "jakarta",    variants = FilterNonNull(jktTex, backdropTex) },
                    new ExteriorBackdropTint.CityBackdropSet { districtId = "surabaya",   variants = FilterNonNull(sbyTex, backdropTex) },
                    new ExteriorBackdropTint.CityBackdropSet { districtId = "bandung",    variants = FilterNonNull(bdgTex, backdropTex) },
                    new ExteriorBackdropTint.CityBackdropSet { districtId = "yogyakarta", variants = FilterNonNull(yogTex, backdropTex) },
                });

            // 2. Apply Asphalt Road world texture to Street_Ground
            var asphaltTex = AssetDatabase.LoadAssetAtPath<Texture2D>(EnvTexDir + "T_World_AsphaltRoad.png");
            var asphaltMat = EnsureMaterial(MatDir + "M_World_AsphaltRoad.mat", "Universal Render Pipeline/Lit", asphaltTex, new Vector2(6f, 4f));
            var street = GameObject.Find("Street_Ground");
            if (street != null)
            {
                var r = street.GetComponent<Renderer>();
                if (r != null) r.sharedMaterial = asphaltMat;
            }

            // 3. Add Sidewalk Paving strip where customers queue outside the serving window
            var sidewalkTex = AssetDatabase.LoadAssetAtPath<Texture2D>(EnvTexDir + "T_World_SidewalkPaving.png");
            var sidewalkMat = EnsureMaterial(MatDir + "M_World_SidewalkPaving.mat", "Universal Render Pipeline/Lit", sidewalkTex, new Vector2(10f, 2f));
            var sidewalk = GameObject.CreatePrimitive(PrimitiveType.Cube);
            sidewalk.name = "Exterior_Sidewalk";
            sidewalk.transform.SetParent(root.transform, false);
            sidewalk.transform.position = new Vector3(0f, -0.09f, -2.55f);
            sidewalk.transform.localScale = new Vector3(24f, 0.12f, 2.6f);
            sidewalk.GetComponent<Renderer>().sharedMaterial = sidewalkMat;
            Object.DestroyImmediate(sidewalk.GetComponent<Collider>());

            AssetDatabase.SaveAssets();
            Debug.Log("[ExteriorBackdropBuilder] Added PNG exterior backdrop, asphalt road, and sidewalk paving.");
        }

        static Renderer CreateBackdropQuad(Transform parent, string name, Vector3 pos, Vector3 euler, Vector3 scale, Material mat)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = name;
            q.transform.SetParent(parent, false);
            q.transform.position = pos;
            q.transform.rotation = Quaternion.Euler(euler);
            q.transform.localScale = scale;
            var col = q.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
            var r = q.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return r;
        }

        static Texture2D[] FilterNonNull(params Texture2D[] items)
        {
            var list = new System.Collections.Generic.List<Texture2D>();
            foreach (var it in items)
                if (it != null) list.Add(it);
            return list.ToArray();
        }

        static Material EnsureMaterial(string path, string shaderName, Texture2D tex, Vector2 tiling)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                var shader = Shader.Find(shaderName) ?? Shader.Find("Sprites/Default");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            if (tex != null)
            {
                if (mat.HasProperty("_BaseMap"))
                {
                    mat.SetTexture("_BaseMap", tex);
                    mat.SetTextureScale("_BaseMap", tiling);
                }
                else
                {
                    mat.mainTexture = tex;
                    mat.mainTextureScale = tiling;
                }
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
