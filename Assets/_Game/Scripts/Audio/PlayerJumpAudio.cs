using BullyingGame.Player;
using UnityEngine;

namespace BullyingGame.Audio
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerMovement))]
    public class PlayerJumpAudio : MonoBehaviour
    {
        [Header("Jump SFX")]
        [SerializeField] private AudioClip jumpClip;
        [SerializeField, Range(0f, 1f)] private float volume = 0.8f;

        private PlayerMovement movement;
        private AudioSource source;

        private void Awake()
        {
            movement = GetComponent<PlayerMovement>();
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0f;
        }

        private void OnEnable()
        {
            movement.Jumped += PlayJump;
        }

        private void OnDisable()
        {
            movement.Jumped -= PlayJump;
            source.Stop();
        }

        private void PlayJump()
        {
            if (jumpClip != null)
            {
                source.PlayOneShot(jumpClip, volume);
            }
        }
    }
}
