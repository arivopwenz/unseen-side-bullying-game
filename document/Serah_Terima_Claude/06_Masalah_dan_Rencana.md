# 06 · Masalah dan rencana

**Status bukti**

- **Pasti**: terbaca jelas di kode atau aset.
- **Perlu diuji**: kemungkinan dari membaca kode, belum dibuktikan dengan bermain.

Nomor 1 sampai 8 sudah dikerjakan, yang lain belum. Nomor baris di dokumen ini bisa bergeser sejak perbaikan itu.

## Prioritas 1 · Level 4

### 1. Level 4 tidak punya tantangan
**Selesai sebagian, 1 Januari 2027.** Pemilik proyek memilih gagal lunak untuk tiga kartu jawaban BK: 3 kali salah membuat meter tekanan penuh, Bu Ratna memberi jeda, lalu putaran itu diulang (`Level04BKDirector.cs`, `TakeBreak`). Tiap putaran sekarang diawali aksi menangkis ejekan (`Level04ShadowFight.cs`). Quest HP (bukti, laporan, tarik foto) tetap tanpa batas dan masih berupa memilih kata.

### 2. Tidak ada titik simpan di bagian A
**Selesai 1 Januari 2027.** Penanda `L04/reported` ditulis di `SwitchPerspective`. Lanjutkan langsung membuka bagian Memet. Nomor putaran kartu di bagian C belum disimpan.

### 3. Tuduhan Memet tidak pernah dijawab
**Selesai 1 Januari 2027.** Pembuka bagian C sekarang menjawab tuduhan itu (`Level04BKDirector.cs`, `Start`).

### 4. Kalimat berulang antara bagian B dan C
**Selesai sebagian, 1 Januari 2027.** Pembuka bagian C tidak lagi mengulang bagian B, dan subtitle tangisan tidak lagi mengulang pengakuan. Pengakuan di putaran 3 dan detik 124,9 bagian D tetap ada, karena yang kedua adalah permintaan maaf dan sudah bersuara.

### 5. Quest tarik foto bisa terlewat
**Selesai 1 Januari 2027.** Quest sekarang tetap dijalankan walau cutscene sudah sampai akhir. Lolos uji pada 10 fps.

### 6. Tangisan Memet tidak bisa dilewati atau dijeda
**Selesai 1 Januari 2027.** Bisa dijeda dan dilewati dengan menahan `E`. Subtitle pertama tampil 4,5 detik.

### 7. Berlari ke pintu melewatkan isi hati Memet
**Selesai 1 Januari 2027.** Kalimat 8 sampai 10 selalu terdengar, dan mulai lebih awal kalau pemain bergegas.

### 8. Alasan pemanggilan tidak nyambung
**Selesai 1 Januari 2027.** Dialog ajakan Raka diubah. Memet belum menduga apa pun sebelum jalan.

### 9. Hal teknis Level 4 yang rapuh
**Pasti.**

- Posisi pintu dan kamera ditulis sebagai angka tetap: `Level04Opening.cs:52, 259, 273` dan `Level04Procession.cs:37–40, 148`. Kalau bangunan digeser, adegan rusak tanpa galat.
- Titik quest tarik foto bergantung pada teks `hapus fotonya` (`Level04RoomCutscene.cs:94`).
- Kartu yang datanya rusak dianggap benar (`Level04BKDirector.cs:111–112`).
- `MarkRoomEntry` tidak menyimpan apa pun kalau chapter aktif bukan 4 (`CampaignCheckpoint.cs:173`). Ini bisa terjadi saat menguji scene langsung dari editor.
- Pilihan di dua quest HP tidak diacak, jadi mudah dihafal saat mengulang.

## Prioritas 2 · Di luar Level 4

### 10. Epilog tanpa suara dialog
**Pasti.** `Epilog.playable` hanya punya trek pantulan bola dan suasana. Cutscene lain semuanya bersuara. Perlu 23 rekaman. Per 1 Januari 2027, 15 rekaman (Memet, Bima, Sikka) sudah ada di `Audio/Voice/16-epilog` tapi belum dipasang ke Timeline. Sisanya nomor 1, 5, 14, 15, 20, 21, 22, dan 23 (Aji, Radit, Bu Ratna), yang suaranya hanya ada di akun ElevenLabs lama. Daftar kalimatnya ada di `document/Backup-Voice/README.md` bagian 4.

### 11. Level 3 bagian 2 tanpa titik simpan
**Selesai 1 Januari 2027.** Tiap tahap disimpan saat dimulai (`SetStage`), termasuk jumlah tong dan pohon yang sudah diperiksa. `Restore` di `Level03PartTwoDirector.cs` memulihkan posisi Aji, botol, kacamata, dan teman yang ikut. Tombol Ulangi di menu jeda tetap mulai dari awal.

### 12. Progres hilang di layar ringkasan Level 3
**Selesai 1 Januari 2027.** Bagian 1 dan 2 menyimpan sebelum `PlaySummary`.

### 13. Pencarian Level 3 selalu sama
**Pasti.** Botol dan kacamata selalu di tempat terakhir, dan urutannya dipaksa. Pemain tidak benar-benar mencari. Dialog Aji menyebut "belakang kantin" dan "pohon terakhir", jadi mengacak letak berarti mengubah dialog dan suaranya.

### 14. Gagal kartu di Level 3 mengulang dialog
**Pasti.** `Level03PartTwoDirector.cs:414–419`. Lebih nyaman kalau langsung membuka kartu lagi.

### 15. Pilihan duel hampir tidak berpengaruh
**Pasti.** Jawaban "Kamu yang mulai, Met." tidak punya akibat selain Raka tidak dipanggil (`ClassroomDuel.cs:817`).

### 16. Lanjutkan prolog berbeda di dua menu
**Pasti.** Menu utama selalu membuka Tutorial, sedangkan pilih chapter membuka bagian terakhir (`MainMenuFlow.cs:92`, `ChapterSceneFlow.cs:64`).

### 17. Performa Level 1
**Perlu diuji.** Biasanya 26 sampai 30 fps di editor, tetapi dua kali pernah turun ke sekitar 2 fps tanpa sebab yang ditemukan.

## Prioritas 3 · Rapi-rapi

- Memet memakai "gue" hanya di Perkenalan, di tempat lain "aku".
- Penulisan nama di Timeline campur: `Memet` dan `MEMET`.
- Hapus kode dan aset lama di [01](01_Alur_dan_Sistem.md#yang-tidak-dipakai) setelah dikonfirmasi pemilik proyek.
- Perbarui `README.md` di folder utama.

## Daftar uji setelah mengubah Level 4

1. Main dari Level 3 sampai Level 4 tanpa berhenti. Foto di HP harus sama dengan pilihan di Level 3.
2. Buka Level 4 langsung dari pilih chapter. Foto cadangan harus muncul.
3. Coba semua jawaban salah di tiga quest dan tiga kartu.
4. Keluar dan lanjutkan di bagian A, B, C, dan D.
5. Lewati setiap cutscene, termasuk Ending sebelum dan sesudah detik 140.
6. Jeda di setiap bagian, lalu pilih Ulangi.
7. Ulangi semuanya dengan gamepad.
8. Pastikan Epilog terbuka dan layar TAMAT kembali ke menu.
