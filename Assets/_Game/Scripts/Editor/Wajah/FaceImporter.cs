using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;
using UnityEngine.Rendering;

namespace BullyingGame.EditorTools
{
    /// <summary>
    /// Berkas .wajah (dibuat Tools/WajahKarakter/export.py) menjadi salinan mesh karakter yang bisa berkedip dan berekspresi.
    /// FBX, rig, dan animasi aslinya tidak diubah.
    /// </summary>
    [ScriptedImporter(10, "wajah")]
    public sealed class FaceImporter : ScriptedImporter
    {
        private const string Root = "Assets/_Game/Art/Characters/";

        public static readonly Dictionary<string, string> Sources = new()
        {
            ["Aji"] = "Model/Aji/karakter_utama.fbx",
            ["AyahAji"] = "Model/Bapak Aji/Meshy_AI_Friendly_T_Pose_Gentleman_20261030_texture_fbx/AyahAji_MIXAMO (2).fbx",
            ["AyahMemet"] = "Animation/Animation Ibu dan Ayah Memet/AyahMemetHD.fbx",
            ["BimaBaru"] = "Model/new-bima/LittleScholarInBlue_Mixamo@Idle.fbx",
            ["BuRatna"] = "Animation/Ibu Guru Animations/IbuGuru@Idle.fbx",
            ["Fatimah"] = "Model/Fatimah/Fatimah_Mixamo (1)@Happy Idle + With Skin.fbx",
            ["IbuKantin"] = "Animation/Ibu Kantin/IbuKantin@Standing Idle.fbx",
            ["IbuMemet"] = "Animation/Animation Ibu dan Ayah Memet/IbuMemet.fbx",
            ["Laura"] = "Animation/Laura/KarakterCewek_MIXAMO@Idle.fbx",
            ["Memet"] = "Animation/Memet/nakal@Warrior Idle_new.fbx",
            ["Nando"] = "Model/Nando/Nando_withskin.fbx",
            ["PakArif"] = "Model/Pak Arif/Meshy_AI_Stern_Officer_in_T_Pose_20261030_texture_fbx/Meshy_AI_Stern_Officer_in_T_Pose_20261030_texture.fbx",
            ["PakBeni"] = "Model/Pak Beni/Meshy_AI_Khaki_Guardian_20261030_texture_fbx/Meshy_AI_Khaki_Guardian_20261030_texture.fbx",
            ["PakJaya"] = "Model/Pak Beni/Meshy_AI_Khaki_Guardian_20261030_texture_fbx/Meshy_AI_Khaki_Guardian_20261030_texture.fbx",
            ["PakDamar"] = "Model/Guru BK/PakDamar.fbx",
            ["RaditTanpaKacamata"] = "Model/set radit/LittleSchoolHero_Mixamo@Injured Idle.fbx",
            ["Raka"] = "Animation/Raka/nakal2@Unarmed Idle 01_withskin.fbx",
            ["Sahrul"] = "Model/Sahrul/Sahrul_Mixamo@Idle-withskin.fbx",
            ["Sikka"] = "Model/Sikka/Sikka-withskin.fbx",
            ["Vivi"] = "Model/Vivi/Vivi_Mixamo@Talking + with skin.fbx"
        };

        // Mesh rapi pengganti isi FBX: normal wajah Bima di FBX mentah menimbulkan bercak di dagu dan hidung.
        private static readonly Dictionary<string, string> Clean = new() { ["BimaBaru"] = Root + "Model/new-bima/Bima.asset" };

        // Mesh jadi dengan UV baru: bentuk, rig, dan ekspresinya sama, tetapi potongan teksturnya berjarak sehingga warnanya tidak bocor
        // menjadi bercak. Pasangan teksturnya <nama>_halus.png di folder yang sama; keduanya harus diganti bersama.
        private static readonly Dictionary<string, string> Smooth = new()
        {
            ["Aji"] = Root + "Wajah/Halus/Aji.asset",
            ["Raka"] = Root + "Wajah/Halus/Raka.asset",
            ["Memet"] = Root + "Wajah/Halus/Memet.asset"
        };

        // Mesh tanpa rangka yang dibekukan dalam sebuah pose: wajah dari model sumber dipindahkan ke kepala pada pose itu.
        private static readonly Dictionary<string, string> Posed = new()
        {
            ["PakJaya"] = "Assets/_Game/Art/Characters/Pak Jaya/Pak Jaya - Berdiri.asset"
        };

        private static string Source(string path) =>
            Sources.TryGetValue(Path.GetFileNameWithoutExtension(path), out var s) ? Root + s : null;

        private static string[] GatherDependenciesFromSourceFile(string path)
        {
            string source = Source(path);
            if (source == null) return Array.Empty<string>();
            string name = Path.GetFileNameWithoutExtension(path);
            return Clean.TryGetValue(name, out var clean) || Posed.TryGetValue(name, out clean) || Smooth.TryGetValue(name, out clean)
                ? new[] { source, Path.ChangeExtension(path, ".png"), clean }
                : new[] { source, Path.ChangeExtension(path, ".png") };
        }

        public override void OnImportAsset(AssetImportContext ctx)
        {
            string source = Source(ctx.assetPath), atlas = Path.ChangeExtension(ctx.assetPath, ".png");
            if (source == null) { ctx.LogImportError("Tidak ada FBX sumber untuk " + ctx.assetPath); return; }
            ctx.DependsOnArtifact(source);
            ctx.DependsOnArtifact(atlas);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(source);
            var renderer = model ? model.GetComponentInChildren<Renderer>(true) : null;
            var original = renderer is SkinnedMeshRenderer skin ? skin.sharedMesh :
                renderer ? renderer.GetComponent<MeshFilter>().sharedMesh : null;
            if (Clean.TryGetValue(Path.GetFileNameWithoutExtension(ctx.assetPath), out var clean))
            {
                ctx.DependsOnArtifact(clean);
                var tidy = AssetDatabase.LoadAssetAtPath<Mesh>(clean);
                if (tidy) original = tidy;
            }
            if (!original) { ctx.LogImportError("Mesh tidak ditemukan di " + source); return; }

            string smoothPath = Smooth.GetValueOrDefault(Path.GetFileNameWithoutExtension(ctx.assetPath));
            if (smoothPath != null) ctx.DependsOnArtifact(smoothPath);
            var smooth = smoothPath != null ? AssetDatabase.LoadAssetAtPath<Mesh>(smoothPath) : null;
            if (smooth)
            {
                var copy = Instantiate(smooth);
                copy.name = "Wajah_" + Path.GetFileNameWithoutExtension(ctx.assetPath);
                Finish(ctx, copy, renderer, atlas);
                return;
            }

            var mesh = Build(original, ctx.assetPath, out float matched);
            if (matched < .999f) ctx.LogImportWarning($"{ctx.assetPath}: hanya {matched:P1} titik wajah cocok dengan {source}");
            if (Posed.TryGetValue(Path.GetFileNameWithoutExtension(ctx.assetPath), out var posePath))
            {
                ctx.DependsOnArtifact(posePath);
                var pose = AssetDatabase.LoadAssetAtPath<Mesh>(posePath);
                if (!pose || pose.vertexCount != original.vertexCount) { ctx.LogImportError("Pose tidak cocok: " + posePath); return; }
                mesh = Repose(mesh, original, pose, out float miss);
                if (miss > .002f) ctx.LogImportWarning($"{ctx.assetPath}: kepala pada pose meleset {miss:P2} dari tinggi badan");
            }
            Finish(ctx, Slim(mesh), renderer, atlas);
        }

        private static void Finish(AssetImportContext ctx, Mesh mesh, Renderer renderer, string atlas)
        {
            ctx.AddObjectToAsset("mesh", mesh);
            ctx.SetMainObject(mesh);

            var material = new Material(renderer.sharedMaterial) { name = mesh.name + "_Mulut" };
            foreach (var property in material.GetTexturePropertyNames()) material.SetTexture(property, null);
            foreach (var keyword in new[] { "_NORMALMAP", "_METALLICSPECGLOSSMAP", "_OCCLUSIONMAP", "_EMISSION" }) material.DisableKeyword(keyword);
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(atlas));
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Smoothness", .3f);
            ctx.AddObjectToAsset("material", material);
        }

        private static string Text(BinaryReader r) => Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32()));
        private static int[] Ints(BinaryReader r, int n) { var a = new int[n]; Buffer.BlockCopy(r.ReadBytes(n * 4), 0, a, 0, n * 4); return a; }
        private static float[] Floats(BinaryReader r, int n) { var a = new float[n]; Buffer.BlockCopy(r.ReadBytes(n * 4), 0, a, 0, n * 4); return a; }

        private static Vector3[] Vectors(BinaryReader r, int n)
        {
            var f = Floats(r, n * 3);
            var v = new Vector3[n];
            for (int i = 0; i < n; i++) v[i] = new Vector3(-f[i * 3], f[i * 3 + 1], f[i * 3 + 2]);   // sumbu X FBX dibalik oleh Unity
            return v;
        }

        private static Mesh Build(Mesh original, string path, out float matched)
        {
            using var r = new BinaryReader(new MemoryStream(File.ReadAllBytes(path)));
            if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "WJH2") throw new InvalidDataException(path);
            string name = Text(r);
            var points = Vectors(r, r.ReadInt32());
            int splitCount = r.ReadInt32();
            var splits = Ints(r, splitCount * 2);
            var bulge = Vectors(r, splitCount);
            int shapeCount = r.ReadInt32();
            var shapes = new List<(string name, int[] index, Vector3[] delta)>();
            for (int i = 0; i < shapeCount; i++) { string s = Text(r); int n = r.ReadInt32(); shapes.Add((s, Ints(r, n), Vectors(r, n))); }
            int extraCount = r.ReadInt32(), extraFaces = r.ReadInt32();
            var extraPoints = Vectors(r, extraCount);
            var extraNormals = Vectors(r, extraCount);
            var extraUv = Floats(r, extraCount * 2);
            var extraTriangles = Ints(r, extraFaces * 3);
            var extraShapes = new Dictionary<string, Vector3[]>();
            for (int i = r.ReadInt32(); i > 0; i--) { string s = Text(r); extraShapes[s] = Vectors(r, extraCount); }

            int tidyCount = r.ReadInt32();
            var tidyPoints = Vectors(r, tidyCount);
            var tidyNormals = Vectors(r, tidyCount);
            var tidyWeights = Floats(r, tidyCount);
            var splitNormals = Vectors(r, splitCount);
            var splitWeights = Floats(r, splitCount);
            int nudgeCount = r.BaseStream.Position < r.BaseStream.Length ? r.ReadInt32() : 0;   // titik mencuat yang digeser
            var nudged = Ints(r, nudgeCount);
            var nudge = Vectors(r, nudgeCount);

            var vertices = new List<Vector3>(original.vertices);
            var normals = new List<Vector3>(original.normals);
            var tangents = new List<Vector4>(original.tangents);
            var uv = new List<Vector2>(original.uv);
            var weights = new List<BoneWeight>(original.boneWeights);
            bool skinned = weights.Count == vertices.Count;

            // 1. Cocokkan titik FBX di Unity dengan titik di Blender lewat posisinya.
            var size = original.bounds.size;
            float height = Mathf.Max(size.x, size.y, size.z), cell = height * 2e-5f;
            Vector3Int Key(Vector3 p) => new(Mathf.FloorToInt(p.x / cell), Mathf.FloorToInt(p.y / cell), Mathf.FloorToInt(p.z / cell));
            var at = new Dictionary<Vector3Int, List<int>>();
            for (int i = 0; i < vertices.Count; i++)
            {
                var key = Key(vertices[i]);
                if (!at.TryGetValue(key, out var list)) at[key] = list = new List<int>(2);
                list.Add(i);
            }
            void Near(Vector3 p, List<int> found)
            {
                found.Clear();
                var key = Key(p);
                for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++) for (int z = -1; z <= 1; z++)
                    if (at.TryGetValue(key + new Vector3Int(x, y, z), out var list))
                        foreach (int i in list) if ((vertices[i] - p).sqrMagnitude < cell * cell * .25f) found.Add(i);
            }
            var hits = new List<int>();
            float scale = 1f; int best = -1;
            foreach (float s in new[] { 1f, .01f, 100f })
            {
                int count = 0;
                for (int i = 0; i < points.Length; i += Mathf.Max(1, points.Length / 200)) { Near(points[i] * s, hits); if (hits.Count > 0) count++; }
                if (count > best) { best = count; scale = s; }
            }
            var id = new List<int>(vertices.Count);
            var distance = new float[vertices.Count];
            for (int i = 0; i < vertices.Count; i++) { id.Add(-1); distance[i] = float.MaxValue; }
            int okay = 0;
            for (int p = 0; p < points.Length; p++)
            {
                Near(points[p] * scale, hits);
                if (hits.Count > 0) okay++;
                foreach (int i in hits)
                {
                    float d = (vertices[i] - points[p] * scale).sqrMagnitude;
                    if (d < distance[i]) { distance[i] = d; id[i] = p; }          // titik kembar: indeks pertama yang dipakai
                }
            }
            matched = okay / (float)Mathf.Max(1, points.Length);

            // Kulit wajah memakai arah cahaya yang sudah dihaluskan; tangent nol mematikan normal map di sana, sumber bercak bergerigi.
            for (int p = 0; p < tidyCount; p++)
            {
                Near(tidyPoints[p] * scale, hits);
                foreach (int i in hits)
                {
                    normals[i] = Vector3.Slerp(normals[i], tidyNormals[p], tidyWeights[p]).normalized;
                    if (tidyWeights[p] > .3f) tangents[i] = new Vector4(0, 0, 0, tangents[i].w);
                }
            }

            // 2. Padatkan mesh ringan: belah rusuk dengan urutan yang sama seperti di Blender.
            var triangles = new List<int>(original.triangles);
            var around = new Dictionary<int, List<int>>();
            void Register(int t)
            {
                int a = id[triangles[t]], b = id[triangles[t + 1]], c = id[triangles[t + 2]];
                if (a >= 0 && (a == b || a == c) || b >= 0 && b == c) return;
                foreach (int v in new[] { a, b, c })
                {
                    if (v < 0) continue;
                    if (!around.TryGetValue(v, out var list)) around[v] = list = new List<int>(8);
                    if (!list.Contains(t)) list.Add(t);
                }
            }
            if (splitCount > 0) for (int t = 0; t < triangles.Count; t += 3) Register(t);
            for (int k = 0; k < splitCount; k++)
            {
                int a = splits[k * 2], b = splits[k * 2 + 1], c = points.Length + k;
                if (!around.TryGetValue(a, out var candidates)) continue;
                var made = new Dictionary<(int, int), int>();
                foreach (int t in candidates.ToArray())
                {
                    int j = -1;
                    for (int e = 0; e < 3; e++)
                    {
                        int p = id[triangles[t + e]], q = id[triangles[t + (e + 1) % 3]];
                        if (p == a && q == b || p == b && q == a) j = e;
                    }
                    if (j < 0) continue;
                    int v0 = triangles[t + j], v1 = triangles[t + (j + 1) % 3], v2 = triangles[t + (j + 2) % 3];
                    var pair = v0 < v1 ? (v0, v1) : (v1, v0);
                    if (!made.TryGetValue(pair, out int middle))
                    {
                        made[pair] = middle = vertices.Count;
                        vertices.Add((vertices[v0] + vertices[v1]) * .5f + bulge[k] * scale);
                        normals.Add(Vector3.Slerp((normals[v0] + normals[v1]).normalized, splitNormals[k], splitWeights[k]).normalized);
                        var tangent = (Vector3)tangents[v0] + (Vector3)tangents[v1];
                        tangent = tangent.sqrMagnitude > 1e-10f ? tangent.normalized : Vector3.zero;
                        if (splitWeights[k] > .3f) tangent = Vector3.zero;
                        tangents.Add(new Vector4(tangent.x, tangent.y, tangent.z, tangents[v0].w));
                        uv.Add((uv[v0] + uv[v1]) * .5f);
                        if (skinned) weights.Add(Blend(weights[v0], weights[v1]));
                        id.Add(c);
                    }
                    if (id[v2] >= 0) around[id[v2]].Remove(t);
                    if (id[v0] >= 0) around[id[v0]].Remove(t);
                    if (id[v1] >= 0) around[id[v1]].Remove(t);
                    triangles[t] = v0; triangles[t + 1] = middle; triangles[t + 2] = v2;
                    Register(t);
                    int added = triangles.Count;
                    triangles.Add(middle); triangles.Add(v1); triangles.Add(v2);
                    Register(added);
                }
            }
            int bodyCount = vertices.Count;
            for (int k = 0; k < nudgeCount; k++)
                for (int i = 0; i < bodyCount; i++) if (id[i] == nudged[k]) vertices[i] += nudge[k] * scale;

            // 3. Rongga mulut, kelopak, dan mata terbuka ikut tulang kepala sepenuhnya.
            int head = 0;
            if (skinned)
            {
                var sum = new Dictionary<int, float>();
                for (int i = 0; i < bodyCount; i++) if (id[i] >= 0) { sum.TryGetValue(weights[i].boneIndex0, out float w); sum[weights[i].boneIndex0] = w + weights[i].weight0; }
                float top = 0f;
                foreach (var pair in sum) if (pair.Value > top) { top = pair.Value; head = pair.Key; }
            }
            for (int i = 0; i < extraCount; i++)
            {
                vertices.Add(extraPoints[i] * scale);
                normals.Add(extraNormals[i].normalized);
                tangents.Add(new Vector4(1, 0, 0, -1));
                uv.Add(new Vector2(extraUv[i * 2], extraUv[i * 2 + 1]));
                if (skinned) weights.Add(new BoneWeight { boneIndex0 = head, weight0 = 1f });
            }
            for (int i = 0; i < extraTriangles.Length; i += 3)
            {
                int a = extraTriangles[i] + bodyCount, b = extraTriangles[i + 1] + bodyCount, c = extraTriangles[i + 2] + bodyCount;
                extraTriangles[i] = a; extraTriangles[i + 1] = c; extraTriangles[i + 2] = b;
            }

            var mesh = Instantiate(original);                                            // tetap membawa bindpose dan nama tulang
            mesh.name = "Wajah_" + name;
            mesh.indexFormat = vertices.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetTangents(tangents);
            mesh.SetUVs(0, uv);
            if (skinned) mesh.boneWeights = weights.ToArray();
            mesh.subMeshCount = 2;
            mesh.SetTriangles(triangles, 0, false);
            mesh.SetTriangles(extraTriangles, 1, false);
            mesh.bounds = original.bounds;

            // 4. Bentuk wajah. Normal sengaja tetap: lipatan kecil di sekitar mulut dan mata tidak memunculkan bercak.
            var copies = new Dictionary<int, List<int>>();
            for (int i = 0; i < bodyCount; i++)
            {
                if (id[i] < 0) continue;
                if (!copies.TryGetValue(id[i], out var list)) copies[id[i]] = list = new List<int>(2);
                list.Add(i);
            }
            var names = new List<string>();
            foreach (var shape in shapes) names.Add(shape.name);
            foreach (var key in extraShapes.Keys) if (!names.Contains(key)) names.Add(key);
            foreach (string key in names)
            {
                var move = new Vector3[vertices.Count];
                foreach (var shape in shapes)
                {
                    if (shape.name != key || shape.index.Length == 0) continue;
                    for (int i = 0; i < shape.index.Length; i++)
                        if (copies.TryGetValue(shape.index[i], out var list)) foreach (int v in list) move[v] = shape.delta[i] * scale;
                }
                if (extraShapes.TryGetValue(key, out var extra))
                    for (int i = 0; i < extraCount; i++) move[bodyCount + i] = extra[i] * scale;
                mesh.AddBlendShapeFrame(key, 100f, move, null, null);
            }
            return mesh;
        }

        /// <summary>Memindahkan bentuk wajah ke salinan mesh yang sudah berpose. Kepala dianggap bergerak kaku.</summary>
        private static Mesh Repose(Mesh face, Mesh original, Mesh pose, out float miss)
        {
            int body = original.vertexCount, all = face.vertexCount, shapes = face.blendShapeCount;
            Vector3[] from = original.vertices, to = pose.vertices, points = face.vertices, normals = face.normals;
            var tangents = face.tangents;
            var uv = face.uv;
            var moves = new Vector3[shapes][];
            var turns = new Vector3[shapes][];
            var used = new bool[body];
            for (int s = 0; s < shapes; s++)
            {
                face.GetBlendShapeFrameVertices(s, 0, moves[s] = new Vector3[all], turns[s] = new Vector3[all], new Vector3[all]);
                for (int i = 0; i < body; i++) used[i] |= moves[s][i] != Vector3.zero;
            }

            // Perubahan afin kuadrat terkecil dari titik wajah asal ke titik wajah berpose (dipusatkan dan diskalakan agar stabil).
            Vector3 a = Vector3.zero, b = Vector3.zero;
            int count = 0;
            for (int i = 0; i < body; i++) if (used[i]) { a += from[i]; b += to[i]; count++; }
            a /= count; b /= count;
            float unit = 0f;
            for (int i = 0; i < body; i++) if (used[i]) unit = Mathf.Max(unit, (from[i] - a).magnitude);
            Matrix4x4 pp = Matrix4x4.zero, qp = Matrix4x4.zero;
            pp.m33 = qp.m33 = 1f;
            for (int i = 0; i < body; i++)
            {
                if (!used[i]) continue;
                Vector3 p = (from[i] - a) / unit, q = to[i] - b;
                for (int x = 0; x < 3; x++) for (int y = 0; y < 3; y++) { pp[x, y] += p[x] * p[y] / count; qp[x, y] += q[x] * p[y] / count; }
            }
            var turn = qp * pp.inverse;                                                     // satuan "unit" -> pose
            miss = 0f;
            for (int i = 0; i < body; i++)
                if (used[i]) miss = Mathf.Max(miss, (turn.MultiplyVector((from[i] - a) / unit) + b - to[i]).magnitude);
            miss /= Mathf.Max(pose.bounds.size.x, pose.bounds.size.y, pose.bounds.size.z);

            var tidyNormals = pose.normals;
            var tidyTangents = pose.tangents;
            var tidyUv = pose.uv;
            for (int i = 0; i < all; i++)
            {
                points[i] = i < body ? to[i] : turn.MultiplyVector((points[i] - a) / unit) + b;
                for (int s = 0; s < shapes; s++)
                {
                    moves[s][i] = turn.MultiplyVector(moves[s][i] / unit);
                    if (turns[s][i] != Vector3.zero)
                        turns[s][i] = turn.MultiplyVector(normals[i] + turns[s][i]).normalized - turn.MultiplyVector(normals[i]).normalized;
                }
                bool smooth = i >= body || ((Vector3)tangents[i]).sqrMagnitude < 1e-6f;           // kulit wajah yang sudah dirapikan
                normals[i] = smooth ? turn.MultiplyVector(normals[i]).normalized : tidyNormals[i];
                if (!smooth && tidyTangents.Length == body) tangents[i] = tidyTangents[i];
                if (i < body) uv[i] = tidyUv[i];
            }

            var mesh = new Mesh { name = "Wajah_PakJaya", indexFormat = face.indexFormat };
            mesh.vertices = points;
            mesh.normals = normals;
            mesh.tangents = tangents;
            mesh.uv = uv;
            mesh.subMeshCount = 2;
            mesh.SetTriangles(pose.triangles, 0, false);
            mesh.SetTriangles(face.GetTriangles(1), 1, false);
            mesh.bounds = pose.bounds;
            for (int s = 0; s < shapes; s++) mesh.AddBlendShapeFrame(face.GetBlendShapeName(s), 100f, moves[s], turns[s], null);
            DestroyImmediate(face);
            return mesh;
        }

        // Model AI punya 280-400 ribu segitiga; di atas batas ini badannya disederhanakan. Naikkan BodyBudget bila badan terlihat kasar.
        private const int HeavyMesh = 150000, BodyBudget = 60000;

        /// <summary>Menyederhanakan badan. Bagian depan wajah dan isi mulut tidak diubah.</summary>
        private static Mesh Slim(Mesh mesh)
        {
            var triangles = mesh.GetTriangles(0);
            if (triangles.Length / 3 <= HeavyMesh) return mesh;
            int count = mesh.vertexCount, shapes = mesh.blendShapeCount;
            Vector3[] points = mesh.vertices, normals = mesh.normals;
            var tangents = mesh.tangents;
            var uv = mesh.uv;
            var weights = mesh.boneWeights;
            var moves = new Vector3[shapes][];
            var turns = new Vector3[shapes][];
            var expressive = new bool[count];
            for (int s = 0; s < shapes; s++)
            {
                mesh.GetBlendShapeFrameVertices(s, 0, moves[s] = new Vector3[count], turns[s] = new Vector3[count], null);
                for (int i = 0; i < count; i++) expressive[i] |= moves[s][i] != Vector3.zero;
            }

            // Hidung, kacamata, dan kulit yang diam di antara titik ekspresi ikut dikunci supaya teksturnya tidak bergeser.
            var area = new Bounds();
            bool any = false;
            foreach (int i in triangles)
            {
                if (!expressive[i]) continue;
                if (any) area.Encapsulate(points[i]); else { area = new Bounds(points[i], Vector3.zero); any = true; }
            }
            var face = new List<int>();
            var body = new List<int>();
            for (int t = 0; t < triangles.Length; t += 3)
            {
                bool keep = expressive[triangles[t]] || expressive[triangles[t + 1]] || expressive[triangles[t + 2]] ||
                    any && area.Contains(points[triangles[t]]) && area.Contains(points[triangles[t + 1]]) && area.Contains(points[triangles[t + 2]]);
                var list = keep ? face : body;
                list.Add(triangles[t]); list.Add(triangles[t + 1]); list.Add(triangles[t + 2]);
            }

            var work = new Mesh { indexFormat = IndexFormat.UInt32, vertices = points, normals = normals, uv = uv };
            work.SetTriangles(body, 0);
            MeshLodUtility.GenerateMeshLods(work, -1);
            int level = 0;
            while (level < work.lodCount - 1 && work.GetLod(0, level).indexCount / 3 > BodyBudget) level++;
            var light = work.GetIndices(0, level, true);
            DestroyImmediate(work);

            // Tepi badan kini punya lebih sedikit titik daripada tepi wajah: titik wajah yang kehilangan pasangan
            // ditempelkan ke rusuk tepi badan terdekat supaya tidak ada celah.
            var rim = new HashSet<Vector3>();
            var facePoints = new HashSet<Vector3>();
            foreach (int i in face) facePoints.Add(points[i]);
            foreach (int i in body) if (facePoints.Contains(points[i])) rim.Add(points[i]);
            var kept = new HashSet<Vector3>();
            var edges = new Dictionary<(Vector3, Vector3), (int a, int b, int uses)>();
            for (int t = 0; t < light.Length; t += 3)
                for (int e = 0; e < 3; e++)
                {
                    int a = light[t + e], b = light[t + (e + 1) % 3];
                    Vector3 p = points[a], q = points[b];
                    if (!rim.Contains(p)) continue;
                    kept.Add(p);
                    if (!rim.Contains(q)) continue;
                    var key = edges.ContainsKey((q, p)) ? (q, p) : (p, q);
                    edges.TryGetValue(key, out var edge);
                    edges[key] = (a, b, edge.uses + 1);
                }
            var open = new List<(int a, int b)>();
            foreach (var edge in edges.Values) if (edge.uses == 1) open.Add((edge.a, edge.b));
            var snapped = new Dictionary<Vector3, (Vector3 at, int a, int b, float t)>();
            foreach (var p in rim)
            {
                if (kept.Contains(p)) continue;
                float nearest = float.MaxValue;
                foreach (var (a, b) in open)
                {
                    Vector3 from = points[a], along = points[b] - from;
                    float t = Mathf.Clamp01(Vector3.Dot(p - from, along) / Mathf.Max(along.sqrMagnitude, 1e-20f));
                    var at = from + along * t;
                    float d = (at - p).sqrMagnitude;
                    if (d < nearest) { nearest = d; snapped[p] = (at, a, b, t); }
                }
            }
            var moved = (Vector3[])points.Clone();
            foreach (int i in new HashSet<int>(face))
            {
                if (expressive[i] || !snapped.TryGetValue(points[i], out var snap)) continue;
                moved[i] = snap.at;
                if (weights.Length == count) weights[i] = Blend(weights[snap.a], weights[snap.b], snap.t);
            }

            // Buang titik yang tidak dipakai lagi.
            var index = new Dictionary<int, int>();
            var order = new List<int>();
            int Use(int i) { if (!index.TryGetValue(i, out int n)) { index[i] = n = order.Count; order.Add(i); } return n; }
            var skin = new List<int>(light.Length + face.Count);
            foreach (int i in light) skin.Add(Use(i));
            foreach (int i in face) skin.Add(Use(i));
            var mouth = new List<int>();
            foreach (int i in mesh.GetTriangles(1)) mouth.Add(Use(i));
            T[] Pick<T>(T[] from)
            {
                if (from.Length != count) return Array.Empty<T>();
                var to = new T[order.Count];
                for (int i = 0; i < to.Length; i++) to[i] = from[order[i]];
                return to;
            }

            var bounds = mesh.bounds;
            var names = new string[shapes];
            for (int s = 0; s < shapes; s++) names[s] = mesh.GetBlendShapeName(s);
            // Salinan, bukan mesh baru: rig "Optimize Game Objects" (Raka) mencari tulangnya lewat nama yang tersimpan di mesh.
            var slim = Instantiate(mesh);
            slim.name = mesh.name;
            slim.ClearBlendShapes();
            slim.SetTriangles(Array.Empty<int>(), 0);
            slim.SetTriangles(Array.Empty<int>(), 1);
            slim.SetVertices(Pick(moved));
            slim.indexFormat = order.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            slim.normals = Pick(normals);
            slim.tangents = Pick(tangents);
            slim.uv = Pick(uv);
            if (weights.Length == count) slim.boneWeights = Pick(weights);
            slim.subMeshCount = 2;
            slim.SetTriangles(skin, 0, false);
            slim.SetTriangles(mouth, 1, false);
            slim.bounds = bounds;
            for (int s = 0; s < shapes; s++) slim.AddBlendShapeFrame(names[s], 100f, Pick(moves[s]), Pick(turns[s]), null);
            DestroyImmediate(mesh);
            return slim;
        }

        private static BoneWeight Blend(BoneWeight a, BoneWeight b, float t = .5f)
        {
            var sum = new Dictionary<int, float>(8);
            float share = 1f - t;
            void Add(int bone, float weight) { if (weight <= 0f || share <= 0f) return; sum.TryGetValue(bone, out float w); sum[bone] = w + weight * share; }
            Add(a.boneIndex0, a.weight0); Add(a.boneIndex1, a.weight1); Add(a.boneIndex2, a.weight2); Add(a.boneIndex3, a.weight3);
            share = t;
            Add(b.boneIndex0, b.weight0); Add(b.boneIndex1, b.weight1); Add(b.boneIndex2, b.weight2); Add(b.boneIndex3, b.weight3);
            var list = new List<KeyValuePair<int, float>>(sum);
            list.Sort((x, y) => y.Value.CompareTo(x.Value));
            float total = 0f;
            for (int i = 0; i < Mathf.Min(4, list.Count); i++) total += list[i].Value;
            var r = new BoneWeight();
            if (list.Count > 0) { r.boneIndex0 = list[0].Key; r.weight0 = list[0].Value / total; }
            if (list.Count > 1) { r.boneIndex1 = list[1].Key; r.weight1 = list[1].Value / total; }
            if (list.Count > 2) { r.boneIndex2 = list[2].Key; r.weight2 = list[2].Value / total; }
            if (list.Count > 3) { r.boneIndex3 = list[3].Key; r.weight3 = list[3].Value / total; }
            return r;
        }
    }
}
