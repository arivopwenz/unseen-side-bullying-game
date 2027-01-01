using System;
using System.Collections.Generic;
using System.Linq;
using BullyingGame.Sekolah;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.ProBuilder;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace BullyingGame.EditorTools
{
    public static class LantaiSekolahAuthoring
    {
        const string Root = "Assets/_Game/Art/Environment/BangunanSekolah/";
        const string Library = Root + "MeshLantai.asset";
        const string Prefab = "Assets/_Game/Prefabs/Environment/AreaSekolah.prefab";
        const string Child = "Lantai_Teraso";

        static string TypeOf(MeshRenderer r)
        {
            if (!r.sharedMaterial) return null;
            if (r.sharedMaterial.name == "Lantai")
            {
                if (r.name.StartsWith("lantaiKelas", StringComparison.Ordinal)) return "Kelas";
                if (r.name.StartsWith("lantai-koridor", StringComparison.Ordinal)) return "Koridor";
                if (r.name == "Cube (3)") return "Kantin";
            }
            if (r.sharedMaterial.name == "Entry_Stone_Floor")
            {
                if (r.name == "Lantai_Lorong") return "Lorong";
                if (r.name == "Teras_Toilet") return "Teras";
            }
            return null;
        }

        static Bounds Shape(MeshRenderer r)
        {
            // Prefab assets have no transient ProBuilder mesh until the editor rebuilds them.
            if (!r.TryGetComponent<ProBuilderMesh>(out var pb))
                return r.GetComponent<MeshFilter>().sharedMesh.bounds;
            var points = pb.positions;
            var b = new Bounds(points[0], Vector3.zero);
            foreach (var p in points) b.Encapsulate(p);
            return b;
        }

        [MenuItem("Unseen Side/Bangunan Sekolah/3 Buat tekstur dan material lantai")]
        public static void Textures()
        {
            LantaiSekolahTekstur.Generate(Root + "Tekstur/");
            BangunanSekolahAuthoring.MaterialLantai();
        }

        static int Apply(IEnumerable<GameObject> roots, bool rebuild)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(Root + "Material/Teraso_Sekolah.mat");
            if (!mat || !mat.GetTexture("_Warna")) throw new InvalidOperationException("Buat tekstur lantai terlebih dahulu.");
            var library = AssetDatabase.LoadAssetAtPath<KumpulanMeshSekolah>(Library);
            if (!library)
            {
                library = ScriptableObject.CreateInstance<KumpulanMeshSekolah>();
                AssetDatabase.CreateAsset(library, Library);
            }
            var meshes = AssetDatabase.LoadAllAssetsAtPath(Library).OfType<Mesh>().ToDictionary(m => m.name);
            var built = new HashSet<string>();
            int count = 0;
            var floors = roots.SelectMany(g => g.GetComponentsInChildren<MeshRenderer>(true))
                .Where(r => !PrefabUtility.IsPartOfPrefabInstance(r) && TypeOf(r) != null).ToArray();
            foreach (var r in floors)
            {
                var b = Shape(r);
                var scale = r.transform.lossyScale;
                float x = b.size.x * scale.x, z = b.size.z * scale.z;
                string type = TypeOf(r);
                if (x < 2 || z < 2 || scale.y <= 0) throw new InvalidOperationException("Ukuran lantai " + r.name);
                string key = $"{type}_{Mathf.RoundToInt(x * 1000)}_{Mathf.RoundToInt(z * 1000)}";
                if (!meshes.TryGetValue(key, out var mesh) || (rebuild && !built.Contains(key)))
                {
                    var fresh = new LantaiSekolahMesh(x, z).Make(type);
                    fresh.name = key;
                    if (mesh)
                    {
                        EditorUtility.CopySerialized(fresh, mesh);
                        Object.DestroyImmediate(fresh);
                        BangunanSekolahAuthoring.MuatUlang(mesh);
                        EditorUtility.SetDirty(mesh);
                    }
                    else
                    {
                        mesh = meshes[key] = fresh;
                        AssetDatabase.AddObjectToAsset(mesh, library);
                    }
                    built.Add(key);
                }
                var t = r.transform.Find(Child);
                if (!t)
                {
                    t = new GameObject(Child, typeof(MeshFilter), typeof(MeshRenderer)).transform;
                    t.SetParent(r.transform, false);
                }
                t.localPosition = new Vector3(b.center.x, b.max.y, b.center.z);
                t.localRotation = Quaternion.identity;
                t.localScale = new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);
                t.gameObject.layer = r.gameObject.layer;
                t.GetComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = t.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = mat;
                renderer.enabled = r.enabled;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.renderingLayerMask = r.renderingLayerMask;
                GameObjectUtility.SetStaticEditorFlags(t.gameObject,
                    StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);
                count++;
            }
            if (built.Count != 0)
            {
                EditorUtility.SetDirty(library);
                AssetDatabase.SaveAssetIfDirty(library);
            }
            return count;
        }

        [MenuItem("Unseen Side/Bangunan Sekolah/4 Perbarui lantai AreaSekolah")]
        public static void ApplyPrefab()
        {
            var root = PrefabUtility.LoadPrefabContents(Prefab);
            try
            {
                int count = Apply(new[] { root }, true);
                if (count == 0) throw new InvalidOperationException("Lantai AreaSekolah tidak ditemukan.");
                PrefabUtility.SaveAsPrefabAsset(root, Prefab, out bool saved);
                if (!saved) throw new InvalidOperationException(Prefab);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        // Only use for scenes that own detached copies. Never save unrelated live edits.
        public static int ApplyScene(string path)
        {
            var scene = SceneManager.GetSceneByPath(path);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            else if (scene.isDirty) throw new InvalidOperationException("Scene belum disimpan: " + path);
            try
            {
                int count = Apply(scene.GetRootGameObjects(), false);
                if (count > 0)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException(path);
                }
                return count;
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
        }
    }
}
