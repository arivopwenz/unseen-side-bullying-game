using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.Playables;
using BullyingGame.Core;
using BullyingGame.Save;

namespace BullyingGame.UI
{
    public class PauseMenuUI : MonoBehaviour
    {
        [Header("UI")]
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button tutorialButton;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button quitButton;
        [Header("Tutorial Reference")]
        [SerializeField] private ControlTutorialController controlTutorial;
        [Header("Input")]
        [SerializeField] private InputActionReference pauseAction;
        private bool isPaused,actionWasEnabled,timelineWasPlaying;
        private GameState previousState;
        private PlayableDirector pausedDirector;
        private BullyingGame.Cinematics.VideoCutscenePlayer pausedVideo;
        private float previousTimeScale;
        private CursorLockMode previousCursorLock;
        private bool previousCursorVisible;
        public bool IsPaused => isPaused;
        private void Awake()
        {
            if(pausePanel!=null) pausePanel.SetActive(false);
            if(resumeButton!=null) resumeButton.onClick.AddListener(ResumeGame);
            if(tutorialButton!=null) tutorialButton.onClick.AddListener(OpenTutorialReference);
            if(restartButton!=null) restartButton.onClick.AddListener(ReturnToMenu);
            if(quitButton!=null) quitButton.onClick.AddListener(QuitGame);
        }
        private void OnEnable()
        {
            if(pauseAction==null || pauseAction.action==null) return;
            actionWasEnabled=pauseAction.action.enabled;
            pauseAction.action.performed+=PausePressed;pauseAction.action.Enable();
        }
        private void PausePressed(InputAction.CallbackContext context)
        {
            if(StoryOverlay.DismissedFrame==Time.frameCount)return;
            if(StoryOverlay.Current!=null){StoryOverlay.Current.Dismiss();return;}
            if(controlTutorial!=null && controlTutorial.IsGuidedPopupOpen) return;
            if(controlTutorial!=null && controlTutorial.IsReferenceOpen)
            {
                controlTutorial.CloseReferenceTutorial();
                return;
            }
            TogglePause();
        }
        public void TogglePause() { if(isPaused) ResumeGame();else PauseGame(); }
        public void PauseGame()
        {
            var states=GameStateManager.Instance;
            if(isPaused || states==null || states.CurrentState==GameState.Loading || states.CurrentState==GameState.Boot ||
                states.CurrentState==GameState.MainMenu) return;
            isPaused=true;previousState=states.CurrentState;previousTimeScale=Time.timeScale;
            previousCursorLock=Cursor.lockState;previousCursorVisible=Cursor.visible;
            pausedDirector=CutsceneManager.Instance!=null ? CutsceneManager.Instance.CurrentDirector : null;
            timelineWasPlaying=pausedDirector!=null && pausedDirector.state==PlayState.Playing;
            if(timelineWasPlaying) pausedDirector.Pause();
            pausedVideo=BullyingGame.Cinematics.VideoCutscenePlayer.Instance;
            if(pausedVideo!=null && pausedVideo.IsRunning) pausedVideo.PauseVideo();
            Time.timeScale=0;states.SetState(GameState.Paused);
            Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
            RefreshTutorialButtonState();
            if(pausePanel!=null) pausePanel.SetActive(true);
            if(resumeButton!=null) UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(resumeButton.gameObject);
        }
        public void ResumeGame()
        {
            if(!isPaused) return;
            if(controlTutorial!=null && controlTutorial.IsReferenceOpen) controlTutorial.CloseReferenceTutorialImmediate();
            isPaused=false;Time.timeScale=previousTimeScale;
            if(pausePanel!=null) pausePanel.SetActive(false);
            Cursor.lockState=previousCursorLock;Cursor.visible=previousCursorVisible;
            if(GameStateManager.Instance!=null && GameStateManager.Instance.CurrentState==GameState.Paused)
                GameStateManager.Instance.SetState(previousState);
            if(timelineWasPlaying && pausedDirector!=null && CutsceneManager.Instance!=null &&
                CutsceneManager.Instance.CurrentDirector==pausedDirector) pausedDirector.Resume();
            pausedDirector=null;
            if(pausedVideo!=null && pausedVideo.IsRunning) pausedVideo.ResumeVideo();
            pausedVideo=null;
        }
        public void OpenTutorialReference()
        {
            if(!isPaused || controlTutorial==null || !controlTutorial.IsTutorialCompleted) return;
            if(pausePanel!=null) pausePanel.SetActive(false);
            controlTutorial.OpenReferenceTutorial();
        }
        public void ReturnFromTutorialReference()
        {
            if(!isPaused) return;
            RefreshTutorialButtonState();
            if(pausePanel!=null) pausePanel.SetActive(true);
            Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
            if(tutorialButton!=null && tutorialButton.gameObject.activeInHierarchy && tutorialButton.interactable)
                UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(tutorialButton.gameObject);
            else if(resumeButton!=null)
                UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(resumeButton.gameObject);
        }
        public void RefreshTutorialButtonState()
        {
            if(tutorialButton==null) return;
            bool available=controlTutorial!=null && controlTutorial.IsTutorialCompleted;
            tutorialButton.gameObject.SetActive(available);
            tutorialButton.interactable=available;
        }
        public void RestartLevel()
        {
            ResumeGame();Time.timeScale=1;
            ChapterSceneFlow.Load(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
        }
        public void ShowSettings() => StorySettings.Show();
        public void ReturnToMenu()
        {
            ResumeGame(); Time.timeScale=1;
            ChapterSceneFlow.Load("01_MainMenu");
        }
        public void QuitGame() { ResumeGame();Application.Quit(); }
        private void OnDisable()
        {
            ResumeGame();
            if(pauseAction!=null && pauseAction.action!=null)
            {
                pauseAction.action.performed-=PausePressed;
                if(!actionWasEnabled) pauseAction.action.Disable();
            }
        }
    }
}
