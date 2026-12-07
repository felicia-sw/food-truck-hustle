using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace FoodTruckHustle.EditorTools
{
    /// <summary>
    /// Makes the key HUD stats easy to read at a glance and stops the phone from showing what is behind it.
    ///
    /// HUD (PF_MainCanvasUI): money, time/day and hygiene become separate, larger tiles with bigger icons;
    /// the truck badge moves down so it no longer touches the hygiene tile.
    /// Phone (PF_SupplierUI): PhonePanel goes inside a full-screen PhoneModal with a dark backdrop, and the
    /// panel itself is fully opaque. SupplierUIController toggles the modal, so the backdrop opens and closes
    /// with the phone.
    ///
    /// Edits the prefabs only (the scene uses them as unmodified instances). Safe to run again, e.g. after a
    /// builder regenerates the prefabs.
    /// </summary>
    public static class HudReadabilityLayout
    {
        const string HudPath = "Assets/FoodTruckHustle/Prefabs/PF_MainCanvasUI.prefab";
        const string PhonePath = "Assets/FoodTruckHustle/Prefabs/PF_SupplierUI.prefab";

        const float TileHeight = 92f;
        const float TileGap = 28f;

        [MenuItem("Food Truck Hustle/Apply HUD Readability Layout")]
        public static void Apply()
        {
            ApplyHud();
            ApplyPhone();
            AssetDatabase.SaveAssets();
            Debug.Log("[HudReadabilityLayout] HUD tiles and phone backdrop applied");
        }

        static void ApplyHud()
        {
            var root = PrefabUtility.LoadPrefabContents(HudPath);
            try
            {
                var zone = Find(root.transform, "HUD_Panel/SafeZone");

                // Money tile, top-left.
                var cash = Find(zone, "CashTag");
                Place(cash, new Vector2(0f, 0f), new Vector2(250f, TileHeight));
                Icon(Find(cash, "CoinIcon"), 46f, 64f);
                var money = Find(cash, "MoneyText");
                money.offsetMin = new Vector2(88f, 0f);
                money.offsetMax = new Vector2(-14f, 0f);
                Font(money, 36);
                var moneyTxt = money.GetComponent<Text>();
                moneyTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
                moneyTxt.verticalOverflow = VerticalWrapMode.Truncate;
                moneyTxt.resizeTextForBestFit = true;
                moneyTxt.resizeTextMinSize = 18;
                moneyTxt.resizeTextMaxSize = 36;
                Place(Find(zone, "MoneyDeltaPopup"), new Vector2(92f, -TileHeight - 8f), new Vector2(160f, 36f));
                Font(Find(zone, "MoneyDeltaPopup"), 28);

                // Time / day tile, separated from the money tile.
                var clock = Find(zone, "ClockSign");
                Place(clock, new Vector2(250f + TileGap, 0f), new Vector2(360f, TileHeight));
                Icon(Find(clock, "ClockIcon"), 44f, 56f);
                var clockText = Find(clock, "ClockText");
                clockText.offsetMin = new Vector2(84f, 0f);
                clockText.offsetMax = new Vector2(-12f, -6f);
                Font(clockText, 26);
                var phase = Find(clock, "PhaseText");
                phase.offsetMin = new Vector2(84f, 24f);   // sits just above the day bar (y 10..22)
                phase.offsetMax = new Vector2(-12f, 0f);
                Font(phase, 16);
                var dayBar = Find(clock, "DayProgressBG");
                dayBar.anchoredPosition = new Vector2(0f, 10f);
                dayBar.sizeDelta = new Vector2(-28f, 12f);

                // Hygiene tile, top-right.
                var hygiene = Find(zone, "HygieneCard");
                Place(hygiene, new Vector2(0f, 0f), new Vector2(400f, TileHeight));
                Icon(Find(hygiene, "HygieneIcon"), 44f, 56f);
                var bar = Find(hygiene, "HygieneBarBG");
                bar.anchoredPosition = new Vector2(-4f, 2f);   // between the icon (left) and the grade badge (right)
                bar.sizeDelta = new Vector2(-172f, 38f);
                Font(Find(hygiene, "HygieneBarBG/HygieneText"), 20);
                var badge = Find(hygiene, "LiveGradeBadge");
                badge.anchoredPosition = new Vector2(-44f, 2f);
                badge.sizeDelta = new Vector2(64f, 64f);
                Font(Find(badge, "LiveGradeText"), 30);

                // Truck badge under the hygiene tile, with a clear gap.
                var truck = Find(zone, "TruckSign");
                Place(truck, new Vector2(0f, -TileHeight - 14f), new Vector2(300f, 60f));
                Icon(Find(truck, "TruckIcon"), 30f, 34f);
                var truckText = Find(truck, "TruckStatusText");
                truckText.offsetMin = new Vector2(56f, 0f);
                truckText.offsetMax = new Vector2(-10f, 0f);

                PrefabUtility.SaveAsPrefabAsset(root, HudPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static void ApplyPhone()
        {
            var root = PrefabUtility.LoadPrefabContents(PhonePath);
            try
            {
                var panel = root.transform.Find("PhonePanel");
                if (panel == null) panel = root.transform.Find("PhoneModal/PhonePanel");   // already applied
                if (panel == null) throw new System.InvalidOperationException("PhonePanel not found in PF_SupplierUI");

                var modal = root.transform.Find("PhoneModal") as RectTransform;
                if (modal == null)
                {
                    var go = new GameObject("PhoneModal", typeof(RectTransform), typeof(Image));
                    modal = (RectTransform)go.transform;
                    modal.SetParent(root.transform, false);
                    modal.SetSiblingIndex(panel.GetSiblingIndex());
                    modal.anchorMin = Vector2.zero;
                    modal.anchorMax = Vector2.one;
                    modal.offsetMin = modal.offsetMax = Vector2.zero;
                    panel.SetParent(modal, false);   // the modal fills the canvas, so the panel keeps its place
                }
                var backdrop = modal.GetComponent<Image>();
                backdrop.color = new Color(0f, 0f, 0f, 0.6f);
                backdrop.raycastTarget = true;   // clicks outside the phone do not reach the world/HUD
                modal.gameObject.SetActive(false);   // phone starts closed (SupplierUIController.isOpen defaults to false)
                panel.gameObject.SetActive(true);

                var panelImage = panel.GetComponent<Image>();
                var c = panelImage.color;
                panelImage.color = new Color(c.r, c.g, c.b, 1f);

                var controller = root.GetComponentInChildren<SupplierUIController>(true);
                var so = new SerializedObject(controller);
                so.FindProperty("phonePanel").objectReferenceValue = modal.gameObject;
                so.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, PhonePath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // ---------------------------------------------------------------- helpers

        static RectTransform Find(Transform parent, string path)
        {
            var t = parent.Find(path) as RectTransform;
            if (t == null) throw new System.InvalidOperationException($"'{path}' not found under '{parent.name}'");
            return t;
        }

        static void Place(RectTransform rt, Vector2 pos, Vector2 size)
        {
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        /// Square icon centred `centerX` from the tile's left edge.
        static void Icon(RectTransform rt, float centerX, float size)
        {
            rt.anchoredPosition = new Vector2(centerX, 2f);
            rt.sizeDelta = new Vector2(size, size);
        }

        static void Font(RectTransform rt, int size) => rt.GetComponent<Text>().fontSize = size;
    }
}
