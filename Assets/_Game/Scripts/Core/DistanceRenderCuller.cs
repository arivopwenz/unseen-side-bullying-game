using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BullyingGame.Core
{
    /// <summary>
    /// Lightweight GPU Render Culling component using Unity's native C++ CullingGroup.
    /// Complements baked Static Occlusion Culling by culling distant static props & furniture,
    /// disabling realtime shadow casting on distant props, and culling distant realtime Point/Spot lights.
    /// Uses Mesh.vertexCount (works safely on non-readable meshes with zero GC or runtime errors).
    /// </summary>
    public class DistanceRenderCuller : MonoBehaviour
    {
        [Header("Target Camera (Auto-finds Camera.main if empty)")]
        [SerializeField] private UnityEngine.Camera targetCamera;

        [Header("Culling Distances (Meters)")]
        [Tooltip("Small/medium props beyond this distance disable realtime shadows.")]
        [SerializeField, Min(5f)] private float propShadowCullDistance = 18f;

        [Tooltip("Small/medium props beyond this distance are completely culled from rendering.")]
        [SerializeField, Min(10f)] private float propRenderCullDistance = 36f;

        [Tooltip("Larger props/buildings beyond this distance are culled from rendering.")]
        [SerializeField, Min(20f)] private float largePropRenderCullDistance = 75f;

        [Tooltip("Objects with bounding diagonal larger than this are treated as large structures (ground/walls) and never culled.")]
        [SerializeField, Min(5f)] private float maxCullableBoundsDiagonal = 28f;

        [Tooltip("Ultra-high-poly props (>= heavyVertexThreshold verts) use tighter render & shadow cull distances.")]
        [SerializeField] private int heavyVertexThreshold = 45000;
        [SerializeField, Min(5f)] private float heavyPropShadowCullDistance = 12f;
        [SerializeField, Min(10f)] private float heavyPropRenderCullDistance = 26f;

        [Tooltip("Extend visibility of school props without extending realtime shadows or lights.")]
        [SerializeField, Range(1f, 3f)] private float viewDistanceMultiplier = 1.8f;

        [Header("Light Culling")]
        [SerializeField] private bool cullDistantRealtimeLights = true;
        [SerializeField, Min(10f)] private float lightCullDistance = 26f;

        [Header("Debug Stats (Read-Only)")]
        [SerializeField] private int trackedRenderers;
        [SerializeField] private int culledRenderers;
        [SerializeField] private int shadowCulledRenderers;
        [SerializeField] private int trackedLights;
        [SerializeField] private int culledLights;

        private struct TrackedRenderer
        {
            public MeshRenderer renderer;
            public ShadowCastingMode originalShadowMode;
            public Vector3 boundsCenter;
            public bool isHeavy;
            public bool isLarge;
        }

        private struct TrackedLight
        {
            public Light light;
            public bool originalEnabled;
        }

        private CullingGroup _propGroup;
        private CullingGroup _heavyGroup;
        private CullingGroup _lightGroup;

        private readonly List<TrackedRenderer> _normalProps = new List<TrackedRenderer>();
        private readonly List<TrackedRenderer> _heavyProps = new List<TrackedRenderer>();
        private readonly List<TrackedLight> _lights = new List<TrackedLight>();

        private BoundingSphere[] _normalSpheres;
        private BoundingSphere[] _heavySpheres;
        private BoundingSphere[] _lightSpheres;

        public int TrackedRendererCount => trackedRenderers;
        public int CulledRendererCount => culledRenderers;
        public int ShadowCulledRendererCount => shadowCulledRenderers;
        public int TrackedLightCount => trackedLights;
        public int CulledLightCount => culledLights;

        private void Start()
        {
            propRenderCullDistance *= viewDistanceMultiplier;
            largePropRenderCullDistance *= viewDistanceMultiplier;
            heavyPropRenderCullDistance *= viewDistanceMultiplier;
            InitializeCulling();
        }

        private bool countsDirty;

        private void Update()
        {
            // Many objects can cross a distance band at once. Count them once per frame.
            if (countsDirty)
            {
                RecountCulled();
                countsDirty = false;
            }
            if (targetCamera == null)
            {
                targetCamera = UnityEngine.Camera.main;
                BindCameraToGroups();
            }

            if (targetCamera != null)
            {
                Vector3 refPos = targetCamera.transform.position;
                _propGroup?.SetDistanceReferencePoint(refPos);
                _heavyGroup?.SetDistanceReferencePoint(refPos);
                _lightGroup?.SetDistanceReferencePoint(refPos);
            }
        }

        private void OnDisable()
        {
            DisposeGroupsAndRestore();
        }

        private void OnDestroy()
        {
            DisposeGroupsAndRestore();
        }

        private void InitializeCulling()
        {
            DisposeGroupsAndRestore();

            if (targetCamera == null) targetCamera = UnityEngine.Camera.main;
            _normalProps.Clear();
            _heavyProps.Clear();
            _lights.Clear();

            var allRenderers = FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            foreach (var mr in allRenderers)
            {
                if (mr == null || !mr.enabled) continue;
                if (ShouldSkipRenderer(mr)) continue;
                // Jendela, tiang, dan dinding bagian dari gedung: kalau disembunyikan, dari seberang lapangan gedungnya tampak bolong.
                if (mr.name.StartsWith("Windows")) continue;
                if (mr.sharedMaterial != null && mr.sharedMaterial.shader.name == "UnseenSide/Bangunan Sekolah") continue;

                Bounds b = mr.bounds;
                float diag = b.size.magnitude;
                if (diag <= 0.01f || diag > maxCullableBoundsDiagonal) continue;

                int verts = 0;
                var mf = mr.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null)
                    verts = mf.sharedMesh.vertexCount; // Safe even when mesh.isReadable == false

                var item = new TrackedRenderer
                {
                    renderer = mr,
                    originalShadowMode = mr.shadowCastingMode,
                    boundsCenter = b.center,
                    isHeavy = verts >= heavyVertexThreshold,
                    isLarge = diag > 9f
                };

                if (item.isHeavy)
                    _heavyProps.Add(item);
                else
                    _normalProps.Add(item);
            }

            if (cullDistantRealtimeLights)
            {
                var allLights = FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
                foreach (var l in allLights)
                {
                    if (l == null || !l.enabled) continue;
                    if (l.type == LightType.Directional) continue;
                    _lights.Add(new TrackedLight { light = l, originalEnabled = l.enabled });
                }
            }

            SetupNormalGroup();
            SetupHeavyGroup();
            SetupLightGroup();
            BindCameraToGroups();

            trackedRenderers = _normalProps.Count + _heavyProps.Count;
            trackedLights = _lights.Count;
            RecountCulled();
        }

        private static bool ShouldSkipRenderer(MeshRenderer mr)
        {
            if (mr.GetComponentInParent<CharacterController>() != null) return true;
            if (mr.GetComponentInParent<Animator>() != null) return true;
            if (mr.GetComponentInParent<BullyingGame.Interaction.SwingDoor>() != null) return true;
            if (mr.GetComponentInParent<BullyingGame.Interaction.IInteractable>() != null) return true;
            if (mr.GetComponentInParent<Canvas>() != null) return true;
            if (mr.GetComponentInParent<CarriedProp>() != null) return true;

            string n = mr.name.ToLowerInvariant();
            if (n.Contains("ground") || n.Contains("terrain") || n.Contains("floor") || n.Contains("lantai") || n.Contains("sky") || n.Contains("dinding") || n.Contains("wall"))
                return true;

            return false;
        }

        private void SetupNormalGroup()
        {
            if (_normalProps.Count == 0) return;
            _normalSpheres = new BoundingSphere[_normalProps.Count];
            for (int i = 0; i < _normalProps.Count; i++)
            {
                Bounds b = _normalProps[i].renderer.bounds;
                _normalSpheres[i] = new BoundingSphere(b.center, Mathf.Max(0.25f, b.extents.magnitude));
            }

            _propGroup = new CullingGroup();
            _propGroup.SetBoundingSpheres(_normalSpheres);
            _propGroup.SetBoundingSphereCount(_normalSpheres.Length);
            _propGroup.SetBoundingDistances(new float[]
            {
                propShadowCullDistance,
                propRenderCullDistance,
                largePropRenderCullDistance
            });
            _propGroup.onStateChanged = OnNormalPropStateChanged;
        }

        private void SetupHeavyGroup()
        {
            if (_heavyProps.Count == 0) return;
            _heavySpheres = new BoundingSphere[_heavyProps.Count];
            for (int i = 0; i < _heavyProps.Count; i++)
            {
                Bounds b = _heavyProps[i].renderer.bounds;
                _heavySpheres[i] = new BoundingSphere(b.center, Mathf.Max(0.5f, b.extents.magnitude));
            }

            _heavyGroup = new CullingGroup();
            _heavyGroup.SetBoundingSpheres(_heavySpheres);
            _heavyGroup.SetBoundingSphereCount(_heavySpheres.Length);
            _heavyGroup.SetBoundingDistances(new float[]
            {
                heavyPropShadowCullDistance,
                heavyPropRenderCullDistance
            });
            _heavyGroup.onStateChanged = OnHeavyPropStateChanged;
        }

        private void SetupLightGroup()
        {
            if (_lights.Count == 0) return;
            _lightSpheres = new BoundingSphere[_lights.Count];
            for (int i = 0; i < _lights.Count; i++)
            {
                _lightSpheres[i] = new BoundingSphere(_lights[i].light.transform.position, Mathf.Max(2f, _lights[i].light.range));
            }

            _lightGroup = new CullingGroup();
            _lightGroup.SetBoundingSpheres(_lightSpheres);
            _lightGroup.SetBoundingSphereCount(_lightSpheres.Length);
            _lightGroup.SetBoundingDistances(new float[] { lightCullDistance });
            _lightGroup.onStateChanged = OnLightStateChanged;
        }

        private void BindCameraToGroups()
        {
            if (targetCamera == null) return;
            Vector3 refPos = targetCamera.transform.position;

            if (_propGroup != null)
            {
                _propGroup.targetCamera = targetCamera;
                _propGroup.SetDistanceReferencePoint(refPos);
                for (int i = 0; i < _normalProps.Count; i++)
                {
                    float dist = Vector3.Distance(refPos, _normalProps[i].boundsCenter) - _normalSpheres[i].radius;
                    int band = dist <= propShadowCullDistance ? 0 : (dist <= propRenderCullDistance ? 1 : (dist <= largePropRenderCullDistance ? 2 : 3));
                    ApplyNormalPropDistance(i, band);
                }
            }

            if (_heavyGroup != null)
            {
                _heavyGroup.targetCamera = targetCamera;
                _heavyGroup.SetDistanceReferencePoint(refPos);
                for (int i = 0; i < _heavyProps.Count; i++)
                {
                    float dist = Vector3.Distance(refPos, _heavyProps[i].boundsCenter) - _heavySpheres[i].radius;
                    int band = dist <= heavyPropShadowCullDistance ? 0 : (dist <= heavyPropRenderCullDistance ? 1 : 2);
                    ApplyHeavyPropDistance(i, band);
                }
            }

            if (_lightGroup != null)
            {
                _lightGroup.targetCamera = targetCamera;
                _lightGroup.SetDistanceReferencePoint(refPos);
                for (int i = 0; i < _lights.Count; i++)
                {
                    float dist = Vector3.Distance(refPos, _lights[i].light.transform.position) - _lightSpheres[i].radius;
                    ApplyLightState(i, dist <= lightCullDistance ? 0 : 1);
                }
            }
        }

        private void OnNormalPropStateChanged(CullingGroupEvent evt)
        {
            ApplyNormalPropDistance(evt.index, evt.currentDistance);
            countsDirty = true;
        }

        private void OnHeavyPropStateChanged(CullingGroupEvent evt)
        {
            ApplyHeavyPropDistance(evt.index, evt.currentDistance);
            countsDirty = true;
        }

        private void OnLightStateChanged(CullingGroupEvent evt)
        {
            ApplyLightState(evt.index, evt.currentDistance);
            countsDirty = true;
        }

        private void ApplyNormalPropDistance(int idx, int distBand)
        {
            if (idx < 0 || idx >= _normalProps.Count) return;
            var item = _normalProps[idx];
            if (item.renderer == null) return;

            int maxVisibleBand = item.isLarge ? 2 : 1;
            bool shouldRender = distBand <= maxVisibleBand;
            if (item.renderer.enabled != shouldRender)
                item.renderer.enabled = shouldRender;

            if (shouldRender)
            {
                ShadowCastingMode desiredShadow = distBand == 0 ? item.originalShadowMode : ShadowCastingMode.Off;
                if (item.renderer.shadowCastingMode != desiredShadow)
                    item.renderer.shadowCastingMode = desiredShadow;
            }
        }

        private void ApplyHeavyPropDistance(int idx, int distBand)
        {
            if (idx < 0 || idx >= _heavyProps.Count) return;
            var item = _heavyProps[idx];
            if (item.renderer == null) return;

            bool shouldRender = distBand <= 1;
            if (item.renderer.enabled != shouldRender)
                item.renderer.enabled = shouldRender;

            if (shouldRender)
            {
                ShadowCastingMode desiredShadow = distBand == 0 ? item.originalShadowMode : ShadowCastingMode.Off;
                if (item.renderer.shadowCastingMode != desiredShadow)
                    item.renderer.shadowCastingMode = desiredShadow;
            }
        }

        private void ApplyLightState(int idx, int distBand)
        {
            if (idx < 0 || idx >= _lights.Count) return;
            var item = _lights[idx];
            if (item.light == null) return;

            bool shouldEnable = item.originalEnabled && distBand == 0;
            if (item.light.enabled != shouldEnable)
                item.light.enabled = shouldEnable;
        }

        private void RecountCulled()
        {
            int rc = 0, sc = 0;
            for (int i = 0; i < _normalProps.Count; i++)
            {
                var r = _normalProps[i].renderer;
                if (r == null) continue;
                if (!r.enabled) rc++;
                else if (r.shadowCastingMode == ShadowCastingMode.Off && _normalProps[i].originalShadowMode != ShadowCastingMode.Off) sc++;
            }
            for (int i = 0; i < _heavyProps.Count; i++)
            {
                var r = _heavyProps[i].renderer;
                if (r == null) continue;
                if (!r.enabled) rc++;
                else if (r.shadowCastingMode == ShadowCastingMode.Off && _heavyProps[i].originalShadowMode != ShadowCastingMode.Off) sc++;
            }
            culledRenderers = rc;
            shadowCulledRenderers = sc;

            int lc = 0;
            for (int i = 0; i < _lights.Count; i++)
                if (_lights[i].light != null && !_lights[i].light.enabled) lc++;
            culledLights = lc;
        }

        private void DisposeGroupsAndRestore()
        {
            if (_propGroup != null) { _propGroup.Dispose(); _propGroup = null; }
            if (_heavyGroup != null) { _heavyGroup.Dispose(); _heavyGroup = null; }
            if (_lightGroup != null) { _lightGroup.Dispose(); _lightGroup = null; }

            for (int i = 0; i < _normalProps.Count; i++)
            {
                if (_normalProps[i].renderer != null)
                {
                    _normalProps[i].renderer.enabled = true;
                    _normalProps[i].renderer.shadowCastingMode = _normalProps[i].originalShadowMode;
                }
            }
            for (int i = 0; i < _heavyProps.Count; i++)
            {
                if (_heavyProps[i].renderer != null)
                {
                    _heavyProps[i].renderer.enabled = true;
                    _heavyProps[i].renderer.shadowCastingMode = _heavyProps[i].originalShadowMode;
                }
            }
            for (int i = 0; i < _lights.Count; i++)
            {
                if (_lights[i].light != null)
                    _lights[i].light.enabled = _lights[i].originalEnabled;
            }
        }
    }
}
