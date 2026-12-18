using System.Collections;
using System.Linq;
using BullyingGame.Core;
using BullyingGame.UI;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;

namespace BullyingGame.LevelOne
{
    internal sealed class LibraryStoryScenes : MonoBehaviour
    {
        internal PlayableDirector ActiveTimeline { get; private set; }

        private const string CutsceneFolder = "Assets/_Game/Scenes/Levels/Level_02/Cutscene/";
        internal const string OpeningScene = "Level02_Cutscene Pembukaan";
        internal const string TrialScene = "Level02_bagian1";
        private const string ClassroomScene = "Level02_Cutscene Aji vs Memet";
        // Leave the first physical exchange to the playable duel.
        private const double ClassroomHandoffTime = 45.52;
        private static Scene duelWithClassroomIntro, classroomFallback, duelFallback;

        private enum Sequence { Opening, Library, Classroom }

        private const string TrialPath = "Assets/_Game/Scenes/Levels/Level_02/" + TrialScene + ".unity";

        internal static bool PlayFromBeginning() =>
            LoadTimeline(LevelOneCheckpoint.NewLibraryProgress(), Sequence.Opening, restartChapter: true);

        internal static bool TryLoad(LevelOneSaveData progress, bool opening)
        {
            return SceneManager.GetActiveScene().path == TrialPath &&
                LoadTimeline(progress, opening ? Sequence.Opening : Sequence.Library);
        }

        internal static bool TryPlayClassroomArrival(LevelOneSaveData progress, string duelPath) =>
            SceneManager.GetActiveScene().path == TrialPath && SceneManager.GetActiveScene() != classroomFallback &&
            !string.IsNullOrEmpty(duelPath) && SceneUtility.GetBuildIndexByScenePath(duelPath) >= 0 &&
            LoadTimeline(progress, Sequence.Classroom, duelScene: System.IO.Path.GetFileNameWithoutExtension(duelPath));

        // Direct entry and resumed checkpoints may reach the duel without passing the classroom trigger.
        internal static bool TryStartDuelIntro(Scene scene) =>
            scene != duelFallback && LoadTimeline(null, Sequence.Classroom, duelScene: scene.name);

        internal static bool LoadDuel(string sceneName, bool introPlayed)
        {
            void MarkEntry(Scene loaded, LoadSceneMode mode)
            {
                if (mode != LoadSceneMode.Single) return;
                SceneManager.sceneLoaded -= MarkEntry;
                if (loaded.name != sceneName) return;
                if (introPlayed) duelWithClassroomIntro = loaded;
                else duelFallback = loaded; // Missing Timeline: use the short dialogue without redirecting again.
            }

            SceneManager.sceneLoaded += MarkEntry;
            if (ChapterSceneFlow.Load(sceneName)) return true;
            SceneManager.sceneLoaded -= MarkEntry;
            return false;
        }

        internal static bool ConsumeClassroomIntro(Scene scene)
        {
            if (duelWithClassroomIntro != scene) return false;
            duelWithClassroomIntro = default;
            return true;
        }

        private static bool LoadTimeline(LevelOneSaveData progress, Sequence sequence,
            bool restartChapter = false, string duelScene = null)
        {
            string sceneName = sequence switch
            {
                Sequence.Opening => OpeningScene,
                Sequence.Library => "Level02_Cutscene Perpustakaan",
                _ => ClassroomScene
            };
            string scenePath = CutsceneFolder + sceneName + ".unity";
            if (SceneUtility.GetBuildIndexByScenePath(scenePath) < 0 ||
                (progress != null && SceneUtility.GetBuildIndexByScenePath(TrialPath) < 0))
                return false;

            void OnLoaded(Scene scene, LoadSceneMode mode)
            {
                if (mode != LoadSceneMode.Single) return;
                SceneManager.sceneLoaded -= OnLoaded;
                if (scene.path != scenePath) return;

                if (restartChapter)
                {
                    duelWithClassroomIntro = classroomFallback = duelFallback = default;
                    if (!LevelOneCheckpoint.WriteLibraryTrial(progress))
                        Debug.LogError("Checkpoint Chapter 2 gagal direset saat pembuka dimuat.");
                    if (!Campaign.CampaignCheckpoint.ResetChapterTwoQuests())
                        Debug.LogError("Progres misi Chapter 2 gagal direset: " + Campaign.CampaignCheckpoint.LastError);
                }

                foreach (var root in scene.GetRootGameObjects())
                {
                    foreach (var panel in root.GetComponentsInChildren<UnseenSide.Cutscenes.PrologueDialoguePanel>(true))
                        panel.Hide();
                    foreach (var canvas in root.GetComponentsInChildren<BullyingGame.Prologue.PrologueDialogueCanvas>(true))
                        canvas.SetVisible(false);
                }

                var runner = new GameObject("Chapter 2 cutscene flow").AddComponent<LibraryStoryScenes>();
                runner.StartCoroutine(runner.Play(scene, progress, sequence, duelScene));
            }

            SceneManager.sceneLoaded += OnLoaded;
            if (ChapterSceneFlow.Load(sceneName)) return true;
            SceneManager.sceneLoaded -= OnLoaded;
            return false;
        }

        private IEnumerator Play(Scene scene, LevelOneSaveData progress, Sequence sequence, string duelScene)
        {
            while (Campaign.ChapterClosingTransition.IsOpening ||
                   (LoadingScreenController.Instance != null && LoadingScreenController.Instance.IsLoading))
                yield return null;

            string timelineName = sequence switch
            {
                Sequence.Opening => "Intro Bu Guru beri tugas",
                Sequence.Library => "Perpustakaan Membaca",
                _ => "Aji vs Memet"
            };
            var timeline = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<PlayableDirector>())
                .FirstOrDefault(candidate => candidate.isActiveAndEnabled &&
                    candidate.playableAsset != null && candidate.playableAsset.name == timelineName);
            bool timelineAvailable = timeline != null && timeline.duration > 0 && !double.IsInfinity(timeline.duration);
            if (timelineAvailable)
            {
                GameStateManager.Instance?.SetState(GameState.Cinematic);
                timeline.extrapolationMode = DirectorWrapMode.None;
                // The pause canvas freezes game time. Keep the graph alive so resuming
                // the scene cannot accidentally complete this checkpoint.
                ActiveTimeline = timeline;
                timeline.timeUpdateMode = DirectorUpdateMode.GameTime;
                timeline.time = 0;
                timeline.Play();
                yield return null;
                while (timeline != null && timeline.state == PlayState.Playing &&
                       (sequence != Sequence.Classroom || timeline.time < ClassroomHandoffTime))
                    yield return null;
                if (sequence == Sequence.Classroom && timeline != null && timeline.state == PlayState.Playing)
                    timeline.Pause();
                ActiveTimeline = null;
            }
            else
                Debug.LogWarning("Timeline Chapter 2 tidak tersedia: " + timelineName);

            if (sequence == Sequence.Classroom)
            {
                if (LoadDuel(duelScene, timelineAvailable))
                {
                    // A direct launch has no library checkpoint to update.
                    if (progress == null) yield break;
                    progress.libraryClassArrived = true;
                    progress.libraryChapterComplete = true;
                    if (!LevelOneCheckpoint.WriteLibraryTrial(progress))
                        Debug.LogError("Checkpoint setelah cutscene Aji dan Memet gagal disimpan.");
                    yield break;
                }

                SceneManager.sceneLoaded += MarkClassroomFallback;
                if (!ChapterSceneFlow.Load(TrialScene))
                    SceneManager.sceneLoaded -= MarkClassroomFallback;
                yield break;
            }

            if (sequence == Sequence.Opening) progress.libraryOpeningSeen = true;
            else
            {
                progress.librarySearchStarted = true;
                progress.librarySeatIntroPending = true;
            }
            if (!LevelOneCheckpoint.WriteLibraryTrial(progress))
                Debug.LogError("Checkpoint setelah cutscene Chapter 2 gagal disimpan.");
            ChapterSceneFlow.Load(TrialScene);

            void MarkClassroomFallback(Scene loaded, LoadSceneMode mode)
            {
                if (mode != LoadSceneMode.Single) return;
                SceneManager.sceneLoaded -= MarkClassroomFallback;
                if (loaded.path == TrialPath) classroomFallback = loaded;
            }
        }
    }
}
