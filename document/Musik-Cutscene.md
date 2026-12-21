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

## Catatan pemeriksaan

- Kedua scene mobil di prolog mempertahankan `CutsceneMusic` agar lagu Curious Motif Tanpa Drum menyambung saat scene berganti.
- Dua Timeline bernama `Istirahat` punya alur berbeda. Di prolog musik berubah ketika Memet muncul pada detik 11,45. Di Level01 musik Bu Ratna mengiringi pengumuman sampai akhir.
- Di kantin, musik berubah ketika Memet menyela pada detik 15,6 dan ketika bekal direbut pada detik 26. Di ruang BK, musik mengikuti perubahan dari konflik ke pengakuan dan dukungan.
- Timeline `Level03_02_RakaBercerita`, `Level03_02_Penutup` dan `TL04_Memet_Masuk_BK` berdurasi nol. Musik mengikuti alur skrip di Level03 bagian kedua dan scene panggilan BK.
- Langkah Memet memakai empat klip di `Resources/SFX/PlayerSteps`. Pemutaran mengikuti kontak kaki saat karakter berpindah di lantai.
