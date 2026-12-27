using System.Collections.Generic;
using System.IO;
using BullyingGame.NPC;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BullyingGame.EditorTools
{
    /// <summary>
    /// Memasang mesh wajah dan FaceController ke karakter di scene. Aman dijalankan berulang kali.
    /// Pakai menu ini lagi setelah menambahkan karakter baru ke sebuah scene.
    /// </summary>
    public static class FaceSetup
    {
        public const string Folder = "Assets/_Game/Art/Characters/Wajah/";
        private const string Characters = "Assets/_Game/Art/Characters/";

        private static readonly Dictionary<string, string[]> Speakers = new()
        {
            ["Aji"] = new[] { "Aji" },
            ["AyahAji"] = new[] { "Ayah Aji", "Ayah" },
            ["AyahMemet"] = new[] { "Ayah", "Ayah Memet" },
            ["BimaBaru"] = new[] { "Bima" },
            ["BuRatna"] = new[] { "Bu Ratna" },
            ["Fatimah"] = new[] { "Fatimah" },
            ["IbuKantin"] = new[] { "Ibu Kantin" },
            ["IbuMemet"] = new[] { "Ibu", "Ibu Memet" },
            ["Laura"] = new[] { "Laura" },
            ["Memet"] = new[] { "Memet" },
            ["Nando"] = new[] { "Nando", "Kakak SMA" },
            ["PakArif"] = new[] { "Pak Arif" },
            ["PakBeni"] = new[] { "Pak Beni" },
            ["PakJaya"] = new[] { "Pak Jaya" },
            ["PakDamar"] = new[] { "Pak Damar", "Guru BK" },
            ["RaditTanpaKacamata"] = new[] { "Radit" },
            ["Raka"] = new[] { "Raka" },
            ["Sahrul"] = new[] { "Sahrul" },
            ["Sikka"] = new[] { "Sikka" },
            ["Vivi"] = new[] { "Vivi" }
        };

        // Berkas lain yang meshnya sama persis dengan sumber wajah.
        private static readonly Dictionary<string, string> Twins = new()
        {
            ["Model/Aji/karakter_utama@Rig with Skin Idle.fbx"] = "Aji",
            ["Animation/Laura/KarakterCewek_MIXAMO@Idle 1.fbx"] = "Laura",
            ["Animation/Animation Ibu dan Ayah Memet 1/AyahMemetHD.fbx"] = "AyahMemet",
            ["Animation/Animation Ibu dan Ayah Memet 1/IbuMemet.fbx"] = "IbuMemet",
            ["Model/new-bima/Bima.asset"] = "BimaBaru"
        };

        /// <summary>Karakter yang mulutnya memang terbuka di model aslinya; diam berarti ditutup dulu.</summary>
        public static bool OpenMouth(string character) => character is "Fatimah" or "Vivi";

        private static string CharacterOf(Mesh mesh)
        {
            string path = AssetDatabase.GetAssetPath(mesh);
            if (path.StartsWith(Folder)) return Path.GetFileNameWithoutExtension(path);
            foreach (var pair in FaceImporter.Sources) if (path == Characters + pair.Value) return pair.Key;
            foreach (var pair in Twins) if (path == Characters + pair.Key) return pair.Value;
            return null;
        }

        [MenuItem("Tools/Unseen Side/Pasang Wajah di Scene Ini")]
        private static void ApplyActive()
        {
            var scene = SceneManager.GetActiveScene();
            Debug.Log($"Wajah dipasang pada {Apply(scene)} karakter di {scene.name}. Simpan scene untuk menyimpannya.");
        }

        public static int Apply(Scene scene)
        {
            int changed = 0;
            foreach (var root in scene.GetRootGameObjects())
                foreach (var skin in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    if (Apply(skin)) changed++;
            if (changed > 0) UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
            return changed;
        }

        public static bool Apply(SkinnedMeshRenderer skin)
        {
            string character = skin.sharedMesh ? CharacterOf(skin.sharedMesh) : null;
            if (character == null) return false;
            string asset = Folder + character + ".wajah";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(asset);
            var extra = AssetDatabase.LoadAssetAtPath<Material>(asset);
            if (!mesh || !extra) return false;

            bool changed = false;
            if (skin.sharedMesh != mesh) { skin.sharedMesh = mesh; changed = true; }
            var materials = skin.sharedMaterials;
            if (materials.Length != 2 || materials[1] != extra) { skin.sharedMaterials = new[] { materials[0], extra }; changed = true; }
            int eyes = mesh.GetBlendShapeIndex("MataBuka"), mouth = mesh.GetBlendShapeIndex("MulutTutup");
            if (eyes >= 0 && skin.GetBlendShapeWeight(eyes) < 100f) { skin.SetBlendShapeWeight(eyes, 100f); changed = true; }
            if (OpenMouth(character) && skin.GetBlendShapeWeight(mouth) < 100f) { skin.SetBlendShapeWeight(mouth, 100f); changed = true; }
            if (changed)
            {
                EditorUtility.SetDirty(skin);
                PrefabUtility.RecordPrefabInstancePropertyModifications(skin);
            }

            var controller = skin.GetComponent<FaceController>();
            if (!controller) { controller = skin.gameObject.AddComponent<FaceController>(); changed = true; }
            var data = new SerializedObject(controller);
            var names = data.FindProperty("speakerNames");
            if (names.arraySize == 0)
            {
                var own = Speakers[character];
                names.arraySize = own.Length;
                for (int i = 0; i < own.Length; i++) names.GetArrayElementAtIndex(i).stringValue = own[i];
                data.ApplyModifiedPropertiesWithoutUndo();
                changed = true;
            }
            return changed;
        }
    }
}
