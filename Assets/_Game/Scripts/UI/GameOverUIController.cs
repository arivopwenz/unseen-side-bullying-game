using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;
using BullyingGame.Core;

namespace BullyingGame.UI
{
    public enum QuestFailureType
    {
        Action,
        Word
    }

    public enum QuestFailureReason
    {
        TimeExpired,
        AttemptsExhausted,
        Caught,
        Other
    }

    public enum GameOverUIState
    {
        Hidden,
        Showing,
        Visible,
        Retrying,
        Leaving
    }

    /// <summary>
    /// Universal reusable Game Over / Quest Failure UI controller for UNSEEN SIDE.
    /// Drives the existing CanvasGameOver layout with dynamic title (Action vs Word),
    /// mutually exclusive reason icon (Time vs Unhealth/Attempts), description,
    /// Coba Lagi (mission/attempt retry), and Ke Menu (return to main menu via ChapterSceneFlow).
    /// </summary>
    public class GameOverUIController : MonoBehaviour
    {
        [Header("Canvas & Containers")]
        [SerializeField] private Canvas rootCanvas;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private GraphicRaycaster raycaster;
        [SerializeField] private Image raycastBlocker;
        [SerializeField] private RectTransform animatedPanel;
        [SerializeField] private int canvasSortingOrder = 500;

        [Header("Title (aksi-gagal / tugas-gagal)")]
        [SerializeField] private Image titleImage;
        [SerializeField] private Sprite actionFailedSprite;
        [SerializeField] private Sprite wordFailedSprite;

        [Header("Reason Icons (max 1 active)")]
        [SerializeField] private GameObject timeIcon;
        [SerializeField] private GameObject unhealthIcon;

        [Header("Description Text (Existing Legacy Text or TMP)")]
        [SerializeField] private Text descriptionLegacyText;
        [SerializeField] private TMP_Text descriptionTmpText;

        [Header("Action Buttons")]
        [SerializeField] private Button retryButton;
        [SerializeField] private Button mainMenuButton;

        [Header("Default Descriptions")]
        [SerializeField, TextArea(2, 3)] private string actionTimeExpiredText = "Waktumu habis sebelum menyelesaikan aksi. Ayo coba lagi!";
        [SerializeField, TextArea(2, 3)] private string actionAttemptsExhaustedText = "Kesempatanmu habis. Yuk, coba lagi!";
        [SerializeField, TextArea(2, 3)] private string wordTimeExpiredText = "Waktumu habis sebelum selesai menyusun kata. Ayo coba lagi!";
        [SerializeField, TextArea(2, 3)] private string wordAttemptsExhaustedText = "Kesempatanmu habis. Susun kembali kata-kata yang tepat!";
        [SerializeField, TextArea(2, 3)] private string actionCaughtText = "Kamu belum berhasil mencapai tempat aman. Coba lagi, ya!";
        [SerializeField, TextArea(2, 3)] private string defaultFallbackText = "Belum berhasil. Ayo coba lagi!";

        [Header("Navigation & Animation")]
        [SerializeField] private string mainMenuSceneName = "01_MainMenu";
        [SerializeField] private bool enableAnimation = true;
        [SerializeField, Min(0.01f)] private float fadeInDuration = 0.18f;
        [SerializeField, Min(0.01f)] private float popDuration = 0.22f;
        [SerializeField, Min(0.01f)] private float fadeOutDuration = 0.15f;
        [SerializeField, Range(0.8f, 1f)] private float popStartScaleFactor = 0.94f;

        [Header("Optional Audio")]
        [SerializeField] private AudioClip failureSfx;
        [SerializeField, Range(0f, 1f)] private float failureSfxVolume = 0.6f;

        public GameOverUIState State { get; private set; } = GameOverUIState.Hidden;
        public bool IsShowing => State != GameOverUIState.Hidden;
        public QuestFailureType LastFailureType { get; private set; }
        public QuestFailureReason LastFailureReason { get; private set; }

        private Func<IEnumerator> _retryRoutine;
        private Func<bool> _syncRetryAction;
        private Action _onLeaveToMenu;
        private Vector3 _panelBaseScale = Vector3.one;
        private bool _baseScaleCached;
        private bool _listenersBound;
        private Coroutine _activeCoroutine;

        private void Awake()
        {
            CacheReferences();
            CacheBaseScale();
            ConfigureButtonNavigation();
            BindButtonListenersOnce();
            SetHiddenImmediate();
        }

        private void OnDestroy()
        {
            UnbindButtonListeners();
            ClearCallbacks();
        }

        private void CacheReferences()
        {
            if (rootCanvas == null) rootCanvas = GetComponent<Canvas>();
            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
            if (raycaster == null) raycaster = GetComponent<GraphicRaycaster>();
            if (animatedPanel == null)
            {
                var dasar = transform.Find("Dasar");
                if (dasar != null) animatedPanel = dasar.GetComponent<RectTransform>();
            }
            if (rootCanvas != null)
            {
                rootCanvas.sortingOrder = canvasSortingOrder;
            }
        }

        private void CacheBaseScale()
        {
            if (_baseScaleCached || animatedPanel == null) return;
            _panelBaseScale = animatedPanel.localScale;
            if (_panelBaseScale.sqrMagnitude < 0.0001f) _panelBaseScale = Vector3.one;
            _baseScaleCached = true;
        }

        private void ConfigureButtonNavigation()
        {
            if (retryButton == null || mainMenuButton == null) return;

            var retryNav = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnLeft = mainMenuButton,
                selectOnRight = mainMenuButton,
                selectOnUp = mainMenuButton,
                selectOnDown = mainMenuButton
            };
            retryButton.navigation = retryNav;

            var menuNav = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnLeft = retryButton,
                selectOnRight = retryButton,
                selectOnUp = retryButton,
                selectOnDown = retryButton
            };
            mainMenuButton.navigation = menuNav;
        }

        private void BindButtonListenersOnce()
        {
            if (_listenersBound) return;
            _listenersBound = true;
            if (retryButton != null) retryButton.onClick.AddListener(HandleRetryClicked);
            if (mainMenuButton != null) mainMenuButton.onClick.AddListener(HandleMainMenuClicked);
        }

        private void UnbindButtonListeners()
        {
            if (!_listenersBound) return;
            _listenersBound = false;
            if (retryButton != null) retryButton.onClick.RemoveListener(HandleRetryClicked);
            if (mainMenuButton != null) mainMenuButton.onClick.RemoveListener(HandleMainMenuClicked);
        }

        /// <summary>
        /// Displays the Game Over UI for an async retry coroutine.
        /// Rejects duplicate requests if a failure/transition is already active.
        /// </summary>
        public bool TryShow(
            QuestFailureType type,
            QuestFailureReason reason,
            Func<IEnumerator> retryRoutine,
            string customDescription = null,
            Action onLeaveToMenu = null)
        {
            if (State != GameOverUIState.Hidden)
            {
                return false;
            }
            if (!ValidateCriticalReferences())
            {
                return false;
            }

            _retryRoutine = retryRoutine;
            _syncRetryAction = null;
            _onLeaveToMenu = onLeaveToMenu;
            BeginShow(type, reason, customDescription);
            return true;
        }

        /// <summary>
        /// Displays the Game Over UI for a synchronous retry callback returning success/failure.
        /// </summary>
        public bool TryShow(
            QuestFailureType type,
            QuestFailureReason reason,
            Func<bool> retryAction,
            string customDescription = null,
            Action onLeaveToMenu = null)
        {
            if (State != GameOverUIState.Hidden)
            {
                return false;
            }
            if (!ValidateCriticalReferences())
            {
                return false;
            }

            _retryRoutine = null;
            _syncRetryAction = retryAction;
            _onLeaveToMenu = onLeaveToMenu;
            BeginShow(type, reason, customDescription);
            return true;
        }

        public void ForceHideImmediate()
        {
            if (_activeCoroutine != null)
            {
                StopCoroutine(_activeCoroutine);
                _activeCoroutine = null;
            }
            ClearCallbacks();
            SetHiddenImmediate();
        }

        private bool ValidateCriticalReferences()
        {
            CacheReferences();
            if (canvasGroup == null || retryButton == null || mainMenuButton == null)
            {
                Debug.LogError($"[GameOverUIController] Missing critical references on '{name}' (canvasGroup/retryButton/mainMenuButton). Cannot show popup safely.");
                return false;
            }
            if (!gameObject.activeInHierarchy)
            {
                gameObject.SetActive(true);
            }
            return true;
        }

        private void BeginShow(QuestFailureType type, QuestFailureReason reason, string customDescription)
        {
            LastFailureType = type;
            LastFailureReason = reason;
            State = GameOverUIState.Showing;

            CacheBaseScale();
            ConfigureButtonNavigation();
            BindButtonListenersOnce();

            // Render ALL visual elements fresh so no stale icon/title/text persists from previous failures
            ApplyVisualState(type, reason, customDescription);

            if (rootCanvas != null)
            {
                rootCanvas.sortingOrder = canvasSortingOrder;
                rootCanvas.enabled = true;
            }
            if (raycaster != null) raycaster.enabled = true;
            if (raycastBlocker != null)
            {
                raycastBlocker.gameObject.SetActive(true);
                raycastBlocker.raycastTarget = true;
            }

            canvasGroup.blocksRaycasts = true;
            canvasGroup.interactable = false; // Enabled only after release gate + fade-in
            SetButtonsInteractable(false);

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (failureSfx != null)
            {
                BullyingGame.Audio.AudioManager.Instance?.PlaySFX(failureSfx, failureSfxVolume);
            }

            if (_activeCoroutine != null) StopCoroutine(_activeCoroutine);
            _activeCoroutine = StartCoroutine(ShowRoutine());
        }

        private void ApplyVisualState(QuestFailureType type, QuestFailureReason reason, string customDescription)
        {
            // 1. Title strictly by QuestFailureType
            if (titleImage != null)
            {
                Sprite targetTitle = type == QuestFailureType.Word ? wordFailedSprite : actionFailedSprite;
                if (targetTitle != null) titleImage.sprite = targetTitle;
            }

            // 2. Icons strictly by QuestFailureReason (mutually exclusive, max 1 active)
            bool showTime = reason == QuestFailureReason.TimeExpired;
            bool showUnhealth = reason == QuestFailureReason.AttemptsExhausted;
            if (timeIcon != null) timeIcon.SetActive(showTime);
            if (unhealthIcon != null) unhealthIcon.SetActive(showUnhealth);

            // 3. Description (custom override or mapped default)
            string desc = !string.IsNullOrWhiteSpace(customDescription)
                ? customDescription
                : ResolveDefaultDescription(type, reason);
            SetDescriptionText(desc);
        }

        public string ResolveDefaultDescription(QuestFailureType type, QuestFailureReason reason)
        {
            switch (reason)
            {
                case QuestFailureReason.TimeExpired:
                    return type == QuestFailureType.Word ? wordTimeExpiredText : actionTimeExpiredText;
                case QuestFailureReason.AttemptsExhausted:
                    return type == QuestFailureType.Word ? wordAttemptsExhaustedText : actionAttemptsExhaustedText;
                case QuestFailureReason.Caught:
                    return actionCaughtText;
                default:
                    return defaultFallbackText;
            }
        }

        private void SetDescriptionText(string text)
        {
            if (descriptionLegacyText != null) descriptionLegacyText.text = text;
            if (descriptionTmpText != null) descriptionTmpText.text = text;
        }

        private IEnumerator ShowRoutine()
        {
            if (enableAnimation)
            {
                float elapsed = 0f;
                float dur = Mathf.Max(fadeInDuration, popDuration);
                if (animatedPanel != null) animatedPanel.localScale = _panelBaseScale * popStartScaleFactor;
                canvasGroup.alpha = 0f;

                while (elapsed < dur)
                {
                    elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                    float aT = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, fadeInDuration));
                    float pT = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, popDuration));
                    float ease = 1f - Mathf.Pow(1f - pT, 3f);

                    canvasGroup.alpha = aT;
                    if (animatedPanel != null)
                    {
                        animatedPanel.localScale = Vector3.Lerp(_panelBaseScale * popStartScaleFactor, _panelBaseScale, ease);
                    }
                    yield return null;
                }
            }

            canvasGroup.alpha = 1f;
            if (animatedPanel != null) animatedPanel.localScale = _panelBaseScale;

            // Release gate: wait until any held Submit/Interact/Jump key is released so held input cannot auto-retry
            float gateTimeout = 0.45f;
            float gateElapsed = 0f;
            while (gateElapsed < gateTimeout && IsAnySubmitKeyHeld())
            {
                gateElapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            State = GameOverUIState.Visible;
            canvasGroup.interactable = true;
            SetButtonsInteractable(true);
            FocusRetryButton();
            _activeCoroutine = null;
        }

        private void HandleRetryClicked()
        {
            if (State != GameOverUIState.Visible) return;
            State = GameOverUIState.Retrying;
            SetButtonsInteractable(false);
            canvasGroup.interactable = false;

            if (_activeCoroutine != null) StopCoroutine(_activeCoroutine);
            _activeCoroutine = StartCoroutine(RetryRoutineWrapper());
        }

        private IEnumerator RetryRoutineWrapper()
        {
            // Fade out visual while keeping modal/input lock owned by caller until retry completes
            yield return FadeOutVisual();

            bool succeeded = true;
            if (_retryRoutine != null)
            {
                IEnumerator routine = null;
                try { routine = _retryRoutine(); }
                catch (Exception ex)
                {
                    Debug.LogException(ex);
                    succeeded = false;
                }
                if (succeeded && routine != null)
                {
                    yield return StartCoroutine(routine);
                }
            }
            else if (_syncRetryAction != null)
            {
                try { succeeded = _syncRetryAction(); }
                catch (Exception ex)
                {
                    Debug.LogException(ex);
                    succeeded = false;
                }
            }

            if (!succeeded)
            {
                Debug.LogError("[GameOverUIController] Retry callback reported failure; re-opening Game Over popup safely.");
                SetDescriptionText("Gagal memuat ulang misi. Coba tekan Coba Lagi atau kembali ke Menu Utama.");
                if (rootCanvas != null) rootCanvas.enabled = true;
                if (raycaster != null) raycaster.enabled = true;
                canvasGroup.alpha = 1f;
                canvasGroup.blocksRaycasts = true;
                canvasGroup.interactable = true;
                State = GameOverUIState.Visible;
                SetButtonsInteractable(true);
                FocusRetryButton();
                _activeCoroutine = null;
                yield break;
            }

            ClearCallbacks();
            SetHiddenImmediate();
            _activeCoroutine = null;
        }

        private void HandleMainMenuClicked()
        {
            if (State != GameOverUIState.Visible) return;
            State = GameOverUIState.Leaving;
            SetButtonsInteractable(false);
            canvasGroup.interactable = false;

            if (_activeCoroutine != null) StopCoroutine(_activeCoroutine);
            _activeCoroutine = StartCoroutine(LeaveToMenuRoutine());
        }

        private IEnumerator LeaveToMenuRoutine()
        {
            // Allow quest owner to stop timers/AI/subscriptions cleanly without saving failed state
            try { _onLeaveToMenu?.Invoke(); }
            catch (Exception ex) { Debug.LogException(ex); }

            Time.timeScale = 1f;
            bool started = ChapterSceneFlow.Load(mainMenuSceneName);
            if (!started)
            {
                Debug.LogError($"[GameOverUIController] Gagal memulai transisi ke '{mainMenuSceneName}'.");
                SetDescriptionText("Menu utama belum dapat dibuka. Silakan coba lagi.");
                State = GameOverUIState.Visible;
                canvasGroup.interactable = true;
                SetButtonsInteractable(true);
                FocusRetryButton();
                _activeCoroutine = null;
                yield break;
            }

            // Keep blocker active while LoadingScreenController takes over
            ClearCallbacks();
            _activeCoroutine = null;
        }

        private IEnumerator FadeOutVisual()
        {
            if (enableAnimation && canvasGroup != null)
            {
                float elapsed = 0f;
                float dur = Mathf.Max(0.01f, fadeOutDuration);
                float startAlpha = canvasGroup.alpha;
                while (elapsed < dur)
                {
                    elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                    canvasGroup.alpha = Mathf.Lerp(startAlpha, 0f, Mathf.Clamp01(elapsed / dur));
                    yield return null;
                }
            }

            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                canvasGroup.blocksRaycasts = false;
                canvasGroup.interactable = false;
            }
            if (raycastBlocker != null)
            {
                raycastBlocker.raycastTarget = false;
                raycastBlocker.gameObject.SetActive(false);
            }
            if (raycaster != null) raycaster.enabled = false;
            if (rootCanvas != null) rootCanvas.enabled = false;
        }

        private void SetHiddenImmediate()
        {
            State = GameOverUIState.Hidden;
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                canvasGroup.interactable = false;
                canvasGroup.blocksRaycasts = false;
            }
            if (raycastBlocker != null)
            {
                raycastBlocker.raycastTarget = false;
                raycastBlocker.gameObject.SetActive(false);
            }
            if (raycaster != null) raycaster.enabled = false;
            if (rootCanvas != null) rootCanvas.enabled = false;
            if (animatedPanel != null && _baseScaleCached) animatedPanel.localScale = _panelBaseScale;
            SetButtonsInteractable(false);
        }

        private void SetButtonsInteractable(bool interactable)
        {
            if (retryButton != null) retryButton.interactable = interactable;
            if (mainMenuButton != null) mainMenuButton.interactable = interactable;
        }

        private void FocusRetryButton()
        {
            if (retryButton != null && EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
                EventSystem.current.SetSelectedGameObject(retryButton.gameObject);
            }
        }

        private void ClearCallbacks()
        {
            _retryRoutine = null;
            _syncRetryAction = null;
            _onLeaveToMenu = null;
        }

        private static bool IsAnySubmitKeyHeld()
        {
            var kb = Keyboard.current;
            if (kb != null && (kb.enterKey.isPressed || kb.numpadEnterKey.isPressed || kb.spaceKey.isPressed || kb.eKey.isPressed))
                return true;
            var pad = Gamepad.current;
            if (pad != null && (pad.buttonSouth.isPressed || pad.buttonWest.isPressed))
                return true;
            return false;
        }
    }
}
