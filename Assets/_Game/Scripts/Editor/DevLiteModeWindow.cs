using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using BullyingGame.Core;

namespace BullyingGame.EditorTools
{
    /// <summary>
    /// Non-destructive Developer Lite Mode window & quick toggle for Unity Editor.
    /// - Edit Mode: uses SceneVisibilityManager (never dirties .unity files or Git!).
    /// - Play Mode: drives DevLiteModeRuntime (disables heavy prop MeshRenderers, shadows,
    ///   post-processing, extra lights & URP MSAA/renderScale temporarily with live F8 toggle).
    /// </summary>
    public class DevLiteModeWindow : EditorWindow
    {
        private const string ToggleMenuPath = "Tools/Unseen Side/Toggle Dev Lite Mode %#l";
        private const string WindowMenuPath = "Tools/Unseen Side/Dev Lite Mode Window";
        private const string PcRpAssetPath = "Assets/Settings/PC_RPAsset.asset";

        private readonly List<(string name, int verts, GameObject go)> _topHeavyScan = new List<(string, int, GameObject)>();
        private Vector2 _scroll;
        private int _lastSceneViewHiddenCount;

        [InitializeOnLoadMethod]
        private static void InitHooks()
        {
            EditorSceneManager.sceneOpened -= OnSceneOpened;
            EditorSceneManager.sceneOpened += OnSceneOpened;
            EditorApplication.delayCall += () =>
            {
                if (!EditorApplication.isPlayingOrWillChangePlaymode && DevLiteModePrefs.Enabled)
                    ApplySceneViewVisibility();
            };
        }

        private static void OnSceneOpened(Scene scene, OpenSceneMode mode)
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode && DevLiteModePrefs.Enabled)
                ApplySceneViewVisibility();
        }

        [MenuItem(ToggleMenuPath, false, 10)]
        public static void ToggleQuick()
        {
            DevLiteModePrefs.Enabled = !DevLiteModePrefs.Enabled;
            if (DevLiteModePrefs.Enabled && DevLiteModePrefs.ActivePreset == DevLitePreset.Off)
                DevLiteModePrefs.ApplyPreset(DevLitePreset.DevLite);

            ApplyEverywhere();
            Debug.Log($"[DevLiteMode] {(DevLiteModePrefs.Enabled ? "ON" : "OFF")} (Preset: {DevLiteModePrefs.ActivePreset})");
        }

        [MenuItem(ToggleMenuPath, true)]
        private static bool ToggleQuickValidate()
        {
            Menu.SetChecked(ToggleMenuPath, DevLiteModePrefs.Enabled);
            return true;
        }

        [MenuItem(WindowMenuPath, false, 11)]
        public static void OpenWindow()
        {
            var win = GetWindow<DevLiteModeWindow>("Dev Lite Mode");
            win.minSize = new Vector2(360f, 460f);
            win.Show();
        }

        private static void ApplyEverywhere()
        {
            ApplySceneViewVisibility();
            if (EditorApplication.isPlaying && DevLiteModeRuntime.Instance != null)
            {
                DevLiteModeRuntime.Instance.RefreshNow();
            }
            SceneView.RepaintAll();
        }

        private static int ApplySceneViewVisibility()
        {
            var vis = SceneVisibilityManager.instance;
            var allRenderers = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            // Always unhide first so turning OFF or changing thresholds restores cleanly
            var toUnhide = new List<GameObject>(allRenderers.Length);
            for (int i = 0; i < allRenderers.Length; i++)
                if (allRenderers[i] != null) toUnhide.Add(allRenderers[i].gameObject);
            if (toUnhide.Count > 0) vis.Show(toUnhide.ToArray(), false);

            if (!DevLiteModePrefs.Enabled) return 0;

            bool hideHeavy = DevLiteModePrefs.HideHeavyProps;
            int threshold = DevLiteModePrefs.HeavyVertexThreshold;
            bool hideOuter = DevLiteModePrefs.HideOuterEnvironment;

            var toHide = new List<GameObject>();
            for (int i = 0; i < allRenderers.Length; i++)
            {
                var mr = allRenderers[i];
                if (mr == null) continue;
                if (DevLiteModePrefs.IsProtectedRenderer(mr)) continue;

                bool isOuter = hideOuter && DevLiteModePrefs.IsOuterEnvironmentRenderer(mr);
                bool isHeavy = hideHeavy && DevLiteModePrefs.GetVertexCountSafe(mr) >= threshold;
                if (isOuter || isHeavy)
                    toHide.Add(mr.gameObject);
            }

            if (toHide.Count > 0)
                vis.Hide(toHide.ToArray(), false);

            return toHide.Count;
        }

        private void OnGUI()
        {
            _scroll = EditorGUILayout.BeginScrollView(_scroll);

            // Header Banner
            EditorGUILayout.Space(6);
            GUIStyle titleStyle = new GUIStyle(EditorStyles.boldLabel) { fontSize = 15 };
            EditorGUILayout.LabelField("Unseen Side — Developer Lite Mode", titleStyle);
            EditorGUILayout.HelpBox(
                "Mode ringan khusus developer (tersimpan di EditorPrefs lokal).\n" +
                "• Edit Mode: menyembunyikan objek berat di Scene View tanpa men-dirty file .unity / Git.\n" +
                "• Play Mode: menonaktifkan renderer/shadow/efek berat sementara (tekan F8 untuk toggle live).",
                MessageType.Info);

            EditorGUILayout.Space(6);

            // Master Toggle
            bool prevEnabled = DevLiteModePrefs.Enabled;
            GUI.backgroundColor = prevEnabled ? new Color(0.45f, 0.9f, 0.55f) : new Color(0.85f, 0.85f, 0.85f);
            if (GUILayout.Button(prevEnabled ? "DEV LITE MODE: AKTIF (Klik untuk Matikan)" : "DEV LITE MODE: NONAKTIF (Klik untuk Aktifkan)", GUILayout.Height(36)))
            {
                DevLiteModePrefs.Enabled = !prevEnabled;
                if (DevLiteModePrefs.Enabled && DevLiteModePrefs.ActivePreset == DevLitePreset.Off)
                    DevLiteModePrefs.ApplyPreset(DevLitePreset.DevLite);
                _lastSceneViewHiddenCount = ApplySceneViewVisibility();
                if (EditorApplication.isPlaying && DevLiteModeRuntime.Instance != null)
                    DevLiteModeRuntime.Instance.RefreshNow();
                SceneView.RepaintAll();
            }
            GUI.backgroundColor = Color.white;

            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("Preset Cepat (1 Klik)", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Normal (Full)", GUILayout.Height(28)))
            {
                DevLiteModePrefs.ApplyPreset(DevLitePreset.Off);
                _lastSceneViewHiddenCount = ApplySceneViewVisibility();
                if (EditorApplication.isPlaying && DevLiteModeRuntime.Instance != null)
                    DevLiteModeRuntime.Instance.RefreshNow();
                SceneView.RepaintAll();
            }
            if (GUILayout.Button("Dev Lite (Disarankan)", GUILayout.Height(28)))
            {
                DevLiteModePrefs.ApplyPreset(DevLitePreset.DevLite);
                _lastSceneViewHiddenCount = ApplySceneViewVisibility();
                if (EditorApplication.isPlaying && DevLiteModeRuntime.Instance != null)
                    DevLiteModeRuntime.Instance.RefreshNow();
                SceneView.RepaintAll();
            }
            if (GUILayout.Button("Ultra Potato", GUILayout.Height(28)))
            {
                DevLiteModePrefs.ApplyPreset(DevLitePreset.UltraPotato);
                _lastSceneViewHiddenCount = ApplySceneViewVisibility();
                if (EditorApplication.isPlaying && DevLiteModeRuntime.Instance != null)
                    DevLiteModeRuntime.Instance.RefreshNow();
                SceneView.RepaintAll();
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("Opsi Custom", EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            DevLiteModePrefs.HideHeavyProps = EditorGUILayout.Toggle("Sembunyikan Prop High-Poly", DevLiteModePrefs.HideHeavyProps);
            using (new EditorGUI.DisabledScope(!DevLiteModePrefs.HideHeavyProps))
            {
                DevLiteModePrefs.HeavyVertexThreshold = EditorGUILayout.IntSlider("Batas Vertex Prop", DevLiteModePrefs.HeavyVertexThreshold, 5000, 200000);
            }
            DevLiteModePrefs.HideOuterEnvironment = EditorGUILayout.Toggle("Sembunyikan Outer_Environment", DevLiteModePrefs.HideOuterEnvironment);
            DevLiteModePrefs.DisableShadows = EditorGUILayout.Toggle("Matikan Realtime Shadows", DevLiteModePrefs.DisableShadows);
            DevLiteModePrefs.DisablePostProcessing = EditorGUILayout.Toggle("Matikan Post-Processing (Volume)", DevLiteModePrefs.DisablePostProcessing);
            DevLiteModePrefs.DisableExtraLights = EditorGUILayout.Toggle("Matikan Point/Spot Lights", DevLiteModePrefs.DisableExtraLights);
            DevLiteModePrefs.DowngradeURP = EditorGUILayout.Toggle("Turunkan URP RenderScale & MSAA Off", DevLiteModePrefs.DowngradeURP);
            using (new EditorGUI.DisabledScope(!DevLiteModePrefs.DowngradeURP))
            {
                DevLiteModePrefs.RenderScale = EditorGUILayout.Slider("URP Render Scale", DevLiteModePrefs.RenderScale, 0.50f, 1.0f);
            }
            DevLiteModePrefs.CapFrameRate60 = EditorGUILayout.Toggle("Batasi 60 FPS (Dinginkan GPU)", DevLiteModePrefs.CapFrameRate60);
            DevLiteModePrefs.ShowOverlayBadge = EditorGUILayout.Toggle("Tampilkan Badge [DEV LITE] di Layar", DevLiteModePrefs.ShowOverlayBadge);

            if (EditorGUI.EndChangeCheck() && DevLiteModePrefs.Enabled)
            {
                _lastSceneViewHiddenCount = ApplySceneViewVisibility();
                if (EditorApplication.isPlaying && DevLiteModeRuntime.Instance != null)
                    DevLiteModeRuntime.Instance.RefreshNow();
                SceneView.RepaintAll();
            }

            if (DevLiteModePrefs.Enabled)
            {
                EditorGUILayout.Space(4);
                string status = EditorApplication.isPlaying && DevLiteModeRuntime.Instance != null
                    ? $"Play Mode aktif: {DevLiteModeRuntime.Instance.HiddenRendererCount} prop berat disembunyikan, {DevLiteModeRuntime.Instance.DisabledLightCount} lampu dimatikan."
                    : $"Edit Mode aktif: {_lastSceneViewHiddenCount} prop berat disembunyikan di Scene View (scene tidak dirty).";
                EditorGUILayout.HelpBox(status, MessageType.None);
            }

            // Special AMD D3D11 Crash Fix Section
            EditorGUILayout.Space(12);
            EditorGUILayout.LabelField("Perbaikan Permanen Anti-Crash AMD (D3D11)", EditorStyles.boldLabel);
            DrawAmdUrpFixButton();

            // Diagnostic Heavy Mesh Scanner
            EditorGUILayout.Space(12);
            EditorGUILayout.LabelField("Diagnostik Scene Aktif", EditorStyles.boldLabel);
            if (GUILayout.Button("Scan Top 15 Objek Terberat di Scene Ini", GUILayout.Height(26)))
            {
                ScanHeavyMeshes();
            }

            if (_topHeavyScan.Count > 0)
            {
                EditorGUILayout.Space(4);
                foreach (var item in _topHeavyScan)
                {
                    EditorGUILayout.BeginHorizontal();
                    EditorGUILayout.LabelField($"{item.name}  ({item.verts:N0} verts)");
                    if (item.go != null && GUILayout.Button("Pilih", GUILayout.Width(52)))
                    {
                        Selection.activeGameObject = item.go;
                        EditorGUIUtility.PingObject(item.go);
                    }
                    EditorGUILayout.EndHorizontal();
                }
            }

            EditorGUILayout.EndScrollView();
        }

        private void DrawAmdUrpFixButton()
        {
            var pcUrp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PcRpAssetPath);
            if (pcUrp == null)
            {
                EditorGUILayout.HelpBox("PC_RPAsset.asset tidak ditemukan di Assets/Settings/.", MessageType.Warning);
                return;
            }

            var so = new SerializedObject(pcUrp);
            var gpuDrawerProp = so.FindProperty("m_GPUResidentDrawerMode");
            bool isGpuDrawerOn = gpuDrawerProp != null && gpuDrawerProp.intValue != 0;

            EditorGUILayout.LabelField($"Status GPU Resident Drawer (PC_RPAsset): {(isGpuDrawerOn ? "ON (Rawan Crash AMD D3D11)" : "OFF (Aman)")}");
            if (GUILayout.Button(isGpuDrawerOn ? "Matikan GPU Resident Drawer + Ringankan Shadow PC_RPAsset" : "Terapkan Preset PC_RPAsset Aman AMD (MSAA 2x, Shadow 1024)", GUILayout.Height(26)))
            {
                if (gpuDrawerProp != null) gpuDrawerProp.intValue = 0; // Disabled
                var msaa = so.FindProperty("m_MSAA");
                if (msaa != null) msaa.intValue = 2;
                var mainShadowRes = so.FindProperty("m_MainLightShadowmapResolution");
                if (mainShadowRes != null) mainShadowRes.intValue = 1024;
                var addShadow = so.FindProperty("m_AdditionalLightShadowsSupported");
                if (addShadow != null) addShadow.boolValue = false;
                var shadowDist = so.FindProperty("m_ShadowDistance");
                if (shadowDist != null) shadowDist.floatValue = 35f;
                var softQual = so.FindProperty("m_SoftShadowQuality");
                if (softQual != null) softQual.intValue = 1; // Low
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(pcUrp);
                // The other graphics modes must avoid the same crash.
                foreach (string path in new[] { "Assets/Settings/Sedang_RPAsset.asset", "Assets/Settings/Rendah_RPAsset.asset" })
                {
                    var other = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
                    if (other == null) continue;
                    other.gpuResidentDrawerMode = UnityEngine.Rendering.GPUResidentDrawerMode.Disabled;
                    EditorUtility.SetDirty(other);
                }
                AssetDatabase.SaveAssets();
                Debug.Log("[DevLiteMode] PC_RPAsset dioptimalkan untuk stabilitas AMD D3D11 (GPU Resident Drawer OFF, MSAA 2x, Shadow 1024 / 35m).");
            }
        }

        private void ScanHeavyMeshes()
        {
            _topHeavyScan.Clear();
            var renderers = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            foreach (var mr in renderers)
            {
                if (mr == null) continue;
                int verts = DevLiteModePrefs.GetVertexCountSafe(mr);
                if (verts >= 10000)
                    _topHeavyScan.Add((mr.name, verts, mr.gameObject));
            }
            _topHeavyScan.Sort((a, b) => b.verts.CompareTo(a.verts));
            if (_topHeavyScan.Count > 15)
                _topHeavyScan.RemoveRange(15, _topHeavyScan.Count - 15);
        }
    }
}
