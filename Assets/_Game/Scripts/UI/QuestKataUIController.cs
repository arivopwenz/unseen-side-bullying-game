using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;
using BullyingGame.Core;
using BullyingGame.LevelOne;

namespace BullyingGame.UI
{
    public enum QuestKataState
    {
        Hidden,
        Opening,
        Active,
        Validating,
        Succeeded,
        Failed,
        Closing
    }

    [Serializable]
    public class QuestKataColumnBinding
    {
        public Image slotImage;
        public Button slotButton;
        public Text slotLegacyText;
        public TMP_Text slotTmpText;
        public UICornerSelectIndicator slotIndicator;
        public RectTransform[] optionRects = new RectTransform[3];
        public Image[] optionImages = new Image[3];
        public Button[] optionButtons = new Button[3];
        public Text[] optionLegacyTexts = new Text[3];
        public TMP_Text[] optionTmpTexts = new TMP_Text[3];
        public UICornerSelectIndicator[] optionIndicators = new UICornerSelectIndicator[3];
    }

    /// <summary>
    /// Reusable UI presenter & attempt controller for CanvasQuest/QuestKata (3 slots x 3 puzzle pieces).
    /// - Physical puzzle-piece snap: placing an option moves the actual puzzle piece RectTransform on the
    ///   same Canvas directly into its column's Slot socket, and glides it back to its home row on remove/swap/reset.
    /// - Uses UICornerSelectIndicator components for crisp 4-corner selection brackets (┌ ┐ └ ┘).
    /// - Supports Gamepad/Keyboard/Click Select-First ("pilih dulu lalu pasang ke slot") AND Mouse Drag-and-Drop.
    /// </summary>
    public class QuestKataUIController : MonoBehaviour
    {
        [Header("Root & Containers")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private CanvasGroup panelCanvasGroup;
        [SerializeField] private Transform dragOverlayRoot;

        [Header("Header & Instruction")]
        [SerializeField] private Image titleImage;
        [SerializeField] private Text instructionLegacyText;
        [SerializeField] private TMP_Text instructionTmpText;
        [SerializeField] private string defaultInstruction = "Pilih satu keping kata lalu pasangkan ke slot di atasnya, kemudian tekan Ucapkan.";

        [Header("3 Columns (Slot + 3 Keping Puzzle each)")]
        [SerializeField] private QuestKataColumnBinding[] columns = new QuestKataColumnBinding[3];

        [Header("Puzzle Snap Motion")]
        [SerializeField, Range(8f, 40f)] private float snapGlideSpeed = 22f;
        [SerializeField] private Color targetSlotReadyColor = new Color(0.22f, 0.34f, 0.48f, 0.96f);

        [Header("HP / Attempts (Ordered Left to Right: [0]=Left, [1]=Mid, [2]=Right)")]
        [SerializeField] private Image[] heartImages = new Image[3];
        [SerializeField] private Text attemptsLegacyLabel;
        [SerializeField] private TMP_Text attemptsTmpLabel;
        [SerializeField] private Color filledHeartColor = Color.white;
        [SerializeField] private Color32 depletedHeartColor = new Color32(56, 56, 56, 255); // #383838FF

        [Header("Timer (BarWaktuFill)")]
        [SerializeField] private Image timeIcon;
        [SerializeField] private Image timeBackground;
        [SerializeField] private Image timeFill;

        [Header("Action Buttons")]
        [SerializeField] private Button resetButton;
        [SerializeField] private UICornerSelectIndicator resetIndicator;
        [SerializeField] private Button submitButton;
        [SerializeField] private UICornerSelectIndicator submitIndicator;

        [Header("Optional Audio")]
        [SerializeField] private AudioClip placeSfx;
        [SerializeField] private AudioClip wrongSfx;
        [SerializeField] private AudioClip successSfx;

        // Shared Quest Kata artwork from the Level 01 prefab.
        [SerializeField] private Sprite captionButtonSprite;
        [SerializeField, HideInInspector] private Color filledSlotColor = Color.white;

        public QuestKataState State { get; private set; } = QuestKataState.Hidden;
        public bool IsOpen => State != QuestKataState.Hidden;
        public int RemainingAttempts => _remainingAttempts;
        internal event Action<int> IncorrectSubmitted;
        internal event Action<int> PieceEdited;
        public float RemainingTime => _remainingTime;
        public float TotalTime => _totalTime;
        public int SelectedColumn => _selectedCol;
        public int SelectedOptionIndex => _selectedOpt;
        public bool HasSelectedOption => _selectedCol >= 0 && _selectedOpt >= 0;

        public string GetPlacedOptionId(int slotIndex) =>
            (slotIndex >= 0 && slotIndex < 3) ? _placedOptionIds[slotIndex] : null;

        public int GetPlacedOptionIndex(int slotIndex) =>
            (slotIndex >= 0 && slotIndex < 3) ? _placedOptionIndices[slotIndex] : -1;

        private WordCardData _currentData;
        private Action _onSucceeded;
        private Action<QuestFailureReason> _onFailed;
        private Action<string, int> _onCaptionEdited;
        private bool _untimed;
        private bool _guidedResponse;
        private const string GuidedTitle = "KATAKAN SEJUJURNYA";
        private int _mistakes;
        private string CurrentInstruction
        {
            get
            {
                if (_currentData == null) return defaultInstruction;
                if (_mistakes > 0)
                {
                    for (int i = 0; i < 3; i++)
                        if (_placedOptionIds[i] != _correctIds[i])
                            return _currentData.Correction(i, _mistakes);
                }
                return string.IsNullOrWhiteSpace(_currentData.Hint) ? defaultInstruction : _currentData.Hint;
            }
        }

        // Per-attempt runtime state
        private readonly string[,] _optionIds = new string[3, 3];
        private readonly string[] _correctIds = new string[3];
        private readonly string[] _placedOptionIds = new string[3];
        private readonly int[] _placedOptionIndices = new int[3] { -1, -1, -1 };
        private readonly WordTileDrag[,] _optionDrags = new WordTileDrag[3, 3];

        // Cached socket & home positions on the same Canvas
        private readonly Sprite[] _cachedEmptySlotSprites = new Sprite[3];
        private readonly Color[] _cachedEmptySlotColors = new Color[3];
        private readonly Vector2[] _cachedSlotPositions = new Vector2[3];
        private readonly Color[,] _cachedOptionColors = new Color[3, 3];
        private readonly Vector2[,] _cachedOptionPositions = new Vector2[3, 3];
        private readonly Vector2[,] _targetOptionPositions = new Vector2[3, 3];

        private bool _visualsCached;
        private bool _listenersBound;
        private bool _isDraggingAny;
        private bool _requiresEditAfterWrong;
        private bool _externalPaused;
        private int _selectedCol = -1;
        private int _selectedOpt = -1;
        private int _lastSelectFrame = -1;
        private int _remainingAttempts = 3;
        private int _maxAttempts = 3;
        private float _remainingTime = 40f;
        private float _totalTime = 40f;
        private int _attemptId;
        private float _openReleaseGateUntil;
        private Vector3 _panelBaseScale = Vector3.one;
        private RectTransform _wordBackdrop;
        private float _revealTime;

        private void Awake()
        {
            if (panelRoot == null) panelRoot = gameObject;
            if (panelCanvasGroup == null && panelRoot != null)
            {
                panelCanvasGroup = panelRoot.GetComponent<CanvasGroup>();
                if (panelCanvasGroup == null) panelCanvasGroup = panelRoot.AddComponent<CanvasGroup>();
            }

            CacheInitialVisuals();
            BindListenersOnce();
            ConfigureTimerFill();
            if (State == QuestKataState.Hidden)
                HideImmediate();
        }

        private void OnDestroy()
        {
            if (_wordBackdrop != null) Destroy(_wordBackdrop.gameObject);
            UnbindListeners();
        }

        private void OnDisable()
        {
            if (_wordBackdrop != null) _wordBackdrop.gameObject.SetActive(false);
            CancelAllDrags();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) CancelAllDrags();
        }

        private static UICornerSelectIndicator EnsureCornerIndicator(Component target, UICornerSelectIndicator existing)
        {
            if (existing != null) return existing;
            if (target == null) return null;
            var ind = target.GetComponent<UICornerSelectIndicator>();
            if (ind == null) ind = target.gameObject.AddComponent<UICornerSelectIndicator>();
            return ind;
        }

        private static void ConfigureCleanButtonColors(Button btn)
        {
            if (btn == null) return;
            var cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = Color.white;
            cb.selectedColor = Color.white;
            cb.pressedColor = new Color32(236, 236, 236, 255);
            cb.disabledColor = new Color(0.82f, 0.84f, 0.88f, 0.55f);
            cb.fadeDuration = 0.06f;
            btn.colors = cb;
        }

        internal void UseCaptionFrames(params Button[] actions)
        {
            ApplyCaptionFrame(submitButton);
            foreach (var action in actions) ApplyCaptionFrame(action);
        }

        private void ApplyCaptionFrame(Button button)
        {
            if (button == null || captionButtonSprite == null || !(button.targetGraphic is Image image)) return;
            image.sprite = captionButtonSprite;
            image.overrideSprite = null;
            image.type = Image.Type.Sliced;
            image.preserveAspect = false;
            image.color = Color.white;
            ConfigureCleanButtonColors(button);
            var ink = new Color32(25, 47, 81, 255);
            foreach (var label in button.GetComponentsInChildren<TMP_Text>(true))
                label.color = ink;
            foreach (var label in button.GetComponentsInChildren<Text>(true))
                label.color = ink;
        }

        private void CacheInitialVisuals()
        {
            if (_visualsCached) return;
            _visualsCached = true;

            if (panelRoot != null)
            {
                _panelBaseScale = panelRoot.transform.localScale;
                if (_panelBaseScale.sqrMagnitude < 0.001f) _panelBaseScale = Vector3.one;
            }

            if (resetButton != null)
            {
                ConfigureCleanButtonColors(resetButton);
                resetIndicator = EnsureCornerIndicator(resetButton, resetIndicator);
            }

            if (submitButton != null)
            {
                ConfigureCleanButtonColors(submitButton);
                submitIndicator = EnsureCornerIndicator(submitButton, submitIndicator);
            }

            for (int c = 0; c < columns.Length && c < 3; c++)
            {
                var col = columns[c];
                if (col == null) continue;
                if (col.slotImage != null)
                {
                    _cachedEmptySlotSprites[c] = col.slotImage.sprite;
                    _cachedEmptySlotColors[c] = col.slotImage.color;
                    _cachedSlotPositions[c] = col.slotImage.rectTransform.anchoredPosition;
                }
                if (col.slotButton != null)
                {
                    ConfigureCleanButtonColors(col.slotButton);
                    col.slotIndicator = EnsureCornerIndicator(col.slotButton, col.slotIndicator);
                }

                // OpenPuzzle sets the optional heading for each column.
                if (col.slotLegacyText != null) col.slotLegacyText.text = "";
                if (col.slotTmpText != null) col.slotTmpText.text = "";

                if (col.optionIndicators == null || col.optionIndicators.Length < 3)
                    col.optionIndicators = new UICornerSelectIndicator[3];

                for (int o = 0; o < 3; o++)
                {
                    if (col.optionImages != null && o < col.optionImages.Length && col.optionImages[o] != null)
                    {
                        _cachedOptionColors[c, o] = col.optionImages[o].color;
                    }
                    if (col.optionRects != null && o < col.optionRects.Length && col.optionRects[o] != null)
                    {
                        _cachedOptionPositions[c, o] = col.optionRects[o].anchoredPosition;
                        _targetOptionPositions[c, o] = _cachedOptionPositions[c, o];
                    }
                    if (col.optionButtons != null && o < col.optionButtons.Length && col.optionButtons[o] != null)
                    {
                        ConfigureCleanButtonColors(col.optionButtons[o]);
                        col.optionIndicators[o] = EnsureCornerIndicator(col.optionButtons[o], col.optionIndicators[o]);
                    }
                }
            }
        }

        private void ConfigureTimerFill()
        {
            if (timeFill == null) return;
            timeFill.type = Image.Type.Filled;
            timeFill.fillMethod = Image.FillMethod.Horizontal;
            timeFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            timeFill.fillAmount = 1f;
        }

        private void BindListenersOnce()
        {
            if (_listenersBound) return;
            _listenersBound = true;

            if (resetButton != null) resetButton.onClick.AddListener(ClearAllSlots);
            if (submitButton != null) submitButton.onClick.AddListener(SubmitCurrentSentence);

            for (int c = 0; c < columns.Length && c < 3; c++)
            {
                int slotIdx = c;
                var col = columns[c];
                if (col == null) continue;

                if (col.slotButton != null)
                    col.slotButton.onClick.AddListener(() => OnSlotClicked(slotIdx));

                for (int o = 0; o < 3; o++)
                {
                    int optIdx = o;
                    if (col.optionButtons != null && o < col.optionButtons.Length && col.optionButtons[o] != null)
                    {
                        var btn = col.optionButtons[o];
                        btn.onClick.AddListener(() => OnOptionClicked(slotIdx, optIdx));
                    }

                    if (col.optionRects != null && o < col.optionRects.Length && col.optionRects[o] != null)
                    {
                        var drag = col.optionRects[o].GetComponent<WordTileDrag>();
                        if (drag == null) drag = col.optionRects[o].gameObject.AddComponent<WordTileDrag>();
                        drag.DragOverlayRoot = dragOverlayRoot != null ? dragOverlayRoot : panelRoot.transform;
                        drag.PreserveDropPositionForController = true;
                        drag.CanDragPredicate = () => State == QuestKataState.Active && !string.IsNullOrEmpty(_optionIds[slotIdx, optIdx]);
                        drag.DragStateChanged = dragging =>
                        {
                            _isDraggingAny = dragging;
                            if (dragging && HasSelectedOption)
                            {
                                _selectedCol = -1;
                                _selectedOpt = -1;
                            }
                            RefreshActionButtons();
                            SyncIndicatorOverrides();
                        };
                        drag.Dropped = screenPos => HandleTileDropped(slotIdx, optIdx, screenPos);
                        _optionDrags[slotIdx, optIdx] = drag;
                    }
                }
            }
        }

        private void UnbindListeners()
        {
            if (!_listenersBound) return;
            _listenersBound = false;
            if (resetButton != null) resetButton.onClick.RemoveListener(ClearAllSlots);
            if (submitButton != null) submitButton.onClick.RemoveListener(SubmitCurrentSentence);
        }

        /// <summary>
        /// Opens the QuestKata puzzle on CanvasQuest with dynamic WordCardData.
        /// </summary>
        public bool OpenPuzzle(WordCardData data, Action onSucceeded, Action<QuestFailureReason> onFailed,
            bool showBackdrop = false)
            => Open(data, onSucceeded, onFailed, null, showBackdrop: showBackdrop);

        public bool OpenUntimedPuzzle(WordCardData data, Action onSucceeded)
            => Open(data, onSucceeded, null, null, untimed: true);

        // No timer or hearts. The owner shows the remaining attempts in its own way.
        internal bool OpenGuidedResponse(WordCardData data, Action onSucceeded, Action<QuestFailureReason> onOverwhelmed)
            => Open(data, onSucceeded, onOverwhelmed, null, untimed: true, guidedResponse: true, showBackdrop: true);

        public bool OpenCaption(WordCardData data, Action<string, int> onEdited, Action onReviewed,
            Action<QuestFailureReason> onFailed)
            => Open(data, onReviewed, onFailed, onEdited ?? throw new ArgumentNullException(nameof(onEdited)));

        private bool Open(WordCardData data, Action onSucceeded, Action<QuestFailureReason> onFailed,
            Action<string, int> onCaptionEdited, bool untimed = false, bool guidedResponse = false, bool showBackdrop = false)
        {
            if (data == null || data.Answer == null || data.Answer.Length < 3)
            {
                Debug.LogError("[QuestKataUIController] WordCardData invalid or fewer than 3 slots.");
                return false;
            }

            CacheInitialVisuals();
            BindListenersOnce();
            ConfigureTimerFill();
            CancelAllDrags();

            _attemptId++;
            _currentData = data;
            _onSucceeded = onSucceeded;
            _onFailed = onFailed;
            _onCaptionEdited = onCaptionEdited;
            _untimed = untimed;
            _guidedResponse = guidedResponse;
            if (attemptsLegacyLabel != null && attemptsLegacyLabel.transform.parent.name == "HP")
                attemptsLegacyLabel.transform.parent.gameObject.SetActive(!untimed);
            if (timeIcon != null) timeIcon.gameObject.SetActive(!untimed);
            if (timeBackground != null) timeBackground.gameObject.SetActive(!untimed);
            if (timeFill != null) timeFill.gameObject.SetActive(!untimed);
            foreach (var heart in heartImages)
                if (heart != null) heart.gameObject.SetActive(!untimed);

            _totalTime = data.TimeLimitSeconds;
            _remainingTime = _totalTime;
            _maxAttempts = Mathf.Clamp(data.MaxAttempts, 1, heartImages.Length > 0 ? heartImages.Length : 3);
            _remainingAttempts = _maxAttempts;
            _mistakes = 0;
            _requiresEditAfterWrong = false;
            _isDraggingAny = false;
            _selectedCol = -1;
            _selectedOpt = -1;
            _lastSelectFrame = -1;

            BuildColumnOptions(data);

            // Reset slots & snap all puzzle pieces immediately to their home rows
            for (int c = 0; c < 3; c++)
            {
                _placedOptionIds[c] = null;
                _placedOptionIndices[c] = -1;
                ConfigureSlotLabel(c);
                RenderSlotSocketVisual(c);
                for (int o = 0; o < 3; o++)
                {
                    _targetOptionPositions[c, o] = _cachedOptionPositions[c, o];
                    if (columns[c]?.optionRects != null && o < columns[c].optionRects.Length && columns[c].optionRects[o] != null)
                        columns[c].optionRects[o].anchoredPosition = _cachedOptionPositions[c, o];
                    RenderOptionVisual(c, o);
                }
            }

            SetInstruction(CurrentInstruction);
            RenderAttempts(_remainingAttempts);
            RenderTime(_remainingTime, _totalTime);

            State = QuestKataState.Opening;
            BullyingGame.Audio.StoryMusic.FollowQuiz(panelRoot, this);
            if (panelRoot != null)
            {
                panelRoot.transform.localScale = _panelBaseScale;
                panelRoot.SetActive(true);
            }
            if (showBackdrop && _wordBackdrop == null && panelRoot != null)
            {
                _wordBackdrop = WordPuzzleBackdrop.Create(panelRoot.transform.parent);
                _wordBackdrop.SetSiblingIndex(panelRoot.transform.GetSiblingIndex());
            }
            if (_wordBackdrop != null) _wordBackdrop.gameObject.SetActive(showBackdrop);
            if (showBackdrop && panelCanvasGroup != null)
            {
                _revealTime = 0f;
                panelCanvasGroup.alpha = 0f;
                panelCanvasGroup.interactable = false;
                panelCanvasGroup.blocksRaycasts = false;
            }
            else ActivatePuzzle();
            return true;
        }

        private void ActivatePuzzle()
        {
            if (panelCanvasGroup != null)
            {
                panelCanvasGroup.alpha = 1f;
                panelCanvasGroup.interactable = true;
                panelCanvasGroup.blocksRaycasts = true;
            }

            State = QuestKataState.Active;
            _openReleaseGateUntil = Time.unscaledTime + 0.18f;
            RefreshActionButtons();
            FocusFirstAvailableOption();
            SyncIndicatorOverrides();
        }

        public void ClosePuzzle()
        {
            _externalPaused = false;
            _selectedCol = -1;
            _selectedOpt = -1;
            CancelAllDrags();
            ClearAllIndicatorOverrides();
            _onSucceeded = null;
            _onFailed = null;
            _onCaptionEdited = null;
            HideImmediate();
        }

        public void SetExternalPause(bool paused)
        {
            if (State != QuestKataState.Active && State != QuestKataState.Opening) return;
            _externalPaused = paused;
            if (State == QuestKataState.Opening)
            {
                panelCanvasGroup.alpha = paused ? 0f : _revealTime;
                return;
            }
            if (paused) CancelAllDrags();
            if (panelCanvasGroup != null)
            {
                panelCanvasGroup.alpha = paused ? 0f : 1f;
                panelCanvasGroup.interactable = !paused;
                panelCanvasGroup.blocksRaycasts = !paused;
            }
            if (!paused)
            {
                _openReleaseGateUntil = Time.unscaledTime + 0.12f;
                RefreshActionButtons();
                if (HasSelectedOption) FocusTargetForColumn(_selectedCol);
                else FocusFirstAvailableOption();
                SyncIndicatorOverrides();
            }
        }

        private void HideImmediate()
        {
            State = QuestKataState.Hidden;
            if (_wordBackdrop != null) _wordBackdrop.gameObject.SetActive(false);
            if (panelCanvasGroup != null)
            {
                panelCanvasGroup.alpha = 0f;
                panelCanvasGroup.interactable = false;
                panelCanvasGroup.blocksRaycasts = false;
            }
            if (panelRoot != null)
            {
                panelRoot.SetActive(false);
            }
        }

        private string SlotLabel(int index)
        {
            var groups = _currentData?.SlotGroups;
            return groups != null && index >= 0 && index < groups.Length ? groups[index]?.label : null;
        }

        private string SlotName(int index)
        {
            string label = SlotLabel(index);
            return string.IsNullOrWhiteSpace(label) ? $"Slot {index + 1}" : label;
        }

        private void ConfigureSlotLabel(int index)
        {
            // Reuse the socket text. The moving piece carries its own phrase.
            var column = columns[index];
            Graphic heading = column?.slotTmpText != null ? (Graphic)column.slotTmpText : column?.slotLegacyText;
            if (heading == null) return;
            string label = SlotLabel(index);
            if (heading is Text legacy) legacy.text = label ?? "";
            else if (heading is TMP_Text tmp) tmp.text = label ?? "";
            var rect = heading.rectTransform;
            var tag = rect.parent.Find("Panduan");
            if (tag != null) tag.gameObject.SetActive(!string.IsNullOrWhiteSpace(label));
            if (string.IsNullOrWhiteSpace(label)) return;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0f);
            rect.sizeDelta = new Vector2(0f, 36f);
            rect.anchoredPosition = new Vector2(0f, 5f);
            heading.raycastTarget = false;
            var banner = attemptsLegacyLabel != null ? attemptsLegacyLabel.transform.parent.Find("field") : null;
            var sprite = banner != null ? banner.GetComponent<Image>()?.sprite : null;
            if (sprite != null && tag == null)
            {
                var badge = new GameObject("Panduan", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                badge.sprite = sprite;
                badge.raycastTarget = false;
                tag = badge.rectTransform;
                tag.SetParent(rect.parent, false);
                tag.SetSiblingIndex(rect.GetSiblingIndex());
                var frame = badge.rectTransform;
                frame.anchorMin = frame.anchorMax = new Vector2(.5f, 1f);
                frame.anchoredPosition = new Vector2(0, 23);
                frame.sizeDelta = new Vector2(320, 44);
            }
            heading.color = tag != null ? new Color32(26, 52, 93, 255) : Color.white;
            if (heading is Text text)
            {
                text.alignment = TextAnchor.MiddleCenter;
                text.fontSize = 27;
                text.fontStyle = FontStyle.Normal;
            }
        }

        private void BuildColumnOptions(WordCardData data)
        {
            var distractors = data.Phrases != null
                ? data.Phrases.Where(p => p != null && !data.Answer.Contains(p.id)).Select(p => p.id).ToList()
                : new List<string>();

            for (int c = 0; c < 3; c++)
            {
                string correctId = data.Answer[c];
                _correctIds[c] = correctId;

                var idsForCol = new List<string>();
                if (data.SlotGroups != null && c < data.SlotGroups.Length && data.SlotGroups[c] != null &&
                    data.SlotGroups[c].optionIds != null && data.SlotGroups[c].optionIds.Length > 0)
                {
                    if (!string.IsNullOrEmpty(data.SlotGroups[c].correctId))
                        _correctIds[c] = data.SlotGroups[c].correctId;
                    foreach (var id in data.SlotGroups[c].optionIds)
                        if (!string.IsNullOrEmpty(id) && idsForCol.Count < 3) idsForCol.Add(id);
                }
                else
                {
                    idsForCol.Add(correctId);
                    if (c < distractors.Count) idsForCol.Add(distractors[c]);
                    if (c + 3 < distractors.Count) idsForCol.Add(distractors[c + 3]);
                }

                for (int i = idsForCol.Count - 1; i > 0; i--)
                {
                    int j = UnityEngine.Random.Range(0, i + 1);
                    (idsForCol[i], idsForCol[j]) = (idsForCol[j], idsForCol[i]);
                }
                // A retry should never redraw the same three tiles in the same order.
                if (_onCaptionEdited != null && idsForCol.Count == 3 &&
                    idsForCol[0] == _optionIds[c, 0] && idsForCol[1] == _optionIds[c, 1] && idsForCol[2] == _optionIds[c, 2])
                    (idsForCol[0], idsForCol[2]) = (idsForCol[2], idsForCol[0]);

                var col = columns[c];
                for (int o = 0; o < 3; o++)
                {
                    bool available = o < idsForCol.Count;
                    _optionIds[c, o] = available ? idsForCol[o] : null;
                    if (col != null && col.optionRects != null && o < col.optionRects.Length && col.optionRects[o] != null)
                    {
                        col.optionRects[o].gameObject.SetActive(available);
                        col.optionRects[o].anchoredPosition = _cachedOptionPositions[c, o];
                        _targetOptionPositions[c, o] = _cachedOptionPositions[c, o];
                    }
                    if (available)
                    {
                        SetOptionText(c, o, data.TextFor(_optionIds[c, o]));
                    }
                }
            }
        }

        private void Update()
        {
            if (State == QuestKataState.Opening && !_externalPaused)
            {
                _revealTime = Mathf.Clamp01(_revealTime + Time.unscaledDeltaTime / .25f);
                panelCanvasGroup.alpha = Mathf.SmoothStep(0, 1, _revealTime);
                if (_revealTime >= 1f) ActivatePuzzle();
                return;
            }
            if (State != QuestKataState.Active) return;

            bool pausedOrUnfocused = _externalPaused || !Application.isFocused ||
                (GameStateManager.Instance != null && GameStateManager.Instance.CurrentState == GameState.Paused);
            if (pausedOrUnfocused) return;

            if (!_untimed)
            {
                _remainingTime = Mathf.Max(0f, _remainingTime - Time.unscaledDeltaTime);
                RenderTime(_remainingTime, _totalTime);
                if (_remainingTime <= 0f)
                {
                    TriggerFailure(QuestFailureReason.TimeExpired);
                    return;
                }
            }

            AnimatePuzzlePieceGlide(Time.unscaledDeltaTime);

            // Gamepad B / Keyboard Backspace:
            // 1) If holding a selected piece -> cancel selection first
            // 2) Otherwise -> pop rightmost placed piece back to its home row
            if (Time.unscaledTime >= _openReleaseGateUntil)
            {
                var kb = Keyboard.current;
                var pad = Gamepad.current;
                if ((kb != null && kb.backspaceKey.wasPressedThisFrame) ||
                    (pad != null && pad.buttonEast.wasPressedThisFrame))
                {
                    if (HasSelectedOption)
                    {
                        CancelSelectedOption(true);
                    }
                    else
                    {
                        for (int c = 2; c >= 0; c--)
                        {
                            if (!string.IsNullOrEmpty(_placedOptionIds[c]))
                            {
                                RemoveOption(c);
                                break;
                            }
                        }
                    }
                }
            }

            EnsureValidSelectionForGamepad();
        }

        private void AnimatePuzzlePieceGlide(float dt)
        {
            float t = 1f - Mathf.Exp(-snapGlideSpeed * dt);
            for (int c = 0; c < 3 && c < columns.Length; c++)
            {
                var col = columns[c];
                if (col?.optionRects == null) continue;
                for (int o = 0; o < 3 && o < col.optionRects.Length; o++)
                {
                    var rt = col.optionRects[o];
                    if (rt == null || !rt.gameObject.activeSelf) continue;
                    if (_optionDrags[c, o] != null && _optionDrags[c, o].IsDragging) continue;

                    Vector2 target = _targetOptionPositions[c, o];
                    Vector2 cur = rt.anchoredPosition;
                    if ((cur - target).sqrMagnitude <= 0.15f)
                    {
                        if (cur != target) rt.anchoredPosition = target;
                    }
                    else
                    {
                        rt.anchoredPosition = Vector2.Lerp(cur, target, t);
                    }
                }
            }
        }

        private void EnsureValidSelectionForGamepad()
        {
            if (_isDraggingAny || EventSystem.current == null || panelRoot == null) return;

            var cur = EventSystem.current.currentSelectedGameObject;
            bool valid = false;
            if (cur != null && cur.activeInHierarchy && cur.transform.IsChildOf(panelRoot.transform))
            {
                var sel = cur.GetComponent<Selectable>();
                valid = sel != null && sel.interactable;
            }

            if (!valid)
            {
                if (HasSelectedOption) FocusTargetForColumn(_selectedCol);
                else FocusNextUnfilledOrSubmit();
            }
        }

        private void FocusTargetForColumn(int c)
        {
            if (c < 0 || c >= 3 || c >= columns.Length) return;
            var col = columns[c];
            if (col == null) return;

            int placedIdx = _placedOptionIndices[c];
            if (placedIdx >= 0 && col.optionButtons != null && placedIdx < col.optionButtons.Length &&
                col.optionButtons[placedIdx] != null && col.optionButtons[placedIdx].interactable)
            {
                SelectUI(col.optionButtons[placedIdx]);
                return;
            }

            if (col.slotButton != null && col.slotButton.interactable)
            {
                SelectUI(col.slotButton);
            }
        }

        private void HandleTileDropped(int slotIndex, int optionIndex, Vector2 screenPos)
        {
            if (State != QuestKataState.Active) return;
            var col = columns[slotIndex];
            if (col == null || col.slotImage == null) return;

            Canvas parentCanvas = GetComponentInParent<Canvas>();
            UnityEngine.Camera uiCam = parentCanvas != null && parentCanvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? parentCanvas.worldCamera
                : null;

            RectTransform slotRt = col.slotImage.rectTransform;
            bool insideSlot = RectTransformUtility.RectangleContainsScreenPoint(slotRt, screenPos, uiCam);

            if (insideSlot)
            {
                _selectedCol = -1;
                _selectedOpt = -1;
                if (TryPlaceOption(slotIndex, _optionIds[slotIndex, optionIndex], optionIndex))
                    UIAudio.Confirm();
            }
            else if (_placedOptionIndices[slotIndex] == optionIndex)
            {
                // Dragged an already-placed piece out of its slot -> un-snap back to home row
                RemoveOption(slotIndex);
            }
            else
            {
                // Dropped outside -> glide smoothly back to home row with 0 penalty
                _targetOptionPositions[slotIndex, optionIndex] = _cachedOptionPositions[slotIndex, optionIndex];
                SyncIndicatorOverrides();
            }
        }

        /// <summary>
        /// Step 1 of Select-First UX: marks a puzzle piece as Selected and focuses its column's Slot target.
        /// </summary>
        public bool SelectOption(int slotIndex, int optionIndex)
        {
            if (State != QuestKataState.Active || slotIndex < 0 || slotIndex >= 3 || optionIndex < 0 || optionIndex >= 3)
                return false;
            if (_placedOptionIndices[slotIndex] == optionIndex)
                return false;
            string optId = _optionIds[slotIndex, optionIndex];
            if (string.IsNullOrEmpty(optId))
                return false;

            _selectedCol = slotIndex;
            _selectedOpt = optionIndex;
            _lastSelectFrame = Time.frameCount;

            for (int c = 0; c < 3; c++) RenderSlotSocketVisual(c);

            SetInstruction($"Pasang di kotak {slotIndex + 1}. Klik atau tekan A / Enter.");
            RefreshActionButtons();
            FocusTargetForColumn(slotIndex);
            SyncIndicatorOverrides();
            return true;
        }

        public void CancelSelectedOption(bool restoreFocusToOption = true)
        {
            if (!HasSelectedOption) return;
            int prevCol = _selectedCol;
            int prevOpt = _selectedOpt;
            _selectedCol = -1;
            _selectedOpt = -1;

            for (int c = 0; c < 3; c++) RenderSlotSocketVisual(c);

            SetInstruction(CurrentInstruction);
            RefreshActionButtons();

            if (restoreFocusToOption && prevCol >= 0 && prevCol < 3 &&
                columns[prevCol]?.optionButtons != null && prevOpt >= 0 && prevOpt < columns[prevCol].optionButtons.Length &&
                columns[prevCol].optionButtons[prevOpt] != null && columns[prevCol].optionButtons[prevOpt].interactable)
            {
                SelectUI(columns[prevCol].optionButtons[prevOpt]);
            }

            SyncIndicatorOverrides();
        }

        private void OnOptionClicked(int slotIndex, int optionIndex)
        {
            if (State != QuestKataState.Active || Time.unscaledTime < _openReleaseGateUntil) return;

            bool isCurrentlyPlacedInSlot = _placedOptionIndices[slotIndex] == optionIndex;

            // Case 1: Clicking / confirming on the piece currently sitting inside Slot {slotIndex}
            if (isCurrentlyPlacedInSlot)
            {
                if (Time.frameCount == _lastSelectFrame) return;

                // If player is holding another piece from the SAME column -> swap them into the slot!
                if (HasSelectedOption && _selectedCol == slotIndex && _selectedOpt != optionIndex)
                {
                    int newOpt = _selectedOpt;
                    string newId = _optionIds[slotIndex, newOpt];
                    _selectedCol = -1;
                    _selectedOpt = -1;
                    TryPlaceOption(slotIndex, newId, newOpt);
                    return;
                }

                // If player is holding a piece from a DIFFERENT column -> guide to the right column
                if (HasSelectedOption && _selectedCol != slotIndex)
                {
                    SetInstruction($"Keping ini hanya bisa dipasang di {SlotName(_selectedCol)}.");
                    FocusTargetForColumn(_selectedCol);
                    SyncIndicatorOverrides();
                    return;
                }

                // Otherwise (not holding any piece) -> un-snap this piece from the slot back to its home row!
                RemoveOption(slotIndex);
                return;
            }

            // Case 2: Clicking / confirming on an unplaced piece in its tray row
            if (_selectedCol == slotIndex && _selectedOpt == optionIndex)
            {
                CancelSelectedOption(true);
                return;
            }

            SelectOption(slotIndex, optionIndex);
        }

        private void OnSlotClicked(int slotIndex)
        {
            if (State != QuestKataState.Active || Time.unscaledTime < _openReleaseGateUntil) return;
            if (Time.frameCount == _lastSelectFrame) return;

            if (HasSelectedOption)
            {
                if (_selectedCol == slotIndex)
                {
                    int optIdx = _selectedOpt;
                    string optId = _optionIds[slotIndex, optIdx];
                    _selectedCol = -1;
                    _selectedOpt = -1;
                    TryPlaceOption(slotIndex, optId, optIdx);
                }
                else
                {
                    SetInstruction($"Keping ini hanya bisa dipasang di {SlotName(_selectedCol)}.");
                    FocusTargetForColumn(_selectedCol);
                    SyncIndicatorOverrides();
                }
                return;
            }

            if (!string.IsNullOrEmpty(_placedOptionIds[slotIndex]))
            {
                RemoveOption(slotIndex);
            }
        }

        /// <summary>
        /// Places/snaps the actual puzzle piece RectTransform on the same Canvas into its column's Slot position.
        /// If another piece was in that slot, glides the previous piece back to its home row.
        /// </summary>
        public bool TryPlaceOption(int slotIndex, string optionId, int explicitOptionIndex = -1)
        {
            if (State != QuestKataState.Active || slotIndex < 0 || slotIndex >= 3 || string.IsNullOrEmpty(optionId))
                return false;

            int optIdx = explicitOptionIndex;
            if (optIdx < 0)
            {
                for (int o = 0; o < 3; o++)
                {
                    if (_optionIds[slotIndex, o] == optionId) { optIdx = o; break; }
                }
            }
            if (optIdx < 0 || optIdx >= 3 || _optionIds[slotIndex, optIdx] != optionId) return false;

            if (_selectedCol == slotIndex)
            {
                _selectedCol = -1;
                _selectedOpt = -1;
            }

            int prevIdx = _placedOptionIndices[slotIndex];
            _placedOptionIds[slotIndex] = optionId;
            _placedOptionIndices[slotIndex] = optIdx;
            _requiresEditAfterWrong = false;

            // Previous occupant glides back to its home row
            if (prevIdx >= 0 && prevIdx != optIdx)
            {
                _targetOptionPositions[slotIndex, prevIdx] = _cachedOptionPositions[slotIndex, prevIdx];
                RenderOptionVisual(slotIndex, prevIdx);
            }

            // New puzzle piece snaps/glides directly onto the Slot socket on the same Canvas
            _targetOptionPositions[slotIndex, optIdx] = _cachedSlotPositions[slotIndex];
            var col = columns[slotIndex];
            if (col?.optionRects != null && optIdx < col.optionRects.Length && col.optionRects[optIdx] != null)
            {
                col.optionRects[optIdx].SetAsLastSibling();
            }

            RenderOptionVisual(slotIndex, optIdx);
            RenderSlotSocketVisual(slotIndex);
            SetInstruction(CurrentInstruction);
            RefreshActionButtons();

            if (placeSfx != null) BullyingGame.Audio.AudioManager.Instance?.PlaySFX(placeSfx, 0.5f);
            if (_onCaptionEdited != null && prevIdx != optIdx)
            {
                NotifyCaptionEdited(slotIndex);
            }

            FocusNextUnfilledOrSubmit();
            SyncIndicatorOverrides();
            return true;
        }

        public void RemoveOption(int slotIndex)
        {
            if (State != QuestKataState.Active || slotIndex < 0 || slotIndex >= 3) return;
            int prevIdx = _placedOptionIndices[slotIndex];
            if (prevIdx < 0 && string.IsNullOrEmpty(_placedOptionIds[slotIndex])) return;

            _placedOptionIds[slotIndex] = null;
            _placedOptionIndices[slotIndex] = -1;
            _requiresEditAfterWrong = false;

            if (prevIdx >= 0)
            {
                _targetOptionPositions[slotIndex, prevIdx] = _cachedOptionPositions[slotIndex, prevIdx];
                RenderOptionVisual(slotIndex, prevIdx);
            }
            RenderSlotSocketVisual(slotIndex);
            SetInstruction(CurrentInstruction);
            RefreshActionButtons();
            NotifyCaptionEdited(slotIndex);

            if (prevIdx >= 0 && columns[slotIndex]?.optionButtons != null && prevIdx < columns[slotIndex].optionButtons.Length)
            {
                SelectUI(columns[slotIndex].optionButtons[prevIdx]);
            }
            SyncIndicatorOverrides();
        }

        public void ClearAllSlots()
        {
            if (State != QuestKataState.Active) return;
            CancelAllDrags();
            _selectedCol = -1;
            _selectedOpt = -1;

            for (int c = 0; c < 3; c++)
            {
                _placedOptionIds[c] = null;
                _placedOptionIndices[c] = -1;
                RenderSlotSocketVisual(c);
                for (int o = 0; o < 3; o++)
                {
                    _targetOptionPositions[c, o] = _cachedOptionPositions[c, o];
                    RenderOptionVisual(c, o);
                }
            }

            _requiresEditAfterWrong = false;
            SetInstruction(CurrentInstruction);
            RefreshActionButtons();
            NotifyCaptionEdited(2);
            FocusFirstAvailableOption();
            SyncIndicatorOverrides();
        }

        public void SubmitCurrentSentence()
        {
            if (State != QuestKataState.Active || _isDraggingAny || _requiresEditAfterWrong) return;

            if (_remainingTime <= 0f)
            {
                TriggerFailure(QuestFailureReason.TimeExpired);
                return;
            }
            if (_remainingAttempts <= 0)
            {
                TriggerFailure(QuestFailureReason.AttemptsExhausted);
                return;
            }
            if (CountFilledSlots() < 3) return;

            _selectedCol = -1;
            _selectedOpt = -1;
            State = QuestKataState.Validating;
            RefreshActionButtons();

            int firstIncorrect = -1;
            for (int c = 0; c < 3; c++)
            {
                if (_placedOptionIds[c] != _correctIds[c])
                {
                    firstIncorrect = c;
                    break;
                }
            }

            if (firstIncorrect < 0)
            {
                State = QuestKataState.Succeeded;
                // The dedicated result canvas plays its own three-note reveal.
                if (_onCaptionEdited == null && successSfx != null && (_wordBackdrop == null || !_wordBackdrop.gameObject.activeSelf))
                    BullyingGame.Audio.AudioManager.Instance?.PlaySFX(successSfx, 0.6f);
                if (_onCaptionEdited == null) SetInstruction("Tepat! Susunan kata sudah sesuai.");
                var successCb = _onSucceeded;
                ClosePuzzle();
                successCb?.Invoke();
                return;
            }

            if (!_untimed || _guidedResponse) _remainingAttempts = Mathf.Max(0, _remainingAttempts - 1);
            RenderAttempts(_remainingAttempts);
            IncorrectSubmitted?.Invoke(_remainingAttempts);
            if (wrongSfx != null) BullyingGame.Audio.AudioManager.Instance?.PlaySFX(wrongSfx, 0.55f);

            if (_remainingAttempts <= 0)
            {
                TriggerFailure(QuestFailureReason.AttemptsExhausted);
                return;
            }

            _requiresEditAfterWrong = true;
            _mistakes++;
            SetInstruction(CurrentInstruction);
            State = QuestKataState.Active;
            RefreshActionButtons();
            var buttons = columns[firstIncorrect]?.optionButtons;
            int misplaced = _placedOptionIndices[firstIncorrect];
            if (buttons != null && misplaced >= 0 && misplaced < buttons.Length && IsNavValid(buttons[misplaced]))
                SelectUI(buttons[misplaced]);
            SyncIndicatorOverrides();
        }

        private void NotifyCaptionEdited(int slotIndex)
        {
            PieceEdited?.Invoke(slotIndex);
            if (_onCaptionEdited == null) return;
            string caption = string.Join(" ", _placedOptionIds.Where(id => !string.IsNullOrEmpty(id))
                .Select(_currentData.TextFor));
            _onCaptionEdited.Invoke(caption, slotIndex);
        }

        private void TriggerFailure(QuestFailureReason reason)
        {
            if (State == QuestKataState.Failed || State == QuestKataState.Succeeded || State == QuestKataState.Hidden)
                return;

            State = QuestKataState.Failed;
            _selectedCol = -1;
            _selectedOpt = -1;
            CancelAllDrags();
            RefreshActionButtons();
            if (reason == QuestFailureReason.TimeExpired) RenderTime(0f, _totalTime);

            var failCb = _onFailed;
            ClosePuzzle();
            failCb?.Invoke(reason);
        }

        public void RenderAttempts(int remaining)
        {
            if (heartImages == null) return;
            remaining = Mathf.Clamp(remaining, 0, heartImages.Length);
            for (int i = 0; i < heartImages.Length; i++)
            {
                if (heartImages[i] == null) continue;
                heartImages[i].color = i < remaining ? filledHeartColor : (Color)depletedHeartColor;
            }
        }

        public void RenderTime(float remaining, float total)
        {
            if (timeFill == null) return;
            timeFill.fillAmount = total > 0f ? Mathf.Clamp01(remaining / total) : 0f;
        }

        private void RenderSlotSocketVisual(int slotIndex)
        {
            var col = columns[slotIndex];
            if (col == null) return;
            bool emptyAndTargeted = string.IsNullOrEmpty(_placedOptionIds[slotIndex]) && _selectedCol == slotIndex;

            if (col.slotImage != null)
            {
                col.slotImage.sprite = _cachedEmptySlotSprites[slotIndex];
                col.slotImage.color = emptyAndTargeted ? targetSlotReadyColor : _cachedEmptySlotColors[slotIndex];
            }
        }

        private void RenderOptionVisual(int slotIndex, int optIndex)
        {
            var col = columns[slotIndex];
            if (col == null) return;
            if (col.optionImages != null && optIndex < col.optionImages.Length && col.optionImages[optIndex] != null)
            {
                col.optionImages[optIndex].color = _cachedOptionColors[slotIndex, optIndex];
            }
        }

        private void SyncIndicatorOverrides()
        {
            for (int c = 0; c < 3 && c < columns.Length; c++)
            {
                var col = columns[c];
                if (col == null) continue;

                int placedIdx = _placedOptionIndices[c];
                bool isTargetCol = _selectedCol == c;

                if (col.slotIndicator != null)
                {
                    col.slotIndicator.SetOverrideState(
                        (isTargetCol && placedIdx < 0) ? CornerSelectVisualState.Target : CornerSelectVisualState.Hidden);
                }

                if (col.optionIndicators != null)
                {
                    for (int o = 0; o < 3 && o < col.optionIndicators.Length; o++)
                    {
                        var ind = col.optionIndicators[o];
                        if (ind == null) continue;
                        if (_selectedCol == c && _selectedOpt == o)
                            ind.SetOverrideState(CornerSelectVisualState.Selected);
                        else if (isTargetCol && placedIdx == o)
                            ind.SetOverrideState(CornerSelectVisualState.Target);
                        else
                            ind.ClearOverrideState();
                    }
                }
            }
        }

        private void ClearAllIndicatorOverrides()
        {
            for (int c = 0; c < 3 && c < columns.Length; c++)
            {
                var col = columns[c];
                if (col == null) continue;
                col.slotIndicator?.ClearOverrideState();
                if (col.optionIndicators != null)
                {
                    for (int o = 0; o < col.optionIndicators.Length; o++)
                        col.optionIndicators[o]?.ClearOverrideState();
                }
            }
            resetIndicator?.ClearOverrideState();
            submitIndicator?.ClearOverrideState();
        }

        private void SetOptionText(int slotIndex, int optIndex, string value)
        {
            var col = columns[slotIndex];
            if (col == null) return;
            if (col.optionLegacyTexts != null && optIndex < col.optionLegacyTexts.Length && col.optionLegacyTexts[optIndex] != null)
                col.optionLegacyTexts[optIndex].text = value;
            if (col.optionTmpTexts != null && optIndex < col.optionTmpTexts.Length && col.optionTmpTexts[optIndex] != null)
                col.optionTmpTexts[optIndex].text = value;
        }

        private void SetInstruction(string value)
        {
            if (instructionLegacyText != null)
            {
                if (!instructionLegacyText.TryGetComponent<Outline>(out _))
                {
                    var outline = instructionLegacyText.gameObject.AddComponent<Outline>();
                    outline.effectDistance = new Vector2(2, -2);
                    outline.effectColor = new Color32(19, 44, 80, 225);
                }
                instructionLegacyText.text = _guidedResponse ? $"{GuidedTitle}\n{value}" : value;
            }
            if (instructionTmpText != null)
                instructionTmpText.text = _guidedResponse ? $"{GuidedTitle}\n<size=77%>{value}</size>" : value;
        }

        private void RefreshActionButtons()
        {
            int filledCount = CountFilledSlots();
            bool active = State == QuestKataState.Active && !_isDraggingAny;

            if (resetButton != null)
                resetButton.interactable = active && filledCount >= 1;

            if (submitButton != null)
                submitButton.interactable = active && filledCount == 3 && !_requiresEditAfterWrong;

            for (int c = 0; c < 3 && c < columns.Length; c++)
            {
                var col = columns[c];
                if (col == null) continue;

                bool slotEmpty = string.IsNullOrEmpty(_placedOptionIds[c]);
                // Empty socket button is interactable only while holding a piece for this column;
                // when filled, the physical puzzle piece sitting at the slot position is interactable itself!
                if (col.slotButton != null)
                    col.slotButton.interactable = active && slotEmpty && _selectedCol == c;

                for (int o = 0; o < 3; o++)
                {
                    if (col.optionButtons != null && o < col.optionButtons.Length && col.optionButtons[o] != null)
                    {
                        bool hasData = !string.IsNullOrEmpty(_optionIds[c, o]);
                        col.optionButtons[o].interactable = active && hasData;
                    }
                }
            }

            RebuildExplicitNavigation();
        }

        private static bool IsNavValid(Button b) => b != null && b.gameObject.activeInHierarchy && b.interactable;

        /// <summary>
        /// Rebuilds explicit 2D navigation matching the live visual vertical order in each column:
        /// Top = placed puzzle piece in Slot (or empty targeted Slot) -> unplaced tray pieces (row 0..2) -> Ucapkan / Susun Ulang.
        /// </summary>
        private void RebuildExplicitNavigation()
        {
            var colLists = new List<Button>[3];
            var colVisualRow = new List<int>[3]; // -1 = slot row, 0..2 = tray row

            for (int c = 0; c < 3; c++)
            {
                colLists[c] = new List<Button>(4);
                colVisualRow[c] = new List<int>(4);
                var col = c < columns.Length ? columns[c] : null;
                if (col == null) continue;

                int placedIdx = _placedOptionIndices[c];
                if (placedIdx >= 0 && col.optionButtons != null && placedIdx < col.optionButtons.Length && IsNavValid(col.optionButtons[placedIdx]))
                {
                    colLists[c].Add(col.optionButtons[placedIdx]);
                    colVisualRow[c].Add(-1);
                }
                else if (IsNavValid(col.slotButton))
                {
                    colLists[c].Add(col.slotButton);
                    colVisualRow[c].Add(-1);
                }

                if (col.optionButtons != null)
                {
                    for (int o = 0; o < 3 && o < col.optionButtons.Length; o++)
                    {
                        if (o == placedIdx) continue;
                        if (IsNavValid(col.optionButtons[o]))
                        {
                            colLists[c].Add(col.optionButtons[o]);
                            colVisualRow[c].Add(o);
                        }
                    }
                }
            }

            Button FindInColumnByVisualRow(int targetCol, int desiredVisualRow)
            {
                var list = colLists[targetCol];
                var rows = colVisualRow[targetCol];
                if (list.Count == 0) return null;

                int bestIdx = 0;
                int bestDist = int.MaxValue;
                for (int i = 0; i < list.Count; i++)
                {
                    int dist = Mathf.Abs(rows[i] - desiredVisualRow);
                    if (dist < bestDist)
                    {
                        bestDist = dist;
                        bestIdx = i;
                    }
                }
                return list[bestIdx];
            }

            Button FindHorizontalNeighbor(int fromCol, int dir, int desiredVisualRow)
            {
                for (int step = 1; step <= 2; step++)
                {
                    int tc = fromCol + dir * step;
                    if (tc < 0 || tc >= 3) continue;
                    var found = FindInColumnByVisualRow(tc, desiredVisualRow);
                    if (found != null) return found;
                }
                return null;
            }

            Button BottomForColumn(int c)
            {
                if (c <= 1)
                {
                    if (IsNavValid(submitButton)) return submitButton;
                    if (IsNavValid(resetButton)) return resetButton;
                }
                else
                {
                    if (IsNavValid(resetButton)) return resetButton;
                    if (IsNavValid(submitButton)) return submitButton;
                }
                return null;
            }

            for (int c = 0; c < 3 && c < columns.Length; c++)
            {
                var col = columns[c];
                if (col == null) continue;
                var list = colLists[c];
                var rows = colVisualRow[c];

                // Clear disabled slotButton nav if not in active list
                if (col.slotButton != null && !list.Contains(col.slotButton))
                {
                    col.slotButton.navigation = new Navigation { mode = Navigation.Mode.None };
                }

                for (int i = 0; i < list.Count; i++)
                {
                    var btn = list[i];
                    int vRow = rows[i];
                    var nav = new Navigation { mode = Navigation.Mode.Explicit };
                    nav.selectOnUp = (i > 0) ? list[i - 1] : null;
                    nav.selectOnDown = (i + 1 < list.Count) ? list[i + 1] : BottomForColumn(c);
                    nav.selectOnLeft = FindHorizontalNeighbor(c, -1, vRow);
                    nav.selectOnRight = FindHorizontalNeighbor(c, +1, vRow);
                    btn.navigation = nav;
                }
            }

            Button BottomUpTarget(int preferredCol)
            {
                int[] order = preferredCol <= 0 ? new[] { 0, 1, 2 } : (preferredCol >= 2 ? new[] { 2, 1, 0 } : new[] { 1, 0, 2 });
                foreach (int c in order)
                {
                    if (colLists[c].Count > 0) return colLists[c][colLists[c].Count - 1];
                }
                return null;
            }

            if (submitButton != null)
            {
                var nav = new Navigation { mode = Navigation.Mode.Explicit };
                nav.selectOnUp = BottomUpTarget(0);
                nav.selectOnRight = IsNavValid(resetButton) ? resetButton : null;
                submitButton.navigation = nav;
            }

            if (resetButton != null)
            {
                var nav = new Navigation { mode = Navigation.Mode.Explicit };
                nav.selectOnUp = BottomUpTarget(2);
                nav.selectOnLeft = IsNavValid(submitButton) ? submitButton : null;
                resetButton.navigation = nav;
            }
        }

        private int CountFilledSlots()
        {
            int count = 0;
            for (int c = 0; c < 3; c++)
                if (!string.IsNullOrEmpty(_placedOptionIds[c])) count++;
            return count;
        }

        private void FocusFirstAvailableOption()
        {
            for (int c = 0; c < 3; c++)
            {
                var col = columns[c];
                if (col?.optionButtons == null) continue;
                for (int o = 0; o < 3; o++)
                {
                    if (_placedOptionIndices[c] == o) continue;
                    if (col.optionButtons[o] != null && col.optionButtons[o].gameObject.activeInHierarchy && col.optionButtons[o].interactable)
                    {
                        SelectUI(col.optionButtons[o]);
                        return;
                    }
                }
            }
        }

        private void FocusNextUnfilledOrSubmit()
        {
            for (int c = 0; c < 3; c++)
            {
                if (!string.IsNullOrEmpty(_placedOptionIds[c])) continue;
                var col = columns[c];
                if (col?.optionButtons == null) continue;
                for (int o = 0; o < 3; o++)
                {
                    if (_placedOptionIndices[c] == o) continue;
                    if (col.optionButtons[o] != null && col.optionButtons[o].gameObject.activeInHierarchy && col.optionButtons[o].interactable)
                    {
                        SelectUI(col.optionButtons[o]);
                        return;
                    }
                }
            }
            if (submitButton != null && submitButton.interactable)
            {
                SelectUI(submitButton);
                return;
            }
            if (resetButton != null && resetButton.interactable)
            {
                SelectUI(resetButton);
            }
        }

        private static void SelectUI(Selectable selectable)
        {
            if (selectable == null || EventSystem.current == null) return;
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(selectable.gameObject);
        }

        private void CancelAllDrags()
        {
            for (int c = 0; c < 3; c++)
                for (int o = 0; o < 3; o++)
                    if (_optionDrags[c, o] != null && _optionDrags[c, o].IsDragging)
                        _optionDrags[c, o].CancelDrag();
            _isDraggingAny = false;
        }
    }
}
