using System;
using System.Collections;
using System.Collections.Generic;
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
        [SerializeField] private CanvasGroup questCard;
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
        [SerializeField] private Button editButton, continueButton;
        [SerializeField] private GameObject reviewControls;
        [SerializeField] private CanvasGroup transitionCurtain;

        private enum Phase { Gallery, Introduction, Compose, Review, Sending, Sent }
        private Phase phase;
        private int roundIndex;
        private int selectedPhoto;
        private CursorLockMode previousLock;
        private bool previousVisibility;
        private readonly List<Level03PhonePost> sent = new List<Level03PhonePost>(3);

        private MemeRound Round => rounds[roundIndex];

        private void Start()
        {
            previousLock = Cursor.lockState;
            Level03PhoneExchange.Clear();
            previousVisibility = Cursor.visible;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            for (int i = 0; i < photoButtons.Length; i++)
            {
                int choice = i;
                photoButtons[i].onClick.AddListener(() => SelectPhoto(choice));
            }
            confirmPhoto.onClick.AddListener(ConfirmPhoto);
            nextPhoto.onClick.AddListener(NextRound);
            editButton.onClick.AddListener(EditCaption);
            continueButton.onClick.AddListener(ConfirmReview);
            ShowGallery();
        }

        private void OnDestroy()
        {
            Cursor.lockState = previousLock;
            Cursor.visible = previousVisibility;
        }

        private void ShowGallery()
        {
            phase = Phase.Gallery;
            selectedPhoto = -1;
            closeup.SetComposing(true);
            SetState(GameState.Quest);

            galleryTitle.text = "Pilih foto " + Round.Character;
            galleryProgress.text = $"Putaran {roundIndex + 1} dari {rounds.Length}";
            galleryHint.text = "Pilih satu foto untuk dilampirkan.";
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
            draftStatus.text = "Draf " + Round.Character;
            attachmentCount.text = "";
            gallery.SetActive(true);
            Focus(photoButtons[0]);
        }

        private void SelectPhoto(int index)
        {
            if (phase != Phase.Gallery) return;
            selectedPhoto = index;
            for (int i = 0; i < photoHighlights.Length; i++)
                photoHighlights[i].enabled = i == index;
            galleryHint.text = $"Foto {index + 1} dipilih.";
            confirmPhoto.interactable = true;
            Focus(confirmPhoto);
        }

        private void ConfirmPhoto()
        {
            if (phase != Phase.Gallery || selectedPhoto < 0) return;
            phase = Phase.Introduction;
            memePhoto.sprite = Round.Photos[selectedPhoto];
            memePhoto.enabled = true;
            photoHint.gameObject.SetActive(false);
            attachmentCount.text = "1 foto";
            gallery.SetActive(false);
            closeup.Tap(.75f);
            StartCoroutine(RevealQuestCard());
        }

        private IEnumerator RevealQuestCard()
        {
            questCard.gameObject.SetActive(true);
            float elapsed = 0f;
            const float duration = 1.2f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                questCard.alpha = Mathf.Min(Mathf.SmoothStep(0f, 1f, t / .25f),
                    1f - Mathf.SmoothStep(0f, 1f, (t - .73f) / .27f));
                questCard.transform.localScale = Vector3.one * Mathf.Lerp(.91f, 1.02f, Mathf.SmoothStep(0f, 1f, t));
                yield return null;
            }

            questCard.gameObject.SetActive(false);
            if (puzzle.OpenCaption(Round.Caption, UpdateDraft, ShowReview))
            {
                phase = Phase.Compose;
                draftStatus.text = "Draf " + Round.Character;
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
            closeup.SetComposing(false);
            draftStatus.text = "Draf  •  Grup kelas";
            sentStatus.text = "Kirim";
            sentStatus.alignment = TextAlignmentOptions.MidlineRight;
            sentStatus.gameObject.SetActive(true);
            reviewControls.SetActive(true);
            Focus(continueButton);
        }

        private void EditCaption()
        {
            if (phase != Phase.Review) return;
            phase = Phase.Compose;
            reviewControls.SetActive(false);
            closeup.SetComposing(true);
            draftStatus.text = "Draf " + Round.Character;
            sentStatus.gameObject.SetActive(false);
            puzzle.SetExternalPause(false);
        }

        private void ConfirmReview()
        {
            if (phase != Phase.Review) return;
            phase = Phase.Sending;
            reviewControls.SetActive(false);
            puzzle.ClosePuzzle();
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
            sentStatus.alignment = TextAlignmentOptions.MidlineLeft;
            phase = Phase.Sent;
            sent.Add(new Level03PhonePost(memePhoto.sprite, captionLabel.text));

            if (roundIndex + 1 < rounds.Length)
            {
                nextLabel.text = "Lanjut ke " + rounds[roundIndex + 1].Character;
                nextPhoto.gameObject.SetActive(true);
                Focus(nextPhoto);
            }
            else if (transitionCurtain != null && Application.CanStreamedLevelBeLoaded(Level03PhoneExchange.AjiScene))
            {
                yield return new WaitForSecondsRealtime(1.35f);
                closeup.RevealFace();
                yield return new WaitForSecondsRealtime(1.70f);
                yield return Level03PhoneExchange.Fade(transitionCurtain, 1f, .65f);
                Level03PhoneExchange.Send(sent);
                yield return SceneManager.LoadSceneAsync(Level03PhoneExchange.AjiScene);
            }
        }

        private void NextRound()
        {
            if (phase != Phase.Sent || roundIndex + 1 >= rounds.Length) return;
            roundIndex++;
            ShowGallery();
        }

        private static void Focus(Button button) => EventSystem.current?.SetSelectedGameObject(button.gameObject);
        private static void SetState(GameState state) => GameStateManager.Instance?.SetState(state);
    }
}
