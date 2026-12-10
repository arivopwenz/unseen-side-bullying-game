using System.Collections;
using BullyingGame.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BullyingGame.Events
{
    public sealed class Level03AjiPhoneFlow : MonoBehaviour
    {
        [Header("HP Aji")]
        [SerializeField] private PhoneCloseup closeup;
        [SerializeField] private CanvasGroup curtain;
        [SerializeField] private GameObject lockScreen, photoThread, replies;
        [SerializeField] private TMP_Text sender, caption, photoIndex;
        [SerializeField] private Image attachment;

        [Header("Notifikasi dan tombol")]
        [SerializeField] private GameObject notification;
        [SerializeField] private TMP_Text notificationTitle, notificationBody;
        [SerializeField] private Button openChat, previous, next;
        [SerializeField] private TMP_Text nextLabel;
        [SerializeField] private GameObject photoControls;
        [SerializeField] private AudioSource notificationAudio;
        [SerializeField] private AudioClip messageChime, leaveChime;
        [SerializeField] private GameObject bimaMessage, bimaLeft, raditMessage, raditLeft;
        [SerializeField] private TMP_Text typingStatus, threadStatus;
        [SerializeField] private Level03AjiAftermath aftermath;

        [Header("Preview scene langsung dari Editor")]
        [SerializeField] private Sprite[] previewPhotos;
        [SerializeField] private string[] previewCaptions;

        private enum Phase { Intro, Notification, Reading, Replies, Complete }
        private Phase phase;
        private Level03PhonePost[] posts;
        private int photo;
        private CursorLockMode previousLock;
        private bool previousVisibility;

        private void Start()
        {
            previousLock = Cursor.lockState;
            previousVisibility = Cursor.visible;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            GameStateManager.Instance?.SetState(GameState.Cinematic);

            posts = Level03PhoneExchange.Receive();
            if (posts == null || posts.Length == 0)
            {
                posts = new Level03PhonePost[previewPhotos.Length];
                for (int i = 0; i < posts.Length; i++)
                    posts[i] = new Level03PhonePost(previewPhotos[i], previewCaptions[i]);
            }

            openChat.onClick.AddListener(OpenChat);
            previous.onClick.AddListener(PreviousPhoto);
            next.onClick.AddListener(NextPhoto);
            StartCoroutine(Arrive());
        }

        private void OnDestroy()
        {
            Cursor.lockState = previousLock;
            Cursor.visible = previousVisibility;
        }

        private IEnumerator Arrive()
        {
            yield return Level03PhoneExchange.Fade(curtain, 0f, .72f);
            yield return new WaitForSecondsRealtime(.58f);
            phase = Phase.Notification;
            ShowNotification("Memet  •  Grup kelas", $"{posts.Length} foto baru", messageChime);
            openChat.gameObject.SetActive(true);
            Focus(openChat);
        }

        private void OpenChat()
        {
            if (phase != Phase.Notification) return;
            phase = Phase.Reading;
            closeup.TapSend();
            notification.SetActive(false);
            openChat.gameObject.SetActive(false);
            lockScreen.SetActive(false);
            photoThread.SetActive(true);
            photoControls.SetActive(true);
            ShowPhoto();
            Focus(next);
        }

        private void PreviousPhoto()
        {
            if (phase != Phase.Reading || photo == 0) return;
            photo--;
            closeup.Tap(.15f);
            ShowPhoto();
        }

        private void NextPhoto()
        {
            if (phase != Phase.Reading) return;
            if (photo + 1 < posts.Length)
            {
                photo++;
                closeup.Tap(.9f);
                ShowPhoto();
                return;
            }

            phase = Phase.Replies;
            closeup.TapSend();
            photoControls.SetActive(false);
            photoThread.SetActive(false);
            replies.SetActive(true);
            StartCoroutine(PlayReplies());
        }

        private void ShowPhoto()
        {
            var post = posts[photo];
            attachment.sprite = post.Photo;
            attachment.enabled = post.Photo != null;
            caption.text = post.Caption;
            sender.text = "Memet";
            photoIndex.text = $"{photo + 1}/{posts.Length}";
            previous.interactable = photo > 0;
            nextLabel.text = photo + 1 < posts.Length ? "Foto berikutnya" : "Lihat chat";
        }

        private IEnumerator PlayReplies()
        {
            yield return new WaitForSecondsRealtime(.52f);
            yield return ShowReply("Bima", bimaMessage, bimaLeft);
            yield return new WaitForSecondsRealtime(1.05f);
            yield return ShowReply("Radit", raditMessage, raditLeft);
            yield return new WaitForSecondsRealtime(1.25f);
            notification.SetActive(false);
            threadStatus.text = "2 anggota keluar";
            phase = Phase.Complete;
            aftermath?.Begin();
        }

        private IEnumerator ShowReply(string author, GameObject message, GameObject departure)
        {
            typingStatus.text = author + " sedang mengetik…";
            typingStatus.gameObject.SetActive(true);
            ShowNotification("Grup kelas", typingStatus.text, messageChime);
            yield return new WaitForSecondsRealtime(1.35f);
            notification.SetActive(false);
            typingStatus.gameObject.SetActive(false);
            message.SetActive(true);
            yield return new WaitForSecondsRealtime(2.25f);
            departure.SetActive(true);
            ShowNotification("Grup kelas", author + " keluar dari grup.", leaveChime);
            yield return new WaitForSecondsRealtime(1.25f);
            notification.SetActive(false);
        }

        private void ShowNotification(string title, string body, AudioClip clip)
        {
            notificationTitle.text = title;
            notificationBody.text = body;
            notification.SetActive(true);
            notificationAudio.PlayOneShot(clip);
        }

        private static void Focus(Button button) => EventSystem.current?.SetSelectedGameObject(button.gameObject);
    }
}
