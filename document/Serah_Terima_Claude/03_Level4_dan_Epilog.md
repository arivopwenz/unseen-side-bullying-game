# 03 · Level 4 dan Epilog

Level 4 berjudul "Quest Panggilan BK": Aji dan teman-teman melapor, lalu pemain berganti menjadi Memet yang harus mengaku dan memperbaiki.

## Ringkasan cepat

| Bagian | Scene | Pemain | Isi |
|---|---|---|---|
| A | `Level04_PanggilanBK` | Aji, lalu Memet | Siapkan bukti, lapor ke Bu Ratna, jalan ke ruang BK |
| B | `Cutscene Level04_RuangBK` | | Pertemuan, 70 detik |
| C | `Level04_RuangBK` | Memet | 3 putaran tangkis ejekan dan kartu kata, ledakan emosi |
| D | `Cutscene Level04_RuangBK Ending` | Memet | Permintaan maaf 210 detik, dengan quest tarik foto di tengah |

**Menang:** Bagian D selesai diputar. Game menyimpan Chapter 4 dan langsung membuka Epilog, tanpa ringkasan.

**Kalah: hanya gagal lunak** di ruang BK. Tiga ejekan lolos atau tiga jawaban salah dalam satu putaran membuat Bu Ratna memberi jeda, lalu putaran itu diulang. Tidak ada waktu atau layar gagal. Di quest HP, jawaban salah hanya memunculkan petunjuk.

```mermaid
flowchart TD
  A1[Cutscene koridor 49 dtk] --> A2[/Quest HP: Siapkan bukti/]
  A2 -->|salah: petunjuk| A2
  A2 -->|1+2+4 benar| A3[Cutscene pintu 9 dtk] --> A4[Aji berjalan ke Bu Ratna]
  A4 --> A5[Sapaan 4 dtk + dialog] --> A6[/Quest: Sampaikan laporan/]
  A6 -->|salah: petunjuk| A6
  A6 --> A7[Ganti pemain ke Memet] --> A8[Jalan bersama Raka ±110 m] --> A9[Ketuk pintu BK]
  A9 -->|simpan L04/office| B[Cutscene Ruang BK 70 dtk]
  B --> C1[/3 putaran: tangkis ejekan, lalu kartu kata. Gagal lunak/]
  C1 --> C2[/Ketuk E berkali-kali: dorong ejekan/] --> C3[Tangisan ±53 dtk]
  C3 -->|simpan L04/conversation| D1[Satu Bangku, 0–140 dtk]
  D1 --> D2[/Quest HP: Tarik foto + tulis pesan/]
  D2 -->|salah: petunjuk| D2
  D2 --> D3[Satu Bangku, 140–210 dtk] -->|Chapter 4 selesai| E[Epilog]
```

## Bagian A · Kantor guru

`Events/Level04SchoolDirector.cs`

### A1. Koridor
- Timeline `Berani Bercerita`, dijalankan `Level04Opening.Play` (104). Harus punya minimal 9 klip dialog. Kalau kurang, muncul galat di konsol dan adegan dilewati, game tetap lanjut (164).
- Isi: Bima takut Memet makin marah. Radit meminta fotonya tidak ditunjukkan. Bima mengizinkan fotonya dilihat Bu Ratna saja.

### A2. Quest "Siapkan bukti"
`UI/Level04PhoneQuest.cs:31`. Pilih tepat 3 dari 6.

| No | Pilihan | Benar | Kalau salah |
|---:|---|:---:|---|
| 0 | Pesan pribadi: isi curhat teman | | "Jaga privasi teman. Lepas pilihan curhat atau nomor HP." |
| 1 | Memet: foto editan Bima | ✔ | |
| 2 | Memet: teks di foto Bima | ✔ | |
| 3 | Ketua kelas: jadwal piket | | "Jadwal piket tidak terkait dengan kiriman Memet." |
| 4 | Info grup: Bima dan Radit keluar | ✔ | |
| 5 | Profil: nomor HP teman | | Sama seperti nomor 0 |

Urutan pilihan **tidak diacak**. Setelah benar muncul halaman "Bukti siap" dan tombol "Tutup HP".

Saat bagian pertama Level 3 selesai, `reportPhotoNames` menyimpan nama tiga foto pilihan pemain. Saat Level 4 dimulai, `officePhotoNames` menyimpan pilihan untuk sesi BK tersebut. Melanjutkan checkpoint BK mempertahankan bukti yang sudah ditunjukkan meski pemain mengulang Level 3. Memulai ulang Level 4 memakai pilihan terbaru. `Resources/Level04GroupHistory.asset` memuat sembilan pilihan, teks yang sesuai, dan foto cadangan untuk save lama tanpa data foto.

### A3–A5. Masuk dan menyapa
- Timeline `Masuk Bersama` (minimal 3 klip), lalu Aji berjalan bebas dengan objektif "Masuk ke kantor guru dan temui Bu Ratna".
- `E` pada Bu Ratna hanya berfungsi untuk Aji dan saat status Playing (83, 86).
- Timeline `Sapaan Bu Ratna`, lalu 2 baris dialog (100–101).

### A6. Quest "Sampaikan laporan"
`UI/Level04PhoneQuest.cs:114`. Satu pilihan per baris.

| Baris | Benar | Pengecoh | Petunjuk |
|---|---|---|---|
| 1 | Bu, kami butuh bantuan. | Bu, tolong hukum mereka. / Bu, kami mau balas. | Minta bantuan Bu Ratna. |
| 2 | Foto kami disebar tanpa izin | Jadwal piket berubah / Katanya ada yang ribut | Apa yang terjadi dengan foto kalian? |
| 3 | di grup kelas semalam. | di lapangan tadi. / di grup lain, mungkin. | Di mana dan kapan foto itu dikirim? |

Kalau salah, petunjuk muncul untuk baris pertama yang keliru. Setelah benar ada 7 baris dialog (110–116). Pak Damar diperkenalkan sebagai guru tegas, dan Raka diminta menjemput Memet.

### A7. Ganti pemain ke Memet
`SwitchPerspective` (135, menyimpan `L04/reported`): layar tertutup, tahan 2 detik, teman-teman dipindah ke dekat BK, Aji dimatikan, Memet diaktifkan. Raka menghampiri paling lama 8 detik, lalu 4 baris dialog (149–152).

### A8. Jalan ke ruang BK
`Events/Level04CorridorWalk.cs`

- Jarak sekitar 110 m. Raka berjalan 1,55 m/detik, melambat kalau Memet tertinggal lebih dari 2,15 m, dan berhenti di 4,5 m.
- Ada 10 kalimat bersuara di jalan. Kalimat 8 sampai 10 (isi hati Memet) menunggu 45 % jarak ditempuh.
- **Kalau Memet bergegas, obrolan 1 sampai 7 dipotong** dan isi hatinya (8 sampai 10) mulai lebih awal sesuai kecepatan pemain (`NearOffice`). Kalimat 8 sampai 11 selalu diputar. Yang tiba lebih dulu diminta berhenti sebentar di depan pintu.
- Dalam jarak 1,8 m dari pintu muncul `[E] Ketuk pintu ruang BK`.
- Kalau jalur NavMesh gagal, objektif berubah menjadi "Pergi ke pintu ruang BK" dan pemain berjalan sendiri.

### A9. Pindah scene
Layar penutup dibawa lewat `DontDestroyOnLoad`, lalu scene B dimuat di baliknya (198–222). Kalau scene B tidak ada di build, langsung ke scene C.

## Bagian B · Pertemuan di BK

`Events/Level04RoomCutscene.cs` menempel otomatis saat scene dimuat (28) dan menyimpan `L04/office`.

Memet terkejut melihat Aji. Ia menuduh Aji melempar bukunya dan mau memukulnya. Pak Damar bertanya "Aji. Benar begitu kejadiannya?" Aji menjawab ingatannya berbeda, lalu membahas foto. Selesai langsung ke bagian C.

## Bagian C · Jawaban Memet

`Events/Level04BKDirector.cs`

1. Enam baris pembuka. Aji mengaku melempar buku, tetapi tidak mau memukul. Bu Ratna meneruskan kesaksian Fatimah, lalu Pak Damar menegur Aji dan memberi Memet giliran.
2. Tiga putaran. Tiap putaran: Aji bertanya, pemain **menangkis ejekan**, lalu mengisi kartu "KATAKAN SEJUJURNYA", dan Memet mengucapkan jawabannya.

**Tangkis ejekan** (`Events/Level04ShadowFight.cs`). Ejekan lama terbang ke arah Memet. Tekan tombolnya sebelum sampai: `J` `K` `I` `L`, atau `X` `A` `Y` `B` di gamepad, sama seperti duel Level 2.

| Putaran | Ejekan | Tombol per ejekan | Waktu |
|---|---:|---:|---:|
| 1 | 3 | 1 | 2,8 detik, ejekan pertama 4,4 |
| 2 | 3 | 2 | 3,1 detik |
| 3 | 4 | 3 | 3,5 detik |

Ejekan yang lolos datang lagi dengan tombol yang sama. Isi, tombol, dan waktunya ada di `Waves`.

**Kartu kata.** Pengecohnya alasan yang biasa dipakai, misalnya "Cuma bercanda, kok." Pertanyaan Aji tampil di atas kartu (kolom `hint`).

| Putaran | Pertanyaan Aji | Jawaban yang benar |
|---|---|---|
| 1 | Met, siapa yang edit fotoku waktu aku jatuh? | Aku yang / edit fotomu, Ji. / Itu nggak lucu. |
| 2 | Terus foto itu masuk ke grup. Siapa yang kirim? | Aku yang / kirim fotonya / ke grup kelas. |
| 3 | Semalam aku takut diketawain lagi, Met. Kalau kamu, takut apa? | Aku juga takut / diketawain, / kayak dulu. |

Data kartu ada di `Scenes/Levels/Level_04/RuangBK/BK_Sanggahan_1..3.asset`. Mode `OpenGuidedResponse` memakai 3 kesempatan di data itu, tetapi mengabaikan 75 detiknya.

3. **Meter tekanan** (`UI/Level04PressureView.cs`) naik ⅓ setiap putaran selesai. Ejekan yang lolos dan jawaban salah juga menaikkannya (`RaisePressure`). Tiga kali membuatnya penuh, lalu `TakeBreak` memutar dialog jeda dan mengulang putaran. Hitungan ejekan dan kartu terpisah. Kalau yang gagal kartunya, pemain tidak perlu menangkis lagi (`shadowsBeaten`).
4. Lima baris penutup (87–91). Pak Damar mendesak, Bu Ratna memberi waktu.
5. Setelah meter penuh, pemain menekan `E` (`A` di gamepad) berkali-kali untuk mendorong semua ejekan, sekitar 12 sampai 15 ketukan (`BreakFree`). Tidak ada batas waktu.
6. Memet meledak lalu menangis. Enam subtitle berjalan sendiri selama 37,8 detik (`BreakDown`, 222). Bisa dijeda, dan dilewati dengan menahan `E` 0,8 detik (`ReadSkip`).

Kalau kartu gagal dibuka karena datanya rusak, putaran itu dianggap selesai (75–76).

## Bagian D · Satu Bangku

`Events/Level04RoomCutscene.cs`, Timeline `Ruang BK - Satu Bangku`, 210 detik, 38 dialog. Menyimpan `L04/conversation` saat mulai.

| Detik | Isi |
|---|---|
| 0–47 | Memet mulai bercerita: dihadang anak SMA, ibunya tidak mau mendengar |
| 47–61 | Ingatan ayahnya yang kalah judi |
| 61–104 | Raka mengaku ikut tertawa. Pak Damar dan Bu Ratna menanggapi |
| 104–125 | Rencana lanjutan: bicara dengan orang tua Memet |
| 125–141 | Memet meminta maaf ke Aji. Radit meminta fotonya dihapus |
| **±140,7** | **Berhenti untuk quest HP Memet** |
| 141–193 | Sikka masuk, mengaku sebagai pengirim chat, Memet meminta maaf |
| 193–210 | Sikka duduk di sebelah Aji. Kalimat penutup Pak Damar |

### Quest "Tarik kirimanmu"
`UI/Level04PhoneQuest.cs:86`. Titik berhentinya dicari dari dialog RADIT yang memuat `hapus fotonya` (`RepairCue`, 87). **Kalau kalimat itu diubah, titiknya kembali ke angka tetap 140,70.**

1. Tandai ketiga foto (Bima, Radit, Aji). Kurang dari 3: "Masih ada foto yang belum dipilih. Lindungi ketiga temanmu."
2. Tulis pesan ke grup, satu pilihan per baris:

| Baris | Benar | Pengecoh |
|---|---|---|
| 1 | Maaf, aku sebar foto tanpa izin. | Aku cuma bercanda. / Kalian terlalu sensitif. |
| 2 | Tolong hapus fotonya | Simpan saja fotonya / Jadikan stiker saja |
| 3 | dan jangan sebar lagi. | dan kirim ke teman. / dan jangan bilang guru. |

3. "Pesan terkirim", tombol "Kembali ke BK", cutscene berlanjut.

Melewati cutscene sebelum detik 140,7 tetap membawa pemain ke quest ini, lalu cutscene lanjut dari detik 140,7. Quest tetap muncul walau game sedang lambat.

## Simpan, jeda, dan ulang di Level 4

| Pemain keluar saat | Lanjutkan membuka |
|---|---|
| Bagian A, sebelum laporan selesai | Bagian A dari awal |
| Bagian A, setelah laporan selesai | Langsung saat Raka menghampiri Memet |
| Bagian B atau C | Bagian B dari awal, kartu yang sudah benar hilang |
| Bagian D | Bagian D dari detik 0, termasuk quest HP |

| Momen | Jeda |
|---|---|
| Quest HP, tangkis ejekan, kartu kata, jalan bebas, cutscene Timeline, tangisan Memet | Bisa. HP disembunyikan selama jeda |
| Dialog, sapaan Bu Ratna (4 detik) | Tidak bisa |

**Ulangi** saat quest tarik foto memuat ulang seluruh bagian D, jadi 140 detik pertama terputar lagi.

## Kalau ingin menambah syarat kalah di Level 4

Pemilik proyek memilih **gagal lunak**, supaya orang yang berani bercerita tidak "dihukum" dengan layar gagal. Kartu BK sudah dipasang. Ide untuk bagian lain:

| Tempat | Ide | Titik kode |
|---|---|---|
| Siapkan bukti | Membuka curhat atau nomor HP 2 kali: Radit menegur, pilihan dikosongkan | `CheckEvidence`, `Level04PhoneQuest.cs:69` |
| Sampaikan laporan | Salah 3 kali: Bu Ratna meminta Aji menarik napas, pilihan dikosongkan | `Submit`, 156 |
| Kartu BK (**sudah dipasang**) | Jawaban salah menaikkan meter tekanan. Penuh: Bu Ratna memberi jeda, putaran itu diulang | event `IncorrectSubmitted` di `QuestKataUIController.cs:1110`, `Level04PressureView.SetPressure` |
| Kartu BK, versi tegas | Ganti `OpenGuidedResponse` dengan `OpenPuzzle(data, sukses, gagal, showBackdrop: true)` | `Level04BKDirector.cs:111`. Waktu 75 detik dan 3 hati sudah ada di datanya. Callback gagal harus dibuat |
| Pesan ke grup | "dan jangan bilang guru." memunculkan reaksi Pak Damar, bukan hanya petunjuk | `Submit`, 156 |

Kalau memakai layar gagal, contoh siap tiru ada di `Level03PhoneFlow.cs:232`: prefab `PhoneFailure` dibuat, lalu `TryShow` mengulang putaran yang sama.

## Epilog

`Campaign/EpilogueScene.cs`, `Epilog.playable`, 151 detik, 23 dialog. Tidak ada input selain melewati dan jeda. **Tidak ada menang atau kalah.**

1. Sebulan kemudian. Memet datang dan minta masuk bersama.
2. Memet membacakan janji kelas.
3. Basket: Memet menolong Bima berdiri dan memberinya bola terakhir.
4. Berbagi bekal, Sikka menggambar semua orang, foto bersama.
5. Suara batin Aji menutup cerita.

Setelah selesai: `CompleteStory` menandai cerita tamat, muncul layar "UNSEEN SIDE — TAMAT" dengan kalimat "Satu suara yang berani bisa mengubah satu kelas.", lalu kembali ke menu utama. Bingkai terakhir cutscene dipakai sebagai foto kelas di layar itu.
