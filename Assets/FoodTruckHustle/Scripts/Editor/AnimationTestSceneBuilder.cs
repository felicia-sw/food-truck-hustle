using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FoodTruckHustle.EditorTools
{
    /// <summary>
    /// Builds Scenes/Animation_Test.unity: the kitchen with every animated object wired to its animator
    /// component, a customer at the serving window, the chef hands in a corner view, and AnimationTestPanel.
    /// Re-run from the menu after the FBX files change.
    /// Blender to Unity axes: x = -bx, y = bz, z = -by. Serving window is on the back wall (z = -1.25).
    /// </summary>
    public static class AnimationTestSceneBuilder
    {
        const string ModelDir = "Assets/FoodTruckHustle/Models/";
        const string ClipDir = "Assets/FoodTruckHustle/Animations/";
        const string ScenePath = "Assets/FoodTruckHustle/Scenes/Animation_Test.unity";

        [MenuItem("Food Truck Hustle/Build Animation Test Scene")]
        public static void Build()
        {
            ClipSplitter.SplitAll();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            AddLights();
            Spawn("ENV_Kitchen");

            // Serving-window shutter and vent glass are single-object FBX files: use their takes directly.
            var shutter = Spawn("ENV_Shutter_Animated");
            AddOpenClose(shutter, open: FbxTake("ENV_Shutter_Animated", "Shutter_Open"), close: null, startsOpen: false);
            var vent = Spawn("ENV_VentGlass_Animated");
            AddOpenClose(vent, open: null, close: FbxTake("ENV_VentGlass_Animated", "VentGlass_Close"), startsOpen: true);

            // Equipment: regroup each machine and place it in the truck.
            var eqp = Spawn("EQP_Equipment_Animated");
            var fryer = Group(eqp, "Fryer", "EQP-01_", new Vector3(1.35f, 0, 0), new Vector3(0.95f, 0, 0.35f), -90);
            var stove = Group(eqp, "Stove", "EQP-03_", new Vector3(2.65f, 0, 0), new Vector3(1.2f, 0, -0.55f), -90);
            var fridge = Group(eqp, "Fridge", "EQP-05_", new Vector3(-3.05f, 0, 0), new Vector3(-1.25f, 0, 0.5f), 90);
            var prep = Group(eqp, "PrepTable", "EQP-07_", Vector3.zero, new Vector3(-1.25f, 0, -0.55f), 90);
            var sink = Group(eqp, "Sink", "EQP-09_", new Vector3(-4.65f, 0, 0), new Vector3(-0.1f, 0, 1.0f), 180);
            Object.DestroyImmediate(eqp);   // only the large prep table is left; not used here

            // Particle effects. Positions are in each machine's FBX-local space (the group keeps it), taken
            // from the equipment bounds: oil surface y 0.75, burner rings y 0.86, faucet spout tip, fridge front.
            ParticlePrefabBuilder.BuildAll();
            var up = new Vector3(-90, 0, 0);
            var down = new Vector3(90, 0, 0);
            var steamMain = Fx(ParticlePrefabBuilder.Steam, fryer, new Vector3(1.35f, 0.76f, -0.1f), up).main;
            steamMain.playOnAwake = true;   // oil is always hot
            var basketX = new Dictionary<string, float> { { "Left", 1.58f }, { "Right", 1.12f } };
            var burnerX = new Dictionary<string, float> { { "Left", 2.90f }, { "Right", 2.40f } };

            foreach (var side in new[] { "Left", "Right" })
            {
                var basket = Child(fryer, $"EQP-01_Basket_{side}");
                var fb = Add<FryerBasketAnimator>(basket);
                Set(fb, "dipClip", Clip($"EQP-01_Basket_{side}__Basket_{side}_Dip"));
                Set(fb, "liftShakeClip", Clip($"EQP-01_Basket_{side}__Basket_{side}_Lift_Shake"));
                Set(fb, "splashOnDip", Fx(ParticlePrefabBuilder.OilSplash, fryer, new Vector3(basketX[side], 0.76f, -0.1f), up));
                Set(fb, "dripOnLift", Fx(ParticlePrefabBuilder.OilDrip, fryer, new Vector3(basketX[side], 0.95f, -0.08f), down));

                var knob = AddOpenClose(Child(stove, $"EQP-03_Knob_{side}"),
                    Clip($"EQP-03_Knob_{side}__Knob_{side}_On"), Clip($"EQP-03_Knob_{side}__Knob_{side}_Off"), false);
                Set(knob, "loopWhileOpen", Fx(ParticlePrefabBuilder.Flame, stove, new Vector3(burnerX[side], 0.87f, 0f), up));

                var handle = AddOpenClose(Child(sink, $"EQP-09_Faucet_Handle_{side}"),
                    Clip($"EQP-09_Faucet_Handle_{side}__Handle_{side}_Open"), null, false);
                Set(handle, "loopWhileOpen", Fx(ParticlePrefabBuilder.Water, sink, new Vector3(-4.65f, 1.0f, 0.03f), down));
            }
            var door = AddOpenClose(Child(fridge, "EQP-05_Fridge_Door"),
                Clip("EQP-05_Fridge_Door__Fridge_Open"), Clip("EQP-05_Fridge_Door__Fridge_Close"), false);
            Set(door, "burstOnOpen", Fx(ParticlePrefabBuilder.ColdMist, fridge, new Vector3(-3.05f, 0.5f, 0.35f), Vector3.zero));

            // Props: trash bin, supply boxes, takeout box.
            var props = Spawn("PRP_Props_Animated");
            var trash = Group(props, "TrashBin", "PRP-13_", new Vector3(0.9f, 0, 0), new Vector3(1.22f, 0, 1.02f), -90);
            var boxS = Group(props, "SupplyBox_S", "PRP-02_Box_S", Vector3.zero, new Vector3(-1.25f, 0.9f, 0.5f), 90);
            var boxM = Group(props, "SupplyBox_M", "PRP-02_Box_M", new Vector3(-0.8f, 0, 0), new Vector3(-0.75f, 0, -0.95f), 0);
            var boxL = Group(props, "SupplyBox_L", "PRP-02_Box_L", new Vector3(-1.8f, 0, 0), new Vector3(0.45f, 0, 0.75f), 0);
            var takeout = Group(props, "Takeout", "KFC-08_", new Vector3(0, 0, 0.8f), new Vector3(-1.2f, 0.9f, -0.55f), 90);
            Object.DestroyImmediate(props);

            AddOpenClose(Child(trash, "PRP-13_TrashBin_Rig"),
                Clip("PRP-13_TrashBin_Rig__TrashBin_Open"), Clip("PRP-13_TrashBin_Rig__TrashBin_Close"), false);
            foreach (var (box, size) in new[] { (boxS, "S"), (boxM, "M"), (boxL, "L") })
                AddOpenClose(Child(box, $"PRP-02_Box_{size}_Rig"), Clip($"PRP-02_Box_{size}_Rig__Box_{size}_Unpack"), null, false);
            AddOpenClose(Child(takeout, "KFC-08_Takeout_Rig"), null, Clip("KFC-08_Takeout_Rig__Takeout_Close"), true);

            // Customer waiting outside the serving window, facing the truck.
            var customer = Spawn("CHR_Rig_Animated");
            customer.name = "Customer";
            customer.transform.position = new Vector3(0f, 0f, -1.75f);
            var ca = Add<CustomerAnimator>(Child(customer, "CHR_Rig"));
            foreach (var clip in new[] { "Walk", "Idle_Wait", "Wave", "Happy", "Angry" })
                Set(ca, clip == "Idle_Wait" ? "idleWait" : char.ToLower(clip[0]) + clip.Substring(1), Clip($"CHR_Rig__{clip}"));
            SetupOutfit(customer);

            BuildCameras();
            new GameObject("AnimationTestPanel").AddComponent<AnimationTestPanel>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"[AnimationTestSceneBuilder] built {ScenePath}");
        }

        // ---------------------------------------------------------------- scene pieces

        static void AddLights()
        {
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.2f;
            sun.color = new Color(1f, .95f, .85f);
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(50, 150, 0);

            var cabin = new GameObject("Cabin_Light").AddComponent<Light>();
            cabin.type = LightType.Point;
            cabin.range = 4f;
            cabin.intensity = 0.8f;
            cabin.color = new Color(1f, .96f, .88f);
            cabin.transform.position = new Vector3(0f, 1.8f, 0f);

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Street_Ground";
            ground.transform.position = new Vector3(0, -0.11f, -3f);
            ground.transform.localScale = new Vector3(3, 1, 2);
            ground.GetComponent<Renderer>().sharedMaterial = Mat("M_Street_Asphalt", new Color(.23f, .23f, .25f));
        }

        static void BuildCameras()
        {
            var overview = new GameObject("Main Camera").AddComponent<Camera>();
            overview.tag = "MainCamera";
            overview.fieldOfView = 60f;
            overview.transform.position = new Vector3(0.05f, 1.75f, 2.6f);
            overview.transform.LookAt(new Vector3(0f, 0.75f, -0.7f));
            overview.gameObject.AddComponent<AudioListener>();

            // Chef hands live far from the kitchen and are seen by a small corner camera, posed exactly as
            // authored against Blender's FP_Camera (1.55 m high, looking 24 degrees down).
            var handsCam = new GameObject("Hands_Camera").AddComponent<Camera>();
            handsCam.rect = new Rect(0.55f, 0.02f, 0.43f, 0.36f);
            handsCam.depth = 1;
            handsCam.nearClipPlane = 0.03f;
            handsCam.fieldOfView = 46f;   // = Blender FP_Camera (73.7 deg horizontal at 16:9)
            handsCam.clearFlags = CameraClearFlags.SolidColor;
            handsCam.backgroundColor = new Color(.15f, .16f, .18f);
            handsCam.transform.position = new Vector3(20f, 0f, 20f);

            var hands = Spawn("CHR_FP_Hands_Tools_Animated");
            var authoredCamRot = Quaternion.LookRotation(new Vector3(0, -0.4067f, 0.9135f), new Vector3(0, 0.9135f, 0.4067f));
            var authoredCamPos = new Vector3(0, 1.55f, -0.15f);
            hands.transform.SetParent(handsCam.transform, false);
            hands.transform.localRotation = Quaternion.Inverse(authoredCamRot);
            hands.transform.localPosition = Quaternion.Inverse(authoredCamRot) * -authoredCamPos;
            var fbxCam = hands.transform.Find("FP_Camera");
            if (fbxCam != null) Object.DestroyImmediate(fbxCam.gameObject);

            foreach (var r in hands.GetComponentsInChildren<Renderer>())
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (r.name.StartsWith("FP_Skin")) r.sharedMaterial = Mat("M_FP_Skin", new Color(.93f, .76f, .62f));
                if (r.name.StartsWith("FP_Sleeve")) r.sharedMaterial = Mat("M_FP_ChefSleeve", new Color(.96f, .96f, .96f));
            }
            var light = new GameObject("Hands_Light").AddComponent<Light>();
            light.type = LightType.Point; light.range = 3f; light.intensity = 1f;
            light.transform.SetParent(handsCam.transform, false);
            light.transform.localPosition = new Vector3(0.3f, 0.5f, 0f);

            var cha = hands.AddComponent<ChefHandsAnimator>();
            Set(cha, "player", AddPlayer(Child(hands, "FP_Hands_Rig")));
            Set(cha, "idle", Clip("FP_Hands_Rig__Hands_Idle"));
            Set(cha, "pickup", Clip("FP_Hands_Rig__Hands_Pickup"));
            Set(cha, "place", Clip("FP_Hands_Rig__Hands_Place"));
            Set(cha, "knifeChop", Clip("FP_Hands_Rig__Hands_Knife_Chop"));
            Set(cha, "tongsGrab", Clip("FP_Hands_Rig__Hands_Tongs_Grab"));
            Set(cha, "basketLiftShake", Clip("FP_Hands_Rig__Hands_Basket_Lift_Shake"));
            Set(cha, "knife", Child(hands, "PRP-08_Chef_Knife"));
            Set(cha, "tongs", Child(hands, "PRP-07_Tongs"));
        }

        static void SetupOutfit(GameObject customer)
        {
            Renderer R(string n) => customer.transform.Find(n).GetComponent<Renderer>();
            var outfit = customer.AddComponent<CustomerOutfit>();
            var so = new SerializedObject(outfit);
            so.FindProperty("body").objectReferenceValue = R("CHR_Base_Body");
            SetArray(so, "tops", R("CHR_Top_Casual1"), R("CHR_Top_Casual2"));
            SetArray(so, "bottoms", R("CHR_Bottom_Casual1"), R("CHR_Bottom_Casual2"));
            SetArray(so, "hairs", R("CHR_Hair_A_Short"), R("CHR_Hair_B_Long"), R("CHR_Hair_C_Messy"));
            SetArray(so, "alwaysHidden", R("CHR_Top_Chef"), R("CHR_Bottom_Chef"), R("CHR_Head_ChefHat"),
                R("CHR_Top_Inspector"), R("CHR_Bottom_Inspector"), R("CHR_Head_InspectorHair"));
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------------------------------------------------------------- helpers

        static GameObject Spawn(string fbx)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(ModelDir + fbx + ".fbx");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.name = fbx;
            return go;
        }

        /// Moves the FBX root's children whose names start with `prefix` into a new group placed so the
        /// machine's old centre lands on `target`, turned by `yaw`. Children keep their local transforms,
        /// so clips authored relative to the FBX root still play correctly.
        static GameObject Group(GameObject fbxRoot, string name, string prefix, Vector3 oldCenter, Vector3 target, float yaw)
        {
            var group = new GameObject(name);
            foreach (var child in fbxRoot.transform.Cast<Transform>().Where(t => t.name.StartsWith(prefix)).ToList())
                child.SetParent(group.transform, false);
            var rot = Quaternion.Euler(0, yaw, 0);
            group.transform.SetPositionAndRotation(target - rot * oldCenter, rot);
            return group;
        }

        static GameObject Child(GameObject root, string name)
        {
            var t = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == name);
            if (t == null) throw new System.InvalidOperationException($"'{name}' not found under '{root.name}'");
            return t.gameObject;
        }

        static OpenCloseAnimator AddOpenClose(GameObject go, AnimationClip open, AnimationClip close, bool startsOpen)
        {
            var oc = Add<OpenCloseAnimator>(go);
            Set(oc, "openClip", open);
            Set(oc, "closeClip", close);
            var so = new SerializedObject(oc);
            so.FindProperty("startsOpen").boolValue = startsOpen;
            so.ApplyModifiedPropertiesWithoutUndo();
            return oc;
        }

        /// Places an FX prefab (kept linked to the prefab) under `parent` at a position in its local space.
        static ParticleSystem Fx(string prefab, GameObject parent, Vector3 localPos, Vector3 localEuler)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(ParticlePrefabBuilder.Load(prefab), parent.transform);
            go.transform.localPosition = localPos;
            go.transform.localEulerAngles = localEuler;
            return go.GetComponent<ParticleSystem>();
        }

        static T Add<T>(GameObject go) where T : Component
        {
            AddPlayer(go);
            return go.AddComponent<T>();
        }

        static ClipPlayer AddPlayer(GameObject go)
        {
            var existing = go.GetComponent<ClipPlayer>();
            return existing != null ? existing : go.AddComponent<ClipPlayer>();   // RequireComponent adds the Animator
        }

        static void Set(Component c, string field, Object value)
        {
            var so = new SerializedObject(c);
            var prop = so.FindProperty(field);
            if (prop == null) throw new System.InvalidOperationException($"{c.GetType().Name} has no field '{field}'");
            prop.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetArray(SerializedObject so, string field, params Object[] values)
        {
            var prop = so.FindProperty(field);
            prop.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }

        static AnimationClip Clip(string name)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipDir + name + ".anim");
            if (clip == null) throw new System.InvalidOperationException($"missing clip {name}; run Split Animation Clips");
            return clip;
        }

        static AnimationClip FbxTake(string fbx, string take) =>
            AssetDatabase.LoadAllAssetsAtPath(ModelDir + fbx + ".fbx").OfType<AnimationClip>().First(c => c.name.EndsWith(take));

        static Material Mat(string name, Color color)
        {
            const string dir = "Assets/FoodTruckHustle/Materials";
            string path = $"{dir}/{name}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;
            System.IO.Directory.CreateDirectory(dir);
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor", color);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }
    }
}
