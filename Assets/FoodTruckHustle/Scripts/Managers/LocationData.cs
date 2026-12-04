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
        public Vector2 mapNormalizedPos; // 0..1 coordinates on the Overworld Map

        public static DistrictOption[] DefaultDistricts => new[]
        {
            new DistrictOption
            {
                districtId = "yogyakarta",
                displayName = "Yogyakarta",
                vibeDescription = "Ramai mahasiswa & wisatawan, suka porsi klasik yang ramah kantong.",
                popularMenuItemId = "box_drumstick",
                popularMenuLabel = "Box Drumstick ($15)",
                ingredientTip = "Siapkan banyak potongan Drumstick",
                trafficLabel = "Ramai • Sabar",
                patienceMultiplier = 1.15f,
                rentCost = 0,
                mapNormalizedPos = new Vector2(0.579f, 0.279f)
            },
            new DistrictOption
            {
                districtId = "bandung",
                displayName = "Bandung",
                vibeDescription = "Anak muda nongkrong sore, paling doyan ngemil sayap crispy.",
                popularMenuItemId = "box_wings",
                popularMenuLabel = "Box Sayap ($16)",
                ingredientTip = "Stok ekstra potongan Sayap",
                trafficLabel = "Santai • Sabar",
                patienceMultiplier = 1.10f,
                rentCost = 10,
                mapNormalizedPos = new Vector2(0.261f, 0.478f)
            },
            new DistrictOption
            {
                districtId = "jakarta",
                displayName = "Jakarta",
                vibeDescription = "Pekerja kantoran super sibuk, cari ayam boneless praktis tanpa tulang.",
                popularMenuItemId = "box_boneless",
                popularMenuLabel = "Box Boneless ($18)",
                ingredientTip = "Perbanyak potongan Boneless",
                trafficLabel = "Sangat Ramai • Terburu-buru",
                patienceMultiplier = 0.85f,
                rentCost = 20,
                mapNormalizedPos = new Vector2(0.176f, 0.679f)
            },
            new DistrictOption
            {
                districtId = "surabaya",
                displayName = "Surabaya",
                vibeDescription = "Kota Pahlawan! Pembeli suka porsi rame-rame & paket lengkap puas.",
                popularMenuItemId = "box_combo",
                popularMenuLabel = "Box Combo ($25)",
                ingredientTip = "Siapkan Drumstick + Sayap + Boneless seimbang",
                trafficLabel = "Ramai • Tip Besar",
                patienceMultiplier = 1.00f,
                rentCost = 25,
                mapNormalizedPos = new Vector2(0.823f, 0.403f)
            }
        };
    }
}
