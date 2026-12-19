using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BullyingGame.UI
{
    internal enum ChapterChoice { Continue, Replay, Menu }

    internal sealed class ChapterOneSummary : MonoBehaviour
    {
        static readonly Color32 Navy = new Color32(16, 39, 79, 255);
        static readonly Color32 Gold = new Color32(255, 213, 79, 255);
        CanvasGroup cover, results, note;
        Button next;
        TMP_Text status;
        bool confirmed;
        internal ChapterChoice Choice { get; private set; }

        internal void Build(bool dayTwo, Sprite ratna, bool radit)
        {
            var fonts = Level03PresentationAssets.Load();
            // Match the printed chapter label and yellow rule on the opening illustration.
            var chapter = radit ? "Chapter 02" : "Chapter 01";
            var quest = radit ? "Quest Radit" : "Quest Bima";
            var frame = StoryOverlay.Rect(transform, "Ringkasan " + chapter, Vector2.zero, new Vector2(1920, 1080));
            cover = frame.gameObject.AddComponent<CanvasGroup>();
            cover.interactable = false;
            if (radit)
                Campaign.ChapterClosingTransition.BuildFramedArtwork(frame, fonts?.ChapterTwoArtwork, fonts?.ChapterLogo, true);
            else
            {
                var art = frame.gameObject.AddComponent<RawImage>();
                art.texture = Resources.Load<Texture2D>("ChapterOneOpening");
                if (!art.texture) art.color = Navy;
            }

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

            var list = StoryOverlay.Rect(frame, quest, Vector2.zero, frame.sizeDelta);
            results = list.gameObject.AddComponent<CanvasGroup>();
            Label(list, "Nomor chapter", chapter, -673, 84, 244, 64, 35, Color.white, true);
            Label(list, "Bayangan judul", "Selesai!", -500, -58, 610, 162, 132, new Color32(6, 20, 48, 255), true, true);
            Label(list, "Judul", "Selesai!", -500, -46, 610, 162, 132, Gold, true, true);
            Label(list, "Quest selesai", quest, -475, -160, 425, 54, 37, Gold, true, true);

            void Check(string text, float y)
            {
                var mark = StoryOverlay.Rect(list, "Centang", new Vector2(-778, y), new Vector2(88, 88));
                mark.localScale = Vector3.one * .51f;
                var badge = mark.gameObject.AddComponent<WordResultTile>();
                badge.Style = WordResultTile.TileStyle.Badge;
                badge.raycastTarget = false;
                Label(list, "Tugas", text, -457, y, 560, 56, 32, Color.white, left: true);
            }
            Check(radit ? "Kacamata Radit dikembalikan" : dayTwo ? "Bekal dan botol dikembalikan" : "Aji menemani Bima", -211);
            Check(radit ? "Melapor ke Bu Ratna" : "Melapor bersama Bima", -261);

            var paper = StoryOverlay.Rect(frame, "Pelajaran dari Bu Ratna", new Vector2(318, -337), new Vector2(1060, 250));
            note = paper.gameObject.AddComponent<CanvasGroup>();
            var tile = paper.gameObject.AddComponent<WordResultTile>();
            tile.Style = WordResultTile.TileStyle.Paper;
            tile.raycastTarget = false;
            if (ratna)
            {
                var badge = StoryOverlay.Rect(paper, "Bu Ratna", new Vector2(0, 141), new Vector2(370, 148));
                var portrait = badge.gameObject.AddComponent<Image>();
                portrait.sprite = ratna;
                portrait.preserveAspect = true;
                portrait.raycastTarget = false;
            }
            else Label(paper, "Guru", "Bu Ratna", 0, 89, 800, 48, 32, Navy, true);
            var quote = Label(paper, "Pesan Bu Ratna", radit ? "“Bantu temanmu tanpa membalas.”" :
                "“Kamu tidak harus menghadapi ini sendirian.”",
                0, 34, 980, 66, 41, Navy, true);
            quote.enableAutoSizing = true;
            quote.fontSizeMin = 32;
            quote.fontSizeMax = 41;
            Label(paper, "Pelajaran", radit ?
                "Ajak temanmu ke tempat aman. Ceritakan apa yang kamu lihat\nkepada guru agar kalian bisa mendapat bantuan." :
                "Kalau temanmu dirundung, dengarkan ceritanya.\nTemani dia bicara dengan guru atau orang dewasa tepercaya.",
                0, -49, 986, 94, 30, new Color32(43, 72, 110, 255));

            BuildChoices(list, -540, -326, radit ? "Lanjut ke Chapter 03" : "Lanjut ke Chapter 02", true);
            Reveal(0);
        }

        internal void BuildClosingChoices(bool last)
        {
            var panel = StoryOverlay.Rect(transform, "Pilihan selesai", Vector2.zero, new Vector2(1920,1080));
            cover = panel.gameObject.AddComponent<CanvasGroup>();
            cover.alpha = 0;
            cover.interactable = false;
            BuildChoices(panel, 0, last ? -265 : -190, last ? null : "Lanjut", false);
        }

        private void BuildChoices(RectTransform panel, float x, float y, string continueLabel, bool replay)
        {
            var font = Level03PresentationAssets.Load()?.SpeakerFont;
            Button previous = null;
            void Add(string caption, ChapterChoice choice)
            {
                var rect = StoryOverlay.Rect(panel, caption, new Vector2(x, y), new Vector2(528, replay ? 72 : 86));
                var face = rect.gameObject.AddComponent<WordResultTile>();
                face.Style = previous ? WordResultTile.TileStyle.Paper : WordResultTile.TileStyle.Continue;
                var button = rect.gameObject.AddComponent<Button>();
                button.targetGraphic = face;
                rect.gameObject.AddComponent<UICornerSelectIndicator>();
                var label = StoryOverlay.Text(rect, "Label", caption, new Vector2(0,4), new Vector2(498,60), replay ? 33 : 36);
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
                button.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = previous };
                if (previous)
                {
                    var nav = previous.navigation;
                    nav.selectOnDown = button;
                    previous.navigation = nav;
                }
                else next = button;
                previous = button;
                y -= replay ? 78 : 100;
            }
            if (continueLabel != null) Add(continueLabel, ChapterChoice.Continue);
            if (replay) Add("Ulangi Level", ChapterChoice.Replay);
            Add("Kembali ke Menu", ChapterChoice.Menu);
            status = StoryOverlay.Text(panel, "Status", "", new Vector2(x, y + 19), new Vector2(570,34), 22);
            status.alignment = TextAlignmentOptions.Center;
        }

        internal void Reveal(float t)
        {
            cover.alpha = Mathf.Clamp01(t * 2);
            results.alpha = Mathf.InverseLerp(.15f, .72f, t);
            note.alpha = Mathf.InverseLerp(.45f, 1, t);
            note.transform.localScale = Vector3.one * Mathf.Lerp(.92f, 1, note.alpha);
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
            EventSystem.current?.SetSelectedGameObject(next.gameObject);
            yield return new WaitUntil(() => confirmed);
            cover.interactable = false;
        }
    }
}
