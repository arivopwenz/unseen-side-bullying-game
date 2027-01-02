using System.Collections.Generic;
using UnityEngine;

namespace BullyingGame.EditorTools
{
    // Artwork and woodwork share a mesh per room, with a separate submesh for the print atlas.
    internal sealed class PajanganSekolah
    {
        readonly BangunanSekolahPembuat model = new();
        readonly List<(Vector3 center, Vector3 right, Vector3 up, int id)> prints = new();
        static readonly Vector3 Up = Vector3.up;
        static readonly Color Wood = new Color32(160, 96, 54, 255);
        static readonly Color Oak = new Color32(213, 149, 89, 255);
        static readonly Color Teal = new Color32(40, 104, 103, 255);
        static readonly Color Ink = new Color32(48, 62, 83, 255);
        static readonly Color Paper = new Color32(255, 247, 218, 255);
        static readonly Color[] Pins = { new Color32(249, 113, 65, 255), new Color32(250, 193, 59, 255), Teal, Ink };
        const int Landscape = 0, Solar = 1, Friends = 2, Canteen = 3, Duty = 12;

        static Rect Tile(int id)
        {
            if (id < 4) return new Rect(id % 2 * 1024, id / 2 * 448, 1024, 448);
            if (id >= 13) return new Rect(1632, 1472 + (id - 13) * 144, 408, 144);
            return new Rect((id - 4) % 5 * 408, 896 + (id - 4) / 5 * 576, 408, 576);
        }

        internal Mesh Finish(string name, Vector3 origin)
        {
            foreach (var (p, x, y, id) in prints)
            {
                var rect = Tile(id);
                var n = Vector3.Cross(y, x).normalized;
                int Corner(int u, int v)
                {
                    var uv = new Vector2(rect.x + 5 + u * (rect.width - 10), 2048 - rect.y - 5 - v * (rect.height - 10));
                    return model.Titik(p + x * (u - .5f) + y * (.5f - v), n, uv / 2048f, Color.white);
                }
                model.Segi4(Corner(0, 0), Corner(1, 0), Corner(1, 1), Corner(0, 1), n);
            }
            var mesh = model.Jadi(name, null, origin);
            if (prints.Count == 0) return mesh;
            // Unity cannot recalculate bounds from packed Float16 positions when splitting the surfaces.
            var bounds = mesh.bounds;
            var indices = mesh.triangles;
            int split = indices.Length - prints.Count * 6;
            mesh.subMeshCount = 2;
            mesh.SetTriangles(indices, 0, split, 0, false);
            mesh.SetTriangles(indices, split, indices.Length - split, 1, false);
            for (int i = 0; i < 2; i++)
            {
                var part = mesh.GetSubMesh(i);
                part.bounds = bounds;
                mesh.SetSubMesh(i, part, UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);
            }
            mesh.bounds = bounds;
            return mesh;
        }

        void Frame(Vector3 p, Vector3 normal, float width, float height, int art, Color color)
        {
            var right = Vector3.Cross(normal, Up);
            const float rim = .075f;
            var start = p - right * (width * .5f) - Up * (height * .5f);
            foreach (int side in new[] { 0, 1 })
            {
                model.Lis(start + Up * (height - rim) * side, right, Up, normal, width, rim, .105f, .016f, color);
                model.Lis(start + right * (width - rim) * side + Up * rim, Up, right, normal, height - rim * 2, rim, .105f, .016f, color);
            }
            if (art >= 0)
                prints.Add((p + normal * .079f, right * (width - .14f), Up * (height - .14f), art));
            else
                model.Lis(start + (right + Up) * rim, right, Up, normal, width - .15f, height - .15f, .065f, .008f, art == -1 ? Teal : Paper);
        }

        void Poster(Vector3 p, Vector3 normal, float h, int art) => Frame(p, normal, h * .73f, h, art, Wood);

        void Gallery(Vector3 p, Vector3 normal, int style)
        {
            var right = Vector3.Cross(normal, Up);
            Frame(p, normal, 5.85f, 2.48f, -1, Oak);
            prints.Add((p + Up * .846f + normal * .083f, right * 1.59f, Up * .52f, 13 + style));
            for (int i = -2; i <= 2; i++)
            {
                float a = Mathf.Sin(i * 7.7f + style * 3) * .105f;
                var x = right * Mathf.Cos(a) + Up * Mathf.Sin(a);
                var y = Up * Mathf.Cos(a) - right * Mathf.Sin(a);
                var center = p + right * (i * 1.06f) - Up * (.26f + a * .53f) + normal * .085f;
                var corner = center - x * .47f - y * .69f;
                model.Bidang(corner, corner + x * .94f, corner + x * .94f + y * 1.38f, corner + y * 1.38f, normal, Paper);
                prints.Add((center + normal * .011f + y * .04f, x * .84f, y * 1.19f, 4 + (i + 2 + style * 3) % 8));
                model.Lis(center + y * .61f - x * .05f, x, y, normal, .1f, .1f, .04f, .018f, Pins[(i + 2) % 4]);
            }
            for (int i = 0; i < 8; i++)
            {
                var a = p + right * ((i < 4 ? -2.64f : .99f) + i % 4 * .44f) + Up * .99f + normal * .08f;
                model.Bidang(a, a + right * .38f, a + right * .22f - Up * .32f, a + right * .16f - Up * .32f, normal, i % 3 == 2 ? Paper : Pins[i % 2]);
            }
        }

        internal void Classroom(int i, float back, float front, bool furnished)
        {
            float x = (back + front) * .5f;
            var n = Vector3.back;
            Gallery(new Vector3(back, 3.14f, 30.45f), Vector3.right, i == 2 ? 3 : i % 3);
            Poster(new Vector3(back, 3.14f, 26), Vector3.right, 2.07f, Duty);
            Poster(new Vector3(back, 3.14f, 34.88f), Vector3.right, 2.07f, i % 3 == 0 ? 11 : 5);
            Frame(new Vector3(x - 3.84f, 3.27f, 37.03f), n, 6.1f, 2.68f, i % 2 == 1 ? Solar : Landscape, Ink);
            for (int j = 0; j < 3; j++)
                Poster(new Vector3(x + 1.75f + 2.14f * j, 3.22f, 37.03f), n, 2.25f, 4 + (j + i * 2) % 8);
            if (!furnished) return;
            Frame(new Vector3(front, 2.56f, 29.8f), Vector3.left, 4.45f, 2.3f, -2, Wood);
            Poster(new Vector3(front, 2.86f, 34.12f), Vector3.left, 2, 7);
            // Light background furniture for the two rooms seen through the windows.
            for (int row = -1; row <= 1; row++)
                for (int col = -1; col <= 1; col++)
                    Desk(new Vector3(x - 1.6f + col * 3.48f, .263f, 30.5f + row * 3.8f), false);
            Desk(new Vector3(front - 4.2f, .263f, 34.2f), true);
        }

        void Desk(Vector3 origin, bool teacher)
        {
            void Box(float x, float y, float z, float w, float h, float d, Color c)
            {
                var p = origin + new Vector3(x - w * .5f, y, z - d * .5f);
                model.Lis(p, Vector3.right, Vector3.forward, Up, w, d, h, .009f, c);
                model.Bidang(p, p + Vector3.right * w, p + new Vector3(w, 0, d), p + Vector3.forward * d, -Up, c);
            }
            float size = teacher ? .93f : .65f;
            Box(0, .92f, 0, .87f, .085f, size * 2, Oak);
            Box(0, .7f, 0, .75f, .23f, size * 2 - .1f, Wood);
            for (int side = -1; side <= 1; side += 2)
            {
                Box(-.32f, 0, side * (size - .09f), .075f, .71f, .08f, Ink);
                Box(.32f, 0, side * (size - .09f), .075f, .71f, .08f, Ink);
                if (teacher) continue;
                Box(-1.31f, 0, side * .29f, .06f, 1.07f, .06f, Ink);
                Box(-.79f, 0, side * .29f, .06f, .52f, .06f, Ink);
            }
            if (teacher) return;
            Box(-1.04f, .51f, 0, .66f, .08f, .73f, Oak);
            Box(-1.32f, .82f, 0, .08f, .31f, .73f, Wood);
        }

        internal void Corridor()
        {
            Frame(new Vector3(-49.41f, 3.25f, 30.9f), Vector3.left, 6.4f, 2.82f, Friends, Wood);
            int i = 0;
            foreach (float x in new[] { -45.9f, -24.97f, -3.83f, 17.9f })
                Poster(new Vector3(x, 3.28f, 22.90f), Vector3.back, 2.07f, 4 + i++);
        }

        internal void Entrance()
        {
            Frame(new Vector3(4.4f, 3.48f, -34.52f), Vector3.forward, 7.3f, 3.2f, Friends, Oak);
            Gallery(new Vector3(-17.85f, 3.44f, -34.52f), Vector3.forward, 3);
        }

        internal void BK()
        {
            Poster(new Vector3(49.01f, 3.19f, 19.05f), Vector3.left, 2.1f, 8);
            Poster(new Vector3(49.01f, 3.19f, 20.82f), Vector3.left, 2.1f, 6);
            Poster(new Vector3(49.01f, 3.19f, 34.42f), Vector3.left, 2.1f, 7);
        }

        internal void Cafeteria()
        {
            Frame(new Vector3(-64.7f, 3.32f, 17.526f), Vector3.back, 6.05f, 2.68f, Canteen, Wood);
            Gallery(new Vector3(-64.7f, 3.44f, 18.67f), Vector3.forward, 0);
            Frame(new Vector3(-56.454f, 3.04f, 14.76f), Vector3.right, 3.76f, 1.43f, 15, Oak);
            Poster(new Vector3(-56.454f, 3.24f, -3.24f), Vector3.right, 2.24f, 6);
            Poster(new Vector3(-56.454f, 3.24f, -5.56f), Vector3.right, 2.24f, 11);
            Poster(new Vector3(-72.69f, 3.06f, 10.3f), Vector3.right, 2.2f, 6);
            Poster(new Vector3(-72.69f, 3.06f, 8.2f), Vector3.right, 2.2f, 5);
        }

        internal void GardenWall() => Frame(new Vector3(-64.98f, 3.73f, 42.60f), Vector3.back, 10.4f, 4.53f, Landscape, Teal);
    }
}
