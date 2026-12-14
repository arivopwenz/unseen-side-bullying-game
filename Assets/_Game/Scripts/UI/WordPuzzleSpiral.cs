using UnityEngine;
using UnityEngine.UI;

namespace BullyingGame.UI
{
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class WordPuzzleSpiral : MaskableGraphic
    {
        // The kick in Domain.wav lands on the closed frame.
        internal const float LockTime = .79f;
        internal const float OpenTime = .98f;
        internal const float EndTime = 1.56f;
        const int Pieces = 8;
        const float Slice = 2 * Mathf.PI / Pieces;
        static readonly Color32 Ink = new Color32(13, 36, 78, 255);
        static readonly Color32 Gold = new Color32(255, 207, 54, 255);
        static readonly Color32[] Colors =
        {
            new Color32(42, 100, 184, 255), new Color32(99, 192, 246, 255),
            new Color32(36, 75, 147, 255), Gold
        };
        float time;

        internal void Sample(float seconds)
        {
            time = seconds;
            SetVerticesDirty();
        }

        static Vector2 Direction(float a) => new Vector2(Mathf.Cos(a), Mathf.Sin(a));

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = rectTransform.rect;
            float scale = Mathf.Min(rect.width / 1920f, rect.height / 1080f);
            if (scale <= 0 || time >= EndTime) return;
            float radius = rect.size.magnitude * .5f / scale + 32;
            float close = Mathf.SmoothStep(0, 1, time / LockTime);
            float open = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(OpenTime, EndTime, time));
            float hole = (radius + 135) * (1 - close + open);
            float angle = .24f - 1.7f * close - 2.9f * open;
            float twist = 1.6f / radius;

            void Vertex(Vector2 p, Color32 tint) =>
                mesh.AddVert(rect.center + scale * p, tint, Vector2.zero);
            void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color32 tint)
            {
                int k = mesh.currentVertCount;
                Vertex(a, tint); Vertex(b, tint); Vertex(c, tint); Vertex(d, tint);
                mesh.AddTriangle(k, k + 1, k + 2);
                mesh.AddTriangle(k, k + 2, k + 3);
            }
            void Disc(Vector2 center, float r, Color32 tint)
            {
                int start = mesh.currentVertCount;
                Vertex(center, tint);
                const int count = 48;
                for (int j = 0; j < count; j++)
                {
                    Vertex(center + r * Direction(j * Mathf.PI * 2 / count), tint);
                    mesh.AddTriangle(start, start + 1 + (j + 1) % count, start + 1 + j);
                }
            }

            // Each piece follows the same spiral, so both sides of every seam meet.
            float slant = Mathf.Min(145, hole * .42f);
            Vector2 Point(float r, float sector) => r * Direction(angle + twist * r + sector * Slice);
            const int steps = 36, columns = 12;
            for (int i = 0; i < Pieces; i++)
            {
                var face = Colors[i % Colors.Length];
                for (int row = 0; row <= steps; row++)
                for (int col = 0; col <= columns; col++)
                {
                    float u = col / (float)columns;
                    float start = hole + slant * u;
                    float r = Mathf.Lerp(start, radius + 300, row / (float)steps);
                    int k = mesh.currentVertCount;
                    Vertex(Point(r, i + u), face);
                    if (col == 0 || row == 0) continue;
                    mesh.AddTriangle(k, k - columns - 1, k - columns - 2);
                    mesh.AddTriangle(k, k - columns - 2, k - 1);
                }

                for (int col = 0; col < columns; col++)
                {
                    float u = col / (float)columns, v = (col + 1f) / columns;
                    Vector2 Edge(float t, float d) => Point(hole + slant * t + d, i + t);
                    Quad(Edge(u, 0), Edge(v, 0), Edge(v, 15), Edge(u, 15), Ink);
                    Quad(Edge(u, 14), Edge(v, 14), Edge(v, 26), Edge(u, 26), new Color32(255, 255, 255, 140));
                }
            }

            for (int i = 0; i < Pieces; i++)
            {
                // Ink the shared edge, then draw the interlocking tabs across it.
                Vector2 Side(float r, float offset) =>
                    Point(r, i) + offset * Direction(angle + twist * r + i * Slice + Mathf.PI / 2);
                for (int j = 0; j < steps; j++)
                {
                    float a = Mathf.Lerp(hole, radius + 300, j / (float)steps);
                    float b = Mathf.Lerp(hole, radius + 300, (j + 1f) / steps);
                    Quad(Side(a, -8), Side(a, 8), Side(b, 8), Side(b, -8), Ink);
                }
                for (int j = 0; j < 2; j++)
                {
                    float r = hole + (j == 0 ? 340 : 760);
                    if (r > radius + 120) continue;
                    float sign = j == 0 ? 1 : -1;
                    float size = j == 0 ? 50 : 68;
                    var color = Colors[(i + Colors.Length - 1 + j) % Colors.Length];
                    Vector2 p = Point(r, i);
                    Vector2 tangent = Direction(angle + twist * r + i * Slice + Mathf.Atan(twist * r));
                    Vector2 normal = sign * Vector2.Perpendicular(tangent);
                    Vector2 center = p + normal * size;
                    Vector2 neck = tangent * (size * .59f);
                    Disc(center, size + 11, Ink);
                    Quad(p - neck, p + neck, center + neck, center - neck, Ink);
                    neck *= .72f;
                    p -= normal * 18;
                    Quad(p - neck, p + neck, center + neck, center - neck, color);
                    Disc(center, size, color);
                }
            }

            float stamp = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.65f, LockTime, time)) *
                (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(OpenTime, 1.13f, time)));
            if (stamp <= 0) return;
            float pop = stamp * (1 + .12f * Mathf.Sin(stamp * Mathf.PI));
            Disc(Vector2.zero, 192 * pop, Ink);
            Disc(Vector2.zero, 175 * pop, Gold);
            Disc(Vector2.zero, 161 * pop, Ink);
            Vector2 x = Direction(.21f + (1 - stamp) * 1.4f) * pop;
            Vector2 y = Vector2.Perpendicular(x);
            Vector2 Icon(float a, float b) => x * a + y * b;
            Quad(Icon(-79,-79), Icon(-79,79), Icon(79,79), Icon(79,-79), Gold);
            Disc(Icon(0,93), 34 * pop, Gold);
            Disc(Icon(93,0), 34 * pop, Gold);
            Disc(Icon(-70,0), 32 * pop, Ink);
            Disc(Icon(0,-70), 32 * pop, Ink);
        }
    }
}
