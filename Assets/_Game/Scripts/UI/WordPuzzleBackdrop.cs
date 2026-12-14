using UnityEngine;
using UnityEngine.UI;

namespace BullyingGame.UI
{
    // A single opaque UI mesh shared by the announcement and the playable board.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class WordPuzzleBackdrop : MaskableGraphic
    {
        internal bool FailurePalette { get; set; }
        internal static RectTransform Create(Transform parent)
        {
            var rect = StoryOverlay.Rect(parent, "Latar Rangkai Kata", Vector2.zero, Vector2.zero);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.gameObject.AddComponent<WordPuzzleBackdrop>();
            return rect;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = rectTransform.rect;
            float unit = Mathf.Min(rect.width / 1920f, rect.height / 1080f);
            if (unit <= 0) return;
            float w = rect.width / (2 * unit), h = rect.height / (2 * unit);
            void Vertex(float x, float y, Color32 tint) =>
                vh.AddVert(rect.center + new Vector2(x, y) * unit, tint, Vector2.zero);

            Color32 navy = new Color32(19, 41, 84, 255);
            Color32 ocean = new Color32(34, 87, 157, 255);
            Color32 bright = new Color32(57, 137, 207, 255);
            if (FailurePalette)
            {
                navy = new Color32(15, 22, 54, 255);
                ocean = new Color32(35, 46, 98, 255);
                bright = new Color32(98, 77, 150, 255);
            }
            Vertex(-w, -h, ocean);
            Vertex(-w, h, bright);
            Vertex(w, h, ocean);
            Vertex(w, -h, navy);
            vh.AddTriangle(0, 1, 2);
            vh.AddTriangle(0, 2, 3);

            // Curved stripes follow opposite corners even on wider screens.
            void Arc(float side, float width, float depth, float inset, float thickness, Color32 tint)
            {
                for (int i = 0; i <= 40; i++)
                {
                    float t = i / 40f;
                    float x = (w - width * t) * side;
                    float y = h - depth * (1f - Mathf.Sqrt(t)) + inset;
                    int j = vh.currentVertCount;
                    Vertex(x, y * side, tint);
                    Vertex(x, (y + thickness) * side, tint);
                    if (i == 0) continue;
                    vh.AddTriangle(j - 2, j - 1, j);
                    vh.AddTriangle(j - 1, j + 1, j);
                }
            }

            void Mark(float x, float y, float radius, Color32 tint, bool sparkle)
            {
                int start = vh.currentVertCount;
                Vertex(x, y, tint);
                for (int k = 0; k < 8; k++)
                {
                    float a = k * Mathf.PI / 4f;
                    float r = sparkle && k % 2 == 1 ? radius * .31f : radius;
                    Vertex(x + r * Mathf.Cos(a), y + r * Mathf.Sin(a) * (sparkle ? 1.35f : 1f), tint);
                    vh.AddTriangle(start, start + 1 + k, start + 1 + (k + 1) % 8);
                }
            }

            Color32 yellow = new Color32(255, 209, 67, 255);
            for (int side = -1; side <= 1; side += 2)
            {
                Arc(side, 730, 405, 0, 420, new Color32(16, 43, 91, 110));
                Arc(side, 570, 300, 0, 310, FailurePalette ? new Color32(243, 114, 57, 255) : new Color32(78, 168, 228, 180));
                Arc(side, 530, 242, 0, 250, navy);
                Arc(side, 425, 184, 0, 16, yellow);
                for (int row = 0; row < 11; row++)
                for (int col = 0; col < 17 - row; col++)
                    Mark(side * (w - 10 - col * 29), side * (-h + 13 + row * 29),
                        7f - .4f * (row + col), new Color32(167, 215, 255, 48), false);
                Mark(side * (w - 102), -side * (h - 190), 20, yellow, true);
                Mark(side * (w - 155), -side * (h - 230), 9, Color.white, true);
                Mark(side * (w - 270), side * (h - 160), 17, Color.white, true);
                Mark(side * (w - 310), side * (h - 137), 8, yellow, true);
                if (FailurePalette)
                {
                    Mark(side * 166, 128 + side * 23, 17, yellow, true);
                    Mark(side * 207, 94 + side * 23, 8, Color.white, true);
                }
            }
        }
    }
}
