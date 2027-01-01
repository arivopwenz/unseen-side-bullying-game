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
        [SerializeField] private PauseCanvasView authoredView;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button tutorialButton;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button quitButton;
        [Header("Tutorial Reference")]
        [SerializeField] private ControlTutorialController controlTutorial;
        [Header("Input")]
        [SerializeField] private InputActionReference pauseAction;
        private bool isPaused,actionWasEnabled,timelineWasPlaying,cutscenePaused;
        private GameObject previousSelection;
        private GameState previousState;
        private PlayableDirector pausedDirector;
        private BullyingGame.Cinematics.VideoCutscenePlayer pausedVideo;
        private QuestKataUIController pausedPuzzle;
        private float previousTimeScale;
        private CursorLockMode previousCursorLock;
        private bool previousCursorVisible;
        private GameInputActions ownedInput;
        private InputAction activePauseAction;
        public bool IsPaused => isPaused;
        private void Awake()
        {
            if (authoredView != null) BootstrapLauncher.EnsurePersistentSystems();
            if (controlTutorial == null) controlTutorial = FindFirstObjectByType<ControlTutorialController>();
            if (authoredView != null) return;
            if (pausePanel != null)
            {
                pausePanel.SetActive(false);
                foreach (var button in pausePanel.GetComponentsInChildren<Button>(true))
                    if (!button.TryGetComponent<UICornerSelectIndicator>(out _))
                        button.gameObject.AddComponent<UICornerSelectIndicator>();
            }
            if(resumeButton!=null) resumeButton.onClick.AddListener(ResumeGame);
            if(tutorialButton!=null) tutorialButton.onClick.AddListener(OpenTutorialReference);
            if(restartButton!=null) restartButton.onClick.AddListener(RestartLevel);
            if(quitButton!=null) quitButton.onClick.AddListener(ReturnToMenu);
        }
        private void OnEnable()
        {
            if (pauseAction != null) activePauseAction = pauseAction.action;
            else
            {
                ownedInput = new GameInputActions();
                activePauseAction = ownedInput.Movement.Pause;
            }
            if (activePauseAction == null) return;
            actionWasEnabled = activePauseAction.enabled;
            activePauseAction.performed += PausePressed;
            activePauseAction.Enable();
        }
        private void PausePressed(InputAction.CallbackContext context)
        {
            var level = FindFirstObjectByType<BullyingGame.LevelOne.LevelOneDirector>();
            bool cutscene = Cinematics.CutsceneControls.Active != null;
            if (!cutscene && level != null && level.isActiveAndEnabled) return;
            if (!cutscene && FindAnyObjectByType<BullyingGame.Campaign.CampaignChapterDirector>() != null) return;
            if (!isPaused && FindAnyObjectByType<GameOverUIController>() is { IsShowing: true }) return;
            // Escape closes the enlarged prologue map instead of pausing behind it.
            if (!isPaused && FindAnyObjectByType<BullyingGame.Prologue.PrologueFlow>() is { MapOpen: true }) return;
            if(StoryOverlay.DismissedFrame==Time.frameCount)return;
            if(StoryOverlay.Current!=null){StoryOverlay.Current.Dismiss();return;}
            if (authoredView != null && authoredView.TryCloseTutorial()) return;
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
                states.CurrentState==GameState.MainMenu || states.CurrentState==GameState.Result ||
                Campaign.ChapterClosingTransition.IsOpening) return;
            bool libraryMovie = states.CurrentState == GameState.Cinematic &&
                FindFirstObjectByType<LevelOne.LibraryStoryScenes>()?.ActiveTimeline != null;
            bool classroomQte = states.CurrentState == GameState.QTE &&
                FindFirstObjectByType<BullyingGame.Events.ClassroomDuel>() != null;
            cutscenePaused = states.CurrentState == GameState.Cinematic && Cinematics.CutsceneControls.Active != null;
            bool phoneChat = states.CurrentState == GameState.Cinematic &&
                FindAnyObjectByType<BullyingGame.Events.Level03AjiAftermath>() != null;
            bool breakdown = states.CurrentState == GameState.Cinematic &&
                FindAnyObjectByType<BullyingGame.Events.Level04BKDirector>() is { BreakingDown: true };
            if (authoredView != null && !cutscenePaused && !phoneChat && !breakdown && !libraryMovie && !classroomQte && states.CurrentState != GameState.Playing &&
                states.CurrentState != GameState.Quest &&
                !(controlTutorial != null && states.CurrentState == GameState.Cinematic &&
                    CutsceneManager.Instance != null && CutsceneManager.Instance.CurrentDirector != null)) return;
            isPaused=true;previousState=states.CurrentState;previousTimeScale=Time.timeScale;
            previousCursorLock=Cursor.lockState;previousCursorVisible=Cursor.visible;
            previousSelection=UnityEngine.EventSystems.EventSystem.current?.currentSelectedGameObject;
            pausedDirector=!libraryMovie && CutsceneManager.Instance!=null ? CutsceneManager.Instance.CurrentDirector : null;
            timelineWasPlaying=pausedDirector!=null && pausedDirector.state==PlayState.Playing;
            if(timelineWasPlaying) pausedDirector.Pause();
            pausedVideo=BullyingGame.Cinematics.VideoCutscenePlayer.Instance;
            if(pausedVideo!=null && pausedVideo.IsRunning) pausedVideo.PauseVideo();
            pausedPuzzle = FindFirstObjectByType<QuestKataUIController>();
            if (pausedPuzzle != null && pausedPuzzle.IsOpen) pausedPuzzle.SetExternalPause(true);
            if (cutscenePaused) Cinematics.CutsceneControls.Freeze(true);
            Time.timeScale=0;states.SetState(GameState.Paused);
            Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
            RefreshTutorialButtonState();
            if(pausePanel!=null) pausePanel.SetActive(true);
            authoredView?.Show(ResumeGame, RestartLevel, ReturnToMenu);
            if(resumeButton!=null) UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(resumeButton.gameObject);
        }
        public void ResumeGame()
        {
            if(!isPaused) return;
            if(controlTutorial!=null && controlTutorial.IsReferenceOpen) controlTutorial.CloseReferenceTutorialImmediate();
            isPaused=false;Time.timeScale=previousTimeScale;
            if (cutscenePaused) Cinematics.CutsceneControls.Freeze(false);
            cutscenePaused = false;
            authoredView?.Hide();
            if(pausePanel!=null) pausePanel.SetActive(false);
            Cursor.lockState=previousCursorLock;Cursor.visible=previousCursorVisible;
            // Keyboard and gamepad players return to the button they were on.
            if(previousSelection!=null && previousSelection.activeInHierarchy)
                UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(previousSelection);
            previousSelection=null;
            if(GameStateManager.Instance!=null && GameStateManager.Instance.CurrentState==GameState.Paused)
                GameStateManager.Instance.SetState(previousState);
            if(timelineWasPlaying && pausedDirector!=null && CutsceneManager.Instance!=null &&
                CutsceneManager.Instance.CurrentDirector==pausedDirector) pausedDirector.Resume();
            pausedDirector=null;
            if(pausedVideo!=null && pausedVideo.IsRunning) pausedVideo.ResumeVideo();
            pausedVideo=null;
            if (pausedPuzzle != null && pausedPuzzle.IsOpen) pausedPuzzle.SetExternalPause(false);
            pausedPuzzle = null;
        }
        public void OpenTutorialReference()
        {
            if (isPaused && authoredView != null) { authoredView.ShowControls(); return; }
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
            if (authoredView != null) return;
            if(tutorialButton==null) return;
            bool available=controlTutorial!=null && controlTutorial.IsTutorialCompleted;
            tutorialButton.gameObject.SetActive(available);
            tutorialButton.interactable=available;
        }
        public void RestartLevel()
        {
            ResumeGame();Time.timeScale=1;
            var timeline = Cinematics.CutsceneControls.Active;
            if (timeline == null) timeline = FindFirstObjectByType<LevelOne.LibraryStoryScenes>()?.ActiveTimeline;
            if (timeline != null)
            {
                timeline.time = 0;
                timeline.Evaluate();
                return;
            }
            string scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            // Restart means from the top, not from the stage that was saved along the way.
            if (scene == Events.Level03PartTwoDirector.SceneName) Campaign.CampaignCheckpoint.ClearChapterThreePartTwo();
            ChapterSceneFlow.Load(scene);
        }
        public void ShowSettings()
        {
            if (authoredView != null) authoredView.ShowSettings();
            else StorySettings.Show();
        }
        public void ReturnToMenu()
        {
            ResumeGame(); Time.timeScale=1;
            ChapterSceneFlow.Load("01_MainMenu");
        }
        public void QuitGame() { ResumeGame();Application.Quit(); }
        private void OnDisable()
        {
            ResumeGame();
            if(activePauseAction != null)
            {
                activePauseAction.performed -= PausePressed;
                if(!actionWasEnabled) activePauseAction.Disable();
            }
            ownedInput?.Dispose();
            ownedInput = null;
            activePauseAction = null;
        }
    }
}
