using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using BullyingGame.Core;
using BullyingGame.Player;
using BullyingGame.UI;

namespace BullyingGame.Interaction
{
    /// <summary>
    /// Reusable proximity interaction prompt component for NPCs, doors, and interactive objects.
    /// Displays an existing Canvas/UI prompt with either the Keyboard (E) or Gamepad (X) sprite
    /// when Aji is within range and gameplay allows interaction.
    /// Visual-only: does not execute gameplay actions, input bindings, or modify Time.timeScale/cursor.
    /// </summary>
    public class InteractionPrompt : MonoBehaviour
    {
        [Header("UI References")]
        [Tooltip("Root UI/Canvas GameObject to show or hide. Must NOT be the same GameObject as this component.")]
        [SerializeField] private GameObject promptRoot;

        [Tooltip("Single UI Image whose sprite switches between keyboardSprite (E) and gamepadSprite (X).")]
        [SerializeField] private Image promptImage;

        [SerializeField] private Sprite keyboardSprite;
        [SerializeField] private Sprite gamepadSprite;

        [Tooltip("Optional alternative if existing UI uses two separate icon GameObjects instead of one Image.")]
        [SerializeField] private GameObject keyboardIcon;
        [SerializeField] private GameObject gamepadIcon;

        [Header("Proximity")]
        [Tooltip("Reference to main character Aji Transform. Cached automatically if left empty.")]
        [SerializeField] private Transform player;

        [Tooltip("Optional interaction point Transform. Uses SwingDoor.DoorwayPosition automatically on doors, else this Transform.")]
        [SerializeField] private Transform interactionPoint;

        [Tooltip("Distance in Unity units within which the prompt becomes visible.")]
        [SerializeField, Min(0f)] private float interactionDistance = 2.0f;

        [Tooltip("If an IInteractable component exists on this object, require CanInteract() to be true.")]
        [SerializeField] private bool checkInteractableInterface = true;

        [Header("Display")]
        [Tooltip("Optional billboard rotation toward Main Camera for World Space canvases.")]
        [SerializeField] private bool faceCamera = true;

        [Header("Optional Input")]
        [Tooltip("Optional PlayerInput reference if the scene uses PlayerInput control schemes.")]
        [SerializeField] private PlayerInput playerInput;

        public bool IsPromptVisible => _isVisible;
        public bool IsUsingGamepad => _usingGamepad;

        private ActiveInputDeviceTracker _deviceTracker;
        private IInteractable _interactable;
        private SwingDoor _swingDoor;
        private ControlTutorialController _tutorialController;
        private UnityEngine.Camera _cachedCamera;

        private bool _isVisible;
        private bool _usingGamepad;
        private bool _hasAppliedSprite;
        private bool _warnedMissingRoot;

        private void Awake()
        {
            _interactable = GetComponent<IInteractable>();
            _swingDoor = GetComponent<SwingDoor>();

            if (promptRoot == gameObject)
            {
                Debug.LogWarning($"[InteractionPrompt] '{name}': promptRoot tidak boleh menunjuk ke GameObject yang sama dengan InteractionPrompt.");
                promptRoot = null;
            }

            if (promptImage != null)
            {
                promptImage.preserveAspect = true;
                promptImage.raycastTarget = false;
            }

            ForceHideImmediate();
        }

        private void OnEnable()
        {
            CacheSceneReferences();
            SubscribeInput();
            ForceHideImmediate();
            RefreshDeviceState(forceSpriteUpdate: true);
            EvaluateProximity();
        }

        private void OnDisable()
        {
            UnsubscribeInput();
            ForceHideImmediate();
        }

        private void OnDestroy()
        {
            UnsubscribeInput();
        }

        private void Update()
        {
            if (promptRoot == null)
            {
                if (!_warnedMissingRoot)
                {
                    _warnedMissingRoot = true;
                    Debug.LogWarning($"[InteractionPrompt] '{name}': promptRoot belum diisi di Inspector.");
                }
                return;
            }

            EvaluateProximity();

            if (_isVisible && faceCamera)
            {
                UpdateBillboard();
            }
        }

        private void CacheSceneReferences()
        {
            if (player == null)
            {
                PlayerMovement pm = FindFirstObjectByType<PlayerMovement>();
                if (pm != null)
                {
                    player = pm.transform;
                }
            }

            if (_tutorialController == null)
            {
                _tutorialController = FindFirstObjectByType<ControlTutorialController>(FindObjectsInactive.Include);
            }

            if (_cachedCamera == null)
            {
                _cachedCamera = UnityEngine.Camera.main;
            }
        }

        private void SubscribeInput()
        {
            if (_deviceTracker == null)
            {
                _deviceTracker = new ActiveInputDeviceTracker();
            }
            _deviceTracker.Changed -= OnActiveDeviceChanged;
            _deviceTracker.Changed += OnActiveDeviceChanged;

            if (playerInput != null)
            {
                playerInput.onControlsChanged -= OnPlayerInputControlsChanged;
                playerInput.onControlsChanged += OnPlayerInputControlsChanged;
            }
        }

        private void UnsubscribeInput()
        {
            if (_deviceTracker != null)
            {
                _deviceTracker.Changed -= OnActiveDeviceChanged;
                _deviceTracker.Dispose();
                _deviceTracker = null;
            }

            if (playerInput != null)
            {
                playerInput.onControlsChanged -= OnPlayerInputControlsChanged;
            }
        }

        private void OnActiveDeviceChanged()
        {
            RefreshDeviceState(forceSpriteUpdate: false);
        }

        private void OnPlayerInputControlsChanged(PlayerInput input)
        {
            RefreshDeviceState(forceSpriteUpdate: false);
        }

        private void RefreshDeviceState(bool forceSpriteUpdate)
        {
            bool nextGamepad = DetectGamepadActive();
            if (!forceSpriteUpdate && _hasAppliedSprite && nextGamepad == _usingGamepad)
            {
                return;
            }

            _usingGamepad = nextGamepad;
            ApplyDeviceVisual(_usingGamepad);
        }

        private bool DetectGamepadActive()
        {
            // Primary: project's existing ActiveInputDeviceTracker (only switches on real input above threshold)
            if (_deviceTracker != null && _deviceTracker.Device != null)
            {
                return _deviceTracker.Device is Gamepad;
            }

            // Secondary: optional PlayerInput control scheme if assigned
            if (playerInput != null && !string.IsNullOrEmpty(playerInput.currentControlScheme))
            {
                return playerInput.currentControlScheme.IndexOf("Gamepad", System.StringComparison.OrdinalIgnoreCase) >= 0;
            }

            // Default fallback: Keyboard/Mouse (never assumes Gamepad just because one is plugged in)
            return false;
        }

        private void ApplyDeviceVisual(bool useGamepad)
        {
            _hasAppliedSprite = true;

            if (promptImage != null)
            {
                Sprite target = useGamepad ? gamepadSprite : keyboardSprite;
                if (target != null && promptImage.sprite != target)
                {
                    promptImage.sprite = target;
                    promptImage.preserveAspect = true;
                }
            }

            if (keyboardIcon != null && keyboardIcon.activeSelf == useGamepad)
            {
                keyboardIcon.SetActive(!useGamepad);
            }

            if (gamepadIcon != null && gamepadIcon.activeSelf != useGamepad)
            {
                gamepadIcon.SetActive(useGamepad);
            }
        }

        private void EvaluateProximity()
        {
            bool canShow = IsPlayerInRange() && IsObjectInteractable() && DoesGameplayAllowPrompt();

            if (canShow)
            {
                if (!_isVisible)
                {
                    RefreshDeviceState(forceSpriteUpdate: !_hasAppliedSprite);
                    SetVisible(true);
                }
            }
            else if (_isVisible)
            {
                SetVisible(false);
            }
        }

        private bool IsPlayerInRange()
        {
            if (player == null || !player.gameObject.activeInHierarchy)
            {
                return false;
            }

            Vector3 anchorPos = GetInteractionWorldPosition();
            Vector3 diff = player.position - anchorPos;
            diff.y = 0f; // Horizontal distance so character height offset doesn't skew trigger radius
            float maxSqr = interactionDistance * interactionDistance;
            return diff.sqrMagnitude <= maxSqr;
        }

        private Vector3 GetInteractionWorldPosition()
        {
            if (interactionPoint != null) return interactionPoint.position;
            if (_swingDoor != null) return _swingDoor.DoorwayPosition;
            return transform.position;
        }

        private bool IsObjectInteractable()
        {
            if (!checkInteractableInterface || _interactable == null)
            {
                return true;
            }

            return _interactable.CanInteract();
        }

        private bool DoesGameplayAllowPrompt()
        {
            if (LoadingScreenController.Instance != null && LoadingScreenController.Instance.IsLoading)
            {
                return false;
            }

            if (GameStateManager.Instance != null && GameStateManager.Instance.CurrentState != GameState.Playing)
            {
                return false;
            }

            if (_tutorialController != null && (_tutorialController.IsGuidedPopupOpen || _tutorialController.IsReferenceOpen))
            {
                return false;
            }

            return true;
        }

        private void SetVisible(bool visible)
        {
            _isVisible = visible;
            if (promptRoot != null && promptRoot.activeSelf != visible)
            {
                promptRoot.SetActive(visible);
            }
        }

        private void ForceHideImmediate()
        {
            _isVisible = false;
            if (promptRoot != null && promptRoot.activeSelf)
            {
                promptRoot.SetActive(false);
            }
        }

        private void UpdateBillboard()
        {
            if (promptRoot == null) return;
            if (_cachedCamera == null) _cachedCamera = UnityEngine.Camera.main;
            if (_cachedCamera == null) return;

            Transform camTf = _cachedCamera.transform;
            promptRoot.transform.rotation = Quaternion.LookRotation(camTf.forward, Vector3.up);
        }

        /// <summary>
        /// Allows automated tests or external callers to force a device visual refresh cleanly.
        /// </summary>
        public void SetDeviceOverrideForTesting(bool useGamepad)
        {
            _usingGamepad = useGamepad;
            ApplyDeviceVisual(useGamepad);
        }
    }
}
