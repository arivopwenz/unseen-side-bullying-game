using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BullyingGame.UI
{
    internal enum ChapterChoice { Continue, Replay, Menu }

    internal readonly struct ChapterEndingText
    {
        internal readonly int Chapter;
        internal readonly string Label, Quest, First, Second, Speaker, Quote, Lesson, Next;

        private ChapterEndingText(int chapter, string label, string quest, string first, string second,
            string speaker, string quote, string lesson, string next)
        {
            Chapter = chapter; Label = label; Quest = quest; First = first; Second = second;
            Speaker = speaker; Quote = quote; Lesson = lesson; Next = next;
        }

        internal static ChapterEndingText Get(int chapter, int part, bool dayTwo) => (chapter, part) switch
        {
            (1, _) => new(1, "Chapter 01", "Quest Bima",
                dayTwo ? "Bekal dan botol dikembalikan" : "Aji menemani Bima", "Melapor bersama Bima",
                "Bu Ratna", "“Kamu tidak harus menghadapi ini sendirian.”",
                "Kalau temanmu dirundung, dengarkan ceritanya.\nTemani dia bicara dengan guru atau orang dewasa tepercaya.",
                "Lanjut ke Chapter 02"),
            (2, _) => new(2, "Chapter 02", "Quest Radit",
                "Kacamata Radit dikembalikan", "Melapor ke Bu Ratna",
                "Bu Ratna", "“Bantu temanmu tanpa membalas.”",
                "Ajak temanmu ke tempat aman. Ceritakan apa yang kamu lihat\nkepada guru agar kalian bisa mendapat bantuan.",
                "Lanjut ke Chapter 03"),
            (3, 1) => new(3, "Chapter 03 • Bagian 1", "Quest Memet",
                "Melihat sisi lain Memet", "Membalas pesan Fatimah",
                "Fatimah", "“Kamu boleh cerita kapan pun kamu siap.”",
                "Kalau fotomu disebar, simpan buktinya dan jangan membalas ejekan.\nCeritakan kepada orang yang kamu percaya.",
                "Lanjut ke Bagian 2"),
            (3, _) => new(3, "Chapter 03 • Bagian 2", "Quest Raka",
                "Botol dan kacamata ditemukan", "Semua siap menemui Bu Ratna",
                "Raka", "“Kali ini aku nggak mau diam.”",
                "Diam bisa membuat perundungan terus berjalan.\nAjak teman yang kamu percaya, lalu melapor bersama.",
                "Lanjut ke Chapter 04"),
            _ => new(4, "Chapter 04", "Quest Panggilan BK",
                "Berani bercerita di Ruang BK", "Foto ditarik dari grup kelas",
                "Pak Damar", "“Pintu ruangan ini selalu terbuka buat kalian.”",
                "Minta maaf berarti mengakui kesalahan dan memperbaikinya.\nTeman yang terluka boleh butuh waktu untuk memaafkan.",
                "Lanjut ke Epilog")
        };
    }

    internal sealed class ChapterOneSummary : MonoBehaviour
    {
        static readonly Color32 Navy = new Color32(16, 39, 79, 255);
        static readonly Color32 Gold = new Color32(255, 213, 79, 255);
        static readonly Vector2 CardRest = new Vector2(318, 192);
        const float CardScale = .84f;
        const float ButtonRow = -437f;
        CanvasGroup cover, backdrop;
        readonly System.Collections.Generic.List<(CanvasGroup group, Vector2 rest, Vector2 from, float start, bool pop)> entrances = new();
        readonly System.Collections.Generic.List<Selectable> choices = new();
        ChapterSnapshot snapshot;
        TMP_Text status;
        bool confirmed;
        internal ChapterChoice Choice { get; private set; }

        internal void Build(int chapter, int part, bool dayTwo)
        {
            var fonts = Level03PresentationAssets.Load();
            var info = ChapterEndingText.Get(chapter, part, dayTwo);
            var page = StoryOverlay.Rect(transform, "Ringkasan " + info.Label, Vector2.zero, Vector2.zero);
            page.anchorMin = Vector2.zero;
            page.anchorMax = Vector2.one;
            cover = page.gameObject.AddComponent<CanvasGroup>();
            cover.interactable = false;
            backdrop = WordPuzzleBackdrop.Create(page).gameObject.AddComponent<CanvasGroup>();
            backdrop.alpha = 0;
            var frame = StoryOverlay.Rect(page, "Tata letak", Vector2.zero, new Vector2(1920, 1080));

            snapshot = new ChapterSnapshot((RectTransform)transform, frame, part == 2 ? 6 : info.Chapter,
                card => Campaign.ChapterClosingTransition.BuildIllustration(card, info.Chapter));

            TMP_Text Label(Transform parent, string name, string value, float x, float y,
                float width, float height, float size, Color color, bool display = false, bool left = false)
            {
                var text = StoryOverlay.Text(parent, name, value, new Vector2(x, y), new Vector2(width, height), size);
                var font = display ? fonts?.SpeakerFont : fonts?.ObjectiveFont;
                if (font) text.font = font;
                text.alignment = left ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Center;
                text.color = color;
                return text;
            }

            if (fonts?.ChapterLogo)
            {
                var logo = Group(frame, "Unseen Side", new Vector2(-690, 385), new Vector2(216, 147), 0, new Vector2(0, 40));
                var image = logo.gameObject.AddComponent<Image>();
                image.sprite = fonts.ChapterLogo;
                image.preserveAspect = true;
            }
            float chipWidth = info.Label.Length > 12 ? 420 : 250;
            var chip = Group(frame, "Nomor", new Vector2(-798 + chipWidth / 2, 212), new Vector2(chipWidth, 68), .06f, new Vector2(-60, 0));
            chip.gameObject.AddComponent<Image>().color = Navy;
            Label(chip, "Nomor chapter", info.Label, 0, 0, chipWidth - 16, 64, 35, Color.white, true);

            var title = Group(frame, "Judul", new Vector2(-493, 100), new Vector2(610, 162), .12f, Vector2.zero, true);
            Label(title, "Bayangan judul", "Selesai!", 0, -6, 610, 162, 132, new Color32(6, 20, 48, 255), true, true);
            Label(title, "Judul", "Selesai!", 0, 6, 610, 162, 132, Gold, true, true);

            var quest = Group(frame, "Quest", new Vector2(-493, -12), new Vector2(610, 54), .3f, new Vector2(-60, 0));
            StoryOverlay.Rect(quest, "Garis", new Vector2(-259, 0), new Vector2(92, 10)).gameObject.AddComponent<Image>().color = Gold;
            Label(quest, "Quest selesai", info.Quest, 60, 0, 480, 54, 37, Gold, true, true);

            void Check(string text, float y, float start)
            {
                var row = Group(frame, "Tugas", new Vector2(-493, y), new Vector2(610, 60), start, new Vector2(-60, 0));
                var mark = StoryOverlay.Rect(row, "Centang", new Vector2(-283, 0), new Vector2(88, 88));
                mark.localScale = Vector3.one * .54f;
                var badge = mark.gameObject.AddComponent<WordResultTile>();
                badge.Style = WordResultTile.TileStyle.Badge;
                badge.raycastTarget = false;
                Label(row, "Tugas", text, 42, 0, 570, 56, 34, Color.white, left: true);
            }
            Check(info.First, -88, .4f);
            Check(info.Second, -154, .5f);

            var paper = Group(frame, "Pesan " + info.Speaker, new Vector2(318, -218), new Vector2(1060, 236), .34f, new Vector2(0, -90));
            var tile = paper.gameObject.AddComponent<WordResultTile>();
            tile.Style = WordResultTile.TileStyle.Paper;
            tile.raycastTarget = false;
            var portraitSprite = fonts?.Portrait(info.Speaker);
            if (portraitSprite)
            {
                var portrait = StoryOverlay.Rect(paper, info.Speaker, new Vector2(0, 134), new Vector2(370, 148)).gameObject.AddComponent<Image>();
                portrait.sprite = portraitSprite;
                portrait.preserveAspect = true;
                portrait.raycastTarget = false;
            }
            else Label(paper, "Nama", info.Speaker, 0, 84, 800, 48, 32, Navy, true);
            var quote = Label(paper, "Kutipan", info.Quote, 0, 30, 980, 62, 41, Navy, true);
            quote.enableAutoSizing = true;
            quote.fontSizeMin = 32;
            quote.fontSizeMax = 41;
            Label(paper, "Pelajaran", info.Lesson, 0, -48, 1000, 94, 30, new Color32(43, 72, 110, 255));

            BuildChoices(frame, ButtonRow, info.Next, true);
            Reveal(0);
        }

        // Every part of the page keeps its rest position and enters on its own beat.
        private RectTransform Group(Transform parent, string name, Vector2 rest, Vector2 size, float start, Vector2 from, bool pop = false)
        {
            var rect = StoryOverlay.Rect(parent, name, rest, size);
            entrances.Add((rect.gameObject.AddComponent<CanvasGroup>(), rest, from, start, pop));
            return rect;
        }

        internal void BuildClosingChoices(bool last)
        {
            var panel = StoryOverlay.Rect(transform, "Pilihan selesai", Vector2.zero, new Vector2(1920,1080));
            cover = panel.gameObject.AddComponent<CanvasGroup>();
            cover.alpha = 0;
            cover.interactable = false;
            BuildChoices(panel, last ? -405 : -210, last ? null : "Lanjut", false);
            foreach (var entrance in entrances) entrance.group.alpha = 1;
        }

        // One roomy row: the next step is the widest button, the way back sits last.
        private void BuildChoices(RectTransform panel, float y, string continueLabel, bool replay)
        {
            const float gap = 48f;
            var font = Level03PresentationAssets.Load()?.SpeakerFont;
            var row = new System.Collections.Generic.List<(string caption, ChapterChoice choice, float width)>();
            if (continueLabel != null) row.Add((continueLabel, ChapterChoice.Continue, 560));
            if (replay) row.Add(("Ulangi", ChapterChoice.Replay, 340));
            row.Add(("Kembali ke Menu", ChapterChoice.Menu, row.Count == 0 ? 560 : 440));
            float x = gap / 2;
            foreach (var item in row) x -= (item.width + gap) / 2;

            foreach (var (caption, choice, width) in row)
            {
                var rect = Group(panel, caption, new Vector2(x + width / 2, y), new Vector2(width, 90),
                    .62f + choices.Count * .09f, new Vector2(0, -110));
                x += width + gap;
                var face = rect.gameObject.AddComponent<WordResultTile>();
                face.Style = choices.Count == 0 ? WordResultTile.TileStyle.Continue : WordResultTile.TileStyle.Paper;
                var button = rect.gameObject.AddComponent<Button>();
                button.targetGraphic = face;
                rect.gameObject.AddComponent<UICornerSelectIndicator>();
                var label = StoryOverlay.Text(rect, "Label", caption, new Vector2(0, 5), new Vector2(width - 40, 62), 37);
                if (font) label.font = font;
                label.color = Navy;
                label.alignment = TextAlignmentOptions.Center;
                label.raycastTarget = false;
                button.onClick.AddListener(() =>
                {
                    if (confirmed || !cover.interactable) return;
                    Choice = choice;
                    confirmed = true;
                });
                choices.Add(button);
            }
            for (int i = 0; i < choices.Count; i++)
            {
                var before = i > 0 ? choices[i - 1] : null;
                var after = i + 1 < choices.Count ? choices[i + 1] : null;
                choices[i].navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnLeft = before, selectOnUp = before, selectOnRight = after, selectOnDown = after
                };
            }
            status = StoryOverlay.Text(panel, "Status", "", new Vector2(0, y - 74), new Vector2(1100, 34), 24);
            status.alignment = TextAlignmentOptions.Center;
        }

        internal IEnumerator Present()
        {
            yield return snapshot.Play(() => backdrop.alpha = 1, CardRest, CardScale, 6);
            WordPuzzleIntro.PlayCue("Solved", .75f);
            yield return snapshot.Step(1.15f, Reveal);
        }

        private void Reveal(float t)
        {
            foreach (var (group, rest, from, start, pop) in entrances)
            {
                float a = Mathf.InverseLerp(start, start + .2f, t);
                float ease = 1 - Mathf.Pow(1 - a, 3);
                group.alpha = a;
                var rect = (RectTransform)group.transform;
                rect.anchoredPosition = rest + from * (1 - ease);
                if (pop) rect.localScale = Vector3.one * (Mathf.Lerp(1.7f, 1, ease) - .07f * Mathf.Sin(a * Mathf.PI));
            }
        }

        internal void SetOpacity(float alpha) => cover.alpha = alpha;
        internal void ShowRetry() => status.text = "Belum bisa menyimpan atau berpindah. Coba lagi.";

        internal IEnumerator WaitForSelection()
        {
            if (EventSystem.current == null)
            {
                var events = new GameObject("Summary EventSystem", typeof(EventSystem),
                    typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
                events.transform.SetParent(transform, false);
            }
            confirmed = false;
            cover.interactable = true;
            EventSystem.current?.SetSelectedGameObject(choices[0].gameObject);
            yield return new WaitUntil(() => confirmed);
            cover.interactable = false;
        }

        void OnDestroy() => snapshot?.Release();
    }
}
