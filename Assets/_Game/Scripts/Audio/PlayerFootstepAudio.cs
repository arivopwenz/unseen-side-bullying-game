using BullyingGame.Core;
using BullyingGame.Player;
using UnityEngine;

namespace BullyingGame.Audio
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterController))]
    public class PlayerFootstepAudio : MonoBehaviour
    {
        [Header("Movement SFX")]
        [SerializeField, Range(0f, 1f)] private float volume = 0.65f;
        // The shoe impact in PlayerSteps follows the start of the recording.
        private const float ImpactDelay = .045f;
        private const float HumanoidContact = .31f;
        private const float PrototypeContact = .25f;
        private AudioClip[] steps;
        private float impactDelay = ImpactDelay;

        private PlayerMovement movement;
        private Animator walkAnimator;
        private CharacterController controller;
        private AudioSource source;
        private PlayerInputHandler input;
        private int lastState;
        private int lastStep;
        private bool tracking;
        private float fallbackDistance;
        private float bufferTime;
        private int nextClip;
        internal bool HandlesGameplay => isActiveAndEnabled &&
            (walkAnimator || (movement && movement.isActiveAndEnabled && (input == null || input.isActiveAndEnabled)));

        // Memet is moved directly by the home controller, without PlayerMovement.
        internal void UseWalkingAnimator(Animator animator)
        {
            walkAnimator = animator;
            var indoor = Resources.LoadAll<AudioClip>("SFX/MemetHomeSteps");
            if (indoor.Length == 0) return;
            steps = indoor;
            impactDelay = .012f;
        }

        private void Awake()
        {
            movement = GetComponent<PlayerMovement>();
            controller = GetComponent<CharacterController>();
            input = GetComponent<PlayerInputHandler>();
            steps = Resources.LoadAll<AudioClip>("SFX/PlayerSteps");
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            AudioSettings.GetDSPBufferSize(out int samples, out _);
            bufferTime = samples / (float)AudioSettings.outputSampleRate;
        }

        private void LateUpdate()
        {
            bool playing = GameStateManager.Instance == null ||
                GameStateManager.Instance.CurrentState == GameState.Playing;
            if (!playing || Time.deltaTime <= 0f || !HandlesGameplay || !controller.enabled)
            {
                if (source.isPlaying) source.Stop();
                ResetCadence();
                return;
            }

            float speed = Vector3.ProjectOnPlane(controller.velocity, Vector3.up).magnitude;
            if (!controller.isGrounded || speed < (walkAnimator ? .28f : .15f) || steps.Length == 0)
            {
                ResetCadence();
                return;
            }

            bool running = !walkAnimator && movement.IsSprinting;
            float pitch = walkAnimator ? 1f + (nextClip % 2 == 0 ? -.012f : .012f)
                : (running ? 1.03f : .94f) + (nextClip % 2 == 0 ? -.025f : .025f);
            if (!StepDue(walkAnimator ? walkAnimator : movement.MovementAnimator, speed, pitch, running)) return;

            source.pitch = pitch;
            float gain = walkAnimator ? Mathf.Lerp(.38f, .66f, Mathf.InverseLerp(.28f, 2.1f, speed))
                : running ? 1f : .87f;
            source.PlayOneShot(steps[nextClip], volume * gain);
            nextClip = (nextClip + 1) % steps.Length;
        }

        private bool StepDue(Animator animator, float speed, float pitch, bool running)
        {
            if (!animator || !animator.isActiveAndEnabled || !animator.runtimeAnimatorController ||
                !animator.isInitialized)
            {
                tracking = false;
                float stride = running ? 1.86f : 1.68f;
                fallbackDistance += speed * Time.deltaTime;
                if (fallbackDistance < stride) return false;
                fallbackDistance %= stride;
                return true;
            }

            fallbackDistance = 0f;
            var state = animator.GetCurrentAnimatorStateInfo(0);
            if (!state.loop || state.length <= 0f || animator.speed <= 0f || animator.IsInTransition(0))
            {
                tracking = false;
                return false;
            }

            // Both feet plant half a cycle apart. Use the blended cycle length so
            // the impact stays in phase as the character accelerates or slows.
            float contact = animator.isHuman ? HumanoidContact : PrototypeContact;
            float lead = (impactDelay / pitch + bufferTime) * animator.speed / state.length;
            int step = Mathf.FloorToInt((state.normalizedTime + lead - contact) * 2f);
            bool due = tracking && lastState == state.fullPathHash && step > lastStep;
            lastState = state.fullPathHash;
            lastStep = step;
            tracking = true;
            return due;
        }

        private void ResetCadence()
        {
            tracking = false;
            fallbackDistance = 0f;
        }

        private void OnDisable()
        {
            if (source != null) source.Stop();
            ResetCadence();
        }
    }
}
