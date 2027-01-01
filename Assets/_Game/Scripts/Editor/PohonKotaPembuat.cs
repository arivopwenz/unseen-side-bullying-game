using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BullyingGame.EditorTools
{
    /// <summary>Menyusun mesh satu pohon: batang, dahan, gumpal tajuk, dan kartu daun/bunga.</summary>
    internal sealed class PohonKotaPembuat
    {
        internal enum Sel { Daun, Bugenvil, Kelopak, Isi }

        internal sealed class Jenis
        {
            public string nama;
            public int benih;
            public float tinggi;            // dipakai untuk bobot ayunan
            public float ukuranKartu;
            public Color bawah, atas;       // rona daun
            public Color[] bunga;           // kosong = pohon hijau
            public Sel selBunga;
            public Func<float, float> peluangBunga = y => 0f; // masukan: normal.y
            public Color batang = new Color(0.50f, 0.36f, 0.25f);
            public Action<PohonKotaPembuat> susun;
            public Color[] gugur;           // rona partikel & guguran
        }

        private struct Gumpal { public Vector3 pusat, jari; public int warna; }

        private readonly List<Vector3> titik = new List<Vector3>(), normal = new List<Vector3>();
        private readonly List<Color> rona = new List<Color>();
        private readonly List<Vector2> uv = new List<Vector2>();
        private readonly List<Vector4> angin = new List<Vector4>();
        private readonly List<int> tajuk = new List<int>(), kulit = new List<int>();
        private readonly List<Gumpal> gumpal = new List<Gumpal>();
        private readonly Jenis j;
        private readonly int lod;
        private readonly System.Random acak;
        private System.Random acakDahan;

        private PohonKotaPembuat(Jenis jenis, int tingkat)
        {
            j = jenis; lod = tingkat;
            acak = new System.Random(jenis.benih * 31 + tingkat);
            acakDahan = new System.Random(jenis.benih); // bentuk dahan sama di semua LOD
        }

        internal static Mesh Buat(Jenis jenis, int tingkat)
        {
            var p = new PohonKotaPembuat(jenis, tingkat);
            jenis.susun(p);
            p.IsiTajuk();
            var m = new Mesh { name = jenis.nama + "_LOD" + tingkat, indexFormat = IndexFormat.UInt16 };
            m.SetVertices(p.titik); m.SetNormals(p.normal); m.SetColors(p.rona.ConvertAll(c => { var l = c.linear; l.a = c.a; return l; })); // shader memakai ruang linear
            m.SetUVs(0, p.uv); m.SetUVs(1, p.angin);
            m.subMeshCount = 2;
            m.SetTriangles(p.tajuk, 0); m.SetTriangles(p.kulit, 1);
            m.RecalculateBounds();
            var b = m.bounds; b.Expand(1.2f); m.bounds = b; // ruang untuk ayunan angin
            return m;
        }

        // ---------- Alat susun ----------
        internal float R(float a, float b) => a + (b - a) * (float)acakDahan.NextDouble();
        private float K(float a, float b) => a + (b - a) * (float)acak.NextDouble();
        internal static Vector3 Keliling(float derajat, float r, float y)
        {
            var a = derajat * Mathf.Deg2Rad; return new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
        }
        internal void Gumpalkan(Vector3 pusat, Vector3 jari, int warna = 0) => gumpal.Add(new Gumpal { pusat = pusat, jari = jari, warna = warna });

        private float Ayun(float y) => Mathf.Pow(Mathf.Clamp01(y / j.tinggi), 1.7f);

        internal void Batang(Vector3 a, Vector3 kendali, Vector3 b, float ra, float rb, bool akar = false)
        {
            if (lod == 2 && ra < 0.14f) return;
            int ruas = lod == 0 ? (akar ? 9 : 6) : lod == 1 ? 4 : 3, sisi = lod == 0 ? (akar ? 12 : 7) : lod == 1 ? 6 : 4;
            var mulai = titik.Count; var panjang = 0f; var lalu = a;
            for (var i = 0; i <= ruas; i++)
            {
                var t = i / (float)ruas; if (akar) t = Mathf.Pow(t, 1.5f);
                var u = 1 - t;
                var p = u * u * a + 2 * u * t * kendali + t * t * b;
                var arah = (2 * u * (kendali - a) + 2 * t * (b - kendali)).normalized;
                var x = Vector3.Cross(arah, Mathf.Abs(arah.z) > 0.9f ? Vector3.right : Vector3.forward).normalized;
                var z = Vector3.Cross(arah, x);
                panjang += (p - lalu).magnitude; lalu = p;
                var r = Mathf.Lerp(ra, rb, Mathf.Pow(t, 0.8f));
                for (var s = 0; s <= sisi; s++)
                {
                    var q = s / (float)sisi * Mathf.PI * 2f;
                    // Pangkal melebar bergelombang seperti banir akar.
                    var banir = akar ? 1f + Mathf.Exp(-Mathf.Max(0, p.y + 0.15f) * 2.1f) * (0.65f + 0.28f * Mathf.Sin(q * 5f + j.benih)) : 1f;
                    var n = Mathf.Cos(q) * x + Mathf.Sin(q) * z;
                    titik.Add(p + n * (r * banir)); normal.Add(n);
                    var redup = Mathf.Lerp(0.80f, 1.06f, Mathf.Clamp01(p.y / 2.5f)) * Mathf.Lerp(1f, 0.86f, Mathf.Clamp01(p.y / j.tinggi));
                    var c = j.batang * redup; c.a = 0.9f; rona.Add(c);
                    uv.Add(new Vector2(s / (float)sisi * Mathf.Max(1, Mathf.Round(ra * 4f)), panjang * 0.36f));
                    angin.Add(new Vector4(Ayun(p.y), 0, 0, 0));
                }
            }
            for (var i = 0; i < ruas; i++)
                for (var s = 0; s < sisi; s++)
                {
                    int v = mulai + i * (sisi + 1) + s, w = v + sisi + 1;
                    kulit.Add(v); kulit.Add(v + 1); kulit.Add(w); kulit.Add(v + 1); kulit.Add(w + 1); kulit.Add(w);
                }
        }

        // ---------- Tajuk ----------
        private static Rect Petak(Sel s) => new Rect(((int)s % 2) * 0.5f, (int)s < 2 ? 0.5f : 0f, 0.5f, 0.5f);

        private void IsiTajuk()
        {
            if (gumpal.Count == 0) return;
            var min = float.MaxValue; var maks = float.MinValue; var tengah = Vector3.zero;
            foreach (var g in gumpal)
            {
                min = Mathf.Min(min, g.pusat.y - g.jari.y); maks = Mathf.Max(maks, g.pusat.y + g.jari.y); tengah += g.pusat;
            }
            tengah /= gumpal.Count; tengah.y = Mathf.Lerp(min, maks, 0.35f);
            var skala = new[] { 1f, 1.55f, 2.3f }[lod]; var rapat = new[] { 2.5f, 2.0f, 1.7f }[lod];

            foreach (var g in gumpal)
            {
                if (Mathf.Min(g.jari.x, g.jari.y) > 0.5f) Inti(g, min, maks, tengah); // untaian kecil cukup kartu
                var ukuran = Mathf.Min(j.ukuranKartu * skala, Mathf.Max(g.jari.x, g.jari.z) * 1.7f);
                float ab = Mathf.Pow(g.jari.x * g.jari.y, 1.6f), bc = Mathf.Pow(g.jari.y * g.jari.z, 1.6f), ac = Mathf.Pow(g.jari.x * g.jari.z, 1.6f);
                var luas = 4f * Mathf.PI * Mathf.Pow((ab + bc + ac) / 3f, 1f / 1.6f);
                var n = Mathf.Max(4, Mathf.RoundToInt(luas * rapat / (ukuran * ukuran)));
                for (var i = 0; i < n; i++)
                {
                    var y = 1f - 2f * (i + 0.5f) / n; var r = Mathf.Sqrt(1 - y * y); var th = i * 2.39996f + K(-0.3f, 0.3f);
                    var arah = new Vector3(Mathf.Cos(th) * r, y, Mathf.Sin(th) * r);
                    var p = g.pusat + Vector3.Scale(arah, g.jari) * K(0.84f, 1.04f);
                    if (Terkubur(p, g)) continue;
                    var keluar = new Vector3(arah.x / g.jari.x, arah.y / g.jari.y, arah.z / g.jari.z).normalized;
                    Kartu(p, keluar, tengah, ukuran * K(0.8f, 1.15f), g.warna, min, maks);
                }
            }
        }

        private bool Terkubur(Vector3 p, Gumpal milik)
        {
            foreach (var g in gumpal)
            {
                if (g.pusat == milik.pusat) continue;
                var d = p - g.pusat; d = new Vector3(d.x / g.jari.x, d.y / g.jari.y, d.z / g.jari.z);
                if (d.sqrMagnitude < 0.55f) return true;
            }
            return false;
        }

        private Color Warna(bool bunga, int warna, float h, float ny)
        {
            var c = bunga ? j.bunga[warna % j.bunga.Length] : Color.Lerp(j.bawah, j.atas, Mathf.Clamp01(h * 0.75f + ny * 0.3f));
            Color.RGBToHSV(c, out var hh, out var s, out var v);
            c = Color.HSVToRGB(Mathf.Repeat(hh + K(-0.014f, 0.014f), 1f), Mathf.Clamp01(s * K(0.93f, 1.05f)), Mathf.Clamp01(v * K(0.92f, 1.06f)));
            c.a = Mathf.Clamp01(0.42f + 0.38f * h + 0.28f * ny);
            return c;
        }

        private void Kartu(Vector3 p, Vector3 keluar, Vector3 tengah, float ukuran, int warna, float min, float maks)
        {
            var bunga = j.bunga != null && j.bunga.Length > 0 && K(0, 1) < j.peluangBunga(keluar.y);
            // Daun di sela bunga lebih kecil dan masuk ke dalam, supaya bunganya yang menonjol.
            if (!bunga && j.bunga != null && j.peluangBunga(keluar.y) > 0.5f) { ukuran *= 0.78f; p -= keluar * (ukuran * 0.12f); }
            var hadap = (keluar + new Vector3(K(-1, 1), K(-0.6f, 0.8f), K(-1, 1)) * 0.5f).normalized;
            var x = Vector3.Cross(hadap, Mathf.Abs(hadap.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
            var y = Vector3.Cross(x, hadap);
            var putar = K(0, 6.283f); var x2 = x * Mathf.Cos(putar) + y * Mathf.Sin(putar); y = Vector3.Cross(x2, hadap); x = x2;
            var h = Mathf.InverseLerp(min, maks, p.y);
            var c = Warna(bunga, warna, h, keluar.y);
            var petak = Petak(bunga ? j.selBunga : Sel.Daun);
            var fase = K(0, 1); var mulai = titik.Count; var lembut = (keluar * 0.6f + (p - tengah).normalized * 0.6f + Vector3.up * 0.12f).normalized;
            for (var i = 0; i < 4; i++)
            {
                float u = (i & 1) == 0 ? -1 : 1, v = i < 2 ? -1 : 1;
                var o = (x * u + y * v) * (ukuran * 0.5f);
                // Sudut kartu ditekuk ke dalam supaya gugusan membulat.
                titik.Add(p + o - hadap * (ukuran * 0.10f));
                normal.Add((lembut + o / ukuran * 0.28f).normalized);
                rona.Add(c);
                uv.Add(new Vector2(petak.x + petak.width * (u * 0.496f + 0.5f), petak.y + petak.height * (v * 0.496f + 0.5f)));
                angin.Add(new Vector4(Ayun(p.y), fase, (0.6f + 0.4f * v) * Mathf.Min(1.4f, ukuran), bunga ? 1f : 0.8f));
            }
            tajuk.Add(mulai); tajuk.Add(mulai + 2); tajuk.Add(mulai + 1); tajuk.Add(mulai + 1); tajuk.Add(mulai + 2); tajuk.Add(mulai + 3);
        }

        /// <summary>Inti gumpal yang padat dan gelap, supaya tajuk tidak tembus pandang.</summary>
        private void Inti(Gumpal g, float min, float maks, Vector3 tengah)
        {
            int lin = lod == 0 ? 6 : 4, buj = lod == 0 ? 9 : 6; const float isi = 0.80f;
            var petak = Petak(Sel.Isi); var bunga = j.bunga != null && j.bunga.Length > 0 && j.peluangBunga(0.3f) > 0.5f;
            Vector3 T(int a, int b)
            {
                float v = a / (float)lin * Mathf.PI, u = (b % buj) / (float)buj * Mathf.PI * 2f;
                return new Vector3(Mathf.Sin(v) * Mathf.Cos(u), Mathf.Cos(v), Mathf.Sin(v) * Mathf.Sin(u));
            }
            for (var a = 0; a < lin; a++)
                for (var b = 0; b < buj; b++)
                {
                    var mulai = titik.Count; float ox = K(0, 0.55f), oy = K(0, 0.55f);
                    for (var i = 0; i < 4; i++)
                    {
                        var d = T(a + i / 2, b + (i & 1)); var p = g.pusat + Vector3.Scale(d, g.jari) * isi;
                        titik.Add(p); normal.Add((d + (p - tengah).normalized * 0.5f).normalized);
                        var h = Mathf.InverseLerp(min, maks, p.y);
                        var c = bunga ? Color.Lerp(j.bunga[g.warna % j.bunga.Length], j.bawah, 0.25f) : Color.Lerp(j.bawah, j.atas, h * 0.6f);
                        c *= 0.80f; c.a = Mathf.Clamp01(0.22f + 0.4f * h + 0.2f * d.y); rona.Add(c);
                        uv.Add(new Vector2(petak.x + petak.width * (0.02f + ox + (i & 1) * 0.4f), petak.y + petak.height * (0.02f + oy + (i / 2) * 0.4f)));
                        angin.Add(new Vector4(Ayun(p.y), 0, 0, 0.3f));
                    }
                    tajuk.Add(mulai); tajuk.Add(mulai + 1); tajuk.Add(mulai + 2); tajuk.Add(mulai + 1); tajuk.Add(mulai + 3); tajuk.Add(mulai + 2);
                }
        }
    }
}
