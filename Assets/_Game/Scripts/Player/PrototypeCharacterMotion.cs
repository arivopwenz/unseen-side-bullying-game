using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Animations.Rigging;
using BullyingGame.Core;
using BullyingGame.Audio;

namespace BullyingGame.Player
{
    [RequireComponent(typeof(Animator))]
    public class PrototypeCharacterMotion : MonoBehaviour
    {
        [Header("Rig")]
        [SerializeField] private MultiAimConstraint headAim;
        [SerializeField] private TwoBoneIKConstraint handIK;
        [Header("Footsteps")]
        [SerializeField] private bool emitFootsteps;
        [SerializeField] private AudioClip footstepClip;
        private Animator animator;
        private NavMeshAgent agent;
        private CharacterController controller;
        private PlayerMovement movement;
        private PlayerFootstepAudio playerFootsteps;
        private float stepAt;
        private static readonly int Speed = Animator.StringToHash("Speed");
        private void Awake()
        {
            animator = GetComponent<Animator>();
            agent = GetComponentInParent<NavMeshAgent>();
            controller = GetComponentInParent<CharacterController>();
            if (controller != null) movement = controller.GetComponent<PlayerMovement>();
        }
        private void Update()
        {
            // CharacterController keeps its last velocity while dialogue disables movement.
            // Keep the zero set by PlayerMovement.OnDisable and leave the rig active.
            bool navigating = agent != null && agent.enabled && agent.isOnNavMesh;
            float speed = 0f;
            if (navigating || movement == null || movement.isActiveAndEnabled)
            {
                if (navigating) speed = agent.velocity.magnitude;
                else if (controller != null && controller.enabled)
                    speed = Vector3.ProjectOnPlane(controller.velocity, Vector3.up).magnitude;
                animator.SetFloat(Speed, speed, .12f, Time.deltaTime);
            }
            var state = GameStateManager.Instance != null ? GameStateManager.Instance.CurrentState : GameState.Playing;
            float look = state == GameState.Dialogue || state == GameState.Cinematic || state == GameState.QTE ? .65f : .12f;
            if (headAim != null) headAim.weight = Mathf.Lerp(headAim.weight, look, 1f - Mathf.Exp(-5 * Time.deltaTime));
            if (handIK != null) handIK.weight = Mathf.Lerp(handIK.weight, state == GameState.QTE ? .6f : 0, 1f - Mathf.Exp(-5 * Time.deltaTime));
            if (emitFootsteps && speed > .3f && Time.time > stepAt)
            {
                stepAt = Time.time + .42f;
                // Gameplay footsteps are handled by the player component when present.
                if (playerFootsteps == null) playerFootsteps = GetComponentInParent<PlayerFootstepAudio>();
                if (playerFootsteps == null || !playerFootsteps.HandlesGameplay)
                    AudioManager.Instance?.PlaySFX(footstepClip, .1f);
            }
        }
    }
}
