# 01 · Alur dan sistem

Path `Scripts/…` berarti `Assets/_Game/Scripts/…`. Angka setelah titik dua adalah nomor baris.

## Urutan scene

```mermaid
flowchart TD
  M[01_MainMenu] -->|Mulai baru| P1[Prologue]
  P1 --> P2[Prologue Keluar Mobil] --> T[Tutorial]
  T --> K1[Masuk Kelas] --> K2[Perkenalan] --> K3[Tanya Sikka] --> K4[Istirahat] --> K5[Pulang Bersama]
  K5 --> L1[Level01]
  L1 -->|ringkasan| L2a[Level02_Cutscene Pembukaan]
  L2a --> L2b[Level02_bagian1] --> L2c[Cutscene Aji vs Memet] --> L2d[Level02_bagian2]
  L2d -->|ringkasan| L3a[Cutscene Pulang sekolah] --> L3b[Level03 MemetHouse] --> L3c[level03_Hp] --> L3d[level03_Hp_Aji]
  L3d -->|ringkasan bagian 1| L3e[level03_Bagian02]
  L3e -->|ringkasan bagian 2| L4a[Level04_PanggilanBK]
  L4a --> L4b[Cutscene Level04_RuangBK] --> L4c[Level04_RuangBK] --> L4d[Cutscene Level04_RuangBK Ending]
  L4d -->|tanpa ringkasan| E[Epilog] --> M
```

- K1, K3, K4, dan K5 memakai satu scene, `Cutscene perkenalan kelas`, dengan Timeline berbeda (`Prologue/PrologueCinematics.cs`).
- `BekalCutscene` dan `BekalKembali` dimuat di atas Level01, `Level02_Cutscene Perpustakaan` di atas Level02_bagian1.
- Semua scene di atas aktif di Build Settings. `Level04.unity` lama **tidak** ikut build.

`Core/ChapterSceneFlow.cs` menerjemahkan nama lama ke scene sekarang (`Resolve`, baris 54): `Level02` → Level02_bagian1, `Level03` → Cutscene Pulang sekolah, `Level04` → Level04_PanggilanBK, `Level05` → Epilog.

## Simpan dan lanjut

Berkas ada di `Application.persistentDataPath`.

| Berkas | Isi | Kode |
|---|---|---|
| `unseen-campaign-final-v1.json` (+ `.bak`) | Chapter aktif, chapter terbuka, penanda langkah | `Campaign/CampaignCheckpoint.cs` |
| `unseen-level01-day-two.json` | Langkah, barang, dan posisi Level 1 | `Save/LevelOneCheckpoint.cs` |
| `unseen-level02-trial1.json` | Progres perpustakaan Level 2 | `Save/LevelOneCheckpoint.cs:63` |
| `savegame_prd11.json` | Sistem lama, kini hanya menyimpan penanda prolog | `SaveManager` |

Menekan **Lanjutkan** atau memilih chapter yang belum selesai membuka scene ini (`ResumeScene`, `ChapterSceneFlow.cs:62`):

| Chapter | Kondisi | Dibuka |
|---|---|---|
| Prolog | dari menu utama | selalu Tutorial (`UI/MainMenuFlow.cs:92`) |
| Prolog | dari pilih chapter | bagian terakhir yang tersimpan (`prologuePart`) |
| 1 | belum lapor, ada progres | Level01 di langkah terakhir |
| 2 | sudah di perpustakaan | Level02_bagian1 di progres terakhir |
| 2 | sudah sampai duel | Level02_bagian2, duel dari awal |
| 3 | bagian 1 selesai (`L03/part1`) | level03_Bagian02, di tahap terakhir (`L03/part2/...`) |
| 3 | selain itu | Cutscene Pulang sekolah |
| 4 | `L04/conversation` | Cutscene Level04_RuangBK Ending |
| 4 | `L04/office` | Cutscene Level04_RuangBK |
| 4 | `L04/reported` | Level04_PanggilanBK, langsung dari Memet bertemu Raka |
| 4 | selain itu | Level04_PanggilanBK dari awal |
| 5 | | Epilog dari awal |

Mengulang chapter lama tetap mempertahankan akses ke semua chapter yang sudah terbuka. Saat pemain berpindah lewat menu, `suspendedChapterMask` menandai bagian yang ditinggalkan. Memilih **Lanjutkan** mengaktifkan kembali bagian itu beserta checkpoint-nya. **Mulai ulang** mereset bagian yang dipilih. Jika bagian berikutnya masih punya checkpoint, tombol lanjut di ringkasan akan membukanya.

Level 1, Level 2 dan kedua bagian Level 3 menyimpan penyelesaian sebelum menampilkan ringkasan. Save lama Level 1 yang masih berada di langkah 7/7 dapat dibuka lewat **Lanjutkan** untuk memulihkan ringkasan dan membuka Level 2. Jika penyimpanan gagal, tombol ringkasan mencoba lagi.

## Status game dan jeda

Status ada di `Core/GameState.cs`: Boot, Loading, MainMenu, Playing, Dialogue, Quest, Cinematic, QTE, Quiz, Result, Paused, GameOver.

Menu jeda (`UI/PauseMenuUI.cs:91`):

| Boleh jeda | Tidak boleh |
|---|---|
| Playing, Quest (kartu kata dan HP) | Dialogue |
| Cutscene Timeline lebih dari 6 detik | Loading, MainMenu, Result, kartu judul chapter |
| QTE duel Level 2, chat HP Aji | Adegan kamera tanpa Timeline, kecuali tangisan Memet di Level 4 |

- Level01 dan Level02_bagian1 mengatur jeda sendiri lewat `LevelOneDirector` yang aktif (baris 69).
- **Ulangi** di menu jeda memutar ulang cutscene yang sedang berjalan, atau memuat ulang scene.
- Di Level 3 dan 4, `questLevel01` lama ada di bawah `[99] LEGACY_ARCHIVE` yang mati. Tidak mengganggu jeda.

## Melewati cutscene

`Cinematics/CutsceneControls.cs`: tahan tombol bicara 0,8 detik. Cutscene melompat ke 0,06 detik sebelum akhir, lalu scene pemiliknya melanjutkan seperti biasa. Pembukaan Level 4 punya tombol lewati sendiri (`Events/Level04Opening.cs:156`), yang juga bisa diklik.

## Kontrol

| Aksi | Keyboard | Gamepad |
|---|---|---|
| Gerak / lihat | WASD / mouse | Stik kiri / kanan |
| Lompat / lari | Spasi / Shift | Y / RB |
| Interaksi benda | E | X |
| Bicara, lanjut dialog, lewati | E | A |
| Jeda | Esc | Start |
| Duel Level 2 | J K I L | X A Y B |
| Lepas dari cengkeraman | Spasi | A |

## Papan kartu kata

`UI/QuestKataUIController.cs`, data di `Dialogue/WordCardData.cs`. Pemain mengisi tiga kotak lalu menekan **Ucapkan**.

| Mode | Dipakai di | Waktu dan nyawa | Kalah |
|---|---|---|---|
| `OpenPuzzle` (382) | Level 1, Level 3 | 75 detik, 3 hati | Ya |
| `OpenCaption` (392) | HP Memet, Level 3 | 75 detik, 3 hati | Ya |
| `OpenUntimedPuzzle` (386) | cadangan | Tidak ada | Tidak |
| `OpenGuidedResponse` (390) | **Level 4** | Tanpa waktu, 3 kesempatan di meter tekanan | Gagal lunak |

- Jawaban salah mengurangi 1 hati, dan pemain harus mengganti kartu sebelum bisa mengirim lagi.
- Setelah 1 kesalahan, petunjuk langsung menyebut jawaban benar untuk kotak pertama yang salah (`WordCardData.cs:48`).
- Waktu berhenti saat game dijeda atau kehilangan fokus.

## Layar gagal

`UI/GameOverUIController.cs`, tombol **Coba Lagi** dan **Menu Utama**.

| Judul | Pemicu |
|---|---|
| Waktu habis! | Waktu kartu atau Pilih Respons habis |
| Kesempatan habis! | Hati atau nyawa habis |
| Memet menyusul Aji! | Tertangkap di Level 1 |

## Suara

Semua Timeline berdialog sudah punya trek `Voice Over`, **kecuali Epilog**. Suara di luar Timeline ada di `Resources/Voice/`:

| Folder | Dipakai di |
|---|---|
| `Level01Chase` (4) | Teriakan saat dikejar |
| `Level02Library` (6) | Selingan perpustakaan |
| `Level02Duel` (1) | Fatimah di pintu |
| `MemetHome` | Rumah Memet |
| `Level03Phone` | Suara batin di dua HP |
| `Level03PartTwo` | Dialog Level 3 bagian 2 |
| `Level04Corridor` (11) | Jalan ke ruang BK |
| `Level04Breakdown` (6) | Tangisan Memet. Lama tiap kalimat mengikuti panjang rekamannya |

Nama berkas berpola `NN-Pembicara`. Kalau urutan dialog berubah, nomor suaranya harus ikut disesuaikan. Dialog Level 4 di kantor guru dan tanya jawab BK tidak bersuara.

## Yang tidak dipakai

| Apa | Catatan |
|---|---|
| `Level04.unity`, `CampaignChapterDirector`, data `CampaignPRD` | Alur kampanye lama |
| `Ruang BK - Ending.playable` | Penutup BK lama, masih menyebut "PAK BENI" |
| `RevealSikkaBeforeApology()` di `Level04SchoolDirector.cs:253` | Sinyalnya tidak dipasang di Timeline mana pun |
| `Campaign/LevelTwoClassroomIntro.cs` | Tidak ada di scene mana pun |
| `LevelOneDirector.cs:715–730` | Cabang pencarian lama Level 1 |
| Wawancara koridor, `LevelOneDayTwoFlow.cs:103–112` | Dimatikan di scene |
| Tahap sebelum Perkenalan di `PrologueFlow.cs:288–294` | Diganti Tutorial |
| `DebugTeleport` | Komponennya mati di semua scene |
| Teks ringkasan Chapter 4, `UI/ChapterOneSummary.cs:45` | Tidak pernah tampil, Level 4 langsung ke Epilog |
