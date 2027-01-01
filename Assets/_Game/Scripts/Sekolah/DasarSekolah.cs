using UnityEngine;

namespace BullyingGame.Sekolah
{
    /// <summary>Memberi tahu shader Bangunan Sekolah tinggi lantai dasar, supaya batas dua warna tembok selalu pas dengan lisnya.</summary>
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class DasarSekolah : MonoBehaviour
    {
        private static readonly int Dasar = Shader.PropertyToID("_DasarSekolah");
        private void OnEnable() => Shader.SetGlobalFloat(Dasar, transform.position.y);
        private void OnDisable() => Shader.SetGlobalFloat(Dasar, 0f);
    }
}
