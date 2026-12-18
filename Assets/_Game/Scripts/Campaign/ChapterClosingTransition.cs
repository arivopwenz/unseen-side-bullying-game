using System;
using System.Collections;
using BullyingGame.Core;
using BullyingGame.UI;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BullyingGame.Campaign
{
    public sealed class ChapterClosingTransition : MonoBehaviour
    {
        private const float FadeDuration = .65f;
        private const float TitleDuration = 2.35f;
        private Image background;
        private TMP_Text title;
        private TMP_Text subtitle;
        private CanvasGroup titleArtwork;
        private CanvasGroup titleCover;
        private RectTransform titleGroup;
        private CanvasGroup titleText;
        private bool showCompletion;
        private bool opening;
        private float? pausedTimeScale;
        internal static bool IsOpening { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            IsOpening = false;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single) return;
            string heading = scene.name switch
            {
                "Level01" => "Chapter 01",
                "Level02" or "Level02_Cutscene Pembukaan" => "Chapter 02",
                "Level03" or "Level03 Trial1" => "Chapter 03",
                "level03_Bagian02" => "Chapter 3 • Bagian 2",
                "Level04" or "Level04_PanggilanBK" => "Chapter 04",
                "Level05" => "Chapter 05",
                _ => null
            };
            if (heading == null) return;
            var transition = Create(heading, null, illustrated: scene.name == ChapterSceneFlow.LevelOneSceneName || heading == "Chapter 02");
            transition.opening = true;
            IsOpening = true;
            transition.SetBackground(1f);
            transition.StartCoroutine(transition.Open());
        }

        internal static void Play() => Play("Chapter 01 selesai", LevelOne.LibraryStoryScenes.PlayFromBeginning);

        internal static void Play(string heading, Func<bool> loadNext, Action onFailed = null, string description = null)
        {
            var transition = Create(heading, description, closing: true);
            transition.StartCoroutine(transition.Close(loadNext, onFailed));
        }

        internal static void PlaySummary(Sprite ratna, Func<bool, bool> loadChapter, bool dayTwo = false, bool radit = false)
        {
            var transition = Create(radit ? "Chapter 02 Selesai" : "Chapter 01 Selesai", null, chapterSummary: true);
            var summary = transition.gameObject.AddComponent<ChapterOneSummary>();
            summary.Build(dayTwo, ratna, radit);
            transition.StartCoroutine(transition.ShowSummary(summary, loadChapter));
        }

        private IEnumerator ShowSummary(ChapterOneSummary summary, Func<bool, bool> loadChapter)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            yield return Fade(alpha => { SetBackground(alpha); summary.Reveal(alpha); }, 0, 1);
            while (true)
            {
                yield return summary.WaitForSelection();
                yield return Fade(summary.SetOpacity, 1, 0);
                if (loadChapter(summary.RestartSelected)) yield break;
                summary.ShowRetry();
                yield return Fade(summary.SetOpacity, 0, 1);
            }
        }

        private static ChapterClosingTransition Create(string heading, string description, bool closing = false,
            bool illustrated = false, bool chapterSummary = false)
        {
            var root = new GameObject("Chapter Transition", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            // The persistent loading canvas draws above the black cover during handoff.
            canvas.sortingOrder = 9998;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            var transition = root.AddComponent<ChapterClosingTransition>();
            var black = StoryOverlay.Rect(root.transform, "Black", Vector2.zero, Vector2.zero);
            black.anchorMin = Vector2.zero;
            black.anchorMax = Vector2.one;
            transition.background = black.gameObject.AddComponent<Image>();
            transition.background.color = new Color(0, 0, 0, 0);
            if (chapterSummary)
            {
                root.name = "Canvas " + heading;
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
                return transition;
            }
            if (illustrated && transition.TryBuildTitle(scaler, heading)) return transition;

            const string completion = " selesai";
            transition.showCompletion = closing && heading.EndsWith(completion, StringComparison.Ordinal);
            if (transition.showCompletion)
            {
                heading = heading[..^completion.Length].Replace(" • ", " ");
                description = "selesai";
            }

            bool hasSubtitle = !string.IsNullOrEmpty(description);
            float titleY = !hasSubtitle ? 0f : transition.showCompletion ? 48f : 85f;
            transition.title = StoryOverlay.Text(root.transform, "Chapter Title", heading,
                new Vector2(0f, titleY), new Vector2(1550, 155), 74);
            transition.title.alignment = TextAlignmentOptions.Center;
            transition.title.alpha = 0f;
            if (hasSubtitle)
            {
                float subtitleY = transition.showCompletion ? -45f : -92f;
                float subtitleSize = transition.showCompletion ? 44f : 37f;
                transition.subtitle = StoryOverlay.Text(root.transform, "Chapter Summary", description,
                    new Vector2(0f, subtitleY), new Vector2(1260, 210), subtitleSize);
                transition.subtitle.alignment = TextAlignmentOptions.Center;
                transition.subtitle.alpha = 0f;
            }
            if (transition.showCompletion)
            {
                var questFont = Level03PresentationAssets.Load()?.ObjectiveFont;
                if (questFont != null)
                {
                    transition.title.font = questFont;
                    transition.subtitle.font = questFont;
                }
            }
            return transition;
        }

        internal static void BuildRaditArt(RectTransform frame, Texture2D art, Sprite logo, bool summary = false)
        {
            WordPuzzleBackdrop.Create(frame);
            if (logo != null)
            {
                var mark = StoryOverlay.Rect(frame, "Unseen Side", new Vector2(-690, 347), new Vector2(216, 147));
                var image = mark.gameObject.AddComponent<Image>();
                image.sprite = logo;
                image.preserveAspect = true;
            }
            void Panel(Transform parent, string name, float x, float y, float w, float h, Color32 color)
            {
                var panel = StoryOverlay.Rect(parent, name, new Vector2(x, y), new Vector2(w, h));
                panel.gameObject.AddComponent<Image>().color = color;
            }
            var gold = new Color32(255, 211, 74, 255);
            var navy = new Color32(13, 33, 69, 255);
            Panel(frame, "Nomor", -673, 84, 250, 68, navy);
            Panel(frame, "Garis", -752, -163, 92, 10, gold);
            if (!art) return;
            var card = StoryOverlay.Rect(frame, "Kacamata Radit", new Vector2(324, summary ? 82 : 0), Vector2.zero);
            card.localRotation = Quaternion.Euler(0, 0, 6);
            Panel(card, "Bayangan", 9, -22, 1034, 538, new Color32(5, 20, 49, 155));
            Panel(card, "Bingkai", 0, 0, 1034, 538, navy);
            Panel(card, "Tepi", 0, 0, 1020, 524, gold);
            var photo = StoryOverlay.Rect(card, "Ilustrasi", Vector2.zero, new Vector2(992, 496));
            photo.gameObject.AddComponent<RawImage>().texture = art;
        }

        private bool TryBuildTitle(CanvasScaler scaler, string heading)
        {
            bool radit = heading == "Chapter 02";
            string character = radit ? "Radit" : "Bima";
            var assets = Level03PresentationAssets.Load();
            var artwork = radit ? assets?.ChapterTwoArtwork : Resources.Load<Texture2D>("ChapterOneOpening");
            if (artwork == null) return false;

            // Keep the artwork and its type on the same 16:9 layout within any viewport.
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            titleCover = gameObject.AddComponent<CanvasGroup>();
            var frame = StoryOverlay.Rect(transform, "Pembuka " + character, Vector2.zero, new Vector2(1920, 1080));
            titleArtwork = frame.gameObject.AddComponent<CanvasGroup>();
            titleArtwork.alpha = 0f;
            titleArtwork.blocksRaycasts = false;
            if (radit) BuildRaditArt(frame, artwork, assets.ChapterLogo);
            else
            {
                var image = frame.gameObject.AddComponent<RawImage>();
                image.texture = artwork;
                image.raycastTarget = false;
            }

            titleGroup = StoryOverlay.Rect(frame, "Judul pembuka", Vector2.zero, Vector2.zero);
            titleText = titleGroup.gameObject.AddComponent<CanvasGroup>();
            titleText.alpha = 0f;
            var font = Level03PresentationAssets.Load()?.SpeakerFont;

            void Label(string name, string value, float x, float y, float width, float height, float size, Color color,
                TextAlignmentOptions align)
            {
                var label = StoryOverlay.Text(titleGroup, name, value,
                    new Vector2(x - 960f, 540f - y), new Vector2(width, height), size);
                if (font != null) label.font = font;
                label.alignment = align;
                label.color = color;
            }

            Label("Nomor chapter", heading, 287, 456, 238, 57, 35, new Color32(246, 249, 255, 255),
                TextAlignmentOptions.Center);
            Label("Bayangan judul", character, 449, 596, 590, 218, 165, new Color32(12, 28, 59, 255),
                TextAlignmentOptions.MidlineLeft);
            Label("Judul chapter", character, 449, 582, 590, 218, 165, new Color32(255, 214, 83, 255),
                TextAlignmentOptions.MidlineLeft);
            return true;
        }

        private IEnumerator Open()
        {
            yield return null;
            pausedTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            while (LoadingScreenController.Instance != null && LoadingScreenController.Instance.IsLoading)
                yield return null;
            yield return ShowTitle();
            yield return Fade(SetBackground, 1f, 0f);
            Destroy(gameObject);
        }

        private IEnumerator Close(Func<bool> loadNext, Action onFailed)
        {
            yield return Fade(SetBackground, 0f, 1f);
            yield return ShowTitle();
            if (loadNext())
            {
                // This cover is scene-owned and remains black until the next scene activates.
                yield break;
            }
            yield return Fade(SetBackground, 1f, 0f);
            Destroy(gameObject);
            onFailed?.Invoke();
        }

        private IEnumerator ShowTitle()
        {
            if (titleArtwork != null)
            {
                yield return Fade(alpha =>
                {
                    titleArtwork.alpha = alpha;
                    titleText.alpha = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.16f, .92f, alpha));
                    titleGroup.anchoredPosition = new Vector2(0, -24f * (1f - titleText.alpha));
                }, 0f, 1f);
                yield return new WaitForSecondsRealtime(TitleDuration);
                yield break;
            }

            if (showCompletion)
            {
                yield return Fade(alpha => title.alpha = alpha, 0f, 1f);
                yield return new WaitForSecondsRealtime(.25f);
                yield return Fade(alpha => subtitle.alpha = alpha, 0f, 1f);
            }
            else yield return Fade(SetTitle, 0f, 1f);

            float hold = subtitle != null && !showCompletion ? TitleDuration + 1.7f : TitleDuration;
            yield return new WaitForSecondsRealtime(hold);
            yield return Fade(SetTitle, 1f, 0f);
        }

        private void SetTitle(float alpha)
        {
            title.alpha = alpha;
            if (subtitle != null) subtitle.alpha = alpha;
        }

        private void SetBackground(float alpha)
        {
            if (titleArtwork == null)
            {
                background.color = new Color(0f, 0f, 0f, alpha);
                return;
            }

            background.color = new Color32(16, 36, 66, 255);
            titleCover.alpha = alpha;
        }

        private static IEnumerator Fade(Action<float> change, float from, float to)
        {
            for (float time = 0f; time < FadeDuration; time += Time.unscaledDeltaTime)
            {
                change(Mathf.SmoothStep(from, to, time / FadeDuration));
                yield return null;
            }
            change(to);
        }

        private void OnDestroy()
        {
            if (!opening) return;
            IsOpening = false;
            if (pausedTimeScale.HasValue) Time.timeScale = pausedTimeScale.Value;
        }
    }
}
