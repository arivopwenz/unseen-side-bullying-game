using BullyingGame.Core;
using BullyingGame.Campaign;
using BullyingGame.UI;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;

namespace BullyingGame.Events
{
    internal sealed class Level04RoomCutscene : MonoBehaviour
    {
        internal const string SceneName = "Cutscene Level04_RuangBK";
        internal const string EndingSceneName = "Cutscene Level04_RuangBK Ending";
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
            if (mode != LoadSceneMode.Single || (scene.name != SceneName && scene.name != EndingSceneName)) return;
            string timeline = scene.name == EndingSceneName ? "Ruang BK - Satu Bangku" : "Ruang BK";
            foreach (var root in scene.GetRootGameObjects())
            foreach (var candidate in root.GetComponentsInChildren<PlayableDirector>())
            {
                if (!candidate.isActiveAndEnabled || candidate.playableAsset == null ||
                    candidate.playableAsset.name != timeline) continue;
                var flow = candidate.gameObject.AddComponent<Level04RoomCutscene>();
                flow.director = candidate;
                return;
            }
            Debug.LogError("Timeline " + timeline + " tidak ditemukan di " + scene.path);
            new GameObject("BK transition").AddComponent<Level04RoomCutscene>();
        }

        private System.Collections.IEnumerator Start()
        {
            GameStateManager.Instance?.SetState(GameState.Cinematic);
            bool available = director && director.duration > 0 && !double.IsInfinity(director.duration);
            if (available)
            {
                if (director.state == PlayState.Playing) director.Pause();
                director.timeUpdateMode = DirectorUpdateMode.GameTime;
                director.extrapolationMode = DirectorWrapMode.Hold;
                director.time = 0d;
                director.Evaluate();
            }
            while (EntryCovered || (LoadingScreenController.Instance && LoadingScreenController.Instance.IsLoading))
                yield return null;
            if (available)
            {
                director.Play();
                // Hold the last pose during the transition. Pausing is not a scene change.
                while (director && director.playableGraph.IsValid() && director.time < director.duration - .001)
                    yield return null;
            }
            if (SceneManager.GetActiveScene() != gameObject.scene) yield break;
            if (gameObject.scene.name == EndingSceneName)
                ChapterClosingTransition.Play("Chapter 04 selesai", () => ChapterSceneFlow.Load("Level05"), ReturnToMenu,
                    saveForMenu: CampaignCheckpoint.AcceptChapterFour);
            else if (!ChapterSceneFlow.Load(Level04BKDirector.SceneName)) ReturnToMenu();
        }

        private static void ReturnToMenu() => ChapterSceneFlow.Load("01_MainMenu");
    }
}
