using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BullyingGame.UI
{
    [RequireComponent(typeof(Canvas), typeof(CanvasGroup))]
    public sealed class PauseCanvasView : MonoBehaviour
    {
        [Header("Authored Buttons")]
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button menuButton;
        [SerializeField] private Button tutorialButton;
        [Header("Manual Tutorial Popup")]
        [SerializeField] private ControlTutorialController referenceTutorial;

        private CanvasGroup visibility;
        private Action resume, restart, menu;
        public bool IsOpen { get; private set; }

        private void Awake()
        {
            visibility = GetComponent<CanvasGroup>();
            resumeButton.onClick.AddListener(() => resume?.Invoke());
            settingsButton.onClick.AddListener(ShowSettings);
            restartButton.onClick.AddListener(() => restart?.Invoke());
            menuButton.onClick.AddListener(() => menu?.Invoke());
            tutorialButton.onClick.AddListener(ShowControls);
            if (referenceTutorial != null) referenceTutorial.ReferenceClosed += Restore;
            SetVisible(false);
        }

        public void Show(Action onResume, Action onRestart, Action onMenu, string controls = null)
        {
            resume = onResume;
            restart = onRestart;
            menu = onMenu;
            IsOpen = true;
            Restore();
        }

        public void Hide()
        {
            IsOpen = false;
            if (referenceTutorial != null && referenceTutorial.IsReferenceOpen)
                referenceTutorial.CloseReferenceTutorialImmediate();
            SetVisible(false);
        }

        private void SetVisible(bool visible)
        {
            if (visibility == null) visibility = GetComponent<CanvasGroup>();
            visibility.alpha = visible ? 1f : 0f;
            visibility.interactable = visible;
            visibility.blocksRaycasts = visible;
            if (!visible && EventSystem.current != null &&
                EventSystem.current.currentSelectedGameObject != null &&
                EventSystem.current.currentSelectedGameObject.transform.IsChildOf(transform))
                EventSystem.current.SetSelectedGameObject(null);
        }

        private void Restore()
        {
            if (!IsOpen) return;
            SetVisible(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            EventSystem.current?.SetSelectedGameObject(resumeButton.gameObject);
        }

        public void ShowSettings()
        {
            if (!IsOpen) return;
            SetVisible(false);
            StorySettings.Show(Restore);
        }

        public void ShowControls()
        {
            if (!IsOpen || referenceTutorial == null) return;
            SetVisible(false);
            referenceTutorial.OpenReferenceTutorial();
        }

        public bool TryCloseTutorial()
        {
            if (referenceTutorial == null || !referenceTutorial.IsReferenceOpen) return false;
            referenceTutorial.CloseReferenceTutorial();
            return true;
        }

        private void OnDestroy()
        {
            if (referenceTutorial != null) referenceTutorial.ReferenceClosed -= Restore;
        }
    }
}
