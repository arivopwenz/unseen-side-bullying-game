using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;

namespace BullyingGame.Audio
{
    // Follow the director clock so skipping a Timeline also skips its music.
    internal sealed class CalmCutsceneMusic : MonoBehaviour
    {
        private PlayableDirector director;
        private AudioSource source;
        private float volume;
        private double start, end;
        private bool started;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            SceneManager.sceneLoaded -= Connect;
            SceneManager.sceneLoaded += Connect;
        }

        private static void Connect(Scene scene, LoadSceneMode mode)
        {
            var directors = new List<PlayableDirector>();
            foreach (var root in scene.GetRootGameObjects())
            {
                root.GetComponentsInChildren(true, directors);
                foreach (var timeline in directors)
                {
                    if (timeline.playableAsset == null) continue;
                    var cue = Cue(scene.name, timeline.playableAsset.name, timeline.duration);
                    if (cue.end <= cue.start) continue;
                    var music = timeline.gameObject.AddComponent<CalmCutsceneMusic>();
                    music.director = timeline;
                    music.start = cue.start;
                    music.end = cue.end;
                    timeline.played += music.Begin;
                    timeline.stopped += music.Stop;
                    music.enabled = false;
                    if (timeline.state == PlayState.Playing) music.Begin(timeline);
                }
            }
        }

        // Seconds on each Timeline. End before the first aggressive action or line.
        private static (double start, double end) Cue(string scene, string timeline, double duration) =>
            timeline switch
            {
                "MasukKelas" => (0, 20.92),
                "MasukKelas_Level01" => (0, 30),
                "Istirahat" when scene == "Cutscene perkenalan kelas" => (0, 11.45),
                "Istirahat" when scene == "Level01" => (0, duration),
                "Canteen" => (0, 15.6),
                "Cutscene BotolTimeline" => (0, 13.30),
                "Intro Bu Guru beri tugas" => (0, 25.82),
                "Cutscene Level02 Istirahat 2" => (0, 21.8),
                "Perpustakaan Membaca" => (0, 9.38),
                "Memet Pulang ke Rumah" => (82.49, duration),
                "Ruang BK - Satu Bangku" => (200.36, duration),
                // These two shots hold their last frame until the dialogue ends.
                "CS_L05-Q01" or "CS_L05-Q07" => (0, double.PositiveInfinity),
                _ => default
            };

        private void Begin(PlayableDirector timeline)
        {
            if (source == null)
            {
                var prefab = Resources.Load<AudioSource>("CalmCutsceneMusic");
                if (prefab == null) return;
                source = Instantiate(prefab, transform);
                volume = source.volume;
            }
            enabled = true;
        }

        private void Update()
        {
            double time = director.time;
            if (time >= end || time < start)
            {
                if (started) Stop(director);
                return;
            }

            bool heldDialogue = double.IsPositiveInfinity(end);
            if (Time.timeScale == 0f || (!heldDialogue && director.state != PlayState.Playing))
            {
                if (source.isPlaying) source.Pause();
                return;
            }

            float fadeIn = Mathf.Clamp01((float)(time - start));
            float fadeOut = Mathf.Clamp01((float)(end - time) / 1.5f);
            source.volume = volume * fadeIn * fadeOut;
            if (!started)
            {
                source.Play();
                started = true;
            }
            else if (!source.isPlaying) source.UnPause();
        }

        private void Stop(PlayableDirector timeline)
        {
            if (source != null) source.Stop();
            started = false;
            enabled = false;
        }

        private void OnDestroy()
        {
            if (director == null) return;
            director.played -= Begin;
            director.stopped -= Stop;
            if (source != null) Destroy(source.gameObject);
        }
    }
}
