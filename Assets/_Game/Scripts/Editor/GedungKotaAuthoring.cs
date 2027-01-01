using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using static BullyingGame.EditorTools.GedungKotaPembuat;

namespace BullyingGame.EditorTools
{
    /// <summary>
    /// Membuat aset gedung kota lalu mengganti rumah kecil di petak Perumahan_Sekitar dengan ruko dan gedung,
    /// ditambah gedung tinggi di belakangnya sebagai cakrawala. Aman dijalankan berulang.
    /// </summary>
    public static class GedungKotaAuthoring
    {
        private const string Akar = "Assets/_Game/Art/Environment/GedungKota/", Tekstur = Akar + "Tekstur/GedungKota_Lapis.png", Mat = Akar + "Material/GedungKota.mat";
        private const string AreaSekolah = "Assets/_Game/Prefabs/Environment/AreaSekolah.prefab", LuarSekolah = "Assets/_Game/Prefabs/Environment/Outer_Environment.prefab";
        private const string NamaPetak = "Perumahan_Sekitar", NamaCakrawala = "Cakrawala_Kota";
        private const float Depan = 8.5f, DepanRuko = 2f;

        private static Color C(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out var c); return c; }
        private static readonly Color Gading = C("FFF3DC"), Putih = C("FFFFFF"), Merah = C("E23B2E"), Jingga = C("FF8A24"), Hijau = C("2FA36B"), Biru = C("2F86D6"), Kuning = C("FFC02E"), Ungu = C("9A4FCB");

        // ================= Jenis gedung =================
        private sealed class Jenis { public string nama; public float lebar, dalam, tinggi; public bool jauh; public Action<GedungKotaPembuat> buat; }

        private struct Rancang
        {
            public float lebar, dalam, dasar, lt; public int lantai, kolom, petak, mulai, dinding, jendela; public Color warna, warna2, lis, tiang; public Color[] kanopi; public bool balkon, pilaster, tandon, kornis; public int belah;
        }

        private static Jenis G(string nama, Rancang r) => new Jenis { nama = nama, lebar = r.lebar, dalam = r.dalam, tinggi = r.dasar + r.lantai * r.lt + 1.6f, buat = p => Bangun(p, r) };

        private static void Bangun(GedungKotaPembuat p, Rancang r)
        {
            float w = r.lebar, atas = r.dasar + r.lantai * r.lt; var o = new Vector3(-w / 2, 0, 0); Vector3 kanan = Vector3.right, n = Vector3.forward; var belah = Mathf.Max(1, r.belah);
            p.Pelataran(w + .1f); p.Toko(w, r.dasar, r.petak, r.tiang, r.kanopi, true, r.mulai);
            p.Samping(w, r.dalam, r.dasar, r.lt, r.lantai, r.dinding, r.warna, r.jendela, r.lis);
            for (var b = 0; b < belah; b++)
            {
                float lb = w / belah, lk = lb / r.kolom; var modern = r.jendela == JendelaModern;
                p.Jendela(new Muka
                {
                    asal = o + kanan * (b * lb), kanan = kanan, normal = n, lebar = lb, y0 = r.dasar, tinggiLantai = r.lt, lantai = r.lantai, kolom = r.kolom, lebarJendela = modern ? Mathf.Min(2.1f, lk * .72f) : Mathf.Min(1.5f, lk * .58f),
                    tinggiJendela = r.lt * (r.balkon ? .64f : .56f), ambang = r.lt * (r.balkon ? .08f : .22f), dinding = r.dinding, jendela = r.jendela, warna = b % 2 == 0 ? r.warna : r.warna2, lis = r.lis, cekung = true, ambangTimbul = !r.balkon,
                });
                if (r.balkon) for (var f = 0; f < r.lantai; f++) for (var k = 0; k < r.kolom; k++) if ((k + f) % 2 == 0 || r.kolom < 3) p.Balkon(o + kanan * (b * lb), k * lk + .25f, (k + 1) * lk - .25f, r.dasar + f * r.lt + r.lt * .06f, r.lis, C("3B4652"));
                if (belah > 1 && b > 0) p.Lis(o, kanan, n, b * lb - .16f, b * lb + .16f, r.dasar, atas + .9f, .16f, r.lis);
                if (belah > 1 && p.rinci) for (var f = 0; f < r.lantai; f++) { var x = b * lb + lb * .5f - .42f; var y = r.dasar + f * r.lt + .08f; if ((f + b) % 2 == 0) p.Lis(o, kanan, n, x, x + .84f, y - .02f, y + .52f, .34f, C("EEF3F5"), Beton); }
            }
            if (r.pilaster) for (var k = 0; k <= r.kolom; k += k + 2 > r.kolom && k < r.kolom ? r.kolom - k : 2) { var x = Mathf.Clamp(w / r.kolom * k - .3f, 0, w - .6f); p.Lis(o, kanan, n, x, x + .6f, r.dasar, atas, .16f, r.lis * .98f); }
            p.Lis(o, kanan, n, 0, w, r.dasar - .18f, r.dasar + .16f, .30f, r.lis);
            if (r.kornis) { p.Kornis(w, r.dalam, atas, .75f, .62f, r.lis); p.AtapDatar(w, r.dalam, atas + .78f, r.warna, r.tandon); }
            else { p.Lis(o, kanan, n, 0, w, atas - .1f, atas + .18f, .22f, r.lis); p.AtapDatar(w, r.dalam, atas, belah > 1 ? r.lis : r.warna, r.tandon); }
        }

        /// <summary>Gedung bertingkat gaya art deco: badan mengecil ke atas.</summary>
        private static Jenis Tingkat(string nama, float w, float d, Color dinding, Color lis, int lapis, int jendela, int[] lantai, float susut, bool puncak, bool jauh)
        {
            const float lt = 3.3f; var tinggi = 4.6f + lantai.Sum() * lt + lantai.Length * .6f;
            return new Jenis
            {
                nama = nama, lebar = w, dalam = d, tinggi = tinggi, jauh = jauh, buat = p =>
                {
                    float y = 4.6f, lw = w, ld = d; p.Pelataran(w + .1f); p.Toko(w, 4.6f, Mathf.RoundToInt(w / 4.5f), lis, new[] { Merah, Jingga }, false, 1);
                    for (var i = 0; i < lantai.Length; i++)
                    {
                        var geser = new Vector3(0, 0, -(d - ld) / 2); var h = lantai[i] * lt; var kol = Mathf.Max(3, Mathf.RoundToInt(lw / 3.1f)); var kols = Mathf.Max(2, Mathf.RoundToInt(ld / 3.1f));
                        if (i == 0) foreach (var s in new[] { -1f, 1f }) p.Dinding(new Vector3(s * w / 2, 0, s > 0 ? 0 : -d), s > 0 ? Vector3.back : Vector3.forward, Vector3.right * s, 0, d, 0, y, Batu, lis * .9f, 4);
                        if (i == 0) p.Dinding(new Vector3(w / 2, 0, -d), Vector3.left, Vector3.back, 0, w, 0, y, Batu, lis * .9f, 4);
                        foreach (var m in new[] { (new Vector3(-lw / 2, 0, 0), Vector3.right, Vector3.forward, lw, kol), (new Vector3(lw / 2, 0, -ld), Vector3.left, Vector3.back, lw, kol), (new Vector3(lw / 2, 0, 0), Vector3.back, Vector3.right, ld, kols), (new Vector3(-lw / 2, 0, -ld), Vector3.forward, Vector3.left, ld, kols) })
                        {
                            p.Jendela(new Muka { asal = m.Item1 + geser, kanan = m.Item2, normal = m.Item3, lebar = m.Item4, y0 = y, tinggiLantai = lt, lantai = lantai[i], kolom = m.Item5, lebarJendela = 1.45f, tinggiJendela = 1.95f, ambang = .7f, dinding = lapis, jendela = jendela, warna = dinding, lis = lis });
                            for (var k = 0; k <= m.Item5; k++) { var x = Mathf.Clamp(m.Item4 / m.Item5 * k - .28f, 0, m.Item4 - .56f); p.Lis(m.Item1 + geser, m.Item2, m.Item3, x, x + .56f, y, y + h + (k % 2 == 0 ? .9f : .3f), .22f, k % 2 == 0 ? lis : dinding, k % 2 == 0 ? Plester : lapis); }
                        }
                        y += h; float za = geser.z; p.Kotak(new Vector3(-lw / 2 - .25f, y, za - ld - .25f), new Vector3(lw / 2 + .25f, y + .6f, za + .25f), Plester, lis, 3, true, Atap); y += .6f; lw *= susut; ld *= susut;
                    }
                    var c = new Vector3(0, y, -d / 2); p.Kotak(new Vector3(-lw * .3f, y, c.z - ld * .3f), new Vector3(lw * .3f, y + 3.2f, c.z + ld * .3f), lapis, dinding);
                    if (puncak) { p.Kotak(new Vector3(-lw * .2f, y + 3.2f, c.z - ld * .2f), new Vector3(lw * .2f, y + 7f, c.z + ld * .2f), Plester, lis); p.Tabung(c + Vector3.up * 7f, lw * .13f, 6f, lis, false, .3f); p.Tabung(c + Vector3.up * 13f, .28f, 11f, C("C9D3DC"), false, .06f); }
                    else p.Tabung(c + Vector3.up * 3.2f + Vector3.right * lw * .12f, .1f, 5f, C("5A6570"), false, .04f);
                },
            };
        }

        /// <summary>Menara kaca bertingkat.</summary>
        private static Jenis Kaca(string nama, float w, float d, Color kaca, Color sirip, float[] ruas, float susut, float jarak, bool jauh) => new Jenis
        {
            nama = nama, lebar = w, dalam = d, tinggi = ruas.Sum() + 5, jauh = jauh, buat = p =>
            {
                p.Pelataran(w + .1f); var c = new Vector3(0, 0, -d / 2); p.Kotak(new Vector3(-w / 2, 0, -d), new Vector3(w / 2, 5, 0), Batu, C("E9EDF2"), 4, false, Atap);
                p.Toko(w, 5f, Mathf.RoundToInt(w / 5f), C("E9EDF2"), new[] { Biru, C("35B4C8") }, false, 1);
                float y = 5, lw = w, ld = d;
                for (var i = 0; i < ruas.Length; i++) { p.Kaca(c, lw - .7f, ld - .7f, y, y + ruas[i], kaca * (1f - .05f * i), jarak, sirip); y += ruas[i]; lw *= susut; ld *= susut; }
                p.Kotak(new Vector3(-lw * .32f, y, c.z - ld * .32f), new Vector3(lw * .32f, y + 3f, c.z + ld * .32f), Beton, C("DCE5EC")); p.Tabung(c + Vector3.up * (y + 3f), .16f, jauh ? 14f : 6f, C("C9D3DC"), false, .05f);
            },
        };

        private static Jenis[] Daftar() => new[]
        {
            // Deretan depan, selebar petak 16 m.
            G("Gedung_Bata_Merah", new Rancang { lebar = 15.8f, dalam = 14, dasar = 4.4f, lt = 3.3f, lantai = 3, kolom = 5, petak = 3, mulai = 0, dinding = Bata, jendela = JendelaKlasik, warna = C("F06A4E"), lis = Gading, tiang = C("F4DFC0"), kanopi = new[] { Merah, Jingga }, kornis = true, tandon = true }),
            G("Gedung_Krem_Klasik", new Rancang { lebar = 15.8f, dalam = 14, dasar = 4.6f, lt = 3.4f, lantai = 3, kolom = 6, petak = 3, mulai = 3, dinding = Plester, jendela = JendelaKlasik, warna = C("FFE3A8"), lis = Putih, tiang = C("FFF0D2"), kanopi = new[] { Merah, Hijau }, kornis = true, pilaster = true }),
            G("Gedung_Apartemen_Peach", new Rancang { lebar = 15.8f, dalam = 14, dasar = 4.2f, lt = 3.2f, lantai = 3, kolom = 4, petak = 3, mulai = 6, dinding = Plester, jendela = JendelaModern, warna = C("FFB48A"), lis = Putih, tiang = C("FFE9D6"), kanopi = new[] { Biru, Kuning }, balkon = true, tandon = true }),
            G("Gedung_Bata_Kuning", new Rancang { lebar = 15.8f, dalam = 14, dasar = 4.4f, lt = 3.3f, lantai = 2, kolom = 5, petak = 3, mulai = 1, dinding = Bata, jendela = JendelaKlasik, warna = C("FFC064"), lis = Gading, tiang = C("8E5A3C"), kanopi = new[] { Hijau, Jingga }, kornis = true, tandon = true }),
            G("Gedung_Modern_Biru", new Rancang { lebar = 15.8f, dalam = 14, dasar = 4.4f, lt = 3.3f, lantai = 3, kolom = 5, petak = 3, mulai = 4, dinding = Beton, jendela = JendelaModern, warna = C("A9DDF2"), lis = Putih, tiang = C("E8F3F8"), kanopi = new[] { Biru, Merah }, pilaster = true }),
            G("Gedung_Apartemen_Mint", new Rancang { lebar = 15.8f, dalam = 14, dasar = 4.2f, lt = 3.2f, lantai = 3, kolom = 4, petak = 3, mulai = 2, dinding = Plester, jendela = JendelaModern, warna = C("A8E4C4"), lis = Putih, tiang = C("EAF8EF"), kanopi = new[] { Jingga, Ungu }, balkon = true, tandon = true }),
            // Ruko dua petak.
            G("Ruko_Krem_Merah", new Rancang { lebar = 10.9f, dalam = 13, dasar = 4.1f, lt = 3.2f, lantai = 2, kolom = 2, petak = 2, belah = 2, mulai = 0, dinding = Plester, jendela = JendelaKlasik, warna = C("FFE0A0"), warna2 = C("F58A6C"), lis = Putih, tiang = C("FFF0D8"), kanopi = new[] { Merah, Hijau }, tandon = true }),
            G("Ruko_Biru_Kuning", new Rancang { lebar = 10.9f, dalam = 13, dasar = 4.1f, lt = 3.2f, lantai = 3, kolom = 2, petak = 2, belah = 2, mulai = 2, dinding = Plester, jendela = JendelaModern, warna = C("9AD4F0"), warna2 = C("FFD463"), lis = Putih, tiang = C("F3F7FA"), kanopi = new[] { Jingga, Biru } }),
            G("Ruko_Mint_Bata", new Rancang { lebar = 10.9f, dalam = 13, dasar = 4.1f, lt = 3.2f, lantai = 2, kolom = 2, petak = 2, belah = 2, mulai = 6, dinding = Bata, jendela = JendelaKlasik, warna = C("F2785A"), warna2 = C("B8E8CC"), lis = Gading, tiang = C("F6E6CB"), kanopi = new[] { Kuning, Merah }, tandon = true }),
            G("Ruko_Pink_Putih", new Rancang { lebar = 10.9f, dalam = 13, dasar = 4.1f, lt = 3.2f, lantai = 3, kolom = 2, petak = 2, belah = 2, mulai = 3, dinding = Plester, jendela = JendelaKlasik, warna = C("FFB3C4"), warna2 = C("FFF4E2"), lis = Putih, tiang = C("FFF1F0"), kanopi = new[] { Ungu, Jingga }, tandon = true }),
            // Baris kedua, lebih tinggi.
            Tingkat("Gedung_Tinggi_Merah", 17.6f, 14, C("EE6248"), Gading, Bata, JendelaKlasik, new[] { 5, 2, 1 }, .74f, false, false),
            Tingkat("Gedung_Tinggi_Krem", 17.6f, 14, C("FFDFA6"), Putih, Plester, JendelaKlasik, new[] { 6, 1 }, .78f, false, false),
            Tingkat("Gedung_Tinggi_Cokelat", 17.6f, 14, C("D98A5B"), C("FFE9CC"), Bata, JendelaKlasik, new[] { 4, 2 }, .76f, false, false),
            Kaca("Gedung_Kantor_Kaca", 17.6f, 14, C("BFE6FF"), Putih, new[] { 23f }, .8f, 4.2f, false),
            // Cakrawala.
            Kaca("Menara_Kaca_Biru", 26, 24, C("9FD4FF"), C("F2F8FF"), new[] { 48f, 20f }, .74f, 5f, true),
            Kaca("Menara_Kaca_Toska", 24, 24, C("A8F0F0"), C("E4F7F8"), new[] { 34f, 24f, 16f }, .78f, 6f, true),
            Kaca("Menara_Kaca_Tua", 22, 22, C("7FB2F0"), C("BFD8F5"), new[] { 58f }, .8f, 3.6f, true),
            Tingkat("Menara_Merah", 24, 22, C("EE6248"), C("FFD9B0"), Bata, JendelaKlasik, new[] { 9, 4, 3 }, .74f, true, true),
            Tingkat("Menara_Puncak", 32, 30, C("F2E6D2"), Putih, Plester, JendelaModern, new[] { 7, 12, 4, 2 }, .72f, true, true),
        };

        // ================= Aset =================
        [MenuItem("Unseen Side/Gedung Kota/1 Buat aset gedung")]
        public static void BuatAset()
        {
            foreach (var f in new[] { "Material", "Mesh", "Prefab" }) if (!AssetDatabase.IsValidFolder(Akar + f)) AssetDatabase.CreateFolder(Akar.TrimEnd('/'), f);
            var imp = (TextureImporter)AssetImporter.GetAtPath(Tekstur); var set = new TextureImporterSettings(); imp.ReadTextureSettings(set);
            if (set.textureShape != TextureImporterShape.Texture2DArray || set.flipbookColumns != 4)
            {
                set.textureShape = TextureImporterShape.Texture2DArray; set.flipbookColumns = 4; set.flipbookRows = 4; set.sRGBTexture = true; set.mipmapEnabled = true; set.wrapMode = TextureWrapMode.Repeat; set.filterMode = FilterMode.Trilinear; set.aniso = 8; set.alphaSource = TextureImporterAlphaSource.FromInput; set.alphaIsTransparency = false; set.npotScale = TextureImporterNPOTScale.None;
                imp.SetTextureSettings(set); imp.textureCompression = TextureImporterCompression.CompressedHQ; imp.SaveAndReimport();
            }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(Mat); if (mat == null) { mat = new Material(Shader.Find("UnseenSide/Gedung Kota")) { name = "GedungKota" }; AssetDatabase.CreateAsset(mat, Mat); }
            mat.SetTexture("_Lapis", AssetDatabase.LoadAssetAtPath<Texture2DArray>(Tekstur)); mat.enableInstancing = true; EditorUtility.SetDirty(mat);
            var benih = 40; foreach (var j in Daftar()) BuatPrefab(j, benih++, mat); AssetDatabase.SaveAssets();
        }

        private static Mesh Simpan(Mesh m, string path)
        {
            var lama = AssetDatabase.LoadAssetAtPath<Mesh>(path); m.UploadMeshData(false); if (lama == null) { AssetDatabase.CreateAsset(m, path); return m; }
            EditorUtility.CopySerialized(m, lama); UnityEngine.Object.DestroyImmediate(m); return lama;
        }

        private static void BuatPrefab(Jenis j, int benih, Material mat)
        {
            var akar = new GameObject(j.nama);
            try
            {
                var lods = new List<LOD>();
                for (var l = 0; l < (j.jauh ? 1 : 2); l++)
                {
                    var p = new GedungKotaPembuat(benih, l == 0 && !j.jauh); j.buat(p);
                    var g = new GameObject("LOD" + l); g.transform.SetParent(akar.transform, false); g.AddComponent<MeshFilter>().sharedMesh = Simpan(p.Jadi(j.nama + "_LOD" + l), Akar + "Mesh/" + j.nama + "_LOD" + l + ".asset");
                    var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = j.jauh ? ShadowCastingMode.Off : ShadowCastingMode.On; lods.Add(new LOD(l == 0 && !j.jauh ? .24f : .004f, new Renderer[] { r }));
                }
                if (!j.jauh) { var lg = akar.AddComponent<LODGroup>(); lg.SetLODs(lods.ToArray()); lg.localReferencePoint = new Vector3(0, j.tinggi / 2, -j.dalam / 2); lg.size = Mathf.Max(j.tinggi, j.lebar); }
                var bc = akar.AddComponent<BoxCollider>(); bc.center = new Vector3(0, j.tinggi / 2, -j.dalam / 2); bc.size = new Vector3(j.lebar, j.tinggi, j.dalam);
                PrefabUtility.SaveAsPrefabAsset(akar, Akar + "Prefab/" + j.nama + ".prefab");
            }
            finally { UnityEngine.Object.DestroyImmediate(akar); }
        }

        // ================= Pemasangan =================
        private static readonly string[] BarisDepan = { "Gedung_Bata_Merah", "Gedung_Krem_Klasik", "Gedung_Apartemen_Mint", "Gedung_Bata_Kuning", "Gedung_Modern_Biru", "Gedung_Apartemen_Peach" };
        private static readonly string[] BarisRuko = { "Ruko_Krem_Merah", "Ruko_Biru_Kuning", "Ruko_Mint_Bata", "Ruko_Pink_Putih" };
        private static readonly string[] BarisBelakang = { "Gedung_Tinggi_Krem", "Gedung_Kantor_Kaca", "Gedung_Tinggi_Merah", "Gedung_Tinggi_Cokelat" };

        private static GameObject Pf(string n) => AssetDatabase.LoadAssetAtPath<GameObject>(Akar + "Prefab/" + n + ".prefab") ?? throw new FileNotFoundException(n);
        private static bool Milik(GameObject g) { var s = PrefabUtility.GetCorrespondingObjectFromSource(g); return s != null && AssetDatabase.GetAssetPath(s).StartsWith(Akar); }

        private struct Alas { public Vector2 c, x, z; public float hx, hz; }
        private static Alas AlasDari(Transform t, float lebar, float dalam)
        {
            var c = t.TransformPoint(new Vector3(0, 0, -dalam / 2)); Vector3 x = t.right, z = t.forward;
            return new Alas { c = new Vector2(c.x, c.z), x = new Vector2(x.x, x.z).normalized, z = new Vector2(z.x, z.z).normalized, hx = lebar / 2 - .05f, hz = dalam / 2 - .05f };
        }
        private static bool Tindih(Alas a, Alas b)
        {
            var d = b.c - a.c; foreach (var s in new[] { a.x, a.z, b.x, b.z })
                if (Mathf.Abs(Vector2.Dot(d, s)) > a.hx * Mathf.Abs(Vector2.Dot(a.x, s)) + a.hz * Mathf.Abs(Vector2.Dot(a.z, s)) + b.hx * Mathf.Abs(Vector2.Dot(b.x, s)) + b.hz * Mathf.Abs(Vector2.Dot(b.z, s))) return false;
            return true;
        }

        private static GameObject Pasang(string nama, Transform induk, Vector3 lokal, float putar, List<Alas> isi)
        {
            var g = (GameObject)PrefabUtility.InstantiatePrefab(Pf(nama), induk); g.transform.localPosition = lokal; g.transform.localRotation = Quaternion.Euler(0, putar, 0);
            var bc = g.GetComponent<BoxCollider>(); var a = AlasDari(g.transform, bc.size.x, bc.size.z); if (isi.Any(b => Tindih(a, b))) { UnityEngine.Object.DestroyImmediate(g); return null; }
            isi.Add(a); return g;
        }

        private static int Ganti(IEnumerable<GameObject> akar, StringBuilder log)
        {
            var kelompok = akar.SelectMany(a => a.GetComponentsInChildren<Transform>(true)).Where(t => t.name.StartsWith(NamaPetak)).ToList(); var isi = new List<Alas>(); var jumlah = 0; var urut = 0;
            foreach (var lama in akar.SelectMany(a => a.GetComponentsInChildren<Transform>(true)).Where(t => t.name == NamaCakrawala).ToList()) UnityEngine.Object.DestroyImmediate(lama.gameObject);
            var petak = kelompok.SelectMany((k, i) => k.Cast<Transform>().Where(l => l.name.StartsWith("Ruko_") || l.name.StartsWith("Rumah_")).Select(l => (l, i))).Where(x => x.l.childCount > 0).ToList();
            foreach (var (l, _) in petak)
            {
                foreach (var a in l.Cast<Transform>().ToList()) UnityEngine.Object.DestroyImmediate(a.gameObject);
                foreach (var c in l.GetComponents<Component>().Where(c => !(c is Transform)).ToList()) UnityEngine.Object.DestroyImmediate(c);
            }
            int Kelas(string n) => n.StartsWith("Ruko_") ? 0 : n.Contains("Baris2") ? 2 : n.Contains("(") ? 1 : 0;
            foreach (var (l, i) in petak.OrderBy(x => Kelas(x.l.name)))
            {
                var angka = int.Parse(System.Text.RegularExpressions.Regex.Match(l.name, @"_(\d+)").Groups[1].Value);
                GameObject g; var ruko = l.name.StartsWith("Ruko_"); var baris2 = l.name.Contains("Baris2"); var z = ruko ? DepanRuko : Depan;
                if (ruko) g = Pasang(BarisRuko[(angka + i) % 4], l, new Vector3(0, 0, z), 0, isi);
                else if (baris2) g = Pasang(BarisBelakang[(angka + i) % 4], l, new Vector3(0, 0, z), 0, isi);
                else g = Pasang(BarisDepan[(angka + i * 2 + (l.name.Contains("(") ? 3 : 0)) % 6], l, new Vector3(0, 0, z), 0, isi);
                if (g == null) g = Pasang(BarisRuko[urut++ % 4], l, new Vector3(0, 0, z), 0, isi);
                if (g == null) log.AppendLine("  petak dibiarkan kosong karena sempit: " + l.name + " " + l.position); else jumlah++;
            }

            // Cakrawala: gedung tinggi di belakang deretan dan di ujung jalan.
            foreach (var induk in kelompok.Select(k => k.parent != null && k.parent.name.StartsWith("Perumahan utama") ? k.parent.parent : k.parent).Distinct().ToList())
            {
                if (induk == null) continue; var w = new GameObject(NamaCakrawala); w.transform.SetParent(induk, false); w.transform.SetAsLastSibling(); var luar = kelompok.Any(k => k.parent != null && k.parent.name.StartsWith("Perumahan utama") && k.parent.parent == induk);
                foreach (var t in luar ? CakrawalaLuar() : CakrawalaSekolah())
                {
                    var g = Pasang(t.nama, w.transform, Vector3.zero, 0, new List<Alas>()); g.transform.SetPositionAndRotation(new Vector3(t.x, 0, t.z), Quaternion.Euler(0, t.putar, 0));
                    var bc = g.GetComponent<BoxCollider>(); var a = AlasDari(g.transform, bc.size.x, bc.size.z); if (isi.Any(b => Tindih(a, b))) { log.AppendLine("  cakrawala dilewati: " + t); UnityEngine.Object.DestroyImmediate(g); continue; }
                    isi.Add(a); jumlah++;
                }
            }
            return jumlah;
        }

        private static readonly string[] Tinggi = { "Menara_Kaca_Biru", "Menara_Merah", "Menara_Kaca_Toska", "Menara_Kaca_Tua" };

        private static IEnumerable<(string nama, float x, float z, float putar)> CakrawalaSekolah()
        {
            var n = 0;
            foreach (var x in new[] { -128f, -82f, -34f, 14f, 62f, 112f }) yield return (Tinggi[n % 4], x, n % 2 == 0 ? -134f : -146f, n++ * 0f); // belakang deretan selatan
            foreach (var x in new[] { -96f, -48f, 2f, 50f, 98f }) yield return (Tinggi[n % 4], x, n % 2 == 0 ? 112f : 124f, 180f + n++ * 0f); // belakang sekolah
            foreach (var s in new[] { -1f, 1f })
            {
                yield return (Tinggi[n++ % 4], s * 128f, 12f, s * -90f); yield return (Tinggi[n++ % 4], s * 132f, 58f, s * -90f);
                for (var i = 0; i < 3; i++) yield return (s > 0 ? BarisDepan[i] : BarisDepan[i + 3], s * (124f + i * 16f), -38.5f, 180); // sisi utara ujung jalan
                yield return (s > 0 ? "Menara_Kaca_Biru" : "Menara_Kaca_Toska", s * 180f, -38.5f, 180); yield return ("Menara_Merah", s * 166f, -84f, 0); yield return (s > 0 ? "Menara_Kaca_Tua" : "Menara_Kaca_Biru", s * 196f, -84f, 0); yield return ("Menara_Puncak", s * 214f, -40f, 180);
            }
        }

        private static IEnumerable<(string nama, float x, float z, float putar)> CakrawalaLuar()
        {
            var n = 0;
            // Sambungan deretan depan di kedua ujung jalan supaya tidak ada lahan kosong.
            for (var i = 0; i < 6; i++) { yield return (BarisDepan[(i * 5 + 4) % 6], 41f - i * 16f, -108.3f, 0); yield return (BarisDepan[(i * 5 + 1) % 6], 41f - i * 16f, -64f, 180); }
            for (var i = 0; i < 8; i++) { yield return (BarisDepan[(i + 3) % 6], 1038.1f + i * 16f, -106.8f, 0); if (i > 0) yield return (BarisDepan[i % 6], 1038.7f + i * 16f, -62.5f, 180); }
            for (var x = 60f; x < 1170f; x += 52f)
            {
                if (x > 325f && x < 440f) continue;
                yield return (Tinggi[n % 4], x, n % 2 == 0 ? -166f : -178f, 0); yield return (Tinggi[(n + 2) % 4], x + 22f, n % 2 == 0 ? 8f : -2f, 180); n++;
            }
            yield return ("Menara_Puncak", 1232f, -87f, -90); yield return ("Menara_Kaca_Biru", 1218f, -40f, -90); yield return ("Menara_Kaca_Tua", 1218f, -130f, -90);
            yield return ("Menara_Puncak", -78f, -108f, 90); yield return ("Menara_Kaca_Toska", -74f, -62f, 90); yield return ("Menara_Kaca_Biru", 4f, -150f, 0); yield return ("Menara_Merah", 0f, -24f, 180); yield return ("Menara_Merah", 352f, -232f, 90); yield return ("Menara_Kaca_Biru", 412f, -236f, -90); yield return ("Menara_Kaca_Tua", 352f, 72f, 90); yield return ("Menara_Kaca_Toska", 412f, 72f, -90);
        }

        public static string TerapkanPrefab(string path)
        {
            var log = new StringBuilder(); var root = PrefabUtility.LoadPrefabContents(path);
            try { log.AppendLine(Path.GetFileName(path) + ": " + Ganti(new[] { root }, log) + " gedung"); PrefabUtility.SaveAsPrefabAsset(root, path); }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            return log.ToString();
        }

        /// <summary>Hanya untuk scene yang menyimpan salinan rumahnya sendiri, bukan instance prefab.</summary>
        public static string TerapkanScene(string path)
        {
            var log = new StringBuilder(); var sc = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var salinan = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).Where(t => t.name.StartsWith(NamaPetak) && !PrefabUtility.IsPartOfPrefabInstance(t)).Select(t => t.parent != null ? t.parent.gameObject : t.gameObject).Distinct().ToList();
            log.AppendLine(Path.GetFileName(path) + ": " + Ganti(salinan, log) + " gedung"); EditorSceneManager.MarkSceneDirty(sc); EditorSceneManager.SaveScene(sc); return log.ToString();
        }

        /// <summary>
        /// Scene yang memuat AreaSekolah dan Outer_Environment sekaligus: gedung yang saling bertumpuk atau masuk ke halaman sekolah
        /// dinonaktifkan. Urutan prioritas: petak AreaSekolah, petak jalan luar, cakrawala AreaSekolah, cakrawala jalan luar.
        /// </summary>
        public static string RapikanScene(string path)
        {
            var log = new StringBuilder(); var sc = EditorSceneManager.OpenScene(path, OpenSceneMode.Single); var isi = new List<Alas>(); var mati = 0;
            var semua = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<BoxCollider>(true)).Select(b => b.gameObject).Where(g => { var a = PrefabUtility.GetCorrespondingObjectFromOriginalSource(g); return a != null && AssetDatabase.GetAssetPath(a).StartsWith(Akar); }).ToList();
            foreach (var g in semua) if (!g.activeSelf) { g.SetActive(true); }
            string Asal(GameObject g) => AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(PrefabUtility.GetOutermostPrefabInstanceRoot(g)));
            int Urutan(GameObject g) => (g.transform.parent.name == NamaCakrawala ? 2 : 0) + (Asal(g) == LuarSekolah ? 1 : 0);
            semua = semua.Where(g => g.activeInHierarchy).ToList();
            foreach (var r in semua.Select(PrefabUtility.GetOutermostPrefabInstanceRoot).Distinct().Where(r => AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(r)) == AreaSekolah))
            {
                var c = r.transform.TransformPoint(new Vector3(0, 0, 3)); isi.Add(new Alas { c = new Vector2(c.x, c.z), x = Vector2.right, z = Vector2.up, hx = 80, hz = 50 });
            }
            foreach (var g in semua.OrderBy(Urutan))
            {
                var bc = g.GetComponent<BoxCollider>(); var a = AlasDari(g.transform, bc.size.x, bc.size.z);
                if (isi.Any(b => Tindih(a, b))) { g.SetActive(false); mati++; } else isi.Add(a);
            }
            log.AppendLine(Path.GetFileName(path) + ": " + semua.Count + " gedung, " + mati + " dinonaktifkan karena bertumpuk"); EditorSceneManager.MarkSceneDirty(sc); EditorSceneManager.SaveScene(sc); return log.ToString();
        }

        [MenuItem("Unseen Side/Gedung Kota/2 Ganti rumah di prefab lingkungan")]
        public static void GantiPrefab() => Debug.Log(TerapkanPrefab(AreaSekolah) + TerapkanPrefab(LuarSekolah));
    }
}
