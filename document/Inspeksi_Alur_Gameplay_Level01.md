# Inspeksi Alur Gameplay Scene `Level01`

**Scene Utama:** `Assets/_Game/Scenes/Levels/Level_01/Level01.unity`  
**Asset Data Aktif:** `Assets/_Game/Data/LevelOnePRD/Level01_HariKedua.asset` (`LevelOneContent`)  
**Quest Aktif:** `L01_SaatnyaBertindak` — *"Saatnya Bertindak"*  
**Tanggal Inspeksi:** 30 November 2026

---

## 1. Ringkasan Arsitektur Scene `Level01`

Saat `Level01.unity` dijalankan, alur gameplay dikendalikan sepenuhnya oleh sistem **Day Two (`IsDayTwo = true`)** pada root GameObject `questLevel01`:

| Komponen | GameObject | Status | Peran Utama |
| :--- | :--- | :--- | :--- |
| `LevelGameplayEntry` | `[GameSystem]/LevelGameplayEntry` | Aktif (`Order -100`) | Memastikan `GameStateManager` ada, `Time.timeScale = 1f`, dan `GameState = Playing` saat scene masuk. |
| `LevelOneDirector` | `questLevel01` | Aktif (`Order 300`) | State machine utama 7 tahap (`Steps[0..6]`), interaksi titik (`LevelOnePoint`), input `E`/`Tab`/`Esc`, checkpoint, modal. |
| `LevelOneDayTwoFlow` | `questLevel01` | Aktif | Mengatur AI Bima (`Bima_Guide`), wawancara koridor, trigger cutscene kantin (`BekalCutscene`), dan mekanik kejaran Memet. |
| `LevelOneIncidentProps` | `questLevel01` | Aktif | Mengatur prop `kotak-makanBima` & `BotolBima`, animasi Bima mengambil bekal, dan posisi Memet/Raka pasca-insiden. |
| `LevelOneBottleGrab` | `questLevel01` | Aktif | Animasi IK tangan Aji saat mengambil `BotolBima` (dan serah terima). |
| `LevelOneView` | `questLevel01` | Aktif | HUD objektif, jarak target, dialog (`PrologueDialogueCanvas`), Kartu Aksi, Kartu Kata (drag-and-drop), Jurnal, dan Menu Jeda. |
| `ChapterOneCampaignBridge` | `questLevel01` | Aktif | Menjembatani kondisi `Complete` menuju scene penutup `CH1_QuestAksiDone`. |
| `PlayerMovement` + `PlayerInputHandler` | `Player` | Aktif | Kontrol gerak Aji (`WASD`/Left Stick, Sprint, Jump) saat `GameState == Playing`. |
| `LevelOneStaging` | `questLevel01` | **Nonaktif** | Mode staging lama (tidak digunakan karena `useExistingFlow = false` dan `IsDayTwo = true`). |
| `StoryChapterSequence` / `GuideController` / `ObjectiveDirector` | `[GameSystem]` / `Bima_Guide` / `Script` | **Nonaktif** | Sistem legacy/lama yang sudah dinonaktifkan di scene. |

---

## 2. Diagram Alur Gameplay `Level01`

```mermaid
flowchart TD
    Start(["Masuk Level01.unity<br/>(Kelas VIII A · Hari Kedua)"]) --> S0

    S0["Step 0 (greet)<br/>Bel istirahat berbunyi.<br/>Sapa Bima di kelas (MeetBima)"]
    S0 -->|"Interaksi E/X + Dialog 3 baris"| S1A

    S1A["Step 1A (incident)<br/>Bima berjalan ke meja & mengambil<br/>kotak makan + botol (PackLunch)"]
    S1A --> S1B

    S1B["Step 1B (incident · Wawancara Koridor)<br/>Bima menunggu di koridor.<br/>Aji bertanya ke Sahrul (1/2) & Nando (2/2)"]
    S1B --> S1C

    S1C["Step 1C (incident · Menuju Kantin)<br/>Ikuti Bima ke titik Canteen.<br/>Auto-trigger saat Aji & Bima tiba"]
    S1C --> Cut1

    Cut1["Cutscene Aditif: BekalCutscene.unity<br/>(Timeline Canteen)<br/>Memet & Raka merebut bekal & botol Bima"]
    Cut1 -->|"Selesai"| CardAksi

    CardAksi["Animasi Kartu Aksi<br/>'Cari dan kembalikan botol dan bekal Bima'"] --> S2

    S2["Step 2 (clue)<br/>Tanya Bima di kantin (BimaCanteen)<br/>Bima: Memet & Raka ke arah taman"]
    S2 -->|"Dialog 3 baris"| S3

    S3["Step 3 (words)<br/>Temui Memet & Raka di taman (SafeWords)<br/>Dialog pembuka -> Puzzle Kartu Kata (WRD_L01_01)"]
    S3 -->|"Gagal (Nyawa 0 / Waktu 40d habis)"| S3
    S3 -->|"Berhasil susun 3 slot"| S4A

    S4A["Step 4A (bottle · Search #1)<br/>Ambil Botol Bima di dekat pohon taman (P3)<br/>Animasi LevelOneBottleGrab"]
    S4A --> ChaseIntro

    ChaseIntro["Mini-Cutscene ChaseIntro<br/>Raka panik -> Memet mulai mengejar Aji!"]
    ChaseIntro --> S4B

    S4B["Step 4B (bottle · Search #2 + Pengejaran)<br/>Hindari Memet (speed 3.8) & ambil<br/>kotak bekal di meja kelas 8B (P5)"]
    S4B -->|"Tertangkap Memet (< 0.85m)"| Caught["Caught(): Reset ke dekat SafeWords<br/>Ulang ambil botol (P3)"]
    Caught --> S4A
    S4B -->|"Ambil bekal di P5"| S5

    S5["Step 5 (return + Pengejaran Cepat)<br/>Memet makin cepat (speed 5.8)!<br/>Bawa botol & bekal kembali ke Bima di kantin (Bench)"]
    S5 -->|"Tertangkap Memet (< 0.85m)"| Caught
    S5 -->|"Interaksi dengan Bima (Bench)"| Closing

    Closing["Load Scene: CH1_QuestAksiDone.unity<br/>(ChapterOneClosing Timeline)"]
    Closing --> Trans["ChapterClosingTransition<br/>'Chapter 1 Complete' -> 'Chapter 02'"]
    Trans --> Next(["Level02.unity"])

    S6["Step 6 (report · Bu Ratna)<br/>Ada di Asset Level01_HariKedua,<br/>tetapi TER-BYPASS oleh Step 5"]
    S5 -. "Tidak tercapai di mode IsDayTwo" .-> S6
```

---

## 3. Rincian Alur Tahap demi Tahap

### Persiapan Awal Scene (`Awake` & `Start`)
1. `LevelGameplayEntry` mengatur `Time.timeScale = 1f` dan `GameState = Playing`.
2. `LevelOneDirector.Start()` memuat checkpoint dari `unseen-level01-day-two.json`.
   - Jika masih di `Step 0` (`greet`), posisi Aji dan Bima dibiarkan di posisi awal kelas (`classroomOpening = true`), sehingga Aji selalu mulai di kelas VIII A menghadap Bima.
   - Jika memuat dari checkpoint `Step >= 1`, posisi Aji (di-sample ke NavMesh) dan posisi Bima dipulihkan.
3. Saat memasuki `Step 0` (`greet`), audio bel sekolah (`Resources/Voice/bell`) diputar di sekitar Bima.

---

### Step 0 — `greet` (Sapa Bima di Dalam Kelas)
- **Target Point:** `MeetBima` (`MeetBima - Bima`, posisi `(28.86, 0.26, 32.14)`, radius `3m`)
- **Aksi:** `Ask` (`TANYA`)
- **Objektif HUD:** *"Hari kedua · Bel istirahat berbunyi. Sapa Bima di dalam kelas."*
- **Perilaku NPC:** Bima diam di tempat dan menoleh mengikuti posisi Aji.
- **Dialog (3 baris):**
  1. `Bima`: *"Ji, bel istirahat udah bunyi. Mau ke kantin bareng?"*
  2. `Aji`: *"Yuk, Bim. Aku ikut."*
  3. `Bima`: *"Sebentar, aku ambil bekal sama botol minumku dulu."*
- **Hasil:** Jurnal mencatat *"Saat bel istirahat hari kedua, Bima mengajak Aji ke kantin."* → lanjut ke **Step 1**.

---

### Step 1 — `incident` (Ambil Bekal, Wawancara Koridor, & Cutscene Kantin)
- **Target Point:** `Canteen` (`Canteen - Kantin`, posisi `(-30.99, 0.05, 20.21)`, radius `3m`)
- **Aksi:** `Observe` (`AMATI`) — terpicu otomatis saat syarat terpenuhi
- **Tahapan Internal di `LevelOneDayTwoFlow`:**
  1. **Fase 1A — Ambil Bekal (`!bimaPackedLunch`):**
     - Objektif: *"Tunggu Bima mengambil bekal dan botolnya, lalu ikuti dia menuju kantin."*
     - Bima berjalan ke `Posisi Bima · Ambil bekal di meja`, menjalankan animasi `LevelOneIncidentProps.PickUp()` (`0.85 detik`), lalu memegang kotak makan & botol (`bimaPackedLunch = true`, disimpan ke checkpoint).
  2. **Fase 1B — Wawancara Siswa Koridor (`corridorInterviews < 2`):**
     - Bima berjalan cepat (`speed >= 4.2`) keluar pintu kelas (otomatis membuka `SwingDoor` terdekat dalam jarak `2.5m`) lalu berhenti menunggu di `interviewWaitPoint` `(12.45, 0.10, 20.90)`.
     - Penanda `GroundMarker` dan `Minimap` otomatis berpindah mengarahkan Aji ke siswa koridor:
       - **Wawancara 1/2 — Sahrul** (`corridorStudents[0]`):
         - Objektif: *"Tanya Sahrul tentang perundungan (0/2). Bima menunggu di koridor."*
         - Pertanyaan Aji: *"Sahrul, kapan ejekan termasuk perundungan?"*
         - Jawaban Sahrul mengenai ejekan berulang terhadap teman yang sulit membela diri.
       - **Wawancara 2/2 — Nando** (`corridorStudents[2]`):
         - Objektif: *"Tanya Nando tentang perundungan (1/2). Bima menunggu di koridor."*
         - Pertanyaan Aji: *"Nando, kalau kita melihatnya, apa yang bisa kita lakukan?"*
         - Jawaban Nando mengenai dampak diam/ikut tertawa serta menemani teman & melapor ke guru.
     - *(Catatan: `corridorStudents[1]` yaitu **Vivi** ada di array Inspector dan teksnya ada di kode, tetapi dilewati oleh logika indeks `corridorInterviews == 0 ? 0 : 2`.)*
  3. **Fase 1C — Escort ke Kantin & Cutscene Insiden (`BekalCutscene.unity`):**
     - Objektif: *"Ikuti Bima menuju kantin."*
     - Bima berjalan menuju `Canteen`; jika jarak Aji dan Bima `> 10m`, Bima berhenti menunggu sambil menoleh ke Aji.
     - Begitu Bima berada dalam `<= 3m` dari `Canteen` dan Aji mencapai jangkauan `Canteen`, `StartIncident()` terpicu **otomatis**:
       - `GameState` berubah ke `Cinematic`, lingkungan sekolah utama (`AreaSekolah`), lampu, collider, stand-in karakter (`Player`, `Bima_Guide`, `Memet`, `Raka`), dan kamera gameplay disembunyikan sementara (NavMesh tetap aktif).
       - Scene `Assets/_Game/Scenes/Levels/Level_01/cutscene/BekalCutscene.unity` dimuat secara **Additive** dan memutar `PlayableDirector` bernama `Timeline Canteen` (`UnscaledGameTime`).
       - Setelah selesai, scene cutscene di-unload, visual gameplay dipulihkan, Memet & Raka dipindahkan ke belakang kantin (`memetBehindCanteen`, `rakaBehindCanteen`), botol dipindahkan ke `bottleRecovery`, dan `FinishIncident(true)` menaikkan progres ke **Step 2**.
       - Jika cutscene gagal dimuat, pemain diberi pesan untuk mendekati penanda kantin dan mencoba lagi.
- **Hasil:** Jurnal mencatat *"Dalam perjalanan ke kantin, Memet merebut bekal Bima dan Raka membawa botol minumnya."* → Animasi **Kartu Aksi** tampil (*"Cari dan kembalikan botol dan bekal Bima"*), lalu masuk **Step 2**.

---

### Step 2 — `clue` (Tanya Bima di Kantin)
- **Target Point:** `BimaCanteen` (`BimaCanteen - Bima di kantin`, posisi `(-30.73, 0.40, 20.34)`, radius `3m`)
- **Aksi:** `Ask` (`TANYA`)
- **Objektif HUD:** *"Tanya Bima di mana ia terakhir melihat Memet."*
- **Perilaku NPC:** Bima di-warp ke dekat `Bench` (`Bench.position + right * 1.4m`) agar menunggu di area kantin.
- **Dialog (3 baris):**
  1. `Aji`: *"Bim, aku bantu cari botolmu. Terakhir kamu lihat Memet ke mana?"*
  2. `Bima`: *"Dia pergi ke taman sama Raka, Ji. Aku tunggu di sini."*
  3. `Aji`: *"Oke. Kita cari di tempat aman, ya."*
- **Hasil:** Lanjut ke **Step 3**.

---

### Step 3 — `words` (Konfrontasi Aman & Puzzle Kartu Kata `WRD_L01_01`)
- **Target Point:** `SafeWords` (`SafeWords - Bicara dari area ramai`, posisi `(-64.54, 0.06, 32.11)`, radius `3m`)
- **Aksi:** `Ask` (`TANYA`)
- **Objektif HUD:** *"Temui Memet dan Raka di taman."*
- **Alur Interaksi (`OpenDayTwoPuzzle`):**
  1. Kamera mengarah ke Memet (`BeginStoryShot`), lalu dialog pembuka (3 baris):
     - `Aji`: *"Met, Rak, tolong kembalikan bekal dan botol Bima."*
     - `Raka`: *"Ah, cuma bercanda, Ji."*
     - `Memet`: *"Memangnya kenapa? Bima sendiri diam saja."*
  2. Animasi **Kartu Kata** tampil (*"Susun nasihat untuk Memet agar ia mengembalikan barang Bima."*).
  3. **Mekanik Puzzle (`LevelOneView.WordAttempt`):**
     - Terdapat **3 Slot** berurutan; tiap kolom memiliki **2 pilihan frasa** (1 benar + 1 pengecoh, posisi atas/bawah diacak) yang harus **di-drag & drop** ke slot tepat di atasnya.
     - **Batas Waktu:** `40 detik` (progress bar berubah hijau → merah).
     - **Nyawa:** `3 nyawa` (salah menaruh frasa mengurangi 1 nyawa).
     - **Daftar Frasa (`WRD_L01_01`):**
       - **Benar (`W1`, `W2`, `W3`):**
         1. *"Memet, Raka, tolong berhenti."*
         2. *"Bayangkan kalau bekal kalian yang diambil."*
         3. *"Yuk, kembalikan barang Bima."*
       - **Pengecoh (`D1`, `D2`, `D3`):**
         1. *"Kalian selalu bikin masalah."*
         2. *"Bima harus urus sendiri."*
         3. *"Simpan saja barangnya."*
     - **Jika Gagal (nyawa habis atau waktu habis):** Tampil pesan gagal dan puzzle diulang dari awal (40 detik, 3 nyawa).
     - **Jika Berhasil:** Dialog penutup:
       - `Aji`: *"Memet, Raka, tolong berhenti. Bayangkan kalau bekal kalian yang diambil. Yuk, kembalikan barang Bima."*
       - `Memet`: *"Aku baru kepikiran gimana rasanya jadi Bima. Maaf, Ji. Botolnya di dekat pohon taman. Bekalnya di meja kelas 8B."*
- **Hasil:** Lanjut ke **Step 4**.

---

### Step 4 — `bottle` (Cari Botol, Pengejaran Memet, & Ambil Kotak Bekal)
- **Mode:** `Searching = true` (`action = Take` di Day Two)
- **Objek Prop:** Kotak makan Bima otomatis diletakkan di `P5` (`P5 - Bekal di meja kelas 8B`).
- **Fase 4A — Ambil Botol (`!bottleTaken`):**
  - **Target Point:** `P3` (`P3 - KotakMakan an Botol Bima`, posisi `(-37.77, 0.78, -29.58)`, radius `1.35m`)
  - **Objektif HUD:** *"Ambil botol Bima di dekat pohon taman."*
  - Saat berinteraksi, `LevelOneBottleGrab.PickUp()` menjalankan animasi tangan Aji mengambil `BotolBima` → `bottleTaken = true`, lalu memutar **Mini-Cutscene `ChaseIntro`**:
    - `Raka`: *"Met!"*
    - Kamera sorot Memet & Raka → `Raka`: *"Met, kalau Bima cerita ke guru gimana?"*
    - Memet berbalik mulai mengejar Aji (`speed = 3.8`) → kamera kembali ke gameplay dengan seruan `Memet`: *"Ji, tunggu dulu!"*.
- **Fase 4B — Ambil Bekal Sambil Dikejar (`bottleTaken && !lunchTaken`):**
  - **Target Point:** `P5` (`P5 - Bekal di meja kelas 8B`, posisi `(7.03, 1.26, 26.68)`, radius `2.2m`)
  - **Objektif HUD:** *"Hindari Memet! Ambil bekal di meja kelas 8B."*
  - **Mekanik Pengejaran (`LevelOneDayTwoFlow.Update`):**
    - `Memet` (`NavMeshAgent`) terus mengejar posisi `Player` selama `!IsModal` dengan kecepatan `3.8` (sebelum bekal diambil).
    - **Kondisi Tertangkap (`distance < 0.85m`):** `director.Caught()` dipanggil:
      - Step di-reset ke `bottle` (`bottleTaken = false`, `lunchTaken = false`).
      - Posisi Aji dipindahkan ke dekat `SafeWords` (`SafeWords + Vector3.right * 2`).
      - Prop & lokasi botol/bekal di-reset, lalu tampil pesan: *"Memet menyusul Aji. Coba lagi dari pohon untuk mengambil botol Bima."*
  - Saat Aji berinteraksi dengan `P5`, kotak bekal menempel ke tangan kiri Aji (`TakeLunch`), `lunchTaken = true`, dan progres naik ke **Step 5**.

---

### Step 5 — `return` (Kembalikan Botol & Bekal ke Bima → Transisi Penutup)
- **Target Point:** `Bench` (`Bench - Bima · Serahkan botol`, posisi `(-30.73, 0.40, 20.34)`, radius `3m`)
- **Aksi:** `Return` (`KEMBALIKAN`)
- **Objektif HUD:** *"Bawa bekal dan botol kembali kepada Bima."*
- **Mekanik Pengejaran Aktif:** Karena `bottleTaken && !returned` dan kini `lunchTaken == true`, kecepatan kejaran Memet **meningkat dari `3.8` menjadi `5.8`**! Jika Aji tertangkap sebelum sampai ke Bima, progres kembali ke `Step 4` (`Caught()`).
- **Saat Aji Berinteraksi dengan Bima (`Bench`):**
  - Pada `LevelOneDirector.Use()` baris 232–240:
    1. `Progress.returned = true` disimpan ke checkpoint.
    2. Langsung memanggil `ChapterSceneFlow.Load("CH1_QuestAksiDone")`!
    3. *(Jika scene gagal dimuat, `returned` dikembalikan ke `false` dan tampil pesan error untuk mencoba lagi.)*

---

### Scene Penutup — `CH1_QuestAksiDone.unity` → `Level02.unity`
- **Script:** `ChapterOneClosing` & `ChapterClosingTransition`
- `CH1_QuestAksiDone.unity` memutar `PlayableDirector` (cutscene penutup Chapter 1 dalam `GameState.Cinematic`).
- Begitu timeline selesai:
  1. `CampaignCheckpoint.AcceptChapterOne()` menandai Chapter 1 selesai & membuka Chapter 2.
  2. `ChapterClosingTransition.Play()` menampilkan fade hitam + judul **"Chapter 1 Complete"** → memuat **`Level02`** → judul **"Chapter 02"** → fade in ke gameplay `Level02`.

---

### Step 6 — `report` (Status: Ter-bypass di Mode `IsDayTwo`)
- Di dalam asset `Level01_HariKedua.asset`, masih terdapat `Step[6]`:
  - **Target:** `Teacher` (`Teacher - Bu Ratna · Laporkan kejadian`, posisi `(55.22, 0.29, 3.00)`)
  - **Objektif:** *"Temui Bu Ratna bersama Bima."*
  - **Dialog (6 baris):** Laporan Aji & Bima kepada Bu Ratna serta monolog batin Aji soal Radit dan Sikka.
- **Perilaku Aktual di Kode:**
  - Karena `LevelOneDirector.Use()` pada `Step 5 (Return)` langsung memuat `CH1_QuestAksiDone`, dan di `Start()` (baris 114–115) bila checkpoint sudah `Progress.returned == true` saat masih di `Return` juga langsung memuat `CH1_QuestAksiDone`, maka **Step 6 tidak pernah dimainkan secara langsung di `Level01`** (bagian laporan/penutup dipindahkan ke cutscene `CH1_QuestAksiDone`).

---

## 4. Sistem Pendukung di `Level01`

### Kontrol & Antarmuka
- **Gerak / Kamera / Lari / Lompat:** `WASD` + Mouse (atau Left/Right Stick + `RB` + `A` di Gamepad).
- **Interaksi (`E` / `X` Gamepad):** Menangani urutan prioritas di `LevelOneDirector.Update()`:
  1. Wawancara siswa koridor (`dayTwo.CanAsk`)
  2. Membuka/menutup pintu (`SwingDoor` terdekat via `PlayerInteraction.FindNearbyDoor()`)
  3. Titik misi terdekat (`LevelOnePoint`)
- **Jurnal (`Tab` / `Select`):** Membuka daftar catatan pelajaran & tujuan saat ini (`GameState.Paused`).
- **Menu Jeda (`Esc` / `Start`):** Opsi **Lanjut**, **Simpan**, dan **Ulang Level 1** (reset `unseen-level01-day-two.json` lalu reload `Level01`).
- **Prompt Interaksi Dunia:** Terdapat **29 komponen `InteractionPrompt`** di `Level01.unity` (mencakup seluruh titik aktif `MeetBima`, `Canteen`, `BimaCanteen`, `SafeWords`, `P3`, `P5`, `Bench`, `Teacher`, daun pintu `daun-pintu`, serta beberapa titik nonaktif/NPC).

### Sistem Checkpoint & Save
- **File Save:** `<Application.persistentDataPath>/unseen-level01-day-two.json` (+ backup `.bak`, schema `version = 4`).
- Disimpan otomatis setiap pergantian step, setelah Bima mengambil bekal, setelah setiap wawancara koridor, setelah botol diambil, saat aplikasi pause/quit, atau manual dari menu jeda.
- **Migrasi Otomatis (`!Progress.gardenRoute`):** Save lama di step `3..5` otomatis di-reset ke `step = 3` (awal taman) agar sesuai rute taman baru.

---

## 5. Analisis Mendalam Anomali Alur & Scene `Level01`

Hasil audit terhadap scene `Level01.unity`, seluruh koordinat/NavMesh, `LevelOneDirector.cs`, `LevelOneDayTwoFlow.cs`, `LevelOneView.cs`, `LevelOneIncidentProps.cs`, `LevelOneBottleGrab.cs`, dan `InteractionPrompt.cs` menemukan **11 anomali** yang dikelompokkan berdasarkan tingkat dampaknya.

---

### A. Anomali Kritis / Dampak Gameplay Tinggi

#### 1. `Step[6]` (`report` ke Bu Ratna) & Animasi `bottleGrab.HandOver()` Ter-bypass Total
- **Lokasi:** `LevelOneDirector.cs` (baris 114–115, 232–240, 258–262) & `Level01_HariKedua.asset` (`Step[5]`, `Step[6]`).
- **Masalah:**
  - Di asset `Level01_HariKedua.asset`, `Step[6]` (`id = "report"`, `nodeId = "Teacher"`, 6 baris dialog laporan Aji & Bima kepada Bu Ratna serta monolog batin Aji) masih terdaftar sebagai bagian quest `L01_SaatnyaBertindak`.
  - Namun saat pemain mengembalikan barang di `Step[5]` (`Bench`, `action = Return`), `LevelOneDirector.Use()` langsung mengeksekusi `ChapterSceneFlow.Load("CH1_QuestAksiDone")` lalu `return;`.
- **Dampak:**
  - `Step[6]` (melapor ke Bu Ratna di `(55.22, 0.29, 3.00)`) **tidak pernah tercapai**.
  - Animasi serah terima botol `bottleGrab.HandOver()` (baris 258–262) menjadi **dead code** yang tidak pernah dijalankan.
  - Dialog penutup `Step[5]`, dialog 6 baris `Step[6]`, entri jurnal `Step[5]`/`Step[6]`, dan `Content.Reflection` tidak pernah sempat tampil di `Level01`.

#### 2. Puzzle Kartu Kata (`WRD_L01_01`) Tidak Dapat Dimainkan dengan Gamepad / Keyboard
- **Lokasi:** `LevelOneView.cs` (baris 683–736, `WordAttempt`) & `WordTileDrag.cs`.
- **Masalah:**
  - Proyek ini mendukung penuh **Keyboard + Gamepad** (`ActiveInputDeviceTracker`, sprite `btn X.png`, navigasi tombol menu/jurnal dengan Gamepad).
  - Namun puzzle Kartu Kata mode Day Two (`WordAttempt`) memakai `WordTileDrag` (`IBeginDragHandler`, `IDragHandler`, `IEndDragHandler`) yang **100% bergantung pada drag-and-drop pointer mouse**.
- **Dampak:**
  - Pemain yang menggunakan Gamepad (atau hanya Keyboard) **tidak bisa menyelesaikan Step 3 (`words`)** dan akan terjebak mengulang timer 40 detik terus-menerus.

#### 3. Ketidakadilan Mekanik Pengejaran Memet (`Speed 5.8` & Menembus Pintu Tertutup)
- **Lokasi:** `LevelOneDayTwoFlow.cs` (baris 470–485) & seluruh 8 `SwingDoor` di `Level01.unity`.
- **Masalah:**
  - **Kecepatan terlalu mepet:** Setelah Aji mengambil kotak bekal di kelas 8B (`P5`), kecepatan Memet naik dari `3.8` menjadi **`5.8`**, sementara jalan normal Aji hanya **`4.0`** dan Sprint **`6.0`** (`PlayerMovement.cs`). Artinya Aji **pasti tertangkap** jika berjalan normal, dan bahkan saat Sprint selisihnya hanya `0.2 m/s`.
  - **Pintu asimetris (Memet tembus pintu, Aji terhalang):** Seluruh 8 `SwingDoor` (`Pintu` s.d. `Pintu (7)`) **tidak memiliki `NavMeshObstacle`** (`hasNavObstacle = NO`) dan hanya memakai `MeshCollider`. `Pursuer` (Memet) tidak pernah memanggil `OpenNearbyDoor()`, sehingga NavMesh mengizinkan Memet **berjalan menembus daun pintu tertutup**, sedangkan Aji harus berhenti membuka pintu kelas 8B secara manual (`MeshCollider` memblokir `CharacterController`).
- **Dampak:** Memet dapat dengan mudah menangkap Aji tepat di ambang pintu kelas 8B secara tidak adil.

#### 4. Hukuman Tertangkap (`Caught()`) Mengulang Rute Sangat Panjang (~177 Meter)
- **Lokasi:** `LevelOneDirector.cs` (baris 334–346) & koordinat titik di `Level01.unity`.
- **Data Jarak Aktual:**
  - `SafeWords` (`-64.54, 0.06, 32.11`) → `P3` Botol (`-37.77, 0.78, -29.58`): **`67.25 m`**
  - `P3` Botol → `P5` Bekal kelas 8B (`7.03, 1.26, 26.68`): **`71.92 m`**
  - `P5` Bekal kelas 8B → `Bench` Bima di kantin (`-30.73, 0.40, 20.34`): **`38.30 m`**
- **Masalah:** Jika tertangkap sesaat sebelum mencapai Bima (`Bench`), `Caught()` memindahkan Aji kembali ke dekat `SafeWords` (`-62.54, 0.06, 32.11`), mereset `bottleTaken = false` dan `lunchTaken = false`, sehingga pemain wajib lari ulang **±177 meter** sekaligus menonton ulang mini-cutscene `ChaseIntro` setiap kali mengambil botol di `P3`.

---

### B. Anomali UX, Interaksi, & Prompt (Dampak Sedang)

#### 5. Siswa Koridor `Vivi` Terpasang tetapi Dilewati oleh Kode
- **Lokasi:** `LevelOneDayTwoFlow.cs` (baris 52–62, 101–105, 577) & `Level01.unity`.
- **Masalah:**
  - Array `corridorStudents` di Inspector berisi 3 NPC: `[0] Sahrul`, `[1] Vivi`, `[2] Nando`, dan dialog `Questions[1]` / `Answers[1]` untuk Vivi sudah lengkap.
  - Namun `InterviewPending` hanya mengecek `corridorInterviews < 2` dan memilih indeks `corridorInterviews == 0 ? 0 : 2`, sehingga **Vivi tidak pernah diwawancarai**.
  - Selain itu, koordinat `Vivi` berada di dalam kelas `(23.96, 0.31, 27.80)`, berbeda dari `Sahrul` `(24.93, 0.07, 22.22)` dan `Nando` `(24.08, 0.13, 21.77)` yang berdiri di koridor.

#### 6. Ketidaksinkronan `InteractionPrompt` Baru dengan Logika `LevelOneDirector`
- **Lokasi:** `Level01.unity` (29 komponen `InteractionPrompt`) & `LevelOneDirector.cs`.
- **Rincian 4 Sub-Anomali:**
  1. **`Sahrul` dan `Nando` belum memiliki `InteractionPrompt` (`hasPrompt = False`)**: Pada Step 1B, keduanya hanya menampilkan teks HUD bawah dari `LevelOneView`, tidak menampilkan ikon tombol dunia `E`/`X`.
  2. **Zona mati jarak pada `P3` dan `P5` (`interactionDistance` > `LevelOnePoint.Radius`)**:
     - `P3` (Botol): `InteractionPrompt` muncul di jarak **`2.50 m`**, tetapi `P3.Radius` hanya **`1.35 m`** (selisih `1.15 m` di mana ikon sudah muncul namun menekan `E`/`X` tidak bereaksi).
     - `P5` (Bekal 8B): `InteractionPrompt` muncul di jarak **`2.50 m`**, sedangkan `P5.Radius` adalah **`2.20 m`** (zona mati `0.30 m`).
     - Sebaliknya pada titik dengan `Radius = 3.0 m` (`MeetBima`, `BimaCanteen`, `SafeWords`, `Bench`), tombol `E` sudah aktif pada `2.5–3.0 m` sebelum ikon dunia muncul.
  3. **Prompt Ganda (World-Space vs HUD Bawah):** `LevelOneView.Refresh()` (baris 207–208) masih menampilkan bar teks prompt HUD bawah (`[E] ...`) bersamaan dengan ikon World-Space `InteractionPrompt`.
  4. **Duplikasi Posisi & Objek Ekstra:**
     - `BimaCanteen` dan `Bench` berada pada koordinat identik `(-30.73, 0.40, 20.34)` (`jarak = 0.00 m`) dan keduanya memiliki `InteractionPrompt`.
     - 3 objek legacy `SupportBima`, `SupportNerdMateriil`, `SupportNerdSosial` memiliki `SupportZone (enabled = False)` tetapi **`InteractionPrompt (enabled = True)`**.

#### 7. Menu Jeda (`Esc`) Tidak Memiliki Tombol Main Menu, Tidak Pause `Time.timeScale`, & Tidak Pakai `LoadingScreenController`
- **Lokasi:** `LevelOneDirector.cs` (baris 461–488) & `LevelOneView.cs` (baris 832–848).
- **Masalah:**
  - `LevelOneDirector.ShowPause()` hanya menampilkan tombol **Lanjut**, **Simpan**, dan **Ulang Level 1** — tidak ada tombol **Kembali ke Menu Utama** (sementara `PauseMenuUI` di `StoryCanvas` dinonaktifkan).
  - `SetModal(GameState.Paused)` tidak mengatur `Time.timeScale = 0f` (hanya menonaktifkan `modalControls` dan menghentikan `NavMeshAgent`), sehingga animasi idle/lingkungan tetap berjalan saat pause.
  - Tombol **Ulang Level 1** memanggil `SceneManager.LoadScene(...)` langsung, tidak melewati `ChapterSceneFlow.Load(...)` / `LoadingScreenController` sehingga layar loading animasi tidak tampil.

#### 8. Metadata Teks Asset & Penamaan Objek Tidak Sinkron dengan Alur Aktual
- **Lokasi:** `Level01_HariKedua.asset` & Hierarchy `Level01.unity`.
- **Masalah:**
  - `WRD_L01_01.context` tertulis *"Memet dan Raka masih di area kantin. Bicaralah dari tempat ramai bersama Bima."* dan `response` menyebut *"Aji: Bim, yuk kita temui Bu Ratna."* — bertentangan dengan lokasi aktual (`SafeWords` di taman tanpa Bima) dan ditimpa oleh string hardcoded di `LevelOneView.WordAttempt()`.
  - `Step[4]` (`bottle`) di asset memakai `action = Inspect`, tetapi ditimpa di kode `ActionFor()` menjadi `Take`.
  - Nama objek `P3 - KotakMakan an Botol Bima` (typo *"an"*, padahal hanya botol yang ada di `P3`) dan `Bench - Bima · Serahkan botol` (padahal menyerahkan botol sekaligus bekal).

---

### C. Anomali Kebersihan Scene & Sisa Legacy (Dampak Rendah–Sedang)

#### 9. Komponen `PlayerQuitHandler` (Test Runner) & Script Player Aktif/Menempel pada NPC
- **Lokasi:** `Bima_Guide`, `Memet`, `Raka`, `IbuGuru_Kelas`, dan `karakter_utama` di `Level01.unity`.
- **Masalah:**
  - `UnityEngine.TestTools.TestRunner.Callbacks.PlayerQuitHandler` menempel dan **aktif (`enabled = True`)** pada `Bima_Guide`, `Memet`, dan `Raka`.
  - Komponen `PlayerMovement`, `PlayerInputHandler`, `PlayerInteraction`, dan `PlayerAccessibility` (dalam keadaan nonaktif) masih menempel pada beberapa NPC akibat duplikasi prefab karakter pemain.

#### 10. Penumpukan Objek Legacy & Posisi Spawn `Player` di Bawah Lantai
- **Lokasi:** Root `Level01.unity`.
- **Masalah:**
  - `Player` di Edit Mode berada di `Y = -0.02`, sedangkan permukaan lantai/NavMesh berada di `Y = 0.26–0.34`, sehingga setiap scene dimulai `CharacterController` otomatis terdorong naik `+0.36 m`.
  - `Player` memiliki `CharacterController` sekaligus `Rigidbody (isKinematic = True, useGravity = False)` yang tidak diperlukan.
  - Terdapat `AmbushDialogueDriver` yang masih **aktif (`enabled = True`)** di bawah `Script` (isi dialog draft lama *"Nakal / Nakal1"*), `LoadingScreen` legacy di root scene, 2 `EventSystem` (1 nonaktif di `[UI]`, 1 aktif di `questLevel01`), serta 10 `LevelOnePoint` nonaktif lama beserta 10 `InteractionPrompt` di dalamnya.

#### 11. 3 Warning `DontDestroyOnLoad` di Console Setiap `Level01` Dimuat
- **Lokasi:** `[GameSystem]/SaveManager`, `[GameSystem]/AudioManager`, dan `Script/ChapterManager`.
- **Masalah:** Ketiga manager memanggil `DontDestroyOnLoad(gameObject)` padahal bukan root GameObject di scene `Level01.unity`, sehingga selalu menghasilkan warning Console saat Play Mode.

---

## 6. Ringkasan Prioritas Perbaikan yang Disarankan

| Prioritas | Anomali | Rekomendasi Perbaikan Singkat |
| :---: | :--- | :--- |
| **P1 (Kritis)** | #2 Puzzle `WordAttempt` hanya support mouse drag | Tambahkan navigasi klik/Gamepad (pilih slot & pilih keping dengan D-Pad/A/Submit) sebagai alternatif `WordTileDrag`. |
| **P1 (Kritis)** | #3 Memet tembus pintu & speed `5.8` terlalu ketat | Tambahkan `NavMeshObstacle (carving)` pada `SwingDoor` atau panggil `OpenNearbyDoor()` untuk Memet, lalu turunkan `pursuer.speed` pasca-bekal (mis. `4.6–5.0`) agar seimbang. |
| **P1 (Kritis)** | #1 `Step[6]` (`report`) & `HandOver()` ter-bypass | Putuskan desain final: hapus `Step[6]` + `Teacher` jika sudah sepenuhnya diganti `CH1_QuestAksiDone`, **atau** biarkan `Step[5]` menjalankan `HandOver()` + dialog Bima lalu baru lanjut ke `Step[6]` / `CH1_QuestAksiDone`. |
| **P2 (Sedang)** | #6 `InteractionPrompt` tidak sinkron (`Sahrul`/`Nando`, jarak `P3`/`P5`, HUD ganda) | Pasang `InteractionPrompt` di `Sahrul` & `Nando`; samakan `interactionDistance` dengan `LevelOnePoint.Radius`; nonaktifkan prompt di `SupportZone` legacy; putuskan apakah bar teks HUD `promptBackdrop` di `LevelOneView` tetap dipakai atau diganti penuh oleh `InteractionPrompt`. |
| **P2 (Sedang)** | #4 Hukuman `Caught()` ulang 177m + cutscene ulang | Jika sudah mengambil bekal (`P5`), pertimbangkan checkpoint tengah atau respawn lebih dekat ke `P3`/halaman tanpa memutar ulang `ChaseIntro`. |
| **P2 (Sedang)** | #7 Menu Jeda kurang tombol Main Menu & `LoadingScreenController` | Tambahkan tombol **Menu Utama** pada `LevelOneView.ShowPause()` dan ganti `SceneManager.LoadScene` saat Restart menjadi `ChapterSceneFlow.Load(...)`. |
| **P3 (Ringan)** | #5 Vivi dilewati, #8 teks asset, #9–#11 legacy & warning | Bersihkan `Vivi` atau jadikan 3 wawancara; hapus `PlayerQuitHandler`/komponen Player di NPC, objek legacy nonaktif, set `Player.y = 0.34`, dan pindahkan/detach `SaveManager`/`AudioManager`/`ChapterManager` ke root sebelum `DontDestroyOnLoad`. |


---

## 7. Inspeksi Susunan Hirarki Scene `Level01.unity`

Total terdapat **41 root GameObject** di `Assets/_Game/Scenes/Levels/Level_01/Level01.unity` yang menumpuk **4 generasi sistem** (sistem legacy/guide/PRD lama bercampur dengan sistem aktif Day Two).

### 7.1. Root Aktif Inti (Digunakan pada Gameplay Sekarang)

| Index | Root GameObject | Status | Ringkasan Child & Komponen |
| :---: | :--- | :---: | :--- |
| `[0]` | `Player` | ON | `CharacterController`, `PlayerMovement`, `PlayerInputHandler`, `Rigidbody`, `InteractionDetector (OFF)`, `PlayerInteraction (OFF)`. Child: `CameraTarget`, `InteractionTrigger`, `karakter_utama (Rigged)` (ON), plus 3 sisa nonaktif (`karakter_utama`, `RiggedVisual`, `CharacterName`). |
| `[1]` | `Cameras` | ON | `Camera` (`Main Camera` + `CinemachineBrain`), `CinemachineCamera` (gameplay orbital follow), 4 child kamera lama OFF (`DialogueCamera`, `OpeningShots`, `DialogueFocus`, `AmbushCineCamera`), serta `Canteen Camera` berisi **10 `CinemachineCamera` masih ON**. |
| `[2]` | `[GameSystem]` | ON | **Aktif (4):** `LevelGameplayEntry`, `QuestManager`, `DialogueManager`, `POVManager`. **Nonaktif (11):** `BullyingEventManager`, `CutsceneManager`, `NotebookEventDirector`, `NotebookCinematic`, `QTEManager`, `QuizManager`, `StoryChapterSequence` (+ `NarrativeActivities`), `GameplayModalGate`, `ChapterOpening`, `VideoIntro`, `PrototypeAudio`. |
| `[5]` | `Script` | ON | `LevelOneExistingFlow (OFF)`. Child aktif: `SaveManager`, `AudioManager`, `ChapterManager` *(memicu warning `DontDestroyOnLoad` karena bukan root)*, `WalkTalkDriver`, `AmbushDialogueDriver`, `FadeController`, `BullyHUD` (`MissionTitleCard`, `CompanionBar` ON; `Minimap`, `MissionBanner`, `ClockHUD` OFF), 3 `SupportZone (OFF)` dengan `InteractionPrompt (ON)` (`SupportBima`, `SupportNerdSosial`, `SupportNerdMateriil`), plus 3 legacy OFF (`ObjectiveDirector`, `ObjectiveArrow`, `MissionUI`). |
| `[9]` | `Bima_Guide` | ON | `Animator`, `CharacterController`, `NavMeshAgent`, `GuideController (OFF)`, plus sisa script player (`PlayerMovement`, `PlayerInputHandler`, `PlayerInteraction`, `InteractionDetector` OFF) & **`PlayerQuitHandler (ON)`**. |
| `[11]` | `Memet` | ON | `Animator`, `CharacterController`, `NavMeshAgent`, `BullyNPC (ON)`, plus sisa script player (OFF) & **`PlayerQuitHandler (ON)`**. |
| `[12]` | `Raka` | ON | `Animator`, `CharacterController`, `NavMeshAgent`, `BullyNPC (OFF)`, plus sisa script player (OFF) & **`PlayerQuitHandler (ON)`**. |
| `[16]` | `IbuGuru_Kelas` | ON | `Animator`, `CharacterController`, `NavMeshAgent`, plus sisa `PlayerMovement (OFF)` & `PlayerInputHandler (OFF)`. |
| `[28]` | `AreaSekolah` | ON | `AreaSekolahGraphicsController` dengan **264 child** (`School_Environtment`, `Directional Light`, 8 `Pintu`, `Kursi-kelas`, `Global Volume`, `ReflectionProbes_Env`, `Outer_Environment`, `Gapura_Signage`, `Entrance_Refresh`, `BK_Staff_Interior`, `Courtyard_Atmosphere`, properti sekolah). |
| `[29]` | `questLevel01` | ON | **Otak utama Level 01:** `LevelOneDirector`, `LevelOneView`, `LevelOneStaging (OFF)`, `LevelOneItemVisuals`, `LevelOneDayTwoFlow`, `LevelOneBottleGrab`, `LevelOneIncidentProps`, `ChapterOneCampaignBridge`.<br>• `01 - Titik Interaksi` (**8 ON**: `MeetBima`, `Canteen`, `BimaCanteen`, `P3`, `Bench`, `SafeWords`, `Teacher`, `P5 Kelas 8B`; **10 OFF**: titik PRD lama)<br>• `02 - Posisi Aktor dan Rute` (8 waypoint lama)<br>• `03 - Pemeran PRD` (4 OFF: `Bima`, `Memet`, `Raka`, `Bu Ratna`; **2 masih ON**: `Fatimah`, `Petugas Kantin (model sementara)`)<br>• `Level01 EventSystem`, `04 - Kamera Adegan PRD (OFF)`<br>• **3 `NavMeshLink` aktif**: `05 - Penghubung NavMesh Pintu VIII A`, `Penghubung NavMesh Pintu Bu Ratna`, `Penghubung NavMesh Pintu VIII B`<br>• UI: `Canvas_KartuAksi (OFF)`, `Canvas_KartuKata (OFF)` *(child image masih bernama `Image_KartuAksi`)*, `Canvas PRD Quest (ON)` (`Quest Tengah`, `Quest Bawah Map`, `Quest Kata`)<br>• 4 marker posisi: `Posisi Bima · Ambil bekal di meja`, `Posisi botol · Dekat bangku belakang kantin`, `Posisi Memet · Belakang kantin`, `Posisi Raka · Belakang kantin`. |
| `[30]` | `Radit` | ON | `Animator` (NPC di kelas). |
| `[31]` | `Vivi` | ON | `Animator` (`corridorStudents[1]`, dilewati oleh kode wawancara). |
| `[32]` | `Nando` | ON | `Animator` (`corridorStudents[2]`, wawancara koridor 2/2). |
| `[34]` | `kotak-makanBima` | ON | Prop kotak makan Bima (`LevelOneIncidentProps`). |
| `[35]` | `BotolBima` | ON | Prop botol minum Bima (`LevelOneIncidentProps` & `LevelOneBottleGrab`). |
| `[36]` | `IbuKantin` | ON | `Animator` (NPC area kantin). |
| `[37]` | `Sahrul` | ON | `Animator` (`corridorStudents[0]`, wawancara koridor 1/2). |
| `[40]` | `Canvas Dialogue` | ON | `PrologueDialogueCanvas` (UI dialog aktif Level 01). |

### 7.2. Root Legacy / Tidak Terpakai / Kandidat Pembersihan

| Index | Root GameObject | Status | Keterangan |
| :---: | :--- | :---: | :--- |
| `[3]` | `[UI]` | OFF | Seluruh UI generasi lama (`DialogueCanvas`, `EventSystem` ganda, `InteractionCanvas`, `QTECanvas`, `StoryCanvas`). |
| `[4]` | `Sun` | OFF | Lampu cadangan nonaktif (`Directional Light` aktif ada di dalam `AreaSekolah`). |
| `[6]` | `PrivateFollowUpCamera` | **ON** | 1 `CinemachineCamera` sisa sistem lama yang masih aktif di root. |
| `[7]` | `PRDPlayerSpawn` | ON | Empty marker spawn versi PRD lama. |
| `[8]` | `PRDOpeningShots` | **ON** | Berisi **15 `CinemachineCamera` aktif** (`Sekolah`, `Aji`, `Sari`, `Bima`, `Laras`, `Raka`, `Dion`, `Tio`, `Fajar`, `PakBeni`, `BuRatih`, `PakArif`, `AyahAji`, `IbuAji`, `Penutup`) yang tidak dipakai di Day Two. |
| `[10]` | `GuideRoute` | ON | 9 waypoint/zone rute lama (`WP_01`–`WP_07`, `Zone_PerkenalanKelas`, `BimaMark_Kantin`). |
| `[13]` | `AmbushTriggerZone` | OFF | Trigger ambush koridor lama (`AmbushTrigger`). |
| `[14]` | `WalkTalkCanvas` | OFF | Canvas HUD/subtitle lama (`WalkTalkPanel`, `BullyMinimap`, `BullyClock`, `BullyBanner`, `BullyCompanionBar`, `BullyTitleCard`). |
| `[15]` | `Canteen Cutscene Trigger` | OFF | Trigger cutscene kantin lama (`YellowCircleTrigger`, `BekalCutsceneTrigger`). |
| `[17]` | `BellProp` | ON | `AudioSource` bel lama (bel aktif di Day Two dimuat dari `Resources/Voice/bell`). |
| `[18]` | `CutsceneCamera` | ON (`Camera` OFF) | Kamera cutscene lama. |
| `[19]` | `Timeline Cutscene` | OFF | 3 slot `PlayableDirector` lama (`ClassroomTimelineSlot`, `ClassroomTimelineSlot2`, `Timeline Canteen`). |
| `[20]` | `TrackingTarget` | ON | Empty target tracking lama. |
| `[21]` | `BullyTrackingCamera` | OFF | `CinemachineCamera` tracking lama. |
| `[22]` | `LoadingScreen` | ON | Layar loading legacy (otomatis dimatikan di `Awake()` oleh global `LoadingScreenController`). |
| `[23]` | `BimaConversationDriver` | OFF | Driver dialog Bima lama. |
| `[24]` | `DebugTeleport` | ON (comp OFF) | Utilitas teleport debug nonaktif. |
| `[25–27]` | `Loading 2`, `Loading Bully 2`, `Loading Bully 3` | OFF | 3 objek layar loading lama tidak terpakai. |
| `[33]` | `Sikka-withskin` | OFF | NPC Sikka nonaktif. |
| `[38–39]` | `Titik Spawn Kelas`, `Spawning Botol dan Bekal` | ON | Marker helper spawn (`Kelas 8B`, `SpawnBekal`, `SpawnBotol`). |

### 7.3. Ringkasan Temuan Struktural Hirarki
1. **26 `CinemachineCamera` tak terpakai masih ON** (`15` di `PRDOpeningShots`, `10` di `Cameras/Canteen Camera`, `1` di `PrivateFollowUpCamera`).
2. **Aktor PRD sementara masih ON:** di `questLevel01/03 - Pemeran PRD`, `Fatimah` (`NavMeshAgent`, `LevelOneCompanion`) dan `Petugas Kantin (model sementara)` masih aktif di scene meski tidak dipakai di mode Day Two.
3. **3 `NavMeshLink` di pintu (`VIII A`, `VIII B`, `Bu Ratna`)** aktif di `questLevel01`, menjadi salah satu penyebab `NavMeshAgent` (termasuk Memet) dapat melintasi pintu walau daun pintu sedang tertutup.
4. **Penataan root kurang terkelompok:** 41 root terpecah antara sistem aktif dan legacy, 4 objek `Loading*` menumpuk di root, sementara manager persisten (`SaveManager`, `AudioManager`, `ChapterManager`) berada di dalam child `Script` sehingga menimbulkan warning `DontDestroyOnLoad`.


---

## 8. Inspeksi Posisi Semua Objek Karakter di Hirarki `Level01.unity`

Total terdeteksi **21 GameObject karakter/rig** (termasuk sub-rig `Player` dan aktor di dalam `questLevel01/03 - Pemeran PRD`) beserta **12 marker posisi karakter** di `questLevel01`.

### 8.1. Karakter Utama (`Player` & Sub-Rig)

| # | Path Hirarki | Status | Posisi Dunia `(X, Y, Z)` | RotY | Skala | Lantai & Selisih `dY` | Komponen / Animator |
| :-: | :--- | :---: | :---: | :-: | :---: | :--- | :--- |
| 1 | `Player` | **ON** | `(30.38, -0.02, 26.72)` | `0.0°` | `(1.00)` | `lantaiKelas` `Y=0.26` (**`dy=-0.28`**) | `CharacterController`, `PlayerMovement`, `PlayerInputHandler`, `Rigidbody` |
| 2 | `Player/karakter_utama (Rigged)` | **ON** | `(30.37, -0.06, 26.74)` | `0.0°` | `(1.00)` | `lantaiKelas` `Y=0.26` (**`dy=-0.33`**) | `Animator: Main Character` *(visual aktif Aji)* |
| 3 | `Player/karakter_utama` | OFF | `(30.37, 0.19, 26.74)` | `0.0°` | `(1.00)` | `lantaiKelas` `Y=0.26` (`dy=-0.07`) | `Animator: Main Character`, `CC (OFF)` *(rig lama)* |
| 4 | `Player/RiggedVisual` | OFF | `(30.38, -0.02, 26.72)` | `0.0°` | `(1.00)` | `lantaiKelas` `Y=0.26` (`dy=-0.28`) | `Animator: Student` *(rig lama)* |

### 8.2. NPC Root di Scene `Level01.unity`

| # | Path Hirarki | Status | Area / Zona | Posisi Dunia `(X, Y, Z)` | RotY | Skala | Lantai & Selisih `dY` | Komponen / Animator |
| :-: | :--- | :---: | :--- | :---: | :-: | :---: | :--- | :--- |
| 5 | `Bima_Guide` | **ON** | Kelas VIII A | `(28.86, 0.25, 32.00)` | `185.0°` | `(1.00)` | `lantaiKelas` `Y=0.26` (`dy=-0.01`) | `Anim: Gendut_Guide`, `NavAgent`, `CC` |
| 6 | `Radit` | **ON** | Kelas VIII A | `(26.07, 0.26, 24.97)` | `76.6°` | `(1.00)` | `lantaiKelas` `Y=0.26` (`dy=0.00`) | `Anim: Radit_Idle` |
| 7 | `Vivi` | **ON** | Kelas VIII A | `(23.96, 0.31, 27.80)` | `105.0°` | `(1.00)` | `lantaiKelas` `Y=0.26` (**`dy=+0.05`**) | `Anim: Vivi 8B` (`corridorStudents[1]`, dilewati) |
| 8 | `Sahrul` | **ON** | Koridor Depan VIII A | `(24.93, 0.07, 22.22)` | `180.0°` | `(1.00)` | `lantai-koridor` `Y=0.05` (`dy=+0.02`) | `Anim: Sahrul 8B` (`corridorStudents[0]`) |
| 9 | `Nando` | **ON** | Koridor Depan VIII A | `(24.08, 0.13, 21.77)` | `121.4°` | **`(0.88)`** | `lantai-koridor` `Y=0.05` (**`dy=+0.07`**) | `Anim: Nando 8B` (`corridorStudents[2]`) |
| 10 | `Sikka-withskin` | OFF | Kelas VIII B | `(16.89, 0.27, 33.39)` | `52.6°` | `(1.00)` | `lantaiKelas` `Y=0.26` (`dy=0.00`) | `Anim: Sikka` |
| 11 | `Memet` | **ON** | Koridor Dekat Kantin | `(-36.37, 0.07, 21.17)` | `86.6°` | `(1.00)` | `lantai-koridor` `Y=0.05` (`dy=+0.02`) | `Anim: Nakal`, `NavAgent`, `CC`, `BullyNPC` |
| 12 | `Raka` | **ON** | Koridor Dekat Kantin | `(-35.82, 0.07, 19.25)` | `49.4°` | `(1.00)` | `lantai-koridor` `Y=0.05` (`dy=+0.02`) | `Anim: Nakal2`, `NavAgent`, `CC` |
| 13 | `IbuKantin` | **ON** | Area Kantin | `(-69.09, 0.12, -4.14)` | `0.0°` | **`(1.32)`** | `Cube (3)` `Y=0.12` (`dy=0.00`) | **`Anim: NONE`** *(tanpa controller!)* |
| 14 | `IbuGuru_Kelas` | **ON** | Ruang Guru / Kelas Timur | `(54.62, 0.26, 2.87)` | `142.1°` | `(1.05)` | `lantaiKelas (1)` `Y=0.26` (`dy=0.00`) | `Anim: IbuGuru`, `NavAgent`, `CC` |

### 8.3. Aktor di Dalam `questLevel01/03 - Pemeran PRD`

| # | Path Hirarki | Status | Area / Zona | Posisi Dunia `(X, Y, Z)` | RotY | Skala | Lantai & Selisih `dY` | Komponen / Animator |
| :-: | :--- | :---: | :--- | :---: | :-: | :---: | :--- | :--- |
| 15 | `.../03 - Pemeran PRD/Bima` | OFF | Gerbang / Halaman | `(-7.00, 0.00, -40.00)` | `0.0°` | `(1.00)` | `TanahPaving` `Y=0.00` (`dy=0.00`) | `Anim: Gendut_Guide`, `NavAgent`, `CapCol` |
| 16 | `.../03 - Pemeran PRD/Memet` | OFF | Koridor | `(29.00, 0.05, 20.00)` | `0.0°` | `(1.00)` | `lantai-koridor` `Y=0.05` (`dy=0.00`) | `Anim: Nakal`, `CapCol` *(tumpuk dengan Raka PRD)* |
| 17 | `.../03 - Pemeran PRD/Raka` | OFF | Koridor | `(29.00, 0.05, 20.00)` | `0.0°` | `(1.00)` | `lantai-koridor` `Y=0.05` (`dy=0.00`) | `Anim: Nakal`, `CapCol` *(tumpuk dengan Memet PRD)* |
| 18 | `.../03 - Pemeran PRD/Bu Ratna` | OFF | Kelas VIII A | `(32.80, 0.26, 25.30)` | `0.0°` | `(1.06)` | `lantaiKelas` `Y=0.26` (`dy=0.00`) | `Anim: IbuGuru`, `CapCol` |
| 19 | `.../03 - Pemeran PRD/Fatimah` | **ON** | Kantin | `(-55.94, 0.12, 11.94)` | `0.0°` | `(1.00)` | `Cube (3)` `Y=0.12` (`dy=0.00`) | `NavAgent`, `CapCol`, `LevelOneCompanion` |
| 20 | `.../03 - Pemeran PRD/Fatimah/Fatimah` | **ON** | Kantin | `(-55.94, 0.12, 11.94)` | `0.0°` | `(1.00)` | `Cube (3)` `Y=0.12` (`dy=0.00`) | `Anim: Fatimah` *(child visual Fatimah)* |
| 21 | `.../03 - Pemeran PRD/Petugas Kantin (model sementara)` | **ON** | Kantin | `(-63.00, 0.12, 1.15)` | `0.0°` | `(1.06)` | `Cube (3)` `Y=0.12` (`dy=0.00`) | `Anim: IbuGuru`, `CapCol` *(duplikat dengan `IbuKantin`)* |

### 8.4. Marker Posisi Dinamis Karakter (Runtime Relocation di `questLevel01`)

| Kategori | Nama Marker | Posisi Dunia `(X, Y, Z)` | RotY | Fungsi di Runtime |
| :--- | :--- | :---: | :-: | :--- |
| **Aktif Day Two** | `Posisi Bima · Ambil bekal di meja` | `(29.28, 0.26, 32.30)` | `0.0°` | Tujuan Bima mengambil kotak makan & botol pada Step 1A. |
| **Aktif Day Two** | `interviewWaitPoint` *(field di `LevelOneDayTwoFlow`)* | `(12.45, 0.10, 20.90)` | — | Titik Bima menunggu di koridor selama Step 1B wawancara Sahrul & Nando. |
| **Aktif Day Two** | `Posisi Memet · Belakang kantin` | `(-64.76, 0.00, 32.16)` | `25.7°` | Lokasi warp Memet setelah cutscene `BekalCutscene` & saat `ResetSearch()`. |
| **Aktif Day Two** | `Posisi Raka · Belakang kantin` | `(-66.16, 0.00, 32.36)` | `244.3°` | Lokasi warp Raka setelah cutscene `BekalCutscene` & saat `ResetSearch()`. |
| **Aktif Day Two** | `Posisi botol · Dekat bangku belakang kantin` | `(-37.72, 0.87, -29.84)` | `0.0°` | Lokasi penempatan prop `BotolBima` pasca-insiden (`0.28m` dari `P3`). |
| **Aktif Day Two** | `Bench + Vector3.right * 1.4` *(runtime warp)* | `(-29.33, 0.40, 20.34)` | — | Lokasi warp Bima saat Step 2–5 (`clue`/`words`/`bottle`/`return`). |
| **Legacy Staging** | `02/Route_01_Gerbang` | `(-13.95, 0.16, -33.85)` | `0.0°` | Rute lama (`LevelOneStaging` OFF). |
| **Legacy Staging** | `02/Route_02_Lapangan` | `(-16.80, 0.00, -5.10)` | `0.0°` | Rute lama (`LevelOneStaging` OFF). |
| **Legacy Staging** | `02/Route_03_Koridor` | `(28.44, 0.00, 3.00)` | `0.0°` | Rute lama (`LevelOneStaging` OFF). |
| **Legacy Staging** | `02/Memet_Koridor` | `(28.00, 0.05, 21.00)` | `0.0°` | Posisi lama (`LevelOneStaging` OFF). |
| **Legacy Staging** | `02/Raka_Koridor` | `(27.00, 0.05, 20.00)` | `0.0°` | Posisi lama (`LevelOneStaging` OFF). |
| **Legacy Staging** | `02/Pelaku_Meninggalkan_Area` | `(22.00, 0.05, 18.32)` | `0.0°` | Titik kabur lama (`LevelOneStaging` OFF). |
| **Legacy Staging** | `02/Memet_Kantin` | `(-58.00, 1.19, 10.00)` | `0.0°` | Posisi lama (`LevelOneStaging` OFF). |
| **Legacy Staging** | `02/Bima_DalamKelas` | `(30.50, 0.26, 25.50)` | `0.0°` | Posisi lama (`LevelOneStaging` OFF). |

### 8.5. Catatan Anomali Khusus Posisi & Setup Karakter
1. **Karakter `Player` terbenam di bawah lantai saat Edit Mode:** `Player` (`Y=-0.02`) dan `karakter_utama (Rigged)` (`Y=-0.06`) berada `0.28–0.33 m` di bawah `lantaiKelas` (`Y=0.26`).
2. **`IbuKantin` tanpa Animator Controller & berskala besar (`1.32`):** `IbuKantin` di `(-69.09, 0.12, -4.14)` memiliki `Animator Controller = NONE` dan skala `1.32`, sementara di jarak `~8 m` darinya (`-63.00, 0.12, 1.15`) masih aktif pula `Petugas Kantin (model sementara)` (duplikat 2 petugas kantin sekaligus).
3. **`Fatimah` PRD masih aktif di kantin (`-55.94, 0.12, 11.94`)** meski seluruh titik saksi Fatimah (`Fatimah - Saksi`) sudah dinonaktifkan di mode Day Two.
4. **Ketinggian & Skala NPC Koridor/Kelas:** `Nando` berskala `0.88` dan sedikit melayang `+0.07 m` di atas lantai koridor; `Vivi` melayang `+0.05 m` di atas lantai kelas VIII A.
5. **Semua 21 objek berada di atas/dekat NavMesh** (`d <= 0.33 m`), sehingga tidak ada karakter yang terjebak di luar area NavMesh.
