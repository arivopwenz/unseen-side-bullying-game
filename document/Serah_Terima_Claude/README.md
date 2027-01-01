# Serah terima: The Unseen Side

Untuk siapa pun (termasuk sesi Claude lain) yang melanjutkan perbaikan game ini. Disusun 31 Desember 2026 dari kode, scene, dan aset di folder ini, pada commit `137e26e` ditambah perubahan yang belum di-commit.

**Cara pemeriksaannya:** semua isi dibaca langsung dari berkas C#, scene, Timeline, dan aset. Game **tidak dimainkan** dari awal sampai akhir untuk dokumen ini, karena Unity sedang tidak tersambung. Hal yang masih dugaan ditandai "perlu diuji".

## Isi

| Berkas | Isi |
|---|---|
| [01_Alur_dan_Sistem.md](01_Alur_dan_Sistem.md) | Urutan scene, simpan/lanjut, jeda, input, papan kartu, layar gagal |
| [02_Prolog_sampai_Level3.md](02_Prolog_sampai_Level3.md) | Langkah demi langkah Prolog, Level 1, 2, 3 |
| [03_Level4_dan_Epilog.md](03_Level4_dan_Epilog.md) | **Bedah lengkap Level 4**, lalu Epilog |
| [04_Menang_dan_Kalah.md](04_Menang_dan_Kalah.md) | Semua syarat menang, kalah, dan titik ulang dalam satu tabel |
| [05_Naskah_Dialog_Lengkap.md](05_Naskah_Dialog_Lengkap.md) | Semua dialog dan teks layar, lengkap dengan sumbernya |
| [06_Masalah_dan_Rencana.md](06_Masalah_dan_Rencana.md) | Daftar masalah berurutan prioritas, dengan saran perbaikan |

## Lima hal terpenting

1. **Level 4 hanya punya gagal lunak, dan itu disengaja.** Tiga ejekan lolos atau tiga jawaban salah di ruang BK membuat Bu Ratna memberi jeda, lalu putaran diulang. Jangan pasang layar gagal tanpa bertanya ke pemilik proyek.
2. **Nomor 1 sampai 8 di [06](06_Masalah_dan_Rencana.md) sudah dikerjakan pada 1 Januari 2027** dan belum di-commit: titik simpan, quest tarik foto, tangisan, dialog, dan gagal lunak Level 4.
3. **Epilog belum punya suara dialog.** Ada 23 kalimat, tetapi trek suaranya hanya berisi efek.
4. **Level 3 bagian 2 tidak punya titik simpan**, dan progresnya hilang kalau game ditutup di layar ringkasan.
5. **Banyak kode dan komponen lama masih tersimpan.** Cek daftar "tidak dipakai" di [01](01_Alur_dan_Sistem.md#yang-tidak-dipakai) sebelum mengubah sesuatu.

## Aturan kerja di proyek ini

- Unity **6000.6.3f1**, URP. Ubah scene dan prefab lewat editor Unity atau MCP Unity, jangan menyunting YAML `.unity`/`.prefab` dengan tangan (`.agents/AGENTS.md`).
- Jangan sentuh `Scenes/Backups` dan `_Recovery`.
- `README.md` di folder utama **sudah usang** (masih PRD 1.1 dengan 15 misi). Pakai dokumen ini.
- **Suara hanya untuk cutscene Timeline.** Dialog gameplay biasa sengaja tanpa suara. Pengecualian yang sudah ada tercatat di [01](01_Alur_dan_Sistem.md#suara). Pastikan cakupan dengan pemilik proyek sebelum memakai kredit suara.
- **SSAO: jangan pakai Blue Noise**, hasilnya bintik di wajah karakter. Yang dipakai: Interleaved Gradient, Samples Low, Blur High, Intensity 0,5, Radius 0,5.
- Pemilik proyek berbahasa Indonesia santai, dan ingin perubahan visual berlaku di **semua** scene, bukan sebagian.
- Commit dan push hanya kalau diminta.

## Pekerjaan yang belum di-commit

Cek dengan `git status`. Semua ini disengaja, jangan di-reset.

**Visual (dari sesi Claude sebelumnya)**

| Bagian | Berkas utama |
|---|---|
| Bangunan sekolah baru | `Art/Environment/BangunanSekolah/`, `Scripts/Sekolah/`, `Scripts/Editor/BangunanSekolah*.cs` |
| Pohon, tabebuya, bugenvil, daun gugur | `Art/Environment/PohonKota/`, `Scripts/Vegetasi/`, `Scripts/Editor/PohonKota*.cs` |
| Gedung dan ruko kota | `Art/Environment/GedungKota/`, `Scripts/Editor/GedungKota*.cs` |
| Atmosfer dan kabut | `Art/Atmosfer/`, `Scripts/Atmosfer/`, `Scripts/Editor/AtmosferKotaPasang.cs` |
| Prefab dan scene | `Prefabs/Environment/AreaSekolah.prefab`, `Outer_Environment.prefab`, hampir semua scene |
| Kualitas gambar | `Assets/Settings/*`, `Core/StoryGraphics.cs` (Rendah/Sedang/Tinggi), `Core/DistanceRenderCuller.cs` |

**Kualitas grafis.** Tiap pilihan di menu Pengaturan adalah Quality Level dengan nama yang sama, dan setelannya ada di aset URP-nya. Ubah asetnya, bukan kodenya. Jangan hapus atau ganti nama Quality Level itu, karena `StoryGraphics` mencarinya lewat nama.

| | Rendah | Sedang | Tinggi |
|---|---|---|---|
| Aset di `Assets/Settings` | `Rendah_RPAsset` | `Sedang_RPAsset` | `PC_RPAsset` |
| Skala render | 0,7 | 0,85 | 1 |
| MSAA | mati | 2x | 4x |
| SSAO | mati (`Rendah_Renderer`) | nyala | nyala |
| Bayangan | 2048, 2 lapis, 70 m, halus rendah | 2048, 2 lapis, 70 m, halus sedang | 4096, 4 lapis, 90 m, halus tinggi |
| Waktu render Level 1, 1080p, AMD Radeon bawaan Ryzen 5 5500U | 17 ms | 31 ms | 46 ms |

Semua tingkat dibatasi 60 fps. Bawaannya Rendah. Angka waktu diukur di editor, 1 Januari 2027. Perubahan di `PC_Renderer` perlu disalin juga ke `Rendah_Renderer`.

Bangunan sekolah dibuat ulang lewat menu **Unseen Side > Bangunan Sekolah**: `1 Buat material`, lalu `2 Terapkan ke prefab AreaSekolah`. Objek hasil skrip berawalan `DS_`. Sembilan scene memakai salinan sekolah yang terlepas dari prefab, jadi harus diterapkan sendiri dengan `TerapkanScene(path, bangunUlang)` di `BangunanSekolahAuthoring.cs`: 01_MainMenu, Epilog, CS_L02_AncamanKoridor, Chapter02_Istirahat 2, Level04_RuangBK, CS_L04_BKMemet, CS_L04_IntakeBK, Cutscene Level04_RuangBK, dan Cutscene Level04_RuangBK Ending.

**Milik pemilik proyek:** `Level03*.cs`, `MemetHomePrototype.cs`, folder suara `Level03PartTwo`, `Level03Phone`, `MemetHome`, dan `document/Backup-Voice/`.

Kalau melanjutkan di komputer lain, semua ini harus di-commit dan di-push dulu. Tanpa itu, akun Claude yang lain tidak akan melihatnya.

## Kalimat pembuka untuk akun Claude yang baru

> Baca `document/Serah_Terima_Claude/README.md`, lalu `03_Level4_dan_Epilog.md` dan `06_Masalah_dan_Rencana.md`. Lanjutkan perbaikan mulai dari prioritas 1. Cek nomor baris di kode sebelum mengubah, dan jangan reset perubahan yang belum di-commit.

Setelah mengubah dialog, perbarui naskahnya dari folder utama proyek:

```powershell
python document/Serah_Terima_Claude/alat/buat_naskah.py
```

Skrip itu memakai nomor baris untuk menandai beberapa pembicara (`SIAPA` dan `LABEL`). Sesuaikan kalau baris kodenya bergeser.
