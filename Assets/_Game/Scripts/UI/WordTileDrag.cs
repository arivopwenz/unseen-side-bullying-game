using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace BullyingGame.LevelOne
{
    /// <summary>
    /// Pointer drag helper for word puzzle option tiles on the same Canvas.
    /// Lifts the dragged tile during drag with CanvasGroup.blocksRaycasts = false so slot targets
    /// remain hit-testable, then restores parent on release so QuestKataUIController can smoothly
    /// snap the puzzle piece into its Slot or glide it back to its home row.
    /// Does NOT validate answers or modify HP.
    /// </summary>
    public sealed class WordTileDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public Action<Vector2> Dropped;
        public Action<bool> DragStateChanged;
        public Func<bool> CanDragPredicate;
        public Transform DragOverlayRoot;
        public bool PreserveDropPositionForController;

        public bool IsDragging { get; private set; }

        private RectTransform _rect;
        private CanvasGroup _canvasGroup;
        private Transform _origParent;
        private int _origSiblingIndex;
        private Vector2 _origAnchoredPos;
        private Vector3 _dragOffset;
        private bool _hasOrigState;

        private void Awake()
        {
            _rect = GetComponent<RectTransform>();
            _canvasGroup = GetComponent<CanvasGroup>();
            if (_canvasGroup == null) _canvasGroup = gameObject.AddComponent<CanvasGroup>();
        }

        public void OnBeginDrag(PointerEventData e)
        {
            if (CanDragPredicate != null && !CanDragPredicate()) return;
            if (_rect == null) _rect = GetComponent<RectTransform>();
            if (_canvasGroup == null)
            {
                _canvasGroup = GetComponent<CanvasGroup>();
                if (_canvasGroup == null) _canvasGroup = gameObject.AddComponent<CanvasGroup>();
            }

            _origParent = transform.parent;
            _origSiblingIndex = transform.GetSiblingIndex();
            _origAnchoredPos = _rect.anchoredPosition;
            _hasOrigState = true;
            _dragOffset = transform.position - (Vector3)e.position;

            if (DragOverlayRoot != null)
            {
                transform.SetParent(DragOverlayRoot, true);
            }
            transform.SetAsLastSibling();

            _canvasGroup.blocksRaycasts = false;
            IsDragging = true;
            DragStateChanged?.Invoke(true);
        }

        public void OnDrag(PointerEventData e)
        {
            if (!IsDragging) return;
            transform.position = (Vector3)e.position + _dragOffset;
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (!IsDragging) return;
            Vector2 dropPos = e.position;
            IsDragging = false;
            if (_canvasGroup != null) _canvasGroup.blocksRaycasts = true;

            if (_hasOrigState && _origParent != null)
            {
                if (PreserveDropPositionForController)
                {
                    // Keep exact world position on the same canvas so controller glides smoothly to slot or home
                    transform.SetParent(_origParent, true);
                    transform.SetAsLastSibling();
                }
                else
                {
                    transform.SetParent(_origParent, false);
                    transform.SetSiblingIndex(_origSiblingIndex);
                    if (_rect != null) _rect.anchoredPosition = _origAnchoredPos;
                }
            }

            DragStateChanged?.Invoke(false);
            Dropped?.Invoke(dropPos);
        }

        public void CancelDrag()
        {
            if (!IsDragging) return;
            IsDragging = false;
            if (_canvasGroup != null) _canvasGroup.blocksRaycasts = true;
            if (_hasOrigState && _origParent != null)
            {
                transform.SetParent(_origParent, false);
                transform.SetSiblingIndex(_origSiblingIndex);
                if (_rect != null) _rect.anchoredPosition = _origAnchoredPos;
            }
            DragStateChanged?.Invoke(false);
        }

        private void OnDisable()
        {
            if (IsDragging) CancelDrag();
        }
    }
}
