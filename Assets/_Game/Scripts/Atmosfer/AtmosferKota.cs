using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace BullyingGame.Atmosfer
{
    /// <summary>
    /// Hamburan cahaya udara untuk semua scene. Warna dan jaraknya tetap dibaca dari pengaturan fog scene
    /// (RenderSettings.fogColor / fogStartDistance / fogEndDistance), sedangkan fog bawaan sendiri dimatikan.
    /// </summary>
    public sealed class AtmosferKota : ScriptableRendererFeature
    {
        /// <summary>Dimatikan oleh mode grafis ringan.</summary>
        public static bool Aktif = true;

        [SerializeField] private Shader shader = null;
        [Tooltip("Warna udara saat memandang ke atas.")]
        [SerializeField] private Color langit = new Color(0.62f, 0.80f, 0.95f);
        [Tooltip("Kabut dimulai pada bagian ini dari fogStartDistance.")]
        [SerializeField, Range(0f, 1f)] private float mulai = 0.5f;
        [Tooltip("Makin besar makin jernih: jarak pudar dikali fogEndDistance.")]
        [SerializeField, Range(0.5f, 4f)] private float jernih = 1.6f;
        [SerializeField, Range(0f, 1f)] private float pekatMaks = 0.85f;
        [Tooltip("Tinggi lapisan udara dalam meter.")]
        [SerializeField, Min(5f)] private float tinggiLapisan = 70f;
        [SerializeField, Range(0.01f, 0.5f)] private float lebarCakrawala = 0.10f;
        [SerializeField, Range(0f, 1f)] private float pekatCakrawala = 0.8f;
        [SerializeField, Range(0f, 1f)] private float hangatMatahari = 0.35f;

        private Material bahan;
        private Lintasan lintasan;

        public override void Create()
        {
            CoreUtils.Destroy(bahan);
            bahan = shader != null ? CoreUtils.CreateEngineMaterial(shader) : null;
            lintasan = new Lintasan { renderPassEvent = RenderPassEvent.BeforeRenderingTransparents };
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData data)
        {
            ref var k = ref data.cameraData;
            if (!Aktif || bahan == null || k.renderType == CameraRenderType.Overlay) return;
            if (k.cameraType != CameraType.Game && k.cameraType != CameraType.SceneView) return;
            var berlangit = k.camera.clearFlags == CameraClearFlags.Skybox && RenderSettings.skybox != null;
            // Kamera tanpa langit (layar HP, potret UI) tidak punya udara terbuka.
            if (!berlangit) return;

            var matahari = RenderSettings.sun; var i = data.lightData.mainLightIndex;
            if (i >= 0) matahari = data.lightData.visibleLights[i].light;
            var warna = matahari != null ? matahari.color.linear * matahari.intensity : UnityEngine.Color.black;
            bahan.SetVector("_AtmKabut", RenderSettings.fogColor.linear);
            // Saat senja langitnya ikut menghangat mengikuti warna kabut scene.
            bahan.SetVector("_AtmLangit", UnityEngine.Color.Lerp(RenderSettings.fogColor.linear, langit.linear, RenderSettings.fogColor.b > RenderSettings.fogColor.r * 0.85f ? 1f : 0.25f));
            bahan.SetVector("_AtmMatahari", warna * hangatMatahari);
            bahan.SetVector("_AtmArah", matahari != null ? -matahari.transform.forward : Vector3.up);
            bahan.SetVector("_AtmJarak", new Vector4(RenderSettings.fogStartDistance * mulai, 1f / Mathf.Max(10f, RenderSettings.fogEndDistance * jernih), tinggiLapisan, pekatMaks));
            bahan.SetVector("_AtmCakrawala", new Vector4(lebarCakrawala, pekatCakrawala, 0f, 0f));
            lintasan.bahan = bahan;
            lintasan.ConfigureInput(ScriptableRenderPassInput.Depth);
            renderer.EnqueuePass(lintasan);
        }

        protected override void Dispose(bool disposing) => CoreUtils.Destroy(bahan);

        private sealed class Lintasan : ScriptableRenderPass
        {
            internal Material bahan;

            private sealed class Isi { internal Material bahan; }

            public override void RecordRenderGraph(RenderGraph graf, ContextContainer bingkai)
            {
                var sumber = bingkai.Get<UniversalResourceData>();
                if (!sumber.cameraDepthTexture.IsValid()) return;
                using var b = graf.AddRasterRenderPass<Isi>("Atmosfer Kota", out var isi);
                isi.bahan = bahan;
                b.UseTexture(sumber.cameraDepthTexture);
                b.SetRenderAttachment(sumber.activeColorTexture, 0);
                b.SetRenderFunc(static (Isi d, RasterGraphContext c) => c.cmd.DrawProcedural(Matrix4x4.identity, d.bahan, 0, MeshTopology.Triangles, 3));
            }
        }
    }
}
