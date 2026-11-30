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
            Color ink = new Color(0.23f, 0.14f, 0.08f, 1f);
            Color paper = new Color(1f, 0.96f, 0.90f, 1f);
            Color wood = new Color(0.35f, 0.21f, 0.12f, 1f);
            Color gochujang = new Color(0.85f, 0.22f, 0.12f, 1f);
            Color crispy = new Color(0.96f, 0.62f, 0.04f, 1f);
            Color scallion = new Color(0.18f, 0.55f, 0.28f, 1f);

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

            // --- HUD Panel (90% Safe Zone + Detached Corner Badges) ---
            var hud = new GameObject("HUD_Panel", typeof(RectTransform));
            hud.transform.SetParent(canvasGo.transform, false);
            Stretch(hud);
            var hudCtrl = hud.AddComponent<HUDController>();

            var safeZone = new GameObject("SafeZone", typeof(RectTransform));
            safeZone.transform.SetParent(hud.transform, false);
            var szRt = safeZone.GetComponent<RectTransform>();
            szRt.anchorMin = new Vector2(0.03f, 0.03f);
            szRt.anchorMax = new Vector2(0.97f, 0.97f);
            szRt.offsetMin = Vector2.zero;
            szRt.offsetMax = Vector2.zero;

            // Top-Left: Detached Cash Tag + Wooden Clock/Phase Sign
            var cashCard = CreatePanel(safeZone.transform, "CashTag", Color.white);
            AnchorRect(cashCard, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(210f, 68f));
            CreateIcon(cashCard.transform, "CoinIcon", "UI_Icon_Coin.png", new Vector2(0f, 0.5f), new Vector2(36f, 2f), new Vector2(40f, 40f));
            var moneyText = CreateText(cashCard.transform, "MoneyText", "$200", font, 30, TextAnchor.MiddleLeft, scallion);
            moneyText.fontStyle = FontStyle.Bold;
            AnchorRect(moneyText.gameObject, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, 0.5f), new Vector2(68f, 2f), new Vector2(-76f, 0f));

            var clockSign = CreateSpritePanel(safeZone.transform, "ClockSign", "UI_WoodBadge.png", Color.white);
            AnchorRect(clockSign, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(224f, 0f), new Vector2(280f, 68f));
            CreateIcon(clockSign.transform, "ClockIcon", "UI_Icon_Clock.png", new Vector2(0f, 0.5f), new Vector2(34f, 2f), new Vector2(34f, 34f));
            var clockText = CreateText(clockSign.transform, "ClockText", "HARI 1 • 11:00", font, 20, TextAnchor.MiddleLeft, paper);
            clockText.fontStyle = FontStyle.Bold;
            AnchorRect(clockText.gameObject, new Vector2(0f, 0.5f), new Vector2(1f, 1f), new Vector2(0f, 0.5f), new Vector2(62f, -2f), new Vector2(-70f, 0f));
            var phaseText = CreateText(clockSign.transform, "PhaseText", "BUKA", font, 15, TextAnchor.MiddleLeft, new Color(0.99f, 0.83f, 0.30f));
            phaseText.fontStyle = FontStyle.Bold;
            AnchorRect(phaseText.gameObject, new Vector2(0f, 0f), new Vector2(1f, 0.5f), new Vector2(0f, 0.5f), new Vector2(62f, 4f), new Vector2(-70f, 0f));

            // Top-Right: Detached Hygiene Meter + Truck Cleanliness Tag
            var hygCard = CreatePanel(safeZone.transform, "HygieneCard", Color.white);
            AnchorRect(hygCard, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(0f, 0f), new Vector2(290f, 64f));
            CreateIcon(hygCard.transform, "HygieneIcon", "UI_Icon_Hygiene.png", new Vector2(0f, 0.5f), new Vector2(32f, 2f), new Vector2(34f, 34f));
            var hygBg = CreatePanel(hygCard.transform, "HygieneBarBG", new Color(0.85f, 0.76f, 0.65f, 1f));
            AnchorRect(hygBg, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(22f, 2f), new Vector2(-78f, 30f));
            var hygFill = CreateFilledImage(hygBg.transform, "HygieneFill", scallion);
            var hygText = CreateText(hygBg.transform, "HygieneText", "✓ 100%", font, 16, TextAnchor.MiddleCenter, Color.white);
            hygText.fontStyle = FontStyle.Bold;
            Stretch(hygText.gameObject);

            var truckSign = CreateSpritePanel(safeZone.transform, "TruckSign", "UI_WoodBadge.png", Color.white);
            AnchorRect(truckSign, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(0f, -72f), new Vector2(210f, 38f));
            CreateIcon(truckSign.transform, "TruckIcon", "UI_Icon_Truck.png", new Vector2(0f, 0.5f), new Vector2(24f, 1f), new Vector2(24f, 24f));
            var truckText = CreateText(truckSign.transform, "TruckStatusText", "TRUK: ! KUSAM", font, 15, TextAnchor.MiddleLeft, new Color(0.99f, 0.83f, 0.30f));
            truckText.fontStyle = FontStyle.Bold;
            AnchorRect(truckText.gameObject, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, 0.5f), new Vector2(44f, 1f), new Vector2(-50f, 0f));

            // Hanging Kitchen Order Ticket (Top-Right below Truck Tag)
            var orderCard = CreatePanel(safeZone.transform, "ActiveOrderTicket", Color.white);
            AnchorRect(orderCard, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(0f, -124f), new Vector2(320f, 128f));
            CreateIcon(orderCard.transform, "ChickenIcon", "UI_Icon_ChickenBox.png", new Vector2(0f, 0.5f), new Vector2(44f, 10f), new Vector2(54f, 54f));
            var orderTitle = CreateText(orderCard.transform, "OrderTitle", "Box Combo", font, 22, TextAnchor.MiddleLeft, ink);
            orderTitle.fontStyle = FontStyle.Bold;
            AnchorRect(orderTitle.gameObject, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(82f, -18f), new Vector2(-96f, 32f));
            var orderSub = CreateText(orderCard.transform, "OrderSub", "ORD-001 • $25 • 60d", font, 16, TextAnchor.MiddleLeft, wood);
            AnchorRect(orderSub.gameObject, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(82f, -50f), new Vector2(-96f, 26f));
            var patBg = CreatePanel(orderCard.transform, "PatienceBG", new Color(0.85f, 0.76f, 0.65f, 1f));
            AnchorRect(patBg, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(-32f, 20f));
            var patFill = CreateFilledImage(patBg.transform, "PatienceFill", scallion);

            // Center Crosshair Ring + High-Contrast Kraft Prompt
            CreateIcon(safeZone.transform, "Crosshair", "UI_CrosshairRing.png", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(28f, 28f));
            var promptBox = CreatePanel(safeZone.transform, "PromptBox", Color.white);
            AnchorRect(promptBox, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -64f), new Vector2(460f, 52f));
            var promptText = CreateText(promptBox.transform, "PromptText", "", font, 20, TextAnchor.MiddleCenter, ink);
            promptText.fontStyle = FontStyle.Bold;
            Stretch(promptText.gameObject);
            var holdBg = CreatePanel(promptBox.transform, "HoldBar", new Color(0.85f, 0.76f, 0.65f, 1f));
            AnchorRect(holdBg, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 4f), new Vector2(-16f, 8f));
            var holdFill = CreateFilledImage(holdBg.transform, "HoldFill", gochujang);

            // Bottom-Center Feedback & Visual Sound Cue Toast
            var fbBox = CreateSpritePanel(safeZone.transform, "FeedbackToast", "UI_WoodBadge.png", Color.white);
            AnchorRect(fbBox, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(640f, 48f));
            var fbText = CreateText(fbBox.transform, "FeedbackText", "", font, 19, TextAnchor.MiddleCenter, paper);
            fbText.fontStyle = FontStyle.Bold;
            Stretch(fbText.gameObject);

            hudCtrl.Configure(szRt, moneyText, clockText, phaseText, hygText, hygFill, truckText,
                promptBox, promptText, holdFill, orderCard, orderTitle, orderSub, patFill, fbBox, fbText);

            // --- Main Menu Panel (Diegetic POS Cashier Monitor) ---
            var mainMenu = new GameObject("MainMenu_Panel", typeof(RectTransform), typeof(Image));
            mainMenu.transform.SetParent(canvasGo.transform, false);
            Stretch(mainMenu);
            mainMenu.GetComponent<Image>().color = new Color(0.12f, 0.08f, 0.05f, 0.78f);
            var mmCtrl = mainMenu.AddComponent<MainMenuUI>();

            var mmBezel = CreatePOSMonitorFrame(mainMenu.transform, "POS_MainMenuMonitor", "KFC-POS 3000  •  TERMINAL KASIR", font, new Vector2(780f, 620f));
            var mmCard = CreatePanel(mmBezel.transform, "POS_Screen", Color.white);
            AnchorRect(mmCard, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), new Vector2(-44f, -86f));
            var mmAwning = CreateSpritePanel(mmCard.transform, "Awning", "UI_AwningStripe.png", Color.white);
            AnchorRect(mmAwning, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -4f), new Vector2(-8f, 38f));

            var mmTitle = CreateText(mmCard.transform, "Title", "FOOD TRUCK HUSTLE!\nKorean Fried Chicken POS", font, 34, TextAnchor.MiddleCenter, ink);
            mmTitle.fontStyle = FontStyle.Bold;
            AnchorRect(mmTitle.gameObject, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -54f), new Vector2(580f, 100f));

            var playBtn = CreateButton(mmCard.transform, "PlayButton", "BUKA SHIFT & JUALAN", font, gochujang, new Vector2(0f, 35f), new Vector2(360f, 58f));
            var settingsBtn = CreateButton(mmCard.transform, "SettingsButton", "PENGATURAN & AKSESIBILITAS", font, crispy, new Vector2(0f, -38f), new Vector2(360f, 52f), ink);
            var quitBtn = CreateButton(mmCard.transform, "QuitButton", "MATIKAN POS (KELUAR)", font, wood, new Vector2(0f, -108f), new Vector2(360f, 50f));

            var settingsSub = CreatePanel(mmCard.transform, "SettingsSubPanel", new Color(0.95f, 0.90f, 0.80f, 1f));
            AnchorRect(settingsSub, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 18f), new Vector2(520f, 88f));
            var volLabel = CreateText(settingsSub.transform, "VolumeLabel", "Master Volume", font, 16, TextAnchor.MiddleLeft, ink);
            volLabel.fontStyle = FontStyle.Bold;
            AnchorRect(volLabel.gameObject, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(20f, 18f), new Vector2(160f, 26f));
            var mmVolSlider = CreateSlider(settingsSub.transform, "VolumeSlider", new Vector2(85f, 18f));
            var cbToggle = CreateToggle(settingsSub.transform, "ColorblindToggle", "Mode Buta Warna (Biru/Oranye)", font, ink, new Vector2(0f, -18f));
            mmCtrl.Configure(playBtn, settingsBtn, quitBtn, settingsSub, mmVolSlider, null, cbToggle);

            // --- Pause Menu Panel (POS Cashier Standby Screen + Confirm Dialog) ---
            var pausePanel = new GameObject("PauseMenu_Panel", typeof(RectTransform), typeof(Image));
            pausePanel.transform.SetParent(canvasGo.transform, false);
            Stretch(pausePanel);
            pausePanel.GetComponent<Image>().color = new Color(0.12f, 0.08f, 0.05f, 0.78f);
            var pauseCtrl = pausePanel.AddComponent<PauseMenuUI>();

            var pBezel = CreatePOSMonitorFrame(pausePanel.transform, "POS_PauseMonitor", "KFC-POS 3000  •  KASIR DIJEDA", font, new Vector2(640f, 540f));
            var pCard = CreatePanel(pBezel.transform, "POS_PauseScreen", Color.white);
            AnchorRect(pCard, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), new Vector2(-44f, -86f));
            var pAwning = CreateSpritePanel(pCard.transform, "Awning", "UI_AwningStripe.png", Color.white);
            AnchorRect(pAwning, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -4f), new Vector2(-8f, 34f));

            var pTitle = CreateText(pCard.transform, "PauseTitle", "TUTUP KASIR SEBENTAR", font, 28, TextAnchor.MiddleCenter, ink);
            pTitle.fontStyle = FontStyle.Bold;
            AnchorRect(pTitle.gameObject, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -50f), new Vector2(460f, 44f));
            var resumeBtn = CreateButton(pCard.transform, "ResumeButton", "LANJUT MASAK", font, scallion, new Vector2(0f, 65f), new Vector2(320f, 54f));
            var restartBtn = CreateButton(pCard.transform, "RestartButton", "ULANG SHIFT HARI INI", font, crispy, new Vector2(0f, -4f), new Vector2(320f, 52f), ink);
            var pMainBtn = CreateButton(pCard.transform, "MainMenuButton", "KELUAR KE MAIN MENU", font, gochujang, new Vector2(0f, -72f), new Vector2(320f, 52f));
            var pVolSlider = CreateSlider(pCard.transform, "PauseVolumeSlider", new Vector2(0f, -138f));
            var pCbToggle = CreateToggle(pCard.transform, "PauseColorblindToggle", "Mode Buta Warna", font, ink, new Vector2(0f, -176f));

            var confirmBox = CreatePanel(pausePanel.transform, "ConfirmQuitDialog", Color.white);
            AnchorRect(confirmBox, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(440f, 210f));
            var cText = CreateText(confirmBox.transform, "ConfirmText", "Tutup shift dan kembali ke Main Menu?\nProgres hari ini belum disimpan.", font, 19, TextAnchor.MiddleCenter, ink);
            cText.fontStyle = FontStyle.Bold;
            AnchorRect(cText.gameObject, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(380f, 74f));
            var cYes = CreateButton(confirmBox.transform, "ConfirmYes", "YA, KELUAR", font, gochujang, new Vector2(-98f, -52f), new Vector2(170f, 48f));
            var cNo = CreateButton(confirmBox.transform, "ConfirmNo", "BATAL", font, scallion, new Vector2(98f, -52f), new Vector2(170f, 48f));
            pauseCtrl.Configure(resumeBtn, restartBtn, pMainBtn, pVolSlider, pCbToggle, confirmBox, cYes, cNo);

            // --- Daily Recap Panel (POS End-of-Day Settlement + Receipt) ---
            var recapPanel = new GameObject("DailyRecap_Panel", typeof(RectTransform), typeof(Image));
            recapPanel.transform.SetParent(canvasGo.transform, false);
            Stretch(recapPanel);
            recapPanel.GetComponent<Image>().color = new Color(0.12f, 0.08f, 0.05f, 0.80f);
            var recapCtrl = recapPanel.AddComponent<DailyRecapUI>();

            var rBezel = CreatePOSMonitorFrame(recapPanel.transform, "POS_RecapMonitor", "KFC-POS 3000  •  TUTUP KASIR & REKAP", font, new Vector2(740f, 610f));
            var rCard = CreatePanel(rBezel.transform, "RecapReceipt", Color.white);
            AnchorRect(rCard, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), new Vector2(-44f, -86f));
            var rTitle = CreateText(rCard.transform, "RecapTitle", "REKAP HARI KE-1", font, 32, TextAnchor.MiddleLeft, ink);
            rTitle.fontStyle = FontStyle.Bold;
            AnchorRect(rTitle.gameObject, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(32f, -22f), new Vector2(-180f, 46f));

            var stamp = CreateIcon(rCard.transform, "GradeStamp", "UI_BadgeCircle.png", new Vector2(1f, 1f), new Vector2(-78f, -68f), new Vector2(100f, 100f));
            stamp.transform.localRotation = Quaternion.Euler(0f, 0f, -12f);
            var stampText = CreateText(stamp.transform, "GradeText", "GRADE\nA", font, 21, TextAnchor.MiddleCenter, gochujang);
            stampText.fontStyle = FontStyle.Bold;
            Stretch(stampText.gameObject);

            var rSummary = CreateText(rCard.transform, "RecapSummary", "...", font, 21, TextAnchor.UpperLeft, ink);
            AnchorRect(rSummary.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 12f), new Vector2(580f, 265f));
            var nextDayBtn = CreateButton(rCard.transform, "NextDayButton", "BUKA HARI BERIKUTNYA", font, gochujang, new Vector2(-140f, -185f), new Vector2(260f, 54f));
            var rMenuBtn = CreateButton(rCard.transform, "RecapMainMenuButton", "MAIN MENU", font, crispy, new Vector2(140f, -185f), new Vector2(240f, 54f), ink);
            recapCtrl.Configure(rTitle, rSummary, nextDayBtn, rMenuBtn, stampText);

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

            // Instantiate 3D Textured POS Counter next to Serving Window
            var posAsset = AssetDatabase.LoadAssetAtPath<GameObject>(ModelDir + "EQP-15_POS_Counter.obj");
            if (posAsset != null)
            {
                var posGo = (GameObject)PrefabUtility.InstantiatePrefab(posAsset);
                posGo.name = "EQP-15_POS_Counter";
                posGo.transform.position = new Vector3(0.75f, 0f, -0.95f);
                posGo.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                var posVis = posGo.AddComponent<POSCounterVisual>();
                Set(posVis, "screenOnTexture", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/FoodTruckHustle/Materials/POS/TEX_EQP15_POS_Screen_On.png"));
                Set(posVis, "screenOffTexture", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/FoodTruckHustle/Materials/POS/TEX_EQP15_POS_Screen_Off.png"));
            }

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

        static GameObject CreatePOSMonitorFrame(Transform parent, string name, string headerLabel, Font font, Vector2 size)
        {
            var bezel = CreateSpritePanel(parent, name, "UI_POSBezel.png", Color.white);
            AnchorRect(bezel, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);

            var topLabel = CreateText(bezel.transform, "BezelHeader", headerLabel, font, 14, TextAnchor.MiddleLeft, new Color(0.80f, 0.85f, 0.90f));
            topLabel.fontStyle = FontStyle.Bold;
            AnchorRect(topLabel.gameObject, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(24f, -8f), new Vector2(-120f, 26f));

            var led = CreatePanel(bezel.transform, "PowerLED", new Color(0.20f, 0.85f, 0.45f, 1f));
            AnchorRect(led, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-28f, 14f), new Vector2(14f, 14f));

            var footerHint = CreateText(bezel.transform, "BezelFooter", "[↑↓] Navigasi  •  [Enter] Pilih  •  [ESC] Kembali", font, 13, TextAnchor.MiddleCenter, new Color(0.68f, 0.74f, 0.82f));
            AnchorRect(footerHint.gameObject, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(-90f, 22f));
            return bezel;
        }

        static GameObject CreateSpritePanel(Transform parent, string name, string spriteFile, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            var sp = UIGraphicGenerator.Load(spriteFile);
            if (sp != null)
            {
                img.sprite = sp;
                img.type = sp.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            }
            img.color = color;
            return go;
        }

        static Button CreateButton(Transform parent, string name, string label, Font font, Color bg, Vector2 pos, Vector2? size = null, Color? textColor = null)
        {
            var go = CreateSpritePanel(parent, name, "UI_ButtonBevel.png", bg);
            AnchorRect(go, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size ?? new Vector2(300f, 54f));
            var shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.15f, 0.08f, 0.04f, 0.65f);
            shadow.effectDistance = new Vector2(0f, -4f);
            var btn = go.AddComponent<Button>();
            var txt = CreateText(go.transform, "Label", label, font, 20, TextAnchor.MiddleCenter, textColor ?? Color.white);
            txt.fontStyle = FontStyle.Bold;
            Stretch(txt.gameObject);
            return btn;
        }

        static Toggle CreateToggle(Transform parent, string name, string label, Font font, Color textColor, Vector2 pos)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Toggle));
            go.transform.SetParent(parent, false);
            AnchorRect(go, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(340f, 30f));

            var bg = CreatePanel(go.transform, "Box", Color.white);
            AnchorRect(bg, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0f), new Vector2(26f, 26f));
            var check = CreatePanel(bg.transform, "Checkmark", new Color(0.18f, 0.55f, 0.28f, 1f));
            AnchorRect(check, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(14f, 14f));

            var txt = CreateText(go.transform, "Label", label, font, 16, TextAnchor.MiddleLeft, textColor);
            txt.fontStyle = FontStyle.Bold;
            AnchorRect(txt.gameObject, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, 0.5f), new Vector2(36f, 0f), new Vector2(-36f, 0f));

            var toggle = go.GetComponent<Toggle>();
            toggle.targetGraphic = bg.GetComponent<Image>();
            toggle.graphic = check.GetComponent<Image>();
            toggle.isOn = false;
            return toggle;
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
