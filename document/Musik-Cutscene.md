# Musik The Unseen Side

Semua file musik berada di `Assets/_Game/Audio/BGM`. Prefab `Assets/_Game/Resources/StoryMusic.prefab` menyimpan referensi klip. Fungsi `StoryMusic.Cue` memilih musik berdasarkan nama scene, nama Timeline dan waktu dalam detik.

## Musik baru dari ElevenLabs

Ketiga lagu menggunakan Eleven Music v2 dalam mode instrumental tanpa drum. Total penggunaan yang tercatat sebesar 900 kredit.

| Tema | File | Durasi | ID generasi |
| --- | --- | --- | --- |
| Ancaman dan konflik | BGM - Ancaman.mp3 | 36 detik | `npS8qgJepJxkMvav2TaG` |
| Kesedihan dan keluarga | BGM - Rumah.mp3 | 44 detik | `h5Hv0Oq271SxxNKAoMW6` |
| Dukungan dan rekonsiliasi | BGM - Berdamai.mp3 | 40 detik | `Ls5vttFgM6q81UZ4zSUB` |

## Lima rekaman dari proyek

| File | Pemakaian |
| --- | --- |
| BGM - Cutscene Istirahat 1 Bu Ratna.wav | Bu Ratna mengumumkan istirahat |
| BGM - Dikejar memet.wav | Pengejaran setelah Aji mengambil botol, hingga mencapai tempat aman |
| BGM - Memet dan Raka Nakal biasa.wav | Ejekan ringan di kelas, percakapan tentang barang Bima dan akhir pengembalian botol. Rekaman asli mengandung drum |
| BGM - Memet dan Raka lebih Nakal .wav | Gangguan di kantin, tekanan terhadap Radit, awal perjalanan pulang dan HP Memet |
| BGM - Quiz Kata.wav | Kuis susun kata, termasuk penyusunan caption di HP |

## Musik gameplay

`StoryMusic.GameplayTheme` menentukan musik dasar setiap scene. Kuis, Timeline, penyergapan, pencarian dan pengejaran dapat mengambil alih. Saat skrip melepas tema khusus dengan `SetTheme(Theme.None)`, musik dasar kembali. Musik dasar turun menjadi 60% dari volume biasanya selama status `Dialogue`. Menu jeda dan layar pemuatan menjeda pemutaran.

| Scene | Musik dasar |
| --- | --- |
| Tutorial, Level01 | Chalkboard_Mornings |
| Perkenalan, level03_Bagian02 | Sunlight_on_the_Desk |
| Level02_bagian1 | Curious Motif Tanpa Drum |
| Level02_bagian2, level03_Hp_Aji | BGM - Ancaman |
| Level03 MemetHouse, Level04_PanggilanBK, Level04_RuangBK, Level04 lama | BGM - Rumah |
| level03_Hp | BGM - Memet dan Raka lebih Nakal |
| Level05 | BGM - Berdamai |

Saat pemain memeriksa draf di HP Memet, kuis memakai BGM - Quiz Kata. Setelah semua unggahan terkirim dan teman-teman meninggalkan grup, musik berganti ke BGM - Rumah.

## Catatan pemeriksaan

- Kedua scene mobil di prolog mempertahankan `CutsceneMusic` agar lagu Curious Motif Tanpa Drum menyambung saat scene berganti.
- Dua Timeline bernama `Istirahat` punya alur berbeda. Di prolog musik berubah ketika Memet muncul pada detik 11,45. Di Level01 musik Bu Ratna mengiringi pengumuman sampai akhir.
- Di kantin, musik berubah ketika Memet menyela pada detik 15,6 dan ketika bekal direbut pada detik 26. Di ruang BK, musik mengikuti perubahan dari konflik ke pengakuan dan dukungan.
- Kilas balik `Level03_02_RakaBercerita` memakai BGM - Ancaman hingga detik 17,66 lalu BGM - Rumah. Saat pemain kembali mengendalikan Aji, musik sekolah kembali.
- Langkah Memet memakai empat klip di `Resources/SFX/PlayerSteps`. Pemutaran mengikuti kontak kaki saat karakter berpindah di lantai.
