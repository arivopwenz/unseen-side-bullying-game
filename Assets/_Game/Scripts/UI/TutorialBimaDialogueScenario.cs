using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using BullyingGame.Audio;
using BullyingGame.Core;
using BullyingGame.Dialogue;
using BullyingGame.Interaction;
using BullyingGame.Player;
using BullyingGame.Prologue;

namespace BullyingGame.UI
{
    [Serializable]
    public class TutorialDialogueLine
    {
        public Sprite portrait;
        [TextArea(2, 4)]
        public string text;
    }

    /// <summary>
    /// Guided tutorial scenario for the Interact (E / A) step in scene Tutorial:
    /// prompts Aji to talk to Bima, opens Canvas/Dialog with Aji asking Bima
    /// to show/guide him to Kelas VIII A, then completes so the tutorial advances.
    /// </summary>
    public class TutorialBimaDialogueScenario : MonoBehaviour
    {
        [Header("Scene References")]
        [SerializeField] private Transform playerTransform;
        [SerializeField] private Transform bimaTransform;
        [SerializeField] private PlayerInputHandler playerInputHandler;
        [SerializeField] private PlayerMovement playerMovement;
        [SerializeField] private HoverInteraction bimaInteractionPrompt;
        [SerializeField] private TutorialBimaGuide bimaGuide;
        [SerializeField] private TutorialCutsceneTrigger cutsceneTrigger;

        [Header("Dialog UI (Existing Canvas/Dialog)")]
        [SerializeField] private GameObject dialogPanel;
        [SerializeField] private Image portraitImage;
        [SerializeField] private Text dialogueText;
        [SerializeField] private Text interactPromptText;

        [Header("Interaction Settings")]
        [SerializeField, Min(1f)] private float talkRange = 4.0f;
        [SerializeField] private string approachHint = "Dekati Bima untuk berangkat ke Kelas VIII A";
        [SerializeField] private string followObjectiveHint = "Menuju pintu Kelas VIII A untuk mengikuti Bima";
        [SerializeField] private string continueHint = "\n<size=15><i>(Tekan E / A / Enter untuk lanjut)</i></size>";

        [Header("Dialogue Lines (Aji & Bima — Menuju Kelas VIII A)")]
        [SerializeField] private List<TutorialDialogueLine> dialogueLines = new List<TutorialDialogueLine>();

        [Header("Optional Audio")]
        [SerializeField] private AudioClip advanceSfx;
        [SerializeField, Range(0f, 1f)] private float sfxVolume = 0.4f;

        public bool IsScenarioActive => _isRunning;
        public bool IsDialogueOpen => _isDialogueOpen;

        private bool _isRunning;
        private bool _isDialogueOpen;
        private bool _completed;
        private bool _prevPlayerInputEnabled;
        private RectTransform _nextHint;
        private TMPro.TMP_Text _nextHintText;

        private void Awake()
        {
            ApplyStoryStyle();
            if (dialogPanel != null) dialogPanel.SetActive(false);
            if (interactPromptText != null) interactPromptText.gameObject.SetActive(false);
            // Keep Bima's InteractionPrompt hidden until the final E / A tutorial step begins
            if (bimaInteractionPrompt != null) bimaInteractionPrompt.enabled = false;
        }

        // Same dark box and hint chip as the story dialogue in every chapter.
        private void ApplyStoryStyle()
        {
            if (dialogPanel == null || dialogueText == null) return;
            var box = dialogPanel.transform.Find("Canvas utama") as RectTransform;
            if (box == null) return;
            if (box.TryGetComponent<Image>(out var oldBackground)) oldBackground.enabled = false;
            var panel = StoryOverlay.Rect(box, "Latar dialog", Vector2.zero, Vector2.zero);
            panel.anchorMin = Vector2.zero;
            panel.anchorMax = Vector2.one;
            panel.SetAsFirstSibling();
            var tile = panel.gameObject.AddComponent<WordResultTile>();
            tile.Style = WordResultTile.TileStyle.Dialogue;
            tile.raycastTarget = false;
            dialogueText.fontSize = 27;
            dialogueText.resizeTextForBestFit = true;
            dialogueText.resizeTextMinSize = 18;
            dialogueText.resizeTextMaxSize = 27;

            _nextHint = StoryOverlay.Rect(box, "Latar lanjut", new Vector2(-101, -29), new Vector2(202, 50));
            _nextHint.anchorMin = _nextHint.anchorMax = Vector2.right;
            _nextHint.anchoredPosition = new Vector2(-101, -29);
            var chip = _nextHint.gameObject.AddComponent<WordResultTile>();
            chip.Style = WordResultTile.TileStyle.Dialogue;
            chip.raycastTarget = false;
            _nextHintText = StoryOverlay.Text(_nextHint, "Lanjut dialog", "", Vector2.zero, new Vector2(190, 46), 23);
            _nextHintText.alignment = TMPro.TextAlignmentOptions.Center;
            var font = Level03PresentationAssets.Load()?.ObjectiveFont;
            if (font) _nextHintText.font = font;
            _nextHint.gameObject.SetActive(false);
        }

        private void OnDisable()
        {
            ForceCancel();
        }

        /// <summary>
        /// Coroutine yielded by ControlTutorialController during the "interact" (E / A) guided step.
        /// Waits for the player to approach Bima, press E/X, and finish the dialogue.
        /// </summary>
        public IEnumerator RunScenarioRoutine()
        {
            if (playerTransform == null || bimaTransform == null || dialogPanel == null || dialogueLines == null || dialogueLines.Count == 0)
            {
                Debug.LogWarning("[TutorialBimaDialogueScenario] Referensi skenario Bima belum lengkap; melewati skenario.");
                yield break;
            }

            _isRunning = true;
            _isDialogueOpen = false;
            _completed = false;

            // Show Bima's InteractionPrompt (E / A) now that we reached the final interact tutorial step
            if (bimaInteractionPrompt != null)
            {
                bimaInteractionPrompt.enabled = true;
            }

            if (interactPromptText != null)
            {
                interactPromptText.gameObject.SetActive(true);
            }

            // 1. Wait until player is within talkRange of Bima and presses Interact (E / Gamepad A)
            while (!_completed)
            {
                bool canInteractNow = (GameStateManager.Instance == null || GameStateManager.Instance.CurrentState == GameState.Playing) &&
                    (LoadingScreenController.Instance == null || !LoadingScreenController.Instance.IsLoading);

                float dist = Vector3.Distance(playerTransform.position, bimaTransform.position);
                bool inRange = dist <= talkRange;

                if (interactPromptText != null)
                {
                    interactPromptText.gameObject.SetActive(canInteractNow);
                    interactPromptText.text = inRange ? "Bicara dengan Bima" : approachHint;
                }

                if (canInteractNow && inRange && StoryInput.TalkPressed)
                {
                    break;
                }

                yield return null;
            }

            if (interactPromptText != null)
            {
                interactPromptText.gameObject.SetActive(false);
            }

            // 2. Open Canvas/Dialog and play Aji <-> Bima conversation
            yield return PlayDialogueRoutine();

            // Hide Bima's InteractionPrompt after dialogue and arm Triger-Cutscene at Kelas VIII A
            if (bimaInteractionPrompt != null)
            {
                bimaInteractionPrompt.enabled = false;
            }

            if (cutsceneTrigger != null)
            {
                cutsceneTrigger.ArmTrigger();
            }

            if (bimaGuide != null)
            {
                bimaGuide.StartGuiding();
            }

            if (interactPromptText != null && !string.IsNullOrWhiteSpace(followObjectiveHint))
            {
                interactPromptText.text = followObjectiveHint;
                interactPromptText.gameObject.SetActive(true);
            }

            _isRunning = false;
            _completed = true;
        }

        private IEnumerator PlayDialogueRoutine()
        {
            _isDialogueOpen = true;

            // Lock player movement cleanly during dialogue
            if (playerMovement != null)
            {
                playerMovement.SetMoveInput(Vector2.zero);
                playerMovement.SetSprintInput(false);
            }
            if (playerInputHandler != null)
            {
                _prevPlayerInputEnabled = playerInputHandler.enabled;
                playerInputHandler.enabled = false;
            }

            GameStateManager.Instance?.SetState(GameState.Dialogue);
            FaceEachOther();

            if (dialogPanel != null)
            {
                dialogPanel.SetActive(true);
            }

            // Wait one frame + key release so the Interact press that started dialogue doesn't skip line 0
            yield return null;

            for (int i = 0; i < dialogueLines.Count; i++)
            {
                var line = dialogueLines[i];
                if (i == 0) PlaySfx(advanceSfx);
                foreach (string page in DialogueReading.Pages(line?.text))
                {
                    yield return DialogueReading.ReadPage(page, ready => ShowLine(line, page, ready), () =>
                        (GameStateManager.Instance == null || GameStateManager.Instance.CurrentState == GameState.Dialogue)
                        && WasAdvancePressed());
                    UIAudio.Confirm();
                }
            }

            if (dialogPanel != null)
            {
                dialogPanel.SetActive(false);
                BullyingGame.NPC.FaceController.Silence();
            }

            // Wait until advance key is released so it doesn't leak into gameplay
            yield return WaitAdvanceReleased();

            if (playerInputHandler != null)
            {
                playerInputHandler.enabled = _prevPlayerInputEnabled;
            }

            if (GameStateManager.Instance != null && GameStateManager.Instance.CurrentState == GameState.Dialogue)
            {
                GameStateManager.Instance.SetState(GameState.Playing);
            }

            _isDialogueOpen = false;
        }

        private void ShowLine(TutorialDialogueLine line, string page, bool ready)
        {
            if (line == null) return;
            if (line.portrait != null) BullyingGame.NPC.FaceController.Speak(line.portrait.name, page);

            if (portraitImage != null && line.portrait != null)
            {
                portraitImage.sprite = line.portrait;
                portraitImage.preserveAspect = true;
            }

            if (dialogueText != null)
            {
                dialogueText.supportRichText = true;
                dialogueText.text = page + (ready && !_nextHint ? $"\n<size=15><i>{StoryInput.NextHint}</i></size>" : "");
            }

            if (_nextHint)
            {
                _nextHintText.text = StoryInput.NextHint;
                _nextHint.gameObject.SetActive(ready);
            }
        }

        private void FaceEachOther()
        {
            if (playerTransform == null || bimaTransform == null) return;

            Vector3 toBima = bimaTransform.position - playerTransform.position;
            toBima.y = 0f;
            if (toBima.sqrMagnitude > 0.001f)
            {
                playerTransform.rotation = Quaternion.LookRotation(toBima.normalized);
                bimaTransform.rotation = Quaternion.LookRotation(-toBima.normalized);
            }
        }

        private void ForceCancel()
        {
            if (interactPromptText != null) interactPromptText.gameObject.SetActive(false);
            if (dialogPanel != null) dialogPanel.SetActive(false);

            if (_isDialogueOpen && playerInputHandler != null)
            {
                playerInputHandler.enabled = _prevPlayerInputEnabled;
            }

            _isDialogueOpen = false;
            _isRunning = false;
        }

        private static bool WasAdvancePressed()
        {
            bool shortcut = Keyboard.current != null &&
                (Keyboard.current.numpadEnterKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame);
            bool mouse = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
            return StoryInput.TalkPressed || shortcut || mouse;
        }

        private static IEnumerator WaitAdvanceReleased()
        {
            int guard = 0;
            while (guard < 60)
            {
                bool shortcutHeld = Keyboard.current != null &&
                    (Keyboard.current.spaceKey.isPressed || Keyboard.current.numpadEnterKey.isPressed);
                if (!shortcutHeld && !StoryInput.Talk.IsPressed()) yield break;
                guard++;
                yield return null;
            }
        }

        private void PlaySfx(AudioClip clip)
        {
            if (clip == null) return;
            AudioManager.Instance?.PlaySFX(clip, sfxVolume);
        }
    }
}
