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
        [SerializeField] private AudioClip footstepClip;
        [SerializeField, Range(0f, 1f)] private float volume = 0.65f;
        [SerializeField, Min(0f)] private float startOffset = 0.24f;
        [SerializeField, Min(0.1f)] private float referenceRunSpeed = 6f;

        private PlayerMovement movement;
        private CharacterController controller;
        private AudioSource source;

        private void Awake()
        {
            movement = GetComponent<PlayerMovement>();
            controller = GetComponent<CharacterController>();
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            source.clip = footstepClip;
            source.volume = volume;
        }

        private void LateUpdate()
        {
            bool playing = GameStateManager.Instance == null ||
                GameStateManager.Instance.CurrentState == GameState.Playing;
            float speed = controller.enabled
                ? Vector3.ProjectOnPlane(controller.velocity, Vector3.up).magnitude
                : 0f;

            if (!playing || !movement.isActiveAndEnabled || !controller.enabled ||
                !controller.isGrounded || speed < 0.15f || footstepClip == null)
            {
                source.Stop();
                return;
            }

            source.pitch = Mathf.Clamp(speed / referenceRunSpeed, 0.72f, 1.15f);
            if (!source.isPlaying)
            {
                source.time = Mathf.Clamp(startOffset, 0f, Mathf.Max(0f, footstepClip.length - 0.01f));
                source.Play();
            }
        }

        private void OnDisable()
        {
            if (source != null) source.Stop();
        }
    }
}
