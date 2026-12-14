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
            if (shown || !chapter.Ready || !chapter.Complete || chapter.IsModal) return;
            shown = true;
            if (chapter.IsDayTwo && ChapterSceneFlow.Load("CH1_QuestAksiDone")) return;
            GameStateManager.Instance.SetState(GameState.Result);
            var view = GetComponent<LevelOneView>();
            ChapterClosingTransition.Play("Chapter 01 selesai", () =>
            {
                if (!ChapterSceneFlow.CanLoad("Level02")) return false;
                chapter.Save();
                return !chapter.SaveFailed && CampaignCheckpoint.AcceptChapterOne() && ChapterSceneFlow.Load("Level02");
            }, () => view.ShowLines(new[] { "Progres atau perpindahan tertunda." },
                () => { shown = false; view.HideModal(); }),
                "Bima berhak merasa aman. Mendengarkan, bertindak dengan aman, dan mencari bantuan bisa membantu teman.");
        }
    }
}
