using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using BullyingGame.Vegetasi;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using static BullyingGame.EditorTools.PohonKotaPembuat;

namespace BullyingGame.EditorTools
{
    /// <summary>
    /// Membuat aset pohon kota (peneduh, tabebuya, flamboyan, bugenvil) lalu mengganti semua pohon lama
    /// di prefab lingkungan dan di scene yang menyimpan salinan pohonnya sendiri.
    /// </summary>
    public static class PohonKotaAuthoring
    {
        private const string Akar = "Assets/_Game/Art/Environment/PohonKota/";
        private const string AreaSekolah = "Assets/_Game/Prefabs/Environment/AreaSekolah.prefab";
        private const string LuarSekolah = "Assets/_Game/Prefabs/Environment/Outer_Environment.prefab";
        private const string NamaVegetasi = "Vegetasi_Luar_Sekolah", NamaAngin = "Angin_Jalan_Raya", NamaGugur = "Bunga_Gugur", NamaPerdu = "Bugenvil_Trotoar";

        private static readonly string[] MeshLama =
        {
            "/_newassetlowpoly/Pohon.fbx", "/Pohon-besar-lebat/", "/Pohon-lebat/", "/Pohon-kecil/", "/Meshy_AI_Lush_Cartoon_Tree_",
        };

        private static Color C(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out var c); return c; }

        // ================= Jenis pohon =================
        private static readonly Color HijauTua = C("2F7A2B"), HijauMuda = C("8CC63A");

        private static Jenis[] Daftar()
        {
            Color[] magenta = { C("E8188A"), C("F2379F"), C("D3107C") }, ungu = { C("A33BD6"), C("B955E6"), C("8E2CC4") },
                putih = { C("FFE9F1"), C("FFD3E4"), C("FFF6F0") },
                pink = { C("FF93C4"), C("FFADD2"), C("FFCFE4") }, putihBraktea = { C("FFDCEB"), C("FFC2DC"), C("FFAED0") }, putihPink = { C("FFEDF5"), C("FFD6E7"), C("FFBAD7") }, merah = { C("F2402B"), C("FF5B2E"), C("E32B2B") };
            return new[]
            {
                new Jenis { nama = "Trembesi", benih = 11, tinggi = 11.5f, ukuranKartu = 1.75f, bawah = HijauTua, atas = HijauMuda, susun = p => Payung(p, 11.5f, 4.3f), gugur = new[] { C("8CC63A"), C("C9C93A"), C("5FA234") } },
                new Jenis { nama = "Ketapang", benih = 23, tinggi = 12f, ukuranKartu = 1.45f, bawah = C("2C7A3A"), atas = C("9AD04A"), batang = C("7A5B45"), susun = Bertingkat, gugur = new[] { C("9AD04A"), C("E09A35"), C("5FA234") } },
                new Jenis { nama = "Tabebuya_Pink", benih = 37, tinggi = 9.6f, ukuranKartu = 1.08f, bawah = HijauTua, atas = HijauMuda, bunga = pink, selBunga = Sel.Kelopak, peluangBunga = y => 0.88f, batang = C("7D6250"), susun = Bulat, gugur = pink },
                new Jenis { nama = "Tabebuya_Putih", benih = 41, tinggi = 9.6f, ukuranKartu = 1.08f, bawah = HijauTua, atas = HijauMuda, bunga = putihPink, selBunga = Sel.Kelopak, peluangBunga = y => 0.84f, batang = C("7D6250"), susun = Bulat, gugur = putihPink },
                new Jenis { nama = "Flamboyan", benih = 53, tinggi = 9.4f, ukuranKartu = 1.15f, bawah = HijauTua, atas = HijauMuda, bunga = merah, selBunga = Sel.Kelopak, peluangBunga = y => y > 0.1f ? 0.84f : 0.30f, susun = p => Payung(p, 9.4f, 3.9f), gugur = merah },
                Bugenvil("Bugenvil_Magenta", 61, magenta), Bugenvil("Bugenvil_Ungu", 67, ungu), Bugenvil("Bugenvil_Putih", 71, putihBraktea),
                Bugenvil("Bugenvil_Campur", 79, new[] { putih[0], magenta[1], putih[1], pink[0] }),
                Perdu("Perdu_Bugenvil_Magenta", 83, magenta), Perdu("Perdu_Bugenvil_Putih", 89, putihBraktea), Perdu("Perdu_Bugenvil_Ungu", 97, ungu),
            };
        }

        private static Jenis Bugenvil(string nama, int benih, Color[] warna) => new Jenis
        {
            nama = nama, benih = benih, tinggi = 6.6f, ukuranKartu = 0.98f, bawah = C("2F7A2B"), atas = C("7DBB38"), bunga = warna, selBunga = Sel.Bugenvil,
            peluangBunga = y => 0.85f, batang = C("8A6A4E"), susun = Menjuntai, gugur = warna,
        };

        private static Jenis Perdu(string nama, int benih, Color[] warna) => new Jenis
        {
            nama = nama, benih = benih, tinggi = 2.6f, ukuranKartu = 0.72f, bawah = C("2F7A2B"), atas = C("7DBB38"), bunga = warna, selBunga = Sel.Bugenvil,
            peluangBunga = y => y > -0.2f ? 0.72f : 0.35f, batang = C("8A6A4E"), susun = Semak, gugur = warna,
        };

        private static void Payung(PohonKotaPembuat p, float tinggi, float lebar)
        {
            var cabang = new Vector3(p.R(-.3f, .3f), tinggi * 0.34f, p.R(-.3f, .3f));
            p.Batang(new Vector3(0, -0.7f, 0), new Vector3(p.R(-.35f, .35f), tinggi * .17f, p.R(-.35f, .35f)), cabang, 0.52f, 0.36f, true);
            for (var i = 0; i < 7; i++)
            {
                var c = Keliling(i * 51.4f + p.R(-10, 10), lebar * p.R(0.80f, 0.98f), tinggi * p.R(0.62f, 0.70f));
                p.Batang(cabang + Vector3.down * .45f, new Vector3(c.x * .32f, Mathf.Lerp(cabang.y, c.y, .7f), c.z * .32f), c, 0.29f, 0.08f);
                p.Gumpalkan(c, new Vector3(lebar * .52f, tinggi * .115f, lebar * .52f) * p.R(.92f, 1.1f), i);
            }
            for (var i = 0; i < 4; i++)
            {
                var c = Keliling(i * 90f + 25f + p.R(-12, 12), lebar * .42f, tinggi * p.R(0.78f, 0.83f));
                p.Batang(cabang, new Vector3(c.x * .3f, tinggi * .55f, c.z * .3f), c, 0.2f, 0.07f);
                p.Gumpalkan(c, new Vector3(lebar * .55f, tinggi * .125f, lebar * .55f) * p.R(.94f, 1.08f), i + 1);
            }
            p.Gumpalkan(new Vector3(0, tinggi * .87f, 0), new Vector3(lebar * .52f, tinggi * .12f, lebar * .52f), 2);
        }

        private static void Bertingkat(PohonKotaPembuat p)
        {
            var puncak = new Vector3(p.R(-.2f, .2f), 11.2f, p.R(-.2f, .2f));
            p.Batang(new Vector3(0, -0.7f, 0), new Vector3(p.R(-.25f, .25f), 5f, p.R(-.25f, .25f)), puncak, 0.36f, 0.08f, true);
            float[] y = { 4.2f, 6.1f, 7.9f, 9.5f, 10.8f }, r = { 3.7f, 3.25f, 2.6f, 1.85f, 1.05f };
            for (var t = 0; t < y.Length; t++)
            {
                var n = t < 2 ? 6 : t < 4 ? 5 : 3;
                for (var i = 0; i < n; i++)
                {
                    var c = Keliling(i * 360f / n + t * 34f + p.R(-9, 9), r[t] * .62f, y[t] + p.R(-.12f, .12f));
                    p.Batang(new Vector3(0, y[t] - .55f, 0), new Vector3(c.x * .5f, y[t] - .35f, c.z * .5f), c, 0.11f, 0.04f);
                    p.Gumpalkan(c, new Vector3(r[t] * .5f, .58f, r[t] * .5f) * p.R(.92f, 1.08f));
                }
            }
        }

        private static void Bulat(PohonKotaPembuat p)
        {
            var cabang = new Vector3(p.R(-.2f, .2f), 2.7f, p.R(-.2f, .2f));
            p.Batang(new Vector3(0, -0.7f, 0), new Vector3(p.R(-.3f, .3f), 1.4f, p.R(-.3f, .3f)), cabang, 0.36f, 0.25f, true);
            for (var i = 0; i < 6; i++)
            {
                var c = Keliling(i * 60f + p.R(-12, 12), p.R(2.1f, 2.6f), p.R(5.0f, 6.0f));
                p.Batang(cabang + Vector3.down * .3f, new Vector3(c.x * .3f, 4.2f, c.z * .3f), c, 0.2f, 0.05f);
                p.Gumpalkan(c, new Vector3(1.65f, 1.4f, 1.65f) * p.R(.88f, 1.12f), i);
            }
            for (var i = 0; i < 4; i++)
            {
                var c = Keliling(i * 90f + 40f + p.R(-12, 12), 1.35f, p.R(7.2f, 7.8f));
                p.Batang(cabang, new Vector3(c.x * .2f, 5.2f, c.z * .2f), c, 0.14f, 0.05f);
                p.Gumpalkan(c, new Vector3(1.6f, 1.35f, 1.6f) * p.R(.88f, 1.1f), i + 1);
            }
            p.Gumpalkan(new Vector3(0, 8.5f, 0), new Vector3(1.35f, 1.1f, 1.35f), 2);
        }

        /// <summary>Bugenvil: beberapa batang meliuk, puncak lebat, dahan melengkung menjuntai penuh braktea.</summary>
        private static void Menjuntai(PohonKotaPembuat p)
        {
            var mahkota = new Vector3(p.R(-.2f, .2f), 3.1f, p.R(-.2f, .2f));
            for (var i = 0; i < 3; i++)
            {
                var k = Keliling(i * 120f + 20f, .16f, -0.6f); var m = Keliling(i * 120f + 85f, .55f, 1.5f);
                p.Batang(k, m, mahkota + Keliling(i * 120f + 170f, .18f, 0), 0.20f, 0.12f, true);
            }
            p.Gumpalkan(mahkota + Vector3.up * 1.75f, new Vector3(1.75f, 1.3f, 1.75f), 0);
            for (var i = 0; i < 9; i++)
            {
                var sudut = i * 40f + p.R(-9, 9); var jauh = p.R(2.5f, 3.3f); var turun = p.R(1.5f, 2.7f);
                Vector3 a = mahkota, k = Keliling(sudut, jauh * .55f, p.R(6.6f, 7.6f)), b = Keliling(sudut + p.R(-8, 8), jauh, turun);
                p.Batang(a, k, b, 0.09f, 0.03f);
                float[] t = { .32f, .45f, .57f, .68f, .78f, .87f, .95f }, r = { 1.0f, .96f, .86f, .74f, .61f, .48f, .34f };
                for (var q = 0; q < t.Length; q++)
                {
                    float w = t[q], u = 1 - w; var c = u * u * a + 2 * u * w * k + w * w * b;
                    p.Gumpalkan(c, new Vector3(r[q], r[q] * (q > 2 ? 1.3f : .95f), r[q]) * p.R(.92f, 1.1f), i + (q > 3 ? 1 : 0));
                }
            }
        }

        private static void Semak(PohonKotaPembuat p)
        {
            for (var i = 0; i < 3; i++) p.Batang(Keliling(i * 120f, .08f, -.25f), Keliling(i * 120f, .2f, .5f), Keliling(i * 120f + 20f, .4f, 1f), .06f, .03f);
            p.Gumpalkan(new Vector3(0, 1.1f, 0), new Vector3(.85f, .75f, .85f), 0);
            for (var i = 0; i < 6; i++)
                p.Gumpalkan(Keliling(i * 60f + p.R(-12, 12), p.R(.72f, .98f), p.R(.55f, 1.05f)), new Vector3(.62f, .52f, .62f) * p.R(.85f, 1.15f), i);
            for (var i = 0; i < 3; i++) p.Gumpalkan(Keliling(i * 120f + 40f, .4f, p.R(1.6f, 1.95f)), Vector3.one * p.R(.38f, .5f), i + 1);
        }

        // ================= Aset =================
        [MenuItem("Unseen Side/Pohon Kota/1 Buat aset pohon")]
        public static void BuatAset()
        {
            foreach (var f in new[] { "Mesh", "Prefab", "Material" }) Directory.CreateDirectory(Akar + f);
            AssetDatabase.Refresh();
            AturTekstur("PohonKota_Tajuk", 2048, true); AturTekstur("PohonKota_Kulit", 512, false); AturTekstur("PohonKota_Gugur", 512, true);
            var tajuk = Bahan("PohonKota_Tajuk", "PohonKota_Tajuk", 0.4f, 0.5f, 1f, CullMode.Off);
            var kulit = Bahan("PohonKota_Kulit", "PohonKota_Kulit", 0f, 0f, 1f, CullMode.Back);
            var gugur = Bahan("PohonKota_Gugur", "PohonKota_Gugur", 0.4f, 0.6f, 0f, CullMode.Off);
            gugur.SetFloat("_Terang", 1.3f);
            var helai = Enumerable.Range(0, 4).Select(i => Simpan(Helai(i), Akar + "Mesh/Helai_" + i + ".asset")).ToArray();
            foreach (var j in Daftar()) BuatPrefab(j, tajuk, kulit, gugur, helai);
            BuatAnginJalan(gugur, helai);
            AssetDatabase.SaveAssets();
        }

        private static void AturTekstur(string nama, int maks, bool alfa)
        {
            var t = (TextureImporter)AssetImporter.GetAtPath(Akar + "Tekstur/" + nama + ".png");
            t.sRGBTexture = false; t.alphaSource = TextureImporterAlphaSource.FromInput; t.alphaIsTransparency = false; t.mipmapEnabled = true;
            t.mipMapsPreserveCoverage = alfa; t.alphaTestReferenceValue = 0.4f; t.maxTextureSize = maks; t.anisoLevel = 4;
            t.wrapMode = alfa ? TextureWrapMode.Clamp : TextureWrapMode.Repeat; t.textureCompression = TextureImporterCompression.CompressedHQ;
            t.SaveAndReimport();
        }

        private static Material Bahan(string nama, string tekstur, float batas, float tembus, float angin, CullMode cull)
        {
            var path = Akar + "Material/" + nama + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("UnseenSide/Pohon Kota")); AssetDatabase.CreateAsset(m, path); }
            m.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(Akar + "Tekstur/" + tekstur + ".png"));
            m.SetFloat("_Cutoff", batas); m.SetFloat("_Tembus", tembus); m.SetFloat("_Angin", angin); m.SetFloat("_Cull", (float)cull);
            m.enableInstancing = true; EditorUtility.SetDirty(m); return m;
        }

        private static Mesh Simpan(Mesh m, string path)
        {
            var lama = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (lama == null) { AssetDatabase.CreateAsset(m, path); return m; }
            EditorUtility.CopySerialized(m, lama); lama.colors = lama.colors; lama.UploadMeshData(false); /* GPU ikut diperbarui */ EditorUtility.SetDirty(lama); return lama;
        }

        /// <summary>Satu daun/kelopak melengkung untuk partikel.</summary>
        private static Mesh Helai(int petak)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            // Tanpa warna verteks: sistem partikel salah membaca warna verteks berformat float.
            for (var x = 0; x <= 3; x++)
                for (var y = 0; y <= 2; y++)
                {
                    float a = x / 3f - .5f, b = y / 2f - .5f;
                    v.Add(new Vector3(a, .28f * (a * a + b * b * 1.6f), b)); n.Add(new Vector3(-a * .5f, 1, -b * .8f).normalized);
                    uv.Add(new Vector2((petak % 2 + x / 3f * .98f + .01f) * .5f, (petak < 2 ? .5f : 0) + (y / 2f * .98f + .01f) * .5f));
                }
            for (var x = 0; x < 3; x++) for (var y = 0; y < 2; y++) { var i = x * 3 + y; t.AddRange(new[] { i, i + 1, i + 3, i + 1, i + 4, i + 3 }); }
            var m = new Mesh { name = "Helai_" + petak }; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateBounds(); return m;
        }

        private static void BuatPrefab(Jenis j, Material tajuk, Material kulit, Material gugur, Mesh[] helai)
        {
            var akar = new GameObject(j.nama);
            try
            {
                var tingkat = new LOD[3]; float[] batas = { 0.26f, 0.10f, 0.012f }; var perdu = j.tinggi < 4;
                if (perdu) batas = new[] { 0.14f, 0.05f, 0.008f };
                for (var i = 0; i < 3; i++)
                {
                    var g = new GameObject("LOD" + i); g.transform.SetParent(akar.transform, false);
                    g.AddComponent<MeshFilter>().sharedMesh = Simpan(Buat(j, i), Akar + "Mesh/" + j.nama + "_LOD" + i + ".asset");
                    var r = g.AddComponent<MeshRenderer>(); r.sharedMaterials = new[] { tajuk, kulit };
                    r.shadowCastingMode = i < 2 ? ShadowCastingMode.On : ShadowCastingMode.Off;
                    r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
                    tingkat[i] = new LOD(batas[i], new Renderer[] { r });
                }
                if (!perdu && j.selBunga != Sel.Bugenvil && j.nama != "Flamboyan")
                {
                    var hijau = j.bunga == null; var ps = Partikel(akar.transform, "Gugur", gugur, hijau ? new[] { helai[0], helai[1] } : j.selBunga == Sel.Bugenvil ? new[] { helai[2] } : new[] { helai[3] }, j.gugur);
                    var m = ps.main; m.loop = true; m.prewarm = true; m.startLifetime = new ParticleSystem.MinMaxCurve(5f, 8f); m.maxParticles = 12;
                    var e = ps.emission; e.rateOverTime = hijau ? .12f : .5f;
                    var s = ps.shape; s.enabled = true; s.shapeType = ParticleSystemShapeType.Box; var l = j.tinggi * .55f;
                    s.position = new Vector3(0, j.tinggi * .62f, 0); s.scale = new Vector3(l, j.tinggi * .4f, l);
                    var pr = ps.GetComponent<Renderer>(); tingkat[0].renderers = new[] { tingkat[0].renderers[0], pr }; tingkat[1].renderers = new[] { tingkat[1].renderers[0], pr };
                }
                var grup = akar.AddComponent<LODGroup>(); grup.SetLODs(tingkat); grup.RecalculateBounds();
                PrefabUtility.SaveAsPrefabAsset(akar, Akar + "Prefab/" + j.nama + ".prefab");
            }
            finally { UnityEngine.Object.DestroyImmediate(akar); }
        }

        private static ParticleSystem Partikel(Transform induk, string nama, Material bahan, Mesh[] mesh, Color[] warna)
        {
            var g = new GameObject(nama); g.transform.SetParent(induk, false);
            var ps = g.AddComponent<ParticleSystem>(); var m = ps.main;
            m.simulationSpace = ParticleSystemSimulationSpace.World; m.scalingMode = ParticleSystemScalingMode.Shape; m.startSpeed = 0;
            m.startSize = new ParticleSystem.MinMaxCurve(.16f, .27f); m.startRotation3D = true;
            m.startRotationX = m.startRotationY = m.startRotationZ = new ParticleSystem.MinMaxCurve(0, 6.283f);
            m.gravityModifier = 0; m.cullingMode = ParticleSystemCullingMode.Automatic;
            var gr = new Gradient { mode = GradientMode.Fixed };
            gr.SetKeys(warna.Select((c, i) => new GradientColorKey(c, (i + 1f) / warna.Length)).ToArray(), new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 1) });
            m.startColor = new ParticleSystem.MinMaxGradient(gr) { mode = ParticleSystemGradientMode.RandomColor };
            // Angin searah jalan (X positif), jatuh pelan sambil berputar.
            var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World;
            v.x = new ParticleSystem.MinMaxCurve(.7f, 2.0f); v.y = new ParticleSystem.MinMaxCurve(-1.15f, -.55f); v.z = new ParticleSystem.MinMaxCurve(-.25f, .25f);
            var n = ps.noise; n.enabled = true; n.strength = .55f; n.frequency = .35f; n.scrollSpeed = .3f; n.quality = ParticleSystemNoiseQuality.Low;
            var r = ps.rotationOverLifetime; r.enabled = true; r.separateAxes = true;
            r.x = new ParticleSystem.MinMaxCurve(-2.6f, 2.6f); r.y = new ParticleSystem.MinMaxCurve(-1.4f, 1.4f); r.z = new ParticleSystem.MinMaxCurve(-2.6f, 2.6f);
            var z = ps.sizeOverLifetime; z.enabled = true; z.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, 0), new Keyframe(.08f, 1), new Keyframe(.88f, 1), new Keyframe(1, 0)));
            var rr = g.GetComponent<ParticleSystemRenderer>(); rr.renderMode = ParticleSystemRenderMode.Mesh; rr.SetMeshes(mesh); rr.sharedMaterial = bahan; rr.enableGPUInstancing = false;
            rr.alignment = ParticleSystemRenderSpace.World; rr.shadowCastingMode = ShadowCastingMode.Off; rr.receiveShadows = true;
            rr.SetActiveVertexStreams(new List<ParticleSystemVertexStream> { ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Normal, ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV });
            return ps;
        }

        private static void BuatAnginJalan(Material gugur, Mesh[] helai)
        {
            var akar = new GameObject(NamaAngin);
            try
            {
                var kelopak = Partikel(akar.transform, "Kelopak_Tabebuya", gugur, new[] { helai[3] }, new[] { C("FFF6FA"), C("FFDCEA"), C("FFB3D3") });
                var daun = Partikel(akar.transform, "Daun", gugur, new[] { helai[0], helai[1] }, new[] { C("8CC63A"), C("C9C93A"), C("5FA234") });
                foreach (var s in new[] { kelopak, daun })
                {
                    var m = s.main; m.startLifetime = new ParticleSystem.MinMaxCurve(5f, 8f); m.maxParticles = 60; m.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
                    var e = s.emission; e.enabled = false; var v = s.velocityOverLifetime; v.x = new ParticleSystem.MinMaxCurve(1.4f, 3.6f); v.y = new ParticleSystem.MinMaxCurve(-1.0f, -.25f);
                    var sh = s.shape; sh.enabled = false;
                }
                akar.AddComponent<AnginJalanRaya>().Atur(new[] { kelopak, daun }, new Vector2(-130, 130));
                PrefabUtility.SaveAsPrefabAsset(akar, Akar + "Prefab/" + NamaAngin + ".prefab");
            }
            finally { UnityEngine.Object.DestroyImmediate(akar); }
        }

        private static GameObject Pf(string nama) => AssetDatabase.LoadAssetAtPath<GameObject>(Akar + "Prefab/" + nama + ".prefab") ?? throw new Exception("Prefab belum dibuat: " + nama);

        // ================= Penggantian =================
        private static readonly string[] Seberang = { "Bugenvil_Magenta", "Tabebuya_Pink", "Ketapang", "Bugenvil_Putih", "Trembesi", "Bugenvil_Ungu", "Tabebuya_Putih", "Bugenvil_Campur", "Flamboyan" };
        private static readonly string[] Depan = { "Tabebuya_Pink", "Bugenvil_Magenta", "Flamboyan", "Bugenvil_Campur", "Tabebuya_Putih", "Bugenvil_Putih", "Ketapang", "Bugenvil_Ungu" };
        private static readonly string[] Pinggir = { "Trembesi", "Bugenvil_Magenta", "Tabebuya_Pink", "Bugenvil_Putih", "Flamboyan", "Bugenvil_Ungu" };
        private static readonly string[] Latar = { "Trembesi", "Tabebuya_Pink", "Ketapang", "Flamboyan", "Trembesi", "Bugenvil_Magenta", "Ketapang", "Tabebuya_Putih" };
        private static readonly string[] Sekolah = { "Trembesi", "Bugenvil_Magenta", "Tabebuya_Pink", "Bugenvil_Putih", "Flamboyan", "Bugenvil_Ungu" };

        private static string Pilih(string slot, string induk, int urutan)
        {
            // Tiap ruas jalan (Vegetasi_Luar_Sekolah (n)) digeser supaya urutannya tidak berulang.
            var ruas = 0; var k = induk.LastIndexOf('('); if (k >= 0) int.TryParse(induk.Substring(k + 1).TrimEnd(')'), out ruas);
            // Kamera prolog "Camera Mobil (2)" berdiri di samping pohon ini; butuh tajuk tinggi, bukan yang menjuntai.
            if (ruas == 3 && slot == "Pohon_Seberang_38") return "Tabebuya_Pink";
            var d = slot.StartsWith("Pohon_Seberang") ? Seberang : slot.StartsWith("Pohon_Depan") ? Depan : slot.StartsWith("Pohon_Pinggir") ? Pinggir
                : slot.StartsWith("Pohon_Barat") || slot.StartsWith("Pohon_Timur") || slot.StartsWith("Pohon_Belakang") ? Latar : Sekolah;
            return d[(urutan + ruas * 2) % d.Length];
        }

        private static bool Lama(MeshFilter f)
        {
            if (f.sharedMesh == null) return false; var p = AssetDatabase.GetAssetPath(f.sharedMesh); return MeshLama.Any(p.Contains);
        }

        private static float Tanah(PhysicsScene fisika, Vector3 p, Transform abaikan, float cadangan)
        {
            var terbaik = float.MinValue; var y = 2.2f;
            for (var i = 0; i < 12; i++)
            {
                if (!fisika.Raycast(new Vector3(p.x, y, p.z), Vector3.down, out var h, y + 2f, ~0, QueryTriggerInteraction.Ignore)) break;
                if (!h.collider.transform.IsChildOf(abaikan) && !(h.collider is CapsuleCollider)) { if (h.point.y < 1.3f) terbaik = Mathf.Max(terbaik, h.point.y); break; }
                y = h.point.y - 0.02f;
            }
            return terbaik > -1f ? terbaik : cadangan;
        }

        /// <summary>Ganti pohon di bawah <paramref name="akar"/>; hanya yang memang milik berkas ini bila <paramref name="scene"/>.</summary>
        private static int Ganti(IEnumerable<GameObject> akar, bool scene, StringBuilder log)
        {
            var filter = akar.SelectMany(a => a.GetComponentsInChildren<MeshFilter>(true)).Where(Lama).ToList();
            if (filter.Count == 0) return 0;
            var fisika = filter[0].gameObject.scene.GetPhysicsScene(); Physics.SyncTransforms();
            var hitung = new Dictionary<string, int>(); var ganti = 0; var pohon = new List<GameObject>();
            foreach (var f in filter)
            {
                // Pohon warisan prefab sudah diganti lewat prefabnya.
                if (scene && PrefabUtility.IsPartOfPrefabInstance(f) && PrefabUtility.GetCorrespondingObjectFromOriginalSource(f.gameObject) is GameObject asal &&
                    (AssetDatabase.GetAssetPath(asal) == AreaSekolah || AssetDatabase.GetAssetPath(asal) == LuarSekolah)) { log.AppendLine("  dilewati (prefab): " + f.name); continue; }
                var r = f.GetComponent<MeshRenderer>(); if (r == null) continue;
                var anak = f.name == "Pohon" && f.transform.parent != null; var slot = anak ? f.transform.parent : f.transform; var induk = slot.parent != null ? slot.parent.name : "";
                var golongan = induk + "/" + new string(slot.name.TakeWhile(ch => !char.IsDigit(ch)).ToArray());
                hitung.TryGetValue(golongan, out var urutan); hitung[golongan] = urutan + 1;
                var jenis = Pilih(slot.name, induk, urutan); var b = r.bounds; var aktif = f.gameObject.activeSelf && r.enabled;
                var baru = (GameObject)PrefabUtility.InstantiatePrefab(Pf(jenis), slot);
                baru.name = jenis; baru.SetActive(aktif);
                Tegakkan(baru.transform, slot, b, jenis, Tanah(fisika, new Vector3(slot.position.x, 0, slot.position.z), slot, Mathf.Max(b.min.y, 0.05f)));
                if (anak) UnityEngine.Object.DestroyImmediate(f.gameObject);
                else { UnityEngine.Object.DestroyImmediate(r); UnityEngine.Object.DestroyImmediate(f); GameObjectUtility.SetStaticEditorFlags(slot.gameObject, 0); }
                pohon.Add(baru); ganti++;
            }
            foreach (var v in akar.SelectMany(a => a.GetComponentsInChildren<Transform>(true)).Where(t => t.name.StartsWith(NamaVegetasi)).ToList())
                if (pohon.Any(p => p.transform.IsChildOf(v))) Hias(v, pohon.Where(p => p.transform.IsChildOf(v)).ToList(), fisika);
            log.AppendLine("  " + string.Join(", ", pohon.GroupBy(p => p.name).Select(g => g.Key + " x" + g.Count())));
            return ganti;
        }

        /// <summary>Slot lama terputar 270 derajat dan berskala tak seragam; pohon baru tetap tegak dan proporsional.</summary>
        private static void Tegakkan(Transform t, Transform slot, Bounds lama, string jenis, float tanah)
        {
            var atas = SumbuTerdekat(Quaternion.Inverse(slot.rotation) * Vector3.up);
            var depan = Mathf.Abs(atas.z) > .5f ? Vector3.right : Vector3.forward;
            var putar = Quaternion.LookRotation(depan, atas); t.localRotation = putar;
            var acuan = jenis.StartsWith("Bugenvil") ? 6.6f * Mathf.Clamp(lama.size.y / 11f, .85f, 1.2f) : lama.size.y * .92f;
            var asli = Daftar().First(d => d.nama == jenis).tinggi; var s = Mathf.Clamp(acuan / asli, .55f, 1.3f); var k = slot.lossyScale;
            float Sk(Vector3 e) { var a = putar * e; return s / Mathf.Max(1e-5f, Mathf.Abs(Vector3.Dot(new Vector3(Mathf.Abs(a.x), Mathf.Abs(a.y), Mathf.Abs(a.z)), new Vector3(Mathf.Abs(k.x), Mathf.Abs(k.y), Mathf.Abs(k.z))))); }
            t.localScale = new Vector3(Sk(Vector3.right), Sk(Vector3.up), Sk(Vector3.forward));
            t.position = new Vector3(slot.position.x, tanah, slot.position.z);
        }

        private static Vector3 SumbuTerdekat(Vector3 v)
        {
            Vector3 a = new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));
            return a.x > a.y && a.x > a.z ? new Vector3(Mathf.Sign(v.x), 0, 0) : a.y > a.z ? new Vector3(0, Mathf.Sign(v.y), 0) : new Vector3(0, 0, Mathf.Sign(v.z));
        }

        /// <summary>Perdu bugenvil, guguran bunga di tanah, dan angin untuk satu kelompok vegetasi jalan raya.</summary>
        private static void Hias(Transform v, List<GameObject> pohon, PhysicsScene fisika)
        {
            foreach (var n in new[] { NamaAngin, NamaGugur, NamaPerdu }) { var l = v.Find(n); if (l != null) UnityEngine.Object.DestroyImmediate(l.gameObject); }
            var sel = pohon.Where(p => p.transform.parent.name.StartsWith("Pohon_Seberang")).ToList(); var dep = pohon.Where(p => p.transform.parent.name.StartsWith("Pohon_Depan")).ToList();
            var acak = new System.Random(5); float K(float a, float b) => a + (b - a) * (float)acak.NextDouble();
            var wadah = new GameObject(NamaPerdu); wadah.transform.SetParent(v, false); string[] warna = { "Perdu_Bugenvil_Magenta", "Perdu_Bugenvil_Putih", "Perdu_Bugenvil_Magenta", "Perdu_Bugenvil_Ungu" }; var w = 0;
            foreach (var p in sel.Concat(dep))
            {
                var q = p.transform.position + new Vector3(p.transform.parent.name.StartsWith("Pohon_Depan") ? 5.2f : 6.5f, 0, K(-.4f, .4f));
                var g = (GameObject)PrefabUtility.InstantiatePrefab(Pf(warna[w++ % warna.Length]), wadah.transform);
                g.transform.position = new Vector3(q.x, Tanah(fisika, q, g.transform, p.transform.position.y), q.z); g.transform.rotation = Quaternion.Euler(0, K(0, 360), 0); g.transform.localScale = Vector3.one * K(.8f, 1.1f);
            }

            var daftar = Daftar(); var vs = new List<Vector3>(); var ns = new List<Vector3>(); var cs = new List<Color>(); var us = new List<Vector2>(); var ts = new List<int>();
            foreach (var p in pohon)
            {
                var j = daftar.First(d => d.nama == p.name); if (!j.nama.StartsWith("Tabebuya")) continue; const int petak = 3;
                for (var i = 0; i < 16; i++)
                {
                    var a = K(0, 6.283f); var r = Mathf.Sqrt(K(0.02f, 1)) * j.tinggi * .58f; var q = p.transform.position + new Vector3(Mathf.Cos(a) * r + 1f, 0, Mathf.Sin(a) * r);
                    q.y = Tanah(fisika, q, p.transform, float.MinValue); if (q.y < -1f) continue; q.y += .025f;
                    var s = K(.10f, .17f); var y = K(0, 6.283f); Vector3 x = new Vector3(Mathf.Cos(y), K(-.15f, .15f), Mathf.Sin(y)) * s, z = new Vector3(-Mathf.Sin(y), K(0, .2f), Mathf.Cos(y)) * s; var m = vs.Count; var c = j.gugur[i % j.gugur.Length].linear * K(.8f, 1f); c.a = 1;
                    for (var k = 0; k < 4; k++)
                    {
                        float u = k & 1, t = k / 2; vs.Add(v.InverseTransformPoint(q + x * (u * 2 - 1) + z * (t * 2 - 1) + Vector3.up * .02f)); ns.Add(v.InverseTransformDirection(Vector3.up)); cs.Add(c); us.Add(new Vector2((petak % 2 + u) * .5f, (petak < 2 ? .5f : 0) + t * .5f));
                    }
                    ts.AddRange(new[] { m, m + 2, m + 1, m + 1, m + 2, m + 3 });
                }
            }
            var mesh = new Mesh { name = NamaGugur, indexFormat = IndexFormat.UInt32 }; mesh.SetVertices(vs); mesh.SetNormals(ns); mesh.SetColors(cs); mesh.SetUVs(0, us); mesh.SetTriangles(ts, 0); mesh.RecalculateBounds();
            var kode = new string(Path.GetFileNameWithoutExtension(namaBerkas).Select(ch => char.IsLetterOrDigit(ch) ? ch : '_').ToArray()) + "_" + new string(v.name.Where(char.IsDigit).ToArray());
            var berbagi = namaBerkas.EndsWith(".unity") && pohon.Count == 47 ? AssetDatabase.LoadAssetAtPath<Mesh>(Akar + "Mesh/Gugur_AreaSekolah_.asset") : null; // salinan utuh AreaSekolah
            var gg = new GameObject(NamaGugur); gg.transform.SetParent(v, false); gg.AddComponent<MeshFilter>().sharedMesh = berbagi != null ? berbagi : Simpan(mesh, Akar + "Mesh/Gugur_" + kode + ".asset");
            var gr = gg.AddComponent<MeshRenderer>(); gr.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(Akar + "Material/PohonKota_Gugur.mat"); gr.shadowCastingMode = ShadowCastingMode.Off;

            if (sel.Count == 0) return;
            var zs = sel.Average(p => p.transform.position.z); var zu = pohon.Where(p => !sel.Contains(p) && Mathf.Abs(p.transform.position.z - zs) < 45f).Select(p => p.transform.position.z).DefaultIfEmpty(zs + 30f).Average();
            float x0 = pohon.Min(p => p.transform.position.x) - 8f, x1 = pohon.Max(p => p.transform.position.x) + 8f;
            var an = (GameObject)PrefabUtility.InstantiatePrefab(Pf(NamaAngin), v); an.transform.position = new Vector3((x0 + x1) * .5f, 0, (zs + zu) * .5f); an.transform.rotation = Quaternion.identity;
            var so = new SerializedObject(an.GetComponent<AnginJalanRaya>()); so.FindProperty("rentangX").vector2Value = new Vector2(x0 - x1, x1 - x0) * .5f; so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static string namaBerkas = "";

        /// <summary>
        /// Menipiskan guguran bunga di tanah pada mesh yang sudah dipakai scene: hanya kelopak tabebuya yang disisakan, sedikit, putih-pink.
        /// </summary>
        [MenuItem("Unseen Side/Pohon Kota/4 Tipiskan guguran di tanah")]
        public static void TipiskanGugur()
        {
            Color[] warna = { C("FFF6FA").linear, C("FFDCEA").linear, C("FFB3D3").linear }; var acak = new System.Random(9);
            foreach (var path in Directory.GetFiles(Akar + "Mesh", "Gugur_*.asset"))
            {
                var m = AssetDatabase.LoadAssetAtPath<Mesh>(path.Replace('\\', '/')); if (m == null) continue; var tipis = m.vertexCount < 1000; // sudah tipis: cukup warnanya
                var v = m.vertices; var n = m.normals; var u = m.uv; var vs = new List<Vector3>(); var ns = new List<Vector3>(); var us = new List<Vector2>(); var cs = new List<Color>(); var ts = new List<int>();
                for (var q = 0; q + 3 < v.Length; q += 4)
                {
                    if (u[q].x < .49f || u[q].y > .01f || (!tipis && acak.NextDouble() > .22)) continue; // petak 3 = kelopak
                    var i = vs.Count; var c = warna[acak.Next(3)] * (.85f + .15f * (float)acak.NextDouble()); c.a = 1; for (var k = 0; k < 4; k++) { vs.Add(v[q + k]); ns.Add(n[q + k]); us.Add(u[q + k]); cs.Add(c); }
                    ts.AddRange(new[] { i, i + 2, i + 1, i + 1, i + 2, i + 3 });
                }
                m.Clear(); m.SetVertices(vs); m.SetNormals(ns); m.SetUVs(0, us); m.SetColors(cs); m.SetTriangles(ts, 0); m.RecalculateBounds(); EditorUtility.SetDirty(m);
                Debug.Log(path + ": " + v.Length / 4 + " -> " + vs.Count / 4);
            }
            AssetDatabase.SaveAssets();
        }

        private static ParticleSystem.MinMaxGradient WarnaAcak(Color[] warna)
        {
            var gr = new Gradient { mode = GradientMode.Fixed }; gr.SetKeys(warna.Select((c, i) => new GradientColorKey(c, (i + 1f) / warna.Length)).ToArray(), new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 1) });
            return new ParticleSystem.MinMaxGradient(gr) { mode = ParticleSystemGradientMode.RandomColor };
        }

        /// <summary>Memperbarui prefab yang sudah terpasang di scene tanpa mengganti isinya, supaya posisi dan rentangnya tidak hilang.</summary>
        [MenuItem("Unseen Side/Pohon Kota/5 Perbarui warna tabebuya dan guguran")]
        public static void PerbaruiGuguran()
        {
            foreach (var j in Daftar())
            {
                if (j.nama.StartsWith("Tabebuya") || j.nama.EndsWith("_Putih"))
                    for (var i = 0; i < 3; i++) { var pm = Akar + "Mesh/" + j.nama + "_LOD" + i + ".asset"; Simpan(Buat(j, i), pm); AssetDatabase.SaveAssetIfDirty(AssetDatabase.LoadAssetAtPath<Mesh>(pm)); AssetDatabase.ImportAsset(pm, ImportAssetOptions.ForceUpdate); }
                if (j.tinggi < 4) continue;
                var path = Akar + "Prefab/" + j.nama + ".prefab"; var akar = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var g = akar.transform.Find("Gugur"); if (g == null) continue; var ps = g.GetComponent<ParticleSystem>(); var hijau = j.bunga == null;
                    if (!hijau && !j.nama.StartsWith("Tabebuya"))
                    {
                        var lg = akar.GetComponent<LODGroup>(); var ls = lg.GetLODs(); var pr = g.GetComponent<Renderer>(); for (var i = 0; i < ls.Length; i++) ls[i].renderers = ls[i].renderers.Where(r => r != pr).ToArray();
                        lg.SetLODs(ls); UnityEngine.Object.DestroyImmediate(g.gameObject);
                    }
                    else { var m = ps.main; m.maxParticles = 12; m.startSize = new ParticleSystem.MinMaxCurve(.16f, .27f); m.startColor = WarnaAcak(j.gugur); var e = ps.emission; e.rateOverTime = hijau ? .12f : .5f; }
                    PrefabUtility.SaveAsPrefabAsset(akar, path);
                }
                finally { PrefabUtility.UnloadPrefabContents(akar); }
            }
            var pa = Akar + "Prefab/" + NamaAngin + ".prefab"; var angin = PrefabUtility.LoadPrefabContents(pa);
            try
            {
                var b = angin.transform.Find("Bunga_Bugenvil"); if (b != null) UnityEngine.Object.DestroyImmediate(b.gameObject);
                var kelopak = angin.transform.Find("Kelopak_Tabebuya").GetComponent<ParticleSystem>(); var daun = angin.transform.Find("Daun").GetComponent<ParticleSystem>();
                foreach (var ps in new[] { kelopak, daun }) { var m = ps.main; m.maxParticles = 60; m.startSize = new ParticleSystem.MinMaxCurve(.16f, .27f); }
                var mk = kelopak.main; mk.startColor = WarnaAcak(new[] { C("FFF6FA"), C("FFDCEA"), C("FFB3D3") }); var md = daun.main; md.startColor = WarnaAcak(new[] { C("8CC63A"), C("C9C93A"), C("5FA234") });
                var so = new SerializedObject(angin.GetComponent<AnginJalanRaya>()); var d = so.FindProperty("sistem"); d.arraySize = 2; d.GetArrayElementAtIndex(0).objectReferenceValue = kelopak; d.GetArrayElementAtIndex(1).objectReferenceValue = daun; so.FindProperty("perDetik").floatValue = 6f; so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(angin, pa);
            }
            finally { PrefabUtility.UnloadPrefabContents(angin); }
            AssetDatabase.SaveAssets();
        }

        /// <summary>Jalan raya prolog punya empat ruas pohon; anginnya dijadikan satu supaya tidak putus di antara ruas.</summary>
        private static void SatukanAngin(Transform akar)
        {
            var semua = akar.GetComponentsInChildren<AnginJalanRaya>(true); if (semua.Length < 2) return;
            float x0 = float.MaxValue, x1 = float.MinValue;
            foreach (var a in semua) { var r = new SerializedObject(a).FindProperty("rentangX").vector2Value; x0 = Mathf.Min(x0, a.transform.position.x + r.x); x1 = Mathf.Max(x1, a.transform.position.x + r.y); }
            for (var i = 1; i < semua.Length; i++) UnityEngine.Object.DestroyImmediate(semua[i].gameObject);
            semua[0].transform.position = new Vector3((x0 + x1) * .5f, semua[0].transform.position.y, semua[0].transform.position.z);
            var so = new SerializedObject(semua[0]); so.FindProperty("rentangX").vector2Value = new Vector2(x0 - x1, x1 - x0) * .5f; so.ApplyModifiedPropertiesWithoutUndo();
        }

        [MenuItem("Unseen Side/Pohon Kota/3 Satukan angin jalan raya prolog")]
        public static void SatukanAnginJalanRaya()
        {
            var isi = PrefabUtility.LoadPrefabContents(LuarSekolah);
            try { SatukanAngin(isi.transform); PrefabUtility.SaveAsPrefabAsset(isi, LuarSekolah); } finally { PrefabUtility.UnloadPrefabContents(isi); }
        }

        public static string TerapkanPrefab(string path)
        {
            namaBerkas = path; var log = new StringBuilder(path + "\n"); var isi = PrefabUtility.LoadPrefabContents(path);
            try { var n = Ganti(new[] { isi }, false, log); SatukanAngin(isi.transform); if (n > 0) PrefabUtility.SaveAsPrefabAsset(isi, path); log.AppendLine("  diganti: " + n); }
            finally { PrefabUtility.UnloadPrefabContents(isi); }
            return log.ToString();
        }

        public static string TerapkanScene(string path)
        {
            namaBerkas = path; var log = new StringBuilder(path + "\n"); var s = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var n = Ganti(s.GetRootGameObjects(), true, log); if (n > 0) { EditorSceneManager.MarkSceneDirty(s); EditorSceneManager.SaveScene(s); }
            log.AppendLine("  diganti: " + n); return log.ToString();
        }

        [MenuItem("Unseen Side/Pohon Kota/2 Ganti pohon di prefab lingkungan")]
        public static void GantiPrefab() => Debug.Log(TerapkanPrefab(AreaSekolah) + TerapkanPrefab(LuarSekolah));
    }
}
