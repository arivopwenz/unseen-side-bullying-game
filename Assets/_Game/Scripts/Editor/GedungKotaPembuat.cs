using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BullyingGame.EditorTools
{
    /// <summary>
    /// Menyusun mesh satu gedung kota. Titik asal ada di tengah garis depan pada permukaan tanah,
    /// bagian depan menghadap +Z, badan gedung memanjang ke -Z.
    /// </summary>
    internal sealed class GedungKotaPembuat
    {
        internal const int Plester = 0, Bata = 1, Batu = 2, Beton = 3, JendelaKlasik = 4, JendelaModern = 5, JendelaTirai = 6, KacaTirai = 7,
            Etalase = 8, RollingDoor = 11, Kanopi = 12, Papan = 13, Atap = 15;

        private readonly List<Vector3> titik = new List<Vector3>(), normal = new List<Vector3>(), uv = new List<Vector3>();
        private readonly List<Color> rona = new List<Color>();
        private readonly List<int> segi = new List<int>();
        private readonly System.Random acak;
        internal readonly bool rinci;

        internal GedungKotaPembuat(int benih, bool rinci) { acak = new System.Random(benih); this.rinci = rinci; }
        internal float R(float a, float b) => a + (b - a) * (float)acak.NextDouble();
        internal int RI(int a, int b) => acak.Next(a, b);

        internal Mesh Jadi(string nama)
        {
            var m = new Mesh { name = nama, indexFormat = titik.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            m.SetVertices(titik); m.SetNormals(normal); m.SetUVs(0, uv); m.SetColors(rona.ConvertAll(c => (Color32)c.linear)); m.SetTriangles(segi, 0); m.RecalculateBounds();
            // DistanceRenderCuller menyembunyikan objek berdiagonal di bawah 28 m pada jarak 75 m; gedung tidak boleh hilang secepat itu.
            var b = m.bounds; if (b.size.magnitude < 28.6f) { var t = Mathf.Sqrt(28.6f * 28.6f - b.size.x * b.size.x - b.size.z * b.size.z); m.bounds = new Bounds(new Vector3(b.center.x, b.min.y + t / 2, b.center.z), new Vector3(b.size.x, t, b.size.z)); }
            return m;
        }

        /// <summary>Segi empat a-b-c-d (kiri bawah, kanan bawah, kanan atas, kiri atas dilihat dari depan).</summary>
        internal void Bidang(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, int lapis, Color w, Rect u, float redupBawah = 1f)
        {
            // Kanan menurut orang yang melihat bidang tegak ini; bila terbalik, tekstur ikut dibalik supaya papan nama terbaca.
            if (Mathf.Abs(n.y) < .9f && Vector3.Dot(b - a, Vector3.Cross(Vector3.up, -n)) < 0) u = Rect.MinMaxRect(u.xMax, u.yMin, u.xMin, u.yMax);
            var i = titik.Count;
            titik.Add(a); titik.Add(b); titik.Add(c); titik.Add(d);
            for (var k = 0; k < 4; k++) { normal.Add(n); var q = w * (k < 2 ? redupBawah : 1f); q.a = 1; rona.Add(q); }
            uv.Add(new Vector3(u.xMin, u.yMin, lapis)); uv.Add(new Vector3(u.xMax, u.yMin, lapis)); uv.Add(new Vector3(u.xMax, u.yMax, lapis)); uv.Add(new Vector3(u.xMin, u.yMax, lapis));
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), n) > 0) segi.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            else segi.AddRange(new[] { i, i + 2, i + 1, i, i + 3, i + 2 });
        }

        /// <summary>Bidang dinding di sistem (kanan r, atas, normal n) dengan ubin tekstur berskala meter.</summary>
        internal void Dinding(Vector3 o, Vector3 r, Vector3 n, float x0, float x1, float y0, float y1, int lapis, Color w, float ubin = 3f, float redup = 1f)
        {
            if (x1 - x0 < .001f || y1 - y0 < .001f) return;
            Vector3 T(float x, float y) => o + r * x + Vector3.up * y;
            Bidang(T(x0, y0), T(x1, y0), T(x1, y1), T(x0, y1), n, lapis, w, Rect.MinMaxRect(x0 / ubin, y0 / ubin, x1 / ubin, y1 / ubin), redup);
        }

        internal void Kotak(Vector3 min, Vector3 maks, int lapis, Color w, float ubin = 3f, bool alas = true, int lapisAtas = -1)
        {
            var s = maks - min;
            Dinding(new Vector3(min.x, min.y, maks.z), Vector3.right, Vector3.forward, 0, s.x, 0, s.y, lapis, w, ubin);
            Dinding(new Vector3(maks.x, min.y, min.z), Vector3.left, Vector3.back, 0, s.x, 0, s.y, lapis, w, ubin);
            Dinding(new Vector3(maks.x, min.y, maks.z), Vector3.back, Vector3.right, 0, s.z, 0, s.y, lapis, w, ubin);
            Dinding(new Vector3(min.x, min.y, min.z), Vector3.forward, Vector3.left, 0, s.z, 0, s.y, lapis, w, ubin);
            Bidang(new Vector3(min.x, maks.y, maks.z), new Vector3(maks.x, maks.y, maks.z), new Vector3(maks.x, maks.y, min.z), new Vector3(min.x, maks.y, min.z), Vector3.up, lapisAtas < 0 ? lapis : lapisAtas, w, new Rect(0, 0, s.x / ubin, s.z / ubin));
            if (alas) Bidang(new Vector3(min.x, min.y, min.z), new Vector3(maks.x, min.y, min.z), new Vector3(maks.x, min.y, maks.z), new Vector3(min.x, min.y, maks.z), Vector3.down, lapis, w * .75f, new Rect(0, 0, s.x / ubin, s.z / ubin));
        }

        internal struct Muka
        {
            public Vector3 asal, kanan, normal; public float lebar, y0, tinggiLantai; public int lantai, kolom;
            public float lebarJendela, tinggiJendela, ambang; public int dinding, jendela; public Color warna, lis; public bool cekung, ambangTimbul; public float ubin;
        }

        /// <summary>Deretan jendela. Bila rinci dan cekung, jendela benar-benar masuk ke dinding.</summary>
        internal void Jendela(Muka m)
        {
            var ub = m.ubin > 0 ? m.ubin : 3f; var lk = m.lebar / m.kolom; var cekung = rinci && m.cekung; const float dalam = .22f;
            if (!cekung) Dinding(m.asal, m.kanan, m.normal, 0, m.lebar, m.y0, m.y0 + m.lantai * m.tinggiLantai, m.dinding, m.warna, ub, .93f);
            for (var f = 0; f < m.lantai; f++)
                for (var k = 0; k < m.kolom; k++)
                {
                    float cx = (k + .5f) * lk, x0 = cx - m.lebarJendela / 2, x1 = cx + m.lebarJendela / 2, yb = m.y0 + f * m.tinggiLantai, y0 = yb + m.ambang, y1 = y0 + m.tinggiJendela, ya = yb + m.tinggiLantai;
                    var o = m.asal + m.normal * (cekung ? -dalam : .03f);
                    var lapis = m.jendela == JendelaKlasik && acak.NextDouble() < .22 ? JendelaTirai : m.jendela;
                    var b = o + m.kanan * x0 + Vector3.up * y0; var kc = m.kanan * m.lebarJendela; var h = Vector3.up * m.tinggiJendela; var g = R(.92f, 1.06f);
                    Bidang(b, b + kc, b + kc + h, b + h, m.normal, lapis, new Color(g, g, g), new Rect(0, 0, 1, 1));
                    if (cekung)
                    {
                        Dinding(m.asal, m.kanan, m.normal, k * lk, x0, yb, ya, m.dinding, m.warna, ub); Dinding(m.asal, m.kanan, m.normal, x1, (k + 1) * lk, yb, ya, m.dinding, m.warna, ub);
                        Dinding(m.asal, m.kanan, m.normal, x0, x1, yb, y0, m.dinding, m.warna, ub); Dinding(m.asal, m.kanan, m.normal, x0, x1, y1, ya, m.dinding, m.warna, ub);
                        var luar = m.normal * dalam; var s = m.lis * .82f; var kecil = new Rect(0, 0, .1f, .5f);
                        Bidang(b, b + luar, b + luar + h, b + h, m.kanan, Plester, s, kecil); Bidang(b + kc + luar, b + kc, b + kc + h, b + kc + luar + h, -m.kanan, Plester, s, kecil);
                        Bidang(b + h + luar, b + h + kc + luar, b + h + kc, b + h, Vector3.down, Plester, s * .8f, kecil);
                    }
                    if (rinci && m.ambangTimbul)
                    {
                        Lis(m.asal, m.kanan, m.normal, x0 - .14f, x1 + .14f, y0 - .16f, y0, .20f, m.lis); Lis(m.asal, m.kanan, m.normal, x0 - .10f, x1 + .10f, y1, y1 + .20f, .10f, m.lis);
                    }
                }
        }

        /// <summary>Balok menonjol dari dinding (ambang, lis, kornis, balkon, papan).</summary>
        internal void Lis(Vector3 o, Vector3 r, Vector3 n, float x0, float x1, float y0, float y1, float tebal, Color w, int lapis = Plester)
        {
            var d = o + n * tebal; Dinding(d, r, n, x0, x1, y0, y1, lapis, w);
            Vector3 a = o + r * x0, b = o + r * x1, t = n * tebal; var u = new Rect(0, 0, 1, .1f);
            Bidang(a + Vector3.up * y1 + t, b + Vector3.up * y1 + t, b + Vector3.up * y1, a + Vector3.up * y1, Vector3.up, lapis, w, u);
            Bidang(a + Vector3.up * y0, b + Vector3.up * y0, b + Vector3.up * y0 + t, a + Vector3.up * y0 + t, Vector3.down, lapis, w * .7f, u);
            Bidang(a + Vector3.up * y0, a + Vector3.up * y0 + t, a + Vector3.up * y1 + t, a + Vector3.up * y1, -r, lapis, w * .9f, u);
            Bidang(b + Vector3.up * y0 + t, b + Vector3.up * y0, b + Vector3.up * y1, b + Vector3.up * y1 + t, r, lapis, w * .9f, u);
        }

        /// <summary>Lantai dasar toko: etalase, kanopi garis, dan papan nama per petak.</summary>
        internal void Toko(float lebar, float tinggi, int petak, Color tiang, Color[] kanopi, bool pakaiPapan, int mulai)
        {
            var o = new Vector3(-lebar / 2, 0, 0); Vector3 r = Vector3.right, n = Vector3.forward; var lp = lebar / petak; const float pilar = .45f, atas = 3.0f;
            Dinding(o, r, n, 0, lebar, atas, tinggi, Batu, tiang, 4f);
            for (var k = 0; k <= petak; k++) Lis(o, r, n, Mathf.Clamp(k * lp - pilar / 2, 0, lebar - pilar), Mathf.Clamp(k * lp + pilar / 2, pilar, lebar), 0, tinggi, .14f, tiang, Batu);
            for (var k = 0; k < petak; k++)
            {
                float x0 = k * lp + pilar / 2, x1 = (k + 1) * lp - pilar / 2; var id = mulai + k; var tutup = id % 7 == 5;
                Vector3 b = o + r * x0 + n * .02f, kc = r * (x1 - x0), h = Vector3.up * atas;
                Bidang(b, b + kc, b + kc + h, b + h, n, tutup ? RollingDoor : Etalase + id % 3, tutup ? new Color(.80f, .86f, .92f) : Color.white, new Rect(0, 0, 1, 1));
                var w = kanopi[id % kanopi.Length];
                // Kanopi miring dengan lidah di ujungnya.
                Vector3 p = o + r * (x0 - .1f), q = o + r * (x1 + .1f); float yt = atas + .15f, yb = atas - .45f, d = 1.45f; var u = new Rect(0, 0, Mathf.Max(1, Mathf.Round((x1 - x0) / 3.2f)), 1);
                Vector3 pa = p + Vector3.up * yt, qa = q + Vector3.up * yt, pb = p + Vector3.up * yb + n * d, qb = q + Vector3.up * yb + n * d; var nk = new Vector3(0, d, yt - yb).normalized;
                Bidang(pb, qb, qa, pa, nk, Kanopi, w, u); Bidang(pb - nk * .03f, qb - nk * .03f, qa - nk * .03f, pa - nk * .03f, -nk, Kanopi, w * .6f, u);
                Bidang(pb + Vector3.down * .28f, qb + Vector3.down * .28f, qb, pb, n, Kanopi, w, u); Bidang(pb + Vector3.down * .28f - n * .02f, qb + Vector3.down * .28f - n * .02f, qb - n * .02f, pb - n * .02f, -n, Kanopi, w * .6f, u);
                if (!pakaiPapan) continue;
                var s = id % 8; float lb = Mathf.Min(x1 - x0 - .2f, 4.6f), tp = Mathf.Min(lb / 4f, tinggi - atas - .32f), cx = (x0 + x1) / 2, y0 = atas + .26f; lb = tp * 4f;
                Lis(o, r, n, cx - lb / 2 - .06f, cx + lb / 2 + .06f, y0 - .06f, y0 + tp + .06f, .20f, new Color(.30f, .24f, .22f));
                b = o + r * (cx - lb / 2) + Vector3.up * y0 + n * .215f; kc = r * lb; h = Vector3.up * tp;
                Bidang(b, b + kc, b + kc + h, b + h, n, Papan + s / 4, Color.white, new Rect(.004f, 1 - (s % 4 + 1) * .25f + .003f, .992f, .244f));
            }
        }

        /// <summary>Kornis bertingkat keliling depan dan samping, dengan gigi kecil bila rinci.</summary>
        internal void Kornis(float lebar, float dalam, float y, float tinggi, float menonjol, Color w)
        {
            for (var k = 0; k < 3; k++)
            {
                float t = menonjol * (k + 1) / 3f, a = y + tinggi * k / 3f, b = y + tinggi * (k + 1) / 3f; var s = Mathf.Min(t, .16f);
                Kotak(new Vector3(-lebar / 2 - s, a, -dalam - s), new Vector3(lebar / 2 + s, b, t), Plester, w * (1f - .05f * (2 - k)));
            }
            if (!rinci) return;
            for (var x = -lebar / 2 + .3f; x < lebar / 2 - .3f; x += .85f) Kotak(new Vector3(x, y - .28f, 0), new Vector3(x + .34f, y, menonjol * .55f), Plester, w * .92f);
        }

        /// <summary>Atap datar dengan tembok tepi dan perlengkapan: tandon air, AC, ruang tangga.</summary>
        internal void AtapDatar(float lebar, float dalam, float y, Color w, bool tandon)
        {
            const float t = .28f; var h = .9f; float x0 = -lebar / 2, x1 = lebar / 2;
            Bidang(new Vector3(x0, y, 0), new Vector3(x1, y, 0), new Vector3(x1, y, -dalam), new Vector3(x0, y, -dalam), Vector3.up, Atap, new Color(.80f, .82f, .86f), new Rect(0, 0, lebar / 4, dalam / 4));
            Kotak(new Vector3(x0, y, -t), new Vector3(x1, y + h, 0), Plester, w, 3, false); Kotak(new Vector3(x0, y, -dalam), new Vector3(x1, y + h, -dalam + t), Plester, w, 3, false);
            Kotak(new Vector3(x0, y, -dalam + t), new Vector3(x0 + t, y + h, -t), Plester, w, 3, false); Kotak(new Vector3(x1 - t, y, -dalam + t), new Vector3(x1, y + h, -t), Plester, w, 3, false);
            var gx = R(x0 + 1.4f, x0 + lebar * .4f); Kotak(new Vector3(gx, y, -dalam + 1.2f), new Vector3(gx + 3f, y + 2.5f, -dalam + 4.2f), Plester, w * .95f, 3, false);
            for (var i = 0; i < 3; i++) { float ax = R(x0 + 1f, x1 - 2.2f), az = -R(1.4f, dalam * .5f); Kotak(new Vector3(ax, y, az - .8f), new Vector3(ax + 1.2f, y + .9f, az), Beton, new Color(.86f, .90f, .93f), 2, false); }
            if (tandon) Tabung(new Vector3(R(0, x1 - 2.2f), y + 1.3f, -dalam * R(.4f, .6f)), 1.15f, 2.1f, new Color(.95f, .55f, .25f), true);
        }

        internal void Tabung(Vector3 dasar, float jari, float tinggi, Color w, bool kaki, float jariAtas = -1)
        {
            if (jariAtas < 0) jariAtas = jari; var sisi = rinci ? 14 : 8;
            for (var i = 0; i < sisi; i++)
            {
                float a = i * Mathf.PI * 2 / sisi, b = (i + 1) * Mathf.PI * 2 / sisi; Vector3 p = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)), q = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)), t = Vector3.up * tinggi, n = (p + q).normalized;
                Bidang(dasar + p * jari, dasar + q * jari, dasar + q * jariAtas + t, dasar + p * jariAtas + t, n, Plester, w, new Rect(0, 0, .2f, .6f));
                if (jariAtas > .05f) Bidang(dasar + t + p * jariAtas, dasar + t + q * jariAtas, dasar + t + Vector3.up * jari * .35f, dasar + t + Vector3.up * jari * .35f, (n + Vector3.up * 2).normalized, Plester, w * .92f, new Rect(0, 0, .2f, .2f));
            }
            if (kaki) for (var i = 0; i < 4; i++) { var c = dasar + new Vector3(i % 2 == 0 ? -.75f : .75f, 0, i < 2 ? -.75f : .75f); Kotak(new Vector3(c.x - .08f, dasar.y - 1.3f, c.z - .08f), new Vector3(c.x + .08f, dasar.y, c.z + .08f), Plester, new Color(.35f, .38f, .42f), 3, false); }
        }

        /// <summary>Balok kaca tirai untuk menara; satu ubin tekstur = 4 lantai.</summary>
        internal void Kaca(Vector3 pusat, float lebar, float dalam, float y0, float y1, Color w, float sirip, Color wsirip, float ubin = 13f)
        {
            var min = new Vector3(pusat.x - lebar / 2, y0, pusat.z - dalam / 2); var maks = new Vector3(pusat.x + lebar / 2, y1, pusat.z + dalam / 2);
            Kotak(min, maks, KacaTirai, w, ubin, false, Atap); if (sirip <= 0) return;
            for (var i = 0; i <= Mathf.RoundToInt(lebar / sirip); i++) { var x = Mathf.Lerp(min.x, maks.x, i / Mathf.Round(lebar / sirip)); foreach (var z in new[] { min.z, maks.z }) Kotak(new Vector3(x - .22f, y0, z - .3f), new Vector3(x + .22f, y1 + .8f, z + .3f), Plester, wsirip, 6, false); }
            for (var i = 1; i < Mathf.RoundToInt(dalam / sirip); i++) { var z = Mathf.Lerp(min.z, maks.z, i / Mathf.Round(dalam / sirip)); foreach (var x in new[] { min.x, maks.x }) Kotak(new Vector3(x - .3f, y0, z - .22f), new Vector3(x + .3f, y1 + .8f, z + .22f), Plester, wsirip, 6, false); }
        }

        internal void Balkon(Vector3 o, float x0, float x1, float y, Color lantai, Color pagar)
        {
            Vector3 r = Vector3.right, n = Vector3.forward; Lis(o, r, n, x0, x1, y - .16f, y, 1.0f, lantai);
            Lis(o + n * .94f, r, n, x0, x1, y + .92f, y + 1.0f, .06f, pagar);
            if (!rinci) { Lis(o + n * .95f, r, n, x0, x1, y + .05f, y + .92f, .03f, pagar); return; }
            for (var x = x0 + .04f; x < x1; x += .24f) Lis(o + n * .95f, r, n, x, x + .05f, y, y + .92f, .04f, pagar);
            foreach (var x in new[] { x0, x1 - .05f }) Lis(o, r, n, x, x + .05f, y + .1f, y + .95f, .98f, pagar);
        }

        internal void Pelataran(float lebar) => Kotak(new Vector3(-lebar / 2, -.4f, -.5f), new Vector3(lebar / 2, .13f, 2.6f), Batu, new Color(.88f, .84f, .78f), 4f, false);

        internal void Samping(float lebar, float dalam, float y0, float lt, int lantai, int dinding, Color warna, int jendela, Color lis)
        {
            foreach (var s in new[] { -1f, 1f })
                Jendela(new Muka { asal = new Vector3(s * lebar / 2, 0, s > 0 ? 0 : -dalam), kanan = s > 0 ? Vector3.back : Vector3.forward, normal = Vector3.right * s, lebar = dalam, y0 = y0, tinggiLantai = lt, lantai = lantai, kolom = 4, lebarJendela = 1.35f, tinggiJendela = lt * .52f, ambang = lt * .26f, dinding = dinding, jendela = jendela, warna = warna, lis = lis });
            Jendela(new Muka { asal = new Vector3(lebar / 2, 0, -dalam), kanan = Vector3.left, normal = Vector3.back, lebar = lebar, y0 = y0, tinggiLantai = lt, lantai = lantai, kolom = Mathf.Max(3, Mathf.RoundToInt(lebar / 3.4f)), lebarJendela = 1.35f, tinggiJendela = lt * .52f, ambang = lt * .26f, dinding = dinding, jendela = jendela, warna = warna, lis = lis });
            if (y0 <= 0) return;
            Dinding(new Vector3(lebar / 2, 0, 0), Vector3.back, Vector3.right, 0, dalam, 0, y0, Batu, warna * .9f, 4); Dinding(new Vector3(-lebar / 2, 0, -dalam), Vector3.forward, Vector3.left, 0, dalam, 0, y0, Batu, warna * .9f, 4);
            Dinding(new Vector3(lebar / 2, 0, -dalam), Vector3.left, Vector3.back, 0, lebar, 0, y0, Batu, warna * .9f, 4);
        }
    }
}
