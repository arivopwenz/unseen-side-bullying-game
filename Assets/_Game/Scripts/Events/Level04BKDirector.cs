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
        [SerializeField] private Transform memet, aji, teacher, counselor;
        [SerializeField] private Animator memetAnimator;
        [SerializeField] private CinemachineCamera breakdownCamera;
        [SerializeField] private WordCardData[] rounds;

        private static readonly int Outburst = Animator.StringToHash("Base Layer.Outburst");
        private static readonly int Crying = Animator.StringToHash("Base Layer.Crying");
        private int round, readyFrame;
        private bool ready, framingBreakdown;
        private string outburstKey;
        private Vector3 breakdownDirection;

        private void Start()
        {
            view.UseTutorialDialogue();
            view.EnsureStoryWordCard(Level03PresentationAssets.Load()?.WordCard);
            Talk(aji, new[]
            {
                Line("Memet", "Terus, Ji? Apa yang kamu ketahui tentang diriku? Yang Raka ceritain itu versi dia."),
                Line("Aji", "Raka cerita sedikit. Aku bisa aja salah paham. Kalau kamu mau cerita versi kamu, aku mau dengar. Kita juga bisa minta Bu Ratna kasih waktu buat kamu cerita berdua."),
                Line("Memet", "Kamu udah bawa semua orang ke sini. Sekarang baru bilang mau denger?")
            }, AskRound);
        }

        private void LateUpdate()
        {
            if (framingBreakdown) FrameBreakdown();
            // The hint follows the device when the player switches while it is on screen.
            if (ready && outburstKey != StoryInput.TalkKey) ShowOutburstPrompt();
            if (!StoryInput.TalkPressed) return;
            var state = GameStateManager.Instance?.CurrentState;
            if (ready && state == GameState.Cinematic && Time.frameCount > readyFrame) BeginOutburst();
            else if (state == GameState.Dialogue) view.AdvanceDialogue();
        }

        private void AskRound()
        {
            string question = round switch
            {
                0 => "Met, kenapa kamu edit foto waktu aku jatuh?",
                1 => "Setelah foto itu muncul, apa yang terjadi di grup? Waktu itu kamu pikir kenapa mereka keluar?",
                _ => "Aku sempat mau balas, tapi takut diketawain lagi. Met, siapa yang kirim foto itu? Kamu juga takut?"
            };
            Talk(aji, new[] { Line("Aji", question) }, PresentRound, holdShoulder: true);
        }

        private void PresentRound()
        {
            SetState(GameState.Quest);
            pressure.SetPressure(round / (float)rounds.Length, $"Respons Memet {round + 1}/{rounds.Length}");
            view.ShowWordQuestIntro("Isi tiga kotak dari kiri ke kanan, lalu pilih Ucapkan.", OpenRound);
        }

        private void OpenRound()
        {
            var data = rounds[round];
            if (!cards.OpenGuidedResponse(data, CompleteRound))
                view.ShowCard("Quest Kata", "Lanjutkan percakapan.", CompleteRound);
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
                    Line("Aji", "Aku dengar kamu takut bakal ditertawakan juga. Aku tahu rasanya nunggu HP bunyi dan mikir, siapa lagi yang sudah lihat? Itu yang aku rasain sejak semalam."),
                    Line("Aji", "Aku mau dengar kamu, Met. Dan aku tetap minta satu hal. Tolong bantu kami hentikan fotonya beredar."),
                    Line("Pak Damar", "Kamu sudah mengaku, Memet. Sekarang jelaskan ke saya. Kenapa kamu tega menyebarkan foto temanmu?"),
                    Line("Bu Ratna", "Sebentar, Pak. Memet, kamu boleh ambil waktu. Kami tetap di sini.")
                }, ArmOutburst);
                return;
            }

            Talk(aji, new[] { Line("Memet", data.Response) }, AskRound);
        }

        private void ArmOutburst()
        {
            BullyingGame.Audio.StoryMusic.SetTheme(BullyingGame.Audio.StoryMusic.Theme.Threat);
            SetState(GameState.Cinematic);
            memetAnimator.applyRootMotion = false;
            Vector3 toward = Vector3.ProjectOnPlane(aji.position - memet.position, Vector3.up);
            if (toward.sqrMagnitude < .01f) toward = memet.forward;
            toward.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, toward);
            Vector3 front = toward * 1.85f + Vector3.up * .18f;
            Vector3 focus = memet.position + Vector3.up * 1.02f;
            Vector3 right = front + side * .40f;
            Vector3 left = front - side * .40f;
            breakdownDirection = ShotClear(focus, right) || !ShotClear(focus, left) ? right : left;
            framingBreakdown = true;
            FrameBreakdown();
            breakdownCamera.gameObject.SetActive(true);
            StartCoroutine(WaitForFullPressure());
        }

        private bool ShotClear(Vector3 focus, Vector3 offset)
        {
            foreach (var hit in Physics.SphereCastAll(focus, .10f, offset.normalized, offset.magnitude,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (hit.transform.IsChildOf(memet) || hit.transform.IsChildOf(aji)) continue;
                return false;
            }
            return true;
        }

        private void FrameBreakdown()
        {
            Vector3 toward = Vector3.ProjectOnPlane(aji.position - memet.position, Vector3.up);
            if (toward.sqrMagnitude >= .01f)
            {
                Quaternion facing = Quaternion.LookRotation(toward, Vector3.up);
                memet.rotation = facing;
                if (memetAnimator.transform != memet) memetAnimator.transform.rotation = facing;
            }
            Vector3 focus = memet.position + Vector3.up * 1.02f;
            breakdownCamera.transform.SetPositionAndRotation(focus + breakdownDirection,
                Quaternion.LookRotation(-breakdownDirection, Vector3.up));
        }

        private System.Collections.IEnumerator WaitForFullPressure()
        {
            yield return new WaitUntil(() => pressure.IsFull);
            ShowOutburstPrompt();
            readyFrame = Time.frameCount;
            ready = true;
        }

        private void ShowOutburstPrompt()
        {
            outburstKey = StoryInput.TalkKey;
            pressure.SetPressure(1f, $"[{outburstKey}] Ungkapkan yang kamu tahan");
        }

        private void BeginOutburst()
        {
            ready = false;
            pressure.SetPressure(1f, "");
            memetAnimator.CrossFadeInFixedTime(Outburst, .12f);
            view.ShowCompanionGuidance("Memet", "Kalian enak bisa bilang berhenti! Dulu aku minta mereka berhenti, mereka malah ketawa lebih keras!", 3.5f);
            StartCoroutine(BreakDown());
        }

        private System.Collections.IEnumerator BreakDown()
        {
            yield return new WaitForSecondsRealtime(3.5f);
            view.HideGuidanceToast();
            pressure.SetPressure(.24f, "");
            memetAnimator.CrossFadeInFixedTime(Crying, .24f);
            BullyingGame.Audio.StoryMusic.SetTheme(BullyingGame.Audio.StoryMusic.Theme.Home);
            yield return new WaitForSecondsRealtime(1.7f);
            pressure.SetPressure(0f, "");
            view.ShowCompanionGuidance("Memet", "Waktu mereka mulai ketawa di grup… aku lega. Kali ini bukan aku yang mereka ketawain.", 5.6f);
            yield return new WaitForSecondsRealtime(5.6f);
            view.ShowCompanionGuidance("Memet", "Aku yang kirim fotonya, Ji. Aku lihat Bima keluar. Waktu itu aku bisa berhenti, tapi aku malah lanjut.", 6f);
            yield return new WaitForSecondsRealtime(6f);
            view.ShowCompanionGuidance("Aji", "Makasih udah bilang jujur, Met. Aku masih kepikiran fotonya. Bu, boleh bantu kami supaya kirimannya berhenti di sini?", 6f);
            yield return new WaitForSecondsRealtime(6f);
            view.ShowCompanionGuidance("Pak Damar", "Itu yang saya tunggu, Memet. Perbuatanmu tetap salah, dan kamu harus ikut membereskannya. Tapi kamu tidak sendirian.", 7f);
            yield return new WaitForSecondsRealtime(7f);
            view.ShowCompanionGuidance("Bu Ratna", "Iya. Ibu bantu hentikan penyebarannya. Memet, kalau kamu siap nanti, kamu boleh cerita ke Ibu atau Pak Damar secara pribadi. Sekarang kita ambil waktu dulu.", 8f);
            yield return new WaitForSecondsRealtime(8f);
            view.HideGuidanceToast();
            PlayEnding();
        }

        private void PlayEnding()
        {
            if (ChapterSceneFlow.Load(Level04RoomCutscene.EndingSceneName)) return;
            view.ShowNotice("Perpindahan tertunda", "Penutup ruang BK belum bisa dibuka.",
                new[] { "Coba lagi", "Menu utama" }, choice =>
                {
                    if (choice == 0) PlayEnding();
                    else ChapterSceneFlow.Load("01_MainMenu");
                });
        }

        private void Talk(Transform partner, DialogueLine[] lines, System.Action finished, bool holdShoulder = false)
        {
            SetState(GameState.Dialogue);
            dialogue.Begin(memet, partner, holdShoulder);
            Transform framedPartner = partner;
            view.ShowDialogueLines(lines, line =>
            {
                Transform next = line.speakerName == "Bu Ratna" ? teacher :
                    line.speakerName == "Pak Damar" && counselor ? counselor :
                    line.speakerName == "Aji" ? aji : framedPartner;
                if (next != framedPartner)
                {
                    dialogue.Begin(memet, next, holdShoulder);
                    framedPartner = next;
                }
                dialogue.Speak(line.speakerName);
            }, () =>
            {
                if (holdShoulder) dialogue.HoldShot();
                else dialogue.End();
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
