using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace FoodTruckHustle.EditorTools
{
    /// <summary>
    /// Builds Resources/Tutorial/PF_Tutorial.prefab (TutorialManager plus its font and arrow material).
    /// TutorialBootstrap spawns it in gameplay scenes, so no scene has to be edited.
    /// A pixel font placed in Assets/FoodTruckHustle/Fonts is picked up automatically.
    /// </summary>
    public static class TutorialPrefabBuilder
    {
        const string PrefabDir = "Assets/FoodTruckHustle/Resources/Tutorial";
        const string PrefabPath = PrefabDir + "/PF_Tutorial.prefab";
        const string FontDir = "Assets/FoodTruckHustle/Fonts";
        const string ArrowMaterialPath = "Assets/FoodTruckHustle/Materials/M_TutorialArrow.mat";

        [MenuItem("Food Truck Hustle/Build Tutorial Prefab")]
        public static void Build()
        {
            Directory.CreateDirectory(PrefabDir);

            var root = new GameObject("PF_Tutorial");
            var manager = root.AddComponent<TutorialManager>();
            var so = new SerializedObject(manager);
            so.FindProperty("font").objectReferenceValue = PixelFont();
            so.FindProperty("arrowMaterial").objectReferenceValue = ArrowMaterial();
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            Debug.Log($"[TutorialPrefabBuilder] built {PrefabPath}");
        }

        [MenuItem("Food Truck Hustle/Reset Tutorial Progress")]
        public static void ResetProgress()
        {
            TutorialManager.ResetProgress();
            Debug.Log("[Tutorial] progress reset; it will run at the next Prep phase.");
        }

        static Font PixelFont()
        {
            if (!AssetDatabase.IsValidFolder(FontDir)) return null;
            return AssetDatabase.FindAssets("t:Font", new[] { FontDir })
                .Select(guid => AssetDatabase.LoadAssetAtPath<Font>(AssetDatabase.GUIDToAssetPath(guid)))
                .FirstOrDefault();
        }

        // Lit, so the arrow's faces shade like blocks.
        static Material ArrowMaterial()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(ArrowMaterialPath);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, ArrowMaterialPath);
            }
            mat.shader = Shader.Find("Universal Render Pipeline/Lit");
            mat.SetColor("_BaseColor", new Color(0.96f, 0.62f, 0.04f));
            mat.SetFloat("_Smoothness", 0f);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", new Color(0.35f, 0.2f, 0f));   // stays readable in the dim cabin
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
