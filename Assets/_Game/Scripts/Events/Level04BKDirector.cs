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
        private static readonly int Standing = Animator.StringToHash("Base Layer.Locomotion");
        private static readonly int Crying = Animator.StringToHash("Base Layer.Crying");
        private Level04ShadowFight shadows;
        private Level03Voice voice;
        private int round, pauses;
        private bool shadowsBeaten, cardsExplained;
        private bool framingBreakdown, skipArmed, skipBreakdown;
        private float skipHeld;
        private KeyHint skipHint;
        internal bool BreakingDown { get; private set; }
        private Vector3 breakdownDirection;

        private void Start()
        {
            cards.IncorrectSubmitted += RaisePressure;
            shadows = gameObject.AddComponent<Level04ShadowFight>();
            voice = Level03Voice.Attach(gameObject);
            view.UseTutorialDialogue();
            view.EnsureStoryWordCard(Level03PresentationAssets.Load()?.WordCard);
            Talk(aji, new[]
            {
                Line("Memet", "Dengar apa lagi? Aku udah bilang, kamu lempar bukuku dan mau mukul aku."),
                Line("Aji", "Soal buku, kamu benar, Met. Aku lempar karena kesal. Itu salahku. Maaf, ya."),
                Line("Aji", "Tapi aku nggak mau mukul kamu. Waktu itu kamu megangin aku, jadi aku dorong supaya bisa lepas."),
                Line("Bu Ratna", "Fatimah lihat kejadiannya dan sudah cerita ke Ibu. Ceritanya sama seperti Aji."),
                Line("Pak Damar", "Melempar buku tetap tidak boleh, Aji. Tapi kamu berani mengaku. Sekarang giliranmu, Memet."),
                Line("Memet", "Kamu udah bawa semua orang ke sini. Sekarang baru bilang mau denger?")
            }, AskRound);
        }

        private void OnDestroy()
        {
            if (cards) cards.IncorrectSubmitted -= RaisePressure;
        }

        private void LateUpdate()
        {
            if (framingBreakdown) FrameBreakdown();
            if (BreakingDown) ReadSkip();
            if (StoryInput.TalkPressed && GameStateManager.Instance?.CurrentState == GameState.Dialogue) view.AdvanceDialogue();
        }

        private void AskRound()
        {
            string question = round switch
            {
                0 => "Met, siapa yang edit fotoku waktu aku jatuh?",
                1 => "Terus foto itu masuk ke grup. Siapa yang kirim?",
                _ => "Semalam aku takut diketawain lagi, Met. Kalau kamu, takut apa?"
            };
            Talk(aji, new[] { Line("Aji", question) }, () =>
            {
                // A card that went wrong comes back on its own. The taunts of this round are already beaten.
                if (shadowsBeaten) PresentRound();
                else StartCoroutine(FightShadows());
            }, holdShoulder: true);
        }

        // Before Memet can answer, the old taunts in his head have to be knocked away.
        private System.Collections.IEnumerator FightShadows()
        {
            SetState(GameState.Quest);
            HideCursor();
            pressure.SetPressure(RoundPressure, RoundLabel);
            FrameMemet();
            bool won = false;
            yield return shadows.Defend(round, misses => RaisePressure(Level04ShadowFight.MaxMisses - misses, Level04ShadowFight.MaxMisses),
                result => won = result);
            ReleaseFrame();
            shadowsBeaten = won;
            if (won) PresentRound();
            else yield return TakeBreak();
        }

        private void PresentRound()
        {
            SetState(GameState.Quest);
            pressure.SetPressure(RoundPressure, RoundLabel);
            if (cardsExplained) { OpenRound(); return; }
            cardsExplained = true;
            view.ShowWordQuestIntro("Sekarang jawab Aji dengan jujur. Isi tiga kotak, lalu pilih Ucapkan.", OpenRound);
        }

        private void OpenRound()
        {
            var data = rounds[round];
            if (!cards.OpenGuidedResponse(data, CompleteRound, _ => StartCoroutine(TakeBreak())))
                view.ShowCard("Quest Kata", "Lanjutkan percakapan.", CompleteRound);
        }

        private float RoundPressure => round / (float)rounds.Length;
        private string RoundLabel => $"Respons Memet {round + 1}/{rounds.Length}";

        // Every wrong answer pushes the meter closer to full. The last one fills it.
        private void RaisePressure(int attemptsLeft) => RaisePressure(attemptsLeft, Mathf.Max(1, rounds[round].MaxAttempts));

        private void RaisePressure(int attemptsLeft, int attempts)
        {
            pressure.SetPressure(Mathf.Lerp(1f, RoundPressure, attemptsLeft / (float)attempts), RoundLabel);
        }

        // Telling the truth is never punished with a game over. Bu Ratna calms Memet and the question returns.
        private System.Collections.IEnumerator TakeBreak()
        {
            SetState(GameState.Cinematic);
            yield return new WaitUntil(() => pressure.IsFull);
            yield return new WaitForSecondsRealtime(.5f);
            pressure.SetPressure(RoundPressure, "");
            Talk(aji, pauses++ % 2 == 0
                ? new[]
                {
                    Line("Bu Ratna", "Kita berhenti sebentar, ya. Memet, tarik napas dulu."),
                    Line("Memet", "Ejekannya masih kedengeran di kepalaku, Bu."),
                    Line("Bu Ratna", "Di sini nggak ada yang ngetawain kamu. Pelan-pelan saja, ya.")
                }
                : new[]
                {
                    Line("Aji", "Nggak usah buru-buru, Met. Aku tungguin."),
                    Line("Bu Ratna", "Kamu boleh coba lagi kalau sudah siap, Memet.")
                }, AskRound);
        }

        private void CompleteRound()
        {
            var data = rounds[round++];
            shadowsBeaten = false;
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
            SetState(GameState.Quest);
            HideCursor();
            FrameMemet();
            StartCoroutine(WaitForFullPressure());
        }

        private void FrameMemet()
        {
            memetAnimator.applyRootMotion = false;
            // The idle loop stretches its arms halfway through. Stay in the quiet part and breathe slowly instead.
            memetAnimator.Play(Standing, 0, .7f);
            memetAnimator.speed = .2f;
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
        }

        private void ReleaseFrame()
        {
            framingBreakdown = false;
            memetAnimator.speed = 1f;
            breakdownCamera.gameObject.SetActive(false);
        }

        private static void HideCursor()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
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
            float time = Time.unscaledTime * 38f;
            Vector3 shake = breakdownCamera.transform.rotation * new Vector3(Mathf.Sin(time), Mathf.Cos(time * 1.27f), 0f) *
                (.022f * shadows.Shake);
            breakdownCamera.transform.SetPositionAndRotation(focus + breakdownDirection + shake,
                Quaternion.LookRotation(-breakdownDirection, Vector3.up));
        }

        private System.Collections.IEnumerator WaitForFullPressure()
        {
            yield return new WaitUntil(() => pressure.IsFull);
            yield return shadows.BreakFree(BeginOutburst);
        }

        private void BeginOutburst()
        {
            SetState(GameState.Cinematic);
            pressure.SetPressure(1f, "");
            memetAnimator.speed = 1f;
            memetAnimator.CrossFadeInFixedTime(Outburst, .12f);
            BreakingDown = true;
            StartCoroutine(BreakDown());
        }

        private void ReadSkip()
        {
            if (!skipHint) BuildSkipHint();
            bool paused = DialogueReading.IsPaused;
            if (skipHint.gameObject.activeSelf == paused) skipHint.gameObject.SetActive(!paused);
            if (paused) return;
            // The press that started the outburst must be released before it can skip.
            if (!StoryInput.Talk.IsPressed()) { skipArmed = true; skipHeld = 0f; }
            else if (skipArmed) skipHeld += Time.unscaledDeltaTime;
            skipHint.Hold(skipHeld / .8f);
            if (skipHeld < .8f) return;
            skipBreakdown = true;
            voice.Stop();
        }

        private void BuildSkipHint()
        {
            var overlay = new GameObject("Lewati tangisan", typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler));
            overlay.transform.SetParent(transform, false);
            var canvas = overlay.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 470;
            var scaler = overlay.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.Expand;
            skipHint = KeyHint.Skip(overlay.transform, 100);
            var rect = (RectTransform)skipHint.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
            rect.anchoredPosition = new Vector2(-36, -28);
        }

        // Stops while the game is paused and ends early when the player skips.
        private System.Collections.IEnumerator Beat(float seconds)
        {
            while (seconds > 0f && !skipBreakdown)
            {
                yield return null;
                if (!DialogueReading.IsPaused) seconds -= Time.unscaledDeltaTime;
            }
        }

        // The recording in Resources/Voice/Level04Breakdown decides how long a line stays. Seconds is for a line without one.
        private System.Collections.IEnumerator Say(int number, string speaker, string text, float seconds)
        {
            if (skipBreakdown) yield break;
            float recorded = voice.Play($"Level04Breakdown/{number:00}-{speaker.Replace(" ", "")}");
            if (recorded > 0f) seconds = recorded + .25f;
            view.ShowSubtitle(speaker, text, seconds);
            yield return Beat(seconds);
        }

        private System.Collections.IEnumerator BreakDown()
        {
            yield return Say(1, "Memet", "Kalian enak bisa bilang berhenti! Dulu aku minta mereka berhenti, mereka malah ketawa lebih keras!", 4.5f);
            pressure.SetPressure(.24f, "");
            memetAnimator.CrossFadeInFixedTime(Crying, .24f);
            BullyingGame.Audio.StoryMusic.SetTheme(BullyingGame.Audio.StoryMusic.Theme.Home);
            yield return Beat(1.7f);
            pressure.SetPressure(0f, "");
            yield return Say(2, "Memet", "Waktu mereka mulai ketawa di grup… aku lega. Kali ini bukan aku yang mereka ketawain.", 5.6f);
            // The clip is shorter than his two lines and does not loop.
            if (!skipBreakdown) memetAnimator.CrossFadeInFixedTime(Crying, .24f, 0, 0f);
            yield return Say(3, "Memet", "Aku lihat Bima keluar dari grup, Ji. Waktu itu aku bisa berhenti, tapi aku malah lanjut.", 6f);
            yield return Say(4, "Aji", "Makasih udah bilang jujur, Met. Aku masih kepikiran fotonya. Bu, boleh bantu kami supaya kirimannya berhenti di sini?", 6f);
            yield return Say(5, "Pak Damar", "Itu yang saya tunggu, Memet. Perbuatanmu tetap salah, dan kamu harus ikut membereskannya. Tapi kamu tidak sendirian.", 7f);
            yield return Say(6, "Bu Ratna", "Iya. Ibu bantu hentikan penyebarannya. Memet, kalau kamu siap nanti, kamu boleh cerita ke Ibu atau Pak Damar secara pribadi. Sekarang kita ambil waktu dulu.", 8f);
            view.HideGuidanceToast();
            BreakingDown = false;
            if (skipHint) skipHint.gameObject.SetActive(false);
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
