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

        private PlayerInputHandler currentPlayer;
        private bool awaitingReport, doorReached;

        private int dialogueOpened;

        private IEnumerator Start()
        {
            currentPlayer = aji;
            gameplayCamera.Follow = ajiCameraTarget;
            view.UseTutorialDialogue();
            view.EnableStoryQuestHud(aji.transform);
            SetState(GameState.Cinematic);
            yield return null;
            while (Campaign.ChapterClosingTransition.IsOpening ||
                   (LoadingScreenController.Instance && LoadingScreenController.Instance.IsLoading))
                yield return null;
            SetState(GameState.Quest);
            Level04PhoneQuest.Evidence(VisitTeacher);
        }

        private void VisitTeacher()
        {
            awaitingReport = true;
            SetState(GameState.Playing);
            view.ShowStoryObjective("Temui Bu Ratna di kantor guru", reportPoint);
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
            Talk(teacher, new[]
            {
                "Aji: Bu, boleh minta waktu sebentar? Ada yang mau kami ceritakan. Tapi saya takut nanti malah makin ramai.",
                "Bu Ratna: Boleh, Ji. Kita bicara di sini saja, ya. Ibu dengarkan. Apa yang terjadi?"
            }, ChooseReport);
        }

        private void ChooseReport()
        {
            SetState(GameState.Quest);
            Level04PhoneQuest.Report(() => Talk(teacher, new[]
            {
                "Aji: Bu, kami mau melaporkan penyebaran foto tanpa izin di grup kelas semalam.",
                "Aji: Memet mengirim foto editan kami. Bima sama Radit sampai keluar dari grup. Ini buktinya, Bu. Boleh Ibu saja yang lihat?",
                "Bu Ratna: Boleh. Ibu sudah lihat. Simpan dulu HP-mu, ya. Kamu nggak perlu meneruskan foto itu ke siapa pun.",
                "Bu Ratna: Terima kasih kalian sudah datang. Ibu akan bantu. Di ruang BK kita bisa bicara tanpa didengar orang-orang di koridor.",
                "Bu Ratna: Raka, sampaikan ke Memet bahwa Ibu memanggilnya. Kami tunggu di depan ruang BK."
            }, () => StartCoroutine(SwitchPerspective())));
        }

        private IEnumerator SwitchPerspective()
        {
            SetState(GameState.Cinematic);
            yield return transition.Close();
            yield return new WaitForSecondsRealtime(TransitionHoldSeconds);
            for (int i = 0; i < reportingGroup.Length; i++)
            {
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
            yield return null;
            yield return transition.Reveal();
            yield return walk.ApproachMemet();
            Talk(walk.Raka, new[]
            {
                "Raka: Met, Bu Ratna memanggilmu. Katanya kita ditunggu di dekat ruang BK.",
                "Memet: Aku? Kamu habis dari sana, Rak?",
                "Raka: Ayo. Aku antar sampai pintunya."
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
