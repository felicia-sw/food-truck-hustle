using System;
using UnityEngine;

namespace FoodTruckHustle
{
    /// <summary>
    /// Indonesian city/region option for the Overcooked-style Food Truck map selector.
    /// Determines local popular menu weighting, customer patience, and daily parking rent.
    /// </summary>
    [Serializable]
    public struct DistrictOption
    {
        public string districtId;
        public string displayName;
        public string vibeDescription;
        public string popularMenuItemId;
        public string popularMenuLabel;
        public string ingredientTip;
        public string trafficLabel;
        public float patienceMultiplier;
        public int rentCost;
        public int maxCustomersPerDay;
        public float orderSpawnIntervalSeconds;
        public float tipMultiplier;
        [Range(0f, 1f)] public float sauceOrderChance;
        [Range(0f, 1f)] public float popularMenuWeight;
        public float drumstickWeight;
        public float wingsWeight;
        public float bonelessWeight;
        public float comboWeight;
        public Vector2 mapNormalizedPos; // 0..1 coordinates on the Overworld Map

        public static DistrictOption[] DefaultDistricts => new[]
        {
            new DistrictOption
            {
                districtId = "yogyakarta",
                displayName = "Yogyakarta",
                vibeDescription = "Ramai mahasiswa & wisatawan, suka porsi klasik yang ramah kantong.",
                popularMenuItemId = "box_drumstick",
                popularMenuLabel = "Box Drumstick (Rp30.000)",
                ingredientTip = "Siapkan banyak potongan Drumstick",
                trafficLabel = "Ramai • Sabar",
                patienceMultiplier = 1.20f,
                rentCost = 0,
                maxCustomersPerDay = 9,
                orderSpawnIntervalSeconds = 32f,
                tipMultiplier = 0.85f,
                sauceOrderChance = 0.35f,
                popularMenuWeight = 0.50f,
                drumstickWeight = 0.50f,
                wingsWeight = 0.20f,
                bonelessWeight = 0.15f,
                comboWeight = 0.15f,
                mapNormalizedPos = new Vector2(0.579f, 0.279f)
            },
            new DistrictOption
            {
                districtId = "bandung",
                displayName = "Bandung",
                vibeDescription = "Anak muda nongkrong sore, paling doyan ngemil sayap crispy.",
                popularMenuItemId = "box_wings",
                popularMenuLabel = "Box Sayap (Rp33.000)",
                ingredientTip = "Stok ekstra potongan Sayap",
                trafficLabel = "Santai • Sabar",
                patienceMultiplier = 1.10f,
                rentCost = 35000,
                maxCustomersPerDay = 10,
                orderSpawnIntervalSeconds = 25f,
                tipMultiplier = 1.00f,
                sauceOrderChance = 0.50f,
                popularMenuWeight = 0.50f,
                drumstickWeight = 0.15f,
                wingsWeight = 0.50f,
                bonelessWeight = 0.20f,
                comboWeight = 0.15f,
                mapNormalizedPos = new Vector2(0.261f, 0.478f)
            },
            new DistrictOption
            {
                districtId = "jakarta",
                displayName = "Jakarta",
                vibeDescription = "Pekerja kantoran super sibuk, cari ayam boneless praktis tanpa tulang.",
                popularMenuItemId = "box_boneless",
                popularMenuLabel = "Box Boneless (Rp42.000)",
                ingredientTip = "Perbanyak potongan Boneless",
                trafficLabel = "Sangat Ramai • Terburu-buru",
                patienceMultiplier = 0.85f,
                rentCost = 65000,
                maxCustomersPerDay = 12,
                orderSpawnIntervalSeconds = 18f,
                tipMultiplier = 1.30f,
                sauceOrderChance = 0.65f,
                popularMenuWeight = 0.50f,
                drumstickWeight = 0.15f,
                wingsWeight = 0.15f,
                bonelessWeight = 0.50f,
                comboWeight = 0.20f,
                mapNormalizedPos = new Vector2(0.176f, 0.679f)
            },
            new DistrictOption
            {
                districtId = "surabaya",
                displayName = "Surabaya",
                vibeDescription = "Kota Pahlawan! Pembeli suka porsi rame-rame & paket lengkap puas.",
                popularMenuItemId = "box_combo",
                popularMenuLabel = "Box Combo (Rp85.000)",
                ingredientTip = "Siapkan Drumstick + Sayap + Boneless seimbang",
                trafficLabel = "Ramai • Tip Besar",
                patienceMultiplier = 0.95f,
                rentCost = 95000,
                maxCustomersPerDay = 11,
                orderSpawnIntervalSeconds = 20f,
                tipMultiplier = 1.25f,
                sauceOrderChance = 0.60f,
                popularMenuWeight = 0.55f,
                drumstickWeight = 0.15f,
                wingsWeight = 0.15f,
                bonelessWeight = 0.15f,
                comboWeight = 0.55f,
                mapNormalizedPos = new Vector2(0.823f, 0.403f)
            }
        };
    }
}
