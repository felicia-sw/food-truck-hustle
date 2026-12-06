# Food Truck Hustle — Person 3 Reference: Economy, UN SDG 3/8/12, Audio & Final Build

Dokumen ringkasan operasional dari riset finalisasi Person 3 untuk presentasi dosen dan export final build Unity 6 (`6000.6.10f1`, URP `17.6.0`).

---

## 1. Angka Balancing Ekonomi Final (Target `$500` dalam 3–5 Hari)

### Harga Menu & Bonus Saus
| Asset / Script | Nilai Lama | Nilai Final | Efek Balancing |
| :--- | :---: | :---: | :--- |
| `Item_Box_Drumstick.asset` | `$15` | **`$10`** | Margin 66,7% (Kardus M); menahan inflasi kas Hari 1–2 |
| `Item_Box_Wings.asset` | `$16` | **`$11`** | Margin 69,7% (Kardus M); insentif naik ke Bandung |
| `Item_Box_Boneless.asset` | `$18` | **`$14`** | Margin 76,2% (Kardus M); kompensasi tempo ketat Jakarta |
| `Item_Box_Combo.asset` | `$25` | **`$29`** | Diskon paket wajar 17,1% vs `$35` satuan; GP `$19/order` (2,28x satuan) |
| `SauceUtility.GetBonusPrice` | `+$3 / +$3 / +$4` | **`+$2 / +$2 / +$3`** | Yangnyeom `+$2`, Soy Garlic `+$2`, Honey Butter `+$3` |
| `OrderManager` Tips | Fast `$4` / Clean `$3` | **Fast `$2` / Clean `$2` × `tipMultiplier`** | Skala per kota (`0.85x`–`1.30x`); balik modal Eksterior Bersih `< 3` hari |

### Parameter 4 Kota (`LocationData.cs`)
| Kota | Sewa | Kesabaran | Traffic Cap / Hari | Spawn Interval | Tip Mult | Bobot Menu Favorit |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: |
| **Yogyakarta** | `$0` | `1.20x` | `7` | `32 dtk` | `0.85x` | `50%` Box Drumstick (`$10`) |
| **Bandung** | `$12` | `1.10x` | `9` | `25 dtk` | `1.00x` | `50%` Box Sayap (`$11`) |
| **Jakarta** | `$22` | `0.85x` | `12` | `18 dtk` | `1.30x` | `50%` Box Boneless (`$14`) |
| **Surabaya** | `$32` | `0.95x` | `11` | `20 dtk` | `1.25x` | `55%` Box Combo (`$29`) |

**Pacing Target Tervalidasi:** Optimal menang **Hari ke-3**, Menengah **Hari ke-4**, Pemula **Hari ke-5–6**.

---

## 2. Kerangka Presentasi Akademik (10 Slide — 10–12 Menit)

1. **Slide 1 — Judul & Hook Naratif:** Visual truk voxel 3D, stack Unity 6 URP, peran tim (Person 1–3), premis mengumpulkan `$500` biaya berobat Ibu di 4 kota Jawa dalam 3–5 hari.
2. **Slide 2 — Urgensi Masalah Dunia Nyata (Data Kredibel):**
   - **Keamanan Pangan:** WHO (data 2021): 866 juta kasus & 1,52 juta kematian/tahun (`$310M` beban ekonomi); Kemenkes RI (s.d. Okt 2025): 119 kejadian / 11.660 kasus keracunan pangan.
   - **UMKM Indonesia:** 99% unit usaha, ~60–61% PDB, ~97% (117 juta) tenaga kerja; 5,28 juta usaha makan-minum (BPS 2024), terbanyak di Pulau Jawa.
   - **Limbah Pangan:** UNEP 2024: 1,05 miliar ton/tahun (28% *food service*); Bappenas: 23–48 juta ton/tahun di Indonesia (rugi Rp213–Rp551 T / 4–5% PDB).
3. **Slide 3 — Arsitektur Grafis 3D & Core Gameplay Loop:** Viewport URP 17.6.0, pencahayaan siang-sore, world-space UI, alur `MapSelect → Supplier HP → Masak & Hygiene → Riwayat Kota → Victory ($500) / DayFailed`.
4. **Slide 4 — Integrasi SDG 3 (*Good Health & Well-Being*):** Target **3.3** (`HandHygiene`, kontaminasi silang ayam mentah, cuci tangan wastafel, kulkas rantai dingin, Deep Sanitizer) & Target **3.8 / 3.8.2** (premis biaya berobat Ibu `$500`).
5. **Slide 5 — Integrasi SDG 8 (*Decent Work & Economic Growth*):** Target **8.3 / 8.3.1** (arus kas, grosir S/M/L, Dana Darurat UMKM `$25`, keputusan lokasi berbasis data *Riwayat Kota*) & Target **8.2 / 8.2.1** (produktivitas via upgrade alat).
6. **Slide 6 — Integrasi SDG 12 (*Responsible Consumption & Production*):** Target **12.3 / 12.3.1(b)** (manajemen kulkas, peringatan 30 detik sebelum basi, penalti basi/gosong, keseimbangan karkas Box Combo) & Target **12.5 / 12.5.1** (kelola sampah kardus).
7. **Slide 7 — Mekanik *Discover-Yourself* MapSelect & Validasi Balancing 4 Kota:** *Guided discovery* menyembunyikan bocoran pasar → pemain membaca 6 metrik objektif di pop-up *Riwayat Kota*.
8. **Slide 8 — Strategi Audio CC0, Persistensi JSON & Optimasi Build Unity 6:** CC0 (Kenney.nl / Freesound CC0 / OpenGameArt CC0), `Decompress On Load + ADPCM` untuk SFX, `Streaming + Vorbis` untuk BGM, `Application.persistentDataPath` (`foodtruck_save.json`).
9. **Slide 9 — Live Demo Standalone Build (3–4 Menit):** 1 mnt Peta 3D & *Riwayat Kota* → 2 mnt Masak, cuci tangan, peringatan basi, saji Box Combo di Surabaya → 30 dtk `VictoryStoryUI`.
10. **Slide 10 — Refleksi Keterbatasan & Penutup:** Abstraksi biaya operasional (BBM/listrik/minyak ke COGS & sewa), kompresi waktu basi demi ritme 3–5 menit, rencana pengembangan lanjutan.

---

## 3. Antisipasi 7 Pertanyaan Kritis Dosen
1. **Kaitan dengan Computer Graphics?** Grafis 3D bertindak sebagai *visual feedback* sistem ekonomi & SDG: perubahan material/partikel URP untuk matang/gosong/basi, *raycast hover* peta 3D Jawa untuk *Riwayat Kota*, dan model truk 3D berubah saat upgrade Eksterior Bersih.
2. **Bukan sekadar *SDG-washing*?** Memakai *procedural rhetoric*: melanggar SDG 3 (tangan kotor), SDG 12 (stok basi), atau SDG 8 (diam di Yogya kena *traffic cap* 7) secara matematis menggagalkan target `$500`.
3. **Kenapa pakai `$` padahal di Pulau Jawa?** Ergonomi *cognitive load* game *real-time* — angka bulat 2 digit (`$10`, `$29`, `$500`) jauh lebih cepat dipindai dibanding `Rp150.000` / `Rp5.000.000`.
4. **Jaminan bebas *soft-lock*?** Simulasi arus kas diskrit 5 hari + **Dana Darurat UMKM (`+$25`)** otomatis aktif saat kas `< $22` & kulkas kosong.
5. **Kenapa bocoran kota disembunyikan?** Pedagogi *guided discovery*: Yogyakarta jadi *safe sandbox* (`$0`, sabar `1.20x`) dan *Riwayat Kota* otomatis mencatat 6 metrik objektif setiap eksplorasi.
6. **Hak cipta audio & performa RAM?** Kurasi ketat CC0 + `Decompress On Load` (SFX) & `Streaming + Vorbis` (BGM) agar tidak ada lonjakan RAM 10x.
7. **Keterbatasan simulasi?** Biaya BBM/listrik/minyak diabstraksi ke COGS & sewa, durasi basi dikompresi, dan permintaan memakai probabilitas tetap tanpa cuaca/elastisitas harga.

---

## 4. Checklist Final Standalone Build (`.exe` / `.app`)
- [ ] **Clean-Slate Launch:** Hapus `foodtruck_save.json` lama, jalankan build di folder terpisah di luar proyek Unity.
- [ ] **Display & Alt+Tab:** Tes `1920×1080` & `1280×720`, `Fullscreen Window`, `Run In Background = False`, Alt+Tab ke slide lalu kembali tanpa kursor nyangkut.
- [ ] **Shader & Visual URP:** Tidak ada material magenta/pink (shader ter-strip) di 4 kota.
- [ ] **Siklus Ekonomi & Save/Load:** Cek harga baru (`$10/$11/$14/$29`), saus (`+$2/+$2/+$3`), sewa (`$0/$12/$22/$32`), traffic cap (`7/9/12/11`), tutup & buka ulang build untuk verifikasi `foodtruck_save.json`.
- [ ] **Contingency Kit Demo:** Siapkan 2 salinan `foodtruck_save.json` (`Save_FreshDay1.json` dan `Save_ReadyForVictoryDay3.json` dengan saldo `~$470` + riwayat 3 kota terisi) untuk jaga-jaga saat demo dosen.
