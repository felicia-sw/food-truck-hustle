# Food Truck Hustle: API Animasi (untuk programmer)

Semua animasi dari Blender bisa dipanggil lewat fungsi C# biasa. Tidak perlu Animator Controller.
Setiap fungsi **mengembalikan durasi animasi (detik)**, jadi bisa ditunggu:

```csharp
float t = fridgeDoor.Open();
yield return new WaitForSeconds(t);   // pintu sudah terbuka penuh
```

Namespace: `FoodTruckHustle`. Script ada di `Assets/FoodTruckHustle/Scripts/`.

## Komponen dan fungsinya

| Komponen | Dipasang di objek | Fungsi |
| :--- | :--- | :--- |
| `OpenCloseAnimator` | pintu kulkas `EQP-05_Fridge_Door`, kaca ventilasi, shutter loket, knob kompor, gagang keran, tong sampah `PRP-13_TrashBin_Rig`, kardus `PRP-02_Box_*_Rig`, kotak takeout `KFC-08_Takeout_Rig` | `Open()`, `Close()`, `Toggle()`, `IsOpen` |
| `FryerBasketAnimator` | `EQP-01_Basket_Left` / `_Right` | `Dip()` (turun ke minyak), `LiftShake()` (angkat + goyang) |
| `CustomerAnimator` | `CHR_Rig` di dalam customer | `Walk()`, `IdleWait()` (loop), `Wave()`, `Happy()`, `Angry()` |
| `ChefHandsAnimator` | root tangan first-person | `Pickup()`, `Place()`, `KnifeChop()`, `TongsGrab()`, `BasketLiftShake()`; otomatis kembali ke idle, pisau/capit muncul sendiri |
| `CustomerOutfit` | root customer | `Randomize()`: pilih 1 atasan, 1 bawahan, 1 rambut + warna acak (sementara, sampai ada tekstur) |

Arti `Open()` per objek: kardus = **dibongkar** (lakban lepas, flap terbuka), kotak takeout = kebalikannya
(`Close()` = kotak ditutup), knob kompor = **menyala**, gagang keran = **air dibuka**.

## Efek partikel (otomatis)

Partikel ikut jalan sendiri saat fungsi animasinya dipanggil, jadi programmer **tidak perlu memanggil apa-apa lagi**:

| Panggil | Efek | Prefab (`Prefabs/FX`) |
| :--- | :--- | :--- |
| (selalu) | uap tipis di atas minyak fryer | `FX_Fryer_Steam` |
| `basket.Dip()` | cipratan minyak | `FX_Oil_Splash` |
| `basket.LiftShake()` | tetesan minyak | `FX_Oil_Drip` |
| knob kompor `Open()` / `Close()` | api biru-oranye nyala / padam | `FX_Stove_Flame` |
| pintu kulkas `Open()` | kabut dingin keluar | `FX_Fridge_ColdMist` |
| gagang keran `Open()` / `Close()` | air mengalir / berhenti | `FX_Tap_Water` |

Partikelnya kotak kecil tanpa tekstur supaya cocok dengan gaya voxel. Untuk memasang efek di objek lain, isi slot
**Effects** di `OpenCloseAnimator` (`loopWhileOpen` = jalan terus selama terbuka, `burstOnOpen` = sekali saat dibuka)
atau `FryerBasketAnimator` (`splashOnDip`, `dripOnLift`). Prefab dibuat ulang lewat menu
**Food Truck Hustle → Build Particle Prefabs**.

## Contoh pemakaian

```csharp
using FoodTruckHustle;
using UnityEngine;

public class FryerStation : MonoBehaviour
{
    [SerializeField] FryerBasketAnimator basket;
    [SerializeField] ChefHandsAnimator hands;

    public void PutChickenIn() { hands.Place(); basket.Dip(); }

    public void TakeChickenOut()
    {
        basket.LiftShake();        // 1,38 s
        hands.BasketLiftShake();   // durasi sama, jadi tangan dan keranjang sinkron
    }
}
```

```csharp
// Customer datang: jalan (gerakkan transform sendiri), sampai loket -> lambai -> tunggu
customerAnim.Walk();
// ... setelah sampai:
yield return new WaitForSeconds(customerAnim.Wave());
customerAnim.IdleWait();
// dilayani cepat -> Happy(), terlalu lama -> Angry()
```

## Aturan penting

- **Posisi awal sudah diatur otomatis di `Awake`.** Aman memanggil `Open()` dari `Start()` script lain.
- **Boleh dipencet berkali-kali.** `Close()` saat pintu masih setengah terbuka akan lanjut dari posisi itu, tidak lompat.
- **Objek dengan satu clip saja** (shutter, kaca ventilasi, gagang keran, kardus, takeout): arah sebaliknya memutar clip yang sama secara terbalik.
- **Clip dari FBX dipecah per objek** (`Assets/FoodTruckHustle/Animations/*.anim`) supaya animasi satu objek tidak me-reset objek lain. Kalau FBX diganti, jalankan menu **Food Truck Hustle → Split Animation Clips**. GUID file `.anim` tetap sama, jadi referensi di scene tidak hilang.

## Scene uji

Menu **Food Truck Hustle → Build Animation Test Scene** membuat `Scenes/Animation_Test.unity`:
dapur lengkap, customer di depan loket, tangan chef di pojok kanan bawah, dan panel tombol di kiri untuk
memanggil setiap fungsi di atas. Tekan Play lalu klik tombolnya.

Sudah dites (28 Nov 2026, Unity 6000.6.10f1): 15 objek bergerak semua, keran yang diputar terbalik kembali
tepat ke posisi awal, interupsi buka/tutup tidak lompat, pisau/capit hilang lagi setelah dipakai.
