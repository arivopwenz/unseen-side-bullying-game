using UnityEngine;
using static UnityEngine.Mathf;

namespace BullyingGame.EditorTools
{
    internal sealed class KebunSekolah
    {
        readonly BangunanSekolahPembuat mesh = new();
        readonly System.Random random = new(4771);
        static readonly Vector3 Up = Vector3.up;
        static Color RGB(int hex) => new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);
        static readonly int[] Greens = { 0x4f933d, 0x419342, 0x9ac945, 0x76b837, 0x398053 };
        static readonly int[] Leaves = { 0xe3aa3a, 0xb76e2e, 0xd58831, 0xb9b636, 0x959234, 0xe7bd56 };
        static readonly int[] Petals = { 0xffb4ca, 0xf18cb8, 0xffdae2, 0xe4799e };
        static readonly int[] Stones = { 0x877362, 0xb4a389, 0xac9982, 0x706357, 0x948780 };
        static Vector3 Dir(float angle) => new Vector3(Cos(angle), 0, Sin(angle));
        float Rand(float lo, float hi) => Mathf.Lerp(lo, hi, (float)random.NextDouble());
        Color Pick(int[] palette) => RGB(palette[random.Next(palette.Length)]);

        internal Mesh Finish(string name, Vector3 origin) => mesh.Jadi(name, null, origin);

        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, Color root, Color tip)
        {
            int i = mesh.Titik(a, normal, Vector2.zero, root);
            mesh.Titik(b, normal, Vector2.zero, root);
            mesh.Titik(c, normal, Vector2.zero, tip);
            mesh.Titik(d, normal, Vector2.zero, tip);
            mesh.Segi4(i, i + 1, i + 2, i + 3, normal);
        }

        // Two curved segments keep the underside dark and let the tip catch the light.
        void Plant(Vector3 p, float h)
        {
            Color green = Pick(Greens);
            for (int i = 0; i < 10; i++)
            {
                var ray = Dir(i * 2.4f + Rand(-.2f, .2f));
                var w = Vector3.Cross(Up, ray) * (h * Rand(.078f, .148f));
                var reach = ray * (h * Rand(.51f, .84f) * (1 - i * .07f));
                var rise = Up * (h * (.45f + i * .062f));
                var mid = p + rise * .76f + reach * .4f;
                var tip = p + rise + reach;
                Color c = green * Rand(.75f, 1.12f);
                Vector3 n = (Up * .7f - ray).normalized;
                foreach (int side in new[] { -1, 1 })
                {
                    Vector3 a = p - w * .13f, b = p + w * .13f;
                    Quad(a, b, mid + w, mid - w, n * side, c * .36f, c);
                    Quad(mid - w, mid + w, tip + w * .05f, tip - w * .05f, (Up - ray * .38f).normalized * side, c, c * 1.27f);
                }
            }
        }

        void Daisies(Vector3 p, float h, Color flower)
        {
            for (int i = 0; i < 5; i++)
            {
                var ray = Dir(i * 2.4f);
                var tip = p + ray * Rand(.06f, .34f) + Up * (h * Rand(.68f, 1.18f));
                var w = Vector3.Cross(Up, ray) * .012f;
                mesh.Bidang(p - w, p + w, tip + w, tip - w, ray, RGB(0x578532));
                mesh.Bidang(p - w, p + w, tip + w, tip - w, -ray, RGB(0x578532));
                var n = (Up + ray * 1.55f).normalized;
                var x = w.normalized;
                var y = Vector3.Cross(x, n);
                float r = Rand(.082f, .137f);
                for (int j = 0; j < 6; j++)
                {
                    float a = j * PI / 3;
                    var v = (Cos(a) * x + Sin(a) * y) * r;
                    var width = Vector3.Cross(n, v) * .38f;
                    var edge = tip + v + n * .025f;
                    Quad(tip - width * .19f, tip + width * .19f, edge + width * .81f, edge - width * .81f, n, flower * .78f, flower);
                }
                var center = tip + n * .015f;
                mesh.Bidang(center - x * .042f, center + y * .042f, center + x * .042f, center - y * .042f, n, RGB(0xffac22));
            }
        }

        void Stone(Vector3 p, float r, float h, Color c)
        {
            var prev = Vector3.right * r;
            var top = p + Up * h;
            for (int i = 1; i <= 6; i++)
            {
                var next = Dir(i * PI / 3) * r;
                var n = ((prev + next).normalized + Up * .72f).normalized;
                Quad(p + prev, p + next, top + next * .62f, top + prev * .62f, n, c * .56f, c);
                mesh.Bidang(top + prev * .62f, top + next * .62f, top + next * .02f, top + prev * .02f, Up, c);
                prev = next;
            }
        }

        void Island(Vector3 center, float r)
        {
            // Low, flush soil skirt around the exposed root flare, clear of footpaths.
            Stone(center, r, .033f, RGB(0x74563b));
            for (int i = 0; i < 21; i++)
            {
                var p = center + Dir(i * PI * 2 / 21) * (r * Rand(.79f, .91f));
                Stone(p, r * Rand(.1f, .176f), Rand(.08f, .17f), Pick(Stones));
                if (i % 4 == 0) continue;
                Plant(p, Rand(.26f, .57f));
                if (i % 3 == 0) Daisies(p, .47f, RGB(0xffda67));
            }
        }

        void Drift(float x, float y, float z, float dx, float dz, int count, bool pink = false)
        {
            for (int i = 0; i < count; i++)
            {
                float r = Rand(.06f, 1);
                var d = Dir(Rand(0, PI * 2));
                var p = new Vector3(x + dx * r * d.x, y + Rand(.009f, .017f), z + dz * r * d.z);
                var length = Dir(Rand(-2.9f, 1.6f)) * Rand(.071f, .155f) * (pink ? .65f : 1);
                var w = Vector3.Cross(Up, length) * (pink ? .67f : .44f);
                var c = Pick(pink ? Petals : Leaves);
                var a = p - length * .86f;
                var b = p + length + Up * Rand(.009f, .039f);
                var fold = p + Up * .022f;
                mesh.Bidang(a, p - w, b, fold, Up, c);
                mesh.Bidang(a, p + w, b, fold, Up, c * .82f);
            }
        }

        void Border(float x, float y, float z, int count, int color)
        {
            for (int i = 0; i < count; i++)
            {
                var p = new Vector3(x + Rand(-.36f, .36f), y - .013f, z + i * .53f);
                Plant(p, Rand(.43f, .93f));
                if (i % 2 == 0) Daisies(p, Rand(.62f, .91f), RGB(color));
                if (i % 3 == 1) Stone(p + Vector3.right * .39f, Rand(.19f, .29f), .17f, Pick(Stones));
            }
        }

        // Counterclockwise on the XZ plan. The east garden has a recess for its bench.
        void Rim(float height, float width, float inset, params Vector2[] outline)
        {
            int count = outline.Length;
            var edge = new Vector3[count];
            var outward = new Vector3[count];
            var miter = new Vector3[count];
            for (int i = 0; i < count; i++)
            {
                edge[i] = new Vector3(outline[i].x, 0, outline[i].y);
                var run = outline[(i + 1) % count] - outline[i];
                outward[i] = new Vector3(run.y, 0, -run.x).normalized;
            }
            for (int i = 0; i < count; i++)
            {
                var before = outward[(i + count - 1) % count];
                miter[i] = (before + outward[i]) / (1 + Vector3.Dot(before, outward[i]));
            }

            float scale = Min(1, height / .8f);
            float lip = .089f * scale;
            float face = .024f - inset;
            float ledge = height - Min(height * .26f, .211f);
            float foot = .115f * scale;
            var limestone = RGB(0xe5d5b8);
            var tile = RGB(0x527e82);
            var baseColor = RGB(0x626d71);
            for (int i = 0; i < count; i++)
            {
                int j = (i + 1) % count;
                Vector3 a = edge[i], b = edge[j], n = outward[i], run = (b - a).normalized;
                Vector3 A(float x, float y) => a + miter[i] * x + Up * y;
                Vector3 B(float x, float y) => b + miter[j] * x + Up * y;
                void Strip(float x1, float y1, float x2, float y2, Color c)
                {
                    var normal = (n * (y2 - y1) - Up * (x2 - x1)).normalized;
                    mesh.Bidang(A(x1, y1), B(x1, y1), B(x2, y2), A(x2, y2), normal, c);
                }

                Strip(face + .041f, .002f, face + .041f, foot, baseColor);
                Strip(face + .041f, foot, face, foot + .032f, RGB(0xa5a49b));
                Strip(face, foot + .032f, face, ledge - .093f * scale, RGB(0xc8bcaa));
                Strip(face, ledge - .093f * scale, face, ledge, tile);
                Strip(face, ledge, lip, ledge, RGB(0x605b53));
                Strip(lip, ledge, lip, ledge + .044f * scale, RGB(0x415661));
                Strip(lip, ledge + .044f * scale, lip, height + .023f, limestone);
                Strip(lip, height + .023f, lip * .42f, height + .068f, RGB(0xf4e8cb));
                Strip(lip * .42f, height + .068f, -width, height + .068f, limestone);
                Strip(-width, height + .068f, -width - .034f, height + .028f, RGB(0xcdbfa8));
                Strip(-width - .034f, height + .028f, -width - .034f, height - .013f, RGB(0x897e71));

                // Inlaid seams and a small diamond motif on alternate concrete panels.
                int pieces = Max(1, RoundToInt((b - a).magnitude / 1.62f));
                for (int k = 0; k < pieces; k++)
                {
                    var p = Vector3.Lerp(a, b, (k + .5f) / pieces);
                    if (height > .55f && k % 2 == 0)
                    {
                        var c = p + n * (face + .008f) + Up * ((foot + ledge - .06f) * .5f);
                        void Diamond(Vector3 at, float size, Color color) =>
                            mesh.Bidang(at - run * size, at + Up * size, at + run * size, at - Up * size, n, color);
                        Diamond(c, .107f, tile);
                        Diamond(c + n * .005f, .051f, limestone);
                    }
                    if (k == 0) continue;
                    p = Vector3.Lerp(a, b, (float)k / pieces);
                    var d = run * .01f;
                    var lo = p + n * (face + .006f) + Up * (foot + .033f);
                    var hi = lo + Up * (ledge - foot - .033f);
                    mesh.Bidang(lo - d, lo + d, hi + d, hi - d, n, RGB(0x938e82));
                    lo = p + n * (lip + .006f) + Up * ledge;
                    hi = p + n * (lip + .006f) + Up * (height + .024f);
                    mesh.Bidang(lo - d, lo + d, hi + d, hi - d, n, RGB(0x978d7d));
                    lo = p - n * width + Up * (height + .073f);
                    hi = lo + n * (width + lip * .42f);
                    mesh.Bidang(lo - d, lo + d, hi + d, hi - d, Up, RGB(0x968a76));
                }
            }
        }

        void Rectangle(float x, float z, float w, float d, float h, float cap, float inset = 0)
        {
            float l = x - w * .5f, r = x + w * .5f, f = z - d * .5f, b = z + d * .5f;
            Rim(h, cap, inset, new Vector2(l, f), new Vector2(r, f), new Vector2(r, b), new Vector2(l, b));
        }

        void Boulder(Vector3 p, float radius, float height, Color color)
        {
            // Skew each stratum and bevel its shoulders. Keep the upper bearing surface flat.
            const int sides = 8;
            var rings = new Vector3[4, sides];
            float start = Rand(0, 6.28f);
            float depth = Rand(.62f, .91f);
            var skew = Dir(start) * (radius * .18f);
            for (int i = 0; i < sides; i++)
            {
                var d = Dir(start + i * PI * 2 / sides + Rand(-.09f, .09f));
                d.z *= depth;
                var q = d * (radius * Rand(.88f, 1.09f));
                rings[0, i] = p + q * .73f - Up * .04f;
                rings[1, i] = p + q + Up * (height * Rand(.19f, .37f));
                rings[2, i] = p + skew + q * Rand(.74f, .94f) + Up * (height * Rand(.63f, .85f));
                rings[3, i] = p + skew + q * .51f + Up * height;
            }
            for (int i = 0; i < sides; i++)
            {
                int next = (i + 1) % sides;
                for (int row = 0; row < 3; row++)
                {
                    var a = rings[row, i]; var b = rings[row, next];
                    var c = rings[row + 1, next]; var d = rings[row + 1, i];
                    var n = Vector3.Cross(d - a, b - a).normalized;
                    float value = Rand(.91f, 1.05f) * (.76f + row * .12f);
                    Quad(a, b, c, d, n, color * (value - .14f), color * value);
                }
                var top = p + skew + Up * height;
                mesh.Bidang(rings[3, i], rings[3, next], top, top, Up, color * 1.08f);
            }
        }

        void Stack(float x, float y, float z, float s, int side = 1)
        {
            var p = new Vector3(x, y, z);
            var dx = Vector3.right * (s * side);
            float baseHeight = s * Rand(.51f, .78f);
            float upperHeight = s * Rand(.36f, .53f);
            bool low = Mathf.Abs(x % 3) < 1.38f;
            var offset = dx * Rand(-.22f, .24f);
            Boulder(p, .89f * s, baseHeight, RGB(0x797775));
            Boulder(p + offset + Up * (baseHeight - .04f), .68f * s, upperHeight,
                low ? RGB(0x898985) : RGB(0xa19783));
            if (low)
                Boulder(p - dx * .63f, .65f * s, .86f * s, RGB(0x666960));
            else
                Boulder(p + offset - dx * .12f + Up * (baseHeight + upperHeight - .074f),
                    .39f * s, Rand(.24f, .34f) * s, RGB(0x686d69));
            Boulder(p + dx * .89f, .49f * s, .48f * s, RGB(0x97938b));
            Boulder(p - dx * .78f, .36f * s, .28f * s, RGB(0xb2a081));
            Plant(p - dx * .67f + Vector3.back * (.28f * s), .56f * s);
            Plant(p + dx * .54f + Vector3.forward * (.39f * s), .75f * s);
        }

        internal void ClassBeds(float x, int side)
        {
            Rectangle(x, 13.5454f, 11.54f, 3.366f, .857f, .55f, .175f);
            Stack(x + side * 2.92f, .462f, 13.58f, 1.07f, side);
            Boulder(new Vector3(x - side * 3.65f, .462f, 13.36f), .76f, .87f, Pick(Stones));
        }

        internal void LowBed(float x, float z, float width, float depth, int side)
        {
            Rectangle(x, z, width + .22f, depth + .22f, .44f, .235f);
            if (depth < 2)
            {
                Stack(x - side * 1.72f, .33f, z, .72f, side);
                return;
            }
            if (depth > 8)
            {
                Stack(x, .33f, z - 1.95f, 1.02f, side);
                Boulder(new Vector3(x + side * .6f, .33f, z + 3.76f), .66f, .86f, Pick(Stones));
                return;
            }
            Stack(x - side * 1.22f, .33f, z + 1.54f, 1.19f, side);
            Stack(x + side * 1.37f, .33f, z - 1.51f, .88f, -side);
            Border(x - 2.36f, .33f, z - 1.75f, 7, 0xffcf72);
            Border(x + 2.26f, .33f, z - 1.88f, 7, 0xffedcf);
        }

        internal void Front(float x)
        {
            Rectangle(x, -49.2f, 53, 2.4f, .31f, .214f);
            var gaps = x < 0 ? new[] { -75f, -62.2f, -45.6f, -30.4f } : new[] { 25.5f, 39.5f, 55.7f, 64f };
            foreach (float at in gaps)
            {
                Stack(at, .33f, -49.47f, .84f);
                for (int k = 0; k < 6; k++)
                    Plant(new Vector3(at + Rand(-2.7f, 2.7f), .327f, -49.82f), Rand(.28f, .57f));
            }
        }

        internal void BesideCanteen()
        {
            Rectangle(-44.764f, -5.764f, 7.964f, 24.006f, 1.024f, .76f);
            Stack(-44.4f, .222f, 3.54f, 1.48f);
            Stack(-43.14f, .222f, -4.4f, 1.25f, -1);
            Stack(-45.81f, .222f, -12.18f, 1.56f, -1);
            Island(new Vector3(-44, 0, 9.99f), 1.61f);
            Border(-46.88f, .222f, -15.5f, 12, 0xffbc58);
            Border(-46.5f, .222f, -6.48f, 16, 0xfff3cc);
            Border(-42.45f, .222f, -14.6f, 10, 0xfff0bb);
            Border(-42.78f, .222f, -6.84f, 17, 0xffbd49);
            Border(-44.92f, .222f, -5.7f, 6, 0xffa698);
            Drift(-44.2f, .222f, -10.05f, 2.54f, 5.4f, 155, true);
            Drift(-44, .222f, -3.8f, 2.41f, 3.9f, 53);
        }

        internal void BehindCanteen()
        {
            // Leave the quest tree and conversation marks clear, including sets without that tree.
            foreach (float x in new[] { -70.6f, -59.6f })
            {
                Border(x - .87f, .33f, 28.1f, 15, 0xffb350);
                Border(x + .83f, .33f, 29.15f, 13, 0xfff5ce);
                Drift(x, .33f, 33.3f, 1.61f, 3.21f, 67);
            }
        }

        internal void East()
        {
            Rim(.833f, .82f, .188f,
                new Vector2(28.911f, -16.415f), new Vector2(37.31f, -16.415f),
                new Vector2(37.31f, 6.607f), new Vector2(28.988f, 6.607f),
                new Vector2(28.988f, -1.671f), new Vector2(30.734f, -1.671f),
                new Vector2(30.734f, -7.752f), new Vector2(28.911f, -7.752f));
            Stack(32.81f, .49f, .07f, 1.13f);
            Stack(33.64f, .49f, -7.46f, 1.39f, -1);
            Stack(31.57f, .49f, -13.76f, 1.06f);
            Border(34.82f, .49f, -13.14f, 8, 0xffcad2);
            Border(35.09f, .49f, -6.9f, 9, 0xffca55);
            Border(33.87f, .49f, -3.4f, 6, 0xffefab);
            Border(32.29f, .49f, -7.2f, 6, 0xffb870);
            Border(31.74f, .49f, 1.21f, 8, 0xfff1c5);
            Drift(33, .49f, 2.2f, 2.7f, 2.8f, 83);
            Drift(33, .49f, -12f, 2.7f, 2.8f, 96, true);
        }
    }
}
