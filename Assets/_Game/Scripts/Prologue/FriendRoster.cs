using System.Collections;
using BullyingGame.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BullyingGame.Prologue
{
    /// <summary>Empty friend slots below the minimap. Each one lights up after Aji has met a classmate.</summary>
    internal sealed class FriendRoster : MonoBehaviour
    {
        // Same proportions as the name sprites in Art/UI/canvas-dialog (1172 x 467).
        private static readonly Vector2 SlotSize = new Vector2(176, 70);
        private const float Spacing = 80f, RevealTime = .45f;

        // Centered under the minimap, just below its key hint.
        private const float MapCenter = -132f, Top = 286f, BottomMargin = 16f;

        private Image[] portraits;
        private TMP_Text[] marks;
        private int filled;

        internal static FriendRoster Create(RectTransform root, Sprite empty, int count)
        {
            var rect = PrologueHud.AddRect(root, "Daftar Teman", Vector2.one, new Vector2(MapCenter, -Top), Vector2.zero);
            // Wide screens have a shorter canvas, so the list shrinks instead of leaving the screen.
            float available = root.rect.height - Top - BottomMargin;
            if (available > 0) rect.localScale = Vector3.one * Mathf.Min(1, available / (count * Spacing));
            var roster = rect.gameObject.AddComponent<FriendRoster>();
            roster.Build(empty, count);
            return roster;
        }

        private void Build(Sprite empty, int count)
        {
            var font = Level03PresentationAssets.Load()?.ObjectiveFont;
            portraits = new Image[count];
            marks = new TMP_Text[count];
            for (int i = 0; i < count; i++)
            {
                var position = new Vector2(0, -(i + .5f) * Spacing);
                var slot = PrologueHud.AddImage(transform, "Teman " + (i + 1), Vector2.one * .5f, position, SlotSize, Color.white, empty);
                slot.enabled = empty != null;
                // The question mark sits in the middle of the portrait circle.
                marks[i] = StoryOverlay.Text(slot.transform, "Belum kenal", "?",
                    new Vector2((SlotSize.y - SlotSize.x) / 2, 0), Vector2.one * SlotSize.y, 36);
                marks[i].alignment = TextAlignmentOptions.Center;
                if (font) marks[i].font = font;
                portraits[i] = PrologueHud.AddImage(slot.transform, "Sudah kenal", Vector2.one * .5f, Vector2.zero, SlotSize, Color.white);
                portraits[i].enabled = false;
            }
        }

        internal void SetVisible(bool visible) => gameObject.SetActive(visible);

        internal void Reveal(Sprite portrait)
        {
            if (portrait == null || filled >= portraits.Length) return;
            int index = filled++;
            portraits[index].sprite = portrait;
            portraits[index].enabled = true;
            StartCoroutine(LightUp(portraits[index], marks[index]));
        }

        private static IEnumerator LightUp(Image portrait, TMP_Text mark)
        {
            for (float time = 0; time < RevealTime; time += Time.unscaledDeltaTime)
            {
                float t = time / RevealTime, back = t - 1;
                portrait.canvasRenderer.SetAlpha(Mathf.Clamp01(t * 2));
                // Overshoots slightly before it settles.
                portrait.rectTransform.localScale = Vector3.one * Mathf.LerpUnclamped(.7f, 1, 1 + 2.7f * back * back * back + 1.7f * back * back);
                yield return null;
            }
            Finish(portrait, mark);
        }

        private static void Finish(Image portrait, TMP_Text mark)
        {
            portrait.canvasRenderer.SetAlpha(1);
            portrait.rectTransform.localScale = Vector3.one;
            mark.enabled = false;
        }

        // Hiding the list stops its coroutines, so an unfinished reveal is completed here.
        private void OnDisable()
        {
            if (portraits == null) return;
            for (int i = 0; i < filled; i++) Finish(portraits[i], marks[i]);
        }
    }
}
