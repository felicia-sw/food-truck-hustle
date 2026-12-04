using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace FoodTruckHustle.EditorTools
{
    /// <summary>
    /// Menu: Food Truck Hustle > Build Player Test Scene &amp; Prefabs.
    /// Creates all Person 1 deliverable prefabs in Assets/FoodTruckHustle/Prefabs/:
    /// - PF_PlayerFPS
    /// - PF_SupplyBox_S, PF_SupplyBox_M, PF_SupplyBox_L
    /// - PF_TrashBin
    /// - PF_UpgradeSystem
    /// - PF_SupplierUI
    /// Then builds Scenes/Test_Player.unity from Test_Cooking.unity with floor/wall colliders,
    /// station interaction colliders, ChefHandsAnimator wiring, and PlayerTestSandboxHUD.
    /// Safe to re-run at any time.
    /// </summary>
    public static class PlayerTestSceneBuilder
    {
        const string Root = "Assets/FoodTruckHustle/";
        const string ModelDir = Root + "Models/";
        const string ClipDir = Root + "Animations/";
        const string MatDir = Root + "Materials/";
        const string PrefabDir = Root + "Prefabs/";
        const string SourceScene = Root + "Scenes/Test_Cooking.unity";
        const string TargetScene = Root + "Scenes/Test_Player.unity";
        const string InputActionsPath = "Assets/InputSystem_Actions.inputactions";
        const string WholeChickenItemPath = Root + "Data/Items/Item_WholeChicken.asset";
        const string WholeChickenPrefabPath = Root + "Prefabs/Food/Food_WholeChicken.prefab";

        [MenuItem("Food Truck Hustle/Build Player Test Scene & Prefabs")]
        public static void BuildAll()
        {
            if (!EditorUtility.DisplayDialog("Timpa scene?",
                    "Menu ini membuat ulang Test_Player dari nol. Semua editan tangan di scene itu (badan truk, dekorasi, hitbox) akan HILANG.",
                    "Timpa", "Batal"))
                return;

            Directory.CreateDirectory(PrefabDir);

            // 1. Build standalone deliverable prefabs first in a temporary clean scene so no scene refs leak.
            var scratch = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var boxS = BuildSupplyBoxPrefab("PF_SupplyBox_S", "S", Vector3.zero, 2);
            var boxM = BuildSupplyBoxPrefab("PF_SupplyBox_M", "M", new Vector3(-0.8f, 0f, 0f), 4);
            var boxL = BuildSupplyBoxPrefab("PF_SupplyBox_L", "L", new Vector3(-1.8f, 0f, 0f), 6);
            var trashBin = BuildTrashBinPrefab();
            var playerPrefab = BuildPlayerFPSPrefab();
            var upgradePrefab = BuildUpgradeSystemPrefab();
            var supplierPrefab = BuildSupplierUIPrefab(boxS, boxM, boxL);
            AssetDatabase.SaveAssets();

            // 2. Build Test_Player.unity from Person 2's Test_Cooking.unity so every real station is testable in FPS.
            if (!File.Exists(SourceScene))
            {
                Debug.LogError($"[PlayerTestSceneBuilder] Missing source scene: {SourceScene}");
                return;
            }

            FileUtil.ReplaceFile(SourceScene, TargetScene);
            AssetDatabase.ImportAsset(TargetScene);
            var scene = EditorSceneManager.OpenScene(TargetScene, OpenSceneMode.Single);

            // Remove Person 2's static overview cameras & dummy keyboard panel.
            DestroyByName("Main Camera");
            DestroyByName("Hands_Camera");
            DestroyByName("CookingTestPanel");

            // Replace raw scene TrashBin & SupplyBox_S/M/L with Person 1 deliverable prefabs in clear, reachable spots.
            DestroyByName("TrashBin");
            DestroyByName("SupplyBox_S");
            DestroyByName("SupplyBox_M");
            DestroyByName("SupplyBox_L");

            // Place TrashBin in the open back-right alcove beside Stove & Serving Window so it's completely uncovered and easy to click.
            var trashInst = (GameObject)PrefabUtility.InstantiatePrefab(trashBin);
            trashInst.name = "PF_TrashBin";
            trashInst.transform.SetPositionAndRotation(new Vector3(0.68f, 0f, -0.96f), Quaternion.Euler(0f, -35f, 0f));
            trashInst.transform.localScale = Vector3.one * 0.80f;

            // Place starter SupplyBox_S cleanly ON TOP of the Fridge surface (using actual Fridge mesh max.y so zero sinking!).
            var fridgeBody = GameObject.Find("EQP-05_Fridge_Body") ?? GameObject.Find("Fridge");
            var fridgeBounds = MeasureMeshBounds(fridgeBody);
            var starterBox = (GameObject)PrefabUtility.InstantiatePrefab(boxS);
            starterBox.name = "PF_SupplyBox_S";
            starterBox.transform.SetPositionAndRotation(
                new Vector3(fridgeBounds.center.x, fridgeBounds.max.y + 0.005f, fridgeBounds.center.z),
                Quaternion.Euler(0f, 90f, 0f));

            // Spawn Person 1 prefabs into the kitchen aisle facing the fridge, supply box, and sink.
            var playerInstance = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            playerInstance.name = "PF_PlayerFPS";
            playerInstance.transform.SetPositionAndRotation(new Vector3(0f, 0.05f, -0.20f), Quaternion.Euler(0f, -35f, 0f));

            var upgradeInstance = (GameObject)PrefabUtility.InstantiatePrefab(upgradePrefab);
            upgradeInstance.name = "PF_UpgradeSystem";

            var deliveryPoint = new GameObject("SupplyDeliveryPoint");
            deliveryPoint.transform.position = new Vector3(0.20f, 0.02f, 0.35f);

            var supplierInstance = (GameObject)PrefabUtility.InstantiatePrefab(supplierPrefab);
            supplierInstance.name = "PF_SupplierUI";
            var supplierCtrl = supplierInstance.GetComponent<SupplierUIController>();
            Set(supplierCtrl, "playerController", playerInstance.GetComponent<PlayerFPSController>());
            Set(supplierCtrl, "upgradeSystem", upgradeInstance.GetComponent<UpgradeSystemController>());
            Set(supplierCtrl, "deliveryPoint", deliveryPoint.transform);

            // Wire Person 2 stations' ChefHandsAnimator to PF_PlayerFPS's hands & fit interaction colliders to visible equipment meshes.
            var playerHandsAnim = playerInstance.GetComponentInChildren<ChefHandsAnimator>(true);
            WireStationsForFPS(playerHandsAnim);

            // Balance lighting so interior white walls have clear shading and contrast instead of blowing out to pure white.
            TuneSandboxLighting();

            // Add solid floor & truck wall colliders on Ignore Raycast layer so raycasts never get blocked.
            BuildTruckColliders();

            // EventSystem using Unity 6 InputSystemUIInputModule so Phone UI buttons work immediately.
            EnsureEventSystem();

            // Lightweight sandbox HUD (only in Test_Player.unity, never inside deliverable prefabs).
            new GameObject("PlayerTestSandboxHUD").AddComponent<PlayerTestSandboxHUD>();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, TargetScene);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[PlayerTestSceneBuilder] Built all 7 Person 1 prefabs and saved {TargetScene}");
        }

        // ---------------------------------------------------------------- Prefab Builders

        static GameObject BuildPlayerFPSPrefab()
        {
            var root = new GameObject("PF_PlayerFPS");

            var cc = root.AddComponent<CharacterController>();
            cc.height = 1.66f;
            cc.radius = 0.17f;
            cc.center = new Vector3(0f, 0.83f, 0f);
            cc.stepOffset = 0.25f;
            cc.skinWidth = 0.02f;

            var pivot = new GameObject("CameraPivot");
            pivot.transform.SetParent(root.transform, false);
            pivot.transform.localPosition = new Vector3(0f, 1.38f, 0f);
            pivot.transform.localRotation = Quaternion.Euler(16f, 0f, 0f);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(pivot.transform, false);
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 65f;
            cam.nearClipPlane = 0.03f;
            camGo.AddComponent<AudioListener>();

            var holdAnchor = new GameObject("HoldAnchor");
            holdAnchor.transform.SetParent(camGo.transform, false);
            holdAnchor.transform.localPosition = new Vector3(0.24f, -0.22f, 0.50f);

            // First-person chef hands tucked cleanly at the bottom edge of the screen so 85%+ of view stays clear.
            var hands = SpawnUnpacked("CHR_FP_Hands_Tools_Animated");
            hands.transform.SetParent(camGo.transform, false);
            hands.transform.localScale = Vector3.one * 0.65f;
            hands.transform.localRotation = Quaternion.Euler(10f, 0f, 0f);
            hands.transform.localPosition = new Vector3(0f, -1.16f, -0.18f);

            var fbxCam = hands.transform.Find("FP_Camera");
            if (fbxCam != null) Object.DestroyImmediate(fbxCam.gameObject);

            var skinMat = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "M_FP_Skin.mat");
            var sleeveMat = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "M_FP_ChefSleeve.mat");
            foreach (var r in hands.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (skinMat != null && r.name.StartsWith("FP_Skin")) r.sharedMaterial = skinMat;
                if (sleeveMat != null && r.name.StartsWith("FP_Sleeve")) r.sharedMaterial = sleeveMat;
            }

            var cha = hands.AddComponent<ChefHandsAnimator>();
            Set(cha, "player", EnsureClipPlayer(Child(hands, "FP_Hands_Rig")));
            Set(cha, "idle", Clip("FP_Hands_Rig__Hands_Idle"));
            Set(cha, "pickup", Clip("FP_Hands_Rig__Hands_Pickup"));
            Set(cha, "place", Clip("FP_Hands_Rig__Hands_Place"));
            Set(cha, "knifeChop", Clip("FP_Hands_Rig__Hands_Knife_Chop"));
            Set(cha, "tongsGrab", Clip("FP_Hands_Rig__Hands_Tongs_Grab"));
            Set(cha, "basketLiftShake", Clip("FP_Hands_Rig__Hands_Basket_Lift_Shake"));
            Set(cha, "knife", Child(hands, "PRP-08_Chef_Knife"));
            Set(cha, "tongs", Child(hands, "PRP-07_Tongs"));

            var inputAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);

            var fps = root.AddComponent<PlayerFPSController>();
            Set(fps, "inputActions", inputAsset);
            Set(fps, "cameraPivot", pivot.transform);

            var hand = root.AddComponent<PlayerHand>();
            Set(hand, "holdAnchor", holdAnchor.transform);
            Set(hand, "handsAnimator", cha);

            var interactor = root.AddComponent<PlayerInteractor>();
            Set(interactor, "playerCamera", cam);
            Set(interactor, "inputActions", inputAsset);
            Set(interactor, "playerHand", hand);
            Set(interactor, "fpsController", fps);

            return SaveAndDestroyPrefab(root, PrefabDir + "PF_PlayerFPS.prefab");
        }

        static GameObject BuildSupplyBoxPrefab(string prefabName, string size, Vector3 fbxOffset, int count)
        {
            var props = SpawnUnpacked("PRP_Props_Animated");
            var root = new GameObject(prefabName);
            var inner = new GameObject("Visual");
            inner.transform.SetParent(root.transform, false);
            inner.transform.localPosition = -fbxOffset;

            string prefix = $"PRP-02_Box_{size}";
            foreach (var child in props.transform.Cast<Transform>().Where(t => t.name.StartsWith(prefix)).ToList())
                child.SetParent(inner.transform, false);
            Object.DestroyImmediate(props);

            // Normalize Visual so bottom-center of the box sits cleanly at local (0, 0, 0).
            var flapBounds = MeasureMeshBounds(root);
            float boxW = Mathf.Max(0.28f, flapBounds.size.x * 0.96f);
            float boxD = Mathf.Max(0.24f, flapBounds.size.z * 0.96f);
            float boxH = size == "S" ? 0.20f : size == "M" ? 0.28f : 0.36f;

            // Shift flaps so the closed lid sits flush on top of the hollow cardboard box walls at y = boxH.
            inner.transform.position -= new Vector3(flapBounds.center.x, flapBounds.max.y - boxH, flapBounds.center.z);

            // PRP_Props_Animated only includes flaps/tape/label; build a clean 5-sided hollow kraft cardboard body underneath so the box is complete!
            BuildHollowCardboardBody(root.transform, boxW, boxH, boxD);

            var rig = Child(root, $"PRP-02_Box_{size}_Rig");
            var oc = AddOpenClose(rig, Clip($"PRP-02_Box_{size}_Rig__Box_{size}_Unpack"), null, false);

            var clutter = root.AddComponent<ClutterItem>();
            Set(clutter, "box", oc);

            var itemInst = root.AddComponent<ItemInstance>();
            var chickenItem = AssetDatabase.LoadAssetAtPath<ItemData>(WholeChickenItemPath);
            var chickenGo = AssetDatabase.LoadAssetAtPath<GameObject>(WholeChickenPrefabPath);
            itemInst.data = chickenItem;
            itemInst.foodState = FoodState.Raw;
            itemInst.isPackaged = false;

            var interactable = root.AddComponent<SupplyBoxInteractable>();
            Set(interactable, "boxLabel", $"Kardus Stok ({size})");
            Set(interactable, "boxAnimator", oc);
            Set(interactable, "clutterItem", clutter);
            Set(interactable, "contentsItem", chickenItem);
            if (chickenGo != null) Set(interactable, "foodPrefab", chickenGo.GetComponent<FoodItem>());
            SetInt(interactable, "initialCount", count);

            AddFittedBoxCollider(root, 0.25f);
            return SaveAndDestroyPrefab(root, PrefabDir + prefabName + ".prefab");
        }

        static GameObject BuildTrashBinPrefab()
        {
            var props = SpawnUnpacked("PRP_Props_Animated");
            var root = new GameObject("PF_TrashBin");
            var inner = new GameObject("Visual");
            inner.transform.SetParent(root.transform, false);
            inner.transform.localPosition = new Vector3(-0.9f, 0f, 0f);

            foreach (var child in props.transform.Cast<Transform>().Where(t => t.name.StartsWith("PRP-13_")).ToList())
                child.SetParent(inner.transform, false);
            Object.DestroyImmediate(props);

            var binBounds = MeasureMeshBounds(root);
            inner.transform.position -= new Vector3(binBounds.center.x, binBounds.min.y, binBounds.center.z);

            var rig = Child(root, "PRP-13_TrashBin_Rig");
            var oc = AddOpenClose(rig,
                Clip("PRP-13_TrashBin_Rig__TrashBin_Open"),
                Clip("PRP-13_TrashBin_Rig__TrashBin_Close"),
                false);

            var bin = root.AddComponent<TrashBinInteractable>();
            Set(bin, "lidAnimator", oc);

            AddFittedBoxCollider(root, 0.35f);
            return SaveAndDestroyPrefab(root, PrefabDir + "PF_TrashBin.prefab");
        }

        static GameObject BuildUpgradeSystemPrefab()
        {
            var root = new GameObject("PF_UpgradeSystem");
            root.AddComponent<PlayerEconomyBridge>();
            root.AddComponent<UpgradeSystemController>();
            return SaveAndDestroyPrefab(root, PrefabDir + "PF_UpgradeSystem.prefab");
        }

        static GameObject BuildSupplierUIPrefab(GameObject boxS, GameObject boxM, GameObject boxL)
        {
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var root = new GameObject("PF_SupplierUI");
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;

            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            root.AddComponent<GraphicRaycaster>();

            var ctrl = root.AddComponent<SupplierUIController>();
            Set(ctrl, "inputActions", AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath));
            Set(ctrl, "supplyBoxSmallPrefab", boxS);
            Set(ctrl, "supplyBoxMediumPrefab", boxM);
            Set(ctrl, "supplyBoxLargePrefab", boxL);

            // Phone container panel (centered dark slate tablet/phone)
            var phone = CreatePanel(root.transform, "PhonePanel", new Vector2(680f, 700f), new Color(0.11f, 0.13f, 0.17f, 0.96f));

            // Header bar
            var header = CreateChildRect(phone.transform, "Header", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -86f), new Vector2(0f, 0f));
            header.gameObject.AddComponent<Image>().color = new Color(0.17f, 0.21f, 0.28f, 1f);

            var title = CreateText(header, "Title", "PONSEL FOOD TRUCK", font, 26, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
            SetAnchored(title.rectTransform, new Vector2(0f, 0f), new Vector2(0.55f, 1f), new Vector2(24f, 0f), new Vector2(0f, 0f));

            var moneyText = CreateText(header, "MoneyText", "Saldo: $200", font, 24, FontStyle.Bold, new Color(0.42f, 0.95f, 0.55f), TextAnchor.MiddleRight);
            SetAnchored(moneyText.rectTransform, new Vector2(0.50f, 0f), new Vector2(0.84f, 1f), new Vector2(0f, 0f), new Vector2(-10f, 0f));

            var (closeBtn, _) = CreateButton(header, "CloseButton", "X", font, 22, new Color(0.75f, 0.24f, 0.24f, 1f));
            SetAnchored((RectTransform)closeBtn.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-68f, -24f), new Vector2(-18f, 24f));

            // Tab row
            var tabBar = CreateChildRect(phone.transform, "TabBar", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(20f, -150f), new Vector2(-20f, -98f));
            var (supplierTabBtn, _) = CreateButton(tabBar, "SupplierTabBtn", "SUPPLIER (PESAN STOK)", font, 19, new Color(0.24f, 0.45f, 0.78f, 1f));
            SetAnchored((RectTransform)supplierTabBtn.transform, new Vector2(0f, 0f), new Vector2(0.49f, 1f), Vector2.zero, Vector2.zero);

            var (upgradesTabBtn, _) = CreateButton(tabBar, "UpgradesTabBtn", "UPGRADE & KEBERSIHAN", font, 19, new Color(0.24f, 0.55f, 0.44f, 1f));
            SetAnchored((RectTransform)upgradesTabBtn.transform, new Vector2(0.51f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);

            // Content area
            var supplierContent = CreateChildRect(phone.transform, "SupplierTabContent", new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(24f, 74f), new Vector2(-24f, -166f));
            var (buySBtn, _) = CreateButton(supplierContent, "BuySmallBoxBtn", "Pesan Kardus Kecil  —  2x Ayam Utuh  —  $22", font, 21, new Color(0.20f, 0.26f, 0.35f, 1f));
            SetAnchored((RectTransform)buySBtn.transform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -92f), new Vector2(0f, -12f));

            var (buyMBtn, _) = CreateButton(supplierContent, "BuyMediumBoxBtn", "Pesan Kardus Sedang  —  4x Ayam Utuh  —  $40", font, 21, new Color(0.20f, 0.26f, 0.35f, 1f));
            SetAnchored((RectTransform)buyMBtn.transform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -190f), new Vector2(0f, -110f));

            var (buyLBtn, _) = CreateButton(supplierContent, "BuyLargeBoxBtn", "Pesan Kardus Besar  —  6x Ayam Utuh  —  $56", font, 21, new Color(0.20f, 0.26f, 0.35f, 1f));
            SetAnchored((RectTransform)buyLBtn.transform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -288f), new Vector2(0f, -208f));

            var tipText = CreateText(supplierContent, "SupplierTip",
                "Kardus dikirim ke Titik Pengiriman di dalam truk.\nTahan [E] pada kardus untuk membongkar, simpan ayam di Kulkas,\ndan buang kardus kosong ke Tempat Sampah agar kebersihan tetap terjaga!",
                font, 16, FontStyle.Normal, new Color(0.75f, 0.80f, 0.86f), TextAnchor.MiddleCenter);
            SetAnchored(tipText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 20f), new Vector2(0f, 120f));

            // Upgrades tab content
            var upgradesContent = CreateChildRect(phone.transform, "UpgradesTabContent", new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(24f, 74f), new Vector2(-24f, -166f));
            var (cleanBtn, cleanLbl) = CreateButton(upgradesContent, "CleanExteriorBtn", "Bersihkan Eksterior Truk (+15 Kebersihan & Tip)  —  $60", font, 19, new Color(0.18f, 0.42f, 0.36f, 1f));
            SetAnchored((RectTransform)cleanBtn.transform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -90f), new Vector2(0f, -12f));

            var (bootsBtn, bootsLbl) = CreateButton(upgradesContent, "SpeedBootsBtn", "Sepatu Koki Anti-Selip (+25% Kecepatan)  —  $45", font, 19, new Color(0.20f, 0.26f, 0.35f, 1f));
            SetAnchored((RectTransform)bootsBtn.transform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -184f), new Vector2(0f, -106f));

            var (reachBtn, reachLbl) = CreateButton(upgradesContent, "ExtendedReachBtn", "Penjepit Jangkauan Panjang (3.5m)  —  $50", font, 19, new Color(0.20f, 0.26f, 0.35f, 1f));
            SetAnchored((RectTransform)reachBtn.transform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -278f), new Vector2(0f, -200f));

            var (sanBtn, sanLbl) = CreateButton(upgradesContent, "DeepSanitizerBtn", "Sanitizer Pembersih Menyeluruh (+25 Kebersihan)  —  $35", font, 19, new Color(0.20f, 0.26f, 0.35f, 1f));
            SetAnchored((RectTransform)sanBtn.transform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -372f), new Vector2(0f, -294f));

            // Status footer
            var footer = CreateChildRect(phone.transform, "Footer", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(0f, 58f));
            footer.gameObject.AddComponent<Image>().color = new Color(0.08f, 0.09f, 0.12f, 1f);
            var statusText = CreateText(footer, "StatusText", "Tekan Tab atau P kapan saja untuk menutup ponsel.", font, 17, FontStyle.Italic, new Color(0.95f, 0.85f, 0.45f), TextAnchor.MiddleCenter);
            SetAnchored(statusText.rectTransform, Vector2.zero, Vector2.one, new Vector2(16f, 0f), new Vector2(-16f, 0f));

            // Wire SupplierUIController references
            Set(ctrl, "phonePanel", phone);
            Set(ctrl, "moneyText", moneyText);
            Set(ctrl, "statusText", statusText);
            Set(ctrl, "supplierTabContent", supplierContent.gameObject);
            Set(ctrl, "upgradesTabContent", upgradesContent.gameObject);
            Set(ctrl, "supplierTabButton", supplierTabBtn);
            Set(ctrl, "upgradesTabButton", upgradesTabBtn);
            Set(ctrl, "closeButton", closeBtn);
            Set(ctrl, "buySmallBoxButton", buySBtn);
            Set(ctrl, "buyMediumBoxButton", buyMBtn);
            Set(ctrl, "buyLargeBoxButton", buyLBtn);
            Set(ctrl, "cleanExteriorButton", cleanBtn);
            Set(ctrl, "cleanExteriorLabel", cleanLbl);
            Set(ctrl, "speedBootsButton", bootsBtn);
            Set(ctrl, "speedBootsLabel", bootsLbl);
            Set(ctrl, "extendedReachButton", reachBtn);
            Set(ctrl, "extendedReachLabel", reachLbl);
            Set(ctrl, "deepSanitizerButton", sanBtn);
            Set(ctrl, "deepSanitizerLabel", sanLbl);

            return SaveAndDestroyPrefab(root, PrefabDir + "PF_SupplierUI.prefab");
        }

        // ---------------------------------------------------------------- Scene Wiring

        static void WireStationsForFPS(ChefHandsAnimator playerHands)
        {
            EnsureRightFryerStation(playerHands);

            foreach (var mb in Object.FindObjectsByType<MonoBehaviour>())
            {
                if (mb == null) continue;

                // Connect Person 2 station animations to PF_PlayerFPS's ChefHandsAnimator.
                if (playerHands != null && (mb is CuttingStation || mb is FryerStation || mb is StoveStation || mb is AssemblyStation || mb is SinkStation))
                {
                    var so = new SerializedObject(mb);
                    var handsProp = so.FindProperty("hands");
                    if (handsProp != null)
                    {
                        handsProp.objectReferenceValue = playerHands;
                        so.ApplyModifiedPropertiesWithoutUndo();
                    }
                }

                // Fit interaction BoxColliders directly onto the visible equipment bounds for each station!
                // (Person 2 puts FridgeStorage, SinkStation, FryerStation, AssemblyStation on empty child GameObjects
                //  whose parent holds the shifted FBX meshes, so we measure the visible mesh object.)
                if (mb is FridgeStorage)
                    FitColliderToTargetRenderers(mb.gameObject, GameObject.Find("EQP-05_Fridge_Body") ?? GameObject.Find("Fridge") ?? mb.gameObject, 0.45f);
                else if (mb is SinkStation)
                    FitColliderToTargetRenderers(mb.gameObject, GameObject.Find("Sink") ?? mb.gameObject, 0.45f);
                else if (mb is FryerStation)
                {
                    var so = new SerializedObject(mb);
                    var basketComp = so.FindProperty("basket")?.objectReferenceValue as Component;
                    bool isRight = (basketComp != null && basketComp.gameObject.name.Contains("Right")) || mb.gameObject.name.Contains("Right");
                    if (isRight)
                    {
                        // EQP-01_Basket_Right sits at its un-animated Edit Mode rest pose until ClipPlayer starts in Play Mode;
                        // place its trigger collider directly over the Play Mode right-basket bounds so it never overlaps StoveStation.
                        var rightWorldBounds = new Bounds(new Vector3(0.965f, 1.185f, 0.10f), new Vector3(0.81f, 0.27f, 0.28f));
                        FitColliderToWorldBounds(mb.gameObject, rightWorldBounds, 0.24f);
                    }
                    else
                    {
                        GameObject target = basketComp != null ? basketComp.gameObject : (GameObject.Find("EQP-01_Basket_Left") ?? GameObject.Find("Fryer") ?? mb.gameObject);
                        FitColliderToTargetRenderers(mb.gameObject, target, 0.24f);
                    }
                }
                else if (mb is AssemblyStation)
                    FitColliderToTargetRenderers(mb.gameObject, GameObject.Find("KFC-08_Box_Base") ?? GameObject.Find("Takeout") ?? mb.gameObject, 0.30f);
                else if (mb is CuttingStation || mb is StoveStation)
                    FitColliderToTargetRenderers(mb.gameObject, mb.gameObject, 0.26f);
                else if (mb is ItemHolder && mb.GetComponentInChildren<Collider>(true) == null)
                    AddFittedBoxCollider(mb.gameObject, 0.30f);
            }
        }

        static void EnsureRightFryerStation(ChefHandsAnimator playerHands)
        {
            if (GameObject.Find("FryerStation_Right") != null) return;
            var leftGo = GameObject.Find("FryerStation_Left");
            var rightBasketGo = GameObject.Find("EQP-01_Basket_Right");
            if (leftGo == null || rightBasketGo == null) return;

            var leftStation = leftGo.GetComponent<FryerStation>();
            var rightBasketAnim = rightBasketGo.GetComponent<FryerBasketAnimator>();
            if (leftStation == null || rightBasketAnim == null) return;

            Transform rightSlot = rightBasketGo.transform.Find("FoodSlot");
            if (rightSlot == null)
            {
                var slotGo = new GameObject("FoodSlot");
                slotGo.transform.SetParent(rightBasketGo.transform, false);
                var leftBasketGo = GameObject.Find("EQP-01_Basket_Left");
                var leftSlot = leftBasketGo != null ? leftBasketGo.transform.Find("FoodSlot") : null;
                if (leftSlot != null)
                {
                    slotGo.transform.localPosition = leftSlot.localPosition;
                    slotGo.transform.localRotation = leftSlot.localRotation;
                }
                rightSlot = slotGo.transform;
            }

            var rightGo = new GameObject("FryerStation_Right");
            rightGo.transform.SetParent(leftGo.transform.parent, false);
            rightGo.transform.localPosition = leftGo.transform.localPosition;
            rightGo.transform.localRotation = leftGo.transform.localRotation;
            rightGo.transform.localScale = leftGo.transform.localScale;

            var rightStation = rightGo.AddComponent<FryerStation>();
            var leftSo = new SerializedObject(leftStation);
            var rightSo = new SerializedObject(rightStation);

            foreach (var propName in new[] { "capacity", "columns", "spacing", "burntPenalty", "burntSmoke" })
            {
                var src = leftSo.FindProperty(propName);
                var dst = rightSo.FindProperty(propName);
                if (src == null || dst == null) continue;
                switch (src.propertyType)
                {
                    case SerializedPropertyType.Integer: dst.intValue = src.intValue; break;
                    case SerializedPropertyType.Float: dst.floatValue = src.floatValue; break;
                    case SerializedPropertyType.ObjectReference: dst.objectReferenceValue = src.objectReferenceValue; break;
                }
            }

            var anchorProp = rightSo.FindProperty("anchor");
            if (anchorProp != null) anchorProp.objectReferenceValue = rightSlot;
            var basketProp = rightSo.FindProperty("basket");
            if (basketProp != null) basketProp.objectReferenceValue = rightBasketAnim;
            var handsProp = rightSo.FindProperty("hands");
            if (handsProp != null && playerHands != null) handsProp.objectReferenceValue = playerHands;
            rightSo.ApplyModifiedPropertiesWithoutUndo();
        }

        static void FitColliderToTargetRenderers(GameObject colliderOwner, GameObject visualTarget, float minSize)
        {
            // Only measure solid MeshRenderer / SkinnedMeshRenderer — NEVER ParticleSystemRenderer (whose bounds can span meters)!
            var renderers = visualTarget.GetComponentsInChildren<Renderer>(true)
                .Where(r => r is MeshRenderer || r is SkinnedMeshRenderer)
                .ToArray();

            if (renderers.Length == 0)
            {
                var col = colliderOwner.GetComponent<BoxCollider>();
                if (col == null) col = colliderOwner.AddComponent<BoxCollider>();
                col.isTrigger = true;
                col.center = Vector3.zero;
                col.size = Vector3.one * minSize;
                return;
            }

            Bounds worldBounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                worldBounds.Encapsulate(renderers[i].bounds);

            FitColliderToWorldBounds(colliderOwner, worldBounds, minSize);
        }

        static void FitColliderToWorldBounds(GameObject colliderOwner, Bounds worldBounds, float minSize)
        {
            var col = colliderOwner.GetComponent<BoxCollider>();
            if (col == null) col = colliderOwner.AddComponent<BoxCollider>();
            col.isTrigger = true; // trigger so raycasts hit it cleanly without physically pushing CharacterController

            // Transform all 8 world-space corners into colliderOwner's local space so rotated parents (e.g. Fryer) fit accurately!
            Vector3 min = worldBounds.min;
            Vector3 max = worldBounds.max;
            Bounds localBounds = new Bounds(colliderOwner.transform.InverseTransformPoint(worldBounds.center), Vector3.zero);
            for (int ix = 0; ix < 2; ix++)
            for (int iy = 0; iy < 2; iy++)
            for (int iz = 0; iz < 2; iz++)
            {
                Vector3 corner = new Vector3(ix == 0 ? min.x : max.x, iy == 0 ? min.y : max.y, iz == 0 ? min.z : max.z);
                localBounds.Encapsulate(colliderOwner.transform.InverseTransformPoint(corner));
            }

            Vector3 lossy = colliderOwner.transform.lossyScale;
            float sx = Mathf.Approximately(lossy.x, 0f) ? 1f : Mathf.Abs(lossy.x);
            float sy = Mathf.Approximately(lossy.y, 0f) ? 1f : Mathf.Abs(lossy.y);
            float sz = Mathf.Approximately(lossy.z, 0f) ? 1f : Mathf.Abs(lossy.z);

            col.center = localBounds.center;
            col.size = new Vector3(
                Mathf.Max(minSize / sx, localBounds.size.x),
                Mathf.Max(minSize / sy, localBounds.size.y),
                Mathf.Max(minSize / sz, localBounds.size.z));
        }

        static void TuneSandboxLighting()
        {
            var sunGo = GameObject.Find("Sun");
            if (sunGo != null && sunGo.TryGetComponent<Light>(out var sun))
            {
                sun.intensity = 0.55f;
                sun.color = new Color(1f, 0.94f, 0.86f);
            }

            var cabinGo = GameObject.Find("Cabin_Light");
            if (cabinGo != null && cabinGo.TryGetComponent<Light>(out var cabin))
            {
                cabin.intensity = 0.45f;
                cabin.range = 4.5f;
                cabin.color = new Color(1f, 0.92f, 0.80f);
            }

            // Center Saucepan cleanly on top of the left burner ring and soften Burner_Glow so it doesn't blow out adjacent walls.
            var panGo = GameObject.Find("KFC-07_Saucepan");
            var burnerGo = GameObject.Find("EQP-03_Burner_Ring_Left");
            if (panGo != null && burnerGo != null)
            {
                var ringB = MeasureMeshBounds(burnerGo);
                var panB = MeasureMeshBounds(panGo);
                Vector3 delta = new Vector3(ringB.center.x - panB.center.x, ringB.max.y - panB.min.y, ringB.center.z - panB.center.z);
                panGo.transform.position += delta;
            }

            var glowGo = GameObject.Find("Burner_Glow");
            if (glowGo != null && glowGo.TryGetComponent<Light>(out var glow))
            {
                glow.intensity = 0.45f;
                glow.range = 0.45f;
            }

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.34f, 0.36f, 0.40f);
            RenderSettings.ambientEquatorColor = new Color(0.24f, 0.24f, 0.26f);
            RenderSettings.ambientGroundColor = new Color(0.14f, 0.13f, 0.12f);
        }

        static void BuildTruckColliders()
        {
            const int ignoreRaycastLayer = 2; // Unity built-in Ignore Raycast layer
            var root = new GameObject("TruckColliders");
            root.layer = ignoreRaycastLayer;

            // Solid interior floor at y = 0
            CreateBox(root.transform, "FloorCollider", new Vector3(0f, -0.05f, 0f), new Vector3(5.0f, 0.1f, 5.0f), ignoreRaycastLayer);

            // Outer perimeter walls keeping CharacterController inside the truck
            CreateBox(root.transform, "Wall_Back_ServingWindow", new Vector3(0f, 1.1f, -1.35f), new Vector3(4.0f, 2.4f, 0.12f), ignoreRaycastLayer);
            CreateBox(root.transform, "Wall_Front_Sink", new Vector3(0f, 1.1f, 1.30f), new Vector3(4.0f, 2.4f, 0.12f), ignoreRaycastLayer);
            CreateBox(root.transform, "Wall_Left_PrepFridge", new Vector3(-1.55f, 1.1f, 0f), new Vector3(0.12f, 2.4f, 3.2f), ignoreRaycastLayer);
            CreateBox(root.transform, "Wall_Right_FryerStove", new Vector3(1.55f, 1.1f, 0f), new Vector3(0.12f, 2.4f, 3.2f), ignoreRaycastLayer);

            // Exact mesh-fitted movement blockers for each machine (on Ignore Raycast layer so raycasts pass straight through!).
            // Use EQP-01_Fryer_Body for Fryer so the un-animated Edit Mode Basket_Right doesn't extend an invisible wall in front of Stove!
            var machineTargets = new (string label, string meshObjName)[]
            {
                ("Fryer", "EQP-01_Fryer_Body"),
                ("Stove", "Stove"),
                ("Fridge", "Fridge"),
                ("PrepTable", "PrepTable"),
                ("Sink", "Sink")
            };
            foreach (var (label, meshObjName) in machineTargets)
            {
                var target = GameObject.Find(meshObjName) ?? GameObject.Find(label);
                if (target == null) continue;
                var b = MeasureMeshBounds(target);
                if (b.size.sqrMagnitude < 0.001f) continue;
                CreateBox(root.transform, $"Blocker_{label}", b.center, b.size, ignoreRaycastLayer);
            }
        }

        static Bounds MeasureMeshBounds(GameObject go)
        {
            if (go == null) return new Bounds(Vector3.zero, Vector3.zero);
            var renderers = go.GetComponentsInChildren<Renderer>(true)
                .Where(r => r is MeshRenderer || r is SkinnedMeshRenderer)
                .ToArray();
            if (renderers.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            return b;
        }

        static void BuildHollowCardboardBody(Transform parent, float w, float h, float d)
        {
            const string cardboardMatPath = MatDir + "M_SupplyBox_Cardboard.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(cardboardMatPath);
            if (mat == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(shader);
                mat.SetColor("_BaseColor", new Color(0.68f, 0.52f, 0.35f));
                mat.SetFloat("_Smoothness", 0.12f);
                AssetDatabase.CreateAsset(mat, cardboardMatPath);
            }

            var body = new GameObject("BoxBody");
            body.transform.SetParent(parent, false);
            float t = 0.014f;

            void Wall(string name, Vector3 pos, Vector3 scale)
            {
                var p = GameObject.CreatePrimitive(PrimitiveType.Cube);
                p.name = name;
                p.transform.SetParent(body.transform, false);
                p.transform.localPosition = pos;
                p.transform.localScale = scale;
                Object.DestroyImmediate(p.GetComponent<Collider>());
                p.GetComponent<Renderer>().sharedMaterial = mat;
            }

            Wall("Bottom", new Vector3(0f, t * 0.5f, 0f), new Vector3(w, t, d));
            Wall("Wall_Front", new Vector3(0f, h * 0.5f, d * 0.5f - t * 0.5f), new Vector3(w, h, t));
            Wall("Wall_Back", new Vector3(0f, h * 0.5f, -d * 0.5f + t * 0.5f), new Vector3(w, h, t));
            Wall("Wall_Left", new Vector3(-w * 0.5f + t * 0.5f, h * 0.5f, 0f), new Vector3(t, h, d));
            Wall("Wall_Right", new Vector3(w * 0.5f - t * 0.5f, h * 0.5f, 0f), new Vector3(t, h, d));
        }

        static void EnsureEventSystem()
        {
            var existing = Object.FindAnyObjectByType<EventSystem>();
            GameObject go = existing != null ? existing.gameObject : new GameObject("EventSystem");
            if (existing == null) go.AddComponent<EventSystem>();

            var standalone = go.GetComponent<StandaloneInputModule>();
            if (standalone != null) Object.DestroyImmediate(standalone);

            if (go.GetComponent<InputSystemUIInputModule>() == null)
                go.AddComponent<InputSystemUIInputModule>();
        }

        // ---------------------------------------------------------------- Helpers

        static void CreateBox(Transform parent, string name, Vector3 pos, Vector3 size, int layer = 0)
        {
            var go = new GameObject(name);
            go.layer = layer;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var col = go.AddComponent<BoxCollider>();
            col.size = size;
        }

        static void DestroyByName(string name)
        {
            var go = GameObject.Find(name);
            if (go != null) Object.DestroyImmediate(go);
        }

        static void ReplaceWithPrefab(string existingName, GameObject prefab, Vector3 fallbackPos, Quaternion fallbackRot)
        {
            var existing = GameObject.Find(existingName);
            Vector3 pos = fallbackPos;
            Quaternion rot = fallbackRot;
            if (existing != null)
            {
                var r = existing.GetComponentInChildren<Renderer>();
                if (r != null)
                {
                    var b = r.bounds;
                    pos = new Vector3(b.center.x, b.min.y, b.center.z);
                }
                else
                {
                    pos = existing.transform.position;
                }
                rot = existing.transform.rotation;
                Object.DestroyImmediate(existing);
            }

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            inst.name = prefab.name;
            inst.transform.SetPositionAndRotation(pos, rot);
        }

        static GameObject SaveAndDestroyPrefab(GameObject root, string path)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        static void AddFittedBoxCollider(GameObject go, float minSize)
        {
            var renderers = go.GetComponentsInChildren<Renderer>(true);
            var col = go.GetComponent<BoxCollider>();
            if (col == null) col = go.AddComponent<BoxCollider>();

            if (renderers.Length == 0)
            {
                col.center = new Vector3(0f, minSize * 0.5f, 0f);
                col.size = Vector3.one * minSize;
                return;
            }

            Bounds worldBounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                worldBounds.Encapsulate(renderers[i].bounds);

            col.center = go.transform.InverseTransformPoint(worldBounds.center);
            Vector3 localSize = new Vector3(
                Mathf.Max(minSize, worldBounds.size.x),
                Mathf.Max(minSize, worldBounds.size.y),
                Mathf.Max(minSize, worldBounds.size.z));
            col.size = localSize;
        }

        static GameObject SpawnUnpacked(string fbxName)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(ModelDir + fbxName + ".fbx");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, UnityEditor.InteractionMode.AutomatedAction);
            go.name = fbxName;
            return go;
        }

        static GameObject Child(GameObject root, string childName)
        {
            var t = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == childName);
            if (t == null) throw new System.InvalidOperationException($"'{childName}' not found under '{root.name}'");
            return t.gameObject;
        }

        static ClipPlayer EnsureClipPlayer(GameObject go)
        {
            var cp = go.GetComponent<ClipPlayer>();
            return cp != null ? cp : go.AddComponent<ClipPlayer>();
        }

        static OpenCloseAnimator AddOpenClose(GameObject go, AnimationClip open, AnimationClip close, bool startsOpen)
        {
            EnsureClipPlayer(go);
            var oc = go.GetComponent<OpenCloseAnimator>();
            if (oc == null) oc = go.AddComponent<OpenCloseAnimator>();
            Set(oc, "openClip", open);
            Set(oc, "closeClip", close);
            var so = new SerializedObject(oc);
            so.FindProperty("startsOpen").boolValue = startsOpen;
            so.ApplyModifiedPropertiesWithoutUndo();
            return oc;
        }

        static AnimationClip Clip(string clipName) =>
            AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipDir + clipName + ".anim");

        static void Set(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop != null)
            {
                prop.objectReferenceValue = value;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        static void Set(Object target, string field, string value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop != null)
            {
                prop.stringValue = value;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        static void SetInt(Object target, string field, int value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop != null)
            {
                prop.intValue = value;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        static GameObject CreatePanel(Transform parent, string name, Vector2 size, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = Vector2.zero;
            go.AddComponent<Image>().color = color;
            return go;
        }

        static RectTransform CreateChildRect(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            SetAnchored(rt, anchorMin, anchorMax, offsetMin, offsetMax);
            return rt;
        }

        static void SetAnchored(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
        }

        static Text CreateText(Transform parent, string name, string content, Font font, int size, FontStyle style, Color color, TextAnchor align)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.text = content;
            t.font = font;
            t.fontSize = size;
            t.fontStyle = style;
            t.color = color;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        static (Button, Text) CreateButton(Transform parent, string name, string label, Font font, int fontSize, Color bgColor)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            var img = go.AddComponent<Image>();
            img.color = bgColor;
            var btn = go.AddComponent<Button>();
            var colors = btn.colors;
            colors.highlightedColor = bgColor * 1.18f;
            colors.pressedColor = bgColor * 0.85f;
            colors.disabledColor = new Color(0.28f, 0.30f, 0.33f, 0.7f);
            btn.colors = colors;

            var txt = CreateText(go.transform, "Label", label, font, fontSize, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            SetAnchored(txt.rectTransform, Vector2.zero, Vector2.one, new Vector2(14f, 4f), new Vector2(-14f, -4f));
            return (btn, txt);
        }
    }
}
