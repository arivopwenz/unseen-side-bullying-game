# 05 · Naskah dialog lengkap

Dokumen ini dibuat otomatis oleh [alat/buat_naskah.py](alat/buat_naskah.py) dari aset dan kode. Jangan sunting di sini: ubah di sumbernya, lalu jalankan ulang skripnya.

- **Cutscene**: teks ada di klip Timeline. Mengubah teks berarti rekaman suaranya ikut tidak cocok.
- **Dari kode**: nomor baris menunjuk ke berkas C#. `_layar_` = teks antarmuka atau objektif, bukan ucapan. `{…}` diisi saat game berjalan, ` / ` = baris baru.
- **Kartu kata**: urutan pilihan diacak saat bermain.

| Bagian | Baris ucapan |
|---|---:|
| Prolog | 68 |
| Level 1 | 66 |
| Level 2 | 116 |
| Level 3 | 130 |
| Level 4 | 140 |
| Epilog | 24 |
| Dipakai bersama | 5 |

## Prolog

### Cutscene: Prologue (di mobil)

Berkas `Prologue/cutscene/Scene Prologue/Prologue.playable` · 11 dialog · panjang 56.3 detik

| Detik | Lama | Pembicara | Dialog |
|---:|---:|---|---|
| 0.6 | 5.8 | Ayah | Aji, Ayah dipindah tugas ke sini. Jadi Aji juga harus pindah sekolah. |
| 6.4 | 4.3 | Aji | Aji kangen teman-teman lama, Yah. Kenapa harus ikut pindah? |
| 10.7 | 6.1 | Ayah | Supaya kita tetap bersama. Ayah tahu, memulai lagi itu tidak mudah. |
| 16.9 | 5.3 | Aji | Iya, Aji mengerti. Tapi... nanti Aji punya teman, kan? |
| 22.1 | 6.7 | Ayah | Berteman itu seperti menanam bunga. Mulai dari menyapa, lalu rawat dengan kebaikan. |
| 28.9 | 7.8 | Ayah | Kata-kata bisa melukai. Kalau takut atau diganggu, cerita ke guru dan Ayah. Jangan dipendam. |
| 36.7 | 4.9 | Ayah | Jadilah anak baik, ya. Jangan nakal atau ikut mengejek teman. |
| 41.6 | 4.7 | Aji | Aji akan coba, Yah. Kalau ada teman sendirian, Aji ajak main. |
| 46.3 | 3.3 | Ayah | Nah, itu baru jagoan Ayah! |
| 49.6 | 1.8 | Aji | Terima kasih, Yah. |
| 51.4 | 4.4 | Ayah | Iya, Aji. Setelah ini kita sampai di sekolah barumu. |

### Cutscene: Prologue Keluar Mobil

Berkas `Prologue/cutscene/Scene Prologue/Prologue Turun mobil.playable` · 15 dialog · panjang 46.1 detik

| Detik | Lama | Pembicara | Dialog |
|---:|---:|---|---|
| 1.1 | 3.1 | Ayah | Sebentar lagi sampai di sekolah baru, Aji. |
| 4.2 | 2.4 | Aji | Berhenti di sebelah kiri aja, Yah. |
| 7.2 | 2.4 | Ayah | Aji, hati-hati, ya, Nak. |
| 9.7 | 2.7 | Ayah | Ayah selalu mendoakan Aji. |
| 12.6 | 2.0 | Aji | Terima kasih, ya, Yah! |
| 14.9 | 2.2 | Ayah | Jadi anak baik, ya, Aji. |
| 17.1 | 1.7 | Ayah | Ayah pergi dulu, ya! |
| 18.8 | 1.7 | Ayah | Assalamualaikum. |
| 20.5 | 1.9 | Aji | Waalaikumsalam. |
| 28.8 | 1.3 | Bima | Kamu siapa? |
| 30.1 | 2.7 | Aji | Aku murid baru. Namamu siapa? |
| 32.9 | 2.7 | Bima | Hai, aku Bima. Salam kenal! |
| 35.6 | 2.7 | Aji | Aku Aji. Salam kenal, Bima! |
| 38.3 | 3.9 | Aji | Oh ya, Bima, maukah kamu memanduku ke kelas VIII A? |
| 42.2 | 3.3 | Bima | Boleh, Aji! Aku juga kelas VIII A! |

### Dari scene: Tutorial, bicara dengan Bima

Tersimpan di komponen scene `Prologue/Tutorial.unity` (ubah lewat Inspector).

| Pembicara | Dialog |
|---|---|

### Dari kode: Tutorial

`Scripts/UI/TutorialBimaDialogueScenario.cs`

| Baris | Pembicara | Teks |
|---:|---|---|
| 48 | _layar_ | Dekati Bima untuk berangkat ke Kelas VIII A |
| 49 | _layar_ | Menuju pintu Kelas VIII A untuk mengikuti Bima |
| 50 | _layar_ | / <size=15><i>(Tekan E / A / Enter untuk lanjut)</i></size> |
| 147 | _layar_ | Bicara dengan Bima |

### Cutscene: Masuk Kelas

Berkas `Prologue/cutscene/Scene Masuk kelas/MasukKelas.playable` · 4 dialog · panjang 26.9 detik

| Detik | Lama | Pembicara | Dialog |
|---:|---:|---|---|
| 2.3 | 6.9 | Bu Ratna | Anak-anak, hari ini ada teman baru. Aji, silakan maju dan perkenalkan dirimu. |
| 9.3 | 5.1 | Aji | Selamat pagi, semuanya. Namaku Aji. Aku baru pindah ke sini. |
| 16.2 | 4.9 | Aji | Aku senang bisa sekelas dengan kalian. Semoga kita bisa jadi teman, ya. |
| 21.1 | 4.6 | Memet | Pede amat anak baru itu. Baru juga masuk kelas. |

### Dari scene: Perkenalan, tujuh teman kelas

Tersimpan di komponen scene `Prologue/Perkenalan.unity` (ubah lewat Inspector).

| Pembicara | Dialog |
|---|---|
| Bima | Aji, kita sekelas! Kalau bingung, tanya aku saja. |
| Aji | Makasih sudah nemenin, Bim. |
| | |
| Laura | Hai, aku Laura. Nanti aku tunjukin jadwal kelas. |
| Aji | Boleh. Terima kasih, Laura. |
| | |
| Memet | Nama gue Memet. |
| Aji | Gue Aji. Salam kenal. |
| | |
| Vivi | Aku Vivi. Kalau ke kantin, biasanya aku bareng Fatimah. |
| Aji | Salam kenal, Vivi. |
| | |
| Radit | Aku Radit. Biasanya aku duduk di sini. |
| Aji | Salam kenal, Radit. |
| | |
| Fatimah | Aku Fatimah. Selamat datang di VIII A, Aji. |
| Aji | Terima kasih, Fatimah. |
| | |
| Raka | Raka. Kamu baru pindah ke sini, ya? |
| Aji | Iya. Salam kenal, Raka. |
| | |

### Dari kode: Perkenalan (objektif)

`Scripts/Prologue/PrologueFlow.cs`

| Baris | Pembicara | Teks |
|---:|---|---|
| 45 | _layar_ | Close map |
| 288 | _layar_ | Bicara dengan Bima |
| 289 | _layar_ | Ikuti Bima ke arah Kantin |
| 290 | _layar_ | Buka peta dan pilih Kantin |
| 291 | _layar_ | Pergi ke Kantin |
| 292 | _layar_ | Buka peta dan pilih Kelas VIII A |
| 293 | _layar_ | Pergi ke Kelas VIII A |
| 294 | _layar_ | Temui Bu Ratna |
| 295 | _layar_ | Berkenalan dengan teman kelas  {introduced.Count}/{requiredClassmates} |

### Cutscene: Tanya Sikka

Berkas `Prologue/cutscene/Scene Masuk kelas/TanyaSikka.playable` · 4 dialog · panjang 15.4 detik

| Detik | Lama | Pembicara | Dialog |
|---:|---:|---|---|
| 0.7 | 2.9 | Aji | Bim, bangku itu kok kosong? |
| 3.6 | 5.0 | Bima | Itu tempat Sikka. Dia biasanya baru masuk kalau udah ada guru. |
| 8.7 | 2.3 | Aji | Kenapa harus nunggu guru? |
| 11.0 | 3.3 | Bima | Nggak tahu, Ji. Dia nggak pernah cerita. |

### Cutscene: Istirahat

Berkas `Prologue/cutscene/Scene Masuk kelas/Istirahat.playable` · 12 dialog · panjang 64.3 detik

| Detik | Lama | Pembicara | Dialog |
|---:|---:|---|---|
| 1.9 | 5.6 | Bu Ratna | Sudah waktunya istirahat. Kalian boleh keluar. Jangan berlarian di koridor, ya. |
| 15.9 | 3.7 | Memet | Mau ke mana, Bim? Kamu sama Radit di kelas aja. |
| 19.6 | 2.6 | Raka | Dengar, kan, Dit? Balik ke bangku! |
| 22.2 | 2.3 | Radit | Kita cuma mau ke kantin, Rak. |
| 24.5 | 3.6 | Bima | Nggak mau! Kami juga boleh keluar. Minggir, Met! |
| 28.1 | 1.5 | Memet | Ngeyel, ya? |
| 29.6 | 2.1 | Radit | Bim! Kamu nggak apa-apa? |
| 31.7 | 4.2 | Aji (dalam hati) | Kok Bima didorong? Sebenarnya ada apa di sini? |
| 41.9 | 5.2 | Aji | Bim, aku lihat tadi. Aku kaget dan nggak tahu harus ngomong apa. |
| 47.1 | 5.1 | Bima | Aku cuma mau istirahat. Tadi aku takut mereka makin marah. |
| 52.2 | 4.4 | Aji | Kamu mau ke kantin? Aku bisa temani. Kita cari Radit juga. |
| 56.6 | 4.5 | Bima | Mau. Makasih, Ji. Aku nggak mau jalan sendiri dulu. |

### Cutscene: Pulang Bersama

Berkas `Prologue/cutscene/Scene Masuk kelas/Pulang Bersama.playable` · 8 dialog · panjang 42.0 detik

| Detik | Lama | Pembicara | Dialog |
|---:|---:|---|---|
| 2.7 | 4.9 | Radit | Bim, tadi pas Memet dorong kamu... aku malah diem. |
| 7.7 | 5.1 | Bima | Aku denger kamu manggil, Dit. Cuma... kakiku gemeteran. |
| 12.9 | 5.8 | Radit | Aku juga takut. Tiap bel istirahat, aku lihat dulu Memet ada di pintu apa nggak. |
| 18.8 | 2.5 | Aji | Kalian sering digituin sama Memet? |
| 21.4 | 6.3 | Bima | Iya... tiap dia deket mejaku, aku buru-buru nyimpen bekal. Takut diambil. |
| 27.8 | 5.0 | Radit | Aku pernah mau cerita ke Bu Ratna... tapi takut Memet tahu. |
| 32.8 | 4.1 | Aji | Makasih udah cerita, ya. Besok kita masuk bareng, yuk? |
| 36.9 | 2.7 | Bima | Iya. Tungguin aku, ya! |

## Level 1

### Cutscene: Istirahat hari kedua

Berkas `Level_01/cutscene/Istirahat.playable` · 6 dialog · panjang 34.4 detik

| Detik | Lama | Pembicara | Dialog |
|---:|---:|---|---|
| 0.1 | 4.1 | Aji | (Hari kedua. Akhirnya istirahat!) |
| 4.2 | 3.1 | Bu Ratna | Cukup sampai di sini. Tutup bukunya, ya. |
| 7.2 | 3.4 | Bu Ratna | Silakan istirahat. Jangan lari di lorong, ya! |
| 10.7 | 1.9 | Vivi | Baik, Bu! |
| 29.3 | 2.3 | Aji | (Eh, Bima masih di sini.) |
| 31.7 | 2.1 | Aji | (Aku sapa dulu, ah.) |

### Dari aset: langkah misi Level 1

`Assets/_Game/Data/LevelOnePRD/Level01_HariKedua.asset`

| Langkah | Pembicara | Dialog |
|---|---|---|
| greet | Bima | Ji, bel istirahat udah bunyi. Mau ke kantin bareng? |
| greet | Aji | Yuk, Bim. Aku ikut. |
| greet | Bima | Sebentar, aku ambil bekal sama botol minumku dulu. |
| clue | Aji | Bim, aku bantu cari botolmu. Terakhir kamu lihat Memet ke mana? |
| clue | Bima | Dia pergi ke taman sama Raka, Ji. Aku tunggu di sini. |
| clue | Aji | Oke. Kita cari di tempat aman, ya. |
| return | Aji | Ini botol dan bekalmu, Bim. |
| return | Bima | Makasih. Aku masih takut nanti diambil lagi. |
| report | Aji | Bu Ratna, Memet dan Raka mengambil bekal dan botol Bima lalu mengintimidasinya. |
| report | Bu Ratna | Terima kasih sudah berani cerita, Aji dan Bima. Mengambil barang teman dan mengintimidasi itu tidak boleh dibiarkan. |
| report | Bima | Aku takut nanti kejadian lagi, Bu. |
| report | Bu Ratna | Ibu akan menindaklanjuti dan memastikan kamu terlindungi di sekolah. Kamu tidak harus menghadapi ini sendirian. |
| report | Aji (batin) | Membantu teman bukan berarti melawan sendirian, tapi menemani dan melibatkan orang dewasa yang bisa melindungi. |

### Cutscene: Kantin, bekal direbut

Berkas `Level_01/cutscene/Scene Canteen/Canteen.playable` · 11 dialog · panjang 39.1 detik

| Detik | Lama | Pembicara | Dialog |
|---:|---:|---|---|
| 1.0 | 3.1 | Bima | Ji, kita duduk di dekat kantin aja, yuk. |
| 5.0 | 2.8 | Bima | Ibu bikinin aku nasi goreng pagi ini. |
| 8.6 | 3.3 | Aji | Pantesan dari tadi wangi banget. |
| 12.0 | 2.9 | Bima | Mau coba? Nanti kita bagi dua. |
| 15.7 | 2.2 | Memet | Bim! Tunggu dulu! |
| 18.4 | 2.6 | Raka | Wah, bawa bekal apa, nih? |
| 21.5 | 2.4 | Memet | Sini, aku lihat sebentar. |
| 24.5 | 3.1 | Bima | Nggak, Met. Aku mau makan sama Aji. |
| 28.0 | 2.9 | Bima | Hei! Balikin! Itu bekalku! |
| 32.9 | 2.0 | Raka | Ayo, Met! Cepat! |
| 35.6 | 2.6 | Memet | Kalau mau, cari sendiri! |

### Dari kode: Alur Level 1

`Scripts/Core/LevelOne/LevelOneDirector.cs`

| Baris | Pembicara | Teks |
|---:|---|---|
| 73 | _layar_ | [{InteractPrompt}] Objek   [{StoryInput.TalkKey}] Bicara |
| 74 | _layar_ | [{PausePrompt}] Jeda |
| 79 | _layar_ | [{label}] {caption} |
| 286 | Aji | Dit, kita ke perpustakaan bareng, yuk? |
| 286 | Radit | Yuk, Ji. Ikuti aku. |
| 408 | _layar_ | Cari botol dan bekal Bima terlebih dahulu. |
| 415 | _layar_ | Pergi ke tempat yang aman terlebih dahulu sebelum menyerahkan barang Bima. |
| 426 | Aji | Bim, ini botol sama bekalmu. |
| 427 | Bima | Makasih, Ji. |
| 428 | Aji | Kalau kamu mau, kita cerita ke Bu Ratna bareng. |
| 429 | Bima | Iya, aku mau. |
| 485 | _layar_ | Lanjutkan ke level berikutnya. |
| 497 | _layar_ | Menurut Raka, botol Bima ada di atas tumpukan peti di {dayTwo.BottleSearchLocation}. Bekalnya ada di meja kelas VIII B. |
| 502 | Aji | Met, Rak! Mana barangnya Bima? |
| 503 | Memet | Udah nggak ada sama kita. |
| 504 | Aji | Kalian taruh di mana? |
| 505 | Raka | Udahlah, Ji. Kita cuma bercanda. |
| 506 | Memet | Ngapain sih kamu ikut campur? |
| 522 | _layar_ | Adegan kantin gagal dimuat. Dekati penanda dan gunakan tombol interaksi untuk mencoba lagi. |
| 554 | _layar_ | Temukan Barang Bima / Susul Memet dan Raka untuk mengetahui keberadaan botol dan bekal Bima. |
| 564 | Bima | Yah... bekal sama botolku dibawa mereka lagi. |
| 565 | Aji | Kamu nggak apa-apa, Bim? |
| 566 | Bima | Aku nggak apa-apa, Ji. Cuma... itu bekal dari ibuku. |
| 567 | Aji | Tunggu di tempat ramai, ya. Tadi aku lihat mereka pergi ke arah sana. |
| 568 | Bima | Hati-hati, Ji. |
| 615 | _layar_ | Memet menyusul Aji. Coba lagi dan cari tempat aman. |
| 716 | Aji | Bu, boleh ambil botol biru berlabel Bima di rak? / Petugas kantin: Boleh. Saya dampingi, ya. Tunggu di sisi pengunjung; jangan masuk area kerja. |
| 719 | _layar_ | Botol biru berlabel Bima terlihat di rak. Minta izin petugas sebelum mengambilnya. Pilih AMBIL setelah mendapat izin. |
| 720 | _layar_ | Area kerja kantin. TANYA petugas di penanda Petugas Kantin dahulu; Aji tidak masuk tanpa izin. |
| 721 | _layar_ | BOTOL BIMA diperoleh. Petugas menyerahkan botol dari area kerja. Barang milik teman harus dikembalikan. |
| 725 | _layar_ | Kotak bekal Bima ada di bawah bangku terbuka. Aman dijangkau. Gunakan AMBIL untuk menyimpannya. |
| 726 | _layar_ | BEKAL BIMA diperoleh. Tidak perlu mengejar Memet ke tempat sepi. |
| 728 | Aji | Ini bukan barang Bima, jangan kuambil. / Tas ini tetap di tempatnya. Menghormati barang orang lain juga bagian dari membantu. |
| 729 | _layar_ | Jejak langkah menuju bangku pojok terbuka (P5). Coba periksa bagian bawah bangku. |
| 730 | Fatimah | Memet melewati sisi meja ini. Aku lihat botol biru dekat rak troli (P3); bekalnya mungkin dekat bangku pojok (P5). |
| 752 | _layar_ | Level 1 selesai |
| 756 | _layar_ | Bagian 1 selesai. |
| 758 | _layar_ | Ajak Radit ke perpustakaan. |
| 759 | _layar_ | Sapa Bima di kelas. |
| 760 | _layar_ | Tunggu Bima mengambil bekalnya. |
| 762 | _layar_ | Susul Memet dan Raka. |
| 763 | _layar_ | Cari botol Bima di {dayTwo.BottleSearchLocation}. |
| 764 | _layar_ | Hindari Memet dan ambil bekal di kelas VIII B. |
| 765 | _layar_ | Pergi ke tempat yang aman. |
| 766 | _layar_ | Kembalikan botol dan bekal kepada Bima. |
| 767 | _layar_ | Temui Bu Ratna bersama Bima. |

### Dari kode: Kejar-kejaran, zona aman, panduan Bima

`Scripts/Events/LevelOneDayTwoFlow.cs`

| Baris | Pembicara | Teks |
|---:|---|---|
| 207 | Bima | Eh, Ji! Kantinnya lewat sini. |
| 208 | Bima | Mau ke mana, Ji? Ayo, nanti keburu bel masuk. |
| 209 | Bima | Aku tunggu di sini, ya. |
| 211 | Bima | Nah, ayo lanjut! |
| 215 | _layar_ | taman dekat pohon besar |
| 253 | _layar_ | Ikuti Radit menuju perpustakaan. |
| 254 | _layar_ | Tanya {StudentName} tentang perundungan ({director.Progress.corridorInterviews}/2). Bima menunggu di koridor. |
| 255 | _layar_ | Ikuti Bima menuju kantin. |
| 292 | Aji | Sudah aman di dekat orang dewasa. Sekarang kembalikan barang Bima. |
| 297 | Ibu Kantin | Kamu aman di sini. Lanjutkan ambil bekal Bima di kelas VIII B saat jalan aman. |
| 331 | _layar_ | Cari di |
| 334 | _layar_ | Botol Bima (di atas tumpukan peti) |
| 339 | _layar_ | Tempat Aman · Kantin |
| 349 | Memet (teriak) | Woy, awas kau, Ji! |
| 350 | Memet (teriak) | Woy! Tunggu dulu, Ji! |
| 351 | Memet (teriak) | Jangan lari, Ji! Sini kau! |

### Dari kode: Pertemuan dan pengejaran

`Scripts/Events/LevelOneDayTwoFlow.cs`

| Baris | Pembicara | Teks |
|---:|---|---|
| 1611 | Aji | Coba cek tumpukan peti di {bottleSearchLocation}. |
| 1791 | Bima | Eh, Ji! Kantinnya lewat sini. |
| 1897 | Raka | Met, udahlah. Jangan bikin masalah lagi. |
| 1912 | Memet | Woy! Tunggu dulu, Ji! |

### Kartu kata: Level 1

`Assets/_Game/Data/LevelOnePRD/WRD_L01_01.asset` · 75 detik · 3 kesempatan

- Judul: Tegur Memet dan Raka
- Konteks: Minta Memet dan Raka mengembalikan barang Bima tanpa mengejek mereka.
- Petunjuk: Tegur mereka dan minta barang Bima kembali.
- Umpan balik: Sebutkan apa yang salah dan minta mereka mengembalikan barang Bima.
- Kalimat jadi: **Kalian ambil barang Bima tanpa izin. Itu salah. Tolong kembalikan, ya.**
- Kolom `response`: Raka: Met, udahlah. Kayaknya kita keterlaluan. Memet: Terserah! Raka: Ji, botolnya ada di atas tumpukan peti. Bekalnya ada di meja kelas VIII B. Memet: Rak! Kenapa kamu kasih tahu dia?!

| Kotak | Benar | Pengecoh |
|---|---|---|
| Apa yang terjadi? | Kalian ambil barang Bima | Kalian bantu Bima / Bima kasih barangnya |
| Apa yang salah? | tanpa izin. Itu salah. | buat lucu-lucuan saja. / dan itu nggak masalah. |
| Apa yang diminta? | Tolong kembalikan, ya. | Simpan saja dulu. / Sembunyikan lagi, yuk. |

### Cutscene: Botol dan bekal dikembalikan

Berkas `Level_01/cutscene/Scene Botol bima/Cutscene BotolTimeline.playable` · 4 dialog · panjang 17.6 detik

| Detik | Lama | Pembicara | Dialog |
|---:|---:|---|---|
| 2.0 | 2.9 | Aji | Bim, ini botol sama bekalmu. |
| 7.6 | 3.5 | Bima | Makasih, Ji. Aku kira bekalnya hilang. |
| 11.2 | 2.3 | Aji | Yuk, cerita ke Bu Ratna bareng. |
| 13.5 | 3.7 | Memet | Aduh… mereka mau cerita ke Bu Ratna. |

## Level 2

### Cutscene: Bu Ratna memberi tugas

Berkas `Level_02/Cutscene/Intro Bu Guru beri tugas.playable` · 11 dialog · panjang 62.0 detik

| Detik | Lama | Pembicara | Dialog |
|---:|---:|---|---|
| 0.6 | 2.0 | Bu Ratna | Selamat pagi, anak-anak. |
| 2.6 | 3.7 | Bu Ratna | Hari ini kalian akan belajar di perpustakaan. |
| 6.3 | 3.3 | Bu Ratna | Ibu berikan kalian tugas merangkum buku. |
| 9.5 | 3.1 | Bu Ratna | Bukunya bebas dan dikumpulkan nanti. |
| 12.6 | 4.6 | Bu Ratna | Kalian bisa berkeliling di perpustakaan dan membaca buku di sana. |
| 17.2 | 4.0 | Bu Ratna | Ibu berpesan, jagalah satu sama lain. |
| 22.0 | 3.3 | Bu Ratna | Jangan berbuat nakal dan membuli teman! |
| 34.6 | 3.5 | Memet | Oi, Kacamata! Sekarang kan ada tugas, nih. |
| 38.1 | 2.5 | Memet | Kerjain, ya, kayak biasa! |
| 41.6 | 2.7 | Memet | Kacamatamu jadi jaminannya, ya! |
| 48.8 | 3.8 | Radit | Aduh! Iya, Met. Nanti aku kerjain. |

### Cutscene: Perpustakaan

Berkas `Level_02/Cutscene/Perpustakaan Membaca.playable` · 10 dialog · panjang 38.0 detik

| Detik | Lama | Pembicara | Dialog |
|---:|---:|---|---|
| 1.9 | 2.1 | Aji | Dit, ayo nyari buku! |
| 4.0 | 3.0 | Radit | Kamu duluan aja, Ji. Aku mau ngerjain. |
| 7.0 | 3.3 | Aji | Bukumu ada dua, Dit? Itu punya siapa? |
| 10.3 | 3.5 | Radit | Jangan bilang siapa-siapa, Ji. Ini punya Memet. |
| 13.8 | 2.8 | Aji | Kamu dipaksa ngerjain sama si Memet, Dit? |
| 17.9 | 3.1 | Radit | Iya, Ji. Kacamataku diambil Memet. |
| 21.1 | 3.7 | Radit | Aku harus ngerjain tugasnya biar kacamataku kembali. |
| 25.4 | 2.8 | Aji | (Gawat! Aku harus membantu Radit.) |
| 28.2 | 4.0 | Aji | (Itu Memet. Sepertinya dia menyembunyikan di sana.) |
| 33.8 | 3.3 | Aji | Mungkin kacamatamu disembunyikan di sana, Dit. |

### Dari kode: Mencari kacamata dan kecurigaan Memet

`Scripts/Events/LevelOneDayTwoFlow.Library.cs`

| Baris | Pembicara | Teks |
|---:|---|---|
| 29 | _layar_ | Memet mengikuti Aji |
| 29 | _layar_ | Berlindung di balik rak! |
| 30 | _layar_ | Berjalan pelan di dekat rak |
| 140 | Aji (batin) | Cuma ada buku cerita di sini. |
| 141 | Aji (batin) | Rak ini berisi kamus. |
| 142 | Aji (batin) | Ini tumpukan majalah. |
| 143 | Aji (batin) | Di sini cuma ada buku pelajaran. |
| 161 | Aji | Itu kacamata Radit! |
| 162 | Memet | Apa sih, Ji? Ikut campur mulu! |
| 163 | Aji | Aku harus bicara sama Memet. Radit butuh kacamatanya. |
| 276 | Memet (curiga) | Ji, dari tadi kamu mondar-mandir. Cari apa? |
| 277 | Aji (pilihan) | Aku cari bahan tugas, Met. |
| 277 | Aji (pilihan) | Aku cuma lewat. |
| 277 | Aji (pilihan) | Kamu ngapain di sini? |
| 277 | Aji (pilihan) | Aku mengawasi kamu. |
| 282 | Memet (curiga) | Katanya cari bahan tugas. Kok masih di sini? |
| 283 | Aji (pilihan) | Aku masih cek beberapa rak. |
| 283 | Aji (pilihan) | Aku nggak cari buku. |
| 283 | Aji (pilihan) | Aku tadi cuma lewat. |
| 283 | Aji (pilihan) | Urus saja tugasmu! |
| 289 | Memet (curiga) | Katanya cuma lewat. Kenapa balik lagi? |
| 290 | Aji (pilihan) | Sebenarnya aku mau bantu Radit. |
| 290 | Aji (pilihan) | Aku salah jalan lagi. |
| 290 | Aji (pilihan) | Siapa yang balik? |
| 290 | Aji (pilihan) | Kamu ikuti aku, ya? |
| 295 | Memet (curiga) | Kamu sama Radit lagi ngapain, Ji? |
| 296 | Aji (pilihan) | Kami lagi cari bahan tugas. |
| 296 | Aji (pilihan) | Aku nggak kenal dia. |
| 296 | Aji (pilihan) | Aku cuma lewat. |
| 296 | Aji (pilihan) | Kami mau mengadukanmu! |
| 301 | Memet (curiga) | Kamu dari tadi lihat ke rak itu. Ada apa? |
| 302 | Aji (pilihan) | Aku mau bantu Radit belajar. |
| 302 | Aji (pilihan) | Aku nggak lihat apa-apa. |
| 302 | Aji (pilihan) | Aku cuma lewat. |
| 302 | Aji (pilihan) | Minggir dulu, Met! |
| 323 | Memet | Oh, ya sudah. Lanjut saja. |
| 324 | Memet | Masa? Dari tadi kamu di sini. |
| 325 | Memet | Jawabanmu aneh, Ji. |
| 326 | Memet | Kok diam? Kamu sembunyikan sesuatu? |
| 327 | Memet | Kenapa jadi marah? Aku awasi kamu. |
| 332 | Memet | Kamu cari kacamata Radit, kan? Aku tahu! Kembali ke meja dulu, Ji. |
| 346 | _layar_ | Coba lagi. Rak yang dicek tetap ditandai. |
| 347 | _layar_ | Kecurigaan naik menjadi {suspicion}% |
| 347 | _layar_ | Memet percaya. Lanjutkan pencarian. |

### Dari kode: Pilih Respons, mengembalikan kacamata

`Scripts/Events/LevelOneDayTwoFlow.cs`

| Baris | Pembicara | Teks |
|---:|---|---|
| 780 | Radit | Memet mengambil kacamataku, Ji. Terakhir kulihat dia ke arah rak buku. |
| 781 | Aji | Aku cek tempat-tempat di sekitar rak, ya. |
| 903 | Memet | Tunggu, Ji. Radit belum selesai ngerjain rangkumanku. |
| 905 | _layar_ | Bantu Radit mendapat kacamatanya. Jawab dengan tenang tanpa mengejek Memet. |
| 1176 | Aji (pilihan) | Biar aku yang kerjakan. |
| 1176 | Aji (pilihan) | Itu tugasmu, Met. Radit perlu kacamatanya buat baca. |
| 1176 | Aji (pilihan) | Suruh Radit kerjakan dulu. |
| 1176 | Aji (pilihan) | Simpan saja kacamatanya. |
| 1177 | Aji (pilihan) | Aku cuma mau Radit bisa baca lagi, Met. |
| 1177 | Aji (pilihan) | Iya, biar semua ketawa. |
| 1177 | Aji (pilihan) | Aku ambil barangmu juga. |
| 1177 | Aji (pilihan) | Ya sudah, aku pergi. |
| 1178 | _layar_ | Radit perlu kacamatanya untuk baca. Tugas Memet tetap tugas Memet. |
| 1179 | _layar_ | Jelaskan apa yang Radit butuhkan tanpa mengancam Memet. |
| 1181 | Memet | Kalau kacamatanya kubalikin, siapa yang ngerjain tugasku? |
| 1181 | Memet | Kamu mau bikin aku malu? |
| 1186 | _layar_ | Bantu Radit. Jawab dua pertanyaan dalam {libraryChoiceSeconds:0} detik. |
| 1192 | Memet | Ya udah, ambil aja. Rak, cabut, yuk! Kita balik ke kelas duluan. |
| 1244 | Aji | Dit, ini kacamatamu. |
| 1245 | Radit | Makasih, Ji. Aku capek disuruh ngerjain tugas Memet terus. |
| 1246 | Aji | Kamu mau bilang ke Memet kalau kamu nggak mau lagi? |
| 1247 | Radit | Mau. Nanti di kelas, temani aku, ya? |
| 1248 | Aji | Iya, Dit. Kita selesaikan rangkuman kita dulu, yuk. |
| 1407 | Radit | Met, aku nggak mau ngerjain tugasmu lagi. |
| 1408 | Memet | Aku kan cuma bercanda, Dit. |
| 1409 | Aji | Radit nggak suka, Met. Jangan ambil kacamatanya lagi. |
| 1461 | _layar_ | Pilih Respons belum berhasil. |

### Dari kode: Selingan menulis rangkuman

`Scripts/Events/LibrarySeating.cs`

| Baris | Pembicara | Teks |
|---:|---|---|
| 293 | Raka | Met, bukumu masih di meja Radit, kan? |
| 294 | Memet | Biar dia yang bawa ke kelas. Ayo, Rak! |
| 338 | Radit | Ji, kalau rangkuman Memet nggak aku kerjain, dia marah lagi nggak, ya? |
| 339 | Aji | Kamu selesain punyamu aja, Dit. Nanti kita balikin bukunya bareng. |
| 344 | _layar_ | Beberapa menit kemudian… |
| 348 | Radit | Nah, selesai juga. Punyamu udah, Ji? |
| 349 | Aji | Udah. Yuk, balik ke kelas. Kita kumpulin ke Bu Ratna. |

### Cutscene: Aji vs Memet

Berkas `Level_02/Cutscene/Aji vs Memet.playable` · 10 dialog · panjang 30.1 detik

| Detik | Lama | Pembicara | Dialog |
|---:|---:|---|---|
| 0.8 | 1.3 | Aji | Memet! |
| 2.1 | 2.5 | Aji | Kenapa kamu maksa Radit? |
| 4.6 | 3.6 | Memet | Ah, enggak! Itu bercanda doang, Ji. |
| 8.2 | 3.6 | Aji | Met, kamu tidak boleh lari dari tanggung jawab! |
| 11.9 | 4.1 | Memet | Jangan sok pinter deh, kamu, Ji! Jangan sok jadi pahlawan! |
| 16.0 | 1.5 | Memet | Mana buktinya? |
| 17.5 | 2.6 | Aji | Kamu mau bukti Met? Nih! |
| 22.0 | 1.5 | Aji | Nih bukti! |
| 23.5 | 1.4 | Memet | Aduh! |
| 24.9 | 2.3 | Memet | AKHHHHH! |

### Dari kode: Duel kelas dan laporan

`Scripts/Events/ClassroomDuel.cs`

| Baris | Pembicara | Teks |
|---:|---|---|
| 230 | Aji | Met, tugasmu tanggung jawabmu. Radit juga punya tugas sendiri. |
| 231 | Memet | Apa-apaan, Ji? Kamu mau cari ribut? |
| 232 | Aji | Aku cuma mau Radit bisa ngerjain tugasnya sendiri. |
| 238 | _layar_ | Hindari pukulan Memet. / Tekan kombinasi tombol sebelum waktu habis. / <color=#FFD34A>Ikuti huruf yang muncul di layar. Urutannya selalu berubah.</color> / Saat Fatimah datang, dekati pintu. |
| 251 | _layar_ | Bersiap untuk menghindar |
| 305 | _layar_ | [{InputPromptResolver.Label(input.Movement.Pause, devices.Device)}] Lanjut |
| 358 | _layar_ | Ambil jarak dari Memet. |
| 358 | _layar_ | Memet mundur. |
| 389 | _layar_ | Temui Fatimah dekat pintu. |
| 390 | _layar_ | Bertahan sambil mendekati pintu. |
| 390 | _layar_ | Jaga jarak dari Memet. |
| 393 | _layar_ | Gerak untuk jaga jarak |
| 593 | _layar_ | Dua hindaran bersih! |
| 593 | _layar_ | Hindaran bersih. |
| 598 | _layar_ | Kombinasi keliru! |
| 598 | _layar_ | Waktu habis! |
| 599 | _layar_ | Aji terkena pukulan. |
| 634 | Fatimah | Ayo, Ji! Kita cari Bu Ratna. |
| 636 | Memet | Mau ke mana, Ji? Urusan kita belum selesai! |
| 665 | _layar_ | Dorong Memet supaya lepas! |
| 694 | _layar_ | Dorong Memet supaya lepas! |
| 721 | _layar_ | Aji terdorong mundur dan kehilangan satu nyawa. |
| 730 | _layar_ | Aji lepas! |
| 730 | _layar_ | Belum lepas! |
| 799 | _layar_ | Jarak terbuka. |
| 819 | _layar_ | Minta bantuan Raka. |
| 819 | _layar_ | Gerakkan stik • [A] Pilih |
| 819 | _layar_ | Geser mouse atau tekan arah • [E] Pilih |
| 820 | _layar_ | Rak, tolong bantu. Met, kita berhenti dulu. |
| 820 | _layar_ | Aku perlu menjauh dulu. |
| 820 | _layar_ | Kamu yang mulai, Met. |
| 840 | _layar_ | Raka siap membantu. |
| 840 | _layar_ | Jaga ruang untuk mundur. |
| 895 | _layar_ | Saat Memet mencengkeram Aji, tekan A atau Spasi berulang kali untuk melepaskan diri. |
| 896 | _layar_ | Tekan kombinasi tombol sebelum waktu habis. |
| 902 | _layar_ | Aksi gagal |
| 902 | _layar_ | [{StoryInput.InteractKey}] Coba lagi |
| 932 | Raka | Udah, Met. Cukup! Biar aku temani kamu di sini. |
| 932 | _layar_ | Cukup, Met! Kamu nggak apa-apa? |
| 934 | Memet | Nggak usah ikut campur, Rak. Aku nggak apa-apa. |
| 935 | Aji | Aku nggak mau berantem, Met. Aku cuma mau lepas. |
| 936 | Fatimah | Ji, ayo! Kita harus lapor ke Bu Ratna sekarang. |
| 937 | Aji | Ayo, Fat. Bu Ratna harus tahu. |
| 969 | _layar_ | Bergegas keluar kelas bersama Fatimah. |
| 997 | _layar_ | Dekati Bu Ratna dan laporkan kejadian tadi. |
| 998 | _layar_ | Bergegas ke ruang guru bersama Fatimah. |
| 999 | _layar_ | Bergegas keluar kelas bersama Fatimah. |
| 1008 | _layar_ | Lapor ke Bu Ratna |
| 1045 | Aji | Bu, tadi Memet mengambil kacamata Radit dan memaksa Radit mengerjakan tugasnya. |
| 1046 | Aji | Kacamatanya sudah saya kembalikan. Tapi Memet marah, lalu kami bertengkar di kelas. |
| 1047 | Fatimah | Saya lihat sendiri, Bu. Memet memegangi Aji. Aji mendorong supaya lepas, terus Memet jatuh. |
| 1048 | Bu Ratna | Terima kasih kalian langsung cerita. Kalian berdua aman? Memet bagaimana? |
| 1049 | Aji | Kami aman, Bu. Memet ditemani Raka di kelas. Saya khawatir dia mengganggu Radit lagi. |
| 1053 | Bu Ratna | Ibu akan lihat keadaan Memet dulu, lalu bicara dengan dia dan Radit secara terpisah. Ibu juga akan mendampingi kalian saat pulang. |
| 1054 | Bu Ratna | Kalau temanmu diancam, jangan membalas. Ajak dia ke tempat aman dan segera panggil guru. |
| 1085 | Memet | Udah, Ji! Kenapa semua jadi nyalahin aku?! |
| 1201 | _layar_ | Fatimah menunggu di pintu! |
| 1208 | Fatimah | AJI! Sini, cepat! Lewat pintu ini! |

## Level 3

### Cutscene: Pulang sekolah

Berkas `Level_03/Cutscene/Memet Pulang ke Rumah.playable` · 25 dialog · panjang 105.0 detik

| Detik | Lama | Pembicara | Dialog |
|---:|---:|---|---|
| 2.0 | 2.0 | Memet | Kamu tadi lihat, kan, Rak? |
| 4.1 | 2.6 | Memet | Sok jagoan banget tadi si Aji. |
| 6.7 | 3.0 | Memet | Itu orang harus diberi pelajaran, Rak. |
| 9.7 | 1.0 | Raka | Met, |
| 10.7 | 3.5 | Raka | Kayaknya kita yang agak berlebihan ke mereka. |
| 14.2 | 3.6 | Memet | Hah? Padahal cuma kayak gitu aja, berlebihan? |
| 17.8 | 3.8 | Memet | Padahal dia cuma anak baru. Gaya banget. |
| 21.6 | 2.4 | Memet | Aku cuma minta tolong ke Radit |
| 24.0 | 2.3 | Memet | buat bantu ngerjain tugas. |
| 26.4 | 2.9 | Raka | Harusnya kita yang salah, Met. |
| 29.3 | 2.8 | Raka | Kita tidak boleh lari dari tanggung jawab. |
| 32.1 | 4.3 | Memet | Kenapa kamu sok bijak banget, sih, Rak? Kamu takut sama Aji? |
| 36.3 | 4.5 | Memet | Kita orang paling jago di sekolah. Jangan jadi pengecut, Rak! |
| 40.8 | 4.0 | Raka | Aku sebagai temanmu bakal selalu ngingetin kamu, Met. |
| 44.8 | 4.1 | Raka | Kita tidak boleh membuat celaka dan merugikan orang lain, Met. |
| 48.9 | 2.6 | Memet | Kamu tidak pernah berubah, ya, Rak. |
| 63.6 | 1.5 | Memet | Eh, Rak... Btw... |
| 65.2 | 1.2 | Raka | Kenapa, Met? |
| 66.3 | 4.2 | Memet | Maaf, ya, Rak, kalau aku buat kamu dalam masalah terus. |
| 70.5 | 2.7 | Memet | Aku cuma pengen punya teman, Rak. |
| 73.2 | 4.3 | Memet | Seandainya aku bisa punya teman banyak, pasti asyik, kan! |
| 77.5 | 2.6 | Memet | Kamu yang aku andalkan, Rak. |
| 82.6 | 1.9 | Memet | Aku duluan, ya, Rak! |
| 89.3 | 2.6 | Raka | Semoga kamu baik-baik saja, Met. |
| 98.4 | 5.5 | Memet | Huh! Capek banget jalan kaki. Semoga Ayah dan Ibu menyambutku. |

### Dari kode: Rumah Memet

`Scripts/Events/MemetHomeOpening.cs`

| Baris | Pembicara | Teks |
|---:|---|---|
| 19 | Ayah | Sial! Kalah lagi! |
| 20 | Ibu | Pak, kok amplop uang belanja kosong? |
| 21 | Ibu | Kamu pakai buat judi lagi?! |
| 22 | Ayah | Aku hampir menang tadi, Bu! Jangan teriak terus! |
| 23 | Ibu | Terus besok Memet makan apa, Pak?! |

`Scripts/Events/MemetHomePrototype.cs`

| Baris | Pembicara | Teks |
|---:|---|---|
| 233 | _layar_ | Taruh tas di atas kasur. |
| 234 | _layar_ | Taruh tas |
| 237 | _layar_ | Bicara dengan Ibu. |
| 238 | _layar_ | Bicara dengan Ayah. |
| 238 | _layar_ | Bicara dengan Ayah atau Ibu. |
| 239 | _layar_ | Bicara dengan Ayah |
| 240 | _layar_ | Bicara dengan Ibu |
| 243 | _layar_ | Masuk kamar Memet dan buka HP. |
| 244 | _layar_ | Buka HP |
| 250 | _layar_ | Bicara dengan Ayah |
| 255 | _layar_ | Bicara dengan Ibu |
| 268 | Memet | Yah, aku boleh cerita? Tadi di sekolah ada ribut. |
| 269 | Ayah | Sebentar, Met. Ayah baru kalah lagi. Kepala Ayah lagi penuh. |
| 270 | Memet | Oh… iya, Yah. Nanti aja. |
| 275 | Ibu | Tasmu sudah ditaruh? Seragamnya nanti langsung ganti. |
| 276 | Memet | Iya, Bu. Tapi tadi di sekolah— |
| 276 | Ibu | Ibu baru minta satu hal. Jangan sampai harus diulang. |
| 393 | Memet (batin) | Tadi semua lihat aku. Hmm… aku masih punya foto-foto itu. |
| 617 | _layar_ | Taruh tas |

`Scripts/Events/MemetFatherPhone.cs`

| Baris | Pembicara | Teks |
|---:|---|---|
| 55 | _layar_ | Saldo tersisa |

### Dari kode: HP Memet

`Scripts/Events/Level03PhoneFlow.cs`

| Baris | Pembicara | Teks |
|---:|---|---|
| 68 | _layar_ | Julukan yang membuat Bima jadi bahan tertawaan termasuk perundungan. |
| 69 | _layar_ | Mengejek penglihatan Radit karena ia berkacamata termasuk perundungan. |
| 70 | _layar_ | Menertawakan Aji saat jatuh tetap menyakitkan meski disebut bercanda. |
| 90 | _layar_ | Pelajari tanda perundungan |
| 126 | _layar_ | Periksa pesan Memet. / Cari ejekan dan ajakan menyebarkan foto teman. |
| 138 | _layar_ | FOTO {name} |
| 139 | _layar_ | FOTO <color=#FFD34A>{name}</color> |
| 140 | _layar_ | Putaran {roundIndex + 1} dari {rounds.Length} |
| 141 | _layar_ | Pilih satu foto, lalu periksa kata-kata Memet. |
| 142 | _layar_ | <color=#FFD34A>Kenali perundungan</color> / {Lesson} |
| 155 | _layar_ | Foto belum dilampirkan |
| 157 | _layar_ | Draf Memet |
| 171 | _layar_ | 1 foto |
| 175 | _layar_ | Cari satu tanda perundungan di tiap kolom. / <color=#FFD34A>{Round.Caption.TimeLimitSeconds:0} detik   /   {Round.Caption.MaxAttempts} kesempatan</color> |
| 196 | _layar_ | Draf Memet |
| 213 | _layar_ | Draf Memet |
| 216 | _layar_ | Perundungan terdeteksi |
| 230 | _layar_ | Draf belum diperiksa |
| 231 | _layar_ | / Cari juga ajakan menyebarkan foto tanpa izin. |
| 241 | _layar_ | Waktu habis. |
| 242 | _layar_ | Kesempatan habis. |
| 243 | _layar_ | Coba lagi |
| 265 | _layar_ | {roundIndex + 1}/{rounds.Length} |
| 266 | _layar_ | Terkirim ke Grup kelas |
| 275 | Memet (batin) | Hehe. Biasanya Raka paling dulu ketawa. |
| 276 | Memet (batin) | Kok belum ada yang balas? Coba satu lagi, deh. |
| 277 | Memet (batin) | Nah, yang ini pasti bikin mereka ketawa. |
| 285 | _layar_ | Lanjut ke |
| 300 | _layar_ | Beberapa saat kemudian… |
| 304 | _layar_ | Grup kelas |
| 305 | _layar_ | Bima keluar dari grup. |
| 315 | _layar_ | / Radit keluar dari grup. |
| 319 | Memet (chat) | <color=#95EDDA>Memet</color> / Lah, malah pada keluar. Baper banget. |
| 321 | _layar_ | Draf • Belum dikirim |
| 323 | Memet (draf, dihapus) | Maaf, aku… |
| 324 | _layar_ | Draf dihapus |
| 327 | Memet | Kok… malah pada keluar? |
| 329 | Memet | Padahal aku cuma pengin mereka ketawa… |
| 351 | _layar_ | HP Aji belum bisa dibuka. |
| 352 | _layar_ | Coba lagi |

### Kartu kata: Unggahan Bima

`Assets/_Game/Data/Level03PhoneCaption.asset` · 75 detik · 3 kesempatan

- Judul: Cari ejekan pada foto Bima
- Konteks: Periksa pesan Memet tanpa ikut menyebarkan fotonya.
- Petunjuk: Cari ajakan menertawakan Bima dan menyebarkan fotonya.
- Umpan balik: Memanggil Bima badut membuatnya jadi bahan tertawaan.
- Kalimat jadi: **Woy, ketawain nih! Bima si badut kelas! Jadiin stiker grup, yuk!**
- Kolom `response`: (kosong)

| Kotak | Benar | Pengecoh |
|---|---|---|
| Ajak menertawakan | Woy, ketawain nih! | Siapa yang bawa bekal? / Selamat istirahat! |
| Julukan untuk Bima | Bima si badut kelas! | Bima lagi makan. / Bima bawa bekal. |
| Ajak sebar foto | Jadiin stiker grup, yuk! | Selamat makan, Bim. / Tanya Bima dulu, ya. |

### Kartu kata: Unggahan Radit

`Assets/_Game/Data/Level03PhoneCaptionRadit.asset` · 75 detik · 3 kesempatan

- Judul: Cari ejekan pada foto Radit
- Konteks: Periksa pesan Memet tentang kacamata Radit.
- Petunjuk: Cari ejekan soal kacamata dan ajakan menyebarkan foto.
- Umpan balik: Memet mengejek Radit karena memakai kacamata.
- Kalimat jadi: **Lihat si mata empat! Kaca tebal, rak aja nggak kelihatan. Terusin ke kelas sebelah!**
- Kolom `response`: (kosong)

| Kotak | Benar | Pengecoh |
|---|---|---|
| Julukan untuk Radit | Lihat si mata empat! | Ada yang lihat Radit? / Lagi cari buku, Dit? |
| Ejekan kacamata | Kaca tebal, rak aja nggak kelihatan. | Radit masih cari buku. / Rak itu di sebelahmu, Dit. |
| Ajak sebar foto | Terusin ke kelas sebelah! | Jangan sebar fotonya. / Bantu cari, yuk. |

### Kartu kata: Unggahan Aji

`Assets/_Game/Data/Level03PhoneCaptionAji.asset` · 75 detik · 3 kesempatan

- Judul: Cari ejekan pada foto Aji
- Konteks: Periksa pesan Memet saat Aji jatuh.
- Petunjuk: Cari bagian yang mengejek Aji dan mengajak orang menyebarkan fotonya.
- Umpan balik: Menertawakan Aji saat jatuh tetap menyakitkan meski dibilang bercanda.
- Kalimat jadi: **Jangan baper, cuma bercanda. Aji jago banget nyium lantai! Pasang di status, yuk!**
- Kolom `response`: (kosong)

| Kotak | Benar | Pengecoh |
|---|---|---|
| Alasan bercanda | Jangan baper, cuma bercanda. | Ini kejadian tadi. / Ji, kamu nggak apa-apa? |
| Ejekan saat jatuh | Aji jago banget nyium lantai! | Aji tadi jatuh di sini. / Lantainya licin, Ji. |
| Ajak sebar foto | Pasang di status, yuk! | Tanya Aji sebelum kirim. / Bantu Aji berdiri, yuk. |

### Dari scene: chat pertama di grup

`Level_03/level03_Hp_Aji.unity`, teks di objek pesan.

| Pembicara | Teks |
|---|---|
| Bima (chat) | Met, hapus fotoku, dong. Aku nggak suka digituin. |
| Radit (chat) | Met, kami nggak pernah ngizinin kamu sebar foto itu. |

### Dari kode: HP Aji

`Scripts/Events/Level03AjiPhoneFlow.cs`

| Baris | Pembicara | Teks |
|---:|---|---|
| 85 | _layar_ | HP Aji  •  Grup kelas |
| 90 | _layar_ | {posts.Length} foto dan balasan |
| 97 | _layar_ | Buka pesan baru di grup kelas. |
| 115 | _layar_ | Baca kiriman Memet di grup kelas. |
| 145 | _layar_ | Baca riwayat percakapan grup kelas. |
| 156 | _layar_ | {photo + 1}/{posts.Length} |
| 158 | _layar_ | Foto berikutnya |
| 158 | _layar_ | Lihat chat |
| 169 | Aji (batin) | Kemarin bekalnya diambil. Sekarang foto Bima mau dijadiin stiker? |
| 170 | Aji (batin) | Radit paling nggak suka kalau ada yang ngatain kacamatanya. |
| 171 | Aji (batin) | Lho… itu aku waktu jatuh. Kok dia masih nyimpen fotonya? |
| 191 | _layar_ | Riwayat grup  •  16.30 |
| 193 | Memet (chat) | Halah, bercanda doang, Bim. |
| 198 | _layar_ | Balasan di grup kelas |
| 199 | Memet (chat) | Serius amat sih kalian. |
| 200 | Bima (chat) | Udah, Dit… percuma. Aku keluar dulu, ya. |
| 205 | Radit (chat) | Tolong jangan simpan atau sebar foto kami, ya. |
| 207 | _layar_ | 2 anggota keluar |
| 235 | _layar_ | Grup kelas |

`Scripts/Events/Level03AjiAftermath.cs`

| Baris | Pembicara | Teks |
|---:|---|---|
| 72 | Aji (draf, dihapus) | Met, kamu keterlaluan! |
| 76 | Aji | Bima… Radit… |
| 77 | Aji | Aku juga marah. Tapi kalau aku balas sekarang, apa malah makin parah? |
| 78 | Aji | Aku harus gimana… |
| 85 | _layar_ | Baca pesan pribadi Fatimah. |
| 105 | Fatimah (chat) | Ji, kamu nggak apa-apa? Aku lihat yang Memet kirim tadi. |
| 106 | Fatimah (chat) | Aku nggak terusin fotonya. Aku juga udah tanya kabar Bima sama Radit. |
| 109 | Fatimah (chat) | Kayaknya kita nggak bisa diam terus, Ji. Kamu nggak harus hadapi ini sendirian. |
| 110 | Fatimah (chat) | Kalau kamu mau, besok aku temani cerita ke Bu Ratna. |
| 131 | _layar_ | Susun balasan untuk Fatimah. |
| 138 | _layar_ | Susun ulang balasan |
| 150 | _layar_ | Aji sedang menyusun balasan… |
| 161 | _layar_ | Balasan terkirim |
| 162 | _layar_ | Baca pesan berikutnya. |
| 170 | _layar_ | Balasan belum terkirim. |
| 171 | _layar_ | Susun ulang balasan |
| 188 | _layar_ | Baca pesan Raka |
| 201 | Raka (chat) | Ji, besok pas jam istirahat temui aku, ya. Ada yang mau kubicarain. |
| 209 | _layar_ | Baca pesan baru |
| 218 | Sikka sebagai “Anonim” (chat) | Hai, Ji. Boleh kenalan? Aku lihat kiriman Memet tadi. Kalau kamu nyaman cerita, apa yang terjadi sebelum itu? |
| 219 | Sikka sebagai “Anonim” (chat) | Nggak apa-apa kalau kamu belum siap jawab. Kamu nggak pantas diperlakukan begitu, Ji. Jangan nyerah, ya. Besok kamu boleh minta ditemani. |
| 251 | _layar_ | sedang mengetik… |

### Kartu kata: Balasan untuk Fatimah

`Assets/_Game/Data/Level03AjiThankYou.asset` · 75 detik · 3 kesempatan

- Judul: Balas pesan Fatimah
- Konteks: Fatimah menawarkan bantuan lewat HP.
- Petunjuk: Berterima kasih, ceritakan perasaanmu, lalu minta ditemani.
- Umpan balik: Aji bisa jujur soal perasaannya dan minta ditemani.
- Kalimat jadi: **Makasih sudah dengerin. Aku masih bingung, Fat. Besok temani aku, ya.**
- Kolom `response`: (kosong)

| Kotak | Benar | Pengecoh |
|---|---|---|
| Terima kasih | Makasih sudah dengerin. | Lupain saja, Fat. / Kirim lagi fotonya. |
| Perasaan Aji | Aku masih bingung, Fat. | Aku mau balas di grup. / Aku pura-pura nggak tahu. |
| Minta ditemani | Besok temani aku, ya. | Besok jangan ikut, ya. / Aku pergi sendiri saja. |

### Cutscene: Raka bercerita

Berkas `Level_03/Cutscene/Level03_02_RakaBercerita.playable` · 4 dialog · panjang 22.9 detik

| Detik | Lama | Pembicara | Dialog |
|---:|---:|---|---|
| 2.5 | 6.3 | Kakak Sma | Minggir, bocah! Memet sama Raka mau main di sini? Kalian berdua masih suka nangis, kan? |
| 9.1 | 4.4 | Raka | Kami cuma mau lewat, Kak. Tolong jangan halangi kami. |
| 13.6 | 4.6 | Kakak Sma | Wah, Raka berani juga! Kok tanganmu gemetar? |
| 18.3 | 4.0 | Raka | Met, pegang tanganku. Kita pulang bareng, ya. |

### Dari kode: Bagian 2, mengumpulkan teman

`Scripts/Events/Level03PartTwoDirector.cs`

| Baris | Pembicara | Teks |
|---:|---|---|
| 100 | Aji | Rak. Semalam kamu bilang ada yang mau dibicarakan. Kamu datang sendirian? |
| 101 | Raka | Iya. Aku sengaja nunggu di sini. Kalau ngobrol di kelas, rasanya semua orang bakal dengar duluan sebelum aku sempat jelasin. |
| 102 | Aji | Aku masih kepikiran pesan di grup. Bima dan Radit sampai keluar. Kamu sebenarnya sudah tahu Memet bakal kirim foto itu? |
| 103 | Raka | Kiriman semalam aku baru lihat waktu sudah ramai. Tapi aku pernah ikut ketawa waktu dia mulai ganggu kalian. Aku tahu itu bikin dia merasa semua orang ada di pihaknya. |
| 104 | Aji | Kenapa kamu mau cerita sekarang? |
| 105 | Raka | Dulu aku sama Memet pulang main sampai sandal kami penuh debu. Dia yang paling sering ngajak anak baru gabung. Aku masih ingat rasanya punya teman seperti itu. |
| 106 | Raka | Sore itu kami mau pulang. Dua anak SMA berdiri di tengah gang. |
| 107 | Aji | Terus kalian gimana? |
| 108 | Raka | Kami geser ke kiri, mereka ikut ke kiri. Ke kanan juga begitu. Terus mereka mulai ngejek kami… |
| 115 | Aji | Bim, boleh ngobrol sebentar? Aku habis bertemu Raka. Dia mau ikut cerita ke Bu Ratna soal apa yang terjadi di grup. |
| 116 | Bima | Aku udah minta Memet hapus fotoku. Dia malah bilang cuma bercanda. Tiap HP bunyi, aku takut ada yang kirim stiker wajahku. |
| 117 | Aji | Aku baca pesanmu, Bim. Semalam aku juga marah. Udah ngetik balasan, terus kuhapus lagi. |
| 118 | Bima | Aku juga sempat ngetik berkali-kali. Akhirnya aku keluar aja. Tadi ada yang ketawa pas aku lewat, rasanya kayak di grup lagi. |
| 119 | Bima | Kalau Memet tahu aku ikut lapor, gimana kalau dia nyari aku pas pulang? Aku sudah capek pura-pura semuanya biasa aja. |
| 120 | Aji | Kita bisa atur cara menemui Bu Ratna. Kamu tetap boleh menentukan bagian mana yang siap kamu ceritakan. |
| 125 | Bima | Kalau kita masuk bareng, aku mau coba. Tapi, Ji… boleh bantu aku cari botolku dulu? |
| 126 | Aji | Tadi kamu taruh di mana? |
| 127 | Bima | Di bangku ini. Pas aku mau minum, Memet ngambil botolku. Aku panggil, dia malah lari. |
| 137 | Aji | Ketemu, Bim. Ada di tempat sampah belakang kantin. Ini botol yang tadi kamu cari? |
| 138 | Bima | Iya. Lihat stiker yang mulai lepas itu. Aku hafal. Makasih sudah mau balik ke sini, Ji. |
| 139 | Bima | Aku mau ikut. Kalau nanti aku mendadak diam, tungguin aku sebentar, ya? |
| 140 | Aji | Iya. Kita temui Radit dulu dan dengarkan dia juga. |
| 155 | Aji | Dit, aku sama Bima mau bicara ke Bu Ratna. Raka juga siap cerita. Kami mau dengar dulu apa yang kamu pikirkan. |
| 156 | Radit | Setelah aku keluar, aku malah makin takut. Aku nggak tahu siapa yang masih simpan fotoku. Rasanya mereka bisa ngeluarin itu kapan aja. |
| 157 | Radit | Aku mau itu berhenti. Tapi aku juga nggak mau fotoku ditunjukin ke orang-orang lagi, bahkan kalau maksudnya mau membela aku. |
| 162 | Radit | Itu lebih masuk akal buatku. Aku mau coba bicara kalau ada yang menemani. |
| 163 | Radit | Tapi bisa tolong cari kacamataku dulu? Tadi jatuh waktu aku lewat pohon-pohon di taman ini. Tanpa kacamata, semuanya kelihatan buram. |
| 164 | Bima | Kita mulai dari pohon yang paling dekat, Ji. Mungkin jatuh di antara akarnya. |
| 166 | _layar_ | Cari kacamata Radit di bawah tiga pohon taman |
| 178 | Aji | Ini kacamatamu, Dit. Jatuhnya di dekat akar pohon terakhir. |
| 179 | Radit | Iya, itu punyaku! Kupikir sudah terinjak orang. Makasih sudah nyari sampai ke ujung taman. |
| 186 | Fatimah | Aku ikut, Ji. Semalam aku bilang mau bantu, dan aku masih mau menepatinya. |
| 187 | Aji | Makasih, Fat. Radit juga ikut. Semalam dia cuma baca pesanmu karena belum siap cerita. |
| 188 | Fatimah | Nggak apa-apa. Aku cuma pengin Radit tahu ada yang mau dengerin. |
| 189 | Aji | Kalau nanti Bima atau Radit kesulitan cerita ke Bu Ratna, boleh bantu mulai dulu? |
| 190 | Fatimah | Boleh. Kita samperin Raka dulu, lalu kita masuk bareng-bareng. |
| 206 | Raka | Sepanjang jalan pulang, Memet nggak lepasin tanganku. Besoknya kami muter jauh biar nggak lewat gang itu. |
| 207 | Aji | Terus waktu Memet mulai ngejek Bima di kelas? |
| 208 | Raka | Aku ikut ketawa. Aku takut kalau aku bela Bima, gantian aku yang diejek. |
| 209 | Raka | Padahal aku tahu rasanya pengin ada yang nemenin. Aku malah ninggalin Bima sendirian. |
| 210 | Aji | Kali ini kita temani Bima, yuk. Kita tanya dulu dia mau cerita apa. |
| 211 | Raka | Bisa bantu ajak Bima, Radit, dan Fatimah? Aku takut mereka nggak percaya kalau aku yang nyamperin sendiri. |
| 212 | Aji | Aku temui mereka. Kita tanya apa yang mereka siap ceritakan, lalu kumpul lagi di depan perpus. |
| 230 | Bima | Pas balik, Memet bilang, “Botolmu udah kusimpan di tong sampah. Tebak sendiri yang mana.” |
| 231 | Aji | Kamu sempat lihat dia lari ke mana? |
| 232 | Bima | Ke arah perpus. Terus aku lihat dia nyeberang lapangan ke belakang kantin. Di tiap tempat itu ada tong biru. |
| 233 | Aji | Aku mulai dari perpus, terus cek lapangan sama belakang kantin. Tunggu di bangku ini, ya. |
| 234 | _layar_ | Cari botol yang disembunyikan Memet di salah satu dari tiga tong biru |
| 249 | Aji | Ini botol Bima. Aku bawa balik ke dia. |
| 250 | _layar_ | Di sini kosong. Sekarang ke lapangan. |
| 250 | _layar_ | Nggak ada juga. Tinggal tong di belakang kantin. |
| 294 | Aji | Ketemu! Aku kembalikan ke Radit. |
| 308 | Radit | Nah, sekarang kelihatan jelas lagi. Aku ikut kalian. |
| 309 | Radit | Kita ajak Fatimah juga, ya. Semalam dia sempat nanya kabarku. |
| 345 | Raka | Kalian beneran datang semua… Jujur, tadi aku sempat mau pergi. Aku takut kalian nggak mau ketemu aku. |
| 346 | Raka | Bim, Dit, maafin aku. Aku ikut ketawa waktu kalian diejek, padahal aku tahu itu salah. |
| 347 | Bima | Waktu itu aku sedih banget, Rak. Tapi makasih sudah mau ngaku. |
| 348 | Radit | Aku masih butuh waktu. Tapi aku lega kamu nggak diam lagi. |
| 349 | Fatimah | Yang penting sekarang kita ceritakan yang sebenarnya, bareng-bareng. |
| 350 | Raka | Iya. Aku bakal cerita semuanya ke Bu Ratna, termasuk kesalahanku sendiri. |
| 351 | Aji | Yuk, kita temui Bu Ratna. Nggak ada yang harus cerita sendirian. |
| 369 | Aji | Itu kacamata Radit, di dekat akar! |
| 373 | Aji | Di sini belum ada. Coba pohon berikutnya. |
| 373 | _layar_ | Masih kosong. Periksa pohon terakhir. |
| 419 | Teman yang diajak | Coba lagi. Mulai dengan mendengarkan, lalu tawarkan cara untuk membantu. |
| 441 | Raka | Mereka manggil kami cengeng. Waktu aku minta lewat, mereka ketawa lihat tanganku gemetar. |
| 442 | Raka | Aku ajak Memet gandengan. Kami pulang bareng begitu mereka minggir. |
| 494 | _layar_ | Temui Raka di depan perpustakaan |
| 495 | _layar_ | Temui Bima di dekat bangku halaman |
| 496 | _layar_ | Cari botol Bima • {BinLocation(binsChecked)} ({binsChecked + 1}/{trashBins.Length}) |
| 497 | _layar_ | Kembalikan botol ke Bima |
| 498 | _layar_ | Bicara dengan Radit |
| 499 | _layar_ | Cari kacamata Radit • Pohon {treesChecked + 1} ({treesChecked + 1}/{trees.Length}) |
| 500 | _layar_ | Ambil kacamata Radit di dekat akar |
| 501 | _layar_ | Kembalikan kacamata ke Radit |
| 502 | _layar_ | Ajak Fatimah ikut |
| 503 | _layar_ | Kembali ke Raka bersama teman-teman |
| 512 | _layar_ | Tong di perpus |
| 513 | _layar_ | Tong di lapangan |
| 514 | _layar_ | Tong di belakang kantin |

`Scripts/Events/Level03BottleSearch.cs`

| Baris | Pembicara | Teks |
|---:|---|---|
| 132 | _layar_ | Mencari di antara akar pohon… |
| 161 | _layar_ | Memeriksa tempat sampah… |

### Kartu kata: Mengajak Bima

`Assets/_Game/Data/Level03Bagian02_Bima.asset` · 75 detik · 3 kesempatan

- Judul: Tenangkan Bima
- Konteks: Bima takut cerita tentang kejadian tadi.
- Petunjuk: Pahami rasa takut Bima dan ajak dia ke Bu Ratna.
- Umpan balik: Tawarkan untuk menemani Bima bicara dengan guru.
- Kalimat jadi: **Aku tahu kamu takut, Bim. Aku bisa temani kamu. Mau cerita ke Bu Ratna?**
- Kolom `response`: (kosong)

| Kotak | Benar | Pengecoh |
|---|---|---|
| Pahami Bima | Aku tahu kamu takut, Bim. | Kok takut begitu? / Ah, biasa saja. |
| Bantu Bima | Aku bisa temani kamu. | Kamu urus sendiri, ya. / Nanti aku ejek dia balik. |
| Ajak ke guru | Mau cerita ke Bu Ratna? | Mau kita sebar di grup? / Kita diam saja, ya? |

### Kartu kata: Mengajak Radit

`Assets/_Game/Data/Level03Bagian02_Radit.asset` · 75 detik · 3 kesempatan

- Judul: Beri Radit waktu
- Konteks: Radit khawatir fotonya diperlihatkan lagi.
- Petunjuk: Beri Radit waktu dan tawarkan untuk menemani.
- Umpan balik: Radit bisa cerita saat dia sudah siap.
- Kalimat jadi: **Aku ngerti kamu cemas, Dit. Nggak perlu buru-buru. Kalau siap, aku temani.**
- Kolom `response`: (kosong)

| Kotak | Benar | Pengecoh |
|---|---|---|
| Pahami Radit | Aku ngerti kamu cemas, Dit. | Ah, semua sudah lupa. / Salahmu sendiri, Dit. |
| Beri waktu | Nggak perlu buru-buru. | Sekarang juga, Dit. / Harus cerita semuanya. |
| Temani Radit | Kalau siap, aku temani. | Aku sebar fotomu, ya. / Hadapi Memet sendiri. |

### Kartu kata: Mengajak Fatimah

`Assets/_Game/Data/Level03Bagian02_Fatimah.asset` · 75 detik · 3 kesempatan

- Judul: Ajak Fatimah ikut
- Konteks: Aji ingin Fatimah ikut menemui Bu Ratna.
- Petunjuk: Sapa Fatimah, jelaskan tujuanmu, lalu ajak dia ikut.
- Umpan balik: Jelaskan tujuanmu dan beri Fatimah pilihan.
- Kalimat jadi: **Fat, boleh minta tolong? Kami mau ke Bu Ratna. Mau temani kami?**
- Kolom `response`: (kosong)

| Kotak | Benar | Pengecoh |
|---|---|---|
| Sapa Fatimah | Fat, boleh minta tolong? | Kamu harus ikut! / Jangan ikut campur! |
| Mau ke mana? | Kami mau ke Bu Ratna. | Kami mau ke kantin. / Kami mau pulang. |
| Ajak ikut | Mau temani kami? | Tunggu di sini, ya. / Pulang saja, ya. |

## Level 4

### Cutscene: Berani Bercerita (koridor)

Berkas `Level_04/cutscene/Pembukaan/Berani Bercerita.playable` · 9 dialog · panjang 49.5 detik

| Detik | Lama | Pembicara | Dialog |
|---:|---:|---|---|
| 7.0 | 4.8 | Bima | Ji… kalau kita lapor, nanti Memet makin marah nggak? |
| 12.4 | 3.4 | Fatimah | Kita ke sini bareng-bareng, Bim. Kamu nggak sendirian. |
| 16.5 | 4.8 | Raka | Aku juga bakal cerita ke Bu Ratna. Termasuk waktu aku ikut ngejek kamu. |
| 22.9 | 3.8 | Aji | Tunggu sebentar. Pesan Memet semalam masih ada di grup. |
| 27.4 | 3.3 | Radit | Tapi… jangan tunjukin fotoku ke orang lain, ya, Ji. |
| 31.3 | 3.3 | Aji | Iya, Dit. Fotomu nggak akan aku tunjukin. |
| 35.0 | 4.5 | Aji | Bim, boleh aku tunjukin foto kamu sama tulisan Memet ke Bu Ratna aja? |
| 40.1 | 4.2 | Bima | Boleh, Ji. Asal jangan dikirim ke siapa-siapa lagi. |
| 45.0 | 4.5 | Fatimah | Pilih yang penting aja, Ji. Biar Bu Ratna tahu apa yang terjadi. |

### Dari kode: Tiga quest HP: Siapkan bukti, Sampaikan laporan, Tarik kiriman

`Scripts/UI/Level04PhoneQuest.cs`

| Baris | Pembicara | Teks |
|---:|---|---|
| 33 | _layar_ | Siapkan bukti |
| 33 | _layar_ | Pilih tiga bagian dari chat semalam untuk ditunjukkan ke Bu Ratna. |
| 34 | _layar_ | Bima mengizinkan Bu Ratna melihat fotonya. |
| 34 | _layar_ | Tandai bukti |
| 37 | _layar_ | Pesan pribadi / Isi curhat teman |
| 38 | _layar_ | Memet / Foto editan Bima |
| 39 | _layar_ | Memet / Teks di foto Bima |
| 40 | _layar_ | Ketua kelas / Jadwal piket |
| 41 | _layar_ | Info grup / Bima dan Radit keluar |
| 42 | _layar_ | Profil / Nomor HP teman |
| 64 | _layar_ | Memet mengajak teman sekelas mengejek Bima. |
| 65 | _layar_ | Memet menulis /  / |
| 65 | _layar_ | / 3 bukti dipilih |
| 66 | _layar_ | Cari foto Bima, tulisan Memet, dan apa yang terjadi setelahnya. |
| 72 | _layar_ | Jaga privasi teman. Lepas pilihan curhat atau nomor HP. |
| 74 | _layar_ | Jadwal piket tidak terkait dengan kiriman Memet. |
| 76 | _layar_ | Cari foto, teks yang menyertainya, dan apa yang terjadi sesudahnya. |
| 79 | _layar_ | Bukti siap |
| 79 | _layar_ | Tunjukkan langsung kepada Bu Ratna di kantor guru. |
| 80 | _layar_ | Hanya di HP Aji |
| 80 | _layar_ | Tutup HP |
| 81 | _layar_ | Foto editan Bima / Teks dari Memet / Bima dan Radit keluar |
| 81 | _layar_ | 3 bukti ditandai |
| 81 | _layar_ | Tidak ada foto yang diteruskan. |
| 82 | Aji (batin) | Aku bisa cerita ke Bu Ratna tanpa bikin foto ini makin tersebar. |
| 88 | _layar_ | Tarik kirimanmu |
| 88 | _layar_ | Tandai semua foto yang kamu unggah tanpa izin. |
| 89 | _layar_ | Radit baru saja memintamu menghentikan penyebarannya. |
| 89 | _layar_ | Hapus di grup |
| 93 | _layar_ | Kirimanmu     /     Foto editan |
| 100 | _layar_ | Kalau aku tarik sekarang, salinan yang sudah disimpan teman masih bisa beredar. |
| 101 | _layar_ | / 3 kiriman dipilih |
| 101 | _layar_ | Hapus kiriman dari grup, lalu minta teman menghapus salinannya. |
| 107 | _layar_ | Masih ada foto yang belum dipilih. Lindungi ketiga temanmu. |
| 118 | Memet (pilihan) | Aku cuma bercanda. |
| 118 | Memet (pilihan) | Maaf, aku sebar foto tanpa izin. |
| 118 | Memet (pilihan) | Kalian terlalu sensitif. |
| 119 | Memet (pilihan) | Tolong hapus fotonya |
| 119 | Memet (pilihan) | Simpan saja fotonya |
| 119 | Memet (pilihan) | Jadikan stiker saja |
| 120 | Memet (pilihan) | dan kirim ke teman. |
| 120 | Memet (pilihan) | dan jangan bilang guru. |
| 120 | Memet (pilihan) | dan jangan sebar lagi. |
| 123 | Aji (pilihan) | Bu, tolong hukum mereka. |
| 123 | Aji (pilihan) | Bu, kami mau balas. |
| 123 | Aji (pilihan) | Bu, kami butuh bantuan. |
| 124 | Aji (pilihan) | Jadwal piket berubah |
| 124 | Aji (pilihan) | Foto kami disebar tanpa izin |
| 124 | Aji (pilihan) | Katanya ada yang ribut |
| 125 | Aji (pilihan) | di grup kelas semalam. |
| 125 | Aji (pilihan) | di lapangan tadi. |
| 125 | Aji (pilihan) | di grup lain, mungkin. |
| 130 | _layar_ | Minta maaf dan sebutkan kesalahanmu. |
| 131 | _layar_ | Minta teman menghapus fotonya. |
| 132 | _layar_ | Ajak teman berhenti menyebarkan foto. |
| 135 | _layar_ | Minta bantuan Bu Ratna. |
| 136 | _layar_ | Apa yang terjadi dengan foto kalian? |
| 137 | _layar_ | Di mana dan kapan foto itu dikirim? |
| 144 | _layar_ | / 3 bagian terisi |
| 145 | _layar_ | Baris {next + 1}. {tips[next]} |
| 145 | _layar_ | Baca lagi pesanmu. Pilih bagian lain kalau mau mengganti. |
| 166 | _layar_ | Pesan terkirim |
| 166 | _layar_ | Kamu sudah meminta teman sekelas menghentikan penyebaran foto. |
| 167 | _layar_ | Tiga kiriman ditarik dari grup. |
| 167 | _layar_ | Kembali ke BK |
| 168 | Memet (batin) | Bima dan Radit sudah keluar dari grup. Mereka perlu dengar langsung dariku. |
| 168 | Memet (batin) | Terkirim ke grup kelas |
| 168 | Memet (batin) | Beri mereka waktu. Mereka boleh belum siap memaafkan. |
| 172 | _layar_ | Tulis pesan ke grup |
| 172 | _layar_ | Sampaikan laporan |
| 173 | _layar_ | Pilih satu per baris. Minta maaf, minta hapus, lalu cegah foto tersebar. |
| 174 | _layar_ | Pilih satu per baris. Minta bantuan, ceritakan kejadian, lalu sebutkan tempat dan waktunya. |
| 175 | _layar_ | 3 kiriman ditarik. Sekarang tulis pesanmu. |
| 175 | _layar_ | Ceritakan ke Bu Ratna tanpa meneruskan foto. |
| 176 | _layar_ | Kirim ke grup |

### Cutscene: Masuk Bersama

Berkas `Level_04/cutscene/Pembukaan/Masuk Bersama.playable` · 3 dialog · panjang 9.4 detik

| Detik | Lama | Pembicara | Dialog |
|---:|---:|---|---|
| 1.2 | 1.8 | Aji | Udah. Kalian siap? |
| 3.7 | 3.2 | Radit | Iya. Tapi kamu duluan yang ngomong, ya. |
| 7.6 | 1.8 | Raka | Yuk, Ji. Kita masuk bareng. |

### Cutscene: Sapaan Bu Ratna

Berkas `Level_04/cutscene/Pembukaan/Sapaan Bu Ratna.playable` · 1 dialog · panjang 4.5 detik

| Detik | Lama | Pembicara | Dialog |
|---:|---:|---|---|
| 0.8 | 3.7 | Bu Ratna | Lho, kok rame-rame? Ada apa, anak-anak? |

### Dari kode: Kantor guru dan ajakan Raka

`Scripts/Events/Level04SchoolDirector.cs`

| Baris | Pembicara | Teks |
|---:|---|---|
| 87 | _layar_ | Masuk ke kantor guru dan temui Bu Ratna |
| 115 | Aji | Bu, kami mau cerita soal grup kelas. Boleh bicara sebentar? |
| 116 | Bu Ratna | Tentu, Ji. Pelan-pelan saja. Apa yang terjadi? |
| 125 | Aji | Memet yang kirim fotonya, Bu. Setelah itu, Bima sama Radit keluar dari grup. |
| 126 | Aji | Ini foto Bima. Dia sudah bilang boleh saya tunjukkan ke Ibu saja. Foto Radit tetap saya tutup, ya, Bu. |
| 127 | Bu Ratna | Iya, Ji. Terima kasih sudah tanya dulu ke temanmu. Sekarang simpan HP-nya, ya. |
| 128 | Bu Ratna | Kita lanjut di ruang BK, yuk. Di sana lebih tenang. Ibu mau dengar cerita kalian satu per satu. |
| 129 | Radit | Ruang BK? Di sana ada Pak Damar, Bu. Beliau kan galak... |
| 130 | Bu Ratna | Pak Damar memang tegas, Dit. Justru karena beliau nggak mau ada murid yang disakiti. |
| 131 | Bu Ratna | Raka, tolong ajak Memet ke ruang BK. Ibu tunggu kalian di depan pintu, ya. |
| 177 | Raka | Met, Bu Ratna nyari kamu. Kita ditunggu di dekat ruang BK. |
| 178 | Memet | Aku? Kamu habis ketemu Bu Ratna, Rak? |
| 179 | Raka | Iya. Ayo, aku antar sampai pintunya. |
| 180 | Memet | Ya udah. Tapi jangan tinggalin aku, ya. |
| 257 | Sikka | Ji, yang chat kamu semalam itu aku. |

### Dari kode: Berjalan ke ruang BK

`Scripts/Events/Level04CorridorWalk.cs`

| Baris | Pembicara | Teks |
|---:|---|---|
| 92 | _layar_ | Ikuti Raka ke ruang BK |
| 92 | _layar_ | Pergi ke pintu ruang BK |
| 126 | _layar_ | Berhenti sebentar di depan pintu ruang BK |
| 128 | Memet | Kalau aku masuk, mereka bakal tanya soal foto itu. Rak... tungguin aku, ya. |
| 137 | _layar_ | [{StoryInput.InteractKey}] Ketuk pintu ruang BK |
| 137 | _layar_ | Kembali ke pintu ruang BK |
| 166 | Memet | Rak, aku dipanggil kenapa? Bukannya sekarang masih istirahat? |
| 167 | Raka | Kayaknya soal piket. Bu Ratna mau tanya siapa yang terakhir keluar kelas. |
| 168 | Memet | Dulu di taman kantin kamu pernah bilang mau pinjam bola lima menit. Kita malah main sampai lampunya dinyalain. |
| 169 | Raka | Waktu sandalku putus, anak-anak lain sudah pulang. Kamu balik nyari aku dan nunggu sampai aku dijemput. |
| 170 | Memet | Aku ingat kamu duduk di pinggir taman. Kamu pura-pura sibuk ngiket tali sandal supaya aku nggak lihat kamu nangis. |
| 171 | Raka | Kamu duduk di sebelahku sampai aku siap cerita. Hari ini aku juga pengin kamu dengar dulu, Met. |
| 172 | Memet | Dengar apa? Kalau cuma soal piket, kenapa kamu dari tadi jalan duluan? |
| 174 | Memet | Dia belum sekali pun lihat mataku. Waktu kami kecil, aku selalu tahu kalau dia lagi nyimpen sesuatu. |
| 175 | Memet | Apa mereka lihat foto yang kukirim? Semalam bunyi notifikasinya bikin aku pengin lihat lagi. Sekarang aku malah takut HP-ku bunyi. |
| 176 | Memet | Aku pengin tanya apa dia masih ada di pihakku. Tapi tadi aku lihat dia sendiri susah ngomong. |

### Cutscene: Ruang BK

Berkas `Level_04/cutscene/Ruang BK.playable` · 18 dialog · panjang 70.1 detik

| Detik | Lama | Pembicara | Dialog |
|---:|---:|---|---|
| 1.2 | 2.6 | Raka | Ayo, Met. Mereka sudah menunggu. |
| 3.8 | 1.2 | Memet | Mereka? |
| 5.0 | 1.5 | Memet | Siapa itu...? |
| 6.5 | 3.2 | Memet | Si Aji! Kenapa ada kamu di sini! |
| 13.3 | 2.5 | Raka | Met, aku bisa jelasin semua. |
| 15.8 | 2.3 | Memet | Kenapa kamu nggak bilang dari tadi, Rak?! |
| 18.1 | 2.6 | Memet | Aku sudah percaya padamu, Rak! |
| 20.7 | 5.2 | Bu Ratna | Memet, Raka. Coba ceritakan kepada Ibu, kalian melakukan apa? |
| 25.9 | 5.1 | Pak Damar | Tidak ada yang saling potong. Saya mau cerita yang jujur. Satu per satu. |
| 31.1 | 4.6 | Memet | Saya kemarin minta tolong ke Radit, Bu, buat bantu ngerjain tugas. |
| 35.7 | 5.7 | Memet | Tiba-tiba si Aji datang melempar bukuku dan aku mau dipukul, Bu. |
| 41.4 | 2.9 | Pak Damar | Aji. Benar begitu kejadiannya? |
| 44.3 | 3.9 | Bu Ratna | Ibu pernah berpesan, jaga satu sama lain. |
| 48.2 | 4.6 | Aji | Aku ingat kejadiannya beda, Met. Boleh aku cerita dari sisiku? |
| 52.7 | 5.6 | Aji | Aku datang supaya fotonya berhenti beredar. Aku juga mau dengar kamu, Met. |
| 58.4 | 3.9 | Aji | Kalau kamu masih marah sama aku, aku bisa dengar. |
| 62.3 | 2.7 | Memet | Apa yang kamu ketahui tentang diriku? |
| 65.0 | 4.0 | Aji | Raka cerita sedikit, Met. Aku masih mau dengar dari kamu. |

### Dari kode: Tanya jawab dan ledakan emosi Memet

`Scripts/Events/Level04BKDirector.cs`

| Baris | Pembicara | Teks |
|---:|---|---|
| 44 | Memet | Dengar apa lagi? Aku udah bilang, kamu lempar bukuku dan mau mukul aku. |
| 45 | Aji | Soal buku, kamu benar, Met. Aku lempar karena kesal. Itu salahku. Maaf, ya. |
| 46 | Aji | Tapi aku nggak mau mukul kamu. Waktu itu kamu megangin aku, jadi aku dorong supaya bisa lepas. |
| 47 | Bu Ratna | Fatimah lihat kejadiannya dan sudah cerita ke Ibu. Ceritanya sama seperti Aji. |
| 48 | Pak Damar | Melempar buku tetap tidak boleh, Aji. Tapi kamu berani mengaku. Sekarang giliranmu, Memet. |
| 49 | Memet | Kamu udah bawa semua orang ke sini. Sekarang baru bilang mau denger? |
| 69 | Aji | Met, siapa yang edit fotoku waktu aku jatuh? |
| 70 | Aji | Terus foto itu masuk ke grup. Siapa yang kirim? |
| 71 | Aji | Semalam aku takut diketawain lagi, Met. Kalau kamu, takut apa? |
| 103 | _layar_ | Sekarang jawab Aji dengan jujur. Isi tiga kotak, lalu pilih Ucapkan. |
| 110 | _layar_ | Quest Kata |
| 110 | _layar_ | Lanjutkan percakapan. |
| 114 | _layar_ | Respons Memet {round + 1}/{rounds.Length} |
| 134 | Bu Ratna | Kita berhenti sebentar, ya. Memet, tarik napas dulu. |
| 135 | Memet | Ejekannya masih kedengeran di kepalaku, Bu. |
| 136 | Bu Ratna | Di sini nggak ada yang ngetawain kamu. Pelan-pelan saja, ya. |
| 140 | Aji | Nggak usah buru-buru, Met. Aku tungguin. |
| 141 | Bu Ratna | Kamu boleh coba lagi kalau sudah siap, Memet. |
| 155 | Aji | Aku dengar kamu takut bakal ditertawakan juga. Aku tahu rasanya nunggu HP bunyi dan mikir, siapa lagi yang sudah lihat? Itu yang aku rasain sejak semalam. |
| 156 | Aji | Aku mau dengar kamu, Met. Dan aku tetap minta satu hal. Tolong bantu kami hentikan fotonya beredar. |
| 157 | Pak Damar | Kamu sudah mengaku, Memet. Sekarang jelaskan ke saya. Kenapa kamu tega menyebarkan foto temanmu? |
| 158 | Bu Ratna | Sebentar, Pak. Memet, kamu boleh ambil waktu. Kami tetap di sini. |
| 248 | Memet | Kalian enak bisa bilang berhenti! Dulu aku minta mereka berhenti, mereka malah ketawa lebih keras! |
| 308 | Memet | Waktu mereka mulai ketawa di grup… aku lega. Kali ini bukan aku yang mereka ketawain. |
| 309 | Memet | Aku lihat Bima keluar dari grup, Ji. Waktu itu aku bisa berhenti, tapi aku malah lanjut. |
| 310 | Aji | Makasih udah bilang jujur, Met. Aku masih kepikiran fotonya. Bu, boleh bantu kami supaya kirimannya berhenti di sini? |
| 311 | Pak Damar | Itu yang saya tunggu, Memet. Perbuatanmu tetap salah, dan kamu harus ikut membereskannya. Tapi kamu tidak sendirian. |
| 312 | Bu Ratna | Iya. Ibu bantu hentikan penyebarannya. Memet, kalau kamu siap nanti, kamu boleh cerita ke Ibu atau Pak Damar secara pribadi. Sekarang kita ambil waktu dulu. |
| 322 | _layar_ | Perpindahan tertunda |
| 322 | _layar_ | Penutup ruang BK belum bisa dibuka. |
| 323 | _layar_ | Coba lagi |
| 323 | _layar_ | Menu utama |

### Dari kode: Tangkis ejekan dan dorong ejekan

`Scripts/Events/Level04ShadowFight.cs`

| Baris | Pembicara | Teks |
|---:|---|---|
| 27 | _layar_ | Gitu aja nangis! |
| 27 | _layar_ | Dasar penakut! |
| 28 | _layar_ | Tukang ngadu! |
| 28 | _layar_ | Nggak ada yang mau temenan! |
| 28 | _layar_ | Sana, pulang! |
| 29 | _layar_ | Nggak ada yang mau dengar! |
| 29 | _layar_ | Ketawain aja dia! |
| 29 | _layar_ | Salah kamu sendiri! |
| 29 | _layar_ | Diam kamu! |
| 106 | _layar_ | Tangkis ejekan |
| 140 | _layar_ | Ejekan lama muncul lagi di kepala Memet. / Tangkis sebelum sampai! |
| 140 | _layar_ | Ejekannya datang lagi! |
| 206 | _layar_ | Dorong semua ejekan itu! |
| 211 | _layar_ | Tukang ngadu! |
| 211 | _layar_ | Ketawain aja dia! |
| 211 | _layar_ | Nggak ada yang mau dengar! |
| 289 | _layar_ | Tombol keliru! |
| 291 | _layar_ | Tekan tombol ini. |
| 291 | _layar_ | Tekan berurutan. |
| 292 | _layar_ | Ejekannya mental. |
| 292 | _layar_ | Coba lagi, pelan-pelan. |
| 309 | _layar_ | Tangkis ejekan |

### Kartu kata: BK putaran 1

`Assets/_Game/Scenes/Levels/Level_04/RuangBK/BK_Sanggahan_1.asset` · 75 detik · 3 kesempatan

- Judul: Siapa yang edit foto Aji?
- Konteks: Aji bertanya siapa yang mengedit fotonya saat ia jatuh.
- Petunjuk: Aji: “Siapa yang edit fotoku?”
- Umpan balik: Memet mengaku dan tidak memakai alasan bercanda.
- Kalimat jadi: **Aku yang edit fotomu, Ji. Itu nggak lucu.**
- Kolom `response`: Aku yang edit fotomu, Ji. Itu nggak lucu.

| Kotak | Benar | Pengecoh |
|---|---|---|
| Siapa? | Aku yang | Raka yang / Nggak tahu siapa yang |
| Ngapain? | edit fotomu, Ji. | nemu fotomu, Ji. / lihat fotomu, Ji. |
| Jujurnya? | Itu nggak lucu. | Cuma bercanda, kok. / Gitu aja marah. |

### Kartu kata: BK putaran 2

`Assets/_Game/Scenes/Levels/Level_04/RuangBK/BK_Sanggahan_2.asset` · 75 detik · 3 kesempatan

- Judul: Siapa yang kirim ke grup?
- Konteks: Foto Aji muncul di grup kelas.
- Petunjuk: Aji: “Siapa yang kirim ke grup?”
- Umpan balik: Memet mengaku mengirim foto itu.
- Kalimat jadi: **Aku yang kirim fotonya ke grup kelas.**
- Kolom `response`: Aku yang kirim fotonya ke grup kelas.

| Kotak | Benar | Pengecoh |
|---|---|---|
| Siapa? | Aku yang | Raka yang / Orang lain yang |
| Ngapain? | kirim fotonya | simpan fotonya / hapus fotonya |
| Ke mana? | ke grup kelas. | nggak sengaja. / biar seru aja. |

### Kartu kata: BK putaran 3

`Assets/_Game/Scenes/Levels/Level_04/RuangBK/BK_Sanggahan_3.asset` · 75 detik · 3 kesempatan

- Judul: Apa yang Memet takutkan?
- Konteks: Aji takut diketawain lagi, lalu bertanya apa yang Memet takutkan.
- Petunjuk: Aji: “Kamu takut apa, Met?”
- Umpan balik: Memet mengaku takut diejek lagi seperti dulu.
- Kalimat jadi: **Aku juga takut diketawain, kayak dulu.**
- Kolom `response`: Aku juga takut diketawain, kayak dulu.

| Kotak | Benar | Pengecoh |
|---|---|---|
| Takut nggak? | Aku juga takut | Ngapain takut / Aku nggak takut |
| Takut apa? | diketawain, | dihukum, / ketahuan, |
| Kenapa? | kayak dulu. | itu doang. / biasa aja. |

### Cutscene: Satu Bangku (penutup Level 4)

Berkas `Level_04/cutscene/Ingatan/Ruang BK - Satu Bangku.playable` · 38 dialog · panjang 210.2 detik

| Detik | Lama | Pembicara | Dialog |
|---:|---:|---|---|
| 2.5 | 2.9 | Aji | Met... aku boleh deket? |
| 5.6 | 3.4 | Raka | Aku di sini juga, Met. Pelan-pelan aja. |
| 9.1 | 2.2 | Fatimah | Met, kami boleh dengerin? |
| 11.4 | 3.8 | Memet | Iya... Tapi jangan ketawain aku, ya. |
| 15.4 | 2.4 | Bima | Nggak, Met. Kami dengerin. |
| 17.9 | 4.1 | Memet | Tiap istirahat, aku suka lihat kalian duduk bareng. |
| 22.2 | 5.4 | Memet | Aku pengin ikut. Tapi aku masih keinget kejadian di gang rumahku dulu. |
| 27.7 | 7.9 | Memet | Dulu aku sama Raka dihadang anak SMA di gang. Kami diejek cengeng. Aku takut banget. |
| 35.8 | 8.2 | Memet | Saya mau cerita ke Ibu, Bu. Tapi baru bilang, “Bu, tadi di gang...” saya sudah disuruh masuk kamar. |
| 44.1 | 3.0 | Memet | Yah... boleh saya cerita? |
| 47.1 | 6.0 | Ayah | Kalah lagi! Kamu ini, Met! Ayah lagi pusing, jangan ganggu! |
| 53.2 | 8.2 | Memet | Tiap malam Ayah main judi online, Bu. Kalau kalah, saya yang dibentak. Padahal saya cuma mau cerita. |
| 61.6 | 7.1 | Raka | Bu, waktu Bima diejek di kelas, saya malah ikut ketawa. Saya takut gantian diejek. |
| 68.9 | 5.8 | Bu Ratna | Terima kasih sudah jujur, Raka. Pasti tidak mudah mengakuinya di depan teman-teman. |
| 74.8 | 5.2 | Pak Damar | Ikut ketawa itu tetap menyakiti, Raka. Sebenarnya, waktu itu kamu mau apa? |
| 80.2 | 5.4 | Raka | Saya pengin nemenin Bima, Pak. Saya tahu rasanya diejek. |
| 85.7 | 7.1 | Pak Damar | Kalau kamu tahu rasanya, jangan diam lagi. Besok ada yang mengejek, apa yang kamu lakukan? |
| 93.0 | 5.3 | Bu Ratna | Kamu boleh minta bantuan kami, Raka. Tidak perlu menghadapi mereka sendirian. |
| 98.4 | 4.0 | Raka | Saya akan bilang berhenti, Pak. Lalu saya temani dia. |
| 104.3 | 2.5 | Bima | Kalau fotonya masih disimpan? |
| 106.8 | 7.2 | Bu Ratna | Sepulang sekolah, kita bicarakan berdua, Bima. Memet, boleh Ibu mengajak orang tuamu bicara? |
| 114.2 | 5.3 | Memet | Boleh, Bu. Kalau saya susah ngomong sama Ayah, Ibu temani saya, ya? |
| 119.6 | 5.1 | Bu Ratna | Tentu, Memet. Kalau kamu perlu berhenti sebentar, beri Ibu tanda, ya. |
| 124.9 | 9.8 | Memet | Ji, maaf aku ngedit dan nyebarin fotomu. Aku tahu sakitnya diketawain, tapi aku malah bikin kamu ngerasain itu. |
| 134.8 | 5.9 | Radit | Met, bilang juga di grup, ya. Minta mereka hapus fotonya dan jangan terusin ke siapa-siapa. |
| 140.8 | 4.4 | Memet | Iya, Dit. Ada satu lagi yang belum aku ceritain... |
| 145.4 | 3.7 | Sikka | Permisi, Bu. Boleh saya bicara dari sini dulu? |
| 149.3 | 3.5 | Bu Ratna | Tentu, Sikka. Dari situ juga boleh. |
| 152.9 | 3.5 | Memet | Sikka... kamu mau ngomong sama Aji? |
| 156.5 | 3.5 | Sikka | Ji, yang ngechat kamu semalam itu aku. |
| 160.2 | 9.3 | Memet | “Jangan duduk sama Sikka.” Aku yang ngomong gitu. Aku lihat kamu di pintu, tapi aku pura-pura nggak lihat. Maaf, Sikka. |
| 169.6 | 6.6 | Sikka | Aku nunggu di lorong sampai bel masuk. Kupikir kalau udah ada guru, baru aku bisa duduk. |
| 176.4 | 5.4 | Sikka | Sampai sekarang, tiap mau masuk kelas... aku masih takut, Met. |
| 181.9 | 6.5 | Memet | Aku ngerti. Besok aku bilang ke mereka aku salah. Kamu nggak harus maafin aku sekarang. |
| 188.6 | 4.2 | Sikka | Ji, boleh geser dikit? Aku mau duduk di sebelah kamu. |
| 193.0 | 2.6 | Aji | Iya, sini. Aku geser, ya. |
| 195.7 | 6.8 | Bu Ratna | Sikka, kalau kamu mau, besok pagi Ibu tunggu di depan kelas. Kita masuk bersama, ya. |
| 203.1 | 6.2 | Pak Damar | Muka saya memang begini. Tapi pintu ruangan ini selalu terbuka buat kalian. |

## Epilog

### Cutscene: Epilog

Berkas `Epilog/Epilog.playable` · 23 dialog · panjang 151.0 detik

| Detik | Lama | Pembicara | Dialog |
|---:|---:|---|---|
| 1.6 | 4.4 | Aji (Batin) | Sudah sebulan sejak hari itu di ruang BK. |
| 7.6 | 4.6 | Bima | Ji, hari ini olahraga basket! Kamu satu tim sama aku, ya? |
| 14.0 | 4.3 | Memet | Pagi, semua. Um... boleh masuk bareng? |
| 18.8 | 3.0 | Bima | Ya boleh, dong! Ayo, nanti keburu bel! |
| 29.0 | 3.6 | Bu Ratna | Siapa yang mau membacakan janji kelas kita hari ini? |
| 33.1 | 1.7 | Memet | Saya, Bu. |
| 37.2 | 4.9 | Memet | Di kelas ini, nggak ada yang ditertawakan. Nggak ada yang ditinggal sendirian. |
| 50.5 | 2.4 | Memet | Aku satu tim sama Bima! |
| 53.2 | 2.1 | Bima | Hah? Aku?! |
| 71.9 | 3.4 | Memet | Kamu nggak apa-apa, Bim? Sini, pegang tanganku. |
| 77.9 | 4.5 | Bima | Dulu kamu yang bikin aku jatuh. Sekarang kamu yang bantu aku berdiri. |
| 82.8 | 2.6 | Memet | Ayo. Bola terakhir buat kamu. |
| 87.4 | 3.0 | Memet | Ayo, Bim! Kamu pasti bisa! |
| 101.0 | 3.4 | Aji | Masuuuk! Bima, kamu keren! |
| 107.0 | 3.5 | Radit | Met, tadi kamu hampir oper bola ke Bu Ratna! |
| 111.0 | 2.7 | Memet | Itu namanya strategi rahasia, Dit! |
| 115.2 | 3.3 | Memet | Bim, ini botolmu. Tadi ketinggalan di lapangan. |
| 118.7 | 3.2 | Bima | Makasih, Met. Kamu mau? Bekalku dibagi dua, ya. |
| 122.2 | 3.3 | Sikka | Jangan ada yang gerak! Aku lagi gambar kalian semua. |
| 128.4 | 3.6 | Bu Ratna | Siap, ya? Satu... dua... tiga! |
| 134.8 | 3.9 | Aji (Batin) | Dulu aku pikir satu suara nggak akan mengubah apa-apa. |
| 139.3 | 4.0 | Aji (Batin) | Ternyata, satu suara bisa mengajak yang lain ikut berani. |
| 144.1 | 4.6 | Aji (Batin) | Dan sekarang, nggak ada lagi yang harus menghadapinya sendirian. |

### Dari kode: Kalimat penutup

`Scripts/Campaign/EpilogueScene.cs`

| Baris | Pembicara | Teks |
|---:|---|---|
| 17 | Teks penutup | Satu suara yang berani bisa mengubah satu kelas. |

## Dipakai bersama

### Dari kode: Layar gagal

`Scripts/UI/GameOverUIController.cs`

| Baris | Pembicara | Teks |
|---:|---|---|
| 71 | _layar_ | Waktumu habis sebelum menyelesaikan aksi. Ayo coba lagi! |
| 72 | _layar_ | Kesempatanmu habis. Yuk, coba lagi! |
| 73 | _layar_ | Waktumu habis sebelum selesai menyusun kata. Ayo coba lagi! |
| 74 | _layar_ | Kesempatanmu habis. Susun kembali kata-kata yang tepat! |
| 75 | _layar_ | Kamu belum berhasil mencapai tempat aman. Coba lagi, ya! |
| 76 | _layar_ | Belum berhasil. Ayo coba lagi! |
| 376 | _layar_ | Pilih Respons |
| 407 | _layar_ | Waktu habis! |
| 407 | _layar_ | Kesempatan habis! |
| 408 | _layar_ | Memet menyusul Aji! |
| 408 | _layar_ | Belum berhasil |
| 412 | _layar_ | Coba lagi dari titik terakhir dan cari jalan ke tempat aman. |
| 414 | _layar_ | Pasangkan ketiga keping, lalu tekan Ucapkan sebelum waktu habis. |
| 417 | _layar_ | Pilih kalimat yang membela Bima tanpa mengejek teman. |
| 418 | _layar_ | Pilih dan susun kembali keping kata yang tepat. |
| 427 | _layar_ | Pilih kalimat yang membela Radit tanpa mengejek Memet. |
| 563 | _layar_ | Gagal memuat ulang misi. Coba tekan Coba Lagi atau kembali ke Menu Utama. |
| 604 | _layar_ | Menu utama belum dapat dibuka. Silakan coba lagi. |

### Dari kode: Ringkasan akhir chapter

`Scripts/UI/ChapterOneSummary.cs`

| Baris | Pembicara | Teks |
|---:|---|---|
| 25 | _layar_ | Chapter 01 |
| 25 | _layar_ | Quest Bima |
| 26 | _layar_ | Bekal dan botol dikembalikan |
| 26 | _layar_ | Aji menemani Bima |
| 26 | _layar_ | Melapor bersama Bima |
| 27 | Bu Ratna | “Kamu tidak harus menghadapi ini sendirian.” |
| 28 | _layar_ | Kalau temanmu dirundung, dengarkan ceritanya. / Temani dia bicara dengan guru atau orang dewasa tepercaya. |
| 29 | _layar_ | Lanjut ke Chapter 02 |
| 30 | _layar_ | Chapter 02 |
| 30 | _layar_ | Quest Radit |
| 31 | _layar_ | Kacamata Radit dikembalikan |
| 31 | _layar_ | Melapor ke Bu Ratna |
| 32 | Bu Ratna | “Bantu temanmu tanpa membalas.” |
| 33 | _layar_ | Ajak temanmu ke tempat aman. Ceritakan apa yang kamu lihat / kepada guru agar kalian bisa mendapat bantuan. |
| 34 | _layar_ | Lanjut ke Chapter 03 |
| 35 | _layar_ | Chapter 03 • Bagian 1 |
| 35 | _layar_ | Quest Memet |
| 36 | _layar_ | Melihat sisi lain Memet |
| 36 | _layar_ | Membalas pesan Fatimah |
| 37 | Fatimah | “Kamu boleh cerita kapan pun kamu siap.” |
| 38 | _layar_ | Kalau fotomu disebar, simpan buktinya dan jangan membalas ejekan. / Ceritakan kepada orang yang kamu percaya. |
| 39 | _layar_ | Lanjut ke Bagian 2 |
| 40 | _layar_ | Chapter 03 • Bagian 2 |
| 40 | _layar_ | Quest Raka |
| 41 | _layar_ | Botol dan kacamata ditemukan |
| 41 | _layar_ | Semua siap menemui Bu Ratna |
| 42 | Raka | “Kali ini aku nggak mau diam.” |
| 43 | _layar_ | Diam bisa membuat perundungan terus berjalan. / Ajak teman yang kamu percaya, lalu melapor bersama. |
| 44 | _layar_ | Lanjut ke Chapter 04 |
| 45 | _layar_ | Chapter 04 |
| 45 | _layar_ | Quest Panggilan BK |
| 46 | _layar_ | Berani bercerita di Ruang BK |
| 46 | _layar_ | Foto ditarik dari grup kelas |
| 47 | Pak Damar | “Pintu ruangan ini selalu terbuka buat kalian.” |
| 48 | _layar_ | Minta maaf berarti mengakui kesalahan dan memperbaikinya. / Teman yang terluka boleh butuh waktu untuk memaafkan. |
| 49 | _layar_ | Lanjut ke Epilog |
| 97 | _layar_ | Unseen Side |
| 113 | _layar_ | Quest selesai |
| 177 | _layar_ | Kembali ke Menu |
| 239 | _layar_ | Belum bisa menyimpan atau berpindah. Coba lagi. |

### Dari kode: Papan kartu kata

`Scripts/UI/QuestKataUIController.cs`

| Baris | Pembicara | Teks |
|---:|---|---|
| 59 | _layar_ | Pilih satu keping kata lalu pasangkan ke slot di atasnya, kemudian tekan Ucapkan. |
| 843 | _layar_ | Pasang di kotak {slotIndex + 1}. Klik atau tekan A / Enter. |
| 898 | _layar_ | Keping ini hanya bisa dipasang di {SlotName(_selectedCol)}. |
| 936 | _layar_ | Keping ini hanya bisa dipasang di {SlotName(_selectedCol)}. |
| 1101 | _layar_ | Tepat! Susunan kata sudah sesuai. |
| 1267 | _layar_ | {GuidedTitle} / {value} |
| 1270 | _layar_ | {GuidedTitle} / <size=77%>{value}</size> |
