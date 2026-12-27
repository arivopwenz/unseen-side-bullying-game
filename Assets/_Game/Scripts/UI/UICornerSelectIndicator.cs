using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BullyingGame.UI
{
    public enum CornerSelectVisualState
    {
        Hidden = 0,
        Focused = 1,
        Selected = 2,
        Target = 3
    }

    /// <summary>
    /// Reusable UI component that renders crisp 4-corner selection brackets (┌ ┐ └ ┘)
    /// around a UI RectTransform when focused (Gamepad/Keyboard/Hover), selected ("picked up"),
    /// or highlighted as a drop/placement target.
    /// </summary>
    [DisallowMultipleComponent]
    public class UICornerSelectIndicator : MonoBehaviour,
        ISelectHandler, IDeselectHandler, IPointerEnterHandler, IPointerExitHandler
    {
        private const string ChildGraphicName = "CornerSelectBrackets";

        [Header("Behavior")]
        [SerializeField] private bool autoTrackSelection = true;
        [SerializeField] private bool showOnPointerHover = true;
        [SerializeField] private bool enablePulse = true;
        [SerializeField, Range(0f, 10f)] private float pulseDistance = 3.2f;
        [SerializeField, Range(0.5f, 15f)] private float pulseSpeed = 6.5f;
        [SerializeField, Range(1f, 1.12f)] private float focusScale = 1.03f;

        [Header("Corner Geometry")]
        [SerializeField, Min(4f)] private float cornerLength = 20f;
        [SerializeField, Min(1.5f)] private float cornerThickness = 4.5f;
        [SerializeField, Min(0f)] private float outlineThickness = 1.8f;
        [SerializeField] private Vector2 cornerOffset = new Vector2(6f, 5f);

        [Header("State Colors")]
        [SerializeField] private Color focusedColor = new Color32(255, 224, 130, 255);   // #FFE082FF warm gold
        [SerializeField] private Color selectedColor = new Color32(255, 152, 0, 255);    // #FF9800FF vivid amber
        [SerializeField] private Color targetColor = new Color32(128, 222, 234, 255);    // #80DEEAFF soft cyan
        [SerializeField] private Color outlineColor = new Color32(24, 37, 67, 225);      // #182543E1 dark navy border

        [NonSerialized] private UICornerBracketsGraphic _bracketsGraphic;
        private Selectable _selectable;
        private bool _isPointerHovered;
        private bool _hasOverride;
        private CornerSelectVisualState _overrideState = CornerSelectVisualState.Hidden;
        private CornerSelectVisualState _effectiveState = CornerSelectVisualState.Hidden;
        private Vector3 _baseScale = Vector3.one;
        private bool _scaleCached;

        public CornerSelectVisualState CurrentState => _effectiveState;

        private void Awake()
        {
            _selectable = GetComponent<Selectable>();
            CacheBaseScale();
            EnsureGraphicChild();
            RefreshVisualImmediate();
        }

        private void OnEnable()
        {
            _selectable = GetComponent<Selectable>();
            CacheBaseScale();
            EnsureGraphicChild();
            RefreshVisualImmediate();
        }

        private void OnDisable()
        {
            _isPointerHovered = false;
            if (_scaleCached)
                transform.localScale = _baseScale;
            if (_bracketsGraphic != null)
                _bracketsGraphic.enabled = false;
        }

        private void CacheBaseScale()
        {
            if (_scaleCached) return;
            _baseScale = transform.localScale;
            if (_baseScale.sqrMagnitude < 0.0001f) _baseScale = Vector3.one;
            _scaleCached = true;
        }

        private void EnsureGraphicChild()
        {
            if (_bracketsGraphic == null)
            {
                var existing = transform.Find(ChildGraphicName);
                if (existing != null)
                    _bracketsGraphic = existing.GetComponent<UICornerBracketsGraphic>();
            }

            if (_bracketsGraphic == null)
            {
                var go = new GameObject(ChildGraphicName, typeof(RectTransform), typeof(CanvasRenderer), typeof(UICornerBracketsGraphic));
                go.transform.SetParent(transform, false);
                _bracketsGraphic = go.GetComponent<UICornerBracketsGraphic>();
            }

            if (_bracketsGraphic != null)
            {
                var rt = _bracketsGraphic.rectTransform;
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                rt.localScale = Vector3.one;
                _bracketsGraphic.raycastTarget = false;
            }
        }

        public void SetOverrideState(CornerSelectVisualState state)
        {
            _hasOverride = state != CornerSelectVisualState.Hidden;
            _overrideState = state;
            RefreshVisualImmediate();
        }

        internal void SetFocusColor(Color color)
        {
            focusedColor = color;
            outlineColor = Color.clear;
            RefreshVisualImmediate();
        }

        public void ClearOverrideState()
        {
            _hasOverride = false;
            _overrideState = CornerSelectVisualState.Hidden;
            RefreshVisualImmediate();
        }

        public void OnSelect(BaseEventData eventData) => RefreshVisualImmediate();

        public void OnDeselect(BaseEventData eventData)
        {
            // EventSystem sends OnDeselect before replacing its current selection.
            RefreshVisualImmediate(includeEventSelection: false);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!showOnPointerHover) return;

            var eventSystem = EventSystem.current;
            if (autoTrackSelection && eventSystem != null && _selectable != null)
            {
                if (!_selectable.isActiveAndEnabled || !_selectable.IsInteractable()) return;

                var hit = eventData.pointerCurrentRaycast.gameObject;
                if (hit != null && hit.GetComponentInParent<Selectable>() != _selectable) return;

                eventSystem.SetSelectedGameObject(gameObject, eventData);
                return;
            }

            _isPointerHovered = true;
            RefreshVisualImmediate();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _isPointerHovered = false;
            RefreshVisualImmediate();
        }

        private void Update()
        {
            CornerSelectVisualState next = ResolveDesiredState();
            if (next != _effectiveState)
            {
                _effectiveState = next;
                ApplyStateScale(_effectiveState);
            }

            if (_bracketsGraphic == null) EnsureGraphicChild();
            if (_bracketsGraphic == null) return;

            bool visible = _effectiveState != CornerSelectVisualState.Hidden;
            if (_bracketsGraphic.enabled != visible)
                _bracketsGraphic.enabled = visible;

            if (visible)
            {
                float pulse = enablePulse
                    ? (Mathf.Sin(Time.unscaledTime * pulseSpeed) * 0.5f + 0.5f) * pulseDistance
                    : 0f;
                ApplyGeometryToGraphic(pulse);
            }
        }

        public void RefreshVisualImmediate() => RefreshVisualImmediate(includeEventSelection: true);

        private void RefreshVisualImmediate(bool includeEventSelection)
        {
            _effectiveState = ResolveDesiredState(includeEventSelection);
            ApplyStateScale(_effectiveState);
            if (_bracketsGraphic != null)
            {
                bool visible = _effectiveState != CornerSelectVisualState.Hidden;
                _bracketsGraphic.enabled = visible;
                if (visible) ApplyGeometryToGraphic(0f);
            }
        }

        private CornerSelectVisualState ResolveDesiredState(bool includeEventSelection = true)
        {
            if (_selectable == null) _selectable = GetComponent<Selectable>();
            bool interactable = _selectable == null || (_selectable.isActiveAndEnabled && _selectable.IsInteractable());

            bool isEventSelected = false;
            if (includeEventSelection && autoTrackSelection && interactable && EventSystem.current != null)
            {
                isEventSelected = EventSystem.current.currentSelectedGameObject == gameObject;
            }

            if (_hasOverride && _overrideState == CornerSelectVisualState.Selected)
                return CornerSelectVisualState.Selected;

            if (isEventSelected)
                return CornerSelectVisualState.Focused;

            if (_hasOverride && _overrideState != CornerSelectVisualState.Hidden)
                return _overrideState;

            if (showOnPointerHover && _isPointerHovered && interactable)
                return CornerSelectVisualState.Focused;

            return CornerSelectVisualState.Hidden;
        }

        private void ApplyStateScale(CornerSelectVisualState state)
        {
            if (!_scaleCached) CacheBaseScale();
            bool bump = state == CornerSelectVisualState.Focused || state == CornerSelectVisualState.Selected;
            transform.localScale = bump ? _baseScale * focusScale : _baseScale;
        }

        private void ApplyGeometryToGraphic(float pulseExtra)
        {
            if (_bracketsGraphic == null) return;

            Color mainColor = focusedColor;
            float thicknessMul = 1f;
            switch (_effectiveState)
            {
                case CornerSelectVisualState.Selected:
                    mainColor = selectedColor;
                    thicknessMul = 1.15f;
                    break;
                case CornerSelectVisualState.Target:
                    mainColor = targetColor;
                    break;
                default:
                    mainColor = focusedColor;
                    break;
            }

            _bracketsGraphic.Configure(
                cornerLength,
                cornerThickness * thicknessMul,
                outlineThickness,
                cornerOffset + new Vector2(pulseExtra, pulseExtra),
                mainColor,
                outlineColor);
        }
    }
}
