using BullyingGame.Campaign;
using BullyingGame.LevelOne;
using UnityEngine;
using UnityEngine.SceneManagement;
using BullyingGame.UI;

namespace BullyingGame.Core
{
    public static class ChapterSceneFlow
    {
        internal const string LevelOneSceneName = "Level01";
        internal const string PrologueSceneName = "Prologue";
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

        // A chapter card is a fresh start unless the player explicitly chooses a live checkpoint.
        internal static string ResumeScene(CampaignProgress data, string selected)
        {
            if (selected == PrologueSceneName)
                return string.IsNullOrEmpty(data.prologuePart) ? null : data.prologuePart;

            bool Has(string id) => System.Array.IndexOf(data.completedStepIds, id) >= 0;
            switch (data.activeChapter)
            {
                case 1 when selected == LevelOneSceneName:
                    return !Has("L01/report") && LevelOneCheckpoint.CanResumeDayTwo() ? LevelOneSceneName : null;
                case 2 when selected == LibraryStoryScenes.OpeningScene || selected == LibraryStoryScenes.TrialScene:
                    if (data.libraryOpeningPending || Has("L02/report")) return null;
                    var library = LevelOneCheckpoint.LoadLibraryTrial(int.MaxValue);
                    if (library.libraryChapterComplete) return "Level02_bagian2";
                    return library.libraryOpeningSeen || library.hasLibraryCheckpoint ? LibraryStoryScenes.TrialScene : null;
                case 3 when selected == LevelThreeOpening:
                    return Has(CampaignCheckpoint.ChapterThreePartOne) ? Events.Level03PartTwoDirector.SceneName : null;
                case 4 when selected == Events.Level04SchoolDirector.SceneName:
                    if (Has(CampaignCheckpoint.ChapterFourConversation)) return Events.Level04RoomCutscene.EndingSceneName;
                    return Has(CampaignCheckpoint.ChapterFourOffice) ? Events.Level04RoomCutscene.SceneName : null;
                case 5 when selected == "Level05":
                    var epilogue = System.Array.Find(data.chapters, p => p.chapter == 5);
                    return !data.complete && epilogue != null && !string.IsNullOrEmpty(epilogue.stepId)
                        && !Has(epilogue.stepId) ? selected : null;
                default:
                    return null;
            }
        }

        internal static bool StartChapter(string scene)
        {
            if (LoadingScreenController.Instance && LoadingScreenController.Instance.IsLoading) return false;
            if (scene == PrologueSceneName) return CanLoad(scene) && CampaignCheckpoint.SetProloguePart("") && Load(scene);
            if (scene == LevelOneSceneName) return PlayLevelOneFromBeginning();
            if (scene == LibraryStoryScenes.OpeningScene || scene == LibraryStoryScenes.TrialScene)
                return LibraryStoryScenes.PlayFromBeginning();

            int chapter = scene switch
            {
                LevelThreeOpening => 3,
                Events.Level04SchoolDirector.SceneName => 4,
                "Level05" => 5,
                _ => 0
            };
            if (chapter != 0 && (!CanLoad(scene) || !CampaignCheckpoint.BeginChapter(chapter))) return false;
            if (chapter == 3 || chapter == 4) Events.Level03PhoneExchange.Clear();
            return Load(scene);
        }

        // Prologue cutscenes share one scene, so their checkpoint names the sequence instead.
        internal static bool Resume(string checkpoint) =>
            System.Enum.TryParse(checkpoint, out Prologue.PrologueCinematics.Sequence sequence) &&
            sequence != Prologue.PrologueCinematics.Sequence.None
                ? Prologue.PrologueCinematics.Load(sequence)
                : Load(checkpoint);

        internal static bool ContinueChapter(CampaignProgress data)
        {
            string first = Resolve($"Level{data.activeChapter:00}");
            string checkpoint = ResumeScene(data, first);
            return checkpoint != null ? Load(checkpoint) : StartChapter(first);
        }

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
