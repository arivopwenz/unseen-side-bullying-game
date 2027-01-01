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
            "Level05" => EpilogueScene.SceneName,
            _ => sceneName
        };

        private static int ChapterNumber(string scene) => scene switch
        {
            LevelOneSceneName => 1,
            LibraryStoryScenes.OpeningScene or LibraryStoryScenes.TrialScene => 2,
            LevelThreeOpening => 3,
            Events.Level04SchoolDirector.SceneName => 4,
            EpilogueScene.SceneName => 5,
            _ => 0
        };

        internal static string ResumeScene(CampaignProgress data, string selected)
        {
            if (selected == PrologueSceneName)
                return string.IsNullOrEmpty(data.prologuePart) ? null : data.prologuePart;

            bool Has(string id) => System.Array.IndexOf(data.completedStepIds, id) >= 0;
            int chapter = ChapterNumber(selected);
            if (!CampaignCheckpoint.CanResume(data, chapter)) return null;
            switch (chapter)
            {
                case 1:
                    return !Has("L01/report") && LevelOneCheckpoint.CanResumeDayTwo() ? LevelOneSceneName : null;
                case 2:
                    if (data.libraryOpeningPending || Has("L02/report")) return null;
                    var library = LevelOneCheckpoint.LoadLibraryTrial(int.MaxValue);
                    if (library.libraryChapterComplete) return "Level02_bagian2";
                    return library.libraryOpeningSeen || library.hasLibraryCheckpoint ? LibraryStoryScenes.TrialScene : null;
                case 3:
                    return Has(CampaignCheckpoint.ChapterThreePartOne) ? Events.Level03PartTwoDirector.SceneName : null;
                case 4:
                    if (Has(CampaignCheckpoint.ChapterFourConversation)) return Events.Level04RoomCutscene.EndingSceneName;
                    if (Has(CampaignCheckpoint.ChapterFourOffice)) return Events.Level04RoomCutscene.SceneName;
                    // The school scene reads the same marker and starts from Memet's walk.
                    return Has(CampaignCheckpoint.ChapterFourReported) ? selected : null;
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

            int chapter = ChapterNumber(scene);
            if (chapter != 0 && (!CanLoad(scene) || !CampaignCheckpoint.BeginChapter(chapter))) return false;
            if (chapter == 3 || chapter == 4) Events.Level03PhoneExchange.Clear();
            return Load(scene);
        }

        internal static bool Resume(string selected, string checkpoint)
        {
            if (LoadingScreenController.Instance && LoadingScreenController.Instance.IsLoading) return false;
            // Prologue cutscenes share one scene, so their checkpoint names the sequence instead.
            if (selected == PrologueSceneName)
                return System.Enum.TryParse(checkpoint, out Prologue.PrologueCinematics.Sequence sequence) &&
                    sequence != Prologue.PrologueCinematics.Sequence.None
                        ? Prologue.PrologueCinematics.Load(sequence)
                        : Load(checkpoint);
            return CanLoad(checkpoint) && CampaignCheckpoint.ResumeChapter(ChapterNumber(selected)) && Load(checkpoint);
        }

        internal static bool ContinueOrStart(string first, CampaignProgress data = null)
        {
            data ??= CampaignCheckpoint.Load();
            if (CampaignCheckpoint.LastError != null) return false;
            var checkpoint = ResumeScene(data, first);
            if (checkpoint != null) return Resume(first, checkpoint);
            // The previous summary has already initialized the next chapter.
            if (data.activeChapter == ChapterNumber(first) && data.activeChapter is 3 or 4)
            {
                Events.Level03PhoneExchange.Clear();
                return Load(first);
            }
            return StartChapter(first);
        }

        internal static bool ContinueChapter(CampaignProgress data)
        {
            string first = Resolve($"Level{data.activeChapter:00}");
            return ContinueOrStart(first, data);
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
