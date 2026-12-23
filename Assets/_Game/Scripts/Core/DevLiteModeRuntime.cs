#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace BullyingGame.Core
{
    public enum DevLitePreset
    {
        Off = 0,
        DevLite = 1,
        UltraPotato = 2
    }

    /// <summary>
    /// Shared EditorPrefs configuration for Developer Lite Mode (stored locally, never touches scenes or Git).
    /// </summary>
    public static class DevLiteModePrefs
    {
        private const string Prefix = "UnseenSide.DevLite.";

        public static bool Enabled
        {
            get => EditorPrefs.GetBool(Prefix + "Enabled", false);
            set => EditorPrefs.SetBool(Prefix + "Enabled", value);
        }

        public static DevLitePreset ActivePreset
        {
            get => (DevLitePreset)EditorPrefs.GetInt(Prefix + "Preset", (int)DevLitePreset.DevLite);
            set => EditorPrefs.SetInt(Prefix + "Preset", (int)value);
        }

        public static bool HideHeavyProps
        {
            get => EditorPrefs.GetBool(Prefix + "HideHeavyProps", true);
            set => EditorPrefs.SetBool(Prefix + "HideHeavyProps", value);
        }

        public static int HeavyVertexThreshold
        {
            get => EditorPrefs.GetInt(Prefix + "HeavyVertexThreshold", 45000);
            set => EditorPrefs.SetInt(Prefix + "HeavyVertexThreshold", Mathf.Clamp(value, 5000, 500000));
        }

        public static bool HideOuterEnvironment
        {
            get => EditorPrefs.GetBool(Prefix + "HideOuterEnv", false);
            set => EditorPrefs.SetBool(Prefix + "HideOuterEnv", value);
        }

        public static bool DisableShadows
        {
            get => EditorPrefs.GetBool(Prefix + "DisableShadows", true);
            set => EditorPrefs.SetBool(Prefix + "DisableShadows", value);
        }

        public static bool DisablePostProcessing
        {
            get => EditorPrefs.GetBool(Prefix + "DisablePostFX", true);
            set => EditorPrefs.SetBool(Prefix + "DisablePostFX", value);
        }

        public static bool DisableExtraLights
        {
            get => EditorPrefs.GetBool(Prefix + "DisableExtraLights", true);
            set => EditorPrefs.SetBool(Prefix + "DisableExtraLights", value);
        }

        public static bool DowngradeURP
        {
            get => EditorPrefs.GetBool(Prefix + "DowngradeURP", true);
            set => EditorPrefs.SetBool(Prefix + "DowngradeURP", value);
        }

        public static float RenderScale
        {
            get => EditorPrefs.GetFloat(Prefix + "RenderScale", 0.80f);
            set => EditorPrefs.SetFloat(Prefix + "RenderScale", Mathf.Clamp(value, 0.50f, 1.0f));
        }

        public static bool CapFrameRate60
        {
            get => EditorPrefs.GetBool(Prefix + "Cap60FPS", true);
            set => EditorPrefs.SetBool(Prefix + "Cap60FPS", value);
        }

        public static bool ShowOverlayBadge
        {
            get => EditorPrefs.GetBool(Prefix + "ShowBadge", true);
            set => EditorPrefs.SetBool(Prefix + "ShowBadge", value);
        }

        public static void ApplyPreset(DevLitePreset preset)
        {
            ActivePreset = preset;
            switch (preset)
            {
                case DevLitePreset.Off:
                    Enabled = false;
                    break;
                case DevLitePreset.DevLite:
                    Enabled = true;
                    HideHeavyProps = true;
                    HeavyVertexThreshold = 45000;
                    HideOuterEnvironment = false;
                    DisableShadows = true;
                    DisablePostProcessing = true;
                    DisableExtraLights = true;
                    DowngradeURP = true;
                    RenderScale = 0.80f;
                    CapFrameRate60 = true;
                    break;
                case DevLitePreset.UltraPotato:
                    Enabled = true;
                    HideHeavyProps = true;
                    HeavyVertexThreshold = 15000;
                    HideOuterEnvironment = true;
                    DisableShadows = true;
                    DisablePostProcessing = true;
                    DisableExtraLights = true;
                    DowngradeURP = true;
                    RenderScale = 0.65f;
                    CapFrameRate60 = true;
                    break;
            }
        }

        public static bool IsProtectedRenderer(MeshRenderer mr)
        {
            if (mr == null) return true;
            // Level01 stores the pickup meshes separately from their interaction points.
            if (mr.transform.parent && mr.transform.parent.name == "QuestItems") return true;
            if (mr.GetComponentInParent<CharacterController>() != null) return true;
            if (mr.GetComponentInParent<Animator>() != null) return true;
            if (mr.GetComponentInParent<BullyingGame.Interaction.SwingDoor>() != null) return true;
            if (mr.GetComponentInParent<BullyingGame.Interaction.IInteractable>() != null) return true;
            if (mr.GetComponentInParent<Canvas>() != null) return true;

            string n = mr.name.ToLowerInvariant();
            if (n.Contains("ground") || n.Contains("terrain") || n.Contains("floor") || n.Contains("lantai") ||
                n.Contains("sky") || n.Contains("dinding") || n.Contains("wall"))
                return true;

            return false;
        }

        public static bool IsOuterEnvironmentRenderer(MeshRenderer mr)
        {
            if (mr == null) return false;
            Transform t = mr.transform;
            while (t != null)
            {
                string n = t.name;
                if (n.IndexOf("Outer_Environment", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("Ground_Luar", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
                t = t.parent;
            }
            return false;
        }

        public static int GetVertexCountSafe(MeshRenderer mr)
        {
            if (mr == null) return 0;
            var mf = mr.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) return 0;
            return mf.sharedMesh.vertexCount;
        }
    }

    /// <summary>
    /// Editor-only Play Mode runtime handler for Developer Lite Mode.
    /// Automatically disables heavy prop MeshRenderers (leaving colliders, quest logic & NavMesh intact),
    /// softens URP graphics settings, supports live F8 toggle, and cleanly restores all original values on disable/exit.
    /// Compiled out completely (#if UNITY_EDITOR) from final builds.
    /// </summary>
    public sealed class DevLiteModeRuntime : MonoBehaviour
    {
        public static DevLiteModeRuntime Instance { get; private set; }

        private struct SavedRenderer
        {
            public MeshRenderer renderer;
            public bool wasEnabled;
            public ShadowCastingMode originalShadow;
        }

        private struct SavedLight
        {
            public Light light;
            public bool wasEnabled;
            public LightShadows originalShadows;
        }

        private struct SavedVolume
        {
            public Volume volume;
            public bool wasEnabled;
        }

        private readonly List<SavedRenderer> _modifiedRenderers = new List<SavedRenderer>();
        private readonly List<SavedLight> _modifiedLights = new List<SavedLight>();
        private readonly List<SavedVolume> _modifiedVolumes = new List<SavedVolume>();

        private UniversalRenderPipelineAsset _modifiedUrpAsset;
        private float _origRenderScale = 1f;
        private int _origMsaa = 1;
        private float _origShadowDistance = 50f;
        private bool _urpCaptured;

        private int _origTargetFps = -1;
        private int _origVSync = 1;
        private bool _fpsCaptured;

        private bool _isApplied;
        private int _hiddenRendererCount;
        private int _disabledLightCount;
        private float _smoothedDelta = 0.016f;
        private GUIStyle _badgeStyle;

        public int HiddenRendererCount => _hiddenRendererCount;
        public int DisabledLightCount => _disabledLightCount;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (Instance != null) return;
            var go = new GameObject("[DevLiteModeRuntime]");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<DevLiteModeRuntime>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            SceneManager.sceneLoaded += OnSceneLoaded;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        private void Start()
        {
            RefreshNow();
        }

        private void Update()
        {
            _smoothedDelta = Mathf.Lerp(_smoothedDelta, Time.unscaledDeltaTime, 0.1f);

            var kb = Keyboard.current;
            if (kb != null && kb.f8Key.wasPressedThisFrame)
            {
                DevLiteModePrefs.Enabled = !DevLiteModePrefs.Enabled;
                RefreshNow();
                Debug.Log($"[DevLiteMode] {(DevLiteModePrefs.Enabled ? "ENABLED" : "DISABLED")} via F8 (Hidden props: {_hiddenRendererCount}, Disabled lights: {_disabledLightCount})");
            }
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (DevLiteModePrefs.Enabled)
                RefreshNow();
        }

        private void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingPlayMode)
            {
                RestoreAll();
            }
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            RestoreAll();
            if (Instance == this) Instance = null;
        }

        public void RefreshNow()
        {
            RestoreAll();
            if (!DevLiteModePrefs.Enabled) return;
            ApplyCurrentSettings();
        }

        private void ApplyCurrentSettings()
        {
            _isApplied = true;
            _hiddenRendererCount = 0;
            _disabledLightCount = 0;

            bool hideHeavy = DevLiteModePrefs.HideHeavyProps;
            int vertThreshold = DevLiteModePrefs.HeavyVertexThreshold;
            bool hideOuter = DevLiteModePrefs.HideOuterEnvironment;
            bool disableShadows = DevLiteModePrefs.DisableShadows;

            // 1. Disable MeshRenderer on heavy/outer decorative props (keep colliders & scripts running!)
            var renderers = FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            foreach (var mr in renderers)
            {
                if (mr == null || !mr.enabled) continue;
                if (DevLiteModePrefs.IsProtectedRenderer(mr)) continue;

                bool isOuter = hideOuter && DevLiteModePrefs.IsOuterEnvironmentRenderer(mr);
                bool isHeavy = hideHeavy && DevLiteModePrefs.GetVertexCountSafe(mr) >= vertThreshold;

                if (isOuter || isHeavy)
                {
                    _modifiedRenderers.Add(new SavedRenderer
                    {
                        renderer = mr,
                        wasEnabled = mr.enabled,
                        originalShadow = mr.shadowCastingMode
                    });
                    mr.enabled = false;
                    _hiddenRendererCount++;
                }
                else if (disableShadows && mr.shadowCastingMode != ShadowCastingMode.Off)
                {
                    _modifiedRenderers.Add(new SavedRenderer
                    {
                        renderer = mr,
                        wasEnabled = mr.enabled,
                        originalShadow = mr.shadowCastingMode
                    });
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                }
            }

            // 2. Lights
            if (disableShadows || DevLiteModePrefs.DisableExtraLights)
            {
                var lights = FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
                foreach (var l in lights)
                {
                    if (l == null || !l.enabled) continue;
                    bool shouldDisable = DevLiteModePrefs.DisableExtraLights && l.type != LightType.Directional;
                    bool shouldKillShadow = disableShadows && l.shadows != LightShadows.None;

                    if (shouldDisable || shouldKillShadow)
                    {
                        _modifiedLights.Add(new SavedLight
                        {
                            light = l,
                            wasEnabled = l.enabled,
                            originalShadows = l.shadows
                        });
                        if (shouldDisable)
                        {
                            l.enabled = false;
                            _disabledLightCount++;
                        }
                        else if (shouldKillShadow)
                        {
                            l.shadows = LightShadows.None;
                        }
                    }
                }
            }

            // 3. Post-Processing Volumes
            if (DevLiteModePrefs.DisablePostProcessing)
            {
                var volumes = FindObjectsByType<Volume>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
                foreach (var v in volumes)
                {
                    if (v == null || !v.enabled) continue;
                    _modifiedVolumes.Add(new SavedVolume { volume = v, wasEnabled = v.enabled });
                    v.enabled = false;
                }
            }

            // 4. Runtime URP temporary downgrade (restored automatically on exit/disable)
            if (DevLiteModePrefs.DowngradeURP || disableShadows)
            {
                var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
                if (urp != null)
                {
                    if (!_urpCaptured)
                    {
                        _modifiedUrpAsset = urp;
                        _origRenderScale = urp.renderScale;
                        _origMsaa = urp.msaaSampleCount;
                        _origShadowDistance = urp.shadowDistance;
                        _urpCaptured = true;
                    }
                    if (DevLiteModePrefs.DowngradeURP)
                    {
                        urp.renderScale = DevLiteModePrefs.RenderScale;
                        urp.msaaSampleCount = 1;
                    }
                    if (disableShadows)
                    {
                        urp.shadowDistance = 0f;
                    }
                }
            }

            // 5. FPS Cap
            if (DevLiteModePrefs.CapFrameRate60)
            {
                if (!_fpsCaptured)
                {
                    _origTargetFps = Application.targetFrameRate;
                    _origVSync = QualitySettings.vSyncCount;
                    _fpsCaptured = true;
                }
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = 60;
            }
        }

        internal void RestoreAll()
        {
            for (int i = 0; i < _modifiedRenderers.Count; i++)
            {
                var s = _modifiedRenderers[i];
                if (s.renderer != null)
                {
                    s.renderer.enabled = s.wasEnabled;
                    s.renderer.shadowCastingMode = s.originalShadow;
                }
            }
            _modifiedRenderers.Clear();

            for (int i = 0; i < _modifiedLights.Count; i++)
            {
                var s = _modifiedLights[i];
                if (s.light != null)
                {
                    s.light.enabled = s.wasEnabled;
                    s.light.shadows = s.originalShadows;
                }
            }
            _modifiedLights.Clear();

            for (int i = 0; i < _modifiedVolumes.Count; i++)
            {
                var s = _modifiedVolumes[i];
                if (s.volume != null) s.volume.enabled = s.wasEnabled;
            }
            _modifiedVolumes.Clear();

            if (_urpCaptured && _modifiedUrpAsset != null)
            {
                _modifiedUrpAsset.renderScale = _origRenderScale;
                _modifiedUrpAsset.msaaSampleCount = _origMsaa;
                _modifiedUrpAsset.shadowDistance = _origShadowDistance;
                _urpCaptured = false;
                _modifiedUrpAsset = null;
            }

            if (_fpsCaptured)
            {
                QualitySettings.vSyncCount = _origVSync;
                Application.targetFrameRate = _origTargetFps;
                _fpsCaptured = false;
            }

            _isApplied = false;
            _hiddenRendererCount = 0;
            _disabledLightCount = 0;
        }

        private void OnGUI()
        {
            if (!_isApplied || !DevLiteModePrefs.ShowOverlayBadge) return;

            if (_badgeStyle == null)
            {
                _badgeStyle = new GUIStyle(GUI.skin.box)
                {
                    fontSize = 13,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleLeft
                };
                _badgeStyle.normal.textColor = new Color32(255, 224, 130, 255);
            }

            int fps = _smoothedDelta > 0.0001f ? Mathf.RoundToInt(1f / _smoothedDelta) : 60;
            string label = $"  DEV LITE ({DevLiteModePrefs.ActivePreset})  |  {fps} FPS  |  -{_hiddenRendererCount} prop  |  [F8] Toggle";
            GUI.Box(new Rect(12f, 12f, 430f, 28f), label, _badgeStyle);
        }
    }
}
#endif
