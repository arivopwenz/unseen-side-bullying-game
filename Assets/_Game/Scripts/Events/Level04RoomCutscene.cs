using BullyingGame.Core;
using BullyingGame.Campaign;
using BullyingGame.UI;
using BullyingGame.Audio;
using UnityEngine.Timeline;
using UnseenSide.Cutscenes;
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
            CampaignCheckpoint.MarkRoomEntry(gameObject.scene.name == EndingSceneName
                ? CampaignCheckpoint.ChapterFourConversation : CampaignCheckpoint.ChapterFourOffice);
            bool available = director && director.duration > 0 && !double.IsInfinity(director.duration);
            if (available)
            {
                if (director.state == PlayState.Playing) director.Pause();
                Cinematics.TimelineCast.PrepareStandalone(director);
                director.timeUpdateMode = DirectorUpdateMode.GameTime;
                director.extrapolationMode = DirectorWrapMode.Hold;
                director.time = 0d;
                director.Evaluate();
            }
            while (EntryCovered || (LoadingScreenController.Instance && LoadingScreenController.Instance.IsLoading))
                yield return null;
            if (available)
            {
                double phoneCue = gameObject.scene.name == EndingSceneName ? RepairCue() : double.PositiveInfinity;
                director.Play();
                // Hold the last pose during the transition. Pausing is not a scene change.
                while (true)
                {
                    while (director && director.playableGraph.IsValid() && director.time < director.duration - .001 &&
                           director.time < phoneCue)
                        yield return null;
                    // A slow frame after skipping can pass the cue and the end at once. The repair still has to happen.
                    if (!director || double.IsInfinity(phoneCue)) break;
                    yield return RepairGroupChat(phoneCue);
                    phoneCue = double.PositiveInfinity;
                }
            }
            if (SceneManager.GetActiveScene() != gameObject.scene) yield break;
            if (gameObject.scene.name == EndingSceneName)
            {
                // The apology flows straight into the epilogue, without a chapter result in between.
                if (!CampaignCheckpoint.AcceptChapterFour()) Debug.LogWarning(CampaignCheckpoint.LastError);
                if (!ChapterSceneFlow.Load(EpilogueScene.SceneName)) ReturnToMenu();
            }
            else if (!ChapterSceneFlow.Load(Level04BKDirector.SceneName)) ReturnToMenu();
        }

        private double RepairCue()
        {
            // Follow the end of Radit's request even if earlier clips get retimed.
            if (director.playableAsset is TimelineAsset timeline)
                foreach (var track in timeline.GetOutputTracks())
                foreach (var clip in track.GetClips())
                    if (clip.asset is PrologueDialogueClip line && line.speaker == "RADIT" &&
                        line.dialogue.Contains("hapus fotonya")) return clip.end + .01;
            return 140.70;
        }

        private System.Collections.IEnumerator RepairGroupChat(double cue)
        {
            director.Pause();
            director.time = cue;
            director.Evaluate();
            var previousLock = Cursor.lockState;
            bool visible = Cursor.visible;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            GameStateManager.Instance?.SetState(GameState.Quest);
            StoryMusic.SetTheme(StoryMusic.Theme.Hope);
            bool sent = false;
            Level04PhoneQuest.Repair(() => sent = true);
            while (!sent) yield return null;
            Cursor.lockState = previousLock;
            Cursor.visible = visible;
            StoryMusic.SetTheme(StoryMusic.Theme.None);
            GameStateManager.Instance?.SetState(GameState.Cinematic);
            if (!director) yield break;
            if (director.playableGraph.IsValid()) director.Resume();
            else director.Play();
        }

        private static void ReturnToMenu() => ChapterSceneFlow.Load("01_MainMenu");
    }
}
