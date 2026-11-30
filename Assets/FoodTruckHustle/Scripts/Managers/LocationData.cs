using System;

namespace FoodTruckHustle
{
    /// <summary>
    /// Represents a street district where the player can park the food truck for the next day.
    /// Influences which menu item customers order most frequently, customer patience, and daily rent.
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

        public static DistrictOption[] DefaultDistricts => new[]
        {
            new DistrictOption
            {
                districtId = "campus",
                displayName = "Area Kampus & Kosan",
                vibeDescription = "Mahasiswa ramai & santai, suka porsi hemat cepat.",
                popularMenuItemId = "box_drumstick",
                popularMenuLabel = "Box Drumstick ($15)",
                ingredientTip = "Siapkan banyak potongan Drumstick",
                trafficLabel = "Ramai • Sabar",
                patienceMultiplier = 1.15f,
                rentCost = 0
            },
            new DistrictOption
            {
                districtId = "office",
                displayName = "Distrik Perkantoran",
                vibeDescription = "Jam makan siang sibuk, butuh praktis tanpa tulang.",
                popularMenuItemId = "box_boneless",
                popularMenuLabel = "Box Boneless ($18)",
                ingredientTip = "Stok ekstra potongan Boneless",
                trafficLabel = "Sangat Ramai • Terburu-buru",
                patienceMultiplier = 0.85f,
                rentCost = 15
            },
            new DistrictOption
            {
                districtId = "park",
                displayName = "Taman Kota & Keluarga",
                vibeDescription = "Keluarga & rombongan, sering pesan paket lengkap.",
                popularMenuItemId = "box_combo",
                popularMenuLabel = "Box Combo ($25)",
                ingredientTip = "Siapkan Drumstick + Sayap + Boneless seimbang",
                trafficLabel = "Sedang • Tip Besar",
                patienceMultiplier = 1.10f,
                rentCost = 25
            }
        };
    }
}
