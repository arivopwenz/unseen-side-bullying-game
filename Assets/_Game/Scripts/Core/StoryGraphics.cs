using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BullyingGame.Core
{
    internal static class StoryGraphics
    {
        internal enum Mode { Ringan, Normal, Maksimal }
        private const string Key = "Story.Graphics";
        internal static Mode Current => (Mode)Mathf.Clamp(PlayerPrefs.GetInt(Key, 0), 0, (int)Mode.Maksimal);

        private static UniversalRenderPipelineAsset source, runtime;
        private static RenderPipelineAsset previousOverride;
        private static int previousVSync, previousFps;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            // Keep the project's URP asset intact, including when testing individual levels.
            previousOverride = QualitySettings.renderPipeline;
            source = (previousOverride != null ? previousOverride : GraphicsSettings.defaultRenderPipeline)
                as UniversalRenderPipelineAsset;
            if (source == null) return;

            previousVSync = QualitySettings.vSyncCount;
            previousFps = Application.targetFrameRate;
            runtime = Object.Instantiate(source);
            runtime.hideFlags = HideFlags.DontSave;
            Apply(Current);
            QualitySettings.renderPipeline = runtime;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.playModeStateChanged += OnPlayModeChanged;
            UnityEditor.AssemblyReloadEvents.beforeAssemblyReload += Restore;
#endif
        }

        internal static void Select(Mode mode)
        {
            PlayerPrefs.SetInt(Key, (int)mode);
            PlayerPrefs.Save();
            if (runtime == null) return;
#if UNITY_EDITOR
            // F8 applies temporary overrides on top of the player's chosen preset.
            var lite = DevLiteModeRuntime.Instance;
            if (lite != null) lite.RestoreAll();
#endif
            Apply(mode);
#if UNITY_EDITOR
            if (lite != null) lite.RefreshNow();
#endif
        }

        private static void Apply(Mode mode)
        {
            bool low = mode == Mode.Ringan;
            bool high = mode == Mode.Maksimal;
            runtime.renderScale = high ? source.renderScale : Mathf.Min(source.renderScale, low ? .7f : .85f);
            runtime.msaaSampleCount = high ? source.msaaSampleCount : low ? 1 : Mathf.Min(source.msaaSampleCount, 2);
            // Bayangan harus mencapai gedung di seberang lapangan; kalau tidak, selasarnya tampak terang rata.
            // Mode Ringan ikut memakainya: sekitar 3-4 ms di GPU bawaan laptop, masih muat di 30 fps.
            runtime.shadowDistance = high ? source.shadowDistance : Mathf.Min(source.shadowDistance, 70f);
            runtime.shadowCascadeCount = high ? source.shadowCascadeCount : Mathf.Min(source.shadowCascadeCount, 2);
            runtime.mainLightShadowmapResolution = high ? source.mainLightShadowmapResolution :
                Mathf.Min(source.mainLightShadowmapResolution, 2048);
            runtime.maxAdditionalLightsCount = high ? source.maxAdditionalLightsCount :
                Mathf.Min(source.maxAdditionalLightsCount, low ? 2 : 4);
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = low ? 30 : 60;
        }

#if UNITY_EDITOR
        private static void OnPlayModeChanged(UnityEditor.PlayModeStateChange state)
        {
            if (state == UnityEditor.PlayModeStateChange.ExitingPlayMode) Restore();
        }

        private static void Restore()
        {
            UnityEditor.EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            UnityEditor.AssemblyReloadEvents.beforeAssemblyReload -= Restore;
            if (DevLiteModeRuntime.Instance != null) DevLiteModeRuntime.Instance.RestoreAll();
            if (QualitySettings.renderPipeline == runtime) QualitySettings.renderPipeline = previousOverride;
            QualitySettings.vSyncCount = previousVSync;
            Application.targetFrameRate = previousFps;
            Object.DestroyImmediate(runtime);
            runtime = null;
        }
#endif
    }
}
