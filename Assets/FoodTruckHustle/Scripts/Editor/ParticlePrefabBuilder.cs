using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace FoodTruckHustle.EditorTools
{
    /// <summary>
    /// Builds the kitchen particle prefabs in Assets/FoodTruckHustle/Prefabs/FX. Particles are untextured
    /// quads, so they render as small squares that match the voxel art. Every effect emits along its local +Z;
    /// the scene builder rotates it to point up (steam, flame) or down (water).
    /// </summary>
    public static class ParticlePrefabBuilder
    {
        public const string Dir = "Assets/FoodTruckHustle/Prefabs/FX";
        const string MatDir = "Assets/FoodTruckHustle/Materials/FX";

        public const string Steam = "FX_Fryer_Steam";
        public const string OilSplash = "FX_Oil_Splash";
        public const string OilDrip = "FX_Oil_Drip";
        public const string Flame = "FX_Stove_Flame";
        public const string ColdMist = "FX_Fridge_ColdMist";
        public const string Water = "FX_Tap_Water";

        [MenuItem("Food Truck Hustle/Build Particle Prefabs")]
        public static void BuildAll()
        {
            Directory.CreateDirectory(Dir);
            Directory.CreateDirectory(MatDir);
            var alpha = Material("M_FX_Alpha");

            // Hot oil gives off a thin, constant steam.
            Save(Steam, alpha, loop: true, ps =>
            {
                var m = ps.main;
                m.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2f);
                m.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.3f);
                m.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.06f);
                m.startColor = new Color(1f, 1f, 1f, 0.35f);
                m.gravityModifier = -0.02f;
                var e = ps.emission; e.rateOverTime = 14f;
                var s = ps.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = new Vector3(0.7f, 0.45f, 0.01f);
                Grow(ps, 1f, 2.5f); Fade(ps);
            });

            // Basket hits the oil: one quick burst of hot droplets.
            Save(OilSplash, alpha, loop: false, ps =>
            {
                var m = ps.main;
                m.duration = 0.3f;
                m.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.6f);
                m.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.2f);
                m.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.025f);
                m.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, .82f, .35f), new Color(1f, .95f, .7f));
                m.gravityModifier = 1f;
                var e = ps.emission; e.rateOverTime = 0f; e.SetBursts(new[] { new ParticleSystem.Burst(0.25f, 35) });
                var s = ps.shape; s.shapeType = ParticleSystemShapeType.Cone; s.angle = 40f; s.radius = 0.1f;
                Fade(ps);
            });

            // Basket lifted and shaken: oil drips back into the fryer.
            Save(OilDrip, alpha, loop: false, ps =>
            {
                var m = ps.main;
                m.duration = 1.1f;
                m.startLifetime = 0.5f;
                m.startSpeed = 0.05f;
                m.startSize = new ParticleSystem.MinMaxCurve(0.01f, 0.018f);
                m.startColor = new Color(1f, .8f, .3f, 0.9f);
                m.gravityModifier = 0.8f;
                var e = ps.emission; e.rateOverTime = 30f;
                var s = ps.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = new Vector3(0.22f, 0.3f, 0.01f);
            });

            // Gas burner ring: small blue-to-orange flames. Alpha-blended, not additive: additive glow
            // disappears against the white stainless kitchen.
            Save(Flame, alpha, loop: true, ps =>
            {
                var m = ps.main;
                m.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.4f);
                m.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.3f);
                m.startSize = new ParticleSystem.MinMaxCurve(0.015f, 0.03f);
                m.startColor = Color.white;   // colour comes from the gradient below
                var e = ps.emission; e.rateOverTime = 70f;
                var s = ps.shape; s.shapeType = ParticleSystemShapeType.Circle; s.radius = 0.075f; s.radiusThickness = 0.15f;
                var col = ps.colorOverLifetime; col.enabled = true;
                col.color = Gradient((0f, new Color(.1f, .35f, 1f), 1f), (0.45f, new Color(1f, .5f, .05f), 1f), (1f, new Color(.95f, .2f, .02f), 0f));
                Grow(ps, 1f, 0.3f);
            });

            // Fridge door opens: a puff of cold air that drifts out and sinks.
            Save(ColdMist, alpha, loop: false, ps =>
            {
                var m = ps.main;
                m.duration = 0.6f;
                m.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.4f);
                m.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.35f);
                m.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.08f);
                m.startColor = new Color(.85f, .95f, 1f, 0.45f);
                m.gravityModifier = 0.05f;
                var e = ps.emission; e.rateOverTime = 0f; e.SetBursts(new[] { new ParticleSystem.Burst(0.1f, 40) });
                var s = ps.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = new Vector3(0.6f, 0.6f, 0.02f);
                Grow(ps, 1f, 2f); Fade(ps);
            });

            // Tap open: a steady thin stream.
            Save(Water, alpha, loop: true, ps =>
            {
                var m = ps.main;
                m.startLifetime = 0.25f;
                m.startSpeed = 0.6f;
                m.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.02f);
                m.startColor = new Color(.55f, .8f, 1f, 0.8f);
                m.gravityModifier = 1f;
                var e = ps.emission; e.rateOverTime = 120f;
                var s = ps.shape; s.shapeType = ParticleSystemShapeType.Circle; s.radius = 0.008f;
            });

            AssetDatabase.SaveAssets();
            Debug.Log($"[ParticlePrefabBuilder] built 6 prefabs in {Dir}");
        }

        public static GameObject Load(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{Dir}/{name}.prefab");

        // ---------------------------------------------------------------- helpers

        static void Save(string name, Material mat, bool loop, System.Action<ParticleSystem> configure)
        {
            var go = new GameObject(name);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = loop;
            main.playOnAwake = false;                 // the animator components decide when it plays
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 300;
            configure(ps);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            PrefabUtility.SaveAsPrefabAsset(go, $"{Dir}/{name}.prefab");
            Object.DestroyImmediate(go);
        }

        static void Fade(ParticleSystem ps)
        {
            var col = ps.colorOverLifetime; col.enabled = true;
            col.color = Gradient((0f, Color.white, 1f), (0.7f, Color.white, 0.8f), (1f, Color.white, 0f));
        }

        static void Grow(ParticleSystem ps, float from, float to)
        {
            var size = ps.sizeOverLifetime; size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, from, 1f, to));
        }

        static ParticleSystem.MinMaxGradient Gradient(params (float t, Color c, float a)[] keys)
        {
            var g = new UnityEngine.Gradient();
            var colors = new GradientColorKey[keys.Length];
            var alphas = new GradientAlphaKey[keys.Length];
            for (int i = 0; i < keys.Length; i++)
            {
                colors[i] = new GradientColorKey(keys[i].c, keys[i].t);
                alphas[i] = new GradientAlphaKey(keys[i].a, keys[i].t);
            }
            g.SetKeys(colors, alphas);
            return new ParticleSystem.MinMaxGradient(g);
        }

        // URP unlit particle material, alpha-blended; no texture so each particle is a plain square.
        static Material Material(string name)
        {
            string path = $"{MatDir}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetFloat("_Surface", 1f);   // transparent
            m.SetFloat("_Blend", 0f);     // alpha
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            m.SetColor("_BaseColor", Color.white);
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
