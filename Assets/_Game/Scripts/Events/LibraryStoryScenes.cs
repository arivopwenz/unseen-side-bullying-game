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
        private const string CutsceneFolder = "Assets/_Game/Scenes/Levels/Level_02/Cutscene/";
        private const string TrialPath = "Assets/_Game/Scenes/Levels/Level_02/Level02_bagian1.unity";

        internal static bool TryLoad(LevelOneSaveData progress, bool opening)
        {
            if (SceneManager.GetActiveScene().path != TrialPath) return false;

            string sceneName = opening ? "Level02_Cutscene Pembukaan" : "Level02_Cutscene Perpustakaan";
            string scenePath = CutsceneFolder + sceneName + ".unity";
            if (SceneUtility.GetBuildIndexByScenePath(scenePath) < 0 ||
                SceneUtility.GetBuildIndexByScenePath(TrialPath) < 0)
                return false;

            void OnLoaded(Scene scene, LoadSceneMode mode)
            {
                SceneManager.sceneLoaded -= OnLoaded;
                if (scene.path != scenePath) return;

                foreach (var root in scene.GetRootGameObjects())
                {
                    foreach (var panel in root.GetComponentsInChildren<UnseenSide.Cutscenes.PrologueDialoguePanel>(true))
                        panel.Hide();
                    foreach (var canvas in root.GetComponentsInChildren<BullyingGame.Prologue.PrologueDialogueCanvas>(true))
                        canvas.SetVisible(false);
                }

                var runner = new GameObject("Chapter 2 cutscene flow").AddComponent<LibraryStoryScenes>();
                runner.StartCoroutine(runner.Play(scene, progress, opening));
            }

            SceneManager.sceneLoaded += OnLoaded;
            if (ChapterSceneFlow.Load(sceneName)) return true;
            SceneManager.sceneLoaded -= OnLoaded;
            return false;
        }

        private IEnumerator Play(Scene scene, LevelOneSaveData progress, bool opening)
        {
            while (LoadingScreenController.Instance != null && LoadingScreenController.Instance.IsLoading)
                yield return null;

            string timelineName = opening ? "Intro Bu Guru beri tugas" : "Perpustakaan Membaca";
            var timeline = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<PlayableDirector>())
                .FirstOrDefault(candidate => candidate.isActiveAndEnabled &&
                    candidate.playableAsset != null && candidate.playableAsset.name == timelineName);
            if (timeline != null && timeline.duration > 0 && !double.IsInfinity(timeline.duration))
            {
                GameStateManager.Instance?.SetState(GameState.Cinematic);
                timeline.extrapolationMode = DirectorWrapMode.None;
                timeline.timeUpdateMode = DirectorUpdateMode.UnscaledGameTime;
                timeline.time = 0;
                timeline.Play();
                yield return null;
                while (timeline != null && timeline.state == PlayState.Playing) yield return null;
            }
            else
                Debug.LogWarning("Timeline Chapter 2 tidak tersedia: " + timelineName);

            if (opening) progress.libraryOpeningSeen = true;
            else
            {
                progress.librarySearchStarted = true;
                progress.librarySeatIntroPending = true;
            }
            if (!LevelOneCheckpoint.WriteLibraryTrial(progress))
                Debug.LogError("Checkpoint setelah cutscene Chapter 2 gagal disimpan.");
            ChapterSceneFlow.Load("Level02_bagian1");
        }
    }
}
