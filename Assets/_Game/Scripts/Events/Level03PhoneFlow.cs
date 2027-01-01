using System;
using System.Collections;
using System.Collections.Generic;
using BullyingGame.Audio;
using BullyingGame.Core;
using BullyingGame.LevelOne;
using BullyingGame.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BullyingGame.Events
{
    public sealed class Level03PhoneFlow : MonoBehaviour
    {
        [Serializable]
        private sealed class MemeRound
        {
            [SerializeField] private string character;
            [SerializeField] private Sprite[] photos;
            [SerializeField] private WordCardData caption;

            public string Character => character;
            public Sprite[] Photos => photos;
            public WordCardData Caption => caption;
        }

        [Header("Quest Kata")]
        [SerializeField] private QuestKataUIController puzzle;
        [SerializeField] private MemeRound[] rounds;

        [Header("Pilihan foto")]
        [SerializeField] private GameObject gallery;
        [SerializeField] private TMP_Text galleryTitle, galleryHint, galleryProgress;
        [SerializeField] private Button[] photoButtons;
        [SerializeField] private Image[] photoThumbnails, photoHighlights;
        [SerializeField] private Button confirmPhoto, nextPhoto;
        [SerializeField] private TMP_Text nextLabel;

        [Header("Layar HP")]
        [SerializeField] private PhoneCloseup closeup;
        [SerializeField] private TMP_Text captionLabel, draftStatus, sentStatus, photoHint, attachmentCount;
        [SerializeField] private Image memePhoto;
        [SerializeField] private Button continueButton;
        [SerializeField] private GameObject reviewControls;
        [SerializeField] private CanvasGroup transitionCurtain;

        private enum Phase { Gallery, Introduction, Compose, Retry, Review, Sending, Sent }
        private Phase phase;
        private int roundIndex;
        private int selectedPhoto;
        private CursorLockMode previousLock;
        private bool previousVisibility;
        private readonly List<Level03PhonePost> sent = new List<Level03PhonePost>(3);

        private Level03PhoneEffects effects;
        private GameObject questBackdrop;
        private TMP_Text titleShadow;
        private TMP_Text lesson;
        private GameOverUIController failure;
        private LevelOneView view;

        private MemeRound Round => rounds[roundIndex];

        private string Lesson => Round.Character switch
        {
            "Bima" => "Julukan yang membuat Bima jadi bahan tertawaan termasuk perundungan.",
            "Radit" => "Mengejek penglihatan Radit karena ia berkacamata termasuk perundungan.",
            _ => "Menertawakan Aji saat jatuh tetap menyakitkan meski disebut bercanda."
        };

        private void Start()
        {
            effects = Level03PhoneEffects.Attach(transform);
            view = Level03PresentationAssets.CreateView(transform);
            previousLock = Cursor.lockState;
            Level03PhoneExchange.Clear();
            previousVisibility = Cursor.visible;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            // Keep the physical phone visible beside the same blue quest artwork as the intro.
            questBackdrop = Level03PhoneEffects.CreateQuestBackdrop(gallery.transform.parent);
            titleShadow = Instantiate(galleryTitle, galleryTitle.transform.parent);
            titleShadow.transform.SetAsFirstSibling();
            titleShadow.rectTransform.anchoredPosition += Vector2.down * 9f;
            titleShadow.color = new Color32(16, 39, 79, 255);
            lesson = Instantiate(galleryHint, gallery.transform);
            lesson.name = "Pelajari tanda perundungan";
            lesson.rectTransform.anchoredPosition = new Vector2(0, -286);
            lesson.rectTransform.sizeDelta = new Vector2(960, 147);
            lesson.enableAutoSizing = true;
            lesson.fontSizeMin = 26;
            lesson.fontSizeMax = 36;
            lesson.alignment = TextAlignmentOptions.Center;
            lesson.raycastTarget = false;
            ((RectTransform)confirmPhoto.transform).anchoredPosition = new Vector2(0, -417);
            for (int i = 0; i < photoButtons.Length; i++)
            {
                int choice = i;
                photoButtons[i].onClick.AddListener(() => SelectPhoto(choice));
            }
            confirmPhoto.onClick.AddListener(ConfirmPhoto);
            nextPhoto.onClick.AddListener(NextRound);
            continueButton.onClick.AddListener(ConfirmReview);
            puzzle.UseCaptionFrames(confirmPhoto, continueButton, nextPhoto);
            if (sentStatus.GetComponent<CanvasGroup>() == null)
                sentStatus.gameObject.AddComponent<CanvasGroup>();
            phase = Phase.Introduction;
            gallery.SetActive(false);
            SetState(GameState.Cinematic);
            StartCoroutine(BeginMission());
        }

        private void OnDestroy()
        {
            Cursor.lockState = previousLock;
            Cursor.visible = previousVisibility;
        }

        private IEnumerator BeginMission()
        {
            var loading = LoadingScreenController.Instance;
            while (loading != null && loading.IsLoading) yield return null;
            view.ShowWordQuestIntro("Periksa pesan Memet.\nCari ejekan dan ajakan menyebarkan foto teman.", ShowGallery);
        }

        private void ShowGallery()
        {
            phase = Phase.Gallery;
            selectedPhoto = -1;
            closeup.SetComposing(true);
            SetState(GameState.Quest);
            view.SetGameplayVisible(false);

            string name = Round.Character.ToUpperInvariant();
            titleShadow.text = $"FOTO {name}";
            galleryTitle.text = $"FOTO <color=#FFD34A>{name}</color>";
            galleryProgress.text = $"Putaran {roundIndex + 1} dari {rounds.Length}";
            galleryHint.text = "Pilih satu foto, lalu periksa kata-kata Memet.";
            lesson.text = $"<color=#FFD34A>Kenali perundungan</color>\n{Lesson}";
            for (int i = 0; i < photoButtons.Length; i++)
            {
                photoThumbnails[i].sprite = Round.Photos[i];
                photoHighlights[i].enabled = false;
            }
            confirmPhoto.interactable = false;
            nextPhoto.gameObject.SetActive(false);
            reviewControls.SetActive(false);
            sentStatus.gameObject.SetActive(false);
            memePhoto.enabled = false;
            memePhoto.sprite = null;
            photoHint.gameObject.SetActive(true);
            photoHint.text = "Foto belum dilampirkan";
            captionLabel.text = "";
            draftStatus.text = "Draf Memet";
            attachmentCount.text = "";
            questBackdrop.SetActive(true);
            gallery.SetActive(true);
            Focus(photoButtons[0]);
        }

        private void SelectPhoto(int index)
        {
            if (phase != Phase.Gallery) return;
            selectedPhoto = index;
            memePhoto.sprite = Round.Photos[index];
            memePhoto.enabled = true;
            photoHint.gameObject.SetActive(false);
            attachmentCount.text = "1 foto";
            closeup.Tap(index / 2f);
            for (int i = 0; i < photoHighlights.Length; i++)
                photoHighlights[i].enabled = i == index;
            galleryHint.text = $"Cari satu tanda perundungan di tiap kolom.\n<color=#FFD34A>{Round.Caption.TimeLimitSeconds:0} detik   /   {Round.Caption.MaxAttempts} kesempatan</color>";
            galleryHint.enableAutoSizing = true;
            galleryHint.fontSizeMin = 28;
            galleryHint.fontSizeMax = 38;
            confirmPhoto.interactable = true;
            Focus(confirmPhoto);
        }

        private void ConfirmPhoto()
        {
            if (phase != Phase.Gallery || selectedPhoto < 0) return;
            phase = Phase.Introduction;
            gallery.SetActive(false);
            closeup.Tap(.75f);
            closeup.SetEmphasis(.42f);
            effects.SetPressure(new Color(.19f, .025f, .08f), .30f);
            effects.Pulse();
            StoryMusic.SetTheme(StoryMusic.Theme.Threat);
            if (puzzle.OpenCaption(Round.Caption, UpdateDraft, ShowReview, ShowRetry))
            {
                phase = Phase.Compose;
                draftStatus.text = "Draf Memet";
            }
            else ShowGallery();
        }

        private void UpdateDraft(string caption, int slot)
        {
            captionLabel.text = caption;
            closeup.Tap(Mathf.Clamp(slot, 0, 2) / 2f);
        }

        private void ShowReview()
        {
            if (phase != Phase.Compose) return;
            phase = Phase.Review;
            questBackdrop.SetActive(false);
            closeup.SetComposing(false);
            draftStatus.text = "Draf Memet";
            view.SetGameplayVisible(true);
            view.SetTopStoryObjective(Round.Caption.Feedback);
            sentStatus.text = "Perundungan terdeteksi";
            sentStatus.alignment = TextAlignmentOptions.MidlineRight;
            sentStatus.gameObject.SetActive(true);
            reviewControls.SetActive(true);
            Focus(continueButton);
        }

        private void ShowRetry(QuestFailureReason reason)
        {
            if (phase != Phase.Compose) return;
            phase = Phase.Retry;
            questBackdrop.SetActive(false);
            closeup.SetComposing(false);
            captionLabel.text = "";
            draftStatus.text = "Draf belum diperiksa";
            string tip = Lesson + "\nCari juga ajakan menyebarkan foto tanpa izin.";
            if (!failure && Level03PresentationAssets.Load()?.PhoneFailure is { } prefab)
                failure = Instantiate(prefab);
            if (failure && failure.TryShow(QuestFailureType.Word, reason, () =>
                {
                    NextRound();
                    return phase == Phase.Compose;
                }, tip)) return;
            view.SetGameplayVisible(true);
            view.SetTopStoryObjective(reason == QuestFailureReason.TimeExpired
                ? "Waktu habis. " + Lesson
                : "Kesempatan habis. " + Lesson);
            nextLabel.text = "Coba lagi";
            nextPhoto.gameObject.SetActive(true);
            Focus(nextPhoto);
        }

        private void ConfirmReview()
        {
            if (phase != Phase.Review) return;
            phase = Phase.Sending;
            reviewControls.SetActive(false);
            view.SetGameplayVisible(false);
            sentStatus.gameObject.SetActive(false);
            SetState(GameState.Cinematic);
            StartCoroutine(MemetSends());
        }

        private IEnumerator MemetSends()
        {
            yield return new WaitForSecondsRealtime(.40f);
            closeup.TapSend();
            yield return new WaitForSecondsRealtime(.16f);
            draftStatus.text = "Memet";
            attachmentCount.text = $"{roundIndex + 1}/{rounds.Length}";
            sentStatus.text = "Terkirim ke Grup kelas";
            effects.SetPressure(new Color(.34f, .025f, .07f), .38f);
            effects.Pulse();
            yield return Level03PhoneEffects.Reveal(sentStatus.gameObject);
            sentStatus.alignment = TextAlignmentOptions.MidlineLeft;
            sent.Add(new Level03PhonePost(memePhoto.sprite, captionLabel.text));
            bool last = roundIndex + 1 >= rounds.Length;
            string thought = roundIndex switch
            {
                0 => "Hehe. Biasanya Raka paling dulu ketawa.",
                1 => "Kok belum ada yang balas? Coba satu lagi, deh.",
                _ => "Nah, yang ini pasti bikin mereka ketawa."
            };
            yield return Level03PresentationAssets.Monologue(view, "Memet", thought, 3.8f, $"Level03Phone/{Mathf.Min(roundIndex, 2) + 1:00}-Memet");
            phase = Phase.Sent;

            if (!last)
            {
                view.SetGameplayVisible(false);
                nextLabel.text = "Lanjut ke " + rounds[roundIndex + 1].Character;
                nextPhoto.gameObject.SetActive(true);
                Focus(nextPhoto);
            }
            else
            {
                yield return AfterThePosts();
                yield return SwitchToAji();
            }
        }

        private IEnumerator AfterThePosts()
        {
            // Aji will read the full exchange later. Here Memet sees what is left of it.
            StoryMusic.SetTheme(StoryMusic.Theme.Home);
            sentStatus.text = "Beberapa saat kemudian…";
            yield return new WaitForSecondsRealtime(1.5f);
            memePhoto.enabled = false;
            attachmentCount.text = "";
            draftStatus.text = "Grup kelas";
            captionLabel.text = "Bima keluar dari grup.";
            sentStatus.text = "";
            var message = (RectTransform)memePhoto.transform.parent;
            message.GetComponent<Image>().color = new Color32(30, 65, 72, 255);
            photoHint.text = "";
            photoHint.gameObject.SetActive(true);
            photoHint.rectTransform.sizeDelta = new Vector2(394f, 260f);
            photoHint.color = Color.white;
            closeup.Notify();
            yield return new WaitForSecondsRealtime(1.3f);
            captionLabel.text += "\nRadit keluar dari grup.";
            closeup.Notify();
            yield return new WaitForSecondsRealtime(1f);
            closeup.TapSend();
            photoHint.text = "<color=#95EDDA>Memet</color>\nLah, malah pada keluar. Baper banget.";
            yield return new WaitForSecondsRealtime(2.3f);
            sentStatus.text = "Draf • Belum dikirim";
            photoHint.fontSize = 40;
            yield return closeup.UnsentDraft(photoHint, "Maaf, aku…");
            sentStatus.text = "Draf dihapus";
            closeup.RevealFace();
            yield return new WaitForSecondsRealtime(.8f);
            yield return Level03PresentationAssets.Monologue(view, "Memet", "Kok… malah pada keluar?", 2.3f, "Level03Phone/04-Memet");
            closeup.LowerPhone();
            yield return Level03PresentationAssets.Monologue(view, "Memet", "Padahal aku cuma pengin mereka ketawa…", 3f, "Level03Phone/05-Memet");
            yield return new WaitForSecondsRealtime(.75f);
        }

        private IEnumerator SwitchToAji()
        {
            phase = Phase.Sending;
            nextPhoto.gameObject.SetActive(false);
            view.SetGameplayVisible(false);
            if (transitionCurtain != null)
            {
                var ownerCanvas = transitionCurtain.GetComponentInParent<Canvas>(true);
                if (ownerCanvas != null) ownerCanvas.sortingOrder = 9997;
                yield return Level03PhoneExchange.Fade(transitionCurtain, 1f, .65f);
            }
            Level03PhoneExchange.Send(sent);
            if (ChapterSceneFlow.Load(Level03PhoneExchange.AjiScene)) yield break;

            if (transitionCurtain != null)
                yield return Level03PhoneExchange.Fade(transitionCurtain, 0f, .45f);
            phase = Phase.Sent;
            view.SetGameplayVisible(true);
            view.SetTopStoryObjective("HP Aji belum bisa dibuka.");
            nextLabel.text = "Coba lagi";
            nextPhoto.gameObject.SetActive(true);
            Focus(nextPhoto);
        }

        private void NextRound()
        {
            if (phase == Phase.Retry)
            {
                nextPhoto.gameObject.SetActive(false);
                view.SetGameplayVisible(false);
                questBackdrop.SetActive(true);
                closeup.SetComposing(true);
                phase = Phase.Gallery;
                ConfirmPhoto();
                return;
            }
            if (phase != Phase.Sent) return;
            if (roundIndex + 1 >= rounds.Length)
            {
                StartCoroutine(SwitchToAji());
                return;
            }
            roundIndex++;
            effects.SetPressure(new Color(.19f, .025f, .08f), 0f);
            closeup.SetEmphasis(0f);
            ShowGallery();
        }

        private static void Focus(Button button) => EventSystem.current?.SetSelectedGameObject(button.gameObject);
        private static void SetState(GameState state) => GameStateManager.Instance?.SetState(state);
    }
}
