# Food Truck Hustle — Person 3 Reference: Ekonomi IDR, Storyline Althaf, UN SDG 3/8/12 & Final Build

Dokumen panduan presentasi akademik dan export final build untuk **Person 3** — sudah disinkronkan 100% dengan revisi **Ekonomi Rupiah (IDR)**, **Storyline "Tantangan 5 Hari Althaf"**, **Prolog 4-Beat**, dan **3-Tier Victory Ending** di Unity 6 (`6000.6.10f1`, URP `17.6.0`).

---

## 1. Angka Balancing Ekonomi Final — Rupiah (IDR)

- **Modal Awal:** `Rp600.000` (dari Mama)
- **Target Kemenangan:** `Rp1.500.000` (resmi jadi **Jutawan Muda KFC**)
- **Batas Waktu (Deadline):** `5 Hari` (`maxDays = 5`)
- **Dana Darurat UMKM:** `+Rp75.000` otomatis aktif jika kas `< Rp66.000` **dan** kulkas kosong (mencegah *soft-lock* agar selalu bisa beli minimal 1 Kardus S)

### Harga Bahan Baku Supplier HP (1 Ayam = 2 Drumstick + 2 Sayap + 2 Boneless)
| Paket Supplier | Harga | Isi | Modal / Ekor Ayam |
| :--- | :---: | :---: | :---: |
| **Kardus Kecil (S)** | `Rp66.000` | 2 ekor ayam | `Rp33.000` / ekor |
| **Kardus Sedang (M)** | `Rp120.000` | 4 ekor ayam | `Rp30.000` / ekor |
| **Kardus Besar (L)** | `Rp168.000` | 6 ekor ayam | `Rp28.000` / ekor |

### Harga Jual Menu, Bonus Saus, Tip & 4 Upgrade
| Asset / Script | Nilai Final (IDR) | Keterangan Balancing |
| :--- | :---: | :--- |
| `Item_Box_Drumstick.asset` | **`Rp30.000`** | 2 Drumstick — menu ramah kantong Yogyakarta |
| `Item_Box_Wings.asset` | **`Rp33.000`** | 2 Sayap — menu favorit Bandung |
| `Item_Box_Boneless.asset` | **`Rp42.000`** | 2 Boneless — margin tinggi kompensasi tempo ketat Jakarta |
| `Item_Box_Combo.asset` | **`Rp85.000`** | 2 Drumstick + 2 Sayap + 2 Boneless (diskon paket wajar vs `Rp105.000` satuan) |
| **Bonus Saus Opsional** | **`+Rp5.000` / `+Rp5.000` / `+Rp8.000`** | Yangnyeom (`+Rp5rb`), Soy Garlic (`+Rp5rb`), Honey Butter (`+Rp8rb`) |
| **Tip Layanan Cepat** | **`Rp6.000 × tipMultiplier`** | Rentang `Rp5.100` (Yogya) s.d. `Rp7.800` (Jakarta) |
| **Tip Truk Bersih** | **`+Rp3.000` dasar / `+Rp8.000` (Eksterior Bersih)** | Ekstra `+Rp5.000/order` setelah membeli upgrade Eksterior Bersih |
| **Sepatu Koki** | **`Rp135.000`** | Permanen, `+25%` kecepatan gerak |
| **Penjepit Panjang** | **`Rp150.000`** | Permanen, jangkauan interaksi `3,5m` |
| **Eksterior Bersih** | **`Rp165.000`** | Permanen, `+Rp5.000` tip bersih/order & `+15` hygiene |
| **Deep Sanitizer** | **`Rp100.000`** | Berulang, `+25` hygiene dapur |

### Parameter 4 Kota (`LocationData.cs`)
| Kota | Sewa / Hari | Kesabaran | Cap Pembeli / Hari | Interval Spawn | Tip Mult | Bobot 4 Menu (Drum / Sayap / Boneless / Combo) |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: |
| **Yogyakarta** | `Gratis (Rp0)` | `1.20x` | `7` | `32 dtk` | `0.85x` | **50%** / 20% / 15% / 15% |
| **Bandung** | `Rp35.000` | `1.10x` | `9` | `25 dtk` | `1.00x` | 15% / **50%** / 20% / 15% |
| **Jakarta** | `Rp65.000` | `0.85x` | `12` | `18 dtk` | `1.30x` | 15% / 15% / **50%** / 20% |
| **Surabaya** | `Rp95.000` | `0.95x` | `11` | `20 dtk` | `1.25x` | 15% / 15% / 15% / **55%** |

---

## 2. Storyline "Tantangan 5 Hari Althaf" & 3-Tier Ending

- **Premis & Prolog 4-Beat (bisa di-skip):** Althaf yang hobi makan *Korean Fried Chicken* menemukan resep rahasia super (*"aha moment"*). Mama meminjamkan truk tua keluarga dan modal `Rp600.000` dengan syarat: **dalam 5 hari saldo harus tembus `Rp1.500.000`**, atau truknya dijual Mama. Althaf yang gampang bosan memutuskan keliling 4 kota di Pulau Jawa untuk *tes ombak* sambil mencatat performa di **Riwayat Kota**.
- **Indikator Urgensi:** Countdown `Hari ke-X/5 (Sisa Y Hari)` (Hari 1–3 normal, Hari 4 kuning/oranye, Hari 5 merah berdenyut), chat pagi Mama/Althaf tiap hari, dan pitch BGM naik ke `1.05x` pada jam terakhir (`16:00–17:00`) atau Hari ke-5.
- **3-Tier Victory Ending (`VictoryStoryUI.cs`):**
  - **Tier S — Sultan Korean Fried Chicken:** Menang di **Hari ≤ 3** dan rata-rata **Hygiene ≥ 80%**.
  - **Tier A — Bos Food Truck Jawa:** Menang di **Hari ke-4** (atau Hari ≤ 3 dengan Hygiene `< 80%`).
  - **Tier B — Jutawan Rintisan:** Menang tepat di **Hari ke-5**.
- **Lose Condition (`DayFailedStoryUI.cs`):** Hari ke-5 selesai (`17:00`) dengan saldo `< Rp1.500.000` → truk masuk garasi, pemain bisa **Main Lagi (Hari 1)** dengan reset bersih ke `Rp600.000`.

---

## 3. Kerangka Presentasi Akademik (10 Slide — 10–12 Menit)

1. **Slide 1 — Judul & Hook Naratif:** Visual truk voxel 3D, stack Unity 6 URP, peran tim (Person 1–3), premis **Tantangan 5 Hari Althaf** (`Rp600rb → Rp1,5jt`) di 4 kota Pulau Jawa.
2. **Slide 2 — Urgensi Masalah Dunia Nyata (Data Kredibel):**
   - **Keamanan Pangan:** WHO (data 2021): 866 juta kasus & 1,52 juta kematian/tahun (`$310M` beban ekonomi); Kemenkes RI (s.d. Okt 2025): 119 kejadian / 11.660 kasus keracunan pangan.
   - **UMKM Indonesia:** 99% unit usaha, ~60–61% PDB, ~97% (117 juta) tenaga kerja; 5,28 juta usaha makan-minum (BPS 2024), konsentrasi tertinggi di Pulau Jawa.
   - **Limbah Pangan:** UNEP 2024: 1,05 miliar ton/tahun (28% *food service*); Bappenas: 23–48 juta ton/tahun di Indonesia (rugi Rp213–Rp551 T / 4–5% PDB).
3. **Slide 3 — Arsitektur Grafis 3D & Core Gameplay Loop:** Viewport URP 17.6.0, pencahayaan siang-sore, world-space UI, alur `Prolog 4-Beat → MapSelect → Supplier HP → Masak & Hygiene → Riwayat Kota → 3-Tier Victory / DayFailed`.
4. **Slide 4 — Integrasi SDG 3 (*Good Health and Well-Being*):** Target **3.3** (`HandHygiene`, kontaminasi silang ayam mentah, cuci tangan wastafel, kulkas rantai dingin, Deep Sanitizer, serta syarat **rata-rata Hygiene ≥ 80%** untuk **Tier S**).
5. **Slide 5 — Integrasi SDG 8 (*Decent Work and Economic Growth*):** Target **8.3 / 8.3.1** (literasi arus kas Rupiah, grosir S/M/L, Dana Darurat UMKM `Rp75rb`, keputusan lokasi berbasis data *Riwayat Kota*) & Target **8.2 / 8.2.1** (produktivitas via 4 upgrade alat).
6. **Slide 6 — Integrasi SDG 12 (*Responsible Consumption and Production*):** Target **12.3 / 12.3.1(b)** (manajemen stok kulkas, peringatan 30 detik sebelum basi, penalti basi/gosong, keseimbangan karkas `Box Combo`) & Target **12.5 / 12.5.1** (pengelolaan sampah kardus).
7. **Slide 7 — Mekanik *Discover-Yourself* MapSelect & Validasi Balancing 4 Kota:** *Guided discovery* menyembunyikan bocoran pasar → pemain membaca 6 metrik objektif di pop-up *Riwayat Kota* dan merasakan tangga profit Jogja → Bandung → Jakarta → Surabaya.
8. **Slide 8 — Strategi Audio CC0, Persistensi JSON & Optimasi Build Unity 6:** CC0 (Kenney.nl / Freesound CC0 / OpenGameArt CC0), `Decompress On Load + ADPCM` (SFX), `Streaming + Vorbis` (BGM + pitch tension `1.05x`), `Application.persistentDataPath` (`foodtruck_save.json`).
9. **Slide 9 — Live Demo Standalone Build (3–4 Menit):** Prolog 4-beat (demo Skip) → Peta 3D Jawa & hover *Riwayat Kota* → Masak, cuci tangan, saji `Box Combo` + Saus di Surabaya → tampilkan **3-Tier `VictoryStoryUI`**.
10. **Slide 10 — Refleksi Keterbatasan & Penutup:** Abstraksi biaya operasional (BBM/listrik/minyak ke COGS & sewa), kompresi waktu basi demi ritme 3–5 menit, rencana pengembangan lanjutan.

---

## 4. Antisipasi 7 Pertanyaan Kritis Dosen
1. **Kaitan dengan Computer Graphics?** Grafis 3D bertindak sebagai *visual feedback* sistem ekonomi & SDG: perubahan material/partikel URP untuk matang/gosong/basi, *raycast hover* peta 3D Jawa untuk *Riwayat Kota*, dan model truk 3D berubah saat upgrade Eksterior Bersih.
2. **Bukan sekadar *SDG-washing*?** Memakai *procedural rhetoric*: melanggar SDG 3 (tangan kotor / hygiene `< 80%` menghalangi Tier S), SDG 12 (stok basi membakar modal), atau SDG 8 (diam di Yogya kena *traffic cap* 7) secara matematis menghambat target `Rp1.500.000` dalam 5 hari.
3. **Kenapa memakai format ringkas `Rp600rb` / `Rp1,5jt` di HUD, tapi `Rp600.000` di laporan?** Ergonomi *cognitive load* game *real-time*: format ringkas di HUD 3D cepat dipindai dalam hitungan detik tanpa memenuhi layar, sementara format Rupiah penuh dengan pemisah titik dipakai di HP Supplier, *Riwayat Kota*, dan Struk Rekap agar tetap autentik Indonesia.
4. **Jaminan bebas *soft-lock*?** Simulasi arus kas 5 hari + **Dana Darurat UMKM (`+Rp75.000`)** otomatis aktif saat kas `< Rp66.000` dan kulkas kosong.
5. **Kenapa bocoran kota disembunyikan?** Pedagogi *guided discovery*: Yogyakarta jadi *safe sandbox* (`Rp0`, sabar `1.20x`) dan *Riwayat Kota* otomatis mencatat 6 metrik objektif setiap eksplorasi.
6. **Hak cipta audio & performa RAM?** Kurasi ketat CC0 + `Decompress On Load` (SFX) & `Streaming + Vorbis` (BGM) agar tidak ada lonjakan RAM 10x.
7. **Keterbatasan simulasi?** Biaya BBM/listrik/minyak diabstraksi ke COGS & sewa, durasi basi dikompresi, dan permintaan memakai distribusi bobot tetap per kota tanpa cuaca/elastisitas harga.

---

## 5. Checklist Final Standalone Build (`.exe` / `.app`)
- [ ] **Clean-Slate Launch:** Hapus `foodtruck_save.json` lama, jalankan build di folder terpisah di luar proyek Unity.
- [ ] **Display & Alt+Tab:** Tes `1920×1080` & `1280×720`, `Fullscreen Window`, `Run In Background = False`, Alt+Tab ke slide lalu kembali tanpa kursor nyangkut.
- [ ] **Shader & Visual URP:** Tidak ada material magenta/pink (shader ter-strip) di 4 kota.
- [ ] **Siklus Ekonomi IDR & 3-Tier Ending:** Cek harga menu (`Rp30rb/Rp33rb/Rp42rb/Rp85rb`), saus (`+Rp5rb/+Rp5rb/+Rp8rb`), sewa (`Rp0/Rp35rb/Rp65rb/Rp95rb`), countdown Hari 1–5 (warna kuning H4, merah berdenyut H5, pitch BGM `1.05x`), Prolog + tombol Skip, dan `foodtruck_save.json`.
- [ ] **Contingency Kit Demo:** Siapkan 2 salinan `foodtruck_save.json` (`Save_FreshDay1.json` dan `Save_ReadyForTierS_Day3.json` dengan saldo `Rp1.420.000` + riwayat 3 kota terisi) untuk demo langsung di depan dosen.
