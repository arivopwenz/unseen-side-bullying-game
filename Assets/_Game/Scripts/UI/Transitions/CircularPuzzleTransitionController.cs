using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BullyingGame.UI.Transitions
{
    public enum TransitionState
    {
        Idle,
        Closing,
        Covered,
        Revealing
    }

    [Serializable]
    public class RingSegmentSpec
    {
        [Range(0f, 360f)] public float startAngle = 0f;
        [Range(1f, 360f)] public float sweepAngle = 90f;
        [Min(0f)] public float initialRadialOffset = 95f;
        public float initialAngleOffset = 12f;
        [Range(0f, 1f)] public float initialAlpha = 0.15f;
    }

    [Serializable]
    public class RingLayerSpec
    {
        public string ringName = "Ring_Layer";
        [Min(5f)] public float outerRadius = 250f;
        [Min(1f)] public float thickness = 28f;
        public Color color = new Color32(0x19, 0x34, 0x51, 0xFF);
        public float initialRotation = -110f;
        public float finalRotation = 0f;
        public bool roundedCaps = true;
        public List<RingSegmentSpec> segments = new List<RingSegmentSpec>();
    }

    /// <summary>
    /// Reusable concentric segmented circular puzzle transition controller for UNSEEN SIDE.
    /// Visual-only coordinator: manages Assemble -> Counter-Rotate -> Lock -> Rotate+Zoom -> Covered -> Reveal.
    /// Does NOT call SceneManager.LoadScene, modify GameState, or advance quest steps.
    /// </summary>
    public class CircularPuzzleTransitionController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Canvas transitionCanvas;
        [SerializeField] private CanvasScaler canvasScaler;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private Image fullScreenBlocker;
        [SerializeField] private RectTransform puzzleContainer;
        [SerializeField] private SegmentedRingGraphic centerFill;
        [SerializeField] private Image fullScreenCover;
        [SerializeField] private AudioSource sfxSource;

        [Header("Palette & Cover")]
        [SerializeField] private Color coverColor = new Color32(0x19, 0x34, 0x51, 0xFF); // Navy #193451
        [SerializeField] private int sortingOrder = 9000;

        [Header("Timing (Unscaled Seconds)")]
        [SerializeField, Min(0.05f)] private float assembleDuration = 0.35f;
        [SerializeField, Min(0.05f)] private float rotateDuration = 0.40f;
        [SerializeField, Min(0.05f)] private float lockDuration = 0.15f;
        [SerializeField, Min(0.05f)] private float zoomDuration = 0.45f;
        [SerializeField, Min(0.05f)] private float revealDuration = 0.55f;

        internal void SetRevealDuration(float seconds) => revealDuration = Mathf.Max(.05f, seconds);

        [Header("Motion Parameters")]
        [SerializeField] private float zoomRotationDegrees = 180f;
        [SerializeField, Min(1f)] private float lockPulseScale = 1.035f;
        [SerializeField, Min(1.01f)] private float coverageMargin = 1.08f;
        [SerializeField, Min(0.1f)] private float initialContainerScale = 1.0f;
        [SerializeField, Min(0f)] private float revealSeparationDistance = 65f;
        [SerializeField, Min(50f)] private float opaqueDiskRadius = 300f;

        [Header("Options & Audio")]
        [SerializeField] private bool enableTransition = true;
        [SerializeField] private bool playSfx = false;
        [SerializeField] private AudioClip lockSnapSfx;
        [SerializeField] private AudioClip zoomWhooshSfx;
        [SerializeField] private bool debugLogging = false;

        [Header("Ring Layers Configuration")]
        [SerializeField] private List<RingLayerSpec> ringLayers = new List<RingLayerSpec>();

        public TransitionState State { get; private set; } = TransitionState.Idle;
        private SpiralPuzzleWipe spiral;
        public bool IsBusy => State == TransitionState.Closing || State == TransitionState.Revealing;
        public bool IsCovered => State == TransitionState.Covered;
        public bool IsTransitionEnabled => enableTransition;

        public event Action OnCovered;
        public event Action OnRevealed;

        private sealed class RuntimeSegmentBind
        {
            public RingSegmentSpec spec;
            public RectTransform rect;
            public SegmentedRingGraphic graphic;
            public Vector2 radialDir;
        }

        private sealed class RuntimeRingBind
        {
            public RingLayerSpec spec;
            public RectTransform ringRect;
            public readonly List<RuntimeSegmentBind> segments = new List<RuntimeSegmentBind>();
        }

        private readonly List<RuntimeRingBind> _runtimeRings = new List<RuntimeRingBind>();
        private Coroutine _activeRoutine;

        private void Awake()
        {
            EnsureDefaultRingSpecsIfEmpty();
            CacheOrBindRuntimeHierarchy();
            ResetVisuals();
        }

        private void OnDisable()
        {
            if (_activeRoutine != null)
            {
                StopCoroutine(_activeRoutine);
                _activeRoutine = null;
            }
            ResetVisuals();
        }

        /// <summary>
        /// Ensures the 5 signature UNSEEN SIDE concentric ring layers exist if the list is empty.
        /// </summary>
        public void EnsureDefaultRingSpecsIfEmpty()
        {
            if (ringLayers != null && ringLayers.Count > 0) return;

            Color navy = new Color32(0x19, 0x34, 0x51, 0xFF);
            Color medBlue = new Color32(0x47, 0x7F, 0xB9, 0xFF);
            Color yellow = new Color32(0xFF, 0xD3, 0x4B, 0xFF);
            Color lightBlue = new Color32(0x9F, 0xC4, 0xE8, 0xFF);
            Color cream = new Color32(0xFF, 0xF1, 0xDC, 0xFF);

            ringLayers = new List<RingLayerSpec>
            {
                new RingLayerSpec
                {
                    ringName = "Ring_Outer",
                    outerRadius = 300f,
                    thickness = 36f,
                    color = navy,
                    initialRotation = -110f,
                    finalRotation = 0f,
                    roundedCaps = true,
                    segments = new List<RingSegmentSpec>
                    {
                        new RingSegmentSpec { startAngle = 0f, sweepAngle = 202f, initialRadialOffset = 115f, initialAngleOffset = -14f, initialAlpha = 0.15f },
                        new RingSegmentSpec { startAngle = 222f, sweepAngle = 70f, initialRadialOffset = 95f, initialAngleOffset = 12f, initialAlpha = 0.15f },
                        new RingSegmentSpec { startAngle = 310f, sweepAngle = 34f, initialRadialOffset = 130f, initialAngleOffset = -10f, initialAlpha = 0.15f }
                    }
                },
                new RingLayerSpec
                {
                    ringName = "Ring_Middle",
                    outerRadius = 260f,
                    thickness = 28f,
                    color = medBlue,
                    initialRotation = 140f,
                    finalRotation = 0f,
                    roundedCaps = true,
                    segments = new List<RingSegmentSpec>
                    {
                        new RingSegmentSpec { startAngle = 18f, sweepAngle = 112f, initialRadialOffset = 90f, initialAngleOffset = 12f, initialAlpha = 0.15f },
                        new RingSegmentSpec { startAngle = 147f, sweepAngle = 76f, initialRadialOffset = 110f, initialAngleOffset = -15f, initialAlpha = 0.15f },
                        new RingSegmentSpec { startAngle = 241f, sweepAngle = 98f, initialRadialOffset = 80f, initialAngleOffset = 10f, initialAlpha = 0.15f }
                    }
                },
                new RingLayerSpec
                {
                    ringName = "Ring_Accent",
                    outerRadius = 225f,
                    thickness = 30f,
                    color = yellow,
                    initialRotation = -95f,
                    finalRotation = 0f,
                    roundedCaps = true,
                    segments = new List<RingSegmentSpec>
                    {
                        new RingSegmentSpec { startAngle = 0f, sweepAngle = 88f, initialRadialOffset = 85f, initialAngleOffset = -11f, initialAlpha = 0.15f },
                        new RingSegmentSpec { startAngle = 102f, sweepAngle = 130f, initialRadialOffset = 105f, initialAngleOffset = 14f, initialAlpha = 0.15f },
                        new RingSegmentSpec { startAngle = 249f, sweepAngle = 94f, initialRadialOffset = 95f, initialAngleOffset = -12f, initialAlpha = 0.15f }
                    }
                },
                new RingLayerSpec
                {
                    ringName = "Ring_Inner",
                    outerRadius = 186f,
                    thickness = 14f,
                    color = lightBlue,
                    initialRotation = 120f,
                    finalRotation = 0f,
                    roundedCaps = true,
                    segments = new List<RingSegmentSpec>
                    {
                        new RingSegmentSpec { startAngle = 35f, sweepAngle = 142f, initialRadialOffset = 75f, initialAngleOffset = 15f, initialAlpha = 0.15f },
                        new RingSegmentSpec { startAngle = 199f, sweepAngle = 133f, initialRadialOffset = 90f, initialAngleOffset = -13f, initialAlpha = 0.15f }
                    }
                },
                new RingLayerSpec
                {
                    ringName = "Ring_Detail",
                    outerRadius = 168f,
                    thickness = 7f,
                    color = cream,
                    initialRotation = -70f,
                    finalRotation = 0f,
                    roundedCaps = true,
                    segments = new List<RingSegmentSpec>
                    {
                        new RingSegmentSpec { startAngle = 0f, sweepAngle = 106f, initialRadialOffset = 70f, initialAngleOffset = -10f, initialAlpha = 0.15f },
                        new RingSegmentSpec { startAngle = 124f, sweepAngle = 92f, initialRadialOffset = 80f, initialAngleOffset = 11f, initialAlpha = 0.15f },
                        new RingSegmentSpec { startAngle = 236f, sweepAngle = 96f, initialRadialOffset = 75f, initialAngleOffset = -9f, initialAlpha = 0.15f }
                    }
                }
            };
        }

        /// <summary>
        /// Idempotently creates or refreshes the prefab child hierarchy and binds all references.
        /// Safe to call in Edit Mode when authoring the prefab or on Awake fallback.
        /// </summary>
        public void BuildOrRefreshHierarchy()
        {
            EnsureDefaultRingSpecsIfEmpty();

            // 1. TransitionCanvas
            Transform canvasTf = transform.Find("TransitionCanvas");
            GameObject canvasGo = canvasTf != null ? canvasTf.gameObject : new GameObject("TransitionCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
            if (canvasTf == null) canvasGo.transform.SetParent(transform, false);

            transitionCanvas = canvasGo.GetComponent<Canvas>();
            if (transitionCanvas == null) transitionCanvas = canvasGo.AddComponent<Canvas>();
            transitionCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            transitionCanvas.sortingOrder = sortingOrder;

            canvasScaler = canvasGo.GetComponent<CanvasScaler>();
            if (canvasScaler == null) canvasScaler = canvasGo.AddComponent<CanvasScaler>();
            canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            canvasScaler.referenceResolution = new Vector2(1920f, 1080f);
            canvasScaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            canvasScaler.matchWidthOrHeight = 0.5f;

            if (canvasGo.GetComponent<GraphicRaycaster>() == null) canvasGo.AddComponent<GraphicRaycaster>();
            canvasGroup = canvasGo.GetComponent<CanvasGroup>();
            if (canvasGroup == null) canvasGroup = canvasGo.AddComponent<CanvasGroup>();

            // 2. FullScreenBlocker
            fullScreenBlocker = EnsureStretchImage(canvasGo.transform, "FullScreenBlocker", new Color(0f, 0f, 0f, 0f), true);

            // 3. PuzzleContainer
            Transform containerTf = canvasGo.transform.Find("PuzzleContainer");
            GameObject containerGo = containerTf != null ? containerTf.gameObject : new GameObject("PuzzleContainer", typeof(RectTransform));
            if (containerTf == null) containerGo.transform.SetParent(canvasGo.transform, false);
            puzzleContainer = containerGo.GetComponent<RectTransform>();
            puzzleContainer.anchorMin = puzzleContainer.anchorMax = puzzleContainer.pivot = new Vector2(0.5f, 0.5f);
            puzzleContainer.anchoredPosition = Vector2.zero;
            puzzleContainer.sizeDelta = new Vector2(700f, 700f);
            puzzleContainer.localScale = Vector3.one;
            puzzleContainer.localRotation = Quaternion.identity;

            // 4. CenterFill (opaque disk inside PuzzleContainer)
            Transform centerTf = puzzleContainer.Find("CenterFill");
            GameObject centerGo = centerTf != null ? centerTf.gameObject : new GameObject("CenterFill", typeof(RectTransform), typeof(CanvasRenderer), typeof(SegmentedRingGraphic));
            if (centerTf == null) centerGo.transform.SetParent(puzzleContainer, false);
            RectTransform centerRt = centerGo.GetComponent<RectTransform>();
            centerRt.anchorMin = centerRt.anchorMax = centerRt.pivot = new Vector2(0.5f, 0.5f);
            centerRt.anchoredPosition = Vector2.zero;
            centerRt.sizeDelta = new Vector2(opaqueDiskRadius * 2f, opaqueDiskRadius * 2f);
            centerFill = centerGo.GetComponent<SegmentedRingGraphic>();
            if (centerFill == null) centerFill = centerGo.AddComponent<SegmentedRingGraphic>();
            centerFill.ConfigureSegment(opaqueDiskRadius, opaqueDiskRadius, 0f, 360f, coverColor, solidDisk: true, roundCaps: false);
            centerFill.AlphaMultiplier = 0f;

            // 5. Ring Layers & Segments
            _runtimeRings.Clear();
            for (int r = 0; r < ringLayers.Count; r++)
            {
                RingLayerSpec layer = ringLayers[r];
                string rName = string.IsNullOrWhiteSpace(layer.ringName) ? $"Ring_{r + 1:00}" : layer.ringName;
                Transform ringTf = puzzleContainer.Find(rName);
                GameObject ringGo = ringTf != null ? ringTf.gameObject : new GameObject(rName, typeof(RectTransform));
                if (ringTf == null) ringGo.transform.SetParent(puzzleContainer, false);

                RectTransform ringRt = ringGo.GetComponent<RectTransform>();
                ringRt.anchorMin = ringRt.anchorMax = ringRt.pivot = new Vector2(0.5f, 0.5f);
                ringRt.anchoredPosition = Vector2.zero;
                ringRt.sizeDelta = new Vector2(layer.outerRadius * 2f, layer.outerRadius * 2f);
                ringRt.localScale = Vector3.one;
                ringRt.localRotation = Quaternion.identity;

                RuntimeRingBind ringBind = new RuntimeRingBind { spec = layer, ringRect = ringRt };

                for (int s = 0; s < layer.segments.Count; s++)
                {
                    RingSegmentSpec segSpec = layer.segments[s];
                    string sName = $"Segment_{s + 1:00}";
                    Transform segTf = ringRt.Find(sName);
                    GameObject segGo = segTf != null ? segTf.gameObject : new GameObject(sName, typeof(RectTransform), typeof(CanvasRenderer), typeof(SegmentedRingGraphic));
                    if (segTf == null) segGo.transform.SetParent(ringRt, false);

                    RectTransform segRt = segGo.GetComponent<RectTransform>();
                    segRt.anchorMin = segRt.anchorMax = segRt.pivot = new Vector2(0.5f, 0.5f);
                    segRt.anchoredPosition = Vector2.zero;
                    segRt.sizeDelta = new Vector2(layer.outerRadius * 2f, layer.outerRadius * 2f);
                    segRt.localScale = Vector3.one;
                    segRt.localRotation = Quaternion.identity;

                    SegmentedRingGraphic segGraphic = segGo.GetComponent<SegmentedRingGraphic>();
                    if (segGraphic == null) segGraphic = segGo.AddComponent<SegmentedRingGraphic>();
                    segGraphic.ConfigureSegment(layer.outerRadius, layer.thickness, segSpec.startAngle, segSpec.sweepAngle, layer.color, solidDisk: false, roundCaps: layer.roundedCaps);

                    float midRad = (segSpec.startAngle + segSpec.sweepAngle * 0.5f) * Mathf.Deg2Rad;
                    ringBind.segments.Add(new RuntimeSegmentBind
                    {
                        spec = segSpec,
                        rect = segRt,
                        graphic = segGraphic,
                        radialDir = new Vector2(Mathf.Cos(midRad), Mathf.Sin(midRad))
                    });
                }

                _runtimeRings.Add(ringBind);
            }

            // 6. FullScreenCover (topmost child of TransitionCanvas)
            fullScreenCover = EnsureStretchImage(canvasGo.transform, "FullScreenCover", coverColor, false);
            fullScreenCover.transform.SetAsLastSibling();
        }

        private void CacheOrBindRuntimeHierarchy()
        {
            if (transitionCanvas == null || puzzleContainer == null || centerFill == null || fullScreenCover == null || fullScreenBlocker == null)
            {
                BuildOrRefreshHierarchy();
                return;
            }

            transitionCanvas.sortingOrder = sortingOrder;
            _runtimeRings.Clear();
            for (int r = 0; r < ringLayers.Count; r++)
            {
                RingLayerSpec layer = ringLayers[r];
                string rName = string.IsNullOrWhiteSpace(layer.ringName) ? $"Ring_{r + 1:00}" : layer.ringName;
                Transform ringTf = puzzleContainer.Find(rName);
                if (ringTf == null)
                {
                    BuildOrRefreshHierarchy();
                    return;
                }
                RuntimeRingBind ringBind = new RuntimeRingBind { spec = layer, ringRect = ringTf.GetComponent<RectTransform>() };
                for (int s = 0; s < layer.segments.Count; s++)
                {
                    RingSegmentSpec segSpec = layer.segments[s];
                    Transform segTf = ringTf.Find($"Segment_{s + 1:00}");
                    if (segTf == null)
                    {
                        BuildOrRefreshHierarchy();
                        return;
                    }
                    var g = segTf.GetComponent<SegmentedRingGraphic>();
                    float midRad = (segSpec.startAngle + segSpec.sweepAngle * 0.5f) * Mathf.Deg2Rad;
                    ringBind.segments.Add(new RuntimeSegmentBind
                    {
                        spec = segSpec,
                        rect = segTf.GetComponent<RectTransform>(),
                        graphic = g,
                        radialDir = new Vector2(Mathf.Cos(midRad), Mathf.Sin(midRad))
                    });
                }
                _runtimeRings.Add(ringBind);
            }
        }

        private static Image EnsureStretchImage(Transform parent, string name, Color color, bool raycast)
        {
            Transform tf = parent.Find(name);
            GameObject go = tf != null ? tf.gameObject : new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            if (tf == null) go.transform.SetParent(parent, false);

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            rt.localScale = Vector3.one;

            Image img = go.GetComponent<Image>();
            if (img == null) img = go.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = raycast;
            return img;
        }

        /// <summary>
        /// Immediately resets all visuals to hidden Idle state.
        /// </summary>
        public void ResetVisuals()
        {
            spiral?.Dispose();
            spiral = null;
            CacheOrBindRuntimeHierarchy();

            State = TransitionState.Idle;
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                canvasGroup.blocksRaycasts = false;
                canvasGroup.interactable = false;
            }
            if (fullScreenBlocker != null)
            {
                fullScreenBlocker.raycastTarget = false;
                fullScreenBlocker.gameObject.SetActive(false);
            }
            if (fullScreenCover != null)
            {
                Color c = coverColor;
                c.a = 0f;
                fullScreenCover.color = c;
                fullScreenCover.gameObject.SetActive(false);
            }
            if (centerFill != null)
            {
                centerFill.color = coverColor;
                centerFill.AlphaMultiplier = 0f;
            }
            if (puzzleContainer != null)
            {
                puzzleContainer.localScale = Vector3.one * initialContainerScale;
                puzzleContainer.localRotation = Quaternion.identity;
            }

            ApplyAssemblePose(0f, 0f);

            if (transitionCanvas != null)
            {
                transitionCanvas.gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// Sets the visual state to a normalized preview progress (0 = start of assemble, 0.5 = assembled & rotated, 1 = covered)
        /// for Edit Mode / Play Mode visual testing without loading scenes.
        /// </summary>
        public void ApplyPreviewPose(float normalizedStage)
        {
            CacheOrBindRuntimeHierarchy();
            if (transitionCanvas != null) transitionCanvas.gameObject.SetActive(true);
            if (canvasGroup != null) canvasGroup.alpha = 1f;

            if (normalizedStage <= 0.35f)
            {
                float t = Mathf.Clamp01(normalizedStage / 0.35f);
                if (fullScreenCover != null) fullScreenCover.gameObject.SetActive(false);
                if (centerFill != null) centerFill.AlphaMultiplier = 0f;
                if (puzzleContainer != null)
                {
                    puzzleContainer.localScale = Vector3.one * initialContainerScale;
                    puzzleContainer.localRotation = Quaternion.identity;
                }
                ApplyAssemblePose(EaseOutCubic(t), t * 0.25f);
            }
            else if (normalizedStage <= 0.75f)
            {
                float t = Mathf.InverseLerp(0.35f, 0.75f, normalizedStage);
                if (fullScreenCover != null) fullScreenCover.gameObject.SetActive(false);
                if (centerFill != null) centerFill.AlphaMultiplier = 0f;
                if (puzzleContainer != null)
                {
                    puzzleContainer.localScale = Vector3.one * initialContainerScale;
                    puzzleContainer.localRotation = Quaternion.identity;
                }
                ApplyAssemblePose(1f, Mathf.Lerp(0.25f, 1f, EaseInOutSine(t)));
            }
            else
            {
                float t = Mathf.InverseLerp(0.75f, 1f, normalizedStage);
                ApplyAssemblePose(1f, 1f);
                float targetScale = CalculateTargetCoverageScale();
                float e = EaseInCubic(t);
                if (puzzleContainer != null)
                {
                    puzzleContainer.localScale = Vector3.one * Mathf.Lerp(initialContainerScale, targetScale, e);
                    puzzleContainer.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(0f, zoomRotationDegrees, e));
                }
                if (centerFill != null)
                {
                    centerFill.AlphaMultiplier = Mathf.Clamp01(t * 1.4f);
                }
                if (fullScreenCover != null)
                {
                    fullScreenCover.gameObject.SetActive(t >= 0.98f);
                    Color c = coverColor;
                    c.a = t >= 0.98f ? 1f : 0f;
                    fullScreenCover.color = c;
                }
            }
        }

        /// <summary>
        /// Plays the Close animation (Assemble -> Counter-Rotate -> Lock -> Rotate+Zoom -> Covered).
        /// Caller should yield this coroutine and then check IsCovered before switching cameras/scenes.
        /// </summary>
        public IEnumerator Close()
        {
            if (!enableTransition)
            {
                PrepareForCloseStart();
                SetFullCoveredStateImmediate();
                yield return null;
                OnCovered?.Invoke();
                yield break;
            }

            if (IsBusy)
            {
                if (debugLogging) Debug.LogWarning("[CircularPuzzleTransition] Close() ignored because transition is already busy.");
                while (IsBusy) yield return null;
                if (IsCovered) yield break;
            }

            if (IsCovered)
            {
                yield break;
            }

            _activeRoutine = StartCoroutine(CloseSpiral());
            yield return _activeRoutine;
        }

        /// <summary>
        /// Plays the Reveal animation from Covered back to Idle.
        /// </summary>
        public IEnumerator Reveal()
        {
            if (!enableTransition)
            {
                ResetVisuals();
                OnRevealed?.Invoke();
                yield break;
            }

            if (State == TransitionState.Closing && _activeRoutine != null)
            {
                yield return _activeRoutine;
            }
            else if (State == TransitionState.Revealing && _activeRoutine != null)
            {
                yield return _activeRoutine;
                yield break;
            }

            if (State != TransitionState.Covered) yield break;
            _activeRoutine = StartCoroutine(RevealSpiral());
            yield return _activeRoutine;
        }

        private IEnumerator CloseSpiral()
        {
            State = TransitionState.Closing;
            spiral = new SpiralPuzzleWipe(transform, sortingOrder);
            if (playSfx && sfxSource != null && zoomWhooshSfx != null)
                sfxSource.PlayOneShot(zoomWhooshSfx);
            yield return spiral.Close();
            State = TransitionState.Covered;
            if (playSfx && sfxSource != null && lockSnapSfx != null)
                sfxSource.PlayOneShot(lockSnapSfx);
            _activeRoutine = null;
            OnCovered?.Invoke();
        }

        private IEnumerator RevealSpiral()
        {
            State = TransitionState.Revealing;
            yield return spiral.Reveal();
            ResetVisuals();
            _activeRoutine = null;
            OnRevealed?.Invoke();
        }

        private void PrepareForCloseStart()
        {
            CacheOrBindRuntimeHierarchy();
            if (transitionCanvas != null)
            {
                transitionCanvas.sortingOrder = sortingOrder;
                transitionCanvas.gameObject.SetActive(true);
            }
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 1f;
                canvasGroup.blocksRaycasts = true;
                canvasGroup.interactable = true;
            }
            if (fullScreenBlocker != null)
            {
                fullScreenBlocker.gameObject.SetActive(true);
                fullScreenBlocker.raycastTarget = true;
            }
            if (fullScreenCover != null)
            {
                Color c = coverColor;
                c.a = 0f;
                fullScreenCover.color = c;
                fullScreenCover.gameObject.SetActive(false);
            }
            if (centerFill != null)
            {
                centerFill.color = coverColor;
                centerFill.AlphaMultiplier = 0f;
            }
            if (puzzleContainer != null)
            {
                puzzleContainer.localScale = Vector3.one * initialContainerScale;
                puzzleContainer.localRotation = Quaternion.identity;
            }
        }

        private void SetFullCoveredStateImmediate()
        {
            ApplyAssemblePose(1f, 1f);
            float targetScale = CalculateTargetCoverageScale();
            if (puzzleContainer != null)
            {
                puzzleContainer.localScale = Vector3.one * targetScale;
                puzzleContainer.localRotation = Quaternion.Euler(0f, 0f, zoomRotationDegrees);
            }
            if (centerFill != null)
            {
                centerFill.AlphaMultiplier = 1f;
            }
            if (fullScreenCover != null)
            {
                fullScreenCover.gameObject.SetActive(true);
                Color c = coverColor;
                c.a = 1f;
                fullScreenCover.color = c;
            }
            State = TransitionState.Covered;
        }

        private IEnumerator CloseRoutine()
        {
            State = TransitionState.Closing;
            if (debugLogging) Debug.Log("[CircularPuzzleTransition] Closing started.");

            PrepareForCloseStart();
            ApplyAssemblePose(0f, 0f);

            // Phase 1: Assemble (0.00 - 0.35s) — segments converge from separated radial offsets + partial counter-rotation
            float elapsed = 0f;
            float dAssemble = Mathf.Max(0.05f, assembleDuration);
            while (elapsed < dAssemble)
            {
                elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                float t = Mathf.Clamp01(elapsed / dAssemble);
                float assembleEase = EaseOutCubic(t);
                float partialRot = EaseInOutSine(t) * 0.25f;
                ApplyAssemblePose(assembleEase, partialRot);
                yield return null;
            }
            ApplyAssemblePose(1f, 0.25f);

            // Phase 2: Counter Rotate (0.35 - 0.75s) — outer/inner rings counter-rotate to final alignment
            elapsed = 0f;
            float dRotate = Mathf.Max(0.05f, rotateDuration);
            while (elapsed < dRotate)
            {
                elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                float t = Mathf.Clamp01(elapsed / dRotate);
                float rotProgress = Mathf.Lerp(0.25f, 1f, EaseInOutSine(t));
                ApplyAssemblePose(1f, rotProgress);
                yield return null;
            }
            ApplyAssemblePose(1f, 1f);

            // Phase 3: Lock (0.75 - 0.90s) — subtle scale pulse 1 -> 1.035 -> 1
            if (playSfx && sfxSource != null && lockSnapSfx != null)
            {
                sfxSource.PlayOneShot(lockSnapSfx);
            }
            elapsed = 0f;
            float dLock = Mathf.Max(0.05f, lockDuration);
            while (elapsed < dLock)
            {
                elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                float t = Mathf.Clamp01(elapsed / dLock);
                float pulse = 1f + Mathf.Sin(t * Mathf.PI) * (lockPulseScale - 1f);
                if (puzzleContainer != null)
                {
                    puzzleContainer.localScale = Vector3.one * (initialContainerScale * pulse);
                }
                yield return null;
            }
            if (puzzleContainer != null)
            {
                puzzleContainer.localScale = Vector3.one * initialContainerScale;
            }

            // Phase 4: Rotate + Zoom (0.90 - 1.35s) — PuzzleContainer rotates 180 deg & expands to full screen; CenterFill becomes opaque
            if (playSfx && sfxSource != null && zoomWhooshSfx != null)
            {
                sfxSource.PlayOneShot(zoomWhooshSfx);
            }
            elapsed = 0f;
            float dZoom = Mathf.Max(0.05f, zoomDuration);
            while (elapsed < dZoom)
            {
                elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                float t = Mathf.Clamp01(elapsed / dZoom);
                float zoomEase = EaseInCubic(t);
                float targetScale = CalculateTargetCoverageScale();

                if (puzzleContainer != null)
                {
                    puzzleContainer.localScale = Vector3.one * Mathf.Lerp(initialContainerScale, targetScale, zoomEase);
                    puzzleContainer.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(0f, zoomRotationDegrees, zoomEase));
                }
                if (centerFill != null)
                {
                    centerFill.AlphaMultiplier = Mathf.Clamp01(EaseOutCubic(t * 1.25f));
                }
                yield return null;
            }

            // Phase 5: Covered — guarantee FullScreenCover alpha = 1 and wait one render frame before handoff
            SetFullCoveredStateImmediate();
            yield return null;

            _activeRoutine = null;
            if (debugLogging) Debug.Log("[CircularPuzzleTransition] Screen covered.");
            OnCovered?.Invoke();
        }

        private IEnumerator RevealRoutine()
        {
            State = TransitionState.Revealing;
            if (debugLogging) Debug.Log("[CircularPuzzleTransition] Revealing started.");

            CacheOrBindRuntimeHierarchy();
            if (transitionCanvas != null && !transitionCanvas.gameObject.activeSelf)
                transitionCanvas.gameObject.SetActive(true);

            // Ensure disk is at full covered zoom pose before releasing FullScreenCover
            float startScale = CalculateTargetCoverageScale();
            ApplyAssemblePose(1f, 1f);
            if (puzzleContainer != null)
            {
                puzzleContainer.localScale = Vector3.one * startScale;
                puzzleContainer.localRotation = Quaternion.Euler(0f, 0f, zoomRotationDegrees);
            }
            if (centerFill != null)
            {
                centerFill.AlphaMultiplier = 1f;
            }
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 1f;
                canvasGroup.blocksRaycasts = true;
            }

            // Release FullScreenCover now that the zoomed opaque disk covers 100% of the screen
            if (fullScreenCover != null)
            {
                Color c = coverColor;
                c.a = 0f;
                fullScreenCover.color = c;
                fullScreenCover.gameObject.SetActive(false);
            }

            float elapsed = 0f;
            float dReveal = Mathf.Max(0.05f, revealDuration);
            while (elapsed < dReveal)
            {
                elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                float t = Mathf.Clamp01(elapsed / dReveal);
                float shrinkEase = EaseOutCubic(t);

                if (puzzleContainer != null)
                {
                    float currScale = Mathf.Lerp(startScale, initialContainerScale * 0.85f, shrinkEase);
                    puzzleContainer.localScale = Vector3.one * currScale;
                    puzzleContainer.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(zoomRotationDegrees, 0f, shrinkEase));
                }

                if (centerFill != null)
                {
                    centerFill.AlphaMultiplier = 1f - Mathf.Clamp01(t * 1.8f);
                }

                // Separate segments outward in second half of reveal & fade out
                float sepT = Mathf.Clamp01((t - 0.35f) / 0.65f);
                ApplyRevealSeparationPose(sepT);

                if (canvasGroup != null)
                {
                    canvasGroup.alpha = 1f - Mathf.Clamp01((t - 0.55f) / 0.45f);
                }

                yield return null;
            }

            ResetVisuals();
            _activeRoutine = null;
            if (debugLogging) Debug.Log("[CircularPuzzleTransition] Reveal completed.");
            OnRevealed?.Invoke();
        }

        private void ApplyAssemblePose(float assembleT, float rotateT)
        {
            for (int r = 0; r < _runtimeRings.Count; r++)
            {
                RuntimeRingBind ring = _runtimeRings[r];
                if (ring.ringRect != null)
                {
                    float ringAngle = Mathf.Lerp(ring.spec.initialRotation, ring.spec.finalRotation, rotateT);
                    ring.ringRect.localRotation = Quaternion.Euler(0f, 0f, ringAngle);
                }

                for (int s = 0; s < ring.segments.Count; s++)
                {
                    RuntimeSegmentBind seg = ring.segments[s];
                    if (seg.rect != null)
                    {
                        float offsetDist = Mathf.Lerp(seg.spec.initialRadialOffset, 0f, assembleT);
                        seg.rect.anchoredPosition = seg.radialDir * offsetDist;
                        float localAng = Mathf.Lerp(seg.spec.initialAngleOffset, 0f, assembleT);
                        seg.rect.localRotation = Quaternion.Euler(0f, 0f, localAng);
                    }
                    if (seg.graphic != null)
                    {
                        seg.graphic.AlphaMultiplier = Mathf.Lerp(seg.spec.initialAlpha, 1f, assembleT);
                    }
                }
            }
        }

        private void ApplyRevealSeparationPose(float separationT)
        {
            float ease = EaseOutCubic(separationT);
            for (int r = 0; r < _runtimeRings.Count; r++)
            {
                RuntimeRingBind ring = _runtimeRings[r];
                if (ring.ringRect != null)
                {
                    float rot = Mathf.Lerp(ring.spec.finalRotation, ring.spec.initialRotation * 0.35f, ease);
                    ring.ringRect.localRotation = Quaternion.Euler(0f, 0f, rot);
                }
                for (int s = 0; s < ring.segments.Count; s++)
                {
                    RuntimeSegmentBind seg = ring.segments[s];
                    if (seg.rect != null)
                    {
                        seg.rect.anchoredPosition = seg.radialDir * (revealSeparationDistance * ease);
                        seg.rect.localRotation = Quaternion.Euler(0f, 0f, seg.spec.initialAngleOffset * 0.5f * ease);
                    }
                    if (seg.graphic != null)
                    {
                        seg.graphic.AlphaMultiplier = 1f - ease * 0.85f;
                    }
                }
            }
        }

        public float CalculateTargetCoverageScale()
        {
            float w = 1920f;
            float h = 1080f;
            if (transitionCanvas != null)
            {
                RectTransform canvasRt = transitionCanvas.GetComponent<RectTransform>();
                if (canvasRt != null && canvasRt.rect.width > 10f && canvasRt.rect.height > 10f)
                {
                    w = canvasRt.rect.width;
                    h = canvasRt.rect.height;
                }
            }
            float diagonal = Mathf.Sqrt(w * w + h * h);
            float diskRad = Mathf.Max(50f, opaqueDiskRadius);
            float minScale = (diagonal / (2f * diskRad)) * Mathf.Max(1.01f, coverageMargin);
            return Mathf.Max(minScale, 2.5f);
        }

        private static float EaseOutCubic(float t)
        {
            float inv = 1f - Mathf.Clamp01(t);
            return 1f - inv * inv * inv;
        }

        private static float EaseInCubic(float t)
        {
            float c = Mathf.Clamp01(t);
            return c * c * c;
        }

        private static float EaseInOutSine(float t)
        {
            return -(Mathf.Cos(Mathf.PI * Mathf.Clamp01(t)) - 1f) * 0.5f;
        }
    }
}
