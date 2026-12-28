using UnityEngine;
using UnityEngine.UI;

namespace BullyingGame.UI
{
    internal static class RoundMesh
    {
        internal static void Round(VertexHelper mesh, float x, float y, float w, float h, float r, Color32 tint)
        {
            int start = mesh.currentVertCount;
            mesh.AddVert(new Vector2(x,y), tint, Vector2.zero);
            for (int i = 0; i < 4; i++)
            {
                float cx = x + (i == 0 || i == 3 ? 1 : -1) * (w / 2 - r);
                float cy = y + (i < 2 ? 1 : -1) * (h / 2 - r);
                for (int j = 0; j <= 10; j++)
                {
                    float angle = (i + j / 10f) * Mathf.PI / 2;
                    var p = new Vector2(cx + r * Mathf.Cos(angle), cy + r * Mathf.Sin(angle));
                    int index = mesh.currentVertCount;
                    mesh.AddVert(p, tint, Vector2.zero);
                    if (index > start + 1) mesh.AddTriangle(start, index, index - 1);
                }
            }
            mesh.AddTriangle(start, start + 1, mesh.currentVertCount - 1);
        }
    }

    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class WordResultTile : MaskableGraphic
    {
        internal enum TileStyle { CheckedPaper, Continue, Paper, Badge, Dialogue, Correct }
        internal TileStyle Style { get; set; }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = rectTransform.rect;
            Color32 navy = new Color32(14, 38, 78, 255);
            Color32 gold = new Color32(255, 211, 74, 255);
            Color32 paper = new Color32(255, 249, 232, 255);

            void Round(float x, float y, float w, float h, float r, Color32 tint)
                => RoundMesh.Round(mesh, x, y, w, h, r, tint);

            if (Style == TileStyle.Dialogue)
            {
                Round(0, 0, rect.width, rect.height, Mathf.Min(39, rect.height / 2), new Color32(12, 31, 61, 236));
                return;
            }
            if (Style == TileStyle.Correct)
            {
                float w = rect.width, h = rect.height, x = -w / 2 + h * .56f;
                var white = new Color32(255, 255, 255, 255);
                Round(0, 0, w, h, h / 2, navy);
                Round(0, 0, w - 8, h - 8, h / 2 - 4, new Color32(21, 143, 101, 255));
                Stroke(new Vector2(x - 11, 1), new Vector2(x - 2, -8), 3.5f, white);
                Stroke(new Vector2(x - 6, -8), new Vector2(x + 13, 11), 3.5f, white);
                return;
            }
            if (Style != TileStyle.Badge)
            {
                float w = rect.width, h = rect.height;
                Round(0, -6, w, h + 12, 39, navy);
                Round(0, -4, w - 14, h - 6, 32, new Color32(230, 161, 35, 255));
                Round(0, 4, w - 14, h - 16, 32, Style == TileStyle.Continue ? gold : paper);
                if (Style != TileStyle.CheckedPaper) return;
            }

            float badgeX = Style == TileStyle.Badge ? 0 : -rect.width / 2 + 87;
            Round(badgeX, 4, 82, 82, 41, gold);
            void Stroke(Vector2 a, Vector2 b, float half, Color32 tint)
            {
                var n = Vector2.Perpendicular(b - a).normalized * half;
                int i = mesh.currentVertCount;
                mesh.AddVert(a - n, tint, Vector2.zero);
                mesh.AddVert(a + n, tint, Vector2.zero);
                mesh.AddVert(b + n, tint, Vector2.zero);
                mesh.AddVert(b - n, tint, Vector2.zero);
                mesh.AddTriangle(i, i + 1, i + 2);
                mesh.AddTriangle(i, i + 2, i + 3);
            }
            Stroke(new Vector2(badgeX - 22, 6), new Vector2(badgeX - 3, -13), 7, navy);
            Stroke(new Vector2(badgeX - 12, -13), new Vector2(badgeX + 22, 21), 7, navy);
        }
    }
}
