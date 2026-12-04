using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FoodTruckHustle
{
    /// <summary>
    /// Test-scene only (Test_Cooking): dummy keyboard keys that stand in for the player's interaction system,
    /// plus an on-screen readout. Moving items between stations here is what Person 1's hands will do.
    /// </summary>
    public class CookingTestPanel : MonoBehaviour
    {
        [Header("Stations")]
        [SerializeField] CuttingStation board;
        [SerializeField] ItemHolder counter;
        [SerializeField] FryerStation fryer;
        [SerializeField] StoveStation stove;
        [SerializeField] AssemblyStation assembly;
        [SerializeField] FridgeStorage fridge;
        [SerializeField] SinkStation sink;

        [Header("Safety and environment")]
        [SerializeField] HygieneMonitor hygieneMonitor;
        [SerializeField] OpenCloseAnimator[] supplyBoxes;
        [SerializeField] DayNightCycle cycle;
        [SerializeField] CabinLights cabinLights;
        [SerializeField] KitchenOpenings openings;

        [Header("Spawnable food")]
        [SerializeField] FoodItem wholeChicken;
        [SerializeField] FoodItem rawDrumstick;

        float hygiene = 100f;
        int mealsPacked;
        readonly List<string> log = new List<string>();
        Vector2 scroll;

        static readonly string[] Help =
        {
            "1  ayam utuh ke talenan      2  drumstick mentah ke meja",
            "C  (tahan) potong            F  talenan -> fryer   G  talenan -> panci",
            "D  celup / angkat keranjang  K  kompor on/off",
            "A  fryer -> takeout          S  panci -> takeout",
            "P  tutup kemasan             R  sajikan",
            "W  cuci tangan               Q  meja -> kulkas     E  kulkas -> meja",
            "X  buang gosong/basi         B  bongkar kardus     N  buang kardus",
            "O  shutter/ventilasi         L  lampu kabin        T  waktu x30   Y  ulang hari",
        };

        void OnEnable()
        {
            GameEvents.HygieneChanged += OnHygiene;
            GameEvents.FoodPrepared += OnFoodPrepared;
            KitchenFeedback.Message += Log;
        }

        void OnDisable()
        {
            GameEvents.HygieneChanged -= OnHygiene;
            GameEvents.FoodPrepared -= OnFoodPrepared;
            KitchenFeedback.Message -= Log;
        }

        void OnHygiene(float delta)
        {
            hygiene = Mathf.Clamp(hygiene + delta, 0f, 100f);
            Log($"Hygiene {delta:+0;-0} -> {hygiene:0}");
        }

        void OnFoodPrepared(ItemData item, FoodState state)
        {
            mealsPacked++;
            Log($"FoodPrepared: {(item != null ? item.displayName : "?")} ({state})");
        }

        void Log(string text)
        {
            log.Insert(0, $"[{Time.time:0.0}] {text}");
            if (log.Count > 8) log.RemoveAt(log.Count - 1);
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            var me = gameObject;

            if (kb.digit1Key.wasPressedThisFrame) Spawn(wholeChicken, board);
            if (kb.digit2Key.wasPressedThisFrame) Spawn(rawDrumstick, counter);
            if (kb.cKey.isPressed && board != null) board.Interact(me);   // hold to chop
            if (kb.fKey.wasPressedThisFrame) Move(board, fryer, i => !i.IsWhole);
            if (kb.gKey.wasPressedThisFrame) Move(board, stove, i => !i.IsWhole);
            if (kb.dKey.wasPressedThisFrame && fryer != null) fryer.Interact(me);
            if (kb.kKey.wasPressedThisFrame && stove != null) stove.Interact(me);
            if (kb.aKey.wasPressedThisFrame) Move(fryer, assembly, null);
            if (kb.sKey.wasPressedThisFrame) Move(stove, assembly, null);
            if (kb.pKey.wasPressedThisFrame && assembly != null) assembly.Interact(me);
            if (kb.rKey.wasPressedThisFrame && assembly != null)
            {
                var meal = assembly.TakePackedMeal();
                Log(meal != null ? $"Disajikan: {meal.displayName}" : "Belum ada kemasan yang siap");
            }
            if (kb.wKey.wasPressedThisFrame && sink != null) sink.Interact(me);
            if (kb.qKey.wasPressedThisFrame) ToFridge();
            if (kb.eKey.wasPressedThisFrame) FromFridge();
            if (kb.xKey.wasPressedThisFrame) BinWaste();
            if (kb.bKey.wasPressedThisFrame) UnpackNextBox();
            if (kb.nKey.wasPressedThisFrame) foreach (var box in supplyBoxes) if (box != null) box.Close();
            if (kb.oKey.wasPressedThisFrame && openings != null) openings.Toggle();
            if (kb.lKey.wasPressedThisFrame && cabinLights != null) cabinLights.Switch(!cabinLights.IsOn);
            if (kb.tKey.wasPressedThisFrame && cycle != null) cycle.Speed = cycle.Speed > 1f ? 1f : 30f;
            if (kb.yKey.wasPressedThisFrame && cycle != null) cycle.Restart();
        }

        void Spawn(FoodItem prefab, ItemHolder target)
        {
            if (prefab == null || target == null) return;
            var item = Instantiate(prefab);
            if (!target.TryPlace(item))
            {
                Destroy(item.gameObject);
                Log($"{target.name} penuh atau tidak menerima {prefab.DisplayName}");
            }
        }

        int Move(ItemHolder from, ItemHolder to, Func<FoodItem, bool> filter)
        {
            if (from == null || to == null) return 0;
            int moved = 0;
            foreach (var item in new List<FoodItem>(from.Items))
                if ((filter == null || filter(item)) && to.TryPlace(item)) moved++;
            if (moved == 0) Log($"Tidak ada yang bisa dipindah dari {from.name} ke {to.name}");
            return moved;
        }

        void ToFridge()
        {
            if (fridge == null) return;
            if (!fridge.IsOpen && fridge.Door != null) fridge.Door.Open();
            Move(counter, fridge, null);
        }

        void FromFridge()
        {
            if (fridge == null) return;
            if (!fridge.IsOpen && fridge.Door != null) fridge.Door.Open();
            Move(fridge, counter, null);
        }

        void BinWaste()
        {
            int binned = 0;
            foreach (var holder in new ItemHolder[] { board, counter, fryer, stove, assembly, fridge })
            {
                if (holder == null || !holder.CanTake) continue;
                foreach (var item in new List<FoodItem>(holder.Items))
                {
                    if (item.State != FoodState.Burnt && item.State != FoodState.Spoiled) continue;
                    holder.Remove(item);
                    Destroy(item.gameObject);
                    binned++;
                }
            }
            Log($"{binned} makanan dibuang ke tempat sampah");
        }

        void UnpackNextBox()
        {
            foreach (var box in supplyBoxes)
                if (box != null && !box.IsOpen) { box.Open(); return; }
            Log("Semua kardus sudah dibongkar");
        }

        void OnGUI()
        {
            GUILayout.BeginArea(new Rect(10, 10, 430, Screen.height - 20), GUI.skin.box);
            scroll = GUILayout.BeginScrollView(scroll);
            GUILayout.Label("<b>Panel Tes Memasak</b>  (Person 2)", Rich());
            foreach (var line in Help) GUILayout.Label(line);

            GUILayout.Space(6);
            GUILayout.Label($"Kebersihan: {hygiene:0}/100   Kardus berserakan: {(hygieneMonitor != null ? hygieneMonitor.ClutterCount : 0)}");
            GUILayout.Label($"Tangan: {(HandHygiene.Dirty ? "KOTOR" : "bersih")}   Kemasan dibuat: {mealsPacked}");
            if (cycle != null) GUILayout.Label($"Waktu: {cycle.Time01:P0} (x{cycle.Speed:0})   Lampu kabin: {(cabinLights != null && cabinLights.IsOn ? "NYALA" : "mati")}");

            GUILayout.Space(6);
            Station("Talenan", board, board != null ? board.Prompt : "");
            Station("Meja", counter, "");
            Station("Fryer", fryer, fryer != null ? fryer.Prompt : "");
            Station("Panci", stove, stove != null ? stove.Prompt : "");
            Station("Takeout", assembly, assembly != null ? assembly.Prompt : "");
            Station("Kulkas", fridge, fridge != null ? fridge.Prompt : "");
            if (sink != null) GUILayout.Label($"Wastafel: {sink.Prompt}");

            GUILayout.Space(6);
            foreach (var line in log) GUILayout.Label(line);
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        static void Station(string label, ItemHolder holder, string prompt)
        {
            if (holder == null) return;
            var parts = new List<string>();
            foreach (var item in holder.Items) parts.Add($"{item.DisplayName}:{Describe(item)}");
            string content = parts.Count == 0 ? "kosong" : string.Join(", ", parts);
            GUILayout.Label($"{label} [{holder.Items.Count}/{holder.Capacity}] {content}" +
                            (string.IsNullOrEmpty(prompt) ? "" : $"  -> {prompt}"));
        }

        static string Describe(FoodItem item)
        {
            switch (item.State)
            {
                case FoodState.Cooked: return "matang";
                case FoodState.Burnt: return "GOSONG";
                case FoodState.Spoiled: return "BASI";
            }
            if (item.Doneness > 0f) return $"{item.Doneness:P0}";
            var spoil = item.GetComponent<Spoilage>();
            return spoil != null && item.Data != null && item.Data.needsFridge ? $"segar {spoil.Freshness01:P0}" : item.State.ToString();
        }

        static GUIStyle rich;
        static GUIStyle Rich() => rich ??= new GUIStyle(GUI.skin.label) { richText = true };
    }
}
