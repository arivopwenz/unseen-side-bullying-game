using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BullyingGame.Core
{
    /// <summary>
    /// Applies the player's graphics choice. Each mode is the URP asset of the Quality Level with the same name
    /// (Project Settings > Quality), so a build keeps the shader variants every mode needs.
    /// To tune a mode, edit its asset in Assets/Settings.
    /// </summary>
    internal static class StoryGraphics
    {
        internal enum Mode { Rendah, Sedang, Tinggi }
        private const string Key = "Story.Graphics";
        internal static Mode Current => (Mode)Mathf.Clamp(PlayerPrefs.GetInt(Key, 0), 0, (int)Mode.Tinggi);

        private static readonly UniversalRenderPipelineAsset[] presets = new UniversalRenderPipelineAsset[3];
        private static UniversalRenderPipelineAsset runtime;
#if UNITY_EDITOR
        private static RenderPipelineAsset previousOverride;
        private static int previousVSync, previousFps;
#endif

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
#if UNITY_EDITOR
            previousOverride = QualitySettings.renderPipeline;
            previousVSync = QualitySettings.vSyncCount;
            previousFps = Application.targetFrameRate;
            UnityEditor.EditorApplication.playModeStateChanged += OnPlayModeChanged;
            UnityEditor.AssemblyReloadEvents.beforeAssemblyReload += Restore;
#endif
            // Read all three before the copy is in use: it takes the place of the active Quality Level's own asset.
            for (int i = 0; i < presets.Length; i++)
            {
                int level = System.Array.IndexOf(QualitySettings.names, ((Mode)i).ToString());
                presets[i] = level < 0 ? null : QualitySettings.GetRenderPipelineAssetAt(level) as UniversalRenderPipelineAsset;
            }
            Apply(Current);
        }

        internal static void Select(Mode mode)
        {
            PlayerPrefs.SetInt(Key, (int)mode);
            PlayerPrefs.Save();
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
            var preset = presets[(int)mode];
            if (preset == null)
            {
                Debug.LogError($"Quality Level '{mode}' atau aset URP-nya tidak ada di Project Settings > Quality.");
                return;
            }

            if (runtime == null)
            {
                // Render with a copy, so nothing at runtime can change the project's URP assets.
                runtime = Object.Instantiate(preset);
                runtime.hideFlags = HideFlags.DontSave;
                QualitySettings.renderPipeline = runtime;
            }
            else
            {
                // Overwriting the copy takes a frame. Switching to another asset rebuilds the whole pipeline,
                // which froze the game for 1.7 seconds.
                JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(preset), runtime);
                runtime.rendererDataList[0].SetDirty();
            }
            // Every mode aims for 60. A 30 fps cap on the lightest mode made it the choppiest one.
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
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
            QualitySettings.vSyncCount = previousVSync;
            Application.targetFrameRate = previousFps;
            if (runtime == null) return;
            if (QualitySettings.renderPipeline == runtime) QualitySettings.renderPipeline = previousOverride;
            Object.DestroyImmediate(runtime);
            runtime = null;
        }
#endif
    }
}
