using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BullyingGame.UI
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Selectable))]
    public sealed class MenuButtonAudio : MonoBehaviour, IPointerEnterHandler, ISelectHandler,
        IPointerClickHandler, ISubmitHandler
    {
        private Selectable control;
        private ChapterCarouselController chapterCarousel;
        private Button.ButtonClickedEvent clicks;

        private void Awake()
        {
            control = GetComponent<Selectable>();
            if (control is Button button)
            {
                var carousel = GetComponentInParent<ChapterCarouselController>();
                if (carousel != null && carousel.HandlesButton(button)) chapterCarousel = carousel;
            }
        }

        private void OnEnable()
        {
            // The quiz replaces the cloned retry button's event before showing it.
            if (chapterCarousel != null || control is not Button button || clicks == button.onClick) return;
            clicks?.RemoveListener(UIAudio.Confirm);
            clicks = button.onClick;
            clicks.AddListener(UIAudio.Confirm);
        }

        private void OnDestroy() => clicks?.RemoveListener(UIAudio.Confirm);

        private bool CanInteract => control.isActiveAndEnabled && control.IsInteractable();

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!CanInteract) return;
            if (chapterCarousel != null) chapterCarousel.PlayPointerHover(eventData);
            else UIAudio.PointerEnter(eventData);
        }

        public void OnSelect(BaseEventData eventData)
        {
            if (chapterCarousel == null && eventData is AxisEventData && CanInteract) UIAudio.Hover();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (control is Button || eventData.button != PointerEventData.InputButton.Left) return;
            if (CanInteract) UIAudio.Confirm();
        }

        public void OnSubmit(BaseEventData eventData)
        {
            if (control is Toggle && CanInteract) UIAudio.Confirm();
        }
    }
}
