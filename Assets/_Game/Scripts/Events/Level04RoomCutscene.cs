using BullyingGame.Core;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;

namespace BullyingGame.Events
{
    internal sealed class Level04RoomCutscene : MonoBehaviour
    {
        internal const string SceneName = "Cutscene Level04_RuangBK";
        private PlayableDirector director;
        internal static bool EntryCovered { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            EntryCovered = false;
            SceneManager.sceneLoaded -= Connect;
            SceneManager.sceneLoaded += Connect;
        }

        private static void Connect(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != SceneName) return;
            foreach (var root in scene.GetRootGameObjects())
            foreach (var candidate in root.GetComponentsInChildren<PlayableDirector>())
            {
                if (!candidate.isActiveAndEnabled || candidate.playableAsset == null ||
                    candidate.playableAsset.name != "Ruang BK") continue;
                var flow = candidate.gameObject.AddComponent<Level04RoomCutscene>();
                flow.director = candidate;
                return;
            }
            Debug.LogError("The Ruang BK playable director could not be found in " + scene.path);
        }

        private System.Collections.IEnumerator Start()
        {
            GameStateManager.Instance?.SetState(GameState.Cinematic);
            director.extrapolationMode = DirectorWrapMode.None;
            director.stopped += Finish;
            if (director.state != PlayState.Playing) director.Play();
            if (EntryCovered)
            {
                director.Pause();
                director.time = 0d;
                director.Evaluate();
                yield return new WaitUntil(() => !EntryCovered);
                director.Resume();
            }
        }

        private void Finish(PlayableDirector completed)
        {
            if (isActiveAndEnabled && gameObject.scene.isLoaded &&
                SceneManager.GetActiveScene() == gameObject.scene)
                ChapterSceneFlow.Load(Level04BKDirector.SceneName);
        }

        private void OnDisable()
        {
            if (director != null) director.stopped -= Finish;
        }
    }
}
