using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace FoodTruckHustle.EditorTools
{
    /// <summary>
    /// Builds Assets/FoodTruckHustle/Scenes/MapSelect.unity using the 3 Overworld Map FBX assets
    /// (MAP_TableBoard, MAP_Landmarks_Props, MAP_MiniFoodTruck) with Overcooked-style driving,
    /// floating World-Space city bubbles, exhaust dust particles, and tilted overhead follow camera.
    /// </summary>
    public static class OverworldMapSceneBuilder
    {
        const string MapModelDir = "Assets/FoodTruckHustle/Models/Map/";
        const string ScenePath = "Assets/FoodTruckHustle/Scenes/MapSelect.unity";

        [MenuItem("Food Truck Hustle/Build 3D Overworld Map Scene (Person 3)")]
        public static void Build()
        {
            UIGraphicGenerator.EnsureAllSprites();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Warm tabletop sunlight
            var sun = new GameObject("MapSun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.35f;
            sun.color = new Color(1f, 0.96f, 0.88f);
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(52f, 145f, 0f);

            // 1. Table Board + click-to-drive plane collider
            var board = InstantiateFbx("MAP_TableBoard");
            if (board != null)
            {
                var col = board.AddComponent<BoxCollider>();
                col.center = new Vector3(0f, 0.42f, 0f);
                col.size = new Vector3(17.4f, 0.1f, 8.4f);
            }

            // 2. Landmarks & Props (+ animated cloud)
            var landmarks = InstantiateFbx("MAP_Landmarks_Props");
            if (landmarks != null)
            {
                var cloud = landmarks.GetComponentsInChildren<Transform>(true)
                    .FirstOrDefault(t => t.name.Contains("Cloud"));
                if (cloud != null)
                    cloud.gameObject.AddComponent<OverworldCloudBobber>();
            }

            // 3. City Waypoint Nodes (order matches DistrictOption.DefaultDistricts: Yogya, Bandung, Jakarta, Surabaya)
            // Blender -> Unity conversion: x = -bx, y = bz, z = -by
            var nodesRoot = new GameObject("CityNodes");
            Transform[] cityNodes =
            {
                MakeNode(nodesRoot.transform, "Node_Yogyakarta", new Vector3(-1.200f, 0.458f,  1.120f)),
                MakeNode(nodesRoot.transform, "Node_Bandung",    new Vector3( 3.600f, 0.458f, -0.160f)),
                MakeNode(nodesRoot.transform, "Node_Jakarta",    new Vector3( 4.880f, 0.458f, -1.440f)),
                MakeNode(nodesRoot.transform, "Node_Surabaya",   new Vector3(-4.880f, 0.458f,  0.320f)),
            };

            // 4. Drivable Mini Food Truck + ClipPlayer + Exhaust Puff
            var truck = InstantiateFbx("MAP_MiniFoodTruck");
            if (truck == null) truck = GameObject.CreatePrimitive(PrimitiveType.Cube);
            truck.name = "MAP_MiniFoodTruck";
            truck.transform.position = cityNodes[0].position;

            var clipPlayer = truck.AddComponent<ClipPlayer>();
            var idleClip = FindClipInFbx("MAP_MiniFoodTruck", "Anim_Idle");
            var driveClip = FindClipInFbx("MAP_MiniFoodTruck", "Anim_Drive");

            var exhaustGo = new GameObject("ExhaustPuff");
            exhaustGo.transform.SetParent(truck.transform, false);
            exhaustGo.transform.localPosition = new Vector3(0.11f, 0.08f, -0.35f);
            var ps = exhaustGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = 0.55f;
            main.startSpeed = 0.35f;
            main.startSize = 0.12f;
            main.startColor = new Color(1f, 0.96f, 0.90f, 0.7f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission;
            em.rateOverTime = 14f;
            em.enabled = false;

            // 5. Floating World-Space City Bubble Card
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var bubbleCanvasGo = new GameObject("WorldCityBubble", typeof(RectTransform), typeof(Canvas));
            var bubbleCanvas = bubbleCanvasGo.GetComponent<Canvas>();
            bubbleCanvas.renderMode = RenderMode.WorldSpace;
            var bRt = bubbleCanvasGo.GetComponent<RectTransform>();
            bRt.sizeDelta = new Vector2(360f, 150f);
            bubbleCanvasGo.transform.localScale = Vector3.one * 0.0085f;

            var bubbleBg = new GameObject("CardBG", typeof(RectTransform), typeof(Image));
            bubbleBg.transform.SetParent(bubbleCanvasGo.transform, false);
            Stretch(bubbleBg);
            var bImg = bubbleBg.GetComponent<Image>();
            bImg.sprite = UIGraphicGenerator.Load("UI_CardRounded.png");
            bImg.type = Image.Type.Sliced;
            bImg.color = Color.white;

            var bTitle = CreateText(bubbleBg.transform, "BubbleTitle", "YOGYAKARTA (GRATIS)", font, 24, TextAnchor.MiddleCenter, new Color(0.85f, 0.22f, 0.12f));
            bTitle.fontStyle = FontStyle.Bold;
            Anchor(bTitle.gameObject, new Vector2(0f, 0.65f), new Vector2(1f, 1f));

            var bDetail = CreateText(bubbleBg.transform, "BubbleDetail", "Populer: Box Drumstick ($15)\n[E / Enter] Mangkal di sini", font, 18, TextAnchor.MiddleCenter, new Color(0.23f, 0.14f, 0.08f));
            bDetail.fontStyle = FontStyle.Bold;
            Anchor(bDetail.gameObject, new Vector2(0.05f, 0.06f), new Vector2(0.95f, 0.66f));

            // 6. Screen Overlay Bar (Status + Confirm Button)
            var hudCanvasGo = new GameObject("MapHUD_Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var hudCanvas = hudCanvasGo.GetComponent<Canvas>();
            hudCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = hudCanvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            var bar = new GameObject("BottomBar", typeof(RectTransform), typeof(Image));
            bar.transform.SetParent(hudCanvasGo.transform, false);
            var barImg = bar.GetComponent<Image>();
            barImg.sprite = UIGraphicGenerator.Load("UI_WoodBadge.png");
            barImg.type = Image.Type.Sliced;
            var barRt = bar.GetComponent<RectTransform>();
            barRt.anchorMin = new Vector2(0.5f, 0f);
            barRt.anchorMax = new Vector2(0.5f, 0f);
            barRt.pivot = new Vector2(0.5f, 0f);
            barRt.anchoredPosition = new Vector2(0f, 24f);
            barRt.sizeDelta = new Vector2(1260f, 76f);

            var hudStatus = CreateText(bar.transform, "HudStatus", "WASD / Klik Peta untuk menggerakkan Food Truck", font, 22, TextAnchor.MiddleLeft, new Color(1f, 0.96f, 0.90f));
            hudStatus.fontStyle = FontStyle.Bold;
            var hsRt = hudStatus.GetComponent<RectTransform>();
            hsRt.anchorMin = new Vector2(0f, 0f);
            hsRt.anchorMax = new Vector2(1f, 1f);
            hsRt.offsetMin = new Vector2(28f, 0f);
            hsRt.offsetMax = new Vector2(-280f, 0f);

            var btnGo = new GameObject("ConfirmCityBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            btnGo.transform.SetParent(bar.transform, false);
            var btnImg = btnGo.GetComponent<Image>();
            btnImg.sprite = UIGraphicGenerator.Load("UI_ButtonBevel.png");
            btnImg.type = Image.Type.Sliced;
            btnImg.color = new Color(0.85f, 0.22f, 0.12f);
            var btnRt = btnGo.GetComponent<RectTransform>();
            btnRt.anchorMin = new Vector2(1f, 0.5f);
            btnRt.anchorMax = new Vector2(1f, 0.5f);
            btnRt.pivot = new Vector2(1f, 0.5f);
            btnRt.anchoredPosition = new Vector2(-18f, 0f);
            btnRt.sizeDelta = new Vector2(240f, 52f);
            var btnLbl = CreateText(btnGo.transform, "Label", "MANGKAL DI SINI!", font, 20, TextAnchor.MiddleCenter, Color.white);
            btnLbl.fontStyle = FontStyle.Bold;
            Stretch(btnLbl.gameObject);

            var controller = truck.AddComponent<OverworldTruckController>();
            controller.Configure(clipPlayer, idleClip, driveClip, ps, cityNodes,
                bubbleCanvasGo.transform, bTitle, bDetail, hudStatus, btnGo.GetComponent<Button>());

            // 7. Tilted Overhead Follow Camera
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 42f;
            camGo.AddComponent<AudioListener>();
            camGo.transform.position = truck.transform.position + new Vector3(0f, 6.2f, -5.8f);
            camGo.transform.LookAt(truck.transform.position);
            var rig = camGo.AddComponent<OverworldCameraRig>();
            rig.SetTarget(truck.transform);

            // EventSystem
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"[OverworldMapSceneBuilder] Built 3D Overworld Map scene at {ScenePath}");
        }

        static GameObject InstantiateFbx(string fbxName)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(MapModelDir + fbxName + ".fbx");
            if (asset == null)
            {
                Debug.LogWarning($"[OverworldMapSceneBuilder] Missing FBX: {MapModelDir}{fbxName}.fbx");
                return null;
            }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            go.name = fbxName;
            return go;
        }

        static AnimationClip FindClipInFbx(string fbxName, string clipName)
        {
            return AssetDatabase.LoadAllAssetsAtPath(MapModelDir + fbxName + ".fbx")
                .OfType<AnimationClip>()
                .FirstOrDefault(c => !c.name.StartsWith("__preview__") && c.name.Contains(clipName));
        }

        static Transform MakeNode(Transform parent, string name, Vector3 pos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            return go.transform;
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

        static void Stretch(GameObject go) => Anchor(go, Vector2.zero, Vector2.one);

        static void Anchor(GameObject go, Vector2 min, Vector2 max)
        {
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
