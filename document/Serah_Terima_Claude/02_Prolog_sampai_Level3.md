# 02 · Prolog sampai Level 3

Kalimat lengkap setiap adegan ada di [05_Naskah_Dialog_Lengkap.md](05_Naskah_Dialog_Lengkap.md). Di sini hanya urutan, syarat, dan angkanya.

## Prolog

Pemain: Aji. **Tidak ada syarat kalah.**

| # | Tahap | Yang terjadi | Lanjut jika |
|---|---|---|---|
| 1 | Prologue | Aji dan Ayah di mobil, 56 detik | Cutscene selesai |
| 2 | Prologue Keluar Mobil | Turun di sekolah, bertemu Bima, 46 detik | Cutscene selesai |
| 3 | Tutorial | Kartu kontrol: gerak, lihat, lompat, lari, jeda, interaksi benda, bicara | Setiap kontrol dicoba |
| 4 | Bicara dengan Bima | 4 baris, jarak bicara 4 m | Dialog selesai |
| 5 | Ikuti Bima | Bima berjalan 3,2 m/detik, menunggu kalau Aji lebih dari 9 m di belakang | Masuk pemicu di pintu kelas |
| 6 | Masuk Kelas | Aji memperkenalkan diri | Cutscene selesai |
| 7 | Perkenalan | Bebas berjalan, ajak bicara 7 teman, 2 baris per orang | 7/7: Bima, Laura, Memet, Vivi, Radit, Fatimah, Raka |
| 8 | Tanya Sikka, Istirahat, Pulang Bersama | Bangku Sikka kosong, Memet mendorong Bima, tiga teman saling cerita | Cutscene selesai, lalu Level 1 |

Kode: `UI/ControlTutorialController.cs`, `UI/TutorialBimaDialogueScenario.cs`, `Prologue/TutorialBimaGuide.cs`, `Prologue/PrologueFlow.cs`, `Prologue/PrologueCinematics.cs`.

## Level 1 · Quest Bima

Pemain: Aji. Langkah ada di `Data/LevelOnePRD/Level01_HariKedua.asset`, pengaturnya `Core/LevelOne/LevelOneDirector.cs` dan `Events/LevelOneDayTwoFlow.cs`.

| # | Langkah | Yang terjadi | Lanjut jika |
|---|---|---|---|
| 1 | Pembukaan | Cutscene bel istirahat, 34 detik | Selesai |
| 2 | `greet` | Sapa Bima di kelas | Dialog selesai |
| 3 | `incident` | Bima mengambil bekal lalu memandu ke kantin. Kalau Aji melenceng, Bima menegur setelah 1,5 detik dan menunggu di jarak 10 m | Tiba di kantin |
| 4 | Kantin | Memet dan Raka merebut bekal dan botol, 39 detik | Selesai |
| 5 | `clue` | Otomatis: Aji menenangkan Bima, lalu kartu "Temukan Barang Bima" | Selesai |
| 6 | `words` | Susul Memet dan Raka, lalu kartu kata "Tegur Memet dan Raka" | Kartu benar |
| 7 | `bottle` | Cari botol di atas tumpukan peti belakang kantin, harus melompat. Petunjuk muncul setelah 25 detik | Botol diambil |
| 8 | Pengejaran | Memet mengejar 3,8 m/detik. Ambil bekal di VIII B, lalu ia menjadi 4,8 m/detik | Sampai zona aman kantin |
| 9 | `return` | Kembalikan barang, cutscene 18 detik | Botol, bekal, dan zona aman lengkap |
| 10 | `report` | Lapor ke Bu Ratna | Dialog selesai |

**Menang:** laporan ke Bu Ratna selesai.

**Kalah:**

- *Tertangkap Memet.* Jarak kurang dari 0,85 m tanpa penghalang (`LevelOneDayTwoFlow.cs:1539`). Ada jeda aman 1,8 detik. Ulang dari titik botol atau titik bekal, barang tetap dipegang (`LevelOneDirector.cs:618`).
- *Kartu kata gagal.* Waktu 75 detik habis atau 3 hati habis. Ulang kartu itu saja.

## Level 2 · Quest Radit

Pemain: Aji.

### Bagian 1, perpustakaan

| # | Tahap | Yang terjadi | Lanjut jika |
|---|---|---|---|
| 1 | Pembukaan | Bu Ratna memberi tugas, Memet mengambil kacamata Radit, 62 detik | Selesai |
| 2 | Ke perpustakaan | Ikuti Radit, lalu cutscene 38 detik | Selesai |
| 3 | Cari kacamata | 4 rak, letaknya acak dan tersimpan. Tahan tombol 2 detik dalam jarak 1,4 m | Rak yang benar |
| 4 | Pilih Respons | 2 pertanyaan Memet | Keduanya benar |
| 5 | Kembalikan | Ambil kacamata, serahkan ke Radit, selingan menulis rangkuman | Selesai |
| 6 | Ke kelas | Ikuti Radit, bicara dengan Memet, cutscene 30 detik | Selesai |

**Patroli Memet** (`Events/LibraryPatrol.cs:93`)

- Mendengar Aji berlari dalam 6,5 m, melihat dalam 6,2 m, bertambah sampai 8,2 m kalau curiga.
- Kewaspadaan penuh setelah sekitar 1,3 detik terlihat, atau 0,8 detik kalau Aji sedang memeriksa rak. Setelah itu Memet bertanya, dengan 4 jawaban acak dan 20 detik.

| Jawaban | Kecurigaan |
|---|---:|
| Tenang dan masuk akal | −25 % |
| Pilihan kedua | +25 % |
| Pilihan ketiga | +35 % |
| Menantang, atau waktu habis | +50 % |

Di atas 60 % Memet mengikuti Aji 4 detik. Di 100 % Aji kembali ke titik awal pencarian dan kecurigaan menjadi nol, tetapi rak yang sudah dicek tetap ditandai. **Ini gagal lunak, tanpa layar gagal.**

**Pilih Respons** (`LevelOneDayTwoFlow.cs:1172`): 3 nyawa, 75 detik untuk dua pertanyaan. Habis berarti layar gagal, lalu ulang dari pertanyaan pertama.

### Bagian 2, duel di kelas

`Events/ClassroomDuel.cs`, 60 detik, 4 nyawa.

| Waktu tersisa | Kejadian |
|---|---|
| 60 → 20 | Hindari pukulan dengan 2 tombol berurutan. Waktu tombol pertama 5,2 detik, makin cepat 0,9 detik, paling sedikit 2 sampai 2,6 detik |
| setelah 2 hindaran bersih | Aji bisa mendorong Memet dengan `E` |
| ≤ 25 (≤ 38 setelah mendorong) | Pilihan respons 15 detik. Hanya memengaruhi kalimat dan bantuan Raka |
| ≤ 20 | Memet frustrasi, kombinasi menjadi 3 tombol |
| ≤ 10 | Fatimah datang ke pintu |
| 0, atau `E` di pintu | Lepas dari cengkeraman: `Spasi` 12 kali dalam 7 detik |

**Menang:** lepas, lalu berjalan bersama Fatimah dan lapor ke Bu Ratna.

**Kalah:** 4 nyawa habis. Tombol salah, terlambat, atau gagal lepas masing-masing −1. Ulang dari awal duel, tanpa pembukaan.

## Level 3 · Memet dan Raka

### Bagian 1

| # | Scene | Pemain | Yang terjadi | Kalah |
|---|---|---|---|---|
| 1 | Cutscene Pulang sekolah | | Memet dan Raka pulang, 105 detik | |
| 2 | Level03 MemetHouse | Memet | Orang tua bertengkar soal judi. Taruh tas, bicara dengan Ayah dan Ibu, masuk kamar, buka HP | Tidak ada |
| 3 | level03_Hp | Memet | 3 putaran (Bima, Radit, Aji): pilih 1 dari 3 foto, lalu cari kata perundungan di kartu | Waktu atau 3 hati habis, ulang putaran itu |
| 4 | level03_Hp_Aji | Aji | Baca 3 kiriman dan balasannya, chat Fatimah, susun balasan, chat Raka, chat "Anonim" (Sikka) | Tidak ada layar gagal, balasan disusun ulang |

Foto dan tulisan pilihan pemain dikirim lewat `Events/Level03PhoneExchange.cs` dan muncul lagi di Level 4.

### Bagian 2

Pemain: Aji. `Events/Level03PartTwoDirector.cs`, tahap di baris 48.

| # | Tahap | Yang terjadi | Kartu kata |
|---|---|---|---|
| 1 | `MeetRaka` | Raka bercerita, cutscene gang 23 detik | |
| 2 | `InviteBima` | Ajak Bima | "Aku tahu kamu takut, Bim…" |
| 3 | `FindBottle` | 3 tong berurutan: perpus, lapangan, belakang kantin. Botol **selalu** di tong terakhir | |
| 4 | `ReturnBottle`, `InviteRadit` | Kembalikan botol, ajak Radit | "Aku ngerti kamu cemas, Dit…" |
| 5 | `SearchTrees`, `TakeGlasses`, `ReturnGlasses` | 3 pohon berurutan, kacamata di yang terakhir | |
| 6 | `InviteFatimah` | Ajak Fatimah | "Fat, boleh minta tolong?…" |
| 7 | `ReturnToRaka` | Semua berkumpul, Raka meminta maaf | |

**Menang:** semua berkumpul. **Kalah:** tidak ada layar gagal. Kartu gagal mengulang tahap itu, jadi dialog sebelum kartu diputar lagi (baris 414–419).

**Tiap tahap bagian 2 punya titik simpan.** Lanjutkan membuka tahap terakhir. Ulangi di menu jeda mulai dari bertemu Raka.
