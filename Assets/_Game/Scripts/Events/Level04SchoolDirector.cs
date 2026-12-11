using System;
using System.Collections;
using BullyingGame.Camera;
using BullyingGame.Core;
using BullyingGame.Dialogue;
using BullyingGame.LevelOne;
using BullyingGame.Player;
using BullyingGame.UI.Transitions;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Playables;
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
        [SerializeField] private PlayableDirector doorCutscene;
        [SerializeField] private GameObject sikka;

        private GameInputActions input;
        private PlayerInputHandler currentPlayer;
        private bool awaitingReport, doorReached;

        private void Awake() => input = new GameInputActions();
        private void OnEnable() => input.Movement.Interact.Enable();
        private void OnDisable() => input.Movement.Interact.Disable();
        private void OnDestroy() => input.Dispose();

        private void Start()
        {
            currentPlayer = aji;
            gameplayCamera.Follow = ajiCameraTarget;
            view.UseTutorialDialogue();
            view.EnableStoryQuestHud(aji.transform);
            awaitingReport = true;
            SetState(GameState.Playing);
            view.ShowStoryObjective("Temui Bu Ratna di kantor guru", reportPoint);
        }

        private void LateUpdate()
        {
            if (GameStateManager.Instance?.CurrentState is GameState.Dialogue or GameState.Quest &&
                input.Movement.Interact.WasPressedThisFrame())
                view.AdvanceDialogue();
        }

        public bool CanReport => awaitingReport &&
            GameStateManager.Instance?.CurrentState == GameState.Playing;

        public void Report(GameObject interactor)
        {
            if (!CanReport || interactor != aji.gameObject) return;
            awaitingReport = false;
            Talk(teacher, new[]
            {
                "Aji: Bu, boleh minta waktu sebentar? Kami mau cerita soal yang terjadi di grup kelas semalam.",
                "Bu Ratna: Boleh, Ji. Kita bisa bicara di sini pelan-pelan, atau pindah kalau ada hal yang ingin kalian sampaikan secara pribadi.",
                "Aji: Foto kami diedit dan dikirim ke grup. Bima sama Radit sampai keluar. Kami mau kirimannya berhenti beredar."
            }, ChooseReport);
        }

        private void ChooseReport()
        {
            SetState(GameState.Quest);
            bool hasEvidence = Level03PhoneExchange.ReportPosts?.Length > 0;
            dialogue.Begin(aji.transform, teacher);
            dialogue.Speak("Bu Ratna");
            view.ShowDirectionalChoices("Bu Ratna: Kalau ada bukti kirimannya, kamu bisa menunjukkannya ke Ibu secara pribadi.",
                new[] { "Tawarkan bukti secara privat", "", "", "" }, 0, 0f, 0f, (_, _) => Talk(teacher, new[]
            {
                hasEvidence
                    ? "Aji: Saya simpan kirimannya di HP, Bu. Nanti boleh Ibu saja yang lihat? Saya khawatir fotonya makin tersebar."
                    : "Aji: Nanti boleh Ibu bantu lihat kirimannya secara pribadi? Saya khawatir fotonya makin tersebar.",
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
                "Raka: Met, Bu Guru memanggilmu. Katanya kita ditunggu di dekat ruang BK.",
                "Memet: Aku? Kamu habis dari sana, Rak?",
                "Raka: Ayo. Aku antar sampai pintunya."
            }, () =>
            {
                SetState(GameState.Playing);
                view.ShowStoryObjective("Ikuti Raka ke ruang BK", walk.Door);
                walk.Begin(EnterDoor);
            });
        }

        private void Talk(Transform other, string[] script, Action next)
        {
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
            StartCoroutine(PlayDoorCutscene());
        }

        private IEnumerator PlayDoorCutscene()
        {
            SetState(GameState.Cinematic);
            yield return transition.Close();
            if (doorCutscene.playableAsset == null || doorCutscene.duration < .05d)
            {
                BeginRoomLoad();
                yield break;
            }
            bool finished = false;
            void Stopped(PlayableDirector _) => finished = true;
            doorCutscene.stopped += Stopped;
            doorCutscene.time = 0d;
            doorCutscene.Play();
            yield return transition.Reveal();
            yield return new WaitUntil(() => finished);
            doorCutscene.stopped -= Stopped;
            yield return transition.Close();
            BeginRoomLoad();
        }

        private void BeginRoomLoad()
        {
            // Keep the covered canvas and its coroutine alive when this scene unloads.
            transition.transform.SetParent(null, true);
            DontDestroyOnLoad(transition.gameObject);
            transition.StartCoroutine(LoadRoomUnderCover(transition));
        }

        private static IEnumerator LoadRoomUnderCover(CircularPuzzleTransitionController cover)
        {
            try
            {
                yield return new WaitForSecondsRealtime(TransitionHoldSeconds);
                yield return SceneManager.LoadSceneAsync(Level04BKDirector.SceneName);
                yield return null;
                yield return cover.Reveal();
            }
            finally
            {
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
