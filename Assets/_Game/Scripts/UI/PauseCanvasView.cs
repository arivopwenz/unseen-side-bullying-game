using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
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
        private GameObject pauseEventSystem;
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
            if (pauseEventSystem != null) pauseEventSystem.SetActive(false);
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
            // Some levels keep their EventSystem under an inactive quest root.
            if (EventSystem.current == null)
            {
                if (pauseEventSystem == null)
                {
                    pauseEventSystem = new GameObject("Pause EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                    pauseEventSystem.transform.SetParent(transform, false);
                }
                else pauseEventSystem.SetActive(true);
            }
            SetVisible(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            EventSystem.current?.SetSelectedGameObject(resumeButton.gameObject);
        }

        private void LateUpdate()
        {
            if (!IsOpen || !visibility.interactable) return;
            var events = EventSystem.current;
            if (events != null && events.currentSelectedGameObject == null && resumeButton.IsInteractable())
                events.SetSelectedGameObject(resumeButton.gameObject);
        }

        public void ShowSettings()
        {
            if (!IsOpen) return;
            SetVisible(false);
            StorySettings.Show(Restore);
        }

        public void ShowControls()
        {
            if (!IsOpen) return;
            SetVisible(false);
            if (referenceTutorial != null) referenceTutorial.OpenReferenceTutorial();
            else StorySettings.Help(Restore);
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
