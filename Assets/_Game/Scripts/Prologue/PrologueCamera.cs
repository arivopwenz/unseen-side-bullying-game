using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BullyingGame.Prologue
{
    [DefaultExecutionOrder(-100)]
    public sealed class PrologueCamera : MonoBehaviour
    {
        [SerializeField] private Transform player;
        [SerializeField] private float distance = 4.2f;
        [SerializeField] private float sensitivity = .12f;
        [SerializeField] private float gamepadSensitivity = 140f;
        [SerializeField] private CinemachineCamera gameplayCamera;
        private CinemachineCamera dialogueCamera;
        private CinemachineOrbitalFollow orbitalFollow;
        private CinemachineInputAxisController inputAxisController;
        private BullyingGame.UI.ControlTutorialController tutorialController;
        private bool wasOrbitAllowed;
        private float yaw;
        private float pitch = 15f;

        private void Awake()
        {
            if (gameplayCamera != null)
            {
                orbitalFollow = gameplayCamera.GetComponent<CinemachineOrbitalFollow>();
                inputAxisController = gameplayCamera.GetComponent<CinemachineInputAxisController>();
            }
            tutorialController = FindAnyObjectByType<BullyingGame.UI.ControlTutorialController>(FindObjectsInactive.Include);
        }

        private void Start()
        {
            if (player != null)
            {
                yaw = player.eulerAngles.y;
                if (orbitalFollow != null)
                    orbitalFollow.HorizontalAxis.Value = yaw;
            }
        }

        internal void BeginDialogue(CinemachineCamera shot)
        {
            if (gameplayCamera == null || shot == null) return;
            if (dialogueCamera != null) dialogueCamera.Priority = -10;
            dialogueCamera = shot;
            shot.Priority = 100;
        }

        internal void EndDialogue(CinemachineCamera shot)
        {
            if (shot == null) return;
            shot.Priority = -10;
            if (dialogueCamera == shot) dialogueCamera = null;
        }

        private void LateUpdate()
        {
            if (player == null) return;
            bool playing = BullyingGame.Core.GameStateManager.Instance == null ||
                BullyingGame.Core.GameStateManager.Instance.CurrentState == BullyingGame.Core.GameState.Playing;
            bool tutorialOpen = tutorialController != null &&
                (tutorialController.IsGuidedPopupOpen || tutorialController.IsReferenceOpen);
            bool canOrbit = playing && dialogueCamera == null && !tutorialOpen && Time.timeScale > 0f;

            // When CM Gameplay uses Level01's Cinemachine 3 OrbitalFollow + InputAxisController rig,
            // let Cinemachine drive camera movement & damping cleanly while gating input by gameplay state.
            if (orbitalFollow != null)
            {
                if (canOrbit && !wasOrbitAllowed && Cursor.lockState != CursorLockMode.Locked)
                {
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                }
                wasOrbitAllowed = canOrbit;

                if (inputAxisController != null && inputAxisController.enabled != canOrbit)
                    inputAxisController.enabled = canOrbit;
                return;
            }

            if (canOrbit && Cursor.lockState == CursorLockMode.Locked)
            {
                float look = BullyingGame.UI.StorySettings.LookMultiplier;
                float vertical = BullyingGame.UI.StorySettings.InvertLookY ? -1f : 1f;
                if (Mouse.current != null)
                {
                    Vector2 delta = Mouse.current.delta.ReadValue() * (sensitivity * look);
                    yaw += delta.x;
                    pitch = Mathf.Clamp(pitch - delta.y * vertical, -15f, 48f);
                }
                if (Gamepad.current != null)
                {
                    Vector2 stick = Gamepad.current.rightStick.ReadValue();
                    if (stick.sqrMagnitude > 0.02f)
                    {
                        float gain = gamepadSensitivity * look * Time.deltaTime;
                        yaw += stick.x * gain;
                        pitch = Mathf.Clamp(pitch - stick.y * gain * vertical, -15f, 48f);
                    }
                }
            }
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0);
            Vector3 focus = player.position + Vector3.up * 1.55f;
            Vector3 backwards = rotation * Vector3.back;
            float clearance = distance;
            foreach (var hit in Physics.SphereCastAll(focus, .17f, backwards, distance, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.distance <= 0 || hit.transform.IsChildOf(player)) continue;
                clearance = Mathf.Min(clearance, Mathf.Max(.25f, hit.distance - .15f));
            }
            Transform rig = gameplayCamera != null ? gameplayCamera.transform : transform;
            rig.SetPositionAndRotation(focus + backwards * clearance, rotation);
        }
    }
}
