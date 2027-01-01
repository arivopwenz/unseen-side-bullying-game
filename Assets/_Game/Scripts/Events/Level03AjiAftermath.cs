using System.Collections;
using BullyingGame.Core;
using BullyingGame.LevelOne;
using BullyingGame.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using BullyingGame.Campaign;
using UnityEngine.UI;

namespace BullyingGame.Events
{
    public sealed class Level03AjiAftermath : MonoBehaviour
    {
        [Header("Pesan Grup")]
        [SerializeField] private GameObject groupThread, memetMessage;

        [Header("Pesan Pribadi")]
        [SerializeField] private GameObject portraitNotice, privateThread, anonymousBadge;
        [SerializeField] private Button fatimahPortrait, action;
        [SerializeField] private Image portrait;
        [SerializeField] private Sprite fatimah, raka, anonymous;
        [SerializeField] private TMP_Text participant, firstMessage, secondMessage, reply, status, actionLabel;

        [Header("Balasan dan Penutup")]
        [SerializeField] private PhoneCloseup closeup;
        [SerializeField] private QuestKataUIController quest;
        [SerializeField] private WordCardData replyPuzzle;
        [SerializeField] private AudioSource notificationAudio;
        [SerializeField] private AudioClip messageChime;
        [SerializeField] private CanvasGroup chapterEnd;
        [SerializeField] private Button continueToSchool;

        private enum Stage { Waiting, Group, Portrait, Fatimah, QuestIntro, Puzzle, Thanked, Raka, Anonymous, Ended }
        private Stage stage;
        private Level03PhoneEffects effects;
        private LevelOneView view;
        private bool replyCardShown;
        private GameObject questBackdrop;

        internal void BindView(LevelOneView presentation) => view = presentation;
        internal GameObject MemetMessage => memetMessage;

        private void Awake()
        {
            fatimahPortrait.onClick.AddListener(OpenFatimah);
            action.onClick.AddListener(Advance);
            if (chapterEnd != null) chapterEnd.gameObject.SetActive(false);
            if (continueToSchool != null) continueToSchool.gameObject.SetActive(false);
            effects = Level03PhoneEffects.Attach(transform);
            quest.IncorrectSubmitted += OnIncorrect;
            quest.PieceEdited += OnPieceEdited;
        }

        internal void Begin(TMP_Text draft)
        {
            if (stage != Stage.Waiting) return;
            stage = Stage.Group;
            StartCoroutine(ShowMemetThenFatimahNotice(draft));
        }

        private IEnumerator ShowMemetThenFatimahNotice(TMP_Text draft)
        {
            yield return new WaitForSeconds(1.25f);
            Chime();
            yield return Level03PhoneEffects.Reveal(memetMessage);
            yield return new WaitForSeconds(3.2f);
            view.SetGameplayVisible(false);
            memetMessage.SetActive(false);
            draft.fontSize = 31;
            draft.color = new Color32(155, 237, 209, 255);
            yield return closeup.UnsentDraft(draft, "Met, kamu keterlaluan!");
            draft.gameObject.SetActive(false);
            closeup.RevealFace();
            effects.SetPressure(new Color(.45f, .024f, .066f), .35f);
            yield return Level03PresentationAssets.Monologue(view, "Aji", "Bima… Radit…", 1.9f, "Level03Phone/09-Aji");
            yield return Level03PresentationAssets.Monologue(view, "Aji", "Aku juga marah. Tapi kalau aku balas sekarang, apa malah makin parah?", 4.4f, "Level03Phone/10-Aji");
            yield return Level03PresentationAssets.Monologue(view, "Aji", "Aku harus gimana…", 2.1f, "Level03Phone/11-Aji");
            yield return new WaitForSeconds(1.2f);
            closeup.ReturnToPhone();
            memetMessage.SetActive(true);
            effects.SetPressure(Color.clear, 0f);
            stage = Stage.Portrait;
            view.SetGameplayVisible(true);
            view?.SetTopStoryObjective("Baca pesan pribadi Fatimah.");
            portraitNotice.SetActive(true);
            closeup.Notify();
            Chime();
            Focus(fatimahPortrait);
        }

        private void OpenFatimah()
        {
            if (stage != Stage.Portrait) return;
            stage = Stage.Fatimah;
            closeup.Tap(.5f);
            portraitNotice.SetActive(false);
            groupThread.SetActive(false);
            StartCoroutine(ReadFatimah());
        }

        private IEnumerator ReadFatimah()
        {
            yield return ReceiveThread("Fatimah", fatimah,
                "Ji, kamu nggak apa-apa? Aku lihat yang Memet kirim tadi.",
                "Aku nggak terusin fotonya. Aku juga udah tanya kabar Bima sama Radit.");
            yield return new WaitForSeconds(3.8f);
            yield return ReceiveThread("Fatimah", fatimah,
                "Kayaknya kita nggak bisa diam terus, Ji. Kamu nggak harus hadapi ini sendirian.",
                "Kalau kamu mau, besok aku temani cerita ke Bu Ratna.", "Balas Fatimah");
        }

        private void Advance()
        {
            switch (stage)
            {
                case Stage.Fatimah: OpenPuzzle(); break;
                case Stage.Thanked: OpenRaka(); break;
                case Stage.Raka: OpenAnonymous(); break;
                case Stage.Anonymous: StartCoroutine(EndChapter()); break;
            }
        }

        private void OpenPuzzle()
        {
            if (!replyCardShown && view != null)
            {
                replyCardShown = true;
                stage = Stage.QuestIntro;
                action.gameObject.SetActive(false);
                view.ShowWordQuestIntro("Susun balasan untuk Fatimah.", OpenPuzzle);
                return;
            }
            if (!quest.OpenPuzzle(replyPuzzle, SendThanks, _ => RetryThanks()))
            {
                stage = Stage.Fatimah;
                view?.SetGameplayVisible(true);
                SetAction("Susun ulang balasan");
                return;
            }
            view?.SetGameplayVisible(false);
            stage = Stage.Puzzle;
            if (!questBackdrop) questBackdrop = Level03PhoneEffects.CreateQuestBackdrop(quest.transform.parent);
            questBackdrop.SetActive(true);
            effects.SetPressure(new Color(.65f, .024f, .066f), 0f);
            GameStateManager.Instance?.SetState(GameState.Quest);
            closeup.Tap(.9f);
            closeup.SetComposing(true);
            action.gameObject.SetActive(false);
            status.text = "Aji sedang menyusun balasan…";
        }

        private void SendThanks()
        {
            RestorePhone();
            stage = Stage.Thanked;
            closeup.TapSend();
            var lines = System.Array.ConvertAll(replyPuzzle.Answer, replyPuzzle.TextFor);
            reply.text = string.Join(" ", lines);
            reply.transform.parent.gameObject.SetActive(true);
            status.text = "Balasan terkirim";
            view?.SetTopStoryObjective("Baca pesan berikutnya.");
            StartCoroutine(NotifyRaka());
        }

        private void RetryThanks()
        {
            RestorePhone();
            stage = Stage.Fatimah;
            status.text = "Balasan belum terkirim.";
            SetAction("Susun ulang balasan");
        }

        private void RestorePhone()
        {
            if (questBackdrop) questBackdrop.SetActive(false);
            view?.SetGameplayVisible(true);
            closeup.SetComposing(false);
            effects.SetPressure(new Color(.65f, .024f, .066f), 0f);
            GameStateManager.Instance?.SetState(GameState.Cinematic);
        }

        private IEnumerator NotifyRaka()
        {
            BullyingGame.Audio.StoryMusic.SetTheme(BullyingGame.Audio.StoryMusic.Theme.Home);
            yield return new WaitForSeconds(4.5f);
            Chime();
            SetAction("Baca pesan Raka");
        }

        private void OpenRaka()
        {
            stage = Stage.Raka;
            closeup.Tap(.85f);
            StartCoroutine(ReadRaka());
        }

        private IEnumerator ReadRaka()
        {
            yield return ReceiveThread("Raka", raka,
                "Ji, besok pas jam istirahat temui aku, ya. Ada yang mau kubicarain.");
            yield return NotifyAnonymous();
        }

        private IEnumerator NotifyAnonymous()
        {
            yield return new WaitForSeconds(5.5f);
            Chime();
            SetAction("Baca pesan baru");
        }

        private void OpenAnonymous()
        {
            BullyingGame.Audio.StoryMusic.SetTheme(BullyingGame.Audio.StoryMusic.Theme.Hope);
            stage = Stage.Anonymous;
            closeup.Tap(.85f);
            StartCoroutine(ReceiveThread("Anonim", anonymous,
                "Hai, Ji. Boleh kenalan? Aku lihat kiriman Memet tadi. Kalau kamu nyaman cerita, apa yang terjadi sebelum itu?",
                "Nggak apa-apa kalau kamu belum siap jawab. Kamu nggak pantas diperlakukan begitu, Ji. Jangan nyerah, ya. Besok kamu boleh minta ditemani.",
                null));
        }

        private IEnumerator EndChapter()
        {
            stage = Stage.Ended;
            view?.SetGameplayVisible(false);
            action.gameObject.SetActive(false);
            closeup.TapSend();
            yield return new WaitForSeconds(.3f);
            GameStateManager.Instance?.SetState(GameState.Result);
            // Saved before the summary, so closing the game there keeps the progress. The button retries a failed save.
            CampaignCheckpoint.AcceptChapterThreePartOne();
            ChapterClosingTransition.PlaySummary(3, choice => CampaignCheckpoint.AcceptChapterThreePartOne() && choice switch
            {
                ChapterChoice.Menu => ChapterSceneFlow.Load("01_MainMenu"),
                ChapterChoice.Replay => ChapterSceneFlow.StartChapter(ChapterSceneFlow.LevelThreeOpening),
                _ => ChapterSceneFlow.Load(Level03PartTwoDirector.SceneName)
            }, part: 1);
        }

        private IEnumerator ReceiveThread(string name, Sprite avatar, string message, string followup = null, string next = null)
        {
            participant.text = name;
            portrait.sprite = avatar;
            anonymousBadge.SetActive(avatar == anonymous);
            action.gameObject.SetActive(false);
            GameObject first = firstMessage.transform.parent.gameObject;
            GameObject second = secondMessage.transform.parent.gameObject;
            first.SetActive(false);
            second.SetActive(false);
            reply.transform.parent.gameObject.SetActive(false);
            privateThread.SetActive(true);
            status.text = name + " sedang mengetik…";
            yield return new WaitForSeconds(2.8f);
            firstMessage.text = message;
            Chime();
            yield return Level03PhoneEffects.Reveal(first);
            if (followup != null)
            {
                yield return new WaitForSeconds(5f);
                secondMessage.text = followup;
                Chime();
                yield return Level03PhoneEffects.Reveal(second);
            }
            status.text = "Dibaca";
            if (next != null)
            {
                yield return new WaitForSeconds(3.4f);
                SetAction(next);
            }
            else if (stage == Stage.Anonymous)
            {
                yield return new WaitForSeconds(9f);
                yield return EndChapter();
            }
        }

        private void OnIncorrect(int remaining)
        {
            if (stage != Stage.Puzzle) return;
            effects.SetPressure(new Color(.65f, .024f, .066f), remaining == 1 ? .57f : 0f);
            effects.Pulse();
        }

        private void OnPieceEdited(int slot)
        {
            if (stage == Stage.Puzzle) closeup.Tap(Mathf.Clamp(slot, 0, 2) / 2f);
        }

        private void OnDestroy()
        {
            if (quest == null) return;
            quest.IncorrectSubmitted -= OnIncorrect;
            quest.PieceEdited -= OnPieceEdited;
        }

        private void SetAction(string label)
        {
            actionLabel.text = label;
            action.gameObject.SetActive(true);
            Focus(action);
        }

        private void Chime() => notificationAudio.PlayOneShot(messageChime);
        private static void Focus(Button button) => EventSystem.current?.SetSelectedGameObject(button.gameObject);
    }
}
