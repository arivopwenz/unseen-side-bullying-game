using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BullyingGame.UI
{
    // Lives on the dedicated result canvas. Closing the modal also stops the reveal.
    internal sealed class WordPuzzleResult : MonoBehaviour
    {
        static readonly Color32 Navy = new Color32(16, 39, 79, 255);
        Button next;
        Action onContinue;

        internal void Show(Sprite portrait, TMP_FontAsset heading, TMP_FontAsset body, string[] phrases, Action finished)
        {
            onContinue = finished;
            var stage = WordPuzzleBackdrop.Create(transform);
            TMP_Text TextAt(Transform parent, string name, string value, Vector2 pos, Vector2 size,
                TMP_FontAsset font, float points, Color color)
            {
                var text = StoryOverlay.Text(parent, name, value, pos, size, points);
                text.alignment = TextAlignmentOptions.Center;
                if (font != null) text.font = font;
                text.color = color;
                text.enableAutoSizing = true;
                text.fontSizeMin = 30;
                text.fontSizeMax = points;
                return text;
            }

            float center = portrait != null ? 198 : 0;
            if (portrait != null)
            {
                var badge = StoryOverlay.Rect(stage, "Aji", new Vector2(-486, 354), new Vector2(400, 164));
                var image = badge.gameObject.AddComponent<Image>();
                image.sprite = portrait;
                image.preserveAspect = true;
                image.raycastTarget = false;
            }

            var size = new Vector2(950, 160);
            TextAt(stage, "Bayangan", "RANGKAIAN TEPAT!", new Vector2(center, 339), size, heading, 100, Navy);
            TextAt(stage, "Hasil", "RANGKAIAN <color=#FFD34A>TEPAT!</color>", new Vector2(center, 350),
                size, heading, 100, Color.white);

            var rows = new RectTransform[phrases.Length];
            float spacing = 546f / phrases.Length;
            for (int i = 0; i < rows.Length; i++)
            {
                var row = StoryOverlay.Rect(stage, "Kalimat " + (i + 1), new Vector2(0, 245 - (i + .5f) * spacing),
                    new Vector2(1390, spacing - 28));
                row.gameObject.AddComponent<WordResultTile>().raycastTarget = false;
                var label = TextAt(row, "Kata", phrases[i], new Vector2(53, 6), new Vector2(1165, spacing - 49),
                    body, 48, Navy);
                label.alignment = TextAlignmentOptions.MidlineLeft;
                rows[i] = row;
            }

            var button = StoryOverlay.Rect(stage, "Lanjut", new Vector2(0, -401), new Vector2(332, 102));
            var face = button.gameObject.AddComponent<WordResultTile>();
            face.Style = WordResultTile.TileStyle.Continue;
            next = button.gameObject.AddComponent<Button>();
            next.targetGraphic = face;
            button.gameObject.AddComponent<UICornerSelectIndicator>();
            TextAt(button, "Label", "Lanjut", new Vector2(0, 5), new Vector2(280, 83), heading, 56, Navy);
            next.onClick.AddListener(Continue);
            button.gameObject.SetActive(false);
            StartCoroutine(Reveal(rows));
        }

        IEnumerator Reveal(RectTransform[] rows)
        {
            const float stagger = .195f;
            WordPuzzleIntro.PlayCue("Solved", .82f);
            for (float t = 0; t < rows.Length * stagger + .24f; t += Time.unscaledDeltaTime)
            {
                for (int i = 0; i < rows.Length; i++)
                {
                    float u = Mathf.Clamp01((t - i * stagger) / .28f);
                    float pop = 1 - Mathf.Pow(1 - u, 3) + .09f * Mathf.Sin(u * Mathf.PI);
                    rows[i].localScale = Vector3.one * pop;
                }
                yield return null;
            }
            foreach (var row in rows) row.localScale = Vector3.one;
            next.gameObject.SetActive(true);
            EventSystem.current?.SetSelectedGameObject(next.gameObject);
        }

        internal void Continue()
        {
            if (!next.isActiveAndEnabled || onContinue == null) return;
            var done = onContinue;
            onContinue = null;
            UIAudio.Confirm();
            done();
        }
    }
}
