using BullyingGame.Atmosfer;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace BullyingGame.EditorTools
{
    /// <summary>Memasang AtmosferKota di renderer PC dan Mobile. Aman dijalankan berulang.</summary>
    public static class AtmosferKotaPasang
    {
        [MenuItem("Unseen Side/Atmosfer/Pasang di renderer")]
        public static void Pasang()
        {
            foreach (var path in new[] { "Assets/Settings/PC_Renderer.asset", "Assets/Settings/Rendah_Renderer.asset", "Assets/Settings/Mobile_Renderer.asset" })
            {
                var r = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(path); if (r.rendererFeatures.Exists(f => f is AtmosferKota)) continue;
                var f = ScriptableObject.CreateInstance<AtmosferKota>(); f.name = "AtmosferKota"; AssetDatabase.AddObjectToAsset(f, r);
                var sf = new SerializedObject(f); sf.FindProperty("shader").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Shader>("Assets/_Game/Art/Atmosfer/AtmosferKota.shader"); sf.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(f, out _, out long id);
                var so = new SerializedObject(r); var daftar = so.FindProperty("m_RendererFeatures"); var peta = so.FindProperty("m_RendererFeatureMap");
                daftar.arraySize++; daftar.GetArrayElementAtIndex(daftar.arraySize - 1).objectReferenceValue = f; peta.arraySize++; peta.GetArrayElementAtIndex(peta.arraySize - 1).longValue = id;
                so.ApplyModifiedPropertiesWithoutUndo(); r.SetDirty(); EditorUtility.SetDirty(r);
            }
            AssetDatabase.SaveAssets();
        }
    }
}
