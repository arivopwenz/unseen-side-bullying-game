using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace BullyingGame.EditorTools
{
    /// <summary>Penyusun mesh prosedural sekolah: lis berbidang miring, genteng, bubungan, lisplang, dan talang. Semua masukan dalam meter dunia.</summary>
    internal sealed class BangunanSekolahPembuat
    {
        private readonly List<Vector3> titik = new(), normal = new();
        private readonly List<Vector2> uv = new();
        private readonly List<Color32> rona = new();
        private readonly List<int> segi = new();
        /// <summary>Arah luar tembok; disimpan di UV (panjangnya 1 + jarak titik dari bidang tembok) supaya shader bisa menyembunyikan lis yang dilihat dari dalam tembok.</summary>
        internal Vector3 arahTembok;
        private Vector3 asalLis;
        internal bool Kosong => segi.Count == 0;

        internal int Titik(Vector3 p, Vector3 n, Vector2 u, Color c) { titik.Add(p); normal.Add(n.normalized); uv.Add(u); rona.Add(c.linear); return titik.Count - 1; }

        internal void Bidang(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, Color w)
        {
            var i = titik.Count;
            foreach (var p in new[] { a, b, c, d }) Titik(p, n, new Vector2(arahTembok.x, arahTembok.z) * (1 + Vector3.Dot(p - asalLis, arahTembok)), w);
            Segi4(i, i + 1, i + 2, i + 3, n);
        }

        internal void Segi4(int a, int b, int c, int d, Vector3 n)
        {
            var balik = Vector3.Dot(Vector3.Cross(titik[b] - titik[a], titik[c] - titik[a]) + Vector3.Cross(titik[c] - titik[a], titik[d] - titik[a]), n) < 0;
            segi.AddRange(balik ? new[] { a, c, b, a, d, c } : new[] { a, b, c, a, c, d });
        }

        /// <summary>Batang lis: memanjang sepanjang r, selebar u, menonjol sejauh t ke arah n, dengan sudut dipapas.</summary>
        internal void Lis(Vector3 o, Vector3 r, Vector3 u, Vector3 n, float panjang, float lebar, float tonjol, float papas, Color w)
        {
            if (panjang < .02f || lebar < .02f) return;
            asalLis = o; papas = Mathf.Min(papas, lebar * .45f, tonjol * .8f);
            var p = new[] { new Vector2(0, 0), new Vector2(0, tonjol - papas), new Vector2(papas, tonjol), new Vector2(lebar - papas, tonjol), new Vector2(lebar, tonjol - papas), new Vector2(lebar, 0) };
            Vector3 T(float x, Vector2 q) => o + r * x + u * q.x + n * q.y;
            for (var k = 0; k < 5; k++)
            {
                var d = p[k + 1] - p[k]; var arah = (u * -d.y + n * d.x).normalized;
                Bidang(T(0, p[k]), T(panjang, p[k]), T(panjang, p[k + 1]), T(0, p[k + 1]), arah, w);
            }
            foreach (var (x, s) in new[] { (0f, -1f), (panjang, 1f) })
            {
                Bidang(T(x, p[0]), T(x, p[1]), T(x, p[4]), T(x, p[5]), r * s, w); Bidang(T(x, p[1]), T(x, p[2]), T(x, p[3]), T(x, p[4]), r * s, w);
            }
        }

        /// <summary>Genteng satu potongan. Poligon cembung dalam (u sejajar tritisan, v ke atas lereng).</summary>
        internal void Genteng(Vector3 o, Vector3 U, Vector3 V, Vector3 N, List<Vector2> poli, float u0, float u1, float lebar, float tinggi, int baris, bool rinci, Color[] palet)
        {
            var ruas = rinci ? 5 : 2; const float lengkung = .058f, bibir = .072f, selip = .012f;
            (float, float) Batas(float v)
            {
                float a = float.MaxValue, b = float.MinValue;
                for (var i = 0; i < poli.Count; i++)
                {
                    var p = poli[i]; var q = poli[(i + 1) % poli.Count]; if (Mathf.Abs(p.y - q.y) < 1e-5f) continue;
                    var t = (v - p.y) / (q.y - p.y); if (t < -1e-4f || t > 1.0001f) continue;
                    var u = Mathf.Lerp(p.x, q.x, t); a = Mathf.Min(a, u); b = Mathf.Max(b, u);
                }
                return a > b ? (0, 0) : (a, b);
            }
            int k0 = Mathf.RoundToInt(u0 / lebar), k1 = Mathf.RoundToInt(u1 / lebar);
            var vMaks = poli.Max(p => p.y);
            for (var j = 0; j < baris; j++)
            {
                float vb = j * tinggi, va = (j + 1) * tinggi; var (la, lb) = Batas(Mathf.Clamp(vb, 1e-3f, vMaks - 1e-3f)); var (ha, hb) = Batas(Mathf.Clamp(va, 1e-3f, vMaks - 1e-3f));
                for (var k = k0; k < k1; k++)
                {
                    if ((k + 1) * lebar <= Mathf.Min(la, ha) || k * lebar >= Mathf.Max(lb, hb)) continue;
                    var acak = new System.Random(k * 7919 + j * 104729 + 13); var c = palet[acak.Next(palet.Length)] * (.93f + .14f * (float)acak.NextDouble()); var geser = new Vector2((float)acak.NextDouble(), (float)acak.NextDouble());
                    // Tepi bawah genteng sedikit tidak rata supaya barisannya terasa dipasang tangan.
                    var goyah = rinci ? ((float)acak.NextDouble() - .5f) * .014f : 0f; var mulai = titik.Count;
                    var bawah = vb - (j == 0 ? .07f : .03f) + goyah;
                    for (var s = 0; s <= ruas; s++)
                    {
                        var f = s / (float)ruas; var u = (k + f) * lebar; var fase = f * Mathf.PI * 2; var g = lengkung * (.5f - .5f * Mathf.Cos(fase)); var du = lengkung * .5f * Mathf.Sin(fase) * Mathf.PI * 2 / lebar;
                        var lembah = .70f + .30f * Mathf.Sin(f * Mathf.PI); var n = N - U * (rinci ? du : 0) + V * ((bibir - selip) / tinggi);
                        Vector3 P(float uu, float a, float b, float v, float t) => o + U * Mathf.Clamp(uu, a, b) + V * v + N * t;
                        Titik(P(u, la, lb, bawah, bibir + g), n, new Vector2(u, vb) + geser, c * lembah);
                        Titik(P(u, ha, hb, va, selip + g), n, new Vector2(u, va) + geser, c * (lembah * .62f));
                        if (!rinci) continue;
                        Titik(P(u, la, lb, bawah, bibir + g), -V + N * .25f, new Vector2(u, vb) + geser, c * (lembah * .85f));
                        Titik(P(u, la, lb, bawah + .008f, -.06f), -V, new Vector2(u, vb - .08f) + geser, c * .34f);
                    }
                    var lompat = rinci ? 4 : 2;
                    for (var s = 0; s < ruas; s++)
                    {
                        var i = mulai + s * lompat; Segi4(i, i + lompat, i + lompat + 1, i + 1, N);
                        if (rinci) Segi4(i + 2, i + lompat + 2, i + lompat + 3, i + 3, -V);
                    }
                }
            }
        }

        /// <summary>Bubungan: deretan genteng setengah silinder yang saling menindih dari a ke b.</summary>
        internal void Bubungan(Vector3 a, Vector3 b, float jari, Color[] palet)
        {
            var d = b - a; var L = d.magnitude; d /= L; var s = Vector3.Cross(Vector3.up, d).normalized; var at = Vector3.Cross(d, s).normalized; var n = Mathf.Max(1, Mathf.RoundToInt(L / .46f)); var l = L / n; var acak = new System.Random(Mathf.RoundToInt(L * 100));
            for (var k = 0; k < n; k++)
            {
                var c = palet[acak.Next(palet.Length)] * (.86f + .12f * (float)acak.NextDouble()); var g = (float)acak.NextDouble(); var i = titik.Count; const int R = 8;
                for (var q = 0; q <= R; q++)
                {
                    var t = Mathf.Lerp(-.12f, Mathf.PI + .12f, q / (float)R); var r = s * Mathf.Cos(t) + at * Mathf.Sin(t); var p0 = a + d * (k * l - .04f); var p1 = a + d * ((k + 1) * l);
                    Titik(p0 + r * (jari + .028f), r, new Vector2(q * .06f + g, k * l), c); Titik(p1 + r * jari, r, new Vector2(q * .06f + g, k * l + l), c * .72f);
                    Titik(p0 + r * (jari + .028f), -d, new Vector2(q * .06f + g, k * l), c * .8f); Titik(p0 + r * (jari - .02f), -d, new Vector2(q * .06f + g, k * l), c * .4f);
                }
                for (var q = 0; q < R; q++)
                {
                    var t = Mathf.PI * (q + .5f) / R; var r = s * Mathf.Cos(t) + at * Mathf.Sin(t); var o = i + q * 4;
                    Segi4(o, o + 4, o + 5, o + 1, r); Segi4(o + 2, o + 6, o + 7, o + 3, -d);
                }
            }
            foreach (var (p, arah) in new[] { (a, -d), (b, d) })
            {
                var i = titik.Count; Titik(p, arah, Vector2.zero, palet[0] * .7f);
                for (var q = 0; q <= 8; q++) { var t = Mathf.PI * q / 8; Titik(p + (s * Mathf.Cos(t) + at * Mathf.Sin(t)) * (jari + .01f), arah, new Vector2(q * .06f, 0), palet[0] * .8f); }
                for (var q = 0; q < 8; q++) Segi4(i, i + q + 1, i + q + 2, i + q + 2, arah);
            }
        }

        /// <summary>Talang setengah pipa di bawah tritisan; tampak luar dan dalam.</summary>
        internal void Talang(Vector3 a, Vector3 b, Vector3 luar, float jari, Color w)
        {
            const int R = 6; var d = (b - a).normalized;
            foreach (var (j, tanda) in new[] { (jari, 1f), (jari - .015f, -1f) })
            {
                var i = titik.Count;
                for (var q = 0; q <= R; q++)
                {
                    var t = Mathf.PI * q / R; var r = luar * Mathf.Cos(t) - Vector3.up * Mathf.Sin(t);
                    Titik(a + r * j, r * tanda, Vector2.zero, w * (tanda > 0 ? 1 : .6f)); Titik(b + r * j, r * tanda, Vector2.zero, w * (tanda > 0 ? 1 : .6f));
                }
                for (var q = 0; q < R; q++) { var t = Mathf.PI * (q + .5f) / R; Segi4(i + q * 2, i + q * 2 + 1, i + q * 2 + 3, i + q * 2 + 2, (luar * Mathf.Cos(t) - Vector3.up * Mathf.Sin(t)) * tanda); }
            }
            Bidang(a + luar * (jari - .015f), b + luar * (jari - .015f), b + luar * (jari + .012f), a + luar * (jari + .012f), Vector3.up, w);
        }

        /// <summary>Mesh hemat memori (20 bita per titik) dalam ruang lokal t; bila t kosong, relatif terhadap pusat.</summary>
        internal Mesh Jadi(string nama, Transform t, Vector3 pusat)
        {
            var m = new Mesh { name = nama, indexFormat = titik.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; var n = titik.Count;
            if (t != null)
            {
                var kebalikan = t.localToWorldMatrix.transpose;
                m.SetVertices(titik.ConvertAll(t.InverseTransformPoint)); m.SetNormals(normal.ConvertAll(q => kebalikan.MultiplyVector(q).normalized)); m.SetUVs(0, uv.ConvertAll(q => { var d = kebalikan.MultiplyVector(new Vector3(q.x, 0, q.y)); return q == Vector2.zero ? q : new Vector2(d.x, d.z).normalized * q.magnitude; })); m.SetColors(rona);
                m.SetTriangles(t.localToWorldMatrix.determinant < 0 ? segi.AsEnumerable().Reverse().ToList() : segi, 0); m.RecalculateBounds(); return m;
            }
            m.SetVertexBufferParams(n, new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float16, 4), new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4),
                new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float16, 2));
            var d = new byte[n * 20]; void H(int i, float v) { var h = Mathf.FloatToHalf(v); d[i] = (byte)h; d[i + 1] = (byte)(h >> 8); }
            for (var i = 0; i < n; i++)
            {
                var o = i * 20; var p = titik[i] - pusat; H(o, p.x); H(o + 2, p.y); H(o + 4, p.z); H(o + 6, 1);
                for (var k = 0; k < 3; k++) d[o + 8 + k] = (byte)(sbyte)Mathf.RoundToInt(normal[i][k] * 127);
                d[o + 12] = rona[i].r; d[o + 13] = rona[i].g; d[o + 14] = rona[i].b; d[o + 15] = 255; H(o + 16, uv[i].x % 32); H(o + 18, uv[i].y % 32);
            }
            m.SetVertexBufferData(d, 0, 0, d.Length); m.SetTriangles(segi, 0, false);
            // Unity tidak bisa menghitung batas dari posisi 16-bit, jadi dihitung dari titik aslinya.
            var b = new Bounds(titik[0] - pusat, Vector3.zero); foreach (var p in titik) b.Encapsulate(p - pusat); m.bounds = b; return m;
        }
    }
}
