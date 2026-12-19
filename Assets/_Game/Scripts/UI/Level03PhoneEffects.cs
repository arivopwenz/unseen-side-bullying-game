using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace BullyingGame.UI
{
    internal sealed class Level03PhoneEffects : MonoBehaviour
    {
        private RawImage edge;
        private Texture2D texture;
        private Color tint;
        private float target;
        private float shown;
        private float pulseTime;

        internal static GameObject CreateQuestBackdrop(Transform canvas)
        {
            // Keep the left side transparent for the live device and its draft.
            var window = StoryOverlay.Rect(canvas, "Area quest HP", Vector2.zero, Vector2.zero);
            window.SetAsFirstSibling();
            window.anchorMin = new Vector2(.5f, 0f);
            window.anchorMax = Vector2.one;
            window.offsetMin = new Vector2(-235f, 0f);
            window.offsetMax = Vector2.zero;
            window.gameObject.AddComponent<RectMask2D>();
            WordPuzzleBackdrop.Create(window).GetComponent<WordPuzzleBackdrop>().raycastTarget = false;
            window.gameObject.SetActive(false);
            return window.gameObject;
        }

        internal static Level03PhoneEffects Attach(Transform owner)
        {
            var canvasObject = new GameObject("HP - vignette", typeof(RectTransform), typeof(Canvas));
            canvasObject.transform.SetParent(owner, false);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 88;
            var effect = canvasObject.AddComponent<Level03PhoneEffects>();
            var rect = StoryOverlay.Rect(canvasObject.transform, "Tepi layar", Vector2.zero, Vector2.zero);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            effect.edge = rect.gameObject.AddComponent<RawImage>();
            effect.texture = Level04PressureView.CreateEdgeTexture();
            effect.edge.texture = effect.texture;
            effect.edge.raycastTarget = false;
            effect.edge.color = Color.clear;
            return effect;
        }

        internal void SetPressure(Color color, float amount)
        {
            tint = color;
            target = amount;
        }

        internal void Pulse() => pulseTime = .75f;

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            shown = Mathf.MoveTowards(shown, target, dt * 1.55f);
            pulseTime = Mathf.Max(0f, pulseTime - dt);
            var color = tint;
            color.a = Mathf.Clamp01(shown + Mathf.Sin(pulseTime / .75f * Mathf.PI) * .34f);
            edge.color = color;
        }

        private void OnDestroy() => Destroy(texture);

        internal static IEnumerator Reveal(GameObject bubble)
        {
            if (bubble == null) yield break;
            // Unity can return a component wrapper that compares equal to null.
            var group = bubble.GetComponent<CanvasGroup>();
            if (group == null) group = bubble.AddComponent<CanvasGroup>();
            if (group == null)
            {
                bubble.SetActive(true);
                yield break;
            }
            var rect = bubble.GetComponent<RectTransform>();
            Vector3 scale = rect != null ? rect.localScale : Vector3.one;
            float alpha = group.alpha;
            group.alpha = 0f;
            bubble.SetActive(true);
            const float duration = .32f;
            for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
            {
                if (group == null) yield break;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);
                group.alpha = alpha * t;
                if (rect != null) rect.localScale = scale * Mathf.Lerp(.94f, 1f, t);
                yield return null;
            }
            if (group != null) group.alpha = alpha;
            if (rect != null) rect.localScale = scale;
        }
    }
}
