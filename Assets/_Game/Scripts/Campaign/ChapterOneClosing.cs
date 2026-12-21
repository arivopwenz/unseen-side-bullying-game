using BullyingGame.Core;
using BullyingGame.LevelOne;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;

namespace BullyingGame.Campaign
{
    [RequireComponent(typeof(PlayableDirector), typeof(LevelOneView))]
    public sealed class ChapterOneClosing : MonoBehaviour
    {
        PlayableDirector timeline;
        LevelOneView view;
        bool finished;

        void Awake()
        {
            timeline = GetComponent<PlayableDirector>();
            view = GetComponent<LevelOneView>();
        }

        void Start()
        {
            // This scene only needs the view for the retry dialog, never the gameplay HUD.
            view.SetGameplayVisible(false);
            // In Level01 the handover is an additive scene. Its owner resumes the
            // quest so Bima and Aji can still report the incident to Bu Ratna.
            if (SceneManager.GetSceneByName(ChapterSceneFlow.LevelOneSceneName).isLoaded)
            {
                enabled = false;
                return;
            }
            GameStateManager.Instance?.SetState(GameState.Cinematic);
            timeline.stopped += OnStopped;
            if (timeline.state != PlayState.Playing) timeline.Play();
        }

        void OnStopped(PlayableDirector source) => Finish();

        void LateUpdate()
        {
            if (!finished && timeline.duration > 0 && timeline.time >= timeline.duration - .001)
                Finish();
        }

        void Finish()
        {
            if (finished) return;
            finished = true;
            if (ChapterSceneFlow.CanLoad(LibraryStoryScenes.OpeningScene) && CampaignCheckpoint.AcceptChapterOne())
            {
                ChapterClosingTransition.Play();
                return;
            }

            GameStateManager.Instance?.SetState(GameState.Result);
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
            if (EventSystem.current == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            view.ShowOptions("Transisi belum berhasil", "Coba lagi untuk menyimpan progres dan membuka Level 02.",
                new[] { "Coba lagi" }, _ => { finished = false; Finish(); });
        }

        void OnDisable() { if (timeline != null) timeline.stopped -= OnStopped; }
    }
}
