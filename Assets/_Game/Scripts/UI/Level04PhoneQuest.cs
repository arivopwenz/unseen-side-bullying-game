using System;
using BullyingGame.Audio;
using BullyingGame.Events;
using UnityEngine;
using UnityEngine.UI;

namespace BullyingGame.UI
{
    internal sealed class Level04PhoneQuest
    {
        private readonly Level04PhoneView view;
        private readonly Level03PhonePost[] posts;
        private readonly Action complete;
        private readonly Button[] buttons = new Button[9];
        private readonly bool[] picked = new bool[6];
        private readonly int[] phrase = { -1, -1, -1 };
        private bool finished;
        private static readonly string[] Names = { "Bima", "Radit", "Aji" };

        private Level04PhoneQuest(Action done)
        {
            view = new GameObject("Chapter 4 - HP", typeof(RectTransform)).AddComponent<Level04PhoneView>();
            posts = Level04GroupHistory.Read();
            complete = done;
        }

        internal static void Evidence(Action done) => new Level04PhoneQuest(done).Inbox();
        internal static void Report(Action done) => new Level04PhoneQuest(done).Words(false);
        internal static void Repair(Action done) => new Level04PhoneQuest(done).Uploads();

        private void Inbox()
        {
            view.Page("HP AJI   /   GRUP KELAS", "Siapkan bukti", "Pilih tiga bagian dari chat semalam untuk ditunjukkan ke Bu Ratna.",
                "Bima mengizinkan Bu Ratna melihat fotonya.", "Tandai bukti", CheckEvidence);
            string[] options =
            {
                "Pesan pribadi\nIsi curhat teman",
                "Memet\nFoto editan Bima",
                "Memet\nTeks di foto Bima",
                "Ketua kelas\nJadwal piket",
                "Info grup\nBima dan Radit keluar",
                "Profil\nNomor HP teman"
            };
            for (int i = 0; i < options.Length; i++)
            {
                int id = i;
                buttons[i] = view.Option(i, 2, options[i], () => Toggle(id, false), i == 1 ? posts[0].Photo : null);
            }
            EvidenceInfo();
        }

        private void Toggle(int id, bool remove)
        {
            picked[id] = !picked[id];
            buttons[id].targetGraphic.color = picked[id] ? Level04PhoneView.Mint : Level04PhoneView.Paper;
            if (remove) UploadInfo();
            else EvidenceInfo();
        }

        private int Count => Array.FindAll(picked, value => value).Length;

        private void EvidenceInfo(string error = null)
        {
            string caption = string.IsNullOrWhiteSpace(posts[0].Caption) ? "Memet mengajak teman sekelas mengejek Bima." : posts[0].Caption;
            view.Info("Memet menulis\n\n" + caption, Count + " / 3 bukti dipilih",
                error ?? "Cari foto Bima, tulisan Memet, dan apa yang terjadi setelahnya.", error != null);
        }

        private void CheckEvidence()
        {
            if (picked[0] || picked[5])
                EvidenceInfo("Jaga privasi teman. Lepas pilihan curhat atau nomor HP.");
            else if (picked[3])
                EvidenceInfo("Jadwal piket tidak terkait dengan kiriman Memet.");
            else if (Count != 3)
                EvidenceInfo("Cari foto, teks yang menyertainya, dan apa yang terjadi sesudahnya.");
            else
            {
                view.Page("HP AJI   /   PRIBADI", "Bukti siap", "Tunjukkan langsung kepada Bu Ratna di kantor guru.",
                    "Hanya di HP Aji", "Tutup HP", Finish);
                view.Info("Foto editan Bima\nTeks dari Memet\nBima dan Radit keluar", "3 bukti ditandai", "Tidak ada foto yang diteruskan.");
                view.Receipt("Aku bisa cerita ke Bu Ratna tanpa bikin foto ini makin tersebar.");
            }
        }

        private void Uploads()
        {
            view.Page("HP MEMET   /   GRUP KELAS", "Tarik kirimanmu", "Tandai semua foto yang kamu unggah tanpa izin.",
                "Radit baru saja memintamu menghentikan penyebarannya.", "Hapus di grup", Remove);
            for (int i = 0; i < posts.Length; i++)
            {
                int id = i;
                buttons[i] = view.Option(i, 1, "Kirimanmu     /     Foto editan " + Names[i],
                    () => Toggle(id, true), posts[i].Photo);
            }
            UploadInfo();
        }

        private void UploadInfo(string error = null) =>
            view.Info("Kalau aku tarik sekarang, salinan yang sudah disimpan teman masih bisa beredar.",
                Count + " / 3 kiriman dipilih", error ?? "Hapus kiriman dari grup, lalu minta teman menghapus salinannya.", error != null);

        private void Remove()
        {
            if (Count != posts.Length)
            {
                UploadInfo("Masih ada foto yang belum dipilih. Lindungi ketiga temanmu.");
                return;
            }
            // The original exchange is Aji's private evidence. Only remove the public copies.
            Words(true);
        }

        private void Words(bool repair)
        {
            string[] choices = repair ? new[]
            {
                "Aku cuma bercanda.", "Maaf, aku sebar foto tanpa izin.", "Kalian terlalu sensitif.",
                "Tolong hapus fotonya", "Simpan saja fotonya", "Jadikan stiker saja",
                "dan kirim ke teman.", "dan jangan bilang guru.", "dan jangan sebar lagi."
            } : new[]
            {
                "Bu, tolong hukum mereka.", "Bu, kami mau balas.", "Bu, kami butuh bantuan.",
                "Jadwal piket berubah", "Foto kami disebar tanpa izin", "Katanya ada yang ribut",
                "di grup kelas semalam.", "di lapangan tadi.", "di grup lain, mungkin."
            };
            int[] answer = repair ? new[] { 1, 3, 8 } : new[] { 2, 4, 6 };
            string[] tips = repair ? new[]
            {
                "Minta maaf dan sebutkan kesalahanmu.",
                "Minta teman menghapus fotonya.",
                "Ajak teman berhenti menyebarkan foto."
            } : new[]
            {
                "Minta bantuan Bu Ratna.",
                "Apa yang terjadi dengan foto kalian?",
                "Di mana dan kapan foto itu dikirim?"
            };

            string Draft() => string.Join(" ", Array.ConvertAll(phrase, i => i < 0 ? "..." : choices[i]));
            void Refresh(string error = null)
            {
                int next = Array.IndexOf(phrase, -1);
                string progress = Array.FindAll(phrase, id => id >= 0).Length + " / 3 bagian terisi";
                string hint = next >= 0 ? $"Baris {next + 1}. {tips[next]}" : "Baca lagi pesanmu. Pilih bagian lain kalau mau mengganti.";
                view.Info(Draft(), progress, error ?? hint, error != null);
            }
            void Choose(int i)
            {
                int row = i / 3;
                if (phrase[row] >= 0) buttons[phrase[row]].targetGraphic.color = Level04PhoneView.Paper;
                phrase[row] = i;
                buttons[i].targetGraphic.color = Level04PhoneView.Mint;
                Refresh();
            }
            void Submit()
            {
                for (int row = 0; row < phrase.Length; row++)
                {
                    if (phrase[row] == answer[row]) continue;
                    Refresh("Baris " + (row + 1) + ". " + tips[row]);
                    return;
                }
                StoryMusic.FollowQuiz(null);
                if (!repair) { Finish(); return; }
                view.Page("HP MEMET   /   GRUP KELAS", "Pesan terkirim", "Kamu sudah meminta teman sekelas menghentikan penyebaran foto.",
                    "Tiga kiriman ditarik dari grup.", "Kembali ke BK", Finish);
                view.Info("Bima dan Radit sudah keluar dari grup. Mereka perlu dengar langsung dariku.", "Terkirim ke grup kelas", "Beri mereka waktu. Mereka boleh belum siap memaafkan.");
                view.Receipt(Draft());
            }

            view.Page(repair ? "HP MEMET   /   GRUP KELAS" : "AJI   /   BU RATNA", repair ? "Tulis pesan ke grup" : "Sampaikan laporan",
                repair ? "Pilih satu per baris. Minta maaf, minta hapus, lalu cegah foto tersebar." :
                    "Pilih satu per baris. Minta bantuan, ceritakan kejadian, lalu sebutkan tempat dan waktunya.",
                repair ? "3 kiriman ditarik. Sekarang tulis pesanmu." : "Ceritakan ke Bu Ratna tanpa meneruskan foto.",
                repair ? "Kirim ke grup" : "Ucapkan", Submit);
            for (int i = 0; i < choices.Length; i++)
            {
                int id = i;
                buttons[i] = view.Option(i, 3, choices[i], () => Choose(id));
            }
            StoryMusic.FollowQuiz(view.gameObject);
            Refresh();
        }

        private void Finish()
        {
            if (finished) return;
            finished = true;
            view.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(view.gameObject);
            complete();
        }
    }
}
