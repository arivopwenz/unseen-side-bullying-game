using System.Collections.Generic;
using System.Linq;
using BullyingGame.Sekolah;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace BullyingGame.EditorTools
{
    /// <summary>Memasang material PBR dan geometri prosedural pada bangunan sekolah. Aman dijalankan berulang.</summary>
    public static class BangunanSekolahAuthoring
    {
        private const string Akar = "Assets/_Game/Art/Environment/BangunanSekolah/";
        private const string WadahJalur = Akar + "MeshSekolah.asset";
        private const string Prefab = "Assets/_Game/Prefabs/Environment/AreaSekolah.prefab";
        private const string Tanda = "DS_";
        private static Color C(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }
        private static readonly Color[] Terakota = { C("D9653B"), C("C9552F"), C("E07A48"), C("B94A2B"), C("D06A42"), C("C25F3C"), C("DB7043"), C("AE4A30") };
        private static readonly Color Gading = C("F6EFE2"), BiruTua = C("3F5878"), KakiTembok = C("7C8CA3");

        private static readonly Dictionary<string, Mesh> sudah = new();
        private static KumpulanMeshSekolah wadah;
        private static Dictionary<string, Mesh> isiWadah;
        private static bool paksa;

        // ---------- Material ----------
        [MenuItem("Unseen Side/Bangunan Sekolah/1 Buat material")]
        public static void BuatMaterial()
        {
            foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { Akar + "Tekstur" }))
            {
                var p = AssetDatabase.GUIDToAssetPath(g); var i = (TextureImporter)AssetImporter.GetAtPath(p); var normal = p.EndsWith("_Normal.png");
                i.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default; i.sRGBTexture = p.EndsWith("_Warna.png"); i.wrapMode = TextureWrapMode.Repeat; i.anisoLevel = 8; i.mipmapEnabled = true; i.maxTextureSize = 2048;
                i.textureCompression = TextureImporterCompression.CompressedHQ; if (EditorUtility.IsDirty(i)) i.SaveAndReimport();
            }
            const string m = "Assets/_Game/Materials/", pr = "Assets/_Game/Art/Prototype/";
            var t = Ubah(m + "tembok.mat", "Plester", 3f, C("FFF1D6"), 1.1f); t.SetFloat("_Pita", 1); t.SetColor("_WarnaBawah", C("86ABDB")); t.SetColor("_WarnaLis", Gading); t.SetVector("_TinggiPita", new Vector4(.24f, 1.49f, 1.62f, 0));
            Ubah(m + "tembok-tinggi.mat", "Plester", 3f, C("FFF1D6"), 1.1f);
            Ubah(pr + "Entry_Cream_Plaster.mat", "Plester", 3f, C("FFF1D6"), 1.1f);
            Ubah(pr + "Entry_Ivory_Stone.mat", "Beton", 2f, C("F4ECDD"));
            Ubah(pr + "Entry_Slate_Trim.mat", "Beton", 2f, C("6F8FBB"));
            MaterialLantai();
            Ubah(m + "Penyangga.mat", "Beton", 2f, C("FFFAF0")); Ubah(m + "beton-bawah-tiang.mat", "Beton", 2f, C("86ABDB")); Ubah(m + "beton-taman.mat", "Beton", 2f, C("E9E2D5"));
            Ubah(m + "Gapura/Lis_Beton_Putih.mat", "Beton", 2f, C("F4ECDD")); Ubah(m + "Kanstin_Putih.mat", "Beton", 2f, C("F1ECE2")); Ubah(m + "Kanstin_Hitam.mat", "Beton", 2f, C("3A3D44"));
            Ubah(m + "Plafon.mat", "Plester", 3f, C("FFFEFA"), .4f).SetFloat("_Nat", 1.2f);
            foreach (var p in new[] { m + "Materials/Pafing.mat", m + "Trotoar_Paving.mat", m + "Trotoar_Paving_Samping.mat" }) { var q = Ubah(p, "Paving", 3.2f, C("F7F1E8"), 1f, 1.1f); q.SetFloat("_Relief", .022f); q.SetFloat("_Belang", .6f); }
            foreach (var p in new[] { m + "Materials/Genteng.mat", m + "Materials/Genteng Atas.mat", pr + "Entry_Terracotta_Roof.mat", pr + "Toilet_Terracotta_Roof_Tile.mat", pr + "Toilet_Porch_Roof_Tile.mat" }) { var q = Ubah(p, "TanahLiat", 1.5f, C("A8472B")); q.SetFloat("_BawahPutih", 1); q.SetColor("_WarnaLis", Gading); }
            var g1 = Ubah(Akar + "Material/Genteng_Sekolah.mat", "TanahLiat", 1.2f, Color.white, 1f, 1.1f); g1.SetFloat("_PakaiUV", 1); g1.SetFloat("_PakaiRona", 1); g1.SetFloat("_Kusam", 0); g1.SetFloat("_Belang", .7f);
            var l = Ubah(Akar + "Material/Lis_Sekolah.mat", "Beton", 2f, Color.white, .8f, 1.2f); l.SetFloat("_PakaiRona", 1); l.SetFloat("_SatuSisi", 1); l.SetFloat("_Kusam", .2f);
            AssetDatabase.SaveAssets();
        }

        internal static Material MaterialLantai()
        {
            // The original slabs remain visible at risers and in the narrow tile joints.
            var grout = Ubah("Assets/_Game/Materials/Lantai.mat", "Beton", 2f, C("B4AA99"), .45f, .8f);
            var entry = Ubah("Assets/_Game/Art/Prototype/Entry_Stone_Floor.mat", "Beton", 2f, C("B4AA99"), .45f, .8f);
            var tile = Ubah(Akar + "Material/Teraso_Sekolah.mat", "Teraso", 2.56f, Color.white, .78f, 1.12f);
            tile.SetFloat("_PakaiUV", 1);
            tile.SetFloat("_PakaiRona", 1);
            tile.SetFloat("_Kusam", 0);
            tile.SetFloat("_Belang", .35f);
            foreach (var m in new[] { grout, entry, tile }) AssetDatabase.SaveAssetIfDirty(m);
            return tile;
        }

        private static Material Ubah(string jalur, string set, float ubin, Color warna, float normal = 1f, float halus = 1f)
        {
            var sh = AssetDatabase.LoadAssetAtPath<Shader>(Akar + "BangunanSekolah.shader"); var m = AssetDatabase.LoadAssetAtPath<Material>(jalur);
            if (m == null) { System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(jalur)); m = new Material(sh); AssetDatabase.CreateAsset(m, jalur); }
            m.shader = sh; m.renderQueue = -1;
            foreach (var j in new[] { "Warna", "Normal", "Masker" }) m.SetTexture("_" + j, AssetDatabase.LoadAssetAtPath<Texture2D>(Akar + "Tekstur/" + set + "_" + j + ".png"));
            m.SetColor("_BaseColor", warna); m.SetFloat("_Ubin", ubin); m.SetFloat("_KuatNormal", normal); m.SetFloat("_Halus", halus); m.SetFloat("_Relief", 0); m.SetFloat("_Nat", 0); m.SetFloat("_Kusam", .35f); m.SetFloat("_Belang", .2f); m.SetFloat("_Pantulan", .24f); m.SetFloat("_BawahPutih", 0); m.SetFloat("_PakaiUV", 0); m.SetFloat("_PakaiRona", 0); m.SetFloat("_Pita", 0);
            m.enableInstancing = true; EditorUtility.SetDirty(m); return m;
        }

        // ---------- Penerapan ----------
        [MenuItem("Unseen Side/Bangunan Sekolah/2 Terapkan ke prefab AreaSekolah")]
        public static void TerapkanPrefab()
        {
            var akar = PrefabUtility.LoadPrefabContents(Prefab);
            try
            {
                BangunProBuilder(akar.transform); Debug.Log("Prefab: " + Terapkan(akar.transform, akar.transform.position.y, true));
                if (!akar.TryGetComponent<DasarSekolah>(out _)) akar.AddComponent<DasarSekolah>();
                PrefabUtility.SaveAsPrefabAsset(akar, Prefab);
            }
            finally { PrefabUtility.UnloadPrefabContents(akar); }
        }

        /// <summary>Untuk scene yang memakai salinan bangunan yang sudah lepas dari prefab.</summary>
        public static string TerapkanScene(string jalur, bool bangunUlang = false)
        {
            var s = EditorSceneManager.OpenScene(jalur); var h = "";
            foreach (var a in s.GetRootGameObjects()) if (!PrefabUtility.IsPartOfPrefabInstance(a) || a.GetComponentsInChildren<MeshRenderer>(true).Any(r => !PrefabUtility.IsPartOfPrefabInstance(r) && Punya(r, "tembok"))) h += a.name + ": " + Terapkan(a.transform, 0, bangunUlang) + "; ";
            EditorSceneManager.MarkSceneDirty(s); EditorSceneManager.SaveScene(s); return h;
        }

        /// <summary>Dinding atau atap yang disembunyikan di sebuah scene ikut menyembunyikan detailnya.</summary>
        public static int Selaraskan()
        {
            var n = 0;
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include)) if (r.enabled && r.name.StartsWith(Tanda))
            {
                var t = r.transform.parent; while (t != null && t.name.StartsWith(Tanda)) t = t.parent;
                if (t == null || !t.TryGetComponent<MeshRenderer>(out var i) || i.enabled) continue;
                r.enabled = false; PrefabUtility.RecordPrefabInstancePropertyModifications(r); EditorSceneManager.MarkSceneDirty(r.gameObject.scene); n++;
            }
            return n;
        }

        private static void BangunProBuilder(Transform akar)
        {
            foreach (var k in akar.GetComponentsInChildren<MonoBehaviour>(true)) if (k != null && k.GetType().Name == "ProBuilderMesh")
            {
                var j = k.GetType(); j.GetMethod("ToMesh", new[] { typeof(MeshTopology) })?.Invoke(k, new object[] { MeshTopology.Triangles });
                var r = j.GetMethods().First(q => q.Name == "Refresh"); r.Invoke(k, new[] { System.Enum.ToObject(r.GetParameters()[0].ParameterType, 0xFF) });
            }
        }

        private static bool Punya(Renderer r, string material) => r.sharedMaterials.Any(m => m != null && m.name == material);
        private static Mesh MeshDari(Component c) => c.TryGetComponent<MeshFilter>(out var f) ? f.sharedMesh : null;

        public static string Terapkan(Transform akar, float y0, bool bangunUlang)
        {
            paksa = bangunUlang; sudah.Clear(); wadah = AssetDatabase.LoadAssetAtPath<KumpulanMeshSekolah>(WadahJalur);
            if (wadah == null) { wadah = ScriptableObject.CreateInstance<KumpulanMeshSekolah>(); AssetDatabase.CreateAsset(wadah, WadahJalur); }
            isiWadah = AssetDatabase.LoadAllAssetsAtPath(WadahJalur).OfType<Mesh>().GroupBy(m => m.name).ToDictionary(g => g.Key, g => g.First());
            // Hanya objek buatan alat ini (berawalan DS_) yang dibongkar.
            foreach (var t in akar.GetComponentsInChildren<Transform>(true).Where(t => t != null && t.name.StartsWith(Tanda) && !PrefabUtility.IsPartOfPrefabInstance(t)).ToList()) if (t != null) Object.DestroyImmediate(t.gameObject);
            var semua = akar.GetComponentsInChildren<MeshRenderer>(true).Where(r => MeshDari(r) != null && MeshDari(r).vertexCount > 0 && !PrefabUtility.IsPartOfPrefabInstance(r)).ToList();
            var lis = AssetDatabase.LoadAssetAtPath<Material>(Akar + "Material/Lis_Sekolah.mat"); var gt = AssetDatabase.LoadAssetAtPath<Material>(Akar + "Material/Genteng_Sekolah.mat");
            int nT = 0, nK = 0, nA = 0, nB = 0; var kembar = new HashSet<string>();
            foreach (var r in semua.Where(r => Punya(r, "tembok")))
            {
                if (!kembar.Add(r.bounds.center.ToString("0.0") + r.bounds.size.ToString("0.0"))) continue; // dua tembok utara menumpuk persis
                var b = new BangunanSekolahPembuat(); Tembok(b, r, y0); if (b.Kosong) continue;
                Pasang(r.transform, Tanda + "Lis", Simpan($"Tembok {r.name} {r.bounds.size.x:0.0}x{r.bounds.size.z:0.0}", b.Jadi("", r.transform, default)), lis, null); nT++;
            }
            foreach (var r in semua.Where(r => Punya(r, "Penyangga") && r.bounds.size.y > 5 && r.bounds.size.x < 1.3f && r.bounds.size.z < 1.3f))
            {
                var b = new BangunanSekolahPembuat(); Tiang(b, r.bounds, y0); Pasang(r.transform, Tanda + "Kepala", Simpan($"Tiang {r.bounds.size.x:0.00}x{r.bounds.size.z:0.00} {r.bounds.min.y - y0:0.00} {r.bounds.max.y - y0:0.00}", b.Jadi("", r.transform, default)), lis, null); nK++;
            }
            var bidang = new List<BidangAtap>();
            foreach (var r in semua.Where(r => Punya(r, "Genteng") || r.name.Contains("Terracotta_Pitched_Roof") || r.name.Contains("Toilet_Terracotta_Roof") || r.name == "Toilet_Porch_Roof")) { var a = BidangAtap.Baca(r); if (a != null) bidang.Add(a); }
            foreach (var a in bidang) nA += Atap(a, gt, lis);
            nB = Bubungan(bidang, gt);
            foreach (var r in semua.Where(r => bidang.Count > 0 && (Punya(r, "Genteng Atas") || r.name == "Terracotta_Ridge" || r.name == "Toilet_Ridge"))) r.enabled = false; // diganti bubungan prosedural
            foreach (var r in semua.Where(r => r.name == "Lapangan" && Punya(r, "Lapangan Basket"))) { var b = new BangunanSekolahPembuat(); Kanstin(b, r.bounds); Pasang(r.transform, Tanda + "Kanstin", Simpan("Kanstin Lapangan", b.Jadi("", r.transform, default)), lis, null); }
            EditorUtility.SetDirty(wadah); AssetDatabase.SaveAssetIfDirty(wadah);
            if (paksa) foreach (var m in sudah.Values) MuatUlang(m);
            return $"tembok {nT}, tiang {nK}, potongan genteng {nA}, bubungan {nB}";
        }

        private static Mesh Simpan(string nama, Mesh m)
        {
            // Titik tumpu objek bisa berbeda walau ukurannya sama, jadi bentuk lokalnya ikut menentukan nama.
            if (!nama.StartsWith("Atap") && !nama.StartsWith("Bubungan") && !nama.StartsWith("Tritisan")) nama += $" #{m.vertexCount} {m.bounds.center.x:0.00} {m.bounds.center.y:0.00} {m.bounds.center.z:0.00} {m.bounds.size.x:0.00} {m.bounds.size.z:0.00}";
            m.name = nama; if (sudah.TryGetValue(nama, out var s)) { Object.DestroyImmediate(m); return s; }
            if (isiWadah.TryGetValue(nama, out var lama)) { if (paksa) { EditorUtility.CopySerialized(m, lama); lama.UploadMeshData(false); } Object.DestroyImmediate(m); return sudah[nama] = lama; }
            AssetDatabase.AddObjectToAsset(m, wadah); return sudah[nama] = m;
        }

        /// <summary>CopySerialized tidak memperbarui salinan di GPU; menulis ulang buffernya memaksa Unity mengirim data baru.</summary>
        internal static void MuatUlang(Mesh m)
        {
            var arsip = Mesh.AcquireReadOnlyMeshData(m); var data = arsip[0].GetVertexData<byte>();
            var salinan = data.ToArray(); arsip.Dispose(); m.SetVertexBufferData(salinan, 0, 0, salinan.Length); m.UploadMeshData(false);
        }

        private static GameObject Pasang(Transform induk, string nama, Mesh mesh, Material mat, Vector3? posisi)
        {
            var g = new GameObject(nama, typeof(MeshFilter), typeof(MeshRenderer)); g.layer = induk.gameObject.layer; g.transform.SetParent(induk, false);
            if (posisi.HasValue) g.transform.SetPositionAndRotation(posisi.Value, Quaternion.identity);
            if (posisi.HasValue) { var s = induk.lossyScale; g.transform.localScale = new Vector3(1 / s.x, 1 / s.y, 1 / s.z); }
            g.GetComponent<MeshFilter>().sharedMesh = mesh; var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; r.lightProbeUsage = LightProbeUsage.Off;
            GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic); return g;
        }

        // ---------- Tembok ----------
        private static void Tembok(BangunanSekolahPembuat b, MeshRenderer r, float y0)
        {
            var bb = r.bounds; var sX = bb.size.x > bb.size.z; Vector3 P = sX ? Vector3.right : Vector3.forward, T = sX ? Vector3.forward : Vector3.right, Y = Vector3.up;
            var m = MeshDari(r); var v = m.vertices.Select(r.transform.TransformPoint).ToArray();
            foreach (var sisi in new[] { -1f, 1f })
            {
                var n = T * sisi; b.arahTembok = n; var d = Vector3.Dot(bb.center, n) + Vector3.Dot(bb.extents, T); var segi = new List<(Vector2, Vector2, Vector2, bool)>();
                for (var k = 0; k < m.subMeshCount; k++)
                {
                    var t = m.GetTriangles(k); var mural = r.sharedMaterials[Mathf.Min(k, r.sharedMaterials.Length - 1)]?.name != "tembok";
                    for (var i = 0; i < t.Length; i += 3)
                    {
                        Vector3 a = v[t[i]], c = v[t[i + 1]], e = v[t[i + 2]]; if (new[] { a, c, e }.Any(q => Mathf.Abs(Vector3.Dot(q, n) - d) > .03f)) continue;
                        Vector2 D(Vector3 q) => new(Vector3.Dot(q, P), q.y - y0); if (Mathf.Abs(Luas(D(a), D(c), D(e))) > 1e-4f) segi.Add((D(a), D(c), D(e), mural));
                    }
                }
                if (segi.Count == 0) continue;
                List<float> Unik(IEnumerable<float> x) { var o = new List<float>(); foreach (var q in x.OrderBy(q => q)) if (o.Count == 0 || q - o[^1] > .012f) o.Add(q); return o; }
                var us = Unik(segi.SelectMany(s => new[] { s.Item1.x, s.Item2.x, s.Item3.x })); var ys = Unik(segi.SelectMany(s => new[] { s.Item1.y, s.Item2.y, s.Item3.y }));
                int nu = us.Count - 1, ny = ys.Count - 1; var isi = new int[nu, ny]; // 0 lubang, 1 tembok, 2 mural
                for (var i = 0; i < nu; i++) for (var j = 0; j < ny; j++)
                {
                    var c = new Vector2((us[i] + us[i + 1]) / 2, (ys[j] + ys[j + 1]) / 2); foreach (var s in segi) if (Dalam(c, s.Item1, s.Item2, s.Item3)) { isi[i, j] = s.Item4 ? 2 : 1; break; }
                }
                void Pita(float ya, float yb, float tonjol, float papas, Color w)
                {
                    var mulai = -1; for (var i = 0; i <= nu; i++)
                    {
                        var ada = i < nu; for (var j = 0; ada && j < ny; j++) if (ys[j + 1] > ya + .01f && ys[j] < yb - .01f && isi[i, j] != 1) ada = false;
                        if (ada && mulai < 0) mulai = i; if (ada || mulai < 0) continue;
                        float a = us[mulai] - (mulai == 0 ? tonjol : 0), c = us[i] + (i == nu ? tonjol : 0); b.Lis(P * a + n * d + Y * (y0 + ya), P, Y, n, c - a, yb - ya, tonjol, papas, w); mulai = -1;
                    }
                }
                var atas = Mathf.Min(ys[^1], 5.86f);
                Pita(0f, .24f, .035f, .015f, KakiTembok); Pita(1.49f, 1.62f, .055f, .02f, Gading); Pita(atas - .30f, atas - .12f, .045f, .02f, Gading); Pita(atas - .13f, atas, .085f, .03f, Gading);

                var lihat = new bool[nu, ny];
                for (var i = 0; i < nu; i++) for (var j = 0; j < ny; j++)
                {
                    if (isi[i, j] != 0 || lihat[i, j]) continue; int i1 = i, j1 = j;
                    while (i1 + 1 < nu && isi[i1 + 1, j] == 0 && !lihat[i1 + 1, j]) i1++; while (j1 + 1 < ny && Enumerable.Range(i, i1 - i + 1).All(q => isi[q, j1 + 1] == 0)) j1++;
                    for (var q = i; q <= i1; q++) for (var w = j; w <= j1; w++) lihat[q, w] = true;
                    float ua = us[i], ub = us[i1 + 1], ya = ys[j], yb = ys[j1 + 1]; if (ub - ua < .5f || yb - Mathf.Max(ya, 0) < .5f || i == 0 || i1 == nu - 1 || j1 == ny - 1) continue;
                    var jendela = ya > .35f; const float L = .14f, K = .045f; var bawah = jendela ? ya : 0f; Vector3 O(float u, float y) => P * u + n * d + Y * (y0 + y);
                    b.Lis(O(ua - L, bawah), Y, P, n, yb - bawah, L, K, .015f, Gading); b.Lis(O(ub, bawah), Y, P, n, yb - bawah, L, K, .015f, Gading);
                    b.Lis(O(ua - L - .05f, yb), P, Y, n, ub - ua + 2 * L + .1f, .19f, K + .03f, .02f, Gading);
                    if (jendela) b.Lis(O(ua - L - .06f, ya - .11f), P, Y, n, ub - ua + 2 * L + .12f, .11f, .13f, .025f, Gading);
                }
            }
        }

        private static float Luas(Vector2 a, Vector2 b, Vector2 c) => (b.x - a.x) * (c.y - a.y) - (c.x - a.x) * (b.y - a.y);
        private static bool Dalam(Vector2 p, Vector2 a, Vector2 b, Vector2 c) { float x = Luas(a, b, p), y = Luas(b, c, p), z = Luas(c, a, p); return x >= -1e-5f && y >= -1e-5f && z >= -1e-5f || x <= 1e-5f && y <= 1e-5f && z <= 1e-5f; }

        private static void Keliling(BangunanSekolahPembuat b, Bounds q, float ya, float yb, float tonjol, float papas, Color w)
        {
            foreach (var (n, p) in new[] { (Vector3.right, Vector3.forward), (Vector3.left, Vector3.forward), (Vector3.forward, Vector3.right), (Vector3.back, Vector3.right) })
            {
                var hn = Mathf.Abs(Vector3.Dot(q.extents, n)); var hp = Vector3.Dot(q.extents, p); var c = new Vector3(q.center.x, ya, q.center.z);
                b.Lis(c + n * hn - p * (hp + tonjol), p, Vector3.up, n, 2 * (hp + tonjol), yb - ya, tonjol, papas, w);
            }
        }

        private static void Tiang(BangunanSekolahPembuat b, Bounds q, float y0)
        {
            var a = Mathf.Min(q.max.y, y0 + 5.86f); Keliling(b, q, a - .16f, a, .14f, .03f, Gading); Keliling(b, q, a - .34f, a - .16f, .08f, .03f, Gading); Keliling(b, q, a - .62f, a - .54f, .04f, .015f, Gading);
        }

        private static void Kanstin(BangunanSekolahPembuat b, Bounds q)
        {
            var y = q.max.y - .02f; const float L = .28f, T = .055f;
            void Sisi(Vector3 o, Vector3 p, Vector3 l, float panjang) { var n = Mathf.RoundToInt(panjang / 1.2f); for (var k = 0; k < n; k++) b.Lis(o + p * (k * panjang / n + .008f), p, l, Vector3.up, panjang / n - .016f, L, T, .02f, k % 2 == 0 ? Gading : BiruTua * 1.35f); }
            Sisi(new Vector3(q.min.x - L, y, q.min.z - L), Vector3.right, Vector3.forward, q.size.x + 2 * L); Sisi(new Vector3(q.min.x - L, y, q.max.z), Vector3.right, Vector3.forward, q.size.x + 2 * L);
            Sisi(new Vector3(q.min.x - L, y, q.min.z), Vector3.forward, Vector3.right, q.size.z); Sisi(new Vector3(q.max.x, y, q.min.z), Vector3.forward, Vector3.right, q.size.z);
        }

        // ---------- Atap ----------
        private sealed class BidangAtap
        {
            internal MeshRenderer r; internal Vector3 o, U, V, N; internal List<Vector2> poli; internal float lebar, tinggi; internal Transform induk;
            internal Vector3 D(Vector2 q) => o + U * q.x + V * q.y;

            internal static BidangAtap Baca(MeshRenderer r)
            {
                var m = MeshDari(r); var v = m.vertices.Select(r.transform.TransformPoint).ToArray(); var t = m.triangles; var daftar = new List<(Vector3 n, int i)>();
                for (var i = 0; i < t.Length; i += 3) { var n = Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]); if (n.normalized.y > .25f) daftar.Add((n, i)); }
                if (daftar.Count == 0) return null; var besar = daftar.OrderByDescending(q => q.n.magnitude).First().n.normalized; if (besar.y > .998f) return null;
                var pakai = daftar.Where(q => Vector3.Dot(q.n.normalized, besar) > .96f).ToList(); var N = pakai.Aggregate(Vector3.zero, (a, q) => a + q.n).normalized;
                var U = Vector3.Cross(Vector3.up, N).normalized; var V = Vector3.Cross(N, U).normalized; if (V.y < 0) V = -V;
                var ti = pakai.SelectMany(q => new[] { v[t[q.i]], v[t[q.i + 1]], v[t[q.i + 2]] }).ToList(); var c = ti[0]; var N0 = ti.Max(q => Vector3.Dot(q - c, N));
                var p2 = ti.Select(q => new Vector2(Vector3.Dot(q - c, U), Vector3.Dot(q - c, V))).ToList(); var min = new Vector2(p2.Min(q => q.x), p2.Min(q => q.y));
                var a2 = new BidangAtap { r = r, U = U, V = V, N = N, o = c + U * min.x + V * min.y + N * (N0 + .035f), poli = Cembung(p2.Select(q => q - min).ToList()) };
                a2.lebar = a2.poli.Max(q => q.x); a2.tinggi = a2.poli.Max(q => q.y);
                var s = r.transform.lossyScale; a2.induk = Mathf.Abs(s.x - s.y) < .02f * Mathf.Abs(s.x) && Mathf.Abs(s.x - s.z) < .02f * Mathf.Abs(s.x) ? r.transform : r.transform.parent; return a2;
            }

            private static List<Vector2> Cembung(List<Vector2> p)
            {
                p = p.OrderBy(q => q.x).ThenBy(q => q.y).ToList(); var h = new List<Vector2>();
                void Lintas(IEnumerable<Vector2> d) { var m = h.Count; foreach (var q in d) { while (h.Count >= m + 2 && Luas(h[^2], h[^1], q) <= .02f) h.RemoveAt(h.Count - 1); h.Add(q); } h.RemoveAt(h.Count - 1); }
                Lintas(p); Lintas(Enumerable.Reverse(p)); var o = new List<Vector2>(); foreach (var q in h) if (o.Count == 0 || (q - o[^1]).magnitude > .05f) o.Add(q); return o;
            }
        }

        private static int Atap(BidangAtap a, Material gt, Material lis)
        {
            var baris = Mathf.Max(1, Mathf.RoundToInt(a.tinggi / .52f)); var tinggi = a.tinggi / baris; var kolom = Mathf.Max(1, Mathf.RoundToInt(a.lebar / .42f)); var lebar = a.lebar / kolom; var potong = Mathf.Max(1, Mathf.RoundToInt(a.lebar / 11f)); var n = 0;
            var kunci = $"{a.N.x:0.00}{a.N.y:0.00}{a.N.z:0.00} {string.Join(",", a.poli.Select(p => $"{p.x:0.0}_{p.y:0.0}"))}";
            for (var k = 0; k < potong; k++)
            {
                int k0 = kolom * k / potong, k1 = kolom * (k + 1) / potong; var pusat = a.D(new Vector2((k0 + k1) * .5f * lebar, a.tinggi / 2)); var m = new Mesh[2];
                for (var l = 0; l < 2; l++)
                {
                    var b = new BangunanSekolahPembuat(); b.Genteng(a.o, a.U, a.V, a.N, a.poli, k0 * lebar, k1 * lebar, lebar, tinggi, baris, l == 0, Terakota); if (b.Kosong) break;
                    var q = b.Jadi("", null, pusat); var w = q.bounds; if (w.size.magnitude < 28.7f) q.bounds = new Bounds(w.center, w.size * (28.7f / w.size.magnitude)); // jangan dihilangkan DistanceRenderCuller
                    m[l] = Simpan($"Atap {kunci} {k} L{l}", q);
                }
                if (m[1] == null) continue; var g = new GameObject(Tanda + "Genteng " + k) { layer = a.r.gameObject.layer }; g.transform.SetParent(a.induk, false); g.transform.SetPositionAndRotation(pusat, Quaternion.identity); var s = a.induk.lossyScale; g.transform.localScale = new Vector3(1 / s.x, 1 / s.y, 1 / s.z);
                var r0 = Pasang(g.transform, Tanda + "Rinci", m[0], gt, null).GetComponent<Renderer>(); var r1 = Pasang(g.transform, Tanda + "Jauh", m[1], gt, null).GetComponent<Renderer>();
                var lod = g.AddComponent<LODGroup>(); lod.SetLODs(new[] { new LOD(.40f, new[] { r0 }), new LOD(.002f, new[] { r1 }) }); lod.localReferencePoint = Vector3.zero; lod.size = 14f; n++;
            }
            if (!Punya(a.r, "Genteng")) return n; // toilet dan lorong sudah punya lisplang sendiri
            var tepi = Enumerable.Range(0, a.poli.Count).Select(i => (p: a.poli[i], q: a.poli[(i + 1) % a.poli.Count])).Where(e => e.p.y < .6f && e.q.y < .6f && (e.p - e.q).magnitude > 1f).ToList();
            var luar = Vector3.ProjectOnPlane(-a.V, Vector3.up).normalized; var t = new BangunanSekolahPembuat();
            foreach (var (p, q) in tepi)
            {
                Vector3 A = a.D(p), B = a.D(q); var r = (B - A).normalized; var P = (B - A).magnitude;
                t.Lis(A - Vector3.up * .56f + luar * .005f, r, Vector3.up, luar, P, .56f, .05f, .012f, Gading); t.Talang(A + luar * .15f - Vector3.up * .06f, B + luar * .15f - Vector3.up * .06f, luar, .095f, BiruTua);
            }
            if (!t.Kosong) { var c = a.D(new Vector2(a.lebar / 2, 0)); Pasang(a.induk, Tanda + "Tritisan", Simpan("Tritisan " + kunci, t.Jadi("", null, c)), lis, c); }
            return n;
        }

        private static int Bubungan(List<BidangAtap> bidang, Material gt)
        {
            var tepi = new List<(Vector3 a, Vector3 b, BidangAtap s)>();
            foreach (var s in bidang) for (var i = 0; i < s.poli.Count; i++)
            {
                var p = s.poli[i]; var q = s.poli[(i + 1) % s.poli.Count]; if (p.y < .6f && q.y < .6f || (p - q).magnitude < 1.6f) continue; tepi.Add((s.D(p), s.D(q), s));
            }
            var pakai = new bool[tepi.Count]; var n = 0;
            for (var i = 0; i < tepi.Count; i++) for (var j = i + 1; j < tepi.Count; j++)
            {
                if (pakai[i] || pakai[j] || tepi[i].s == tepi[j].s) continue; var (a, b, s) = tepi[i]; var (c, d, _) = tepi[j];
                if (Vector3.Dot((b - a).normalized, (d - c).normalized) < 0) (c, d) = (d, c);
                if (((a + b) / 2 - (c + d) / 2).magnitude > 1.3f || Vector3.Dot((b - a).normalized, (d - c).normalized) < .97f) continue;
                pakai[i] = pakai[j] = true; Vector3 A = (a + c) / 2, B = (b + d) / 2; A.y = Mathf.Max(a.y, c.y) + .015f; B.y = Mathf.Max(b.y, d.y) + .015f; if (A.y > B.y + .01f) (A, B) = (B, A);
                var m = new BangunanSekolahPembuat(); m.Bubungan(A, B, .19f, Terakota); var pusat = (A + B) / 2; var e = B - A;
                Pasang(s.induk, Tanda + "Bubungan", Simpan($"Bubungan {e.x:0.0} {e.y:0.0} {e.z:0.0}", m.Jadi("", null, pusat)), gt, pusat); n++;
            }
            return n;
        }
    }
}
