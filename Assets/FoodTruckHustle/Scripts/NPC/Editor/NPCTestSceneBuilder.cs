using System.IO;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace FoodTruckHustle.EditorTools
{
    /// <summary>
    /// Generates Person 3's deliverable prefabs (PF_Customer, PF_ServingWindow, PF_GameManagers, PF_MainCanvasUI)
    /// and builds Assets/FoodTruckHustle/Scenes/Test_NPC.unity with a baked NavMeshSurface and dummy test controls.
    /// </summary>
    public static class NPCTestSceneBuilder
    {
        const string ModelDir = "Assets/FoodTruckHustle/Models/";
        const string ClipDir = "Assets/FoodTruckHustle/Animations/";
        const string DataItemDir = "Assets/FoodTruckHustle/Data/Items/";
        const string PrefabDir = "Assets/FoodTruckHustle/Prefabs/";
        const string ScenePath = "Assets/FoodTruckHustle/Scenes/Test_NPC.unity";

        [MenuItem("Food Truck Hustle/Build NPC & UI Test Scene (Person 3)")]
        public static void Build()
        {
            Directory.CreateDirectory(PrefabDir);
            ClipSplitter.SplitAll();
            UIGraphicGenerator.EnsureAllSprites();

            var customerPrefab = BuildCustomerPrefab();
            var servingWindowPrefab = BuildServingWindowPrefab();
            var managersPrefab = BuildGameManagersPrefab();
            var canvasPrefab = BuildMainCanvasPrefab();

            BuildTestScene(customerPrefab, servingWindowPrefab, managersPrefab, canvasPrefab);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[NPCTestSceneBuilder] Built Person 3 prefabs and {ScenePath}");
        }

        // ---------------------------------------------------------------- prefabs

        static GameObject BuildCustomerPrefab()
        {
            var root = SpawnFbxUnpacked("CHR_Rig_Animated");
            root.name = "PF_Customer";

            var rig = Child(root, "CHR_Rig");
            var anim = Add<CustomerAnimator>(rig);
            Set(anim, "walk", Clip("CHR_Rig__Walk"));
            Set(anim, "idleWait", Clip("CHR_Rig__Idle_Wait"));
            Set(anim, "wave", Clip("CHR_Rig__Wave"));
            Set(anim, "happy", Clip("CHR_Rig__Happy"));
            Set(anim, "angry", Clip("CHR_Rig__Angry"));

            SetupOutfit(root);

            var agent = root.AddComponent<NavMeshAgent>();
            agent.radius = 0.35f;
            agent.height = 1.75f;
            agent.speed = 2.2f;
            agent.stoppingDistance = 0.18f;

            root.AddComponent<CustomerAI>();

            var prefab = SavePrefab(root, PrefabDir + "PF_Customer.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        static GameObject BuildServingWindowPrefab()
        {
            var root = new GameObject("PF_ServingWindow");
            var col = root.AddComponent<BoxCollider>();
            col.size = new Vector3(1.6f, 1.1f, 0.5f);
            col.center = new Vector3(0f, 1.15f, 0f);
            col.isTrigger = false;

            root.AddComponent<ServingWindowInteractable>();

            var prefab = SavePrefab(root, PrefabDir + "PF_ServingWindow.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        static GameObject BuildGameManagersPrefab()
        {
            var root = new GameObject("PF_GameManagers");
            var gm = root.AddComponent<GameManager>();
            SetBool(gm, "lockCursorDuringPlay", false);

            root.AddComponent<EconomyManager>();
            root.AddComponent<HygieneManager>();
            root.AddComponent<AudioManager>();
            var om = root.AddComponent<OrderManager>();

            var menuItems = new[]
            {
                LoadItem("Item_Box_Drumstick"),
                LoadItem("Item_Box_Wings"),
                LoadItem("Item_Box_Boneless"),
                LoadItem("Item_Box_Combo")
            }.Where(x => x != null).ToArray();

            var so = new SerializedObject(om);
            var prop = so.FindProperty("menuItems");
            prop.arraySize = menuItems.Length;
            for (int i = 0; i < menuItems.Length; i++)
                prop.GetArrayElementAtIndex(i).objectReferenceValue = menuItems[i];
            so.ApplyModifiedPropertiesWithoutUndo();

            var prefab = SavePrefab(root, PrefabDir + "PF_GameManagers.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        static GameObject BuildMainCanvasPrefab()
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var canvasGo = new GameObject("PF_MainCanvasUI");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();
            var uiManager = canvasGo.AddComponent<UIManager>();

            // --- HUD Panel ---
            var hud = CreatePanel(canvasGo.transform, "HUD_Panel", Color.clear);
            Stretch(hud);
            var hudCtrl = hud.AddComponent<HUDController>();

            var topBar = CreatePanel(hud.transform, "TopBar", new Color(0.06f, 0.09f, 0.14f, 0.82f));
            AnchorRect(topBar, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -12f), new Vector2(-24f, 76f));

            var moneyIcon = CreateIcon(topBar.transform, "CoinIcon", "UI_Icon_Coin.png", new Vector2(0f, 0.5f), new Vector2(28f, 0f), new Vector2(36f, 36f));
            var moneyText = CreateText(topBar.transform, "MoneyText", "$200", font, 30, TextAnchor.MiddleLeft, new Color(0.45f, 0.96f, 0.56f));
            moneyText.fontStyle = FontStyle.Bold;
            AnchorRect(moneyText.gameObject, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(68f, 0f), new Vector2(200f, 0f));

            CreateIcon(topBar.transform, "ClockIcon", "UI_Icon_Clock.png", new Vector2(0.5f, 0.5f), new Vector2(-130f, 12f), new Vector2(28f, 28f));
            var clockText = CreateText(topBar.transform, "ClockText", "Hari 1  •  11:00", font, 24, TextAnchor.MiddleCenter, Color.white);
            clockText.fontStyle = FontStyle.Bold;
            AnchorRect(clockText.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(10f, 12f), new Vector2(320f, 34f));

            var phaseText = CreateText(topBar.transform, "PhaseText", "PREP", font, 17, TextAnchor.MiddleCenter, new Color(0.99f, 0.78f, 0.35f));
            AnchorRect(phaseText.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -18f), new Vector2(460f, 26f));

            CreateIcon(topBar.transform, "HygieneIcon", "UI_Icon_Hygiene.png", new Vector2(1f, 0.5f), new Vector2(-276f, 10f), new Vector2(26f, 26f));
            var hygBg = CreatePanel(topBar.transform, "HygieneBarBG", new Color(0.2f, 0.24f, 0.3f, 0.9f));
            AnchorRect(hygBg, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-24f, 10f), new Vector2(240f, 22f));
            var hygFill = CreateFilledImage(hygBg.transform, "HygieneFill", new Color(0.18f, 0.78f, 0.35f));
            var hygText = CreateText(hygBg.transform, "HygieneText", "Hygiene 100%", font, 15, TextAnchor.MiddleCenter, Color.white);
            hygText.fontStyle = FontStyle.Bold;
            Stretch(hygText.gameObject);

            CreateIcon(topBar.transform, "TruckIcon", "UI_Icon_Truck.png", new Vector2(1f, 0.5f), new Vector2(-150f, -18f), new Vector2(22f, 22f));
            var truckText = CreateText(topBar.transform, "TruckStatusText", "Truk: Kusam", font, 16, TextAnchor.MiddleRight, new Color(0.98f, 0.76f, 0.42f));
            AnchorRect(truckText.gameObject, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-24f, -18f), new Vector2(180f, 24f));

            // Crosshair Ring + Prompt
            var crosshair = CreateIcon(hud.transform, "Crosshair", "UI_CrosshairRing.png", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(24f, 24f));

            var promptBox = CreatePanel(hud.transform, "PromptBox", new Color(0.06f, 0.09f, 0.14f, 0.85f));
            AnchorRect(promptBox, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -54f), new Vector2(480f, 44f));
            var promptText = CreateText(promptBox.transform, "PromptText", "", font, 20, TextAnchor.MiddleCenter, Color.white);
            Stretch(promptText.gameObject);

            var holdBg = CreatePanel(promptBox.transform, "HoldBar", new Color(0.2f, 0.2f, 0.25f, 0.8f));
            AnchorRect(holdBg, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 0f), new Vector2(0f, 6f));
            var holdFill = CreateFilledImage(holdBg.transform, "HoldFill", new Color(0.95f, 0.55f, 0.15f));

            // Active Order Card (top-right under top bar)
            var orderCard = CreatePanel(hud.transform, "ActiveOrderCard", new Color(0.08f, 0.12f, 0.20f, 0.88f));
            AnchorRect(orderCard, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -104f), new Vector2(360f, 108f));
            var orderTitle = CreateText(orderCard.transform, "OrderTitle", "Pesanan: Box Combo", font, 22, TextAnchor.MiddleLeft, new Color(1f, 0.88f, 0.45f));
            AnchorRect(orderTitle.gameObject, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -12f), new Vector2(-28f, 32f));
            var orderSub = CreateText(orderCard.transform, "OrderSub", "ORD-001 • $25 • Sisa 60d", font, 16, TextAnchor.MiddleLeft, Color.white);
            AnchorRect(orderSub.gameObject, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -46f), new Vector2(-28f, 26f));
            var patBg = CreatePanel(orderCard.transform, "PatienceBG", new Color(0.2f, 0.24f, 0.3f, 0.9f));
            AnchorRect(patBg, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(-28f, 16f));
            var patFill = CreateFilledImage(patBg.transform, "PatienceFill", new Color(0.22f, 0.80f, 0.42f));

            // Feedback Toast (bottom-center)
            var fbBox = CreatePanel(hud.transform, "FeedbackToast", new Color(0.08f, 0.11f, 0.16f, 0.88f));
            AnchorRect(fbBox, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(640f, 44f));
            var fbText = CreateText(fbBox.transform, "FeedbackText", "", font, 20, TextAnchor.MiddleCenter, new Color(1f, 0.95f, 0.78f));
            Stretch(fbText.gameObject);

            hudCtrl.Configure(moneyText, clockText, phaseText, hygText, hygFill, truckText,
                promptBox, promptText, holdFill, orderCard, orderTitle, orderSub, patFill, fbBox, fbText);

            // --- Main Menu Panel ---
            var mainMenu = CreatePanel(canvasGo.transform, "MainMenu_Panel", new Color(0.05f, 0.08f, 0.14f, 0.94f));
            Stretch(mainMenu);
            var mmCtrl = mainMenu.AddComponent<MainMenuUI>();

            var mmTitle = CreateText(mainMenu.transform, "Title", "FOOD TRUCK HUSTLE\nKorean Fried Chicken", font, 52, TextAnchor.MiddleCenter, new Color(1f, 0.72f, 0.28f));
            AnchorRect(mmTitle.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 180f), new Vector2(820f, 140f));

            var playBtn = CreateButton(mainMenu.transform, "PlayButton", "MULAI BERMAIN", font, new Color(0.90f, 0.36f, 0.10f), new Vector2(0f, 30f));
            var settingsBtn = CreateButton(mainMenu.transform, "SettingsButton", "PENGATURAN", font, new Color(0.20f, 0.32f, 0.48f), new Vector2(0f, -45f));
            var quitBtn = CreateButton(mainMenu.transform, "QuitButton", "KELUAR", font, new Color(0.32f, 0.22f, 0.24f), new Vector2(0f, -120f));

            var settingsSub = CreatePanel(mainMenu.transform, "SettingsSubPanel", new Color(0.10f, 0.14f, 0.22f, 0.96f));
            AnchorRect(settingsSub, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -220f), new Vector2(360f, 90f));
            var volLabel = CreateText(settingsSub.transform, "VolumeLabel", "Master Volume", font, 18, TextAnchor.MiddleCenter, Color.white);
            AnchorRect(volLabel.gameObject, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(300f, 26f));
            var mmVolSlider = CreateSlider(settingsSub.transform, "VolumeSlider", new Vector2(0f, -18f));
            mmCtrl.Configure(playBtn, settingsBtn, quitBtn, settingsSub, mmVolSlider);

            // --- Pause Menu Panel ---
            var pausePanel = CreatePanel(canvasGo.transform, "PauseMenu_Panel", new Color(0.04f, 0.06f, 0.10f, 0.85f));
            Stretch(pausePanel);
            var pauseCtrl = pausePanel.AddComponent<PauseMenuUI>();
            var pTitle = CreateText(pausePanel.transform, "PauseTitle", "GAME DIJEDA", font, 44, TextAnchor.MiddleCenter, Color.white);
            AnchorRect(pTitle.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 160f), new Vector2(520f, 70f));
            var resumeBtn = CreateButton(pausePanel.transform, "ResumeButton", "LANJUTKAN", font, new Color(0.18f, 0.65f, 0.34f), new Vector2(0f, 50f));
            var restartBtn = CreateButton(pausePanel.transform, "RestartButton", "ULANG HARI INI", font, new Color(0.20f, 0.36f, 0.55f), new Vector2(0f, -25f));
            var pMainBtn = CreateButton(pausePanel.transform, "MainMenuButton", "MAIN MENU", font, new Color(0.42f, 0.22f, 0.24f), new Vector2(0f, -100f));
            var pVolSlider = CreateSlider(pausePanel.transform, "PauseVolumeSlider", new Vector2(0f, -175f));
            pauseCtrl.Configure(resumeBtn, restartBtn, pMainBtn, pVolSlider);

            // --- Daily Recap Panel ---
            var recapPanel = CreatePanel(canvasGo.transform, "DailyRecap_Panel", new Color(0.05f, 0.08f, 0.14f, 0.94f));
            Stretch(recapPanel);
            var recapCtrl = recapPanel.AddComponent<DailyRecapUI>();
            var rCard = CreatePanel(recapPanel.transform, "RecapCard", new Color(0.10f, 0.15f, 0.24f, 0.98f));
            AnchorRect(rCard, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(680f, 520f));
            var rTitle = CreateText(rCard.transform, "RecapTitle", "REKAP HARI KE-1", font, 36, TextAnchor.MiddleCenter, new Color(1f, 0.78f, 0.32f));
            AnchorRect(rTitle.gameObject, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(600f, 50f));
            var rSummary = CreateText(rCard.transform, "RecapSummary", "...", font, 22, TextAnchor.UpperLeft, Color.white);
            AnchorRect(rSummary.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 15f), new Vector2(580f, 270f));
            var nextDayBtn = CreateButton(rCard.transform, "NextDayButton", "HARI BERIKUTNYA", font, new Color(0.90f, 0.36f, 0.10f), new Vector2(-135f, -190f), new Vector2(240f, 56f));
            var rMenuBtn = CreateButton(rCard.transform, "RecapMainMenuButton", "MAIN MENU", font, new Color(0.25f, 0.32f, 0.42f), new Vector2(135f, -190f), new Vector2(240f, 56f));
            recapCtrl.Configure(rTitle, rSummary, nextDayBtn, rMenuBtn);

            uiManager.Configure(mainMenu, hud, pausePanel, recapPanel, recapCtrl);

            var prefab = SavePrefab(canvasGo, PrefabDir + "PF_MainCanvasUI.prefab");
            Object.DestroyImmediate(canvasGo);
            return prefab;
        }

        // ---------------------------------------------------------------- scene

        static void BuildTestScene(GameObject customerPrefab, GameObject servingWindowPrefab, GameObject managersPrefab, GameObject canvasPrefab)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Lights
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.2f;
            sun.color = new Color(1f, 0.95f, 0.85f);
            sun.transform.rotation = Quaternion.Euler(50f, 150f, 0f);

            // Environment reference: Kitchen + Shutter
            SpawnFbxUnpacked("ENV_Kitchen");
            var shutter = SpawnFbxUnpacked("ENV_Shutter_Animated");
            var shutterAnim = Add<OpenCloseAnimator>(shutter);
            Set(shutterAnim, "openClip", FbxTake("ENV_Shutter_Animated", "Shutter_Open"));
            SetBool(shutterAnim, "startsOpen", false);

            var openings = new GameObject("KitchenOpenings").AddComponent<KitchenOpenings>();
            Set(openings, "shutter", shutterAnim);

            var dayCycle = new GameObject("DayNightCycle").AddComponent<DayNightCycle>();
            Set(dayCycle, "sun", sun);
            SetBool(dayCycle, "runOnStart", false);
            var dso = new SerializedObject(dayCycle);
            dso.FindProperty("dayLengthSeconds").floatValue = 180f;
            dso.ApplyModifiedPropertiesWithoutUndo();

            // Street Ground + NavMeshSurface
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Street_Ground";
            ground.transform.position = new Vector3(0f, -0.05f, -3.5f);
            ground.transform.localScale = new Vector3(3f, 1f, 2f);
            var navSurface = ground.AddComponent<NavMeshSurface>();
            navSurface.collectObjects = CollectObjects.All;
            navSurface.BuildNavMesh();

            // QueueManager & waypoints (serving window is at z = -1.25)
            var queueRoot = new GameObject("NPC_QueueSystem");
            var qm = queueRoot.AddComponent<QueueManager>();
            var spawnPt = MakePoint(queueRoot.transform, "SpawnPoint", new Vector3(-7.5f, 0f, -2.5f));
            var exitPt = MakePoint(queueRoot.transform, "ExitPoint", new Vector3(7.5f, 0f, -2.5f));
            var lookTarget = MakePoint(queueRoot.transform, "WindowLookTarget", new Vector3(0f, 1f, -1.25f));
            var slots = new[]
            {
                MakePoint(queueRoot.transform, "QueueSlot_0_Window", new Vector3(0f, 0f, -1.85f)),
                MakePoint(queueRoot.transform, "QueueSlot_1", new Vector3(-1.35f, 0f, -2.15f)),
                MakePoint(queueRoot.transform, "QueueSlot_2", new Vector3(-2.70f, 0f, -2.35f)),
                MakePoint(queueRoot.transform, "QueueSlot_3", new Vector3(-4.05f, 0f, -2.50f)),
            };
            qm.Configure(spawnPt, exitPt, lookTarget, slots);

            var spawner = queueRoot.AddComponent<CustomerSpawner>();
            spawner.Configure(customerPrefab.GetComponent<CustomerAI>(), qm);

            // Instantiate Person 3 Prefabs
            var windowInst = (GameObject)PrefabUtility.InstantiatePrefab(servingWindowPrefab);
            windowInst.transform.position = new Vector3(0f, 0f, -1.25f);

            var managersInst = (GameObject)PrefabUtility.InstantiatePrefab(managersPrefab);
            var gm = managersInst.GetComponent<GameManager>();
            Set(gm, "kitchenOpenings", openings);
            Set(gm, "dayNightCycle", dayCycle);

            PrefabUtility.InstantiatePrefab(canvasPrefab);

            // EventSystem for UI clicks
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();

            // Camera overlooking serving window & customer queue
            var cam = new GameObject("Main Camera").AddComponent<Camera>();
            cam.tag = "MainCamera";
            cam.gameObject.AddComponent<AudioListener>();
            cam.fieldOfView = 55f;
            cam.transform.position = new Vector3(3.2f, 2.8f, -6.2f);
            cam.transform.LookAt(new Vector3(-0.5f, 1.0f, -1.8f));

            // Sandbox test controls
            var sandbox = new GameObject("NPCTestSandboxController").AddComponent<NPCTestSandboxController>();
            Set(sandbox, "spawner", spawner);
            Set(sandbox, "queueManager", qm);
            Set(sandbox, "wrongMenuFallback", LoadItem("Item_Box_Wings"));

            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        // ---------------------------------------------------------------- helpers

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

        static GameObject SpawnFbxUnpacked(string fbx)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(ModelDir + fbx + ".fbx");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.name = fbx;
            return go;
        }

        static GameObject SavePrefab(GameObject go, string path) =>
            PrefabUtility.SaveAsPrefabAsset(go, path);

        static GameObject Child(GameObject root, string name) =>
            root.GetComponentsInChildren<Transform>(true).First(t => t.name == name).gameObject;

        static Transform MakePoint(Transform parent, string name, Vector3 pos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            return go.transform;
        }

        static T Add<T>(GameObject go) where T : Component => go.GetComponent<T>() ?? go.AddComponent<T>();

        static void Set(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop != null) prop.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetBool(Object target, string field, bool value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop != null) prop.boolValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetArray(SerializedObject so, string field, params Object[] items)
        {
            var prop = so.FindProperty(field);
            prop.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++)
                prop.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        }

        static AnimationClip Clip(string name) =>
            AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipDir + name + ".anim");

        static AnimationClip FbxTake(string fbx, string clipName) =>
            AssetDatabase.LoadAllAssetsAtPath(ModelDir + fbx + ".fbx")
                .OfType<AnimationClip>().FirstOrDefault(c => c.name == clipName);

        static ItemData LoadItem(string name) =>
            AssetDatabase.LoadAssetAtPath<ItemData>(DataItemDir + name + ".asset");

        // ---------------------------------------------------------------- UI builders

        static GameObject CreatePanel(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            var rounded = UIGraphicGenerator.Load("UI_CardRounded.png");
            if (rounded != null && color.a > 0.01f)
            {
                img.sprite = rounded;
                img.type = Image.Type.Sliced;
            }
            img.color = color;
            return go;
        }

        static GameObject CreateIcon(Transform parent, string name, string spriteFile, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = UIGraphicGenerator.Load(spriteFile);
            img.preserveAspect = true;
            AnchorRect(go, anchor, anchor, new Vector2(0.5f, 0.5f), pos, size);
            return go;
        }

        static Image CreateFilledImage(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            Stretch(go);
            var img = go.GetComponent<Image>();
            img.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            img.color = color;
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillOrigin = 0;
            img.fillAmount = 1f;
            return img;
        }

        static Text CreateText(Transform parent, string name, string content, Font font, int size, TextAnchor align, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var txt = go.GetComponent<Text>();
            txt.text = content;
            txt.font = font;
            txt.fontSize = size;
            txt.alignment = align;
            txt.color = color;
            return txt;
        }

        static Button CreateButton(Transform parent, string name, string label, Font font, Color bg, Vector2 pos, Vector2? size = null)
        {
            var go = CreatePanel(parent, name, bg);
            AnchorRect(go, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size ?? new Vector2(300f, 56f));
            var shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.45f);
            shadow.effectDistance = new Vector2(0f, -4f);
            var btn = go.AddComponent<Button>();
            var txt = CreateText(go.transform, "Label", label, font, 22, TextAnchor.MiddleCenter, Color.white);
            txt.fontStyle = FontStyle.Bold;
            Stretch(txt.gameObject);
            return btn;
        }

        static Slider CreateSlider(Transform parent, string name, Vector2 pos)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Slider));
            go.transform.SetParent(parent, false);
            AnchorRect(go, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(280f, 24f));

            var bg = CreatePanel(go.transform, "Background", new Color(0.22f, 0.26f, 0.34f, 1f));
            Stretch(bg);

            var fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(go.transform, false);
            Stretch(fillArea);
            var fill = CreatePanel(fillArea.transform, "Fill", new Color(0.95f, 0.55f, 0.15f, 1f));
            Stretch(fill);

            var slider = go.GetComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 0.8f;
            slider.fillRect = fill.GetComponent<RectTransform>();
            return slider;
        }

        static void Stretch(GameObject go)
        {
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        static void AnchorRect(GameObject go, Vector2 min, Vector2 max, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }
    }
}
