using BullyingGame.Camera;
using BullyingGame.Core;
using BullyingGame.Dialogue;
using BullyingGame.LevelOne;
using BullyingGame.UI;
using Unity.Cinemachine;
using UnityEngine;

namespace BullyingGame.Events
{
    public sealed class Level04BKDirector : MonoBehaviour
    {
        internal const string SceneName = "Level04_RuangBK";

        [SerializeField] private LevelOneView view;
        [SerializeField] private Level03DialoguePresentation dialogue;
        [SerializeField] private QuestKataUIController cards;
        [SerializeField] private Level04PressureView pressure;
        [SerializeField] private Transform memet, aji, teacher, pakBeni;
        [SerializeField] private Animator memetAnimator;
        [SerializeField] private CinemachineCamera breakdownCamera;
        [SerializeField] private WordCardData[] rounds;

        private static readonly int Outburst = Animator.StringToHash("Base Layer.Outburst");
        private static readonly int Crying = Animator.StringToHash("Base Layer.Crying");
        private GameInputActions input;
        private int round, readyFrame;
        private bool ready;

        private void Awake() => input = new GameInputActions();
        private void OnEnable() => input.Movement.Interact.Enable();
        private void OnDisable() => input.Movement.Interact.Disable();
        private void OnDestroy() => input.Dispose();

        private void Start()
        {
            view.UseTutorialDialogue();
            Talk(pakBeni != null ? pakBeni : teacher, new[]
            {
                pakBeni != null
                    ? Line("Pak Beni", "Tarik napas dulu, Met. Bapak ingin dengar satu per satu apa yang terjadi semalam.")
                    : Line("Bu Ratna", "Tarik napas dulu, Met. Ibu ingin dengar satu per satu apa yang terjadi semalam."),
                Line("Aji", "Foto Bima, Radit, dan fotoku muncul di grup kelas. Foto-fotonya sudah diedit, dan nama pengirimnya namamu, Met.")
            }, OpenRound);
        }

        private void LateUpdate()
        {
            if (!input.Movement.Interact.WasPressedThisFrame()) return;
            var state = GameStateManager.Instance?.CurrentState;
            if (ready && state == GameState.Cinematic && Time.frameCount > readyFrame) BeginOutburst();
            else if (state == GameState.Dialogue) view.AdvanceDialogue();
        }

        private void OpenRound()
        {
            SetState(GameState.Quest);
            pressure.SetPressure(round / (float)rounds.Length, $"Sanggahan {round + 1}/{rounds.Length}");
            var data = rounds[round];
            if (!cards.OpenUntimedPuzzle(data, CompleteRound))
                view.ShowCard("Quest Kata", "Susun ulang sanggahan Memet.", OpenRound);
        }

        private void CompleteRound()
        {
            var data = rounds[round++];
            pressure.SetPressure(round / (float)rounds.Length, "");
            if (round == rounds.Length)
            {
                Talk(aji, new[]
                {
                    Line("Memet", data.Response),
                    Line("Aji", "Aku yang datang ke Bu Ratna, Met. Raka menemani kami. Aku juga ada di foto itu, dan aku ingin fotonya berhenti disebar."),
                    Line("Bu Ratna", "Memet, Ibu dengar kamu marah. Ambil waktu sebentar. Kami masih di sini.")
                }, ArmOutburst);
                return;
            }

            string reply = round == 1
                ? "Bima keluar dari grup setelah fotonya muncul. Radit juga. Mereka takut fotonya dikirim lagi. Itu yang mereka ceritakan ke Bu Ratna."
                : "Di chat, kamu juga ngajak anak-anak menjadikan foto itu stiker. Aku masih ingat karena foto yang jatuh itu fotoku.";
            Talk(aji, new[] { Line("Memet", data.Response), Line("Aji", reply) }, OpenRound);
        }

        private void ArmOutburst()
        {
            SetState(GameState.Cinematic);
            breakdownCamera.gameObject.SetActive(true);
            StartCoroutine(WaitForFullPressure());
        }

        private System.Collections.IEnumerator WaitForFullPressure()
        {
            yield return new WaitUntil(() => pressure.IsFull);
            pressure.SetPressure(1f, "[E] Luapkan emosi");
            readyFrame = Time.frameCount;
            ready = true;
        }

        private void BeginOutburst()
        {
            ready = false;
            pressure.SetPressure(1f, "");
            memetAnimator.CrossFadeInFixedTime(Outburst, .12f);
            view.ShowCompanionGuidance("Memet", "Aku capek! Kenapa semua orang selalu lihat aku pas aku salah?", 3.5f);
            StartCoroutine(BreakDown());
        }

        private System.Collections.IEnumerator BreakDown()
        {
            yield return new WaitForSecondsRealtime(2.8f);
            pressure.SetPressure(.24f, "");
            memetAnimator.CrossFadeInFixedTime(Crying, .24f);
            view.ShowCompanionGuidance("Memet", "Aku tahu fotonya aku yang kirim… Aku cuma takut kalian lihat aku seperti mereka dulu lihat aku.", 5.5f);
            yield return new WaitForSecondsRealtime(5.2f);
            pressure.SetPressure(0f, "");
            view.ShowCompanionGuidance("Bu Ratna", "Kami bisa dengar apa yang pernah kamu alami, Met. Kita juga perlu membicarakan dampak foto itu pada teman-temanmu.", 7f);
        }

        private void Talk(Transform partner, DialogueLine[] lines, System.Action finished)
        {
            SetState(GameState.Dialogue);
            dialogue.Begin(memet, partner);
            view.ShowDialogueLines(lines, line =>
            {
                if (line.speakerName == "Bu Ratna" && partner != teacher) dialogue.Begin(memet, teacher);
                if (line.speakerName == "Aji" && partner != aji) dialogue.Begin(memet, aji);
                dialogue.Speak(line.speakerName);
            }, () =>
            {
                dialogue.End();
                finished();
            });
        }

        private void SetState(GameState state)
        {
            view.HideModal();
            view.HideGuidanceToast();
            view.SetGameplayVisible(false);
            Cursor.lockState = state == GameState.Quest ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = state == GameState.Quest;
            GameStateManager.Instance?.SetState(state);
        }

        private static DialogueLine Line(string speaker, string text) => new() { speakerName = speaker, text = text };
    }
}
