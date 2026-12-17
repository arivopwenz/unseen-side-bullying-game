using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BullyingGame.UI
{
    internal sealed class WordPuzzleIntro
    {
        readonly GameObject root;
        readonly RectTransform backdrop, deck, message, progress;
        readonly WordPuzzleSpiral spiral;
        readonly CanvasGroup content;
        readonly CanvasGroup canvasGroup;
        readonly bool fadeBackdrop;
        static readonly Color32 Navy = new Color32(16, 39, 79, 255);
        static readonly Color32 Gold = new Color32(255, 211, 74, 255);

        internal static GameObject CreateCanvas(Transform parent, string name)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(parent, false);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 310;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            return root;
        }

        internal static void PlayCue(string cue, float volume)
        {
            var clip = Resources.Load<AudioClip>("SFX/WordPuzzle/" + cue);
            if (clip != null) BullyingGame.Audio.AudioManager.Instance?.PlaySFX(clip, volume);
        }

        internal WordPuzzleIntro(Transform parent, Sprite sprite, TMP_FontAsset heading, TMP_FontAsset body, string goal,
            bool actionCard = false, bool chooseResponse = false)
        {
            fadeBackdrop = actionCard || chooseResponse;
            root = CreateCanvas(parent, chooseResponse ? "Pembuka Pilih Respons" :
                actionCard ? "Pembuka Quest Aksi" : "Pembuka Rangkai Kata");
            canvasGroup = root.AddComponent<CanvasGroup>();
            backdrop = WordPuzzleBackdrop.Create(root.transform);
            content = StoryOverlay.Rect(backdrop, "Misi", Vector2.zero, Vector2.zero).gameObject.AddComponent<CanvasGroup>();
            deck = StoryOverlay.Rect(content.transform, "Kartu", Vector2.zero, Vector2.zero);
            void Card(float x, float y, float tilt, Color tint)
            {
                var card = StoryOverlay.Rect(deck, "Kartu", new Vector2(x, y), new Vector2(448, 600));
                card.localRotation = Quaternion.Euler(0, 0, tilt);
                if (chooseResponse)
                {
                    ResponseArt.DrawCard(card, tint);
                    if (tint == Color.white)
                    {
                        var logo = Level03PresentationAssets.Load()?.ChapterLogo;
                        if (logo)
                        {
                            var brand = StoryOverlay.Rect(card, "Unseen Side", new Vector2(117, 207),
                                new Vector2(105, 76)).gameObject.AddComponent<Image>();
                            brand.sprite = logo;
                            brand.preserveAspect = true;
                            brand.raycastTarget = false;
                        }
                        var caption = StoryOverlay.Text(card, "Jenis misi", "PILIH\n<color=#FFD34A>RESPONS</color>",
                            new Vector2(0, -113), new Vector2(375, 193), 69);
                        if (heading) caption.font = heading;
                        caption.alignment = TextAlignmentOptions.Center;
                        caption.lineSpacing = -12;
                    }
                    return;
                }
                var image = card.gameObject.AddComponent<Image>();
                image.sprite = sprite;
                image.preserveAspect = true;
                image.color = tint;
                image.raycastTarget = false;
            }
            Card(52, -24, -7, new Color32(102, 177, 232, 255));
            Card(27, -12, 0, new Color32(189, 225, 255, 255));
            Card(0, 0, 7, Color.white);

            message = StoryOverlay.Rect(content.transform, "Tujuan", Vector2.zero, Vector2.zero);
            void Label(string title, string text, float y, float size, TMP_FontAsset font, Color tint)
            {
                var label = StoryOverlay.Text(message, title, text, new Vector2(0, y), new Vector2(850, 235), size);
                if (font != null) label.font = font;
                label.color = tint;
                label.alignment = TextAlignmentOptions.Center;
                label.enableAutoSizing = true;
                label.fontSizeMax = size;
                label.fontSizeMin = size * .72f;
            }
            string verb = chooseResponse ? "PILIH" : actionCard ? "QUEST" : "RANGKAI";
            string noun = chooseResponse ? "RESPONS!" : actionCard ? "AKSI!" : "KATA!";
            float size = chooseResponse ? 92 : 106;
            Label("Bayangan", $"{verb} {noun}", 126, size, heading, Navy);
            Label("Judul", $"{verb} <color=#FFD34A>{noun}</color>", 137, size, heading, Color.white);
            Label("Instruksi", goal, chooseResponse ? -12 : -54, actionCard ? 45 : 50, body, Color.white);
            if (chooseResponse)
                Label("Kontrol", "Tekan tombol panah atau arahkan analog kanan.", -130, 35, body, Gold);
            var track = StoryOverlay.Rect(message, "Durasi", new Vector2(0, -214), new Vector2(240, 9));
            track.gameObject.AddComponent<Image>().color = Navy;
            progress = StoryOverlay.Rect(track, "Isi", Vector2.zero, Vector2.zero);
            progress.anchorMin = Vector2.zero;
            progress.gameObject.AddComponent<Image>().color = Gold;

            backdrop.gameObject.SetActive(false);
            var mask = StoryOverlay.Rect(root.transform, "Spiral Puzzle", Vector2.zero, Vector2.zero);
            mask.anchorMin = Vector2.zero;
            mask.anchorMax = Vector2.one;
            spiral = mask.gameObject.AddComponent<WordPuzzleSpiral>();
        }

        internal IEnumerator Play()
        {
            PlayCue("Domain", 1f);
            double start = Time.realtimeSinceStartupAsDouble;
            bool cardPlayed = false;
            bool boardPlayed = false;
            const float exitStart = 4.13f;
            const float exitDuration = .35f;
            while (true)
            {
                float elapsed = (float)(Time.realtimeSinceStartupAsDouble - start);
                // Always render one sealed frame, even if a hitch spans the lock.
                if (!backdrop.gameObject.activeSelf && elapsed >= WordPuzzleSpiral.LockTime)
                {
                    backdrop.gameObject.SetActive(true);
                    spiral.Sample(WordPuzzleSpiral.LockTime);
                    yield return null;
                    continue;
                }
                if (elapsed < WordPuzzleSpiral.EndTime) spiral.Sample(elapsed);
                else if (spiral.gameObject.activeSelf) spiral.gameObject.SetActive(false);

                float time = elapsed - WordPuzzleSpiral.OpenTime;
                if (time < 0) { yield return null; continue; }
                if (!cardPlayed && time >= .17f)
                {
                    cardPlayed = true;
                    PlayCue("CardFan", .92f);
                }
                // The sweep lands on the board as the card finishes fading out.
                if (!fadeBackdrop && !boardPlayed && time >= exitStart)
                {
                    boardPlayed = true;
                    PlayCue("BoardReveal", .92f);
                }
                if (time >= exitStart + exitDuration) break;
                float enter = Mathf.SmoothStep(0, 1, time / .65f);
                float exit = Mathf.SmoothStep(0, 1, (time - exitStart) / exitDuration);
                if (fadeBackdrop) canvasGroup.alpha = 1 - exit;
                else content.alpha = 1 - exit;
                deck.anchoredPosition = new Vector2(-495 - 185 * (1 - enter) - 100 * exit, 9 * Mathf.Sin(time * 3));
                deck.localScale = Vector3.one * (.8f + .2f * enter + .13f * Mathf.Sin(enter * Mathf.PI) - .15f * exit);
                message.anchoredPosition = new Vector2(340 + 125 * (1 - enter) + 100 * exit, 0);
                progress.anchorMax = new Vector2(Mathf.InverseLerp(.58f, exitStart, time), 1);
                yield return null;
            }
        }

        internal void Dispose()
        {
            root.SetActive(false);
            Object.Destroy(root);
        }
    }
}
