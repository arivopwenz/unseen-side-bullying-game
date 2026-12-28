using BullyingGame.Interaction;
using BullyingGame.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BullyingGame
{
    // Conversation and object actions share E on keyboard, but have distinct gamepad bindings.
    internal static class StoryInput
    {
        private static GameInputActions actions;
        private static ActiveInputDeviceTracker devices;
        internal static InputAction Talk => actions.Dialogue.Advance;
        internal static InputAction Interact => actions.Movement.Interact;
        internal static bool TalkPressed => Talk.WasPressedThisFrame();
        internal static bool InteractPressed => Interact.WasPressedThisFrame();
        internal static string TalkKey { get; private set; }
        internal static string InteractKey { get; private set; }
        internal static string JumpKey { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            Shutdown();
            actions = new GameInputActions();
            Talk.Enable();
            Interact.Enable();
            devices = new ActiveInputDeviceTracker();
            devices.Changed += RefreshLabels;
            RefreshLabels();
            Application.quitting += Shutdown;
        }

        private static void RefreshLabels()
        {
            TalkKey = InputPromptResolver.Label(Talk, devices.Device);
            InteractKey = InputPromptResolver.Label(Interact, devices.Device);
            JumpKey = InputPromptResolver.Label(actions.Movement.Jump, devices.Device);
        }

        private static void Shutdown()
        {
            Application.quitting -= Shutdown;
            devices?.Dispose();
            devices = null;
            actions?.Disable();
            actions?.Dispose();
            actions = null;
        }

        internal static bool IsConversation(IInteractable target) => target switch
        {
            Dialogue.NPCDialogueInteraction or NPC.BaseNPC or Prologue.PrologueDialogueActor
                or Level04TeacherPoint or Events.SupportZone => true,
            Level03PartTwoPoint point => point.Kind is Level03PartTwoPoint.Role.Raka
                or Level03PartTwoPoint.Role.Bima or Level03PartTwoPoint.Role.Radit
                or Level03PartTwoPoint.Role.Fatimah,
            LevelOne.LevelOnePoint point => point.Action == LevelOne.LevelOneAction.Ask,
            _ => false
        };
    }
}
