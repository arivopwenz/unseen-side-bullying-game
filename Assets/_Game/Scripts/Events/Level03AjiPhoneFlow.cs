using System.Collections;
using BullyingGame.Core;
using BullyingGame.LevelOne;
using BullyingGame.UI;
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
        private LevelOneView view;
        private int lastReactedPhoto = -1;

        private void Start()
        {
            view = Level03PresentationAssets.CreateView(transform);
            aftermath?.BindView(view);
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
            var loading = LoadingScreenController.Instance;
            while (loading != null && loading.IsLoading) yield return null;
            var inbox = (RectTransform)lockScreen.transform;
            var title = inbox.Find("HP Aji").GetComponent<TMP_Text>();
            var detail = inbox.Find("Tanggal").GetComponent<TMP_Text>();
            title.text = "16:32";
            title.fontSize = 76;
            detail.text = "HP Aji  •  Grup kelas";
            detail.color = new Color32(147, 219, 216, 255);
            var notice = StoryOverlay.Rect(inbox, "Pesan masuk", new Vector2(0, -105), new Vector2(446, 144));
            notice.gameObject.AddComponent<Image>().color = new Color32(35, 69, 82, 255);
            var from = HandsetView.Label(notice, "Memet", 28, 32, new Color32(155, 237, 209, 255));
            var count = HandsetView.Label(notice, $"{posts.Length} foto dan balasan", -24, 34, Color.white);
            from.raycastTarget = count.raycastTarget = false;
            notice.gameObject.SetActive(false);
            yield return Level03PhoneExchange.Fade(curtain, 0f, .72f);
            yield return new WaitForSeconds(.58f);
            phase = Phase.Notification;
            view.SetGameplayVisible(true);
            view.SetTopStoryObjective("Buka pesan baru di grup kelas.");
            notificationAudio.PlayOneShot(messageChime);
            closeup.Notify();
            StartCoroutine(Level03PhoneEffects.Reveal(notice.gameObject));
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
            view.SetTopStoryObjective("Baca kiriman Memet di grup kelas.");
            ShowPhoto();
            StartCoroutine(ReactToPhoto());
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
                if (photo > lastReactedPhoto) StartCoroutine(ReactToPhoto());
                return;
            }

            phase = Phase.Replies;
            closeup.TapSend();
            photoControls.SetActive(false);
            photoThread.SetActive(false);
            replies.SetActive(true);
            view.SetTopStoryObjective("Baca riwayat percakapan grup kelas.");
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

        private IEnumerator ReactToPhoto()
        {
            lastReactedPhoto = photo;
            // The thought is written where these buttons are.
            previous.gameObject.SetActive(false);
            next.gameObject.SetActive(false);
            string thought = photo switch
            {
                0 => "Kemarin bekalnya diambil. Sekarang foto Bima mau dijadiin stiker?",
                1 => "Radit paling nggak suka kalau ada yang ngatain kacamatanya.",
                _ => "Lho… itu aku waktu jatuh. Kok dia masih nyimpen fotonya?"
            };
            yield return Level03PresentationAssets.Monologue(view, "Aji", thought, 4.2f, $"Level03Phone/{Mathf.Min(photo, 2) + 6:00}-Aji");
            previous.gameObject.SetActive(true);
            next.gameObject.SetActive(true);
            previous.interactable = photo > 0;
            next.interactable = true;
            Focus(next);
        }

        private IEnumerator PlayReplies()
        {
            bimaMessage.SetActive(false);
            bimaLeft.SetActive(false);
            raditMessage.SetActive(false);
            raditLeft.SetActive(false);
            typingStatus.gameObject.SetActive(false);
            var memet = aftermath.MemetMessage;
            memet.SetActive(false);
            string lastReply = Body(memet).text;
            threadStatus.text = "Riwayat grup  •  16.30";
            yield return ShowReply(bimaMessage, 77f);
            yield return ShowReply(memet, 218f, "Halah, bercanda doang, Bim.");
            yield return ShowReply(raditMessage, 390f);

            bimaMessage.SetActive(false);
            raditMessage.SetActive(false);
            threadStatus.text = "Balasan di grup kelas";
            yield return ShowReply(memet, 77f, "Serius amat sih kalian.");
            yield return ShowReply(bimaMessage, 245f, "Udah, Dit… percuma. Aku keluar dulu, ya.");
            yield return ShowDeparture(bimaLeft, 383f);
            memet.SetActive(false);
            Move(bimaMessage, 77f);
            Move(bimaLeft, 216f);
            yield return ShowReply(raditMessage, 287f, "Tolong jangan simpan atau sebar foto kami, ya.");
            yield return ShowDeparture(raditLeft, 426f);
            threadStatus.text = "2 anggota keluar";
            Body(memet).text = lastReply;
            Move(memet, 485f);
            phase = Phase.Complete;
            aftermath.Begin(typingStatus);
        }

        private static TMP_Text Body(GameObject bubble) => bubble.transform.Find("Pesan").GetComponent<TMP_Text>();

        private static void Move(GameObject bubble, float top)
        {
            var rect = (RectTransform)bubble.transform;
            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, -top);
        }

        private IEnumerator ShowReply(GameObject message, float top, string text = null)
        {
            message.SetActive(false);
            Move(message, top);
            if (text != null) Body(message).text = text;
            closeup.Tap(.6f);
            yield return Level03PhoneEffects.Reveal(message);
            yield return new WaitForSeconds(text?.Length < 30 ? 2.3f : 3.5f);
        }

        private IEnumerator ShowDeparture(GameObject departure, float top)
        {
            Move(departure, top);
            ShowNotification("Grup kelas", departure.GetComponent<TMP_Text>().text, leaveChime);
            yield return Level03PhoneEffects.Reveal(departure);
            yield return new WaitForSeconds(1.8f);
            notification.SetActive(false);
        }

        private void ShowNotification(string title, string body, AudioClip clip)
        {
            notificationTitle.text = title;
            notificationBody.text = body;
            notification.SetActive(true);
            closeup.Notify();
            notificationAudio.PlayOneShot(clip);
        }

        private static void Focus(Button button) => EventSystem.current?.SetSelectedGameObject(button.gameObject);
    }
}
