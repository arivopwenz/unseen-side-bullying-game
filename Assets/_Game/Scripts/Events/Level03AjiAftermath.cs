using System.Collections;
using BullyingGame.Core;
using BullyingGame.LevelOne;
using BullyingGame.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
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
        [SerializeField] private CanvasGroup curtain, chapterEnd;
        [SerializeField] private Button continueToSchool;

        private enum Stage { Waiting, Group, Portrait, Fatimah, Puzzle, Thanked, Raka, Anonymous, Ended }
        private Stage stage;

        private void Awake()
        {
            fatimahPortrait.onClick.AddListener(OpenFatimah);
            action.onClick.AddListener(Advance);
            if (continueToSchool != null) continueToSchool.onClick.AddListener(ContinueToSchool);
        }

        internal void Begin()
        {
            if (stage != Stage.Waiting) return;
            stage = Stage.Group;
            StartCoroutine(ShowMemetThenFatimahNotice());
        }

        private IEnumerator ShowMemetThenFatimahNotice()
        {
            yield return new WaitForSecondsRealtime(.66f);
            memetMessage.SetActive(true);
            Chime();
            yield return new WaitForSecondsRealtime(3.1f);
            stage = Stage.Portrait;
            portraitNotice.SetActive(true);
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
            ShowThread("Fatimah", fatimah,
                "Ji, aku lihat yang terjadi di grup. Kamu pasti capek menghadapi semua itu.",
                "Kalau kamu mau, besok aku temani bicara sama Bu Ratna.");
            SetAction("Balas Fatimah");
        }

        private void Advance()
        {
            switch (stage)
            {
                case Stage.Fatimah: OpenPuzzle(); break;
                case Stage.Thanked: OpenRaka(); break;
                case Stage.Raka: StartCoroutine(OpenAnonymous()); break;
                case Stage.Anonymous: StartCoroutine(EndChapter()); break;
            }
        }

        private void OpenPuzzle()
        {
            if (!quest.OpenPuzzle(replyPuzzle, SendThanks, _ => RetryThanks())) return;
            stage = Stage.Puzzle;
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
            closeup.SetComposing(false);
            GameStateManager.Instance?.SetState(GameState.Cinematic);
        }

        private IEnumerator NotifyRaka()
        {
            yield return new WaitForSecondsRealtime(1.5f);
            Chime();
            SetAction("Baca pesan Raka");
        }

        private void OpenRaka()
        {
            stage = Stage.Raka;
            closeup.Tap(.85f);
            ShowThread("Raka", raka, "Ji, besok pas jam istirahat temui aku, ya. Ada yang mau kubicarain.");
            status.text = "Dibaca";
            action.gameObject.SetActive(false);
            StartCoroutine(NotifyAnonymous());
        }

        private IEnumerator NotifyAnonymous()
        {
            yield return new WaitForSecondsRealtime(2.4f);
            Chime();
            SetAction("Baca pesan baru");
        }

        private IEnumerator OpenAnonymous()
        {
            stage = Stage.Anonymous;
            action.gameObject.SetActive(false);
            closeup.Tap(.85f);
            ShowThread("Anonim", anonymous,
                "Hai, Ji. Boleh kenalan? Aku lihat kiriman Memet tadi. Kalau kamu nyaman cerita, apa yang terjadi sebelum itu?");
            status.text = "Anonim sedang mengetik…";
            yield return new WaitForSecondsRealtime(2.5f);
            secondMessage.text = "Nggak apa-apa kalau kamu belum siap jawab. Kamu nggak pantas diperlakukan begitu, Ji. Jangan nyerah, ya. Besok kamu boleh minta ditemani.";
            secondMessage.transform.parent.gameObject.SetActive(true);
            status.text = "Dibaca";
            Chime();
            yield return new WaitForSecondsRealtime(2.2f);
            SetAction("Selesai membaca");
        }

        private IEnumerator EndChapter()
        {
            stage = Stage.Ended;
            action.gameObject.SetActive(false);
            closeup.TapSend();
            yield return new WaitForSecondsRealtime(.3f);
            curtain.blocksRaycasts = true;
            yield return Level03PhoneExchange.Fade(curtain, 1f, 1f);
            GameStateManager.Instance?.SetState(GameState.Result);
            chapterEnd.gameObject.SetActive(true);
            yield return Level03PhoneExchange.Fade(chapterEnd, 1f, .58f);
            if (continueToSchool != null)
            {
                continueToSchool.interactable = true;
                Focus(continueToSchool);
            }
        }

        private void ContinueToSchool()
        {
            if (stage != Stage.Ended || !continueToSchool.interactable) return;
            continueToSchool.interactable = false;
            SceneManager.LoadSceneAsync(Level03PartTwoDirector.SceneName);
        }

        private void ShowThread(string name, Sprite avatar, string message, string followup = null)
        {
            participant.text = name;
            portrait.sprite = avatar;
            anonymousBadge.SetActive(avatar == anonymous);
            firstMessage.text = message;
            secondMessage.text = followup ?? string.Empty;
            secondMessage.transform.parent.gameObject.SetActive(followup != null);
            reply.transform.parent.gameObject.SetActive(false);
            status.text = string.Empty;
            privateThread.SetActive(true);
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
