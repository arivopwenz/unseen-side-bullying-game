# Pemeriksaan animasi cutscene

Unity 6000.6.3f1. Pemeriksaan mencakup 47 aset Timeline di `Assets/_Game`, termasuk 42 berkas `.playable` dan 5 berkas `.asset`. Dari 1.838 klip, 668 memakai AnimationPlayableAsset. Semua klip animasi tersebut memiliki referensi AnimationClip.

## Alur yang dimainkan

| Bagian | Timeline | Klip dialog bernama | Hasil |
| --- | --- | ---: | --- |
| Prolog di mobil | Prologue, Prologue Turun mobil | 26 | Aji yang duduk di mobil memakai pose Timeline sejak awal. Aji di luar mobil tetap memiliki trek sendiri. Ayah, Aji dan Bima merespons percakapan. |
| Prolog di sekolah | MasukKelas, TanyaSikka, Istirahat, Pulang Bersama | 28 | Aji di koridor baru aktif saat kamera berpindah. Pada 34,78 detik ia masih nonaktif dan pada 34,82 detik Animator sudah aktif. Ekspresi saat Bima didorong terpisah dari adegan istirahat Level 1. |
| Level 1 | Istirahat, Canteen, Cutscene BotolTimeline | 21 | Naskah ekspresi yang sudah ada dipertahankan. Pemilihan ekspresi mengikuti Timeline di scene masing-masing, termasuk saat scene tambahan dimuat. |
| Level 2 | Intro Bu Guru beri tugas, Perpustakaan Membaca, Memet Sampai, Aji vs Memet | 31 | Pose awal siap sebelum loading berakhir. Siswa yang duduk tidak dikendalikan gerakan pemain. Delapan siswa di pembukaan dan enam di perpustakaan menunjukkan sudut lutut 88–99° pada frame awal. |
| Level 3 | Memet Pulang ke Rumah, Level03_02_RakaBercerita | 29 | Ekspresi Memet dan Raka mengikuti pertengkaran dan permintaan maaf. Model kilas balik memakai tulang rahang tersendiri. Keempat giliran bicara sudah diuji dengan gerak rahang pembicara saja. |
| Level 4 | Berani Bercerita, Masuk Bersama, Sapaan Bu Ratna, Ruang BK, Ruang BK - Satu Bangku | 69 | Tiga Timeline pertama dipasang oleh Level04Opening saat permainan berjalan. Pemeriksaan mencakup reaksi pendengar, kilas balik keluarga, tanggapan guru dan masuknya Sikka. |
| Epilog | CS_L05-Q01, CS_L05-Q07 | 19 | Ekspresi mengikuti pembagian tugas dan refleksi Aji. Dialog batin tetap menggunakan aturan yang menonaktifkan gerak bicara. |

## Bukti pengujian

- Unity Editor mengevaluasi 288 titik waktu pada 19 Timeline dengan director di scene, termasuk awal, akhir dan bagian dialog. Semua 256 klip kamera di jalur ini memiliki referensi kamera. Tiga Timeline pembuka Level 4 memakai kamera yang dikendalikan lewat skrip.
- Dari 223 klip dengan nama pembicara, 219 menghasilkan ekspresi terarah pada pertengahan klip. Empat klip lain memakai animasi rahang di gang. Pengujian rahang mencakup keempat rentang dialog dan membandingkan kurva selain rahang dengan versi sebelumnya.
- Pengujian Play Mode mencakup bagian awal Prologue Turun mobil, pembukaan kelas Level 2 dan Berani Bercerita di Level 4. Ekspresi diperiksa pada karakter yang terlihat. Contohnya, ketika Memet meminta kacamata sebagai jaminan, Memet mengejek, Radit takut dan Aji khawatir. Console terakhir tidak memuat error.
- Seluruh scene dalam folder cutscene diperiksa ulang. Setiap Animator humanoid aktif memiliki pengendali animasi atau trek dengan animasi. Delapan model di Chapter02_Istirahat 2, CS_L02_AncamanKoridor dan CS_L04_IntakeBK kini memakai sistem wajah. Enam karakter latar di tiga scene Level 2 mendapat animasi diam.

## Batas pemeriksaan

Pemeriksaan aset mencakup versi alternatif dan prototipe. Empat Timeline berdurasi nol dibiarkan kosong. `Level03_02_Penutup` meneruskan percakapan lewat Level03PartTwoDirector. `TL04_Memet_Masuk_BK` sudah digantikan oleh jalan menuju pintu dan perpindahan ke ruang BK. Pembukaan rumah memakai MemetHomeOpening, sedangkan prolog mobil memakai Prologue dan Prologue Turun mobil. Dengan demikian `Level03_RumahMemet First Meet` dan `Cutscene Prologue` tidak perlu disisipkan ke alur.

Pengujian belum mencakup pemutaran semua adegan dari awal sampai akhir, seluruh pilihan interaktif, atau build mandiri. Waktu ekspresi di `FaceScript.cs` mengikuti detik Timeline. Periksa ulang penanda ekspresi bila dialog digeser atau dipotong.
