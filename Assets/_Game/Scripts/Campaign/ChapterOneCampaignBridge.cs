using UnityEngine;
using BullyingGame.Core;
using BullyingGame.LevelOne;
using BullyingGame.UI;

namespace BullyingGame.Campaign
{
    [RequireComponent(typeof(LevelOneDirector), typeof(LevelOneView))]
    public sealed class ChapterOneCampaignBridge : MonoBehaviour
    {
        LevelOneDirector chapter;
        bool shown;
        void Awake() => chapter = GetComponent<LevelOneDirector>();
        void Update()
        {
            if (shown || gameObject.scene.name != ChapterSceneFlow.LevelOneSceneName ||
                !chapter.Ready || !chapter.Complete || chapter.IsModal || ChapterClosingTransition.IsOpening) return;
            shown = true;
            GameStateManager.Instance.SetState(GameState.Result);
            var view = GetComponent<LevelOneView>();
            view.SetGameplayVisible(false);
            bool SaveResult()
            {
                chapter.Save();
                return !chapter.SaveFailed && CampaignCheckpoint.AcceptChapterOne();
            }
            bool saved = SaveResult();
            ChapterClosingTransition.PlaySummary(1, choice =>
            {
                var destination = choice switch
                {
                    ChapterChoice.Menu => "01_MainMenu",
                    ChapterChoice.Replay => ChapterSceneFlow.LevelOneSceneName,
                    _ => LibraryStoryScenes.OpeningScene
                };
                if (!ChapterSceneFlow.CanLoad(destination)) return false;
                if (!saved && !SaveResult()) return false;
                saved = true;
                if (choice == ChapterChoice.Menu) return ChapterSceneFlow.Load(destination);
                return choice == ChapterChoice.Replay ? ChapterSceneFlow.PlayLevelOneFromBeginning() :
                    ChapterSceneFlow.ContinueOrStart(LibraryStoryScenes.OpeningScene);
            }, dayTwo: chapter.IsDayTwo);
        }
    }
}
