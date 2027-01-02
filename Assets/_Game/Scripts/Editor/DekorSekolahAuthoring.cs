using System;
using System.Collections.Generic;
using System.Linq;
using BullyingGame.Sekolah;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace BullyingGame.EditorTools
{
    public static class DekorSekolahAuthoring
    {
        const string Root = "Assets/_Game/Art/Environment/BangunanSekolah/";
        const string Library = Root + "MeshDekor.asset";
        const string Prefab = "Assets/_Game/Prefabs/Environment/AreaSekolah.prefab";
        const string Mat = Root + "Material/KaryaSiswa.mat";
        const string Art = Root + "Tekstur/KaryaSiswa.png";

        static Material PrintMaterial(Material trim)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(Art);
            if (importer.wrapMode != TextureWrapMode.Clamp || importer.anisoLevel != 4)
            {
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.anisoLevel = 4;
                importer.mipmapEnabled = true;
                importer.alphaSource = TextureImporterAlphaSource.None;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(Mat);
            if (!mat)
            {
                mat = new Material(trim);
                AssetDatabase.CreateAsset(mat, Mat);
            }
            mat.SetTexture("_Warna", AssetDatabase.LoadAssetAtPath<Texture2D>(Art));
            mat.SetFloat("_SatuSisi", 0);
            mat.SetFloat("_PakaiUV", 1);
            mat.SetFloat("_Ubin", 1);
            mat.SetTexture("_Masker", null);
            mat.SetFloat("_KuatNormal", .06f);
            mat.SetFloat("_Halus", .16f);
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssetIfDirty(mat);
            return mat;
        }

        // A unit cube stretches its UVs across the entire roadside strip.
        static void RoadsideGrass(MeshRenderer[] all)
        {
            const string path = Root + "Material/Rumput_Pagar.mat";
            var grass = AssetDatabase.LoadAssetAtPath<Material>(path);
            foreach (var patch in all.Where(t => t.name == "Planter_Depan_Kiri_Rumput" || t.name == "Planter_Depan_Kanan_Rumput"))
            {
                if (!patch.sharedMaterial || patch.sharedMaterial.name != "M_YFGM_Grass05") continue;
                if (!grass)
                {
                    grass = new Material(patch.sharedMaterial) { mainTextureScale = new Vector2(26.2f, 1) };
                    AssetDatabase.CreateAsset(grass, path);
                }
                patch.sharedMaterial = grass;
            }
        }

        // Coordinates measured relative to each original slab. Detached sets can have different offsets.
        static int Apply(GameObject[] roots, bool rebuild)
        {
            var trim = AssetDatabase.LoadAssetAtPath<Material>(Root + "Material/Lis_Sekolah.mat");
            var print = rebuild ? PrintMaterial(trim) : AssetDatabase.LoadAssetAtPath<Material>(Mat);
            var library = AssetDatabase.LoadAssetAtPath<KumpulanMeshSekolah>(Library);
            if (!library && rebuild)
            {
                library = ScriptableObject.CreateInstance<KumpulanMeshSekolah>();
                AssetDatabase.CreateAsset(library, Library);
            }
            if (!print || !library) throw new InvalidOperationException("Perbarui prefab sekolah terlebih dahulu.");
            var meshes = AssetDatabase.LoadAllAssetsAtPath(Library).OfType<Mesh>().ToDictionary(m => m.name);
            var all = roots.SelectMany(g => g.GetComponentsInChildren<MeshRenderer>(true)).ToArray();
            DaunPaving scatter = null;
            var leafMaterial = AssetDatabase.LoadAssetAtPath<Material>(DaunPaving.Path + ".mat");
            if (!leafMaterial) throw new InvalidOperationException(DaunPaving.Path);
            int count = 0;
            foreach (var r in all.Where(r => r.transform.Find("Lantai_Teraso") && !PrefabUtility.IsPartOfPrefabInstance(r)))
            {
                Vector3 anchor = Vector3.zero;
                void Place(string id, Vector3 center, Func<Mesh> generate, bool dynamicLeaves = false)
                {
                    if (!meshes.TryGetValue(id, out var mesh) || rebuild)
                    {
                        var fresh = generate();
                        if (mesh)
                        {
                            EditorUtility.CopySerialized(fresh, mesh);
                            Object.DestroyImmediate(fresh);
                            BangunanSekolahAuthoring.MuatUlang(mesh);
                            EditorUtility.SetDirty(mesh);
                        }
                        else
                        {
                            mesh = meshes[id] = fresh;
                            AssetDatabase.AddObjectToAsset(mesh, library);
                        }
                        EditorUtility.SetDirty(library);
                    }
                    string name = "Dekor_" + id;
                    var t = r.transform.Find(name);
                    if (!t)
                    {
                        t = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)).transform;
                        t.SetParent(r.transform, false);
                    }
                    t.localRotation = Quaternion.identity;
                    var s = r.transform.lossyScale;
                    t.localScale = new Vector3(1 / s.x, 1 / s.y, 1 / s.z);
                    t.localPosition = Vector3.Scale(center - anchor, t.localScale);
                    if (r.name == "lantaiKelas (1)")
                    {
                        t.localRotation = Quaternion.Euler(0, 90, 0);
                        t.localPosition = t.localRotation * t.localPosition;
                    }
                    t.gameObject.layer = r.gameObject.layer;
                    t.GetComponent<MeshFilter>().sharedMesh = mesh;
                    var renderer = t.GetComponent<MeshRenderer>();
                    if (dynamicLeaves)
                    {
                        renderer.sharedMaterial = leafMaterial;
                        if (!t.TryGetComponent(out BullyingGame.Interaction.FootstepLeaves _))
                            t.gameObject.AddComponent<BullyingGame.Interaction.FootstepLeaves>();
                    }
                    else renderer.sharedMaterials = mesh.subMeshCount == 2 ? new[] { trim, print } : new[] { trim };
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                    renderer.lightProbeUsage = LightProbeUsage.Off;
                    renderer.renderingLayerMask = r.renderingLayerMask;
                    GameObjectUtility.SetStaticEditorFlags(t.gameObject, dynamicLeaves ? 0 : StaticEditorFlags.OccludeeStatic);
                    count++;
                }

                void Wall(string id, float x, float z, Action<PajanganSekolah> draw)
                {
                    var center = new Vector3(x, 3, z);
                    Place(id, center, () => {
                        var model = new PajanganSekolah();
                        draw(model);
                        return model.Finish(id, center);
                    });
                }
                void Bed(string id, float x, float z, Action<KebunSekolah> draw)
                {
                    var center = new Vector3(x, 0, z);
                    Place(id, center, () => {
                        var model = new KebunSekolah();
                        draw(model);
                        return model.Finish(id, center);
                    });
                }

                switch (r.name)
                {
                    case "lantaiKelas":
                        anchor = new Vector3(-15.43975f, .05152f, 30.4164f);
                        Wall("VIII_A", 26, 31, m => m.Classroom(0, 16.60f, 36.11f, false));
                        Wall("VIII_B", 5, 31, m => m.Classroom(1, -5.155f, 15.87f, false));
                        Wall("VIII_C", -16, 31, m => m.Classroom(2, -26.94f, -5.895f, true));
                        Wall("VIII_D", -38, 31, m => m.Classroom(3, -48.19f, -27.68f, true));
                        Wall("Koridor", -14, 23, m => m.Corridor());
                        break;
                    case "lantaiKelas (1)":
                        anchor = new Vector3(54.51f, .05152f, -16.359f);
                        Wall("Koridor_BK", 49, 26, m => m.BK());
                        break;
                    case "Cube (3)":
                        anchor = new Vector3(-64.54736f, .26f, .85101f);
                        Wall("Kantin", -64, 14, m => m.Cafeteria());
                        Wall("Latar_Taman", -65, 43, m => m.GardenWall());
                        Bed("Trembesi", -44, 10, m => m.BesideCanteen());
                        Bed("Taman_Timur", 33, -5, m => m.East());
                        Bed("Taman_Bangku_Tepi", -65, 31, m => m.BehindCanteen());
                        Bed("Kelas_A", 17, 13, m => m.ClassBeds(17.0215f, -1));
                        Bed("Kelas_B", 3, 13, m => m.ClassBeds(3.3204f, 1));
                        Bed("Kelas_C", -17, 13, m => m.ClassBeds(-17.4876f, 1));
                        Bed("Kelas_D", -31, 13, m => m.ClassBeds(-31.1886f, -1));
                        Bed("Belakang_Kantin", -65, 32, m => {
                            m.LowBed(-70.6f, 31.9f, 3.8f, 10, 1);
                            m.LowBed(-59.6f, 31.9f, 3.8f, 10, -1);
                        });
                        Bed("Tepi_Lapangan", -6, -23, m => {
                            m.LowBed(-17.6f, -22.6f, 6, 1.4f, -1);
                            m.LowBed(6.4f, -22.6f, 6, 1.4f, 1);
                        });
                        bool full = all.Any(t => t.name == "Tanah_Pohon_Eksisting");
                        if (full)
                        {
                            Bed("Perpustakaan", 28, -27, m => m.LowBed(27.7f, -27.3f, 6.6f, 6.6f, -1));
                            Bed("Toilet", -44, -30, m => m.LowBed(-43.6f, -29.9f, 6.5f, 6, 1));
                        }
                        if (all.Any(t => t.name == "Planter_Depan_Kiri_Border"))
                        {
                            RoadsideGrass(all);
                            Bed("Pagar_Kiri", -51, -49, m => m.Front(-51.1f));
                            Bed("Pagar_Kanan", 40, -49, m => m.Front(39.9f));
                        }

                        void Leaves(string name, float x, float z, params (float, float, float, float, int)[] groups)
                        {
                            var center = new Vector3(x, 0, z);
                            string id = "Daun_" + name;
                            Place(id, center, () => (scatter ??= new DaunPaving()).Patch(id, center, groups), true);
                        }
                        Leaves("Trembesi", -44, 10, (-44,10,5.9f,3.56f,85), (-47,7.8f,3.7f,1,45),
                            (-40,10,3.4f,2.6f,35), (-49.8f,13,2.8f,2.6f,23));
                        Leaves("Kantin", -51, -6, (-50.88f,-9.92f,1.74f,5.1f,67), (-51.4f,-2, .93f,6,38),
                            (-51.4f,4,1.16f,3.6f,33), (-53,-13,3.9f,3.4f,29));
                        Leaves("Barat", -38, -5, (-38.3f,-10.9f,1.99f,6,85), (-37.1f,-4,1.76f,5.2f,39),
                            (-39,1.5f,1.25f,6.4f,49), (-36.48f,6,1.28f,4,23));
                        Leaves("Bangku", -65, 31, (-65,30.44f,3.16f,6,91), (-70,25.1f,4,1.42f,38),
                            (-59.5f,25.33f,4,1.31f,42), (-68,38.37f,6.2f,1.23f,35), (-58,38.9f,4,1.61f,33));
                        Leaves("Sela", -51, 23, (-51.7f,25,2.01f,8.4f,54), (-50.6f,15,2.97f,1.6f,33),
                            (-52.31f,36,2.36f,4.25f,39));
                        Leaves("Timur", 26, -4, (26.6f,2.1f,1.99f,4.9f,65), (24,-2.43f,1.86f,6.1f,43),
                            (26.78f,-11,1.82f,4.7f,72), (24.31f,8.1f,2,5,38));
                        Leaves("BK", 40, -2, (39.32f,-12.45f,1.54f,4.1f,54), (40.1f,-5.1f,2.21f,4.8f,39),
                            (39.68f,3.7f,2.03f,4.54f,46), (35.1f,10.4f,6.5f,3.48f,38));
                        Leaves("Utara", -12, 13, (-38.9f,13,1.93f,2.7f,24), (-23.9f,14, .66f,1.91f,17),
                            (-6.81f,13.7f,3.56f,1.59f,32), (10.1f,12.7f,.82f,2.08f,16));
                        Leaves("Gerbang", -7, -19, (-25.9f,-20.45f,4.37f,3.88f,43),
                            (-14,-18.8f,7,2.25f,46), (-9,-22,3.94f,2.93f,30),
                            (3.6f,-18.6f,6.2f,2.8f,35), (13.4f,-21.2f,3.85f,3.48f,44));
                        if (full)
                        {
                            Leaves("Toilet", -43, -26, (-43.5f,-24.5f,6.6f,2,61), (-37,-28,2.54f,5.3f,56),
                                (-49.9f,-30,2.6f,6.7f,55), (-44,-35.4f,7.8f,2.11f,37), (-35,-19,5,5,33));
                            Leaves("Baca", 27, -24, (20.55f,-27.84f,3.34f,6.1f,72), (25,-20.18f,7.44f,3.42f,81),
                                (34.9f,-25,3.1f,6.55f,53), (26,-33.6f,6,2.48f,51));
                            Leaves("Pagar", -24, -41, (-30.6f,-38,3.56f,6.01f,36), (-18,-40.2f,9.8f,3.62f,54));
                            Leaves("Masuk", 17, -41, (10.6f,-40.85f,8.8f,3.72f,49), (23,-39,6,3.64f,31));
                        }
                        break;
                    case "Lantai_Lorong":
                        anchor = new Vector3(-5.85f, .08f, -30.399f);
                        Wall("Lorong", -6, -34.52f, m => m.Entrance());
                        break;
                }
            }
            AssetDatabase.SaveAssetIfDirty(library);
            return count;
        }

        [MenuItem("Unseen Side/Bangunan Sekolah/5 Perbarui pajangan dan taman")]
        static void UpdatePrefab() => ApplyPrefab();

        public static int ApplyPrefab()
        {
            var root = PrefabUtility.LoadPrefabContents(Prefab);
            try
            {
                int count = Apply(new[] { root }, true);
                if (count == 0) throw new InvalidOperationException(Prefab);
                PrefabUtility.SaveAsPrefabAsset(root, Prefab, out bool saved);
                if (!saved) throw new InvalidOperationException(Prefab);
                return count;
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        public static int ApplyScene(string path)
        {
            var scene = SceneManager.GetSceneByPath(path);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            else if (scene.isDirty) throw new InvalidOperationException("Scene belum disimpan: " + path);
            try
            {
                int count = Apply(scene.GetRootGameObjects(), false);
                if (count > 0 && !EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException(path);
                return count;
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
        }
    }
}
