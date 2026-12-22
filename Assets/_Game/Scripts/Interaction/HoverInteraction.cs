using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Scripting.APIUpdating;
using UnityEngine.UI;
using BullyingGame.Core;
using BullyingGame.Player;
using BullyingGame.UI;

namespace BullyingGame.Interaction
{
    /// <summary>
    /// Reusable proximity hover interaction component for NPCs, doors, and interactive objects.
    /// Displays an existing World Space Canvas/UI hover icon with either the Keyboard (E) or Gamepad (A/X)
    /// sprite when Aji is within range and gameplay allows interaction.
    /// On SwingDoor objects (e.g. daun-pintu), automatically positions the hover icon cleanly beside
    /// the door leaf on the player's side and normalizes canvas scale against large FBX parent scales.
    /// </summary>
    [MovedFrom(true, "BullyingGame.Interaction", null, "InteractionPrompt")]
    public class HoverInteraction : MonoBehaviour
    {
        [Header("UI References")]
        [Tooltip("Root UI/Canvas GameObject to show or hide. Must NOT be the same GameObject as this component.")]
        [SerializeField] private GameObject promptRoot;

        [Tooltip("Single UI Image whose sprite switches between keyboardSprite (E) and gamepadSprite (A/X).")]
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

        [Tooltip("Distance in Unity units within which the hover prompt becomes visible.")]
        [SerializeField, Min(0f)] private float interactionDistance = 2.0f;

        [Tooltip("If an IInteractable component exists on this object, require CanInteract() to be true.")]
        [SerializeField] private bool checkInteractableInterface = true;

        [Header("Display & Hover Motion")]
        [Tooltip("Billboard rotation toward Main Camera for World Space canvases.")]
        [SerializeField] private bool faceCamera = true;

        [Tooltip("Adds a gentle vertical floating bob to the hover icon.")]
        [SerializeField] private bool enableHoverBob = true;

        [SerializeField, Min(0f)] private float hoverAmplitude = 0.06f;
        [SerializeField, Min(0f)] private float hoverSpeed = 3.2f;

        [Header("Door Side Placement (daun-pintu)")]
        [Tooltip("When attached to a SwingDoor, positions the hover icon cleanly beside the door leaf on the player's side.")]
        [SerializeField] private bool placeBesideDoor = true;

        [Tooltip("Extra horizontal margin beyond the door leaf edge so the icon floats cleanly beside the door.")]
        [SerializeField, Min(0f)] private float doorSideMargin = 0.25f;

        [Tooltip("Vertical offset relative to the door mesh center (around handle/chest height).")]
        [SerializeField] private float doorHeightOffset = 0.0f;

        [Tooltip("Forward offset toward the player's side of the doorway so the icon never clips into the door or wall.")]
        [SerializeField, Min(0f)] private float doorPlayerSideOffset = 0.45f;

        [Tooltip("Target uniform world scale for the World Space InteractionCanvas on doors (fixes scaled FBX doors like 226x).")]
        [SerializeField, Min(0.0005f)] private float doorTargetWorldCanvasScale = 0.0045f;

        [Header("Optional Input")]
        [Tooltip("Optional PlayerInput reference if the scene uses PlayerInput control schemes.")]
        [SerializeField] private PlayerInput playerInput;

        public bool IsPromptVisible => _isVisible;
        public bool IsUsingGamepad => _usingGamepad;

        private ActiveInputDeviceTracker _deviceTracker;
        private IInteractable _interactable;
        private SwingDoor _swingDoor;
        private WorldStoryPrompt _storyPrompt;
        private InteractionDetector _chapterDetector;
        private Renderer _cachedDoorRenderer;
        private ControlTutorialController _tutorialController;
        private UnityEngine.Camera _cachedCamera;

        private Vector3 _basePromptLocalPos;
        private bool _hasCachedBaseLocalPos;
        private Vector3 _doorClosedCenter;
        private Vector3 _doorClosedWidthAxis;
        private float _doorHalfWidth;
        private bool _hasDoorGeometry;

        private bool _isVisible;
        private bool _usingGamepad;
        private bool _hasAppliedSprite;
        private bool _warnedMissingRoot;

        private void Awake()
        {
            _interactable = GetComponent<IInteractable>();
            _swingDoor = GetComponent<SwingDoor>();
            _cachedDoorRenderer = GetComponentInChildren<Renderer>();

            if (promptRoot == gameObject)
            {
                Debug.LogWarning($"[HoverInteraction] '{name}': promptRoot tidak boleh menunjuk ke GameObject yang sama dengan HoverInteraction.");
                promptRoot = null;
            }

            if (promptRoot != null)
            {
                _basePromptLocalPos = promptRoot.transform.localPosition;
                _hasCachedBaseLocalPos = true;
            }

            if (promptImage != null)
            {
                promptImage.preserveAspect = true;
                promptImage.raycastTarget = false;
            }

            CacheDoorGeometry();
            NormalizeDoorCanvasScaleIfNeeded();
            ForceHideImmediate();
        }

        private void OnEnable()
        {
            CacheSceneReferences();
            CacheDoorGeometry();
            NormalizeDoorCanvasScaleIfNeeded();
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
                    Debug.LogWarning($"[HoverInteraction] '{name}': promptRoot belum diisi di Inspector.");
                }
                return;
            }

            EvaluateProximity();

            if (_isVisible)
            {
                UpdateHoverPlacement();
                if (_storyPrompt != null) UpdateStoryPrompt();
                else if (faceCamera) UpdateBillboard();
            }
        }

        private void CacheDoorGeometry()
        {
            if (_swingDoor == null || _hasDoorGeometry) return;

            if (_cachedDoorRenderer == null) _cachedDoorRenderer = GetComponentInChildren<Renderer>();
            if (_cachedDoorRenderer != null)
            {
                Bounds b = _cachedDoorRenderer.bounds;
                _doorClosedCenter = b.center;
                if (b.size.x >= b.size.z)
                {
                    _doorClosedWidthAxis = Vector3.right;
                    _doorHalfWidth = b.extents.x;
                }
                else
                {
                    _doorClosedWidthAxis = Vector3.forward;
                    _doorHalfWidth = b.extents.z;
                }
                _hasDoorGeometry = true;
            }
            else
            {
                _doorClosedCenter = _swingDoor.DoorwayPosition + Vector3.up * 1.6f;
                _doorClosedWidthAxis = Vector3.right;
                _doorHalfWidth = 0.85f;
                _hasDoorGeometry = true;
            }
        }

        private void NormalizeDoorCanvasScaleIfNeeded()
        {
            if (_swingDoor == null || !placeBesideDoor || promptRoot == null) return;
            Transform parent = promptRoot.transform.parent;
            if (parent == null) return;

            Vector3 ps = parent.lossyScale;
            float sx = Mathf.Abs(ps.x) > 0.0001f ? doorTargetWorldCanvasScale / Mathf.Abs(ps.x) : doorTargetWorldCanvasScale;
            float sy = Mathf.Abs(ps.y) > 0.0001f ? doorTargetWorldCanvasScale / Mathf.Abs(ps.y) : doorTargetWorldCanvasScale;
            float sz = Mathf.Abs(ps.z) > 0.0001f ? doorTargetWorldCanvasScale / Mathf.Abs(ps.z) : doorTargetWorldCanvasScale;
            promptRoot.transform.localScale = new Vector3(sx, sy, sz);
        }

        private void UpdateHoverPlacement()
        {
            if (promptRoot == null) return;
            float bob = enableHoverBob ? Mathf.Sin(Time.unscaledTime * hoverSpeed) * hoverAmplitude : 0f;

            if (_swingDoor != null && placeBesideDoor)
            {
                CacheDoorGeometry();
                NormalizeDoorCanvasScaleIfNeeded();

                Vector3 widthAxis = _doorClosedWidthAxis;
                float halfWidth = _doorHalfWidth;
                Vector3 center = _doorClosedCenter;

                // Use live bounds if available so hover smoothly follows the door leaf edge
                if (_cachedDoorRenderer != null)
                {
                    Bounds b = _cachedDoorRenderer.bounds;
                    center = b.center;
                    if (b.size.x >= b.size.z)
                    {
                        widthAxis = Vector3.right;
                        halfWidth = b.extents.x;
                    }
                    else
                    {
                        widthAxis = Vector3.forward;
                        halfWidth = b.extents.z;
                    }
                }

                // Normal perpendicular to the door leaf, pointing toward the player's side of the doorway
                Vector3 doorNormal = Vector3.Cross(Vector3.up, widthAxis).normalized;
                if (player != null)
                {
                    Vector3 toPlayer = player.position - center;
                    toPlayer.y = 0f;
                    if (toPlayer.sqrMagnitude > 0.0001f && Vector3.Dot(doorNormal, toPlayer) < 0f)
                        doorNormal = -doorNormal;
                }

                // Place horizontally beside the door leaf (on the camera-right side so it stays clear & readable)
                float sideSign = 1f;
                if (_cachedCamera == null) _cachedCamera = UnityEngine.Camera.main;
                if (_cachedCamera != null)
                {
                    Vector3 camRight = Vector3.ProjectOnPlane(_cachedCamera.transform.right, Vector3.up);
                    if (camRight.sqrMagnitude > 0.0001f)
                        sideSign = Vector3.Dot(widthAxis, camRight.normalized) >= 0f ? 1f : -1f;
                }

                Vector3 worldPos = center
                    + widthAxis * (sideSign * (halfWidth + doorSideMargin))
                    + doorNormal * doorPlayerSideOffset;
                worldPos.y = Mathf.Clamp(center.y + doorHeightOffset, 1.35f, 2.25f) + bob;

                promptRoot.transform.position = worldPos;
                return;
            }

            if (_hasCachedBaseLocalPos && enableHoverBob)
            {
                promptRoot.transform.localPosition = _basePromptLocalPos + Vector3.up * bob;
            }
        }

        private void CacheSceneReferences()
        {
            if (player == null)
            {
                PlayerMovement pm = FindAnyObjectByType<PlayerMovement>();
                if (pm != null)
                {
                    player = pm.transform;
                }
            }

            if (_tutorialController == null)
            {
                _tutorialController = FindAnyObjectByType<ControlTutorialController>(FindObjectsInactive.Include);
            }

            if (_interactable is Level03PartTwoPoint && player != null)
                _chapterDetector = player.GetComponent<InteractionDetector>();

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
            if (_deviceTracker != null && _deviceTracker.Device != null)
            {
                return _deviceTracker.Device is Gamepad;
            }

            if (playerInput != null && !string.IsNullOrEmpty(playerInput.currentControlScheme))
            {
                return playerInput.currentControlScheme.IndexOf("Gamepad", System.StringComparison.OrdinalIgnoreCase) >= 0;
            }

            return false;
        }

        private Sprite GamepadPrompt() => StoryInput.IsConversation(_interactable)
            ? Level03PresentationAssets.Load()?.GamepadTalkIcon : gamepadSprite;

        private void ApplyDeviceVisual(bool useGamepad)
        {
            _hasAppliedSprite = true;

            if (promptImage != null)
            {
                Sprite target = useGamepad ? GamepadPrompt() : keyboardSprite;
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
                    RefreshDeviceState(forceSpriteUpdate: !_hasAppliedSprite || _interactable is LevelOne.LevelOnePoint);
                    SetVisible(true);
                    UpdateHoverPlacement();
                    if (_storyPrompt != null) UpdateStoryPrompt();
                    else if (faceCamera) UpdateBillboard();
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
            diff.y = 0f;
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
            if (_interactable is Level03PartTwoPoint && !PlayerInteraction.CanUseInteraction())
                return false;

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
            if (_interactable is Level03PartTwoPoint or Level04TeacherPoint)
            {
                if (visible && _storyPrompt == null)
                {
                    _storyPrompt = Level03PresentationAssets.CreateWorldPrompt(transform);
                    if (_interactable is Level03PartTwoPoint) _storyPrompt.transform.localScale *= 1.2f;
                }
                else if (!visible && _storyPrompt != null)
                    _storyPrompt.Hide();
                if (_interactable is Level03PartTwoPoint point && _chapterDetector != null)
                    _chapterDetector.SetVisibleChapterPoint(point, visible);
                return;
            }
            if (promptRoot != null && promptRoot.activeSelf != visible)
            {
                promptRoot.SetActive(visible);
            }
        }

        private void ForceHideImmediate()
        {
            SetVisible(false);
            if (promptRoot != null && promptRoot.activeSelf)
            {
                promptRoot.SetActive(false);
            }
        }

        private void UpdateStoryPrompt()
        {
            Vector3 position = promptRoot.transform.position;
            float headClearance = _interactable switch
            {
                Level04TeacherPoint => .35f,
                Level03PartTwoPoint { Kind: Level03PartTwoPoint.Role.Raka or Level03PartTwoPoint.Role.Bima
                    or Level03PartTwoPoint.Role.Radit or Level03PartTwoPoint.Role.Fatimah } => .22f,
                _ => 0f
            };
            if (headClearance > 0f)
            {
                position += Vector3.up * headClearance;
                position += Vector3.ProjectOnPlane(player.position - transform.position, Vector3.up).normalized * .12f;
            }

            string key = _usingGamepad ? (StoryInput.IsConversation(_interactable) ? "A" : "X") : "E";
            _storyPrompt.Show(position, key, _interactable.GetPromptText(), true);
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
