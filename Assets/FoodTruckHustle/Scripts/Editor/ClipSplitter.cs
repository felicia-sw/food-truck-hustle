using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace FoodTruckHustle.EditorTools
{
    // Splits every clip in the animated FBX files into one clip per moving top-level object.
    // Each FBX bakes ALL objects into every take (static keys for objects that do not move),
    // so playing the raw take on the whole FBX would snap every other object back to rest.
    // Output: Assets/FoodTruckHustle/Animations/<Object>__<Clip>.anim with paths relative to that object.
    public static class ClipSplitter
    {
        const string ModelDir = "Assets/FoodTruckHustle/Models";
        const string OutDir = "Assets/FoodTruckHustle/Animations";
        static readonly HashSet<string> Looping = new HashSet<string>
            { "Walk", "Idle_Wait", "Hands_Idle", "Faucet_Swing" };

        [MenuItem("Food Truck Hustle/Split Animation Clips")]
        public static void SplitAll()
        {
            Directory.CreateDirectory(OutDir);
            int made = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { ModelDir }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var clips = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                    .Where(c => !c.name.StartsWith("__preview__")).ToList();
                foreach (var src in clips) made += Split(src);
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[ClipSplitter] wrote {made} clips to {OutDir}");
        }

        static int Split(AnimationClip src)
        {
            string clipName = src.name.Contains("|") ? src.name.Split('|').Last() : src.name;
            var bindings = AnimationUtility.GetCurveBindings(src);
            var byTop = bindings.Where(b => b.path != "").GroupBy(b => b.path.Split('/')[0]);
            int made = 0;
            foreach (var group in byTop)
            {
                bool moves = group.Any(b =>
                {
                    var c = AnimationUtility.GetEditorCurve(src, b);
                    return c != null && c.keys.Length > 1 && c.keys.Max(k => k.value) - c.keys.Min(k => k.value) > 1e-4f;
                });
                if (!moves) continue;

                var dst = new AnimationClip { name = $"{group.Key}__{clipName}", frameRate = src.frameRate };
                foreach (var b in group)
                {
                    var curve = AnimationUtility.GetEditorCurve(src, b);
                    string rel = b.path == group.Key ? "" : b.path.Substring(group.Key.Length + 1);
                    var nb = EditorCurveBinding.FloatCurve(rel, b.type, b.propertyName);
                    AnimationUtility.SetEditorCurve(dst, nb, curve);
                }
                var settings = AnimationUtility.GetAnimationClipSettings(dst);
                settings.loopTime = Looping.Contains(clipName);
                AnimationUtility.SetAnimationClipSettings(dst, settings);

                // Overwrite in place so the .anim keeps its GUID and scene references survive a re-split.
                string file = $"{OutDir}/{Sanitize(dst.name)}.anim";
                var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(file);
                if (existing != null)
                {
                    EditorUtility.CopySerialized(dst, existing);
                    EditorUtility.SetDirty(existing);
                }
                else AssetDatabase.CreateAsset(dst, file);
                made++;
            }
            return made;
        }

        static string Sanitize(string s) => string.Join("_", s.Split(Path.GetInvalidFileNameChars()));
    }
}
