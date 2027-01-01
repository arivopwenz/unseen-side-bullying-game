using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BullyingGame.EditorTools
{
    // Local coordinates in metres. One draw per slab, independent of ProBuilder UVs and collider.
    internal sealed class LantaiSekolahMesh
    {
        readonly List<Vector3> vertices = new(), normals = new();
        readonly List<Vector2> uv = new();
        readonly List<Color32> colors = new();
        readonly List<int> indices = new();
        readonly System.Random random = new(4821);
        readonly float length, width;
        readonly bool rotate;
        readonly Color ivory = new Color32(236, 224, 201, 255), sand = new Color32(211, 186, 155, 255);
        readonly Color blue = new Color32(78, 112, 143, 255), slate = new Color32(110, 141, 159, 255);
        readonly Color gold = new Color32(229, 169, 94, 255), clay = new Color32(181, 115, 83, 255);
        float Next() => (float)random.NextDouble();

        internal LantaiSekolahMesh(float x, float z)
        {
            rotate = z > x;
            length = Mathf.Max(x, z);
            width = Mathf.Min(x, z);
        }

        Vector3 Local(float x, float y, float z) => rotate ? new Vector3(-z, y, x) : new Vector3(x, y, z);
        static Vector2 Inward(Vector2 d) => new Vector2(d.y, -d.x).normalized;

        // Convex tile, clockwise in XZ. The gap reveals the original slab as grout.
        void Tile(Color tint, params Vector2[] points)
        {
            int start = vertices.Count, count = points.Length;
            var shift = new Vector2(Next(), Next()) * 2.56f;
            var color = tint.linear * (.939f + Next() * .122f);
            bool mosaic = tint == blue || tint == clay || tint == slate;
            for (int i = 0; i < count; i++)
            {
                Vector2 p = points[i];
                var a = Inward(p - points[(i + count - 1) % count]);
                var b = Inward(points[(i + 1) % count] - p);
                var bisector = (a + b) / (1f + Vector2.Dot(a, b));
                // Darken the rim and the junction with the surrounding walls.
                float edge = Mathf.Min(Mathf.Min(p.x, length - p.x), Mathf.Min(p.y, width - p.y));
                float shade = Mathf.Lerp(.76f, 1f, Mathf.SmoothStep(0, 1, edge / .85f));
                for (int ring = 0; ring < 2; ring++)
                {
                    bool outer = ring == 0;
                    float joint = mosaic ? .00025f : .0028f;
                    var q = p + bisector * (outer ? joint : joint + .007f);
                    vertices.Add(Local(q.x - length / 2, outer ? .0007f : .004f, q.y - width / 2));
                    normals.Add(outer ? Local(-bisector.x * .15f, 1, -bisector.y * .15f).normalized : Vector3.up);
                    colors.Add(color * (outer ? .63f : 1f) * shade);
                    uv.Add(q + shift);
                }
                int k = start + i * 2, next = start + (i + 1) % count * 2;
                Triangle(k, next, next + 1);
                Triangle(k, next + 1, k + 1);
                if (i >= 2) Triangle(start + 1, k - 1, k + 1);
            }
        }

        void Triangle(int a, int b, int c) { indices.Add(a); indices.Add(b); indices.Add(c); }
        void Rect(float x, float y, float u, float v, Color tint) =>
            Tile(tint, new(x,y), new(x,v), new(u,v), new(u,y));

        void Diamond(float x, float y, float r, Color tint) =>
            Tile(tint, new(x-r,y), new(x,y+r), new(x+r,y), new(x,y-r));

        // Cut the four adjacent corners for each inset, so no coplanar decals can flicker.
        void Field(float low, float high, float target, Color face, Color accent, int interval)
        {
            int nx = Mathf.Max(1, Mathf.RoundToInt(length / target));
            int ny = Mathf.Max(1, Mathf.RoundToInt((high - low) / target));
            float dx = length / nx, dy = (high - low) / ny;
            float r = Mathf.Min(dx, dy) * .13f;
            bool Inset(int x, int y) => interval > 0 && x > 0 && x < nx && y > 0 && y < ny &&
                                        x % interval == 1 && y % interval == 1;
            var p = new List<Vector2>(8);
            for (int x = 0; x < nx; x++)
            for (int y = 0; y < ny; y++)
            {
                float a = x * dx, b = low + y * dy;
                p.Clear();
                void Corner(int i, int j, Vector2 prev, Vector2 next)
                {
                    Vector2 point = new(i * dx, low + j * dy);
                    if (!Inset(i, j)) { p.Add(point); return; }
                    p.Add(point + r * prev);
                    p.Add(point + r * next);
                }
                Corner(x, y, Vector2.right, Vector2.up);
                Corner(x, y + 1, Vector2.down, Vector2.right);
                Corner(x + 1, y + 1, Vector2.left, Vector2.down);
                Corner(x + 1, y, Vector2.up, Vector2.left);
                Tile(face, p.ToArray());
                if (Inset(x,y)) Diamond(a, b, r, accent);
            }
        }

        // Long glazed border, with a narrow ochre liner and inset lozenges.
        void Border(float low, float high, bool reverse, Color trim)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt(length / .84f));
            float step = length / n;
            float a = low + (reverse ? .05f : 0), b = high - (reverse ? 0 : .05f);
            float mid = (a + b) / 2, r = (b - a) * .34f;
            for (int i = 0; i < n; i++)
            {
                float x = i * step, u = (i + 1) * step, c = (x + u) / 2;
                Rect(x, reverse ? low : b, u, reverse ? a : high, gold);
                if ((i & 1) == 0) { Rect(x, a, u, b, trim); continue; }
                // Two halves, each split at the widest point of the inlay.
                Tile(trim, new(x,a), new(x,mid), new(c-r,mid), new(c,mid-r), new(c,a));
                Tile(trim, new(x,mid), new(x,b), new(c,b), new(c,mid+r), new(c-r,mid));
                Tile(trim, new(c,a), new(c,mid-r), new(c+r,mid), new(u,mid), new(u,a));
                Tile(trim, new(c+r,mid), new(c,mid+r), new(c,b), new(u,b), new(u,mid));
                Diamond(c, mid, r, ivory);
            }
        }

        internal Mesh Make(string type)
        {
            if (type == "Kelas") Field(0, width, .8f, ivory, slate, 2);
            else
            {
                bool hall = type == "Lorong", cafe = type == "Kantin", terrace = type == "Teras";
                float edge = hall ? 1.96f : terrace ? .34f : .73f;
                float stripe = hall ? .36f : .29f;
                var trim = cafe ? clay : blue;
                Field(0, edge, .74f, sand, trim, 0);
                Field(width - edge, width, .74f, sand, trim, 0);
                Border(edge, edge + stripe, false, trim);
                Border(width - edge - stripe, width - edge, true, trim);
                Field(edge + stripe, width - edge - stripe, cafe ? .7f : .84f,
                    cafe ? new Color32(233, 208, 176, 255) : ivory, cafe ? clay : slate, cafe || hall ? 2 : 0);
            }
            var mesh = new Mesh { indexFormat = vertices.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uv);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices, 0);
            return mesh;
        }
    }
}
