using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace BullyingGame.UI.Transitions
{
    internal sealed class SpiralPuzzleWipe : IDisposable
    {
        private readonly WordPuzzleSpiral spiral;

        internal SpiralPuzzleWipe(Transform parent, int sortingOrder = 9000)
        {
            var root = new GameObject("Transisi Spiral Puzzle", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(parent, false);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = sortingOrder;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var fill = StoryOverlay.Rect(root.transform, "Keping puzzle", Vector2.zero, Vector2.zero);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = Vector2.one;
            spiral = fill.gameObject.AddComponent<WordPuzzleSpiral>();
        }

        internal IEnumerator Close() => Animate(0f, WordPuzzleSpiral.LockTime);

        internal IEnumerator Reveal() => Animate(WordPuzzleSpiral.OpenTime, WordPuzzleSpiral.EndTime);

        internal void CoverImmediately() => spiral.Sample(WordPuzzleSpiral.LockTime);

        internal void SetVisible(bool visible) => spiral.gameObject.SetActive(visible);

        internal static bool IsGameplayScene(string sceneName) => sceneName switch
        {
            "Tutorial" or "Perkenalan" or "Level01" or "Level02" or "Level02_bagian1" or "Level02_bagian2" or
            "Level02_Cutscene Pembukaan" or "Level02_Cutscene Perpustakaan" or
            Core.ChapterSceneFlow.LevelThreeOpening or Core.ChapterSceneFlow.MemetHouse or
            "Level03" or "Level03 Trial1" or "level03_Hp" or "level03_Hp_Aji" or "level03_Bagian02" or
            "Level04" or "Level04_PanggilanBK" or "Level04_RuangBK" or Campaign.EpilogueScene.SceneName => true,
            _ => false
        };

        private IEnumerator Animate(float start, float end)
        {
            for (float sample = start; sample < end; sample += Time.unscaledDeltaTime)
            {
                if (!spiral) yield break;
                spiral.Sample(sample);
                yield return null;
            }
            if (spiral) spiral.Sample(end);
        }

        public void Dispose()
        {
            if (!spiral) return;
            var root = spiral.transform.parent.gameObject;
            root.SetActive(false);
            UnityEngine.Object.Destroy(root);
        }
    }
}
