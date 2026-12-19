# Inspeksi cutscene Level 01 sampai epilog

Pemeriksaan mencakup 27 scene di `Assets/_Game/Scenes/Levels/Level_01` sampai `Level_05`, termasuk scene pratinjau dan versi lama. Nama scene di bawah mengikuti nama file di proyek. Epilog memakai `Level05`.

## Jalur yang dimainkan

| Bagian | Urutan dan titik kembali | Hasil pengujian |
| --- | --- | --- |
| 01 | `Level01` → Istirahat (30,5 dtk) → sapaan Bima → `BekalCutscene` (39,6 dtk) → pencarian → `BekalKembali` (18 dtk) → laporan Bu Ratna → ringkasan | Kedua scene tambahan kembali ke Level01. Setelah penyerahan, langkah aktif `report`, chapter aktif 1 dan misi belum selesai. |
| 02 | `Level02_Cutscene Pembukaan` (98,2 dtk) → `Level02_bagian1` → `Level02_Cutscene Perpustakaan` (60,6 dtk) → bagian 1 → `Level02_Cutscene Aji vs Memet` → `Level02_bagian2` | Ketiga transisi diuji di Play Mode. Duel mengambil alih pada detik 45,52 dari 53,6 detik agar interaksi terjadi di gameplay. Tujuan sesudah laporan adalah `Cutscene Pulang sekolah`. |
| 03 | `Cutscene Pulang sekolah` (172,2 dtk) → `Level03 MemetHouse` → `level03_Hp` → `level03_Hp_Aji` → `level03_Bagian02` | Uji pembuka mencapai rumah dan misi tas. Tujuan HP diperiksa dari kode. Uji akhir bagian 2 membuka `Level04_PanggilanBK` dan menyimpan Chapter 04. |
| 04 | `Level04_PanggilanBK` → `Cutscene Level04_RuangBK` (111,6 dtk) → `Level04_RuangBK` → `Cutscene Level04_RuangBK Ending` (249 dtk) → `Level05` | Rute NavMesh ke pintu lengkap. Tiga putaran respons, ledakan emosi, tangisan, dialog Bu Ratna, kilas balik dan penutup berhasil dipicu. Penutup menggunakan Timeline `Ruang BK - Satu Bangku`. |
| Epilog | `Level05` → `CS_L05_IntroKelasAman` → kegiatan sekolah → `CS_L05_Penutup` → tamat → `01_MainMenu` | Jalur NavMesh dari spawn ke 10 titik lengkap. Kedua cutscene dimuat secara aditif. Durasi animasi tersedia hingga 120 detik, perpindahan mengikuti selesainya dialog. |

## Perbaikan dan aset alternatif

- **Level 01**. Saat scene penyerahan dimuat bersama Level01, `ChapterOneClosing` kini menyerahkan kendali ke `LevelOneDayTwoFlow`. Sebelumnya skrip lama menulis `L01/report` sebelum laporan berlangsung.
- **Level 02**. Pilihan Lanjut dengan nama logis `Level02` membuka bagian 1 agar checkpoint bisa menentukan kapan pembuka diputar. Director lama di perpustakaan dengan 11 kamera tak terikat dinonaktifkan. Director `Perpustakaan Membaca` tetap aktif. `Memet Sampai` tersedia di bagian 1. `Chapter02_Istirahat 2`, `CS_L02_AncamanKoridor`, `scene_lvl2/cutscene_lvl2` dan aset `Intro Kelas - Tugas Perpustakaan` berada di luar urutan utama yang diperiksa.
- **Level 03**. `Level03_RumahMemet First Meet`, `Level03_02_RakaBercerita` dan `Level03_02_Penutup` tidak berisi klip. Kamera rumah dijalankan oleh `MemetHomeOpening`. Cerita dan percakapan terakhir Raka memakai presentasi dialog yang tersedia. Tidak ada animasi baru yang ditambahkan ke ketiga aset kosong itu.
- **Level 04**. `TL04_Memet_Masuk_BK` kosong. Adegan berjalan memakai `Level04CorridorWalk` lalu cutscene masuk BK. `Ingatan Memet 3D` berfungsi sebagai pratinjau terpisah. Kilas balik ada dalam penutup BK. `Level04`, `CS_L04_IntakeBK`, `CS_L04_BKMemet` dan aset terpisah `Ruang BK - Ending` adalah versi alternatif. Nama logis `Level04` sekarang menuju panggilan BK. Penutup baru masuk Build Settings tanpa menggeser indeks lama.
- **Epilog**. Kamera kelas dipindah ke dalam ruangan. Posisi aktor di Timeline dipertahankan, karakter memakai pose berdiri dan animasi saat diam. Pak Jaya memakai mesh bertekstur dengan pose berdiri statis. Pak Damar memakai rig Pak Beni yang tersedia di proyek. Keduanya ditempatkan di titik interaksi gameplay. Cutscene kelas dan gerbang berfokus pada murid dan Bu Ratna.

## Batas pemeriksaan

Uji penutup terakhir berakhir di `01_MainMenu` dengan `complete = true`, `activeChapter = 5`, `step = 10` dan loading selesai. Console Unity tidak mencatat error pada uji akhir. Play Mode sudah dihentikan dan ketiga pengalihan lokasi save uji sudah kosong.

Unity Editor dipakai untuk memeriksa scene, referensi prefab dan skrip, binding track, kamera, klip animasi dan audio. Play Mode memakai berkas uji di `Logs`. Beberapa langkah dimulai langsung dari keadaan misi tertentu, posisi pemain dipindahkan ke titik uji dan sejumlah Timeline dimajukan mendekati akhir. Pengujian ini belum mencakup semua pilihan dialog, semua minigame, setiap frame, pemulihan save lama yang telanjur salah, atau build mandiri.
