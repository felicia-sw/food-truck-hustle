using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace FoodTruckHustle
{
    [Serializable]
    public struct SavedFridgeItem
    {
        public string itemId;
        public int foodState;
    }

    [Serializable]
    public struct SavedKitchenItem
    {
        public string holderPath;
        public string itemId;
        public int foodState;
        public float heat;
    }

    [Serializable]
    public struct CityProfitRecord
    {
        public string cityId;
        public int visits;
        public int lastRevenue;
        public int lastProfit;
        public int bestProfit;
        public int totalServed;
        public string topOrderedMenu;
    }

    [Serializable]
    public class GameSaveData
    {
        public int version = 3;
        public int currentDay = 1;
        public int balance = 600000;
        public float hygieneScore = 100f;
        public bool isTruckClean;
        public bool hasSpeedBoots;
        public bool hasExtendedReach;
        public bool needsCityPick;
        public bool victoryReached;
        public int totalCustomersServed;
        public int totalBoxesSold;
        public int totalPiecesSold;
        public float cumulativeHygieneScore;
        public int completedDaysCount;
        public bool hasSeenPrologue;
        public string activeDistrictId = "yogyakarta";
        public SavedFridgeItem[] fridgeItems = Array.Empty<SavedFridgeItem>();
        public SavedKitchenItem[] kitchenItems = Array.Empty<SavedKitchenItem>();
        public CityProfitRecord[] cityRecords = Array.Empty<CityProfitRecord>();
        public string savedAt;
    }

    /// <summary>
    /// JSON-based local Save / Load system stored in Application.persistentDataPath.
    /// Captures and restores Day, City, Balance, Hygiene, Permanent Upgrades, and Fridge Stock
    /// so progress is preserved across restarts AND across 3D MapSelect scene transitions.
    /// </summary>
    public static class SaveSystem
    {
        const string FileName = "foodtruck_save.json";
        public const int SlotCount = 3;
        static string SavePath => Path.Combine(Application.persistentDataPath, FileName);
        static string GetSlotPath(int slotIndex) => Path.Combine(Application.persistentDataPath, $"foodtruck_slot_{Mathf.Clamp(slotIndex, 1, SlotCount)}.json");

        public static bool HasSave()
        {
            try { return File.Exists(SavePath); }
            catch { return false; }
        }

        public static bool HasSlot(int slotIndex)
        {
            if (slotIndex < 1 || slotIndex > SlotCount) return false;
            try { return File.Exists(GetSlotPath(slotIndex)); }
            catch { return false; }
        }

        public static bool HasAnySave()
        {
            if (HasSave()) return true;
            for (int i = 1; i <= SlotCount; i++)
                if (HasSlot(i)) return true;
            return false;
        }

        public static bool Save(GameSaveData data) => WriteJson(SavePath, data);

        public static bool SaveToSlot(int slotIndex, GameSaveData data)
        {
            if (slotIndex < 1 || slotIndex > SlotCount) return false;
            bool ok = WriteJson(GetSlotPath(slotIndex), data);
            if (ok) WriteJson(SavePath, data); // keep auto-save / Continue synced with latest manual save
            return ok;
        }

        static bool WriteJson(string path, GameSaveData data)
        {
            if (data == null) return false;
            try
            {
                Directory.CreateDirectory(Application.persistentDataPath);
                data.savedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
                string json = JsonUtility.ToJson(data, prettyPrint: true);
                string tmpPath = path + ".tmp";
                File.WriteAllText(tmpPath, json);
                if (File.Exists(path))
                {
                    try { File.Replace(tmpPath, path, null); }
                    catch { File.Copy(tmpPath, path, overwrite: true); File.Delete(tmpPath); }
                }
                else
                {
                    File.Move(tmpPath, path);
                }
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveSystem] Gagal menyimpan progres: {ex.Message}");
                return false;
            }
        }

        public static bool Load(out GameSaveData data) => ReadJson(SavePath, out data);

        public static bool LoadFromSlot(int slotIndex, out GameSaveData data)
        {
            data = null;
            if (slotIndex < 1 || slotIndex > SlotCount) return false;
            return ReadJson(GetSlotPath(slotIndex), out data);
        }

        static bool ReadJson(string path, out GameSaveData data)
        {
            data = null;
            try
            {
                if (!File.Exists(path)) return false;
                string json = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(json)) return false;
                data = JsonUtility.FromJson<GameSaveData>(json);
                if (data != null && data.version < 3 && data.balance > 0 && data.balance < 5000)
                {
                    // Legacy pre-IDR save stored the balance in dollars (e.g. 175) -> convert to thousands of Rupiah (Rp175.000)
                    data.balance *= 1000;
                    data.version = 3;
                }
                return data != null && data.currentDay >= 1;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveSystem] Gagal memuat save: {ex.Message}");
                return false;
            }
        }

        public static void DeleteSave() => DeleteFile(SavePath);

        public static void DeleteSlot(int slotIndex)
        {
            if (slotIndex < 1 || slotIndex > SlotCount) return;
            DeleteFile(GetSlotPath(slotIndex));
        }

        static void DeleteFile(string path)
        {
            try
            {
                if (File.Exists(path)) File.Delete(path);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveSystem] Gagal menghapus save: {ex.Message}");
            }
        }

        public static GameSaveData CaptureCurrentState(int dayOverride = -1)
        {
            var gm = GameManager.Instance;
            var econ = EconomyManager.Instance;
            var hyg = HygieneManager.Instance;
            var upg = UnityEngine.Object.FindAnyObjectByType<UpgradeSystemController>();
            var fridge = UnityEngine.Object.FindAnyObjectByType<FridgeStorage>();

            var fridgeList = new List<SavedFridgeItem>();
            if (fridge != null)
            {
                foreach (var item in fridge.Items)
                {
                    if (item == null || item.Data == null || string.IsNullOrEmpty(item.Data.itemId)) continue;
                    fridgeList.Add(new SavedFridgeItem
                    {
                        itemId = item.Data.itemId,
                        foodState = (int)item.State
                    });
                }
            }

            var kitchenList = new List<SavedKitchenItem>();
            // Only preserve mid-day kitchen items (fryer, stove, cutting board, assembly, counters, hand) on manual saves.
            if (dayOverride <= 0)
            {
                var holders = UnityEngine.Object.FindObjectsByType<ItemHolder>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                foreach (var holder in holders)
                {
                    if (holder == null || holder is FridgeStorage) continue;
                    string path = GetTransformPath(holder.transform);
                    foreach (var item in holder.Items)
                    {
                        if (item == null || item.Data == null || string.IsNullOrEmpty(item.Data.itemId)) continue;
                        kitchenList.Add(new SavedKitchenItem
                        {
                            holderPath = path,
                            itemId = item.Data.itemId,
                            foodState = (int)item.State,
                            heat = item.Heat
                        });
                    }
                }

                var hand = UnityEngine.Object.FindAnyObjectByType<PlayerHand>();
                if (hand != null)
                {
                    // Front piece first, then the carried stack, so the order survives a reload.
                    foreach (var held in hand.AllHeldFood)
                    {
                        if (held.Data == null || string.IsNullOrEmpty(held.Data.itemId)) continue;
                        kitchenList.Add(new SavedKitchenItem
                        {
                            holderPath = "PLAYER_HAND",
                            itemId = held.Data.itemId,
                            foodState = (int)held.State,
                            heat = held.Heat
                        });
                    }
                }
            }

            return new GameSaveData
            {
                currentDay = dayOverride > 0 ? dayOverride : (gm != null ? gm.CurrentDay : 1),
                balance = econ != null ? econ.Balance : GameManager.InitialCapital,
                hygieneScore = hyg != null ? hyg.HygieneScore : 100f,
                isTruckClean = upg != null ? upg.IsTruckExteriorClean : (hyg != null && hyg.IsTruckClean),
                hasSpeedBoots = upg != null && upg.HasSpeedBoots,
                hasExtendedReach = upg != null && upg.HasExtendedReach,
                victoryReached = gm != null && gm.VictoryReached,
                totalCustomersServed = gm != null ? gm.TotalCustomersServed : 0,
                totalBoxesSold = gm != null ? gm.TotalBoxesSold : 0,
                totalPiecesSold = gm != null ? gm.TotalPiecesSold : 0,
                cumulativeHygieneScore = gm != null ? gm.CumulativeHygieneScore : 0f,
                completedDaysCount = gm != null ? gm.CompletedDaysCount : 0,
                hasSeenPrologue = GameManager.HasSeenPrologue,
                activeDistrictId = gm != null && !string.IsNullOrEmpty(gm.ActiveDistrict.districtId)
                    ? gm.ActiveDistrict.districtId
                    : DistrictOption.DefaultDistricts[0].districtId,
                fridgeItems = fridgeList.ToArray(),
                kitchenItems = kitchenList.ToArray(),
                cityRecords = gm != null ? gm.ExportCityRecords() : Array.Empty<CityProfitRecord>()
            };
        }

        public static bool SaveCurrentProgress(int dayOverride = -1)
        {
            var snap = CaptureCurrentState(dayOverride);
            return Save(snap);
        }

        static Dictionary<string, ItemData> BuildItemLookup()
        {
            var lookup = new Dictionary<string, ItemData>(StringComparer.OrdinalIgnoreCase);
            void Register(ItemData d)
            {
                if (d != null && !string.IsNullOrEmpty(d.itemId) && !lookup.ContainsKey(d.itemId))
                    lookup[d.itemId] = d;
            }

            foreach (var d in Resources.LoadAll<ItemData>("")) Register(d);
            foreach (var d in Resources.FindObjectsOfTypeAll<ItemData>()) Register(d);

            var asm = UnityEngine.Object.FindAnyObjectByType<AssemblyStation>();
            if (asm != null && asm.Menu != null)
            {
                foreach (var recipe in asm.Menu)
                {
                    if (recipe == null) continue;
                    Register(recipe.packagedItem);
                    if (recipe.ingredients != null)
                        foreach (var ing in recipe.ingredients) Register(ing.item);
                }
            }
            foreach (var fi in UnityEngine.Object.FindObjectsByType<FoodItem>()) Register(fi != null ? fi.Data : null);
            return lookup;
        }

        static string GetTransformPath(Transform t)
        {
            if (t == null) return string.Empty;
            var stack = new Stack<string>();
            while (t != null)
            {
                stack.Push(t.name);
                t = t.parent;
            }
            return string.Join("/", stack);
        }

        public static void RestoreFridgeContents(SavedFridgeItem[] savedItems)
        {
            if (savedItems == null || savedItems.Length == 0) return;

            var fridge = UnityEngine.Object.FindAnyObjectByType<FridgeStorage>();
            if (fridge == null) return;

            var lookup = BuildItemLookup();

            foreach (var entry in savedItems)
            {
                if (fridge.IsFull) break;
                if (string.IsNullOrEmpty(entry.itemId) || !lookup.TryGetValue(entry.itemId, out var data)) continue;
                if (data.prefab == null) continue;

                var go = UnityEngine.Object.Instantiate(data.prefab);
                var food = go.GetComponent<FoodItem>() ?? go.AddComponent<FoodItem>();
                food.SetState((FoodState)entry.foodState);
                if (!fridge.TryPlaceRestored(food))
                    UnityEngine.Object.Destroy(go);
            }
        }

        public static void RestoreKitchenItems(SavedKitchenItem[] savedItems)
        {
            if (savedItems == null || savedItems.Length == 0) return;

            var lookup = BuildItemLookup();
            var holdersByPath = new Dictionary<string, ItemHolder>(StringComparer.Ordinal);
            foreach (var h in UnityEngine.Object.FindObjectsByType<ItemHolder>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (h == null || h is FridgeStorage) continue;
                string path = GetTransformPath(h.transform);
                if (!holdersByPath.ContainsKey(path))
                    holdersByPath[path] = h;
            }

            var hand = UnityEngine.Object.FindAnyObjectByType<PlayerHand>();
            var fridge = UnityEngine.Object.FindAnyObjectByType<FridgeStorage>();

            foreach (var entry in savedItems)
            {
                if (string.IsNullOrEmpty(entry.itemId) || !lookup.TryGetValue(entry.itemId, out var data)) continue;
                if (data.prefab == null) continue;

                var go = UnityEngine.Object.Instantiate(data.prefab);
                var food = go.GetComponent<FoodItem>() ?? go.AddComponent<FoodItem>();
                food.SetState((FoodState)entry.foodState);
                food.RestoreHeat(entry.heat);

                bool placed = false;
                if (entry.holderPath == "PLAYER_HAND" && hand != null)
                {
                    placed = hand.HasItem ? hand.TryStackFood(food) : hand.TryGiveFood(food);
                }
                else if (!string.IsNullOrEmpty(entry.holderPath) && holdersByPath.TryGetValue(entry.holderPath, out var holder))
                {
                    placed = holder.ForcePlaceRestored(food);
                }

                if (!placed && fridge != null && !fridge.IsFull)
                    placed = fridge.TryPlaceRestored(food);

                if (!placed)
                    UnityEngine.Object.Destroy(go);
            }
        }

        public static DistrictOption FindDistrictById(string districtId)
        {
            var presets = DistrictOption.DefaultDistricts;
            if (!string.IsNullOrEmpty(districtId))
            {
                foreach (var d in presets)
                {
                    if (string.Equals(d.districtId, districtId, StringComparison.OrdinalIgnoreCase))
                        return d;
                }
            }
            return presets[0];
        }
    }
}
