using UnityEngine;

namespace BullyingGame.Events
{
    // Recorded lines of Chapter 3, loaded from Resources/Voice. One line at a time, held while the game is paused.
    internal sealed class Level03Voice : MonoBehaviour
    {
        private AudioSource source;
        private bool paused;

        internal static Level03Voice Attach(GameObject owner) =>
            owner.TryGetComponent<Level03Voice>(out var voice) ? voice : owner.AddComponent<Level03Voice>();

        private void Awake()
        {
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
        }

        /// <summary>Returns the length of the recording, or 0 when the line has none.</summary>
        internal float Play(string recording)
        {
            Stop();
            source.clip = Resources.Load<AudioClip>("Voice/" + recording);
            if (!source.clip) return 0f;
            source.Play();
            return source.clip.length;
        }

        internal void Stop()
        {
            source.Stop();
            source.clip = null;
            paused = false;
        }

        private void Update()
        {
            bool pause = Time.timeScale == 0f;
            if (pause == paused) return;
            paused = pause;
            if (pause) source.Pause();
            else source.UnPause();
        }
    }
}
