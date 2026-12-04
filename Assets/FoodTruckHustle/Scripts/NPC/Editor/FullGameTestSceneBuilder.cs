using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace FoodTruckHustle.EditorTools
{
    /// <summary>
    /// Menu: Food Truck Hustle > Build Full Game Demo Scene (Test_FullGame).
    /// Clones Test_Player.unity (Person 1 FPS + Person 2 Kitchen) into Test_FullGame.unity
    /// and wires Person 3's PF_GameManagers, PF_MainCanvasUI, PF_ServingWindow, Customer Queue,
    /// Street Ground, and baked NavMeshSurface for one-click full-game demo testing.
    /// Leaves Test_Player.unity and MainScene.unity untouched.
    /// </summary>
    public static class FullGameTestSceneBuilder
    {
        const string Root = "Assets/FoodTruckHustle/";
        const string SourceScene = Root + "Scenes/Test_Player.unity";
        const string TargetScene = Root + "Scenes/Test_FullGame.unity";
        const string PrefabDir = Root + "Prefabs/";

        [MenuItem("Food Truck Hustle/Build Full Game Demo Scene (Test_FullGame)")]
        public static void Build()
        {
            if (!EditorUtility.DisplayDialog("Timpa scene?",
                    "Menu ini membuat ulang Test_FullGame dari nol. Semua editan tangan di scene itu (badan truk, dekorasi, hitbox) akan HILANG.",
                    "Timpa", "Batal"))
                return;

            if (!File.Exists(SourceScene))
            {
                Debug.LogError($"[FullGameTestSceneBuilder] Missing source scene: {SourceScene}");
                return;
            }

            var customerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "PF_Customer.prefab");
            var windowPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "PF_ServingWindow.prefab");
            var managersPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "PF_GameManagers.prefab");
            var canvasPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "PF_MainCanvasUI.prefab");

            if (customerPrefab == null || windowPrefab == null || managersPrefab == null || canvasPrefab == null)
            {
                Debug.LogError("[FullGameTestSceneBuilder] Missing one or more Person 3 prefabs in Assets/FoodTruckHustle/Prefabs/. Run 'Build NPC & UI Test Scene + Prefabs (Person 3)' first.");
                return;
            }

            FileUtil.ReplaceFile(SourceScene, TargetScene);
            AssetDatabase.ImportAsset(TargetScene);
            var scene = EditorSceneManager.OpenScene(TargetScene, OpenSceneMode.Single);

            // 1. Remove Person 1's solo sandbox HUD so Person 3's PF_MainCanvasUI owns HUD & prompts.
            foreach (var hud in Object.FindObjectsByType<PlayerTestSandboxHUD>(FindObjectsInactive.Include))
                Object.DestroyImmediate(hud.gameObject);

            // 2. Remove any static demo customers from Test_Cooking so NavMesh customers spawn cleanly.
            foreach (var anim in Object.FindObjectsByType<CustomerAnimator>(FindObjectsInactive.Include))
            {
                if (anim.GetComponentInParent<CustomerAI>() == null)
                    Object.DestroyImmediate(anim.transform.root.gameObject);
            }

            // 3. Ensure Street Ground + NavMeshSurface for outside customer queue.
            var street = GameObject.Find("Street_Ground");
            if (street == null)
            {
                street = GameObject.CreatePrimitive(PrimitiveType.Plane);
                street.name = "Street_Ground";
                street.transform.position = new Vector3(0f, -0.05f, -3.5f);
                street.transform.localScale = new Vector3(3f, 1f, 2f);
            }

            var navSurface = street.GetComponent<NavMeshSurface>();
            if (navSurface == null) navSurface = street.AddComponent<NavMeshSurface>();
            navSurface.collectObjects = CollectObjects.All;
            navSurface.BuildNavMesh();

            // 3b. Add panoramic PNG exterior street backdrop + asphalt & sidewalk world textures.
            ExteriorBackdropBuilder.BuildInCurrentScene();

            // 4. QueueManager & CustomerSpawner outside the serving window (z = -1.25).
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

            // 5. Serving Window Interactable (reachable from inside the truck counter).
            var windowInst = (GameObject)PrefabUtility.InstantiatePrefab(windowPrefab);
            windowInst.name = "PF_ServingWindow";
            windowInst.transform.position = new Vector3(0f, 0f, -1.25f);
            var winCol = windowInst.GetComponent<BoxCollider>();
            if (winCol == null) winCol = windowInst.AddComponent<BoxCollider>();
            winCol.isTrigger = false;
            winCol.center = new Vector3(0f, 1.15f, 0.15f);
            winCol.size = new Vector3(1.6f, 1.2f, 0.55f);

            // 6. GameManagers wired to the scene's KitchenOpenings & DayNightCycle.
            var managersInst = (GameObject)PrefabUtility.InstantiatePrefab(managersPrefab);
            managersInst.name = "PF_GameManagers";
            var gm = managersInst.GetComponent<GameManager>();
            var openings = Object.FindAnyObjectByType<KitchenOpenings>();
            var dayCycle = Object.FindAnyObjectByType<DayNightCycle>();
            if (dayCycle != null)
            {
                var dso = new SerializedObject(dayCycle);
                var runProp = dso.FindProperty("runOnStart");
                if (runProp != null) runProp.boolValue = false;
                var lenProp = dso.FindProperty("dayLengthSeconds");
                if (lenProp != null) lenProp.floatValue = 210f;
                dso.ApplyModifiedPropertiesWithoutUndo();
            }

            if (gm != null)
            {
                var gso = new SerializedObject(gm);
                if (openings != null) gso.FindProperty("kitchenOpenings").objectReferenceValue = openings;
                if (dayCycle != null) gso.FindProperty("dayNightCycle").objectReferenceValue = dayCycle;
                gso.ApplyModifiedPropertiesWithoutUndo();
            }

            // 7. Main Canvas UI (keep PF_SupplierUI on a higher sort order so Phone/POS renders above HUD).
            var canvasInst = (GameObject)PrefabUtility.InstantiatePrefab(canvasPrefab);
            canvasInst.name = "PF_MainCanvasUI";

            var supplierUI = Object.FindAnyObjectByType<SupplierUIController>(FindObjectsInactive.Include);
            if (supplierUI != null)
            {
                var supCanvas = supplierUI.GetComponentInChildren<Canvas>(true);
                if (supCanvas != null) supCanvas.sortingOrder = 25;
            }

            // 8. Ensure exactly one EventSystem with InputSystemUIInputModule.
            var eventSystems = Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include);
            for (int i = 1; i < eventSystems.Length; i++)
                Object.DestroyImmediate(eventSystems[i].gameObject);
            if (eventSystems.Length == 0)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<InputSystemUIInputModule>();
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, TargetScene);
            AssetDatabase.Refresh();
            Debug.Log($"[FullGameTestSceneBuilder] Built full-game demo scene at {TargetScene}. Press Play to test!");
        }

        static Transform MakePoint(Transform parent, string name, Vector3 pos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            return go.transform;
        }
    }
}
