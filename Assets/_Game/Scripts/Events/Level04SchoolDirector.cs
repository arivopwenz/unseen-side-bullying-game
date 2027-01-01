using System;
using System.Collections;
using BullyingGame.Camera;
using BullyingGame.Core;
using BullyingGame.Dialogue;
using BullyingGame.LevelOne;
using BullyingGame.Player;
using BullyingGame.UI;
using BullyingGame.UI.Transitions;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Timeline;

namespace BullyingGame.Events
{
    public sealed class Level04SchoolDirector : MonoBehaviour
    {
        internal const string SceneName = "Level04_PanggilanBK";
        private const float TransitionHoldSeconds = 2f;

        [SerializeField] private LevelOneView view;
        [SerializeField] private Level03DialoguePresentation dialogue;
        [SerializeField] private CircularPuzzleTransitionController transition;
        [SerializeField] private PlayerInputHandler aji, memet;
        [SerializeField] private Transform teacher, reportPoint, ajiCameraTarget, memetCameraTarget;
        [SerializeField] private Transform[] reportingGroup, positionsAtBK;
        [SerializeField] private Level04CorridorWalk walk;
        [SerializeField] private CinemachineCamera gameplayCamera;
        [SerializeField] private GameObject sikka;

        [Header("Pembukaan Chapter 4")]
        [SerializeField] private TimelineAsset corridorOpening, enteringOffice, teacherGreeting;

        private PlayerInputHandler currentPlayer;
        private Level04Opening opening;
        private bool awaitingReport, doorReached;

        private int dialogueOpened;

        private IEnumerator Start()
        {
            currentPlayer = aji;
            gameplayCamera.Follow = ajiCameraTarget;
            view.UseTutorialDialogue();
            view.EnableStoryQuestHud(aji.transform);
            SetState(GameState.Cinematic);
            if (Campaign.CampaignCheckpoint.ReportedInChapterFour())
            {
                // Aji already reported. Stage Memet's part while the loading screen still covers it.
                StageMemet();
                Audio.StoryMusic.SetTheme(Audio.StoryMusic.Theme.Home);
                yield return null;
                yield return WaitForLoading();
                yield return MeetMemet();
                yield break;
            }
            opening = gameObject.AddComponent<Level04Opening>();
            opening.Prepare(view, reportingGroup, walk.Raka, gameplayCamera);
            yield return null;
            yield return WaitForLoading();
            currentPlayer.SetCursorLock(false);
            yield return opening.Play(Level04Opening.Part.Corridor, corridorOpening);
            SetState(GameState.Quest);
            Level04PhoneQuest.Evidence(() => StartCoroutine(EnterOffice()));
        }

        private static IEnumerator WaitForLoading()
        {
            while (Campaign.ChapterClosingTransition.IsOpening ||
                   (LoadingScreenController.Instance && LoadingScreenController.Instance.IsLoading))
                yield return null;
        }

        private IEnumerator EnterOffice()
        {
            SetState(GameState.Cinematic);
            currentPlayer.SetCursorLock(false);
            yield return opening.Play(Level04Opening.Part.Door, enteringOffice);
            VisitTeacher();
        }

        private void VisitTeacher()
        {
            awaitingReport = true;
            SetState(GameState.Playing);
            view.ShowStoryObjective("Masuk ke kantor guru dan temui Bu Ratna", reportPoint);
        }

        private void LateUpdate()
        {
            if (GameStateManager.Instance?.CurrentState == GameState.Dialogue && Time.frameCount > dialogueOpened &&
                StoryInput.TalkPressed)
                view.AdvanceDialogue();
        }

        internal Transform Teacher => teacher;
        public bool CanReport => awaitingReport &&
            GameStateManager.Instance?.CurrentState == GameState.Playing;

        public void Report(GameObject interactor)
        {
            if (!CanReport || interactor != aji.gameObject) return;
            awaitingReport = false;
            StartCoroutine(GreetTeacher());
        }

        private IEnumerator GreetTeacher()
        {
            SetState(GameState.Cinematic);
            currentPlayer.SetCursorLock(false);
            yield return opening.Play(Level04Opening.Part.Greeting, teacherGreeting);
            Talk(teacher, new[]
            {
                "Aji: Bu, kami mau cerita soal grup kelas. Boleh bicara sebentar?",
                "Bu Ratna: Tentu, Ji. Pelan-pelan saja. Apa yang terjadi?"
            }, ChooseReport);
        }

        private void ChooseReport()
        {
            SetState(GameState.Quest);
            Level04PhoneQuest.Report(() => Talk(teacher, new[]
            {
                "Aji: Memet yang kirim fotonya, Bu. Setelah itu, Bima sama Radit keluar dari grup.",
                "Aji: Ini foto Bima. Dia sudah bilang boleh saya tunjukkan ke Ibu saja. Foto Radit tetap saya tutup, ya, Bu.",
                "Bu Ratna: Iya, Ji. Terima kasih sudah tanya dulu ke temanmu. Sekarang simpan HP-nya, ya.",
                "Bu Ratna: Kita lanjut di ruang BK, yuk. Di sana lebih tenang. Ibu mau dengar cerita kalian satu per satu.",
                "Radit: Ruang BK? Di sana ada Pak Damar, Bu. Beliau kan galak...",
                "Bu Ratna: Pak Damar memang tegas, Dit. Justru karena beliau nggak mau ada murid yang disakiti.",
                "Bu Ratna: Raka, tolong ajak Memet ke ruang BK. Ibu tunggu kalian di depan pintu, ya."
            }, () => StartCoroutine(SwitchPerspective())));
        }

        private IEnumerator SwitchPerspective()
        {
            SetState(GameState.Cinematic);
            Campaign.CampaignCheckpoint.MarkRoomEntry(Campaign.CampaignCheckpoint.ChapterFourReported);
            yield return transition.Close();
            yield return new WaitForSecondsRealtime(TransitionHoldSeconds);
            // A skipped greeting must not strand slower pupils in the doorway.
            opening.Finish();
            Destroy(opening);
            StageMemet();
            yield return null;
            yield return transition.Reveal();
            yield return MeetMemet();
        }

        private void StageMemet()
        {
            for (int i = 0; i < reportingGroup.Length; i++)
            {
                // An active agent would pull the pupil back to where it was placed in the scene.
                if (reportingGroup[i].TryGetComponent<UnityEngine.AI.NavMeshAgent>(out var agent)) agent.enabled = false;
                var controller = reportingGroup[i].GetComponent<CharacterController>();
                if (controller != null) controller.enabled = false;
                reportingGroup[i].SetPositionAndRotation(positionsAtBK[i].position, positionsAtBK[i].rotation);
                if (controller != null) controller.enabled = true;
            }
            walk.StageForEscort();
            aji.enabled = false;
            aji.GetComponent<PlayerMovement>().enabled = false;
            currentPlayer = memet;
            memet.gameObject.SetActive(true);
            gameplayCamera.Follow = memetCameraTarget;
            if (gameplayCamera.LookAt == ajiCameraTarget) gameplayCamera.LookAt = memetCameraTarget;
            gameplayCamera.PreviousStateIsValid = false;
            view.SetStoryQuestActor(memet.transform);
        }

        private IEnumerator MeetMemet()
        {
            yield return walk.ApproachMemet();
            Talk(walk.Raka, new[]
            {
                "Raka: Met, Bu Ratna nyari kamu. Kita ditunggu di dekat ruang BK.",
                "Memet: Aku? Kamu habis ketemu Bu Ratna, Rak?",
                "Raka: Iya. Ayo, aku antar sampai pintunya.",
                "Memet: Ya udah. Tapi jangan tinggalin aku, ya."
            }, () =>
            {
                SetState(GameState.Playing);
                walk.Begin(EnterDoor);
            });
        }

        private void Talk(Transform other, string[] script, Action next)
        {
            dialogueOpened = Time.frameCount;
            SetState(GameState.Dialogue);
            dialogue.Begin(currentPlayer.transform, other);
            var lines = Array.ConvertAll(script, line =>
            {
                int colon = line.IndexOf(':');
                return new DialogueLine { speakerName = line[..colon], text = line[(colon + 1)..].TrimStart() };
            });
            view.ShowDialogueLines(lines, line => dialogue.Speak(line.speakerName), () =>
            {
                dialogue.End();
                next();
            });
        }

        private void EnterDoor()
        {
            if (doorReached) return;
            doorReached = true;
            StartCoroutine(OpenRoomCutscene());
        }

        private IEnumerator OpenRoomCutscene()
        {
            string destination = Level04RoomCutscene.SceneName;
            if (!ChapterSceneFlow.CanLoad(destination))
            {
                Debug.LogError("The Level04 BK cutscene is missing from the build.", this);
                destination = Level04BKDirector.SceneName;
            }
            SetState(GameState.Cinematic);
            view.SetGameplayVisible(false);
            yield return transition.Close();
            BeginRoomLoad(destination);
        }

        private void BeginRoomLoad(string destination)
        {
            // Keep the covered canvas and its coroutine alive when this scene unloads.
            transition.transform.SetParent(null, true);
            DontDestroyOnLoad(transition.gameObject);
            transition.StartCoroutine(LoadRoomUnderCover(transition, destination));
        }

        private static IEnumerator LoadRoomUnderCover(CircularPuzzleTransitionController cover, string destination)
        {
            bool openingCutscene = destination == Level04RoomCutscene.SceneName;
            try
            {
                Level04RoomCutscene.EntryCovered = openingCutscene;
                yield return new WaitForSecondsRealtime(TransitionHoldSeconds);
                yield return SceneManager.LoadSceneAsync(destination);
                yield return null;
                yield return cover.Reveal();
            }
            finally
            {
                if (openingCutscene) Level04RoomCutscene.EntryCovered = false;
                Destroy(cover.gameObject);
            }
        }

        // Timeline signal immediately before Memet's apology.
        public void RevealSikkaBeforeApology()
        {
            if (sikka.activeSelf) return;
            sikka.SetActive(true);
            view.ShowCompanionGuidance("Sikka", "Ji, yang chat kamu semalam itu aku.", 4.5f);
        }

        private void SetState(GameState state)
        {
            view.HideModal();
            view.HideGuidanceToast();
            view.SetGameplayVisible(state == GameState.Playing);
            currentPlayer.SetCursorLock(state != GameState.Quest);
            GameStateManager.Instance?.SetState(state);
        }
    }
}
