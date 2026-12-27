using System.Collections;
using BullyingGame.Campaign;
using BullyingGame.Core;
using BullyingGame.Interaction;
using BullyingGame.UI;
using TMPro;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using UnityEngine.UI;

namespace BullyingGame.Cinematics
{
    // One skip and pause control for every Timeline cutscene. Skipping jumps to the last frame so
    // the scene that owns the Timeline still ends it, saves, and moves on in its usual way.
    internal sealed class CutsceneControls : MonoBehaviour
    {
        private const float ShortestCutscene = 6f, HoldTime = .8f, EndMargin = .06f;
        // Scenes that draw their own skip button only need pausing from here.
        internal static PlayableDirector OwnControls { private get; set; }
        internal static PlayableDirector Active { get; private set; }

        private Canvas canvas;
        private CanvasGroup pill;
        private TMP_Text label;
        private Image cover;
        private float nextScan, held, shownAt;
        private bool armed, skipping;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            Active = OwnControls = null;
            AudioListener.pause = false;
            var root = new GameObject("Kontrol Cutscene");
            DontDestroyOnLoad(root);
            root.AddComponent<CutsceneControls>().Build();
        }

        private void Build()
        {
            var overlay = new GameObject("Lewati cutscene", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            overlay.transform.SetParent(transform, false);
            canvas = overlay.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 400;
            var scaler = overlay.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var black = StoryOverlay.Rect(overlay.transform, "Tutup layar", Vector2.zero, Vector2.zero);
            black.anchorMin = Vector2.zero;
            black.anchorMax = Vector2.one;
            cover = black.gameObject.AddComponent<Image>();
            cover.color = Color.clear;
            cover.raycastTarget = false;
            var rect = StoryOverlay.Rect(overlay.transform, "Lewati", new Vector2(-187, -64), new Vector2(314, 60));
            rect.anchorMin = rect.anchorMax = Vector2.one;
            pill = rect.gameObject.AddComponent<CanvasGroup>();
            var tile = rect.gameObject.AddComponent<WordResultTile>();
            tile.Style = WordResultTile.TileStyle.Dialogue;
            tile.raycastTarget = false;
            label = StoryOverlay.Text(rect, "Petunjuk", "", Vector2.zero, rect.sizeDelta, 27);
            var font = Level03PresentationAssets.Load()?.ObjectiveFont;
            if (font) label.font = font;
            label.alignment = TextAlignmentOptions.Center;
            label.color = new Color32(255, 211, 74, 255);
            canvas.enabled = false;
        }

        private void Update()
        {
            if (skipping) return;
            var state = GameStateManager.Instance ? GameStateManager.Instance.CurrentState : GameState.Boot;
            if (state == GameState.Paused)
            {
                canvas.enabled = false;
                return;
            }
            if (state != GameState.Cinematic || ChapterClosingTransition.IsOpening ||
                (LoadingScreenController.Instance && LoadingScreenController.Instance.IsLoading))
            {
                Active = null;
                canvas.enabled = false;
                return;
            }

            if (!Eligible(Active) && Time.unscaledTime >= nextScan)
            {
                nextScan = Time.unscaledTime + .25f;
                Find();
            }
            bool visible = Eligible(Active) && Active != OwnControls;
            if (canvas.enabled != visible)
            {
                canvas.enabled = visible;
                shownAt = Time.unscaledTime;
                held = 0;
                armed = false;
            }
            if (!visible) return;

            // The key that started this scene must be released before it can skip.
            if (!StoryInput.Talk.IsPressed()) { armed = true; held = 0; }
            else if (armed) held += Time.unscaledDeltaTime;
            label.text = held > .08f ? $"Lewati   {Mathf.Min(100, Mathf.RoundToInt(held / HoldTime * 100))}%"
                : $"Tahan [{StoryInput.TalkKey}]   Lewati";
            pill.alpha = held > 0 ? 1 : Mathf.Lerp(1, .45f, Time.unscaledTime - shownAt - 4);
            if (held >= HoldTime) StartCoroutine(Skip(Active));
        }

        private static bool Eligible(PlayableDirector director) => director && director.isActiveAndEnabled &&
            director.state == PlayState.Playing && director.playableAsset is TimelineAsset &&
            director.extrapolationMode != DirectorWrapMode.Loop && director.duration > ShortestCutscene &&
            !double.IsInfinity(director.duration) && director.time < director.duration - 1;

        private static void Find()
        {
            Active = null;
            foreach (var director in FindObjectsByType<PlayableDirector>())
                if (Eligible(director) && (!Active || director.duration > Active.duration)) Active = director;
            // Scenes that contain nothing but a cutscene have no pause menu of their own.
            if (!Active || FindAnyObjectByType<PauseMenuUI>()) return;
            var menu = Level03PresentationAssets.Load()?.PauseMenu;
            if (menu) Instantiate(menu);
        }

        private IEnumerator Skip(PlayableDirector director)
        {
            skipping = true;
            pill.alpha = 0;
            yield return Cover(0, 1, .22f);
            if (director && director.playableGraph.IsValid())
            {
                director.time = System.Math.Max(director.time, director.duration - EndMargin);
                director.Evaluate();
            }
            for (float t = 0; t < .35f; t += Time.unscaledDeltaTime) yield return null;
            yield return Cover(1, 0, .35f);
            // One hold skips one cutscene, even when the next one starts right away.
            canvas.enabled = false;
            held = 0;
            armed = false;
            Active = null;
            skipping = false;
        }

        private IEnumerator Cover(float from, float to, float seconds)
        {
            for (float t = 0; t < seconds; t += Time.unscaledDeltaTime)
            {
                cover.color = new Color(0, 0, 0, Mathf.Lerp(from, to, t / seconds));
                yield return null;
            }
            cover.color = new Color(0, 0, 0, to);
        }

        // Many scenes treat a paused Timeline as finished, so freeze its speed and keep it playing.
        internal static void Freeze(bool frozen)
        {
            AudioListener.pause = frozen;
            if (Active && Active.playableGraph.IsValid() && Active.playableGraph.GetRootPlayableCount() > 0)
                Active.playableGraph.GetRootPlayable(0).SetSpeed(frozen ? 0 : 1);
        }
    }
}
