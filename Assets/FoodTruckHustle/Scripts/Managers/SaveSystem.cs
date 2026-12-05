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
    public class GameSaveData
    {
        public int version = 1;
        public int currentDay = 1;
        public int balance = 200;
        public float hygieneScore = 100f;
        public bool isTruckClean;
        public bool hasSpeedBoots;
        public bool hasExtendedReach;
        public string activeDistrictId = "yogyakarta";
        public SavedFridgeItem[] fridgeItems = Array.Empty<SavedFridgeItem>();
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
        static string SavePath => Path.Combine(Application.persistentDataPath, FileName);

        public static bool HasSave()
        {
            try { return File.Exists(SavePath); }
            catch { return false; }
        }

        public static bool Save(GameSaveData data)
        {
            if (data == null) return false;
            try
            {
                data.savedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
                string json = JsonUtility.ToJson(data, prettyPrint: true);
                File.WriteAllText(SavePath, json);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveSystem] Gagal menyimpan progres: {ex.Message}");
                return false;
            }
        }

        public static bool Load(out GameSaveData data)
        {
            data = null;
            try
            {
                if (!File.Exists(SavePath)) return false;
                string json = File.ReadAllText(SavePath);
                if (string.IsNullOrWhiteSpace(json)) return false;
                data = JsonUtility.FromJson<GameSaveData>(json);
                return data != null && data.currentDay >= 1;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveSystem] Gagal memuat save: {ex.Message}");
                return false;
            }
        }

        public static void DeleteSave()
        {
            try
            {
                if (File.Exists(SavePath)) File.Delete(SavePath);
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

            return new GameSaveData
            {
                currentDay = dayOverride > 0 ? dayOverride : (gm != null ? gm.CurrentDay : 1),
                balance = econ != null ? econ.Balance : 200,
                hygieneScore = hyg != null ? hyg.HygieneScore : 100f,
                isTruckClean = upg != null ? upg.IsTruckExteriorClean : (hyg != null && hyg.IsTruckClean),
                hasSpeedBoots = upg != null && upg.HasSpeedBoots,
                hasExtendedReach = upg != null && upg.HasExtendedReach,
                activeDistrictId = gm != null && !string.IsNullOrEmpty(gm.ActiveDistrict.districtId)
                    ? gm.ActiveDistrict.districtId
                    : DistrictOption.DefaultDistricts[0].districtId,
                fridgeItems = fridgeList.ToArray()
            };
        }

        public static bool SaveCurrentProgress(int dayOverride = -1)
        {
            var snap = CaptureCurrentState(dayOverride);
            return Save(snap);
        }

        public static void RestoreFridgeContents(SavedFridgeItem[] savedItems)
        {
            if (savedItems == null || savedItems.Length == 0) return;

            var fridge = UnityEngine.Object.FindAnyObjectByType<FridgeStorage>();
            if (fridge == null) return;

            var allItemData = Resources.FindObjectsOfTypeAll<ItemData>();
            var lookup = new Dictionary<string, ItemData>(StringComparer.OrdinalIgnoreCase);
            foreach (var d in allItemData)
            {
                if (d != null && !string.IsNullOrEmpty(d.itemId) && !lookup.ContainsKey(d.itemId))
                    lookup[d.itemId] = d;
            }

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
