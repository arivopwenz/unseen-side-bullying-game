using UnityEngine;
using BullyingGame.Core;
using BullyingGame.LevelOne;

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
                !chapter.Ready || !chapter.Complete || chapter.IsModal) return;
            shown = true;
            GameStateManager.Instance.SetState(GameState.Result);
            var view = GetComponent<LevelOneView>();
            view.SetGameplayVisible(false);
            ChapterClosingTransition.PlaySummary(view.RatnaPortrait, restart =>
            {
                var destination = restart ? ChapterSceneFlow.LevelOneSceneName : LibraryStoryScenes.OpeningScene;
                if (!ChapterSceneFlow.CanLoad(destination)) return false;
                chapter.Save();
                if (chapter.SaveFailed || !CampaignCheckpoint.AcceptChapterOne()) return false;
                return restart ? ChapterSceneFlow.PlayLevelOneFromBeginning() : LibraryStoryScenes.PlayFromBeginning();
            }, dayTwo: chapter.IsDayTwo);
        }
    }
}
