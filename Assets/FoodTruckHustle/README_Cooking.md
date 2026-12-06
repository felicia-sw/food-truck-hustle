# Food Truck Hustle: Cooking, Food Safety & Lighting (Person 2)

Script ada di `Scripts/Cooking/`, `Scripts/Safety/`, `Scripts/Environment/`. Namespace: `FoodTruckHustle`.
Semua stasiun memakai kontrak `IInteractable` (`Prompt`, `CanInteract`, `Interact`) dan API animasi yang sudah ada.

## Cara mencoba

1. Menu **Food Truck Hustle → Build Cooking Test Scene**. Ini membuat material makanan (`Materials/Food`),
   prefab makanan (`Prefabs/Food`), data item dan menu (`Data/Items`, `Data/Recipes`), lalu `Scenes/Test_Cooking.unity`
   (salinan `Animation_Test` + semua stasiun). Aman dijalankan ulang.
2. Buka `Test_Cooking`, tekan Play, klik jendela Game, lalu pakai tombol keyboard di panel kiri.

Alur lengkap satu ayam: `1` ayam utuh → tahan `C` (3 potongan) → `F` (2 drumstick + 2 sayap ke fryer) →
`G` (2 boneless ke panci) → `D` celup, `K` kompor nyala → tunggu matang → `D` angkat, `K` matikan →
`A` ke kotak takeout → `P` (ditolak: tangan kotor) → `W` cuci tangan → `P` (Box Combo) → `R` sajikan →
`S` boneless ke kotak → `P` (Box Boneless) → `R`.

## Untuk Person 1 (player & interaksi)

| Komponen | Pakai |
| :--- | :--- |
| `ItemHolder` (dasar semua tempat) | `TryPlace(item)`, `TakeLast()`, `Items`, `CanTake`. Dipakai talenan, keranjang fryer, panci, kotak takeout, kulkas. |
| `FoodItem` | Bahan di dunia: `Data` (ItemData), `State` (FoodState), `Holder`. Prefab punya `BoxCollider` untuk raycast. |
| `CuttingStation` | `Interact` = satu potongan. Boleh dipanggil tiap frame selama tombol ditahan (hold). |
| `FryerStation` / `StoveStation` | `Interact` = celup/angkat keranjang, nyala/mati kompor. |
| `AssemblyStation` | `Interact` = tutup kemasan bila isi cocok menu. |
| `FridgeStorage` | `Interact` = buka/tutup pintu. Taruh bahan hasil bongkar kardus dengan `TryPlace` (pintu harus terbuka). |
| `SinkStation` | `Interact` = cuci tangan 3 detik. |
| `ClutterItem` | Pasang di kardus `PRP-02`: dihitung sampah selama kardus terbongkar. Hancurkan/nonaktifkan saat dibuang. |

## Untuk Person 3 (order, GameManager, HUD)

- `GameEvents.FoodPrepared(ItemData, FoodState)`: kemasan selesai. `ItemData` = `MenuRecipe.packagedItem`
  (`Item_Box_Combo`, `Item_Box_Drumstick`, `Item_Box_Wings`, `Item_Box_Boneless`).
- `AssemblyStation.TakePackedMeal()`: serahkan kemasan ke pelanggan (kembalikan `MenuRecipe`, kotak dikosongkan).
- `GameEvents.HygieneChanged(delta)`: negatif = penalti. Sumber: gosong (−5), basi (−10), tangan kotor saat
  mengemas (−5), kardus menumpuk (−2 per kardus lebih tiap 10 detik); cuci tangan saat kotor +1.
- `GameEvents.TimeOfDayChanged(t)`: 0 = siang, 1 = sore/akhir hari (`DayNightCycle` berhenti sendiri di 1).
  `DayNightCycle.Restart()` untuk hari baru.
- `KitchenOpenings.OpenForBusiness()` / `CloseForBusiness()`: shutter loket + kaca ventilasi (state `Open` / `DayEnd`).
- `KitchenFeedback.Message(string)`: pesan singkat untuk HUD ("Tangan kotor! ...").
- `HandHygiene.Dirty`: untuk ikon tangan di HUD.

## Aturan food safety

- Bahan dengan `ItemData.needsFridge` basi setelah 90 detik total di luar kulkas (waktu di kulkas/di penggorengan tidak dihitung).
  Peringatan "hampir basi" muncul 30 detik sebelumnya.
- Memotong ayam mentah membuat tangan kotor; mengemas dengan tangan kotor ditolak sampai cuci tangan.
- Waktu matang: boneless 5 detik, sayap 7 detik, drumstick 9 detik. Gosong 8 detik setelah matang, jadi keranjang
  campur (drumstick + sayap + boneless) masih aman diangkat 4 detik setelah drumstick matang.
- Bar masak di atas keranjang/panci: `MASAK...` mengikuti potongan paling lambat, `ANGKAT!` saat semua matang,
  `ANGKAT SEKARANG!` / `HAMPIR GOSONG!` saat potongan tercepat mendekati gosong.
- Masak terlalu lama → gosong + asap hitam; gosong/basi tidak bisa dikemas, harus dibuang.
- Tingkat matang: mentah → setengah matang (tekstur `HalfCooked`) → matang (`GoldenCrispy`) → gosong (`Burnt`).

## Lighting

- `DayNightCycle`: matahari turun, oranye, dan redup dari siang ke sore (default 300 detik per hari).
- `CabinLights`: lampu LED dan neon plafon menyala saat sore (`t ≥ 0.55`); neon berkedip saat menyala dan sesekali.
  `brightness` (default 0.4) mengecilkan intensitas dari scene agar kabin sore tidak lebih terang dari siang.
- `ExteriorBackdropTint`: tiap kota selalu memakai gambar landmark-nya; gambar jalan umum hanya cadangan.
- Pendar kompor (`StoveStation`) dan lampu dalam kulkas (`LightWhileOpen`) ikut kenop/pintu.
