using UnityEngine;
using UnityEngine.InputSystem;

namespace BullyingGame.Interaction
{
    [RequireComponent(typeof(InteractionDetector))]
    public class PlayerInteraction : MonoBehaviour
    {
        private InteractionDetector detector;
        private GameInputActions inputActions;

        private void Awake()
        {
            detector = GetComponent<InteractionDetector>();
            EnsureInputActions();
        }

        private void OnEnable()
        {
            EnsureInputActions();
            inputActions.Movement.Interact.performed += OnInteractPressed;
            inputActions.Movement.Interact.Enable();
            inputActions.Dialogue.Advance.performed += OnInteractPressed;
            inputActions.Dialogue.Enable();
        }

        private void OnDisable()
        {
            if (inputActions != null)
            {
                inputActions.Movement.Interact.performed -= OnInteractPressed;
                inputActions.Movement.Interact.Disable();
                inputActions.Dialogue.Advance.performed -= OnInteractPressed;
                inputActions.Dialogue.Disable();
            }
        }

        private void EnsureInputActions()
        {
            if (inputActions == null)
            {
                inputActions = new GameInputActions();
            }
        }

        private void OnDestroy()
        {
            inputActions?.Dispose();
            inputActions = null;
        }

        public static bool CanUseInteraction()
        {
            if (BullyingGame.Core.GameStateManager.Instance != null &&
                BullyingGame.Core.GameStateManager.Instance.CurrentState != BullyingGame.Core.GameState.Playing)
                return false;
            return BullyingGame.Dialogue.DialogueManager.Instance == null ||
                !BullyingGame.Dialogue.DialogueManager.Instance.IsDialogueActive;
        }

        private void OnInteractPressed(InputAction.CallbackContext context)
        {
            if (!CanUseInteraction()) return;
            var target = GetInteractionTarget();
            if (target == null || !target.CanInteract()) return;
            bool talk = context.action == inputActions.Dialogue.Advance;
            if (talk == StoryInput.IsConversation(target)) target.Interact(gameObject);
        }

        public SwingDoor FindNearbyDoor() => detector.FindNearbyDoor();

        private IInteractable GetInteractionTarget()
        {
            var chapterPoint = detector.VisibleChapterPoint;
            if (chapterPoint != null && chapterPoint.CanInteract()) return chapterPoint;
            var target = detector.CurrentInteractable;
            return target == null || target is SwingDoor ? FindNearbyDoor() : target;
        }

        /// <summary>
        /// Kept as a no-op for backward compatibility with existing callers;
        /// door visual prompts are now handled by InteractionPrompt.cs.
        /// </summary>
        public void ShowDoorPrompt(SwingDoor door, string binding) { }
    }
}
