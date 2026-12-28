using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BullyingGame.EditorTools
{
    /// <summary>Memotret wajah karakter di Unity dengan ekspresi tertentu, tanpa menyentuh scene yang sedang dibuka.</summary>
    public static class FacePreview
    {
        public static readonly (string name, (string shape, float weight)[] shapes)[] Poses =
        {
            ("diam", new (string, float)[0]),
            ("kedip", new[] { ("Kedip_L", 1f), ("Kedip_R", 1f) }),
            ("bicara", new[] { ("MulutA", 1f) }),
            ("senyum", new[] { ("Senyum", 1.6f), ("AlisNaik", .4f) }),
            ("senang", new[] { ("Senyum", 1.3f), ("MataSenyum", 1f), ("AlisNaik", .7f), ("MulutA", .55f) }),
            ("marah", new[] { ("AlisMarah", 1.6f), ("Cemberut", 1.3f), ("Kedip_L", .2f), ("Kedip_R", .2f) }),
            ("sedih", new[] { ("AlisSedih", 1.6f), ("Cemberut", 1.5f), ("Kedip_L", .35f), ("Kedip_R", .35f) }),
            ("kaget", new[] { ("MataLebar", 1.4f), ("AlisNaik", 1.5f), ("MulutO", .9f) }),
            ("panik", new[] { ("AlisSedih", 1.7f), ("AlisNaik", .6f), ("MataLebar", 1.3f), ("Cemberut", 1.1f), ("MulutA", .25f), ("MulutE", .6f) }),
            ("khawatir", new[] { ("AlisSedih", 1.4f), ("AlisNaik", .3f), ("Cemberut", .9f), ("MataLebar", .3f) }),
            ("mengejek", new[] { ("Senyum", 1.6f), ("AlisMarah", 1.1f), ("Kedip_L", .35f), ("Kedip_R", .35f) }),
            ("kecewa", new[] { ("AlisSedih", 1.1f), ("Cemberut", 1.6f), ("Kedip_L", .5f), ("Kedip_R", .5f) }),
            ("lega", new[] { ("Senyum", 1.4f), ("AlisSedih", .9f), ("Kedip_L", .15f), ("Kedip_R", .15f) })
        };

        public static void Shoot(string character, string file, int size = 300, Texture2D skinTexture = null)
        {
            string wajah = "Assets/_Game/Art/Characters/Wajah/" + character + ".wajah";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(wajah);
            var extra = AssetDatabase.LoadAssetAtPath<Material>(wajah);
            var scene = EditorSceneManager.NewPreviewScene();
            var sheet = new Texture2D(size * Poses.Length, size, TextureFormat.RGB24, false);
            var target = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            try
            {
                var model = (GameObject)PrefabUtility.InstantiatePrefab(
                    AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Art/Characters/" + FaceImporter.Sources[character]), scene);
                var skin = model.GetComponentInChildren<SkinnedMeshRenderer>();
                Renderer renderer = skin ? skin : model.GetComponentInChildren<MeshRenderer>();
                var body = renderer.sharedMaterial;
                if (!skin)
                {
                    var go = renderer.gameObject;
                    Object.DestroyImmediate(renderer);
                    skin = go.AddComponent<SkinnedMeshRenderer>();
                }
                body = new Material(body);
                if (skinTexture) { body.SetTexture("_BaseMap", skinTexture); body.SetColor("_BaseColor", Color.white); }
                skin.sharedMesh = mesh;
                skin.sharedMaterials = new[] { body, extra };
                var baked = new Mesh();
                skin.BakeMesh(baked, true);
                skin.enabled = false;
                var still = new GameObject("beku");                                  // skin hanya diperbarui sekali per frame, jadi tiap pose dibekukan
                SceneManagerMove(still, scene);
                still.transform.SetParent(skin.transform, false);
                still.AddComponent<MeshFilter>().sharedMesh = baked;
                still.AddComponent<MeshRenderer>().sharedMaterials = skin.sharedMaterials;
                Bounds Extra()
                {
                    var points = baked.vertices; var used = baked.GetTriangles(1);
                    var b = new Bounds(still.transform.TransformPoint(points[used[0]]), Vector3.zero);
                    foreach (int i in used) b.Encapsulate(still.transform.TransformPoint(points[i]));
                    return b;
                }
                var whole = still.GetComponent<MeshRenderer>().bounds;
                float height = Mathf.Max(whole.size.x, whole.size.y, whole.size.z);
                var focus = Extra().center + Vector3.up * height * .045f;

                var lamp = new GameObject("lampu").AddComponent<Light>();
                SceneManagerMove(lamp.gameObject, scene);
                lamp.type = LightType.Directional; lamp.intensity = 1.3f; lamp.transform.rotation = Quaternion.Euler(25, 155, 0);
                var camera = new GameObject("kamera").AddComponent<UnityEngine.Camera>();
                SceneManagerMove(camera.gameObject, scene);
                camera.scene = scene; camera.orthographic = true; camera.orthographicSize = height * .14f;
                camera.transform.position = focus + Front(baked, still.transform) * height * 2f;
                camera.transform.rotation = Quaternion.LookRotation(-Front(baked, still.transform), Vector3.up);
                camera.nearClipPlane = .01f; camera.farClipPlane = height * 5f; camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(.35f, .4f, .45f); camera.targetTexture = target;

                for (int p = 0; p < Poses.Length; p++)
                {
                    for (int i = 0; i < mesh.blendShapeCount; i++) skin.SetBlendShapeWeight(i, 0f);
                    float closed = 0f, open = 0f;
                    foreach (var (shape, weight) in Poses[p].shapes)
                    {
                        int i = mesh.GetBlendShapeIndex(shape);
                        if (i >= 0) skin.SetBlendShapeWeight(i, weight * 100f);
                        if (shape is "Kedip_L" or "MataSenyum") closed += weight;
                        if (shape == "MulutA") open = weight;
                    }
                    int eyes = mesh.GetBlendShapeIndex("MataBuka");
                    if (eyes >= 0) skin.SetBlendShapeWeight(eyes, 100f * Mathf.Clamp01(1f - closed));
                    if (FaceSetup.OpenMouth(character)) skin.SetBlendShapeWeight(mesh.GetBlendShapeIndex("MulutTutup"), 100f * (1f - open));
                    skin.BakeMesh(baked, true);
                    camera.Render();
                    RenderTexture.active = target;
                    sheet.ReadPixels(new Rect(0, 0, size, size), size * p, 0);
                }
                sheet.Apply();
                File.WriteAllBytes(file, sheet.EncodeToJPG(88));
            }
            finally
            {
                RenderTexture.active = null;
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(sheet);
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private static Vector3 Front(Mesh baked, Transform at)
        {
            var normals = baked.normals; var sum = Vector3.zero;
            foreach (int i in baked.GetTriangles(1)) sum += normals[i];
            var front = at.TransformDirection(sum); front.y = 0f;
            return front.sqrMagnitude > 1e-6f ? front.normalized : Vector3.forward;
        }

        private static void SceneManagerMove(GameObject go, UnityEngine.SceneManagement.Scene scene) =>
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, scene);
    }
}
