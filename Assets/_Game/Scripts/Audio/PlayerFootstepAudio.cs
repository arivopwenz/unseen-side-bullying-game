using BullyingGame.Core;
using BullyingGame.Player;
using UnityEngine;

namespace BullyingGame.Audio
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerMovement), typeof(CharacterController))]
    public class PlayerFootstepAudio : MonoBehaviour
    {
        [Header("Movement SFX")]
        [SerializeField, Range(0f, 1f)] private float volume = 0.65f;
        private const float WalkStride = 1.68f;
        private const float RunStride = 1.86f;
        private static AudioClip[] steps;

        private PlayerMovement movement;
        private CharacterController controller;
        private AudioSource source;
        private PlayerInputHandler input;
        private bool stepping;
        private float distanceToStep;
        private int nextClip;
        internal bool HandlesGameplay => isActiveAndEnabled && (input == null || input.isActiveAndEnabled);

        private void Awake()
        {
            movement = GetComponent<PlayerMovement>();
            controller = GetComponent<CharacterController>();
            input = GetComponent<PlayerInputHandler>();
            steps ??= Resources.LoadAll<AudioClip>("SFX/PlayerSteps");
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
        }

        private void LateUpdate()
        {
            bool playing = GameStateManager.Instance == null ||
                GameStateManager.Instance.CurrentState == GameState.Playing;
            float speed = controller.enabled
                ? Vector3.ProjectOnPlane(controller.velocity, Vector3.up).magnitude
                : 0f;

            if (!playing || Time.deltaTime <= 0f || !movement.isActiveAndEnabled || !HandlesGameplay)
            {
                source.Stop();
                stepping = false;
                return;
            }
            if (!controller.isGrounded || speed < 0.15f || steps.Length == 0)
            {
                stepping = false;
                return;
            }

            distanceToStep -= speed * Time.deltaTime;
            if (!stepping || distanceToStep <= 0f)
            {
                bool running = movement.IsSprinting;
                source.pitch = (running ? 1.03f : .94f) + (nextClip % 2 == 0 ? -.025f : .025f);
                source.PlayOneShot(steps[nextClip], volume * (running ? 1f : .87f));
                nextClip = (nextClip + 1) % steps.Length;
                distanceToStep = running ? RunStride : WalkStride;
                stepping = true;
            }
        }

        private void OnDisable()
        {
            if (source != null) source.Stop();
            stepping = false;
        }
    }
}
