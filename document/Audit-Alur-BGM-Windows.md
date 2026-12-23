# The Unseen Side — pemeriksaan alur, musik dan build Windows

**Status 22 Desember 2026** — Musik gameplay sudah terpasang. Kompilasi skrip untuk Windows 64-bit berhasil. Build lengkap belum menghasilkan EXE baru.

## Alur yang diperiksa

| Bagian | Jalur utama dan titik pemeriksaan |
| --- | --- |
| Pembuka | Bootstrap → menu → Prologue → keluar mobil → Tutorial. Pilihan Prolog di menu memakai scene mobil. |
| Perkenalan | Masuk kelas → berkenalan dengan teman → istirahat dan pulang bersama → Level01. Director TanyaSikka kosong, tetapi skrip melewatinya bila tidak ada Timeline. |
| Chapter 1 | Istirahat → Bima → kantin → pencarian botol dan bekal → pengembalian → laporan ke Bu Ratna → ringkasan. |
| Chapter 2 | Pembukaan → tugas perpustakaan → pencarian kacamata Radit → kembali ke kelas → Aji vs Memet → duel → laporan. |
| Chapter 3 | Pulang sekolah → rumah Memet → HP Memet → HP Aji → cerita dan kilas balik Raka → bantu Bima dan Radit → ajak Fatimah → kembali ke Raka. |
| Chapter 4 | Panggilan BK → perjalanan ke pintu → cutscene ruang BK → respons pemain → pengakuan dan kilas balik Memet → Epilog. |
| Epilog | Level05 memuat 10 langkah dari menyapa Vivi, membuat kesepakatan kelas, mendengar pilihan Sikka hingga keluar melalui gerbang. Penutup menyimpan status selesai dan memuat menu. |

## Temuan sebelum rilis

1. **Build Windows.** Profil Windows memakai 33 scene aktif. Seluruh file dan GUID cocok. Saat build lengkap, Unity kehilangan koneksi ke compiler FXC untuk URP/Lit, ForwardLit, DX11. Proses berakhir tanpa EXE baru. Kompilasi skrip Windows terpisah setelah revisi musik menghasilkan Assembly-CSharp.dll. Perlu build penuh yang berhasil dan uji EXE sebelum distribusi.
2. **Akses ke BK sudah diperbaiki.** Kartu Bagian 4 — Ruang BK berada di antara Bagian 3 dan Epilog. Uji Play Mode dengan tiga save sementara memastikan kartu BK terkunci pada progres 3, terbuka pada progres 4 dan tetap tersedia saat Epilog terbuka pada progres 5. Menekan Mainkan dari kartu BK memuat Level04_PanggilanBK dengan musik Rumah. Kartu ini membuka awal bagian BK. Akses langsung ke checkpoint melalui tombol Lanjut di menu utama masih belum terhubung.
3. **Prolog.** Prologue dan Prologue Keluar Mobil memiliki referensi prefab yang hilang dengan GUID ee9f4340d77413e48ab1b59ae10abb27. Objek tersebut disetel nonaktif. Belum ada bukti bahwa referensi itu menghentikan alur utama.
4. **Identitas rilis.** Player Settings masih memakai DefaultCompany, BullyingEducationGame dan versi 1.1.0-prototype. Periksa migrasi save jika identitas produk diubah.

## Cakupan uji audio

Dalam Play Mode, satu sumber musik berulang terdeteksi pada sampel masing-masing dari 12 scene gameplay. Pengujian menggunakan save terpisah, perpindahan scene langsung, dan checkpoint untuk melewati pembuka tertentu. Sebagian sampel diambil ketika dialog atau pembuka masih berlangsung. Pemilihan lagu dasar juga diuji terpisah, termasuk kembalinya musik setelah panel kuis ditutup. Lihat [daftar musik](Musik-Cutscene.md).

Uji ini belum mencakup satu permainan penuh dari awal sampai tamat, semua percabangan, setiap perpindahan audio, atau pengujian versi mandiri.
