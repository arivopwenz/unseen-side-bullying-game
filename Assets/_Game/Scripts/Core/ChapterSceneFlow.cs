using UnityEngine;
using UnityEngine.SceneManagement;
using BullyingGame.UI;

namespace BullyingGame.Core
{
    public static class ChapterSceneFlow
    {
        internal const string LevelOneSceneName = "Level01";
        internal const string LevelThreeOpening = "Cutscene Pulang sekolah";
        internal const string MemetHouse = "Level03 MemetHouse";
        private static AsyncOperation pending;
        private static string destination;
        private static Scene freshLevelOneScene;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ClearLevelOneStart()
        {
            SceneManager.sceneLoaded -= MarkFreshLevelOneScene;
            freshLevelOneScene = default;
        }

        internal static bool PlayLevelOneFromBeginning()
        {
            if (!Load(LevelOneSceneName)) return false;

            SceneManager.sceneLoaded -= MarkFreshLevelOneScene;
            SceneManager.sceneLoaded += MarkFreshLevelOneScene;
            return true;
        }

        private static void MarkFreshLevelOneScene(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single) return;

            SceneManager.sceneLoaded -= MarkFreshLevelOneScene;
            freshLevelOneScene = scene.name == LevelOneSceneName ? scene : default;
        }

        internal static bool ConsumeFreshLevelOneStart(Scene scene)
        {
            if (!freshLevelOneScene.IsValid() || scene != freshLevelOneScene) return false;

            freshLevelOneScene = default;
            return true;
        }

        // Older campaign saves and chapter assets still refer to the logical chapter name.
        private static string Resolve(string sceneName) => sceneName switch
        {
            "Level02" => LevelOne.LibraryStoryScenes.TrialScene,
            "Level03" => LevelThreeOpening,
            "Level04" => Events.Level04SchoolDirector.SceneName,
            _ => sceneName
        };

        public static bool CanLoad(string sceneName) => !string.IsNullOrWhiteSpace(sceneName) &&
            Application.CanStreamedLevelBeLoaded(Resolve(sceneName));

        public static bool Load(string sceneName)
        {
            sceneName = Resolve(sceneName);
            if (!CanLoad(sceneName))
            {
                Debug.LogError("Chapter scene is missing from Build Settings: " + sceneName);
                return false;
            }

            var loadingScreen = LoadingScreenController.EnsureInstance();
            if (loadingScreen != null)
            {
                if (loadingScreen.IsLoading) return destination == sceneName;
                destination = sceneName;
                return loadingScreen.LoadScene(sceneName);
            }

            if (pending != null && !pending.isDone) return destination == sceneName;
            Time.timeScale = 1f;
            GameStateManager.Instance?.SetState(GameState.Loading);
            destination = sceneName;
            pending = SceneManager.LoadSceneAsync(sceneName);
            return pending != null;
        }
    }
}
