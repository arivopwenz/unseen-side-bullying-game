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
            var transition = Create(heading, null);
            transition.opening = true;
            IsOpening = true;
            transition.background.color = Color.black;
            transition.StartCoroutine(transition.Open());
        }

        internal static void Play() => Play("Chapter 01 selesai", () => ChapterSceneFlow.Load("Level02"));

        internal static void Play(string heading, Func<bool> loadNext, Action onFailed = null, string description = null)
        {
            var transition = Create(heading, description, closing: true);
            transition.StartCoroutine(transition.Close(loadNext, onFailed));
        }

        private static ChapterClosingTransition Create(string heading, string description, bool closing = false)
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

        private void SetBackground(float alpha) => background.color = new Color(0f, 0f, 0f, alpha);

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
