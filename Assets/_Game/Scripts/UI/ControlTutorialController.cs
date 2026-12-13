using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;
using BullyingGame.Audio;
using BullyingGame.Core;
using BullyingGame.Player;
using BullyingGame.Save;

namespace BullyingGame.UI
{
    [Serializable]
    public class ControlTutorialPage
    {
        public string id;
        public GameObject keyboardIcon;
        public GameObject gamepadIcon;
        public string keyboardButtonName;
        public string gamepadButtonName;
        [TextArea(2, 5)]
        public string description;
        [Min(0f)]
        public float practiceSeconds = 2f;
    }

    public enum TutorialMode
    {
        None,
        Guided,
        Reference
    }

    public enum TutorialPhase
    {
        Hidden,
        Showing,
        Popup,
        Hiding,
        Practicing
    }

    /// <summary>
    /// Dual-mode stepped control tutorial controller for UNSEEN SIDE (scene Tutorial -> Canvas/Panel-Control).
    /// Supports:
    /// 1. Guided Mode: sequential popups with active practice windows (default 2s per control) after pressing Mengerti.
    /// 2. Reference Mode: browsable via Next/Previous from Pause Menu after guided tutorial completion without timers.
    /// Placed on an always-active GameObject (e.g. Canvas) so coroutines keep running while Panel-Control is hidden.
    /// </summary>
    public class ControlTutorialController : MonoBehaviour
    {
        public const string CompletionStoryFlag = "tutorial.controls.completed";

        [Header("UI References")]
        [SerializeField] private RectTransform panelRoot;
        [SerializeField] private CanvasGroup panelCanvasGroup;
        [SerializeField] private Transform keyboardIconRoot;
        [SerializeField] private Transform gamepadIconRoot;
        [SerializeField] private Text keyboardNameText;
        [SerializeField] private Text gamepadNameText;
        [SerializeField] private Text descriptionText;
        [SerializeField] private Text panelTitleText;
        [Tooltip("Optional TMP fallbacks if text components are ever converted to TextMeshProUGUI.")]
        [SerializeField] private TMP_Text keyboardNameTMP;
        [SerializeField] private TMP_Text gamepadNameTMP;
        [SerializeField] private TMP_Text descriptionTMP;
        [SerializeField] private TMP_Text panelTitleTMP;
        [SerializeField] private Button nextButton;
        [SerializeField] private Button previousButton;
        [SerializeField] private Button understandButton;

        [Header("Tutorial Data")]
        [SerializeField] private List<ControlTutorialPage> pages = new List<ControlTutorialPage>();
        [SerializeField] private string panelTitle = "Kendali Dasar";
        [SerializeField, Min(0f)] private float defaultPracticeSeconds = 2f;

        [Header("Guided Mode")]
        [SerializeField] private bool referenceOnly;
        [SerializeField] private bool autoStartOnTutorialEntry = true;
        [SerializeField] private bool playOncePerProgress = false;
        [SerializeField] private bool forceReplayGuided = false;
        [SerializeField] private int startingPageIndex = 0;
        [SerializeField] private bool rememberLastReferencePage = false;

        [Header("Animation")]
        [SerializeField] private bool enableAnimation = true;
        [SerializeField, Range(0.02f, 1f)] private float fadeInDuration = 0.20f;
        [SerializeField, Range(0.02f, 1f)] private float fadeOutDuration = 0.15f;
        [SerializeField, Range(0.02f, 1f)] private float popDuration = 0.22f;
        [SerializeField, Range(0.8f, 1f)] private float startScaleMultiplier = 0.96f;

        [Header("Integration")]
        [SerializeField] private PlayerInputHandler playerInputHandler;
        [SerializeField] private PlayerMovement playerMovement;
        [SerializeField] private PauseMenuUI pauseMenu;
        [SerializeField] private TutorialBimaDialogueScenario interactScenario;
        [SerializeField] private string interactScenarioPageId = "interact";
        [SerializeField] private AudioClip popupSfx;
        [SerializeField] private AudioClip confirmSfx;
        [SerializeField] private AudioClip navigationSfx;
        [SerializeField, Range(0f, 1f)] private float sfxVolume = 0.45f;

        [Header("Events")]
        public UnityEvent OnTutorialCompleted;
        public event Action ReferenceClosed;

        public TutorialMode Mode => _mode;
        public TutorialPhase Phase => _phase;
        public bool IsGuidedActive => _mode == TutorialMode.Guided && _phase != TutorialPhase.Hidden;
        public bool IsGuidedPopupOpen => _mode == TutorialMode.Guided && (_phase == TutorialPhase.Showing || _phase == TutorialPhase.Popup || _phase == TutorialPhase.Hiding);
        public bool IsReferenceOpen => _mode == TutorialMode.Reference && _phase != TutorialPhase.Hidden;
        public bool IsTutorialCompleted => _isCompleted;
        public int CurrentIndex => _currentIndex;

        private TutorialMode _mode = TutorialMode.None;
        private TutorialPhase _phase = TutorialPhase.Hidden;
        private int _currentIndex;
        private int _lastReferenceIndex;
        private bool _isCompleted;
        private bool _completionEventFired;
        private bool _hasCachedPanelScale;
        private Vector3 _panelOriginalScale = Vector3.one;

        // Input ownership state (only restores locks acquired by this controller)
        private bool _holdsInputLock;
        private bool _prevPlayerInputEnabled;
        private CursorLockMode _prevCursorLock = CursorLockMode.Locked;
        private bool _prevCursorVisible;

        private Coroutine _activeRoutine;

        private void Awake()
        {
            BootstrapLauncher.EnsurePersistentSystems();
            CachePanelDefaults();
            LoadCompletionState();
            WireButtons();
            HidePanelImmediate();
        }

        private void Start()
        {
            if (referenceOnly) return;
            if (GameStateManager.Instance != null &&
                (GameStateManager.Instance.CurrentState == GameState.Boot || GameStateManager.Instance.CurrentState == GameState.Loading))
            {
                GameStateManager.Instance.SetState(GameState.Playing);
            }

            pauseMenu?.RefreshTutorialButtonState();

            if (autoStartOnTutorialEntry && (forceReplayGuided || !playOncePerProgress || !_isCompleted))
            {
                StartGuidedTutorial();
            }
            else if (playerInputHandler != null)
            {
                playerInputHandler.SetCursorLock(true);
            }
        }

        private void Update()
        {
            if (_mode == TutorialMode.Reference && _phase == TutorialPhase.Popup)
            {
                // Gamepad East (B) closes Reference Tutorial back to Pause Menu without resuming gameplay
                if (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame)
                {
                    CloseReferenceTutorial();
                }
            }
        }

        private void OnDisable()
        {
            CleanupActiveState();
        }

        private void OnDestroy()
        {
            UnwireButtons();
            CleanupActiveState();
        }

        #region Public API

        public void StartGuidedTutorial()
        {
            if (!ValidateConfiguration())
            {
                FailSafeRelease();
                return;
            }

            StopActiveRoutine();
            _isCompleted = false;
            _completionEventFired = false;
            pauseMenu?.RefreshTutorialButtonState();
            _mode = TutorialMode.Guided;
            _phase = TutorialPhase.Hidden;
            _currentIndex = Mathf.Clamp(startingPageIndex, 0, pages.Count - 1);
            _activeRoutine = StartCoroutine(GuidedTutorialRoutine());
        }

        public void OpenReferenceTutorial()
        {
            if (!ValidateConfiguration())
            {
                return;
            }

            if (_mode == TutorialMode.Guided && _phase != TutorialPhase.Hidden)
            {
                return;
            }

            StopActiveRoutine();
            _mode = TutorialMode.Reference;
            _currentIndex = rememberLastReferencePage
                ? Mathf.Clamp(_lastReferenceIndex, 0, pages.Count - 1)
                : 0;
            _activeRoutine = StartCoroutine(ShowPopupRoutine(_currentIndex));
        }

        public void NextPage()
        {
            if (_mode != TutorialMode.Reference || _phase != TutorialPhase.Popup || pages == null)
            {
                return;
            }

            if (_currentIndex >= pages.Count - 1)
            {
                return;
            }

            PlaySfx(navigationSfx);
            RenderPage(_currentIndex + 1);
            _lastReferenceIndex = _currentIndex;
        }

        public void PreviousPage()
        {
            if (_mode != TutorialMode.Reference || _phase != TutorialPhase.Popup || pages == null)
            {
                return;
            }

            if (_currentIndex <= 0)
            {
                return;
            }

            PlaySfx(navigationSfx);
            RenderPage(_currentIndex - 1);
            _lastReferenceIndex = _currentIndex;
        }

        public void OnUnderstand()
        {
            // Accept only a single confirmation when popup is fully open
            if (_phase != TutorialPhase.Popup)
            {
                return;
            }

            PlaySfx(confirmSfx);

            if (_mode == TutorialMode.Guided)
            {
                _phase = TutorialPhase.Hiding;
            }
            else if (_mode == TutorialMode.Reference)
            {
                CloseReferenceTutorial();
            }
        }

        public void CloseReferenceTutorial()
        {
            if (_mode != TutorialMode.Reference || _phase == TutorialPhase.Hidden || _phase == TutorialPhase.Hiding)
            {
                return;
            }

            StopActiveRoutine();
            _activeRoutine = StartCoroutine(CloseReferenceRoutine());
        }

        public void CloseReferenceTutorialImmediate()
        {
            if (_mode != TutorialMode.Reference)
            {
                return;
            }

            StopActiveRoutine();
            HidePanelImmediate();
            _mode = TutorialMode.None;
            _phase = TutorialPhase.Hidden;
        }

        public void RefreshCurrentPage()
        {
            if (pages != null && _currentIndex >= 0 && _currentIndex < pages.Count)
            {
                RenderPage(_currentIndex);
            }
        }

        #endregion

        #region Single Source of Truth Page Rendering

        public void RenderPage(int index)
        {
            if (pages == null || index < 0 || index >= pages.Count)
            {
                Debug.LogWarning($"[ControlTutorial] RenderPage index {index} di luar batas (count={pages?.Count ?? 0}).");
                return;
            }

            ControlTutorialPage page = pages[index];
            if (page == null)
            {
                Debug.LogWarning($"[ControlTutorial] Entry halaman tutorial pada index {index} bernilai null.");
                return;
            }

            HideAllKeyboardAndGamepadIcons();

            if (page.keyboardIcon != null)
            {
                page.keyboardIcon.SetActive(true);
            }

            if (page.gamepadIcon != null)
            {
                page.gamepadIcon.SetActive(true);
            }

            SetText(keyboardNameText, keyboardNameTMP, page.keyboardButtonName);
            SetText(gamepadNameText, gamepadNameTMP, page.gamepadButtonName);
            SetText(descriptionText, descriptionTMP, page.description);
            if (!string.IsNullOrEmpty(panelTitle))
            {
                SetText(panelTitleText, panelTitleTMP, panelTitle);
            }

            _currentIndex = index;
            RefreshNavigation();
        }

        private void HideAllKeyboardAndGamepadIcons()
        {
            if (keyboardIconRoot != null)
            {
                keyboardIconRoot.gameObject.SetActive(true);
                for (int i = 0; i < keyboardIconRoot.childCount; i++)
                {
                    keyboardIconRoot.GetChild(i).gameObject.SetActive(false);
                }
            }

            if (gamepadIconRoot != null)
            {
                gamepadIconRoot.gameObject.SetActive(true);
                for (int i = 0; i < gamepadIconRoot.childCount; i++)
                {
                    gamepadIconRoot.GetChild(i).gameObject.SetActive(false);
                }
            }
        }

        private void RefreshNavigation()
        {
            bool isReference = _mode == TutorialMode.Reference;
            int count = pages != null ? pages.Count : 0;
            var selected = EventSystem.current?.currentSelectedGameObject;
            var selectedButton = selected != null ? selected.GetComponent<Button>() : null;

            if (understandButton != null)
            {
                understandButton.gameObject.SetActive(true);
                understandButton.interactable = true;
            }

            if (previousButton != null)
            {
                previousButton.gameObject.SetActive(isReference);
                previousButton.interactable = isReference && count > 1 && _currentIndex > 0;
            }

            if (nextButton != null)
            {
                nextButton.gameObject.SetActive(isReference);
                nextButton.interactable = isReference && count > 1 && _currentIndex < count - 1;
            }
            if (selectedButton != null && selectedButton.transform.IsChildOf(panelRoot) &&
                (!selectedButton.isActiveAndEnabled || !selectedButton.IsInteractable()))
                FocusPopupButton();
        }

        private void FocusPopupButton()
        {
            var button = understandButton;
            if (button == null)
                button = nextButton != null && nextButton.IsInteractable() ? nextButton : previousButton;

            if (button != null && button.isActiveAndEnabled && button.IsInteractable())
                EventSystem.current?.SetSelectedGameObject(button.gameObject);
        }

        #endregion

        #region Guided & Reference Coroutines

        private IEnumerator GuidedTutorialRoutine()
        {
            // Wait until global loading screen finishes before showing first popup
            while (LoadingScreenController.Instance != null && LoadingScreenController.Instance.IsLoading)
            {
                yield return null;
            }

            // Wait one frame for scene UI readiness
            yield return null;

            for (int i = _currentIndex; i < pages.Count; i++)
            {
                // Wait if Pause Menu or another modal is currently blocking gameplay
                while (!IsGameplayReadyForPopup())
                {
                    yield return null;
                }

                AcquireTutorialInputLock();
                yield return ShowPopupRoutine(i);

                // Wait until player confirms Mengerti (sets _phase = Hiding)
                while (_phase == TutorialPhase.Popup)
                {
                    yield return null;
                }

                yield return HidePopupRoutine();

                // Release gate: wait until confirm buttons (Space/Enter/Gamepad A) are released
                // so confirming never leaks a Jump or Interact on the same frame
                yield return WaitForConfirmButtonsReleased();

                ReleaseTutorialInputLock();

                // Active gameplay practice window (or interactive Bima dialogue scenario on "interact" page)
                _phase = TutorialPhase.Practicing;

                bool runInteractScenario = interactScenario != null &&
                    !string.IsNullOrEmpty(interactScenarioPageId) &&
                    string.Equals(pages[i].id, interactScenarioPageId, StringComparison.OrdinalIgnoreCase);

                if (runInteractScenario)
                {
                    yield return StartCoroutine(interactScenario.RunScenarioRoutine());
                }
                else
                {
                    float practiceDuration = pages[i].practiceSeconds > 0f ? pages[i].practiceSeconds : defaultPracticeSeconds;
                    float practiced = 0f;

                    while (practiced < practiceDuration)
                    {
                        if (IsActivePracticeFrame())
                        {
                            practiced += Time.unscaledDeltaTime;
                        }
                        yield return null;
                    }
                }
            }

            CompleteGuidedTutorial();
        }

        private IEnumerator ShowPopupRoutine(int pageIndex)
        {
            _phase = TutorialPhase.Showing;
            CachePanelDefaults();

            if (panelRoot != null)
            {
                panelRoot.gameObject.SetActive(true);
            }

            RenderPage(pageIndex);
            PlaySfx(popupSfx);

            if (panelCanvasGroup != null)
            {
                panelCanvasGroup.blocksRaycasts = true;
                panelCanvasGroup.interactable = false;
            }

            if (enableAnimation && panelCanvasGroup != null)
            {
                float fadeDur = Mathf.Max(0.01f, fadeInDuration);
                float scaleDur = Mathf.Max(0.01f, popDuration);
                float maxDur = Mathf.Max(fadeDur, scaleDur);
                float elapsed = 0f;

                panelCanvasGroup.alpha = 0f;
                if (panelRoot != null)
                {
                    panelRoot.localScale = _panelOriginalScale * startScaleMultiplier;
                }

                while (elapsed < maxDur)
                {
                    elapsed += Time.unscaledDeltaTime;
                    float ft = Mathf.Clamp01(elapsed / fadeDur);
                    float st = Mathf.Clamp01(elapsed / scaleDur);
                    float easedScale = 1f - Mathf.Pow(1f - st, 3f);

                    panelCanvasGroup.alpha = Mathf.SmoothStep(0f, 1f, ft);
                    if (panelRoot != null)
                    {
                        panelRoot.localScale = Vector3.Lerp(_panelOriginalScale * startScaleMultiplier, _panelOriginalScale, easedScale);
                    }
                    yield return null;
                }
            }

            if (panelCanvasGroup != null)
            {
                panelCanvasGroup.alpha = 1f;
                panelCanvasGroup.blocksRaycasts = true;
                panelCanvasGroup.interactable = true;
            }

            if (panelRoot != null)
            {
                panelRoot.localScale = _panelOriginalScale;
            }

            _phase = TutorialPhase.Popup;
            FocusPopupButton();
        }

        private IEnumerator HidePopupRoutine()
        {
            _phase = TutorialPhase.Hiding;

            if (panelCanvasGroup != null)
            {
                panelCanvasGroup.interactable = false;
                panelCanvasGroup.blocksRaycasts = true;
            }

            if (enableAnimation && panelCanvasGroup != null)
            {
                float dur = Mathf.Max(0.01f, fadeOutDuration);
                float elapsed = 0f;
                float startAlpha = panelCanvasGroup.alpha;
                Vector3 endScale = _panelOriginalScale * 0.98f;

                while (elapsed < dur)
                {
                    elapsed += Time.unscaledDeltaTime;
                    float t = Mathf.Clamp01(elapsed / dur);
                    panelCanvasGroup.alpha = Mathf.Lerp(startAlpha, 0f, t);
                    if (panelRoot != null)
                    {
                        panelRoot.localScale = Vector3.Lerp(_panelOriginalScale, endScale, t);
                    }
                    yield return null;
                }
            }

            HidePanelImmediate();
        }

        private IEnumerator CloseReferenceRoutine()
        {
            yield return HidePopupRoutine();
            _mode = TutorialMode.None;
            _phase = TutorialPhase.Hidden;
            _activeRoutine = null;
            pauseMenu?.ReturnFromTutorialReference();
            ReferenceClosed?.Invoke();
        }

        private IEnumerator WaitForConfirmButtonsReleased()
        {
            int safetyFrames = 0;
            while (safetyFrames < 60)
            {
                bool kbHeld = Keyboard.current != null &&
                    (Keyboard.current.spaceKey.isPressed || Keyboard.current.enterKey.isPressed || Keyboard.current.numpadEnterKey.isPressed);
                bool gpHeld = Gamepad.current != null && Gamepad.current.buttonSouth.isPressed;
                if (!kbHeld && !gpHeld)
                {
                    yield break;
                }
                safetyFrames++;
                yield return null;
            }
        }

        private void CompleteGuidedTutorial()
        {
            _mode = TutorialMode.None;
            _phase = TutorialPhase.Hidden;
            _activeRoutine = null;
            _isCompleted = true;

            PersistCompletionState();
            pauseMenu?.RefreshTutorialButtonState();

            if (!_completionEventFired)
            {
                _completionEventFired = true;
                OnTutorialCompleted?.Invoke();
            }

            Debug.Log("[ControlTutorial] Guided tutorial selesai.");
        }

        #endregion

        #region Input Ownership, Validation, Persistence & Cleanup

        private bool IsGameplayReadyForPopup()
        {
            if (LoadingScreenController.Instance != null && LoadingScreenController.Instance.IsLoading) return false;
            if (pauseMenu != null && pauseMenu.IsPaused) return false;
            if (GameStateManager.Instance != null && GameStateManager.Instance.CurrentState != GameState.Playing) return false;
            return true;
        }

        private bool IsActivePracticeFrame()
        {
            if (!Application.isFocused) return false;
            if (LoadingScreenController.Instance != null && LoadingScreenController.Instance.IsLoading) return false;
            if (pauseMenu != null && pauseMenu.IsPaused) return false;
            if (GameStateManager.Instance != null && GameStateManager.Instance.CurrentState != GameState.Playing) return false;
            return true;
        }

        private void AcquireTutorialInputLock()
        {
            if (_holdsInputLock)
            {
                return;
            }

            _holdsInputLock = true;
            _prevCursorLock = Cursor.lockState;
            _prevCursorVisible = Cursor.visible;

            if (playerMovement != null)
            {
                playerMovement.SetMoveInput(Vector2.zero);
                playerMovement.SetSprintInput(false);
            }

            if (playerInputHandler != null)
            {
                _prevPlayerInputEnabled = playerInputHandler.enabled;
                playerInputHandler.enabled = false;
            }

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void ReleaseTutorialInputLock()
        {
            if (!_holdsInputLock)
            {
                return;
            }

            _holdsInputLock = false;

            // Only restore gameplay input if Pause/Loading/Cutscene isn't currently holding it
            bool canRestoreGameplay = (pauseMenu == null || !pauseMenu.IsPaused) &&
                (GameStateManager.Instance == null || GameStateManager.Instance.CurrentState == GameState.Playing);

            if (playerInputHandler != null)
            {
                playerInputHandler.enabled = _prevPlayerInputEnabled;
            }

            if (canRestoreGameplay)
            {
                Cursor.lockState = _prevCursorLock == CursorLockMode.None ? CursorLockMode.Locked : _prevCursorLock;
                Cursor.visible = Cursor.lockState != CursorLockMode.Locked;
            }
        }

        private bool ValidateConfiguration()
        {
            if (panelRoot == null)
            {
                Debug.LogWarning("[ControlTutorial] panelRoot belum diisi di Inspector.");
                return false;
            }

            if (pages == null || pages.Count == 0)
            {
                Debug.LogWarning("[ControlTutorial] Daftar halaman tutorial kosong; popup tidak ditampilkan.");
                return false;
            }

            return true;
        }

        private void FailSafeRelease()
        {
            StopActiveRoutine();
            HidePanelImmediate();
            ReleaseTutorialInputLock();
            _mode = TutorialMode.None;
            _phase = TutorialPhase.Hidden;
        }

        private void CleanupActiveState()
        {
            StopActiveRoutine();
            ReleaseTutorialInputLock();
            HidePanelImmediate();
            _mode = TutorialMode.None;
            _phase = TutorialPhase.Hidden;
        }

        private void CachePanelDefaults()
        {
            if (_hasCachedPanelScale || panelRoot == null)
            {
                return;
            }

            _panelOriginalScale = panelRoot.localScale;
            _hasCachedPanelScale = true;
        }

        private void HidePanelImmediate()
        {
            if (panelCanvasGroup != null)
            {
                panelCanvasGroup.alpha = 0f;
                panelCanvasGroup.interactable = false;
                panelCanvasGroup.blocksRaycasts = false;
            }

            if (panelRoot != null)
            {
                if (_hasCachedPanelScale)
                {
                    panelRoot.localScale = _panelOriginalScale;
                }
                panelRoot.gameObject.SetActive(false);
            }
        }

        private void LoadCompletionState()
        {
            if (SaveManager.Instance != null)
            {
                _isCompleted = SaveManager.Instance.HasStoryFlag(CompletionStoryFlag);
            }
        }

        private void PersistCompletionState()
        {
            if (SaveManager.Instance != null && SaveManager.Instance.CanSave)
            {
                SaveManager.Instance.SetStoryFlag(CompletionStoryFlag, true);
                SaveManager.Instance.TrySaveGame();
            }
        }

        private void WireButtons()
        {
            if (understandButton != null)
            {
                understandButton.onClick.RemoveListener(OnUnderstand);
                understandButton.onClick.AddListener(OnUnderstand);
            }

            if (nextButton != null)
            {
                nextButton.onClick.RemoveListener(NextPage);
                nextButton.onClick.AddListener(NextPage);
            }

            if (previousButton != null)
            {
                previousButton.onClick.RemoveListener(PreviousPage);
                previousButton.onClick.AddListener(PreviousPage);
            }
        }

        private void UnwireButtons()
        {
            if (understandButton != null) understandButton.onClick.RemoveListener(OnUnderstand);
            if (nextButton != null) nextButton.onClick.RemoveListener(NextPage);
            if (previousButton != null) previousButton.onClick.RemoveListener(PreviousPage);
        }

        private void StopActiveRoutine()
        {
            if (_activeRoutine != null)
            {
                StopCoroutine(_activeRoutine);
                _activeRoutine = null;
            }
        }

        private static void SetText(Text legacyText, TMP_Text tmpText, string value)
        {
            string safe = value ?? string.Empty;
            if (legacyText != null) legacyText.text = safe;
            if (tmpText != null) tmpText.text = safe;
        }

        private void PlaySfx(AudioClip clip)
        {
            if (clip == null) return;
            AudioManager.Instance?.PlaySFX(clip, sfxVolume);
        }

        #endregion
    }
}
