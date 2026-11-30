using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FoodTruckHustle.EditorTools
{
    /// <summary>
    /// Menu: Food Truck Hustle > Build Cooking Test Scene.
    /// 1. Turns the food OBJ textures into URP materials (Materials/Food), including the chicken state set
    ///    (raw, floured, half cooked, golden, burnt, contaminated).
    /// 2. Builds food prefabs (Prefabs/Food) with FoodItem + Spoilage, item data (Data/Items) and menu recipes (Data/Recipes).
    /// 3. Copies Animation_Test.unity to Scenes/Test_Cooking.unity and wires every Person 2 station into it:
    ///    cutting board, fryer basket, stove pan, takeout assembly, fridge, sink, supply-box clutter,
    ///    day cycle, cabin lights, shutter/vent and CookingTestPanel (dummy keyboard keys).
    /// Safe to re-run: existing assets are updated in place, so their GUIDs and references survive.
    /// </summary>
    public static class CookingTestSceneBuilder
    {
        const string Root = "Assets/FoodTruckHustle/";
        const string FoodModels = Root + "Models/Food/";
        const string PropModels = Root + "Models/CookingProps/";
        const string MatDir = Root + "Materials/Food";
        const string PrefabDir = Root + "Prefabs/Food";
        const string ItemDir = Root + "Data/Items";
        const string RecipeDir = Root + "Data/Recipes";
        const string SourceScene = Root + "Scenes/Animation_Test.unity";
        const string ScenePath = Root + "Scenes/Test_Cooking.unity";
        const string SteamFx = Root + "Prefabs/FX/FX_Fryer_Steam.prefab";

        // OBJ material names that do not follow MAT_x -> TEX_x (taken from the .mtl files).
        static readonly Dictionary<string, string> TextureOverride = new Dictionary<string, string>
        {
            { "MAT_KFC07_Sauce_Liquid", "TEX_KFC07_Sauce_Thick" },
        };

        // Asset paths, not objects: opening the scene unloads unused assets, which would null loaded references.
        class FoodSet
        {
            public string whole, drumstick;
            public string[] menu;

            public FoodItem Whole => AssetDatabase.LoadAssetAtPath<GameObject>(whole).GetComponent<FoodItem>();
            public FoodItem Drumstick => AssetDatabase.LoadAssetAtPath<GameObject>(drumstick).GetComponent<FoodItem>();
            public MenuRecipe[] Menu => menu.Select(AssetDatabase.LoadAssetAtPath<MenuRecipe>).ToArray();
        }

        [MenuItem("Food Truck Hustle/Build Cooking Test Scene")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var food = BuildFoodAssets();
            BuildScene(food);
        }

        // ---------------------------------------------------------------- food assets

        static FoodSet BuildFoodAssets()
        {
            foreach (var d in new[] { MatDir, PrefabDir, ItemDir, RecipeDir }) Directory.CreateDirectory(d);

            var looks = new[]
            {
                Mat("TEX_FD_Chicken_Raw"), Mat("TEX_FD_Chicken_Floured"), Mat("TEX_FD_Chicken_HalfCooked"),
                Mat("TEX_FD_Chicken_GoldenCrispy"), Mat("TEX_FD_Chicken_Burnt"), Mat("TEX_FD_Chicken_Contaminated"),
            };

            var itemWhole = Item("Item_WholeChicken", "whole_chicken", "Ayam Utuh", true);
            var itemDrum = Item("Item_Drumstick", "drumstick", "Drumstick", true);
            var itemWing = Item("Item_Wing", "wing", "Sayap", true);
            var itemBoneless = Item("Item_Boneless", "boneless", "Boneless", true);

            var drum = FoodPrefab("Food_Drumstick", "FD-01_Ayam_Drumstick", itemDrum, looks, 9f, null);
            var wing = FoodPrefab("Food_Wing", "FD-02_Ayam_Wing", itemWing, looks, 7f, null);
            var boneless = FoodPrefab("Food_Boneless", "FD-03_Ayam_Boneless_VarA", itemBoneless, looks, 5f, null);
            var whole = FoodPrefab("Food_WholeChicken", "FD-04_Ayam_Utuh", itemWhole, looks, 20f,
                new[] { drum, drum, wing, wing, boneless, boneless });

            // One whole chicken = 2 drumsticks + 2 wings (one fryer basket: Box Combo) + 2 boneless (the pan: Box Boneless).
            var menu = new[]
            {
                Recipe("Recipe_Combo", "Box Combo", Item("Item_Box_Combo", "box_combo", "Box Combo", false), (itemDrum, 2), (itemWing, 2)),
                Recipe("Recipe_Drumstick", "Box Drumstick", Item("Item_Box_Drumstick", "box_drumstick", "Box Drumstick", false), (itemDrum, 2)),
                Recipe("Recipe_Wings", "Box Sayap", Item("Item_Box_Wings", "box_wings", "Box Sayap", false), (itemWing, 2)),
                Recipe("Recipe_Boneless", "Box Boneless", Item("Item_Box_Boneless", "box_boneless", "Box Boneless", false), (itemBoneless, 2)),
            };

            AssetDatabase.SaveAssets();
            return new FoodSet
            {
                whole = AssetDatabase.GetAssetPath(whole),
                drumstick = AssetDatabase.GetAssetPath(drum),
                menu = menu.Select(AssetDatabase.GetAssetPath).ToArray(),
            };
        }

        static FoodItem FoodPrefab(string prefabName, string model, ItemData data, Material[] looks, float cookSeconds,
            FoodItem[] cutResults)
        {
            var root = new GameObject(prefabName);
            var mesh = InstantiateModel(FoodModels + model + ".obj", root.transform);
            Retexture(mesh);

            // Bottom-centre of the mesh on the prefab origin, so items sit on whatever slot holds them.
            var b = BoundsOf(root);
            mesh.transform.localPosition -= new Vector3(b.center.x, b.min.y, b.center.z);
            b = BoundsOf(root);
            var col = root.AddComponent<BoxCollider>();   // for Person 1's interaction raycast
            col.center = b.center;
            col.size = b.size;

            var item = root.AddComponent<FoodItem>();
            root.AddComponent<Spoilage>();
            Set(item, "data", data);
            Set(item, "cookSeconds", cookSeconds);
            Set(item, "raw", looks[0]);
            Set(item, "floured", looks[1]);
            Set(item, "halfCooked", looks[2]);
            Set(item, "cooked", looks[3]);
            Set(item, "burnt", looks[4]);
            Set(item, "spoiled", looks[5]);
            Set(item, "cutResults", cutResults ?? new FoodItem[0]);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabDir}/{prefabName}.prefab");
            Object.DestroyImmediate(root);
            data.prefab = prefab;
            EditorUtility.SetDirty(data);
            return prefab.GetComponent<FoodItem>();
        }

        static ItemData Item(string file, string id, string displayName, bool needsFridge)
        {
            var item = LoadOrCreate<ItemData>($"{ItemDir}/{file}.asset");
            item.itemId = id;
            item.displayName = displayName;
            item.needsFridge = needsFridge;
            EditorUtility.SetDirty(item);
            return item;
        }

        static MenuRecipe Recipe(string file, string displayName, ItemData packaged, params (ItemData item, int count)[] parts)
        {
            var recipe = LoadOrCreate<MenuRecipe>($"{RecipeDir}/{file}.asset");
            recipe.displayName = displayName;
            recipe.packagedItem = packaged;
            recipe.ingredients = parts.Select(p => new MenuRecipe.Ingredient { item = p.item, count = p.count }).ToArray();
            EditorUtility.SetDirty(recipe);
            return recipe;
        }

        static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        // ---------------------------------------------------------------- materials

        /// URP Lit material for one texture (TEX_x -> Materials/Food/M_x.mat), updated in place on re-runs.
        static Material Mat(string textureName)
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{FoodModels}textures/{textureName}.png")
                      ?? AssetDatabase.LoadAssetAtPath<Texture2D>($"{PropModels}textures/{textureName}.png");
            if (tex == null) throw new System.InvalidOperationException($"texture {textureName}.png not found in Models/Food or Models/CookingProps");

            string path = $"{MatDir}/M_{textureName.Substring(4)}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) throw new System.InvalidOperationException("URP Lit shader not found");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", Color.white);
            mat.mainTexture = tex;
            mat.SetFloat("_Smoothness", Smoothness(textureName));
            mat.SetFloat("_Metallic", textureName.Contains("Stainless") ? 0.85f : 0f);
            if (textureName.Contains("Decal"))
            {
                mat.SetFloat("_AlphaClip", 1f);
                mat.SetFloat("_Cutoff", 0.5f);
                mat.EnableKeyword("_ALPHATEST_ON");
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // Roughness from Lighting/Food/README: wet raw meat and oily golden skin shine, flour and char are matte.
        static float Smoothness(string tex)
        {
            if (tex.Contains("Burnt") || tex.Contains("Flour") || tex.Contains("Kraft")) return 0.06f;
            if (tex.Contains("Raw") || tex.Contains("Golden") || tex.Contains("Egg") || tex.Contains("Sauce") || tex.Contains("Glaze")) return 0.82f;
            if (tex.Contains("Stainless")) return 0.7f;
            return 0.35f;
        }

        /// Replaces the OBJ's untextured MAT_x materials with the matching TEX_x URP materials.
        static void Retexture(GameObject go)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    string name = mats[i].name.Replace(" (Instance)", "");
                    if (!TextureOverride.TryGetValue(name, out string tex))
                        tex = name.StartsWith("MAT_") ? "TEX_" + name.Substring(4) : null;
                    if (tex == null || !TextureExists(tex))
                    {
                        Debug.LogWarning($"[CookingTestSceneBuilder] no texture for material '{name}' on {go.name}", go);
                        continue;
                    }
                    mats[i] = Mat(tex);
                }
                r.sharedMaterials = mats;
            }
        }

        /// For OBJ files exported without materials (the cooking props): one texture on every slot.
        static void RetextureAll(GameObject go, string textureName)
        {
            var mat = Mat(textureName);
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                r.sharedMaterials = Enumerable.Repeat(mat, Mathf.Max(1, r.sharedMaterials.Length)).ToArray();
        }

        static bool TextureExists(string tex) =>
            File.Exists($"{FoodModels}textures/{tex}.png") || File.Exists($"{PropModels}textures/{tex}.png");

        // ---------------------------------------------------------------- scene

        static void BuildScene(FoodSet food)
        {
            if (!File.Exists(SourceScene))
                throw new System.InvalidOperationException($"{SourceScene} missing: run Food Truck Hustle > Build Animation Test Scene first");
            var scene = EditorSceneManager.OpenScene(SourceScene, OpenSceneMode.Single);
            foreach (var old in Object.FindObjectsByType<AnimationTestPanel>()) Object.DestroyImmediate(old.gameObject);

            var hands = Object.FindAnyObjectByType<ChefHandsAnimator>();
            var stations = new GameObject("Cooking_Stations").transform;

            // Prep table: cutting board | counter | takeout box, along the table's long side.
            var table = BoundsOf(Find("PrepTable"));
            var along = table.size.x > table.size.z ? Vector3.right : Vector3.forward;
            var top = new Vector3(table.center.x, table.max.y, table.center.z);

            var boardGo = InstantiateModel(PropModels + "PRP-09_Cutting_Board.obj", stations);
            boardGo.name = "PRP-09_Cutting_Board";
            RetextureAll(boardGo, "TEX_PRP09_Cutting_Board");
            PlaceOn(boardGo, top - along * 0.28f);
            var board = boardGo.AddComponent<CuttingStation>();
            var boardTop = BoundsOf(boardGo);
            Holder(board, Anchor(boardGo.transform, new Vector3(boardTop.center.x, boardTop.max.y, boardTop.center.z)), 6, 3, 0.09f);
            Set(board, "hands", hands);

            var counterGo = new GameObject("Counter_Staging");
            counterGo.transform.SetParent(stations, false);
            counterGo.transform.position = top;
            var counter = counterGo.AddComponent<ItemHolder>();
            Holder(counter, counterGo.transform, 4, 2, 0.08f);

            var takeoutGroup = Find("Takeout");
            PlaceOn(takeoutGroup, top + along * 0.28f);
            var lid = Find("KFC-08_Takeout_Rig").GetComponent<OpenCloseAnimator>();
            var boxBase = BoundsOf(Find("KFC-08_Box_Base"));
            var assemblyGo = new GameObject("AssemblyStation");
            assemblyGo.transform.SetParent(takeoutGroup.transform, false);
            var assembly = assemblyGo.AddComponent<AssemblyStation>();
            Holder(assembly, Anchor(assemblyGo.transform, new Vector3(boxBase.center.x, boxBase.min.y + 0.015f, boxBase.center.z)), 6, 3, 0.05f);
            Set(assembly, "takeoutLid", lid);
            Set(assembly, "menu", food.Menu);
            Set(assembly, "hands", hands);

            // Deep fryer, left basket: items ride inside the basket.
            var basketGo = Find("EQP-01_Basket_Left");
            var fryerGo = new GameObject("FryerStation_Left");
            fryerGo.transform.SetParent(Find("Fryer").transform, false);
            var fryer = fryerGo.AddComponent<FryerStation>();
            var basketSlot = BottomCenter(basketGo) + Vector3.up * 0.02f;
            Holder(fryer, Anchor(basketGo.transform, basketSlot), 4, 2, 0.08f);
            Set(fryer, "basket", basketGo.GetComponent<FryerBasketAnimator>());
            Set(fryer, "hands", hands);
            Set(fryer, "burntSmoke", Smoke(fryerGo.transform, basketSlot + Vector3.up * 0.2f));

            // Stove, left burner: a saucepan on the ring, cooking while the knob is on.
            var ring = BoundsOf(Find("EQP-03_Burner_Ring_Left"));
            var ringTop = new Vector3(ring.center.x, ring.max.y, ring.center.z);
            var pan = InstantiateModel(FoodModels + "KFC-07_Saucepan.obj", stations);
            pan.name = "KFC-07_Saucepan";
            Retexture(pan);
            PlaceOn(pan, ringTop);
            var panSlot = BottomCenter(pan) + Vector3.up * 0.03f;
            var stove = pan.AddComponent<StoveStation>();
            Holder(stove, Anchor(pan.transform, panSlot), 4, 2, 0.06f);
            Set(stove, "knob", Find("EQP-03_Knob_Left").GetComponent<OpenCloseAnimator>());
            Set(stove, "glow", PointLight("Burner_Glow", pan.transform, ringTop + Vector3.up * 0.05f, new Color(1f, .45f, .15f), 1.5f, 0.7f, false));
            Set(stove, "burntSmoke", Smoke(pan.transform, panSlot + Vector3.up * 0.2f));

            // Fridge: storage slots inside, interior lamp while the door is open.
            var fridgeGroup = Find("Fridge");
            var door = Find("EQP-05_Fridge_Door").GetComponent<OpenCloseAnimator>();
            var fridgeGo = new GameObject("FridgeStorage");
            fridgeGo.transform.SetParent(fridgeGroup.transform, false);
            var fridge = fridgeGo.AddComponent<FridgeStorage>();
            var body = BoundsOf(Find("EQP-05_Fridge_Body"));
            Holder(fridge, Anchor(fridgeGo.transform, new Vector3(body.center.x, body.center.y - body.extents.y * 0.4f, body.center.z)), 8, 4, 0.07f);
            Set(fridge, "door", door);
            var lampPos = BoundsOf(Find("EQP-05_Interior_Light")).center;
            var lamp = PointLight("Fridge_Interior_Light", fridgeGroup.transform, lampPos, new Color(.72f, .92f, 1f), 1.2f, 0.8f, false);
            var lwo = lamp.gameObject.AddComponent<LightWhileOpen>();
            Set(lwo, "target", door);
            Set(lwo, "lamp", lamp);

            // Sink: left faucet handle runs the water.
            var sinkGo = new GameObject("SinkStation");
            sinkGo.transform.SetParent(Find("Sink").transform, false);
            var sink = sinkGo.AddComponent<SinkStation>();
            Set(sink, "faucetHandle", Find("EQP-09_Faucet_Handle_Left").GetComponent<OpenCloseAnimator>());

            // Supply boxes count as clutter once unpacked.
            var boxes = new[] { "S", "M", "L" }.Select(s => Find($"PRP-02_Box_{s}_Rig").GetComponent<OpenCloseAnimator>()).ToArray();
            foreach (var box in boxes) Set(box.gameObject.AddComponent<ClutterItem>(), "box", box);
            var safetyGo = new GameObject("Kitchen_Safety");
            var monitor = safetyGo.AddComponent<HygieneMonitor>();

            // Environment: sun cycle, ceiling lights, serving window shutter and vent glass.
            var envGo = new GameObject("Kitchen_Environment");
            var cycle = envGo.AddComponent<DayNightCycle>();
            Set(cycle, "sun", Find("Sun").GetComponent<Light>());
            var cabin = envGo.AddComponent<CabinLights>();
            Set(cabin, "neonTubes", CeilingLights(envGo.transform, new[] { "Ceiling_1_TL", "Ceiling_5_TL" }, new Color(1f, .96f, .72f), 1.4f));
            Set(cabin, "ledPanels", CeilingLights(envGo.transform, new[] { "Ceiling_3_LED", "Ceiling_6_LED" }, new Color(.9f, .96f, 1f), 1.1f));
            var openings = envGo.AddComponent<KitchenOpenings>();
            Set(openings, "shutter", Find("ENV_Shutter_Animated").GetComponent<OpenCloseAnimator>());
            Set(openings, "ventGlass", Find("ENV_VentGlass_Animated").GetComponent<OpenCloseAnimator>());

            var panel = new GameObject("CookingTestPanel").AddComponent<CookingTestPanel>();
            Set(panel, "board", board);
            Set(panel, "counter", counter);
            Set(panel, "fryer", fryer);
            Set(panel, "stove", stove);
            Set(panel, "assembly", assembly);
            Set(panel, "fridge", fridge);
            Set(panel, "sink", sink);
            Set(panel, "hygieneMonitor", monitor);
            Set(panel, "supplyBoxes", boxes);
            Set(panel, "cycle", cycle);
            Set(panel, "cabinLights", cabin);
            Set(panel, "openings", openings);
            Set(panel, "wholeChicken", food.Whole);
            Set(panel, "rawDrumstick", food.Drumstick);

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[CookingTestSceneBuilder] built {ScenePath}");
        }

        static Light[] CeilingLights(Transform parent, string[] names, Color color, float intensity)
        {
            var lights = new List<Light>();
            foreach (var n in names)
            {
                var go = FindOrNull(n);
                if (go == null) { Debug.LogWarning($"[CookingTestSceneBuilder] ceiling light '{n}' not found"); continue; }
                var b = BoundsOf(go);
                lights.Add(PointLight($"{n}_Light", parent, new Vector3(b.center.x, b.min.y - 0.1f, b.center.z), color, intensity, 3.5f, false));
            }
            return lights.ToArray();
        }

        static Light PointLight(string name, Transform parent, Vector3 worldPos, Color color, float intensity, float range, bool enabled)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(parent, false);
            light.transform.position = worldPos;
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;
            light.enabled = enabled;
            return light;
        }

        /// Dark smoke for burnt food, made from the fryer steam effect (unpacked so the changes are kept).
        static ParticleSystem Smoke(Transform parent, Vector3 worldPos)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(SteamFx);
            if (source == null)
            {
                Debug.LogWarning($"[CookingTestSceneBuilder] {SteamFx} missing (run Build Particle Prefabs); burnt smoke skipped");
                return null;
            }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(source, parent);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.name = "FX_Burnt_Smoke";
            go.transform.position = worldPos;
            go.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);   // FX emit along +Z: point it up
            var ps = go.GetComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.startColor = new Color(.12f, .11f, .1f, .7f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.1f);
            var emission = ps.emission;
            emission.rateOverTime = 30f;
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return ps;
        }

        // ---------------------------------------------------------------- helpers

        static GameObject InstantiateModel(string path, Transform parent)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null) throw new System.InvalidOperationException($"model {path} not found");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.name = Path.GetFileNameWithoutExtension(path);
            return go;
        }

        static GameObject FindOrNull(string name)
        {
            foreach (var root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
            {
                var t = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == name);
                if (t != null) return t.gameObject;
            }
            return null;
        }

        static GameObject Find(string name) =>
            FindOrNull(name) ?? throw new System.InvalidOperationException(
                $"'{name}' not found in {SourceScene}; rebuild it with Food Truck Hustle > Build Animation Test Scene");

        static Bounds BoundsOf(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            return b;
        }

        /// Moves `go` so the bottom-centre of its bounds lands on `worldPoint`.
        static void PlaceOn(GameObject go, Vector3 worldPoint)
        {
            var b = BoundsOf(go);
            go.transform.position += worldPoint - new Vector3(b.center.x, b.min.y, b.center.z);
        }

        /// Centre of the lowest vertices (the floor of a basket or pan), ignoring handles that stick out sideways.
        static Vector3 BottomCenter(GameObject go)
        {
            var points = new List<Vector3>();
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null) continue;
                var m = mf.transform.localToWorldMatrix;
                points.AddRange(mf.sharedMesh.vertices.Select(v => m.MultiplyPoint3x4(v)));
            }
            if (points.Count == 0) return go.transform.position;
            float minY = points.Min(p => p.y);
            var floor = points.Where(p => p.y <= minY + 0.02f).ToList();
            return new Vector3(floor.Average(p => p.x), minY, floor.Average(p => p.z));
        }

        static Transform Anchor(Transform parent, Vector3 worldPos)
        {
            var t = new GameObject("FoodSlot").transform;
            t.SetParent(parent, false);
            t.position = worldPos;
            t.rotation = Quaternion.identity;
            return t;
        }

        static void Holder(ItemHolder holder, Transform anchor, int capacity, int columns, float spacing)
        {
            Set(holder, "anchor", anchor);
            Set(holder, "capacity", capacity);
            Set(holder, "columns", columns);
            Set(holder, "spacing", spacing);
        }

        static void Set(Object target, string field, object value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null) throw new System.InvalidOperationException($"{target.GetType().Name} has no field '{field}'");
            switch (value)
            {
                case null: prop.objectReferenceValue = null; break;
                case Object[] array:
                    prop.arraySize = array.Length;
                    for (int i = 0; i < array.Length; i++) prop.GetArrayElementAtIndex(i).objectReferenceValue = array[i];
                    break;
                case Object obj: prop.objectReferenceValue = obj; break;
                case float f: prop.floatValue = f; break;
                case int n: prop.intValue = n; break;
                case bool b: prop.boolValue = b; break;
                default: throw new System.ArgumentException($"unsupported value for {field}: {value.GetType().Name}");
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
