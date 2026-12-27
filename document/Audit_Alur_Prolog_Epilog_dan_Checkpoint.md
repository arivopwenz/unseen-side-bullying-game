# Audit alur Prolog sampai Epilog

## Hasil utama

Jalur cerita aktif tersambung dari Prolog sampai Epilog. Masalah yang paling terasa saat bermain ulang adalah tercampurnya akses chapter dengan posisi terakhir pemain. Pemain yang sudah membuka Epilog tetap boleh memulai misi Bima dari awal tanpa diarahkan kembali ke Epilog.

## Progres dan ulang permainan

- Memilih kartu dengan checkpoint aktif memberi pilihan **Lanjutkan**, **Mulai ulang**, atau **Batal**. Jika tidak ada checkpoint yang dapat dimainkan, kartu langsung membuka awal bagian tersebut.
- **Lanjut** pada ringkasan membawa pemain ke bagian berikutnya. Checkpoint bagian lama dibersihkan ketika bagian berikutnya dimulai lagi. Akses chapter yang telah dibuka dipertahankan.
- Pemain yang sudah tamat bisa memilih **Mulai ulang** atau **Jelajahi sekolah** di kartu Epilog. Jelajah bebas memang tidak mempunyai misi aktif.
- Checkpoint berada di titik cerita tertentu. Di CH3, bagian kedua dimulai saat menemui Raka. Di CH4, pemain bisa kembali ke awal cutscene masuk BK atau awal cutscene penutup. Pemain yang keluar di tengah tiga pertanyaan BK mengulang percakapan dari awal. Belum ada penyimpanan tiap kalimat atau tiap kotak jawaban.

## Catatan per bagian

| Bagian | Alur aktif | Penilaian dan tindakan yang disarankan |
| --- | --- | --- |
| Prolog | Di mobil → turun → tutorial bersama Bima → perkenalan kelas → pulang | Urutan mengenalkan teman sebelum kejadian di kantin sudah jelas. Uji lagi tutorial pemain baru tanpa bantuan pengembang, terutama petunjuk masuk kelas. |
| CH1 | Sapa Bima → kantin → susul Memet dan Raka → cari botol serta bekal → kembalikan → lapor | Tujuan konkret dan laporan ke Bu Ratna sudah tepat. Ketika benda Bima hilang lagi di CH3, beri satu kalimat bahwa kejadiannya berulang. |
| CH2 | Tugas perpustakaan → cari kacamata Radit → konfrontasi → menghindar dan mencari bantuan → lapor | Periksa waktu perpindahan dari cutscene ke duel. Batas di `LibraryStoryScenes` masih 45,52 detik, sedangkan Timeline `Aji vs Memet` sekarang sekitar 35,95 detik. Batas itu tak pernah tercapai. Pertimbangkan sinyal Timeline agar awal kontrol pemain mengikuti gerakan, lalu uji perpindahan kamera. |
| CH3 bagian 1 | Rumah Memet → HP Memet → HP Aji → pesan Raka dan pengirim anonim | Tujuan mengenali ejekan sudah tertulis. Setelah pemain memeriksa draf, tegaskan bahwa Memet sendiri memilih mengirimkannya. Pemain sudah berhasil mengenali masalah. |
| CH3 bagian 2 | Cerita Raka → Bima dan botol → Radit dan kacamata cadangan → Fatimah → berkumpul di depan perpustakaan | Adegan Memet menyembunyikan botol sudah ada. Pencarian tiga tong lalu beberapa pohon terasa berulang. Usulan pertama adalah memperpendek pencarian kacamata menjadi satu petunjuk dari Radit dan satu lokasi. |
| CH4 | Pilih bukti → lapor Bu Ratna → ikuti Raka sebagai Memet → percakapan BK → tarik foto dan kirim pesan → Sikka | Pertahankan latihan memilih bukti dan memperbaiki kesalahan. Selaraskan riwayat Memet dan Raka, lalu perbaiki pertanyaan BK di bawah. |
| Epilog | Beberapa minggu kemudian → proyek kelas → minta izin Sikka → pulang | Pilihan Sikka tentang karyanya menguatkan tema izin. Pertimbangkan menunjukkan satu tindakan kecil Memet, misalnya menanyakan izin sebelum memasang foto kelas. |

## Penilaian quest CH4

**Layak dipertahankan dengan revisi terarah.** Bagian terkuat ada di kedua ujung chapter. Bima membolehkan Aji menunjukkan foto hanya kepada Bu Ratna. Radit menolak, dan pemain tidak harus membuka fotonya untuk melapor. Di akhir, Memet mengambil tindakan lewat HP sendiri. Pemain menarik tiga foto, mengakui kesalahan, dan meminta teman menghapus salinan. Sikka boleh belum memaafkan.

### Prioritas sebelum rekaman ulang

1. **Samakan cerita gang.** Di `Level03_02_RakaBercerita` dua kakak SMA menghalangi Memet dan Raka. Raka mengajak Memet pulang sambil berpegangan tangan. Di `Ruang BK - Satu Bangku` sekitar detik 28, 62, dan 80 masih ada cerita anak sebelah, Raka ikut tertawa dan mencari teman lain. Gunakan versi CH3 sebagai acuan. Raka bisa mengatakan, “Waktu di gang, aku pegangan tangan sama Memet. Tapi waktu Bima diejek di kelas, aku malah ikut ketawa.” Ini membedakan dua peristiwa.
2. **Perjelas alasan ke BK.** Raka menyebut piket di koridor, lalu Memet merasa dibohongi. Jika konflik kepercayaan memang disengaja, beri Raka kesempatan mengakuinya. Contoh dialognya, “Maaf, Met. Aku tadi bilang soal piket karena bingung mau mulai dari mana. Harusnya aku jujur.” Jika alasan piket dihapus, sesuaikan juga protes Memet dan sulih suara yang terkait.
3. **Kurangi pengulangan.** Akhir Timeline masuk BK dan awal `Level04BKDirector` sama-sama membahas apa yang Aji tahu dari Raka. Cukup sekali. Ganti petunjuk “Bicara empat mata” dengan “Ceritakan ke Bu Ratna tanpa meneruskan foto” saat teman-teman masih ada di kantor.
4. **Beri pilihan untuk berhenti sejenak.** Tekanan meningkat setiap jawaban selesai. Pemain dapat mengira bahwa jawaban yang benar membuat Memet gagal. Pakai penanda “Cerita Memet 1/3” dan beri kesempatan meminta jeda sebelum lanjut. Jangan menjadikan ledakan emosi sebagai satu-satunya kesan berhasil.

### Usulan tiga pertanyaan di BK

Tiga kotak, petunjuk pendek, dan waktu bebas sudah cocok untuk siswa SMP. Versi ini memisahkan tindakan, dampak yang terlihat, dan tanggung jawab. Setiap baris menunjukkan contoh isi tiga kotak.

| Pertanyaan Aji | Isi jawaban Memet | Petunjuk |
| --- | --- | --- |
| “Met, waktu aku jatuh, fotoku kamu apain?” | Aku / edit fotomu / tanpa izin. | Siapa · tindakan · izin |
| “Setelah fotonya dikirim, apa yang kamu lihat di grup?” | Bima dan Radit / minta fotonya tak disebar / lalu keluar dari grup. | Siapa · permintaan · setelah itu |
| “Sekarang kamu mau bantu gimana, Met?” | Aku akan / tarik fotonya / dan minta teman berhenti menyebarkannya. | Siapa · tindakan · ajakan |

Sebelum pertanyaan ketiga, beri Memet kesempatan mengungkapkan rasa takutnya dengan kata-katanya sendiri. Pertanyaan lama “Kukira mereka salah paham” meminta pemain menebak dugaan Memet.

## Verifikasi

- Inspeksi scene di Unity, daftar build, jalur script, isi dialog Timeline dan kartu jawaban BK. Pemeriksaan memakai scene aktif `Level04_PanggilanBK` dan `Level04_RuangBK`.
- Uji Play Mode menggunakan save terpisah, termasuk CH1 dengan barang sudah dikembalikan, CH2 dengan penanda perpustakaan selesai, CH3 bagian 2, dua checkpoint BK, Epilog tamat, dan Epilog di langkah ketiga.
- Saat penutup BK dilanjutkan, Timeline berhenti sekitar detik 140,7. Memilih dua foto belum menutup quest. Setelah tiga foto dipilih dan pesan yang benar dikirim, Timeline berjalan lagi. Tombol Lanjut membuka `L05-Q01`.
- Pengujian memakai pilihan menu, data buatan dan percepatan beberapa Timeline. Belum dilakukan satu sesi penuh tanpa lompatan, pengujian semua kegagalan penyimpanan, atau pengujian build mandiri. Usulan dialog dan desain di atas belum mengganti materi cerita atau audio.
