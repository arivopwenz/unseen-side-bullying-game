using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;

namespace BullyingGame.Audio
{
    [RequireComponent(typeof(AudioSource))]
    [DisallowMultipleComponent]
    public sealed class CutsceneMusic : MonoBehaviour
    {
        [Header("Cutscene playback")]
        [SerializeField] private PlayableDirector director;
        [SerializeField] private string continuationScene;
        [SerializeField, Min(0f)] private float standaloneStartTime;
        [SerializeField, Min(0f)] private float fadeInSeconds;
        [SerializeField, Min(0f)] private float fadeOutSeconds;

        private static CutsceneMusic current;
        private AudioSource source;
        private double startDspTime;
        private float baseVolume;

        private void Start()
        {
            source = GetComponent<AudioSource>();
            if (source.clip == null)
                return;

            if (current != null)
            {
                if (current.continuationScene == gameObject.scene.name &&
                    current.source.clip == source.clip && current.source.isPlaying)
                {
                    current.director = director;
                    current.continuationScene = continuationScene;
                    current.fadeOutSeconds = fadeOutSeconds;
                    Destroy(gameObject);
                    return;
                }

                current.StopPlayback();
            }

            current = this;
            DontDestroyOnLoad(gameObject);
            SceneManager.sceneLoaded += OnSceneLoaded;
            baseVolume = source.volume;
            startDspTime = AudioSettings.dspTime;
            source.volume = fadeInSeconds > 0f ? 0f : baseVolume;
            source.timeSamples = Mathf.Clamp(
                Mathf.RoundToInt(standaloneStartTime * source.clip.frequency), 0, source.clip.samples - 1);
            source.Play();
        }

        private void Update()
        {
            if (current != this)
                return;

            float gain = fadeInSeconds > 0f
                ? Mathf.Clamp01((float)(AudioSettings.dspTime - startDspTime) / fadeInSeconds)
                : 1f;

            if (fadeOutSeconds > 0f && director != null)
            {
                // A stopped director can reset its time. Keep the last gain through the scene load.
                if (director.state != PlayState.Playing)
                    return;
                gain *= Mathf.Clamp01((float)(director.duration - director.time) / fadeOutSeconds);
            }

            source.volume = baseVolume * gain;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Single && scene.name != continuationScene)
                StopPlayback();
        }

        private void StopPlayback()
        {
            source.Stop();
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (current == this)
                current = null;
        }
    }
}
