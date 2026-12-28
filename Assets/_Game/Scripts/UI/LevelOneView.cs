using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using BullyingGame.UI;
using BullyingGame.Dialogue;
using BullyingGame.Core;

namespace BullyingGame.LevelOne
{
    public partial class LevelOneView : MonoBehaviour
    {
        [SerializeField] private BullyingGame.Prologue.PrologueDialogueCanvas tutorialDialogue;
        [SerializeField] private GameOverUIController gameOverUI;
        [SerializeField] private QuestKataUIController questKataUI;
        [SerializeField] private PauseCanvasView pauseCanvas;
        private bool preserveQuestKataOnModal;
        private int dialogueVersion;
        private int wordAttemptVersion;

        public bool IsQuestKataOpen => questKataUI != null && questKataUI.IsOpen;

        public void SetQuestKataPaused(bool paused)
        {
            if (questKataUI != null) questKataUI.SetExternalPause(paused);
        }

        public void HideModalPreserveQuestKata()
        {
            preserveQuestKataOnModal = true;
            try { HideModal(); }
            finally { preserveQuestKataOnModal = false; }
        }

        public void ShowPauseOverQuestKata(Action resume, Action save, Action restart, Action menu, Action controls = null)
        {
            preserveQuestKataOnModal = true;
            try { ShowPause(resume, save, restart, menu, controls); }
            finally { preserveQuestKataOnModal = false; }
        }
        RectTransform canvas, modal, hud;
        TMP_Text title, objective, prompt, cardText, saveText;
        RectTransform promptBackdrop, actionPanel;
        RectTransform guidancePanel;
        TMP_Text guidanceText;
        Coroutine guidanceRoutine;
        Transform dynamicMinimapAnchor;
        LevelOneSaveData dayTwoProgress;
        Action closePuzzle, cancelModal;
        ScrollRect journalScroll;
        [Header("Keep the project's existing quest HUD")]
        [SerializeField] private bool useExistingHUD;
        [SerializeField] private Sprite questObjectiveBackground;
        [Header("Kartu Aksi")]
        [SerializeField] private CanvasGroup actionCardArtwork;
        [SerializeField] private Image actionCardImage;
        [Header("Dialog")]
        [SerializeField] private TMP_FontAsset speakerFont;
        [SerializeField] private TMP_FontAsset dialogueFont;
        CanvasGroup wordCardArtwork, activeCardArtwork;
        Image wordCardImage, activeCardImage;
        Coroutine cardReveal;
        WordPuzzleIntro wordIntro;
        Vector3 cardRestScale;
        RectTransform trackerPanel;
        WordCardData puzzle;
        readonly List<string> selected = new List<string>();
        int[] failures;
        Action solved, save;
        const string PuzzleInstructions = "Pilih tiga bagian secara berurutan. Pilih kotak terisi untuk melepas isinya.";
        string puzzleFeedback;
        RectTransform questLayer;
        RectTransform questBanner;
        QuestBannerGlow questGlow;
        Image questShade;
        AudioClip questCue;
        string announcedObjective;
        const float QuestHold = 2.8f;
        const float QuestTravel = .65f;
        TMP_Text questMessage, cardObjective;
        BullyingGame.Prologue.PrologueHud questMap;
        float questElapsed;
        Vector2 cardOrigin;
        bool puzzleVisible;
        [Header("Layout dari Canvas PRD Quest")]
        [SerializeField] TMP_Text questCenter, questDock;
        [SerializeField] RectTransform wordLayout;
        [SerializeField] GameObject advanceHint;
        Action advanceDialogue;
        internal bool HasDialoguePages { get; private set; }
        Coroutine readingRoutine;
        int dialogueOpenedFrame;
        bool ownsChoiceCursor, cursorWasVisible;
        CursorLockMode previousChoiceLock;

        [SerializeField] private DirectionalQuestLayout authoredDirectionalLayout;
        private bool usingAuthoredDirectionalLayout;
        [Header("Quest Kata Perpustakaan")]
        [SerializeField] private Vector2 choicePanelPosition = new Vector2(0, 174);
        [SerializeField] private Vector2 choiceUp = new Vector2(0, 75);
        [SerializeField] private Vector2 choiceLeft = new Vector2(-381, 0);
        [SerializeField] private Vector2 choiceRight = new Vector2(381, 0);
        [SerializeField] private Vector2 choiceDown = new Vector2(0, -75);
        [SerializeField] private Vector2 choiceSize = new Vector2(346, 66);
        [Tooltip("Ukuran pilihan menurut urutan atas, kiri, kanan, bawah. Biarkan kosong untuk menggunakan Choice Size.")]
        [SerializeField] private Vector2[] directionalChoiceSizes = Array.Empty<Vector2>();
        [SerializeField] private TMP_FontAsset directionalChoiceFont;
        [SerializeField] private Vector2 choiceQuestionPosition = new Vector2(0, 150);
        [SerializeField] private Vector2 choiceTimerPosition = new Vector2(0, -123);
        [SerializeField] private Vector2 choiceTimerSize = new Vector2(370, 8);
        [SerializeField] private Vector2 choiceHintPosition = new Vector2(0, -151);
        [SerializeField] private Color choiceBackground = new Color32(20, 35, 48, 231);
        [SerializeField] private Color choiceHighlight = new Color32(255, 210, 102, 255);
        [SerializeField] private Color choiceTextColor = Color.white;
        [SerializeField] private Color choiceTimerFull = new Color32(92, 232, 104, 255);
        [SerializeField] private Color choiceTimerEmpty = new Color32(231, 63, 66, 255);
        [SerializeField, Min(12)] private float choiceFontSize = 22;

        internal void AdvanceDialogue()
        {
            if (Time.frameCount != dialogueOpenedFrame) advanceDialogue?.Invoke();
        }

        internal Sprite RatnaPortrait => tutorialDialogue != null ? tutorialDialogue.RatnaPortrait : null;

        internal void UseTutorialDialogue()
        {
            if (tutorialDialogue != null) return;
            var prefab = Resources.Load<GameObject>("TutorialDialogueCanvas");
            tutorialDialogue = Instantiate(prefab, transform).GetComponent<BullyingGame.Prologue.PrologueDialogueCanvas>();
            tutorialDialogue.SetVisible(false);
        }

        internal void SetFamilyPortraits(Texture2D father, Texture2D mother, Shader shader, TMP_FontAsset font)
        {
            if (tutorialDialogue != null)
                tutorialDialogue.SetFamilyPortraits(father, mother, shader, font);
        }

        internal void EnableQuestDirection(Transform player, float radius, bool includeMap = false)
        {
            questMap = hud.gameObject.AddComponent<BullyingGame.Prologue.PrologueHud>();
            if (includeMap)
            {
                questMap.InitializeMinimap(hud, player);
                questMap.SetMapObjective(() => questMessage ? questMessage.text : "");
            }
            else questMap.InitializeDirection(hud, player, radius);
        }

        internal void EnableStoryQuestHud(Transform actor, Sprite background = null)
        {
            if (background != null) questObjectiveBackground = background;
            storyQuestMinimap = CreateQuestHud(actor);
            trackerPanel.gameObject.SetActive(false);
            promptBackdrop.gameObject.SetActive(false);
            actionPanel.gameObject.SetActive(false);
        }

        internal void ShowStoryObjective(string text, Transform target)
        {
            questMap?.SetMinimapTarget(target);
            if (questMessage.text != text) Announce(text);
        }

        internal void SetStoryQuestActor(Transform actor) => questMap.SetMinimapActor(actor);

        private bool objectiveAtTop;
        private RectTransform storyObjectiveBar;

        internal void UseTopStoryHud(TMP_FontAsset font, Sprite background)
        {
            dialogueFont = font != null ? font : TMP_Settings.defaultFontAsset;
            objectiveAtTop = true;
            questLayer = StoryOverlay.Rect(canvas, "Quest HUD", Vector2.zero, Vector2.zero);
            questLayer.anchorMin = Vector2.zero;
            questLayer.anchorMax = Vector2.one;
            if (background)
            {
                questMessage = CreateTopObjective(questLayer, background);
                storyObjectiveBar = (RectTransform)questMessage.transform.parent;
                storyObjectiveBar.gameObject.SetActive(false);
            }
            else
            {
                questMessage = Text(questLayer, "Quest Tengah", "", Vector2.zero, Vector2.zero, 46);
                StyleQuest(questMessage);
            }
            trackerPanel.gameObject.SetActive(false);
            actionPanel.gameObject.SetActive(false);
            saveText.gameObject.SetActive(false);
            promptBackdrop.gameObject.SetActive(false);
        }

        private Image storyInteractIcon;

        private Sprite keyboardInteract, gamepadInteract, gamepadTalk;
        private string lastPromptKey, lastPromptAction;

        internal void ConfigureStoryScreenPrompt(Sprite keyIcon, Sprite gamepadIcon, Sprite talkIcon, TMP_FontAsset font)
        {
            keyboardInteract = keyIcon;
            gamepadInteract = gamepadIcon;
            gamepadTalk = talkIcon;
            promptBackdrop.anchorMin = promptBackdrop.anchorMax = new Vector2(.5f, 0f);
            promptBackdrop.anchoredPosition = new Vector2(0f, 118f);
            promptBackdrop.GetComponent<Image>().enabled = false;
            var frame = StoryOverlay.Rect(promptBackdrop, "Bingkai interaksi", Vector2.zero, Vector2.zero);
            frame.anchorMin = Vector2.zero;
            frame.anchorMax = Vector2.one;
            frame.sizeDelta = Vector2.zero;
            frame.SetAsFirstSibling();
            var tile = frame.gameObject.AddComponent<WordResultTile>();
            tile.Style = WordResultTile.TileStyle.Paper;
            tile.raycastTarget = false;
            if (font != null) prompt.font = font;
            else if (dialogueFont != null) prompt.font = dialogueFont;
            prompt.fontSize = 36f;
            prompt.color = new Color32(14, 38, 78, 255);
            prompt.enableAutoSizing = true;
            prompt.fontSizeMin = 24f;
            prompt.fontSizeMax = 36f;
            prompt.raycastTarget = false;
            storyInteractIcon = StoryOverlay.Rect(promptBackdrop, "Ikon Interaksi", Vector2.zero, Vector2.zero)
                .gameObject.AddComponent<Image>();
            storyInteractIcon.sprite = keyIcon;
            storyInteractIcon.preserveAspect = true;
            storyInteractIcon.raycastTarget = false;
        }

        internal void SetStoryScreenPrompt(string key, string action)
        {
            bool visible = !string.IsNullOrEmpty(action);
            promptBackdrop.gameObject.SetActive(visible);
            if (!visible) return;
            if (key == lastPromptKey && action == lastPromptAction) return;
            lastPromptKey = key;
            lastPromptAction = action;
            bool pad = key == "X" || key == "A";
            var icon = key == "A" ? gamepadTalk : key == "X" ? gamepadInteract :
                string.Equals(key, "E", StringComparison.OrdinalIgnoreCase) ? keyboardInteract : null;
            storyInteractIcon.sprite = icon;
            storyInteractIcon.enabled = icon != null;
            prompt.text = icon != null || string.IsNullOrEmpty(key) ? action : $"[{key}] {action}";

            float iconWidth = icon == null ? 0f : pad ? 106f : 66f;
            float indent = iconWidth > 0 ? iconWidth + 18f : 0f;
            float textWidth = Mathf.Clamp(Mathf.Ceil(prompt.GetPreferredValues(prompt.text).x) + 14f, 165f, 540f);
            promptBackdrop.sizeDelta = new Vector2(textWidth + indent + 64f, 98f);
            storyInteractIcon.rectTransform.sizeDelta = new Vector2(iconWidth, pad ? 74f : 66f);
            storyInteractIcon.rectTransform.anchoredPosition = new Vector2(-(textWidth + 18f) * .5f, 4f);
            prompt.rectTransform.anchoredPosition = new Vector2(indent * .5f, 4f);
            prompt.rectTransform.sizeDelta = new Vector2(textWidth, 74f);
        }

        internal void SetTopStoryObjective(string text)
        {
            if (questMessage != null && questMessage.text != text) Announce(text);
        }

        internal void UseStoryWordCard(Sprite sprite)
        {
            if (sprite == null) return;
            var card = StoryOverlay.Rect(canvas, "Canvas_KartuKata", Vector2.zero, Vector2.zero);
            card.anchorMin = Vector2.zero;
            card.anchorMax = Vector2.one;
            wordCardArtwork = card.gameObject.AddComponent<CanvasGroup>();
            card.gameObject.AddComponent<Image>().color = new Color(.02f, .04f, .06f, .78f);
            wordCardImage = StoryOverlay.Rect(card, "Image_KartuAksi", Vector2.zero, new Vector2(570, 760))
                .gameObject.AddComponent<Image>();
            wordCardImage.sprite = sprite;
            wordCardImage.preserveAspect = true;
            card.gameObject.SetActive(false);
        }

        internal void EnsureStoryWordCard(Sprite sprite)
        {
            if (wordCardArtwork == null || wordCardImage == null || wordCardImage.sprite == null)
                UseStoryWordCard(sprite);
        }

        RectTransform storyQuestMinimap;

        RectTransform CreateQuestHud(Transform actor)
        {
            questLayer = StoryOverlay.Rect(canvas, "Quest HUD", Vector2.zero, Vector2.zero);
            questLayer.anchorMin = Vector2.zero;
            questLayer.anchorMax = Vector2.one;
            questLayer.sizeDelta = Vector2.zero;
            questMap = questLayer.gameObject.AddComponent<BullyingGame.Prologue.PrologueHud>();
            var minimap = questMap.InitializeMinimap(questLayer, actor);
            questMap.SetMapObjective(() => questMessage ? questMessage.text : "");
            var background = questObjectiveBackground ? questObjectiveBackground : Level03PresentationAssets.Load()?.ObjectiveBackground;
            if (background)
            {
                if (questCenter) questCenter.gameObject.SetActive(false);
                if (questDock) questDock.gameObject.SetActive(false);
                if (!questObjectiveBackground)
                {
                    questMessage = CreateTopObjective(questLayer, background);
                    storyObjectiveBar = (RectTransform)questMessage.transform.parent;
                    storyObjectiveBar.gameObject.SetActive(false);
                    return minimap;
                }

                // Preserve the existing reveal cue and motion on the school HUD.
                questCue = Resources.Load<AudioClip>("SFX/QuestReveal");
                var shade = StoryOverlay.Rect(questLayer, "Redup", Vector2.zero, Vector2.zero);
                shade.anchorMin = Vector2.zero;
                shade.anchorMax = Vector2.one;
                questShade = shade.gameObject.AddComponent<Image>();
                questShade.raycastTarget = false;
                questShade.enabled = false;
                questBanner = StoryOverlay.Rect(questLayer, "Tujuan Quest", new Vector2(0, -32), new Vector2(880, 88));
                questBanner.anchorMin = questBanner.anchorMax = new Vector2(.5f, 1f);
                var glow = StoryOverlay.Rect(questBanner, "Sorotan", Vector2.zero, Vector2.zero);
                glow.anchorMin = Vector2.zero;
                glow.anchorMax = Vector2.one;
                questGlow = glow.gameObject.AddComponent<QuestBannerGlow>();
                questGlow.raycastTarget = false;
                questMessage = CreateObjectiveLabel(questBanner, questObjectiveBackground);
                questBanner.gameObject.SetActive(false);
                return minimap;
            }
            if (questCenter != null && questDock != null)
            {
                questMessage = Instantiate(questCenter, questLayer, false);
                questMessage.gameObject.SetActive(true);
                questMessage.text = "";
                questCenter.gameObject.SetActive(false);
                questDock.gameObject.SetActive(false);
                return minimap;
            }
            questMessage = Text(questLayer, "Quest", "", Vector2.zero, Vector2.zero, 46);
            StyleQuest(questMessage);
            return minimap;
        }

        internal static TMP_Text CreateTopObjective(RectTransform parent, Sprite sprite)
        {
            var bar = StoryOverlay.Rect(parent, "Tujuan Quest", new Vector2(0, -75), new Vector2(880, 88));
            bar.anchorMin = bar.anchorMax = new Vector2(.5f, 1f);
            return CreateObjectiveLabel(bar, sprite);
        }

        static TMP_Text CreateObjectiveLabel(RectTransform bar, Sprite sprite)
        {
            var backing = StoryOverlay.Rect(bar, "Kontras teks", Vector2.zero, Vector2.zero);
            backing.anchorMin = new Vector2(.005f, .18f);
            backing.anchorMax = new Vector2(.995f, .82f);
            var backingImage = backing.gameObject.AddComponent<Image>();
            backingImage.color = new Color32(13, 27, 52, 219);
            backingImage.raycastTarget = false;
            var art = StoryOverlay.Rect(bar, "Gradasi", Vector2.zero, Vector2.zero);
            art.anchorMin = Vector2.zero;
            art.anchorMax = Vector2.one;
            var background = art.gameObject.AddComponent<Image>();
            background.sprite = sprite;
            background.enabled = sprite != null;
            background.raycastTarget = false;
            var label = Text(bar, "Instruksi", "", Vector2.zero, Vector2.zero, 30);
            var font = Level03PresentationAssets.Load()?.ObjectiveFont;
            if (font) label.font = font;
            label.raycastTarget = false;
            label.rectTransform.anchorMin = new Vector2(.035f, .19f);
            label.rectTransform.anchorMax = new Vector2(.965f, .81f);
            label.alignment = TextAlignmentOptions.Center;
            label.color = Color.white;
            label.enableAutoSizing = true;
            label.fontSizeMin = 20;
            label.fontSizeMax = 30;
            return label;
        }

        void StyleQuest(TMP_Text text)
        {
            text.font = dialogueFont;
            text.color = new Color32(255, 220, 124, 255);
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            text.fontMaterial.SetColor(TMPro.ShaderUtilities.ID_OutlineColor, new Color32(28, 33, 42, 255));
            text.outlineWidth = .22f;
        }

        void Announce(string message)
        {
            questMessage.text = message;
            if (storyObjectiveBar != null)
            {
                storyObjectiveBar.gameObject.SetActive(!string.IsNullOrEmpty(message));
                return;
            }
            if (questBanner != null) return;
            questElapsed = 0;
            PositionQuest();
        }

        void LateUpdate()
        {
            if (questLayer == null) return;
            bool visible = hud.gameObject.activeSelf || puzzleVisible;
            questLayer.gameObject.SetActive(visible);
            if (!visible || storyObjectiveBar != null) return;
            if (questBanner != null)
            {
                UpdateQuestBanner();
                return;
            }
            questElapsed += Time.unscaledDeltaTime;
            PositionQuest();
        }

        void UpdateQuestBanner()
        {
            string message = questMessage.text;
            bool show = !puzzleVisible && !string.IsNullOrWhiteSpace(message) &&
                !Campaign.ChapterClosingTransition.IsOpening && Time.timeScale > 0 &&
                (LoadingScreenController.Instance == null || !LoadingScreenController.Instance.IsLoading) &&
                (GameStateManager.Instance == null || GameStateManager.Instance.CurrentState == GameState.Playing);
            questBanner.gameObject.SetActive(show);
            if (!show)
            {
                questShade.enabled = false;
                return;
            }

            // Only count time and play the cue when the instruction actually reaches the player.
            if (announcedObjective != message)
            {
                announcedObjective = message;
                questElapsed = 0;
                BullyingGame.Audio.AudioManager.Instance?.PlaySFX(questCue, .72f);
            }
            else questElapsed += Time.unscaledDeltaTime;

            float travel = Mathf.SmoothStep(0, 1, (questElapsed - QuestHold) / QuestTravel);
            float focus = 1 - travel;
            float entrance = Mathf.SmoothStep(0, 1, questElapsed / .22f);
            float pulse = .5f + .5f * Mathf.Sin(questElapsed * 5f);
            float width = Mathf.Min(880f, canvas.rect.width * .55f);
            questBanner.sizeDelta = new Vector2(width, 88);
            questBanner.anchoredPosition = new Vector2(0, Mathf.Lerp(-questLayer.rect.height * .5f, -75, travel));
            questBanner.localScale = Vector3.one * (1 + focus * Mathf.Lerp(-.12f, .32f, entrance));
            questMessage.color = Color.Lerp(Color.white, new Color32(255, 222, 108, 255), focus);
            questMessage.fontStyle = focus > .05f ? FontStyles.Bold : FontStyles.Normal;
            questShade.enabled = questGlow.enabled = focus > 0;
            if (focus <= 0) return;
            questShade.color = new Color(.025f, .06f, .16f, .33f * focus * entrance);
            questGlow.canvasRenderer.SetAlpha(focus * (.62f + .38f * pulse));
        }

        void PositionQuest()
        {
            var rect = questMessage.rectTransform;
            if (objectiveAtTop)
            {
                rect.anchorMin = rect.anchorMax = new Vector2(.5f, 1f);
                rect.pivot = new Vector2(.5f, 1f);
                rect.anchoredPosition = new Vector2(0f, -35f);
                rect.sizeDelta = new Vector2(Mathf.Min(1300f, canvas.rect.width * .91f), 100f);
                return;
            }
            float t = Mathf.SmoothStep(0, 1, Mathf.Clamp01((questElapsed - 10f) / .55f));
            if (questCenter != null && questDock != null)
            {
                var a = questCenter.rectTransform;
                var b = questDock.rectTransform;
                rect.anchorMin = Vector2.Lerp(a.anchorMin,b.anchorMin,t);
                rect.anchorMax = Vector2.Lerp(a.anchorMax,b.anchorMax,t);
                rect.pivot = Vector2.Lerp(a.pivot,b.pivot,t);
                rect.anchoredPosition = Vector2.Lerp(a.anchoredPosition, QuestDockPosition(b.anchoredPosition), t);
                rect.sizeDelta = Vector2.Lerp(a.sizeDelta,b.sizeDelta,t);
                questMessage.fontSize = Mathf.Lerp(questCenter.fontSize,questDock.fontSize,t);
                var style = t >= 1 ? questDock : questCenter;
                questMessage.font = style.font;
                questMessage.color = style.color;
                questMessage.alignment = t >= 1 && storyQuestMinimap != null ? TextAlignmentOptions.TopRight : style.alignment;
                return;
            }
            rect.anchorMin = rect.anchorMax = Vector2.Lerp(new Vector2(.5f, .53f), Vector2.one, t);
            rect.pivot = Vector2.Lerp(Vector2.one * .5f, Vector2.one, t);
            rect.anchoredPosition = Vector2.Lerp(Vector2.zero, QuestDockPosition(new Vector2(-24, -194)), t);
            rect.sizeDelta = new Vector2(Mathf.Lerp(Mathf.Min(1080, canvas.rect.width * .88f), 370, t), 130);
            questMessage.fontSize = Mathf.Lerp(46, 28, t);
            questMessage.alignment = t >= 1 ? TextAlignmentOptions.TopRight : TextAlignmentOptions.Center;
        }

        Vector2 QuestDockPosition(Vector2 authoredPosition)
        {
            if (storyQuestMinimap == null) return authoredPosition;
            const float gapBelowMinimap = 12f;
            return storyQuestMinimap.anchoredPosition + new Vector2(storyQuestMinimap.rect.xMax,
                storyQuestMinimap.rect.yMin - gapBelowMinimap);
        }

        void Awake()
        {
            if (authoredDirectionalLayout == null)
                authoredDirectionalLayout = GetComponentInChildren<DirectionalQuestLayout>(true);
            authoredDirectionalLayout?.Hide();
            if (actionCardArtwork != null && actionCardImage != null)
            {
                actionCardArtwork.gameObject.SetActive(false);
            }

            var wordCard = transform.Find("Canvas_KartuKata");
            if (wordCard != null)
            {
                wordCardArtwork = wordCard.GetComponent<CanvasGroup>();
                // The artwork image still has the name from the duplicated action card.
                wordCardImage = wordCard.Find("Image_KartuAksi")?.GetComponent<Image>();
                wordCard.gameObject.SetActive(false);
            }

            if (tutorialDialogue != null) tutorialDialogue.SetVisible(false);
            var root = new GameObject("Level01 PRD Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(transform, false); canvas = root.GetComponent<RectTransform>();
            var c = root.GetComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 200;
            var scaler = root.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = .5f;
            hud = StoryOverlay.Rect(canvas, "Gameplay HUD", Vector2.zero, Vector2.zero); hud.anchorMin = Vector2.zero; hud.anchorMax = Vector2.one; hud.sizeDelta = Vector2.zero;
            var tracker = Panel(hud, "Quest tracker", new Vector2(-650, 410), new Vector2(560, 190));
            trackerPanel = tracker;
            title = Text(tracker, "Title", "", new Vector2(0, 53), new Vector2(520, 50), 28);
            objective = Text(tracker, "Objective", "", new Vector2(0, -20), new Vector2(520, 100), 25);
            promptBackdrop = Panel(hud, "Prompt backdrop", new Vector2(0, -260), new Vector2(1120, 90));
            prompt = Text(promptBackdrop, "Interaction prompt", "", Vector2.zero, new Vector2(1080, 80), 29); prompt.alignment = TextAlignmentOptions.Center;
            var cards = actionPanel = Panel(hud, "Kartu Aksi", new Vector2(620, -410), new Vector2(610, 160));
            Text(cards, "Label", "KARTU AKSI", new Vector2(0, 48), new Vector2(570, 35), 23);
            cardText = Text(cards, "Cards", "", new Vector2(0, -15), new Vector2(570, 85), 25);
            saveText = Text(hud, "Save and controls", "", new Vector2(-560, -480), new Vector2(720, 65), 21);
            var director = GetComponent<LevelOneDirector>();
            if (director != null && director.IsDayTwo) CreateQuestHud(director.Player.transform);
        }
        public void ShowCompanionGuidance(string speaker, string message, float duration = 3.5f)
        {
            if (string.IsNullOrWhiteSpace(message)) return;
            if (modal != null && modal.gameObject.activeSelf) return;

            if (tutorialDialogue != null)
            {
                int version = ++dialogueVersion;
                if (advanceHint != null) advanceHint.SetActive(false);
                if (guidanceRoutine != null) StopCoroutine(guidanceRoutine);
                guidanceRoutine = StartCoroutine(PlayGuidancePages(message, duration, version,
                    page => tutorialDialogue.ShowLine(speaker ?? "", page), () => tutorialDialogue.SetVisible(false)));
                return;
            }

            if (hud == null) return;
            if (guidancePanel == null)
            {
                guidancePanel = Panel(hud, "Companion Guidance Toast", new Vector2(0, -370), new Vector2(960, 86));
                var img = guidancePanel.GetComponent<Image>();
                if (img != null) img.raycastTarget = false;
                guidanceText = Text(guidancePanel, "Text", "", Vector2.zero, new Vector2(910, 74), 26);
                guidanceText.alignment = TextAlignmentOptions.Center;
                guidanceText.raycastTarget = false;
            }
            guidancePanel.gameObject.SetActive(true);
            if (guidanceRoutine != null) StopCoroutine(guidanceRoutine);
            guidanceRoutine = StartCoroutine(PlayGuidancePages(message, duration, ++dialogueVersion,
                page =>
                {
                    guidanceText.text = string.IsNullOrEmpty(speaker) ? page : $"<b>{speaker}:</b> {page}";
                    BullyingGame.NPC.FaceController.Speak(speaker, page);
                },
                () => { guidancePanel.gameObject.SetActive(false); BullyingGame.NPC.FaceController.Silence(); }));
        }

        internal bool GuidanceShowing => guidanceRoutine != null;

        private UnseenSide.Cutscenes.PrologueDialoguePanel subtitles;

        // Timed lines in a cinematic moment look like the timeline cutscenes, not like the talking box.
        internal void ShowSubtitle(string speaker, string message, float duration)
        {
            if (string.IsNullOrWhiteSpace(message)) return;
            if (modal != null && modal.gameObject.activeSelf) return;
            if (!subtitles)
            {
                subtitles = Instantiate(Resources.Load<UnseenSide.Cutscenes.PrologueDialoguePanel>("CutsceneDialogueCanvas"), transform);
                // Stay above the phone and the red pressure screen.
                subtitles.GetComponent<Canvas>().sortingOrder = 460;
            }
            HideGuidanceToast();
            guidanceRoutine = StartCoroutine(PlaySubtitle(speaker ?? "", message, Mathf.Max(1f, duration), ++dialogueVersion));
        }

        private IEnumerator PlaySubtitle(string speaker, string message, float duration, int version)
        {
            var pages = DialogueReading.Pages(message);
            float total = DialogueReading.TotalSeconds(pages);
            var screen = subtitles.GetComponent<Canvas>();
            foreach (string page in pages)
            {
                float length = duration * DialogueReading.Seconds(page) / total;
                subtitles.Show(speaker, page, null, 0f, length);
                // Same fades as PrologueDialogueMixer.
                for (float time = 0f; time < length; time += DialogueReading.IsPaused ? 0f : Time.unscaledDeltaTime)
                {
                    if (dialogueVersion != version || (modal != null && modal.gameObject.activeSelf)) break;
                    screen.enabled = !DialogueReading.IsPaused;
                    subtitles.visibility.alpha = Mathf.Clamp01(time / .12f) * Mathf.Clamp01((length - time) / .18f);
                    yield return null;
                }
                if (dialogueVersion != version || (modal != null && modal.gameObject.activeSelf)) break;
            }
            subtitles.Hide();
            guidanceRoutine = null;
        }

        private KeyHint jumpHint;
        internal void ShowJumpHint(bool visible)
        {
            if (!jumpHint)
            {
                if (!visible || hud == null) return;
                jumpHint = KeyHint.Jump(hud, 50);
                var rect = (RectTransform)jumpHint.transform;
                rect.anchorMin = rect.anchorMax = new Vector2(.5f, 0);
                rect.anchoredPosition = new Vector2(0, 118);
            }
            if (jumpHint.gameObject.activeSelf != visible) jumpHint.gameObject.SetActive(visible);
        }

        public void HideGuidanceToast()
        {
            if (guidanceRoutine != null) { StopCoroutine(guidanceRoutine); guidanceRoutine = null; }
            if (guidancePanel != null) guidancePanel.gameObject.SetActive(false);
            if (subtitles) subtitles.Hide();
            if (tutorialDialogue != null && (modal == null || !modal.gameObject.activeSelf))
                tutorialDialogue.SetVisible(false);
        }

        private IEnumerator PlayGuidancePages(string message, float duration, int version, Action<string> display, Action hide)
        {
            var pages = DialogueReading.Pages(message);
            float total = DialogueReading.TotalSeconds(pages);
            float available = Mathf.Max(1f, duration);
            foreach (string page in pages)
            {
                if (dialogueVersion != version || (modal != null && modal.gameObject.activeSelf)) break;
                display(page);
                yield return DialogueReading.Wait(available * DialogueReading.Seconds(page) / total);
            }
            if (dialogueVersion == version && (modal == null || !modal.gameObject.activeSelf)) hide();
            guidanceRoutine = null;
        }

        public void Refresh(LevelOneDirector director, string[] cards, int active)
        {
            hud.gameObject.SetActive(!director.IsModal);
            actionPanel.gameObject.SetActive(!director.IsDayTwo);
            title.text = director.QuestTitle; objective.text = director.Objective;
            trackerPanel.gameObject.SetActive(!useExistingHUD && !director.IsDayTwo);
            var flow = director.DayTwoFlow;
            var target = director.Target;
            if (director.IsDayTwo)
            {
                if (questMessage.text != director.Objective) Announce(director.Objective);
                questMap.SetPursuer(flow.ActivePursuer, flow.Patrolling);
                if (flow.HasLibraryRoute) UpdateSearchHud(flow, director.IsModal);
                var student = flow.InterviewStudent;
                if (flow.LibraryActive) questMap.SetMinimapTarget(flow.LibraryTarget);
                else if (flow.HasLibraryRoute) questMap.SetMinimapTarget(flow.LibraryGuide);
                else if (student != null) questMap.SetMinimapTarget(student.transform);
                else if (target != null)
                {
                    Vector3 navPos = flow.GetActiveNavigationPosition(target, out _);
                    if (dynamicMinimapAnchor == null)
                    {
                        var go = new GameObject("Level01 Dynamic Minimap Anchor");
                        go.transform.SetParent(transform, false);
                        dynamicMinimapAnchor = go.transform;
                    }
                    dynamicMinimapAnchor.position = navPos;
                    questMap.SetMinimapTarget(dynamicMinimapAnchor, target.transform);
                }
                else questMap.SetMinimapTarget(null);
            }
            bool canAsk = flow != null && flow.CanAsk;
            bool worldPromptActive = false;
            if (director.Nearest != null)
            {
                var wp = director.Nearest.GetComponent<BullyingGame.Interaction.HoverInteraction>();
                worldPromptActive = wp != null && wp.isActiveAndEnabled && wp.IsPromptVisible;
            }
            if (flow != null && flow.HasLibraryRoute)
            {
                if (storyInteractIcon == null) Level03PresentationAssets.ConfigureScreenPrompt(this);
                string action = flow.LibraryActive ? flow.LibraryPrompt :
                    director.Step?.id == "greet" && Vector3.Distance(director.Player.transform.position, flow.LibraryGuide.position) <= 2.5f ? "Bicara dengan Radit" : "";
                bool talk = flow.LibraryActive ? flow.LibraryConversation : director.Step?.id == "greet";
                SetStoryScreenPrompt(talk ? StoryInput.TalkKey : director.InteractPrompt, action);
            }
            else
            {
                string key = canAsk || StoryInput.IsConversation(director.Nearest) ? StoryInput.TalkKey : director.InteractPrompt;
                prompt.text = canAsk ? FormatControl(key, "Tanya " + flow.StudentName) :
                    director.Nearest == null ? "" : FormatControl(key, director.Nearest.GetPromptText());
                promptBackdrop.gameObject.SetActive(canAsk || (director.Nearest != null && !worldPromptActive));
            }
            cardText.text = cards.Length == 0 ? "Dekati penanda tujuan untuk melihat aksi." : string.Join("    ", cards.Select((s, i) => (i == active ? "<color=#FFD46B>" : "<color=#C2D6DF>") + (i + 1) + "  " + s + "</color>"));
            saveText.text = director.SaveFailed ? "Simpan gagal. Coba simpan lagi dari menu jeda." : "";
        }
        static TMP_Text Text(Transform p, string name, string text, Vector2 position, Vector2 size, float font) => StoryOverlay.Text(p, name, text, position, size, font);
        static RectTransform Panel(Transform p, string name, Vector2 position, Vector2 size)
        {
            var r = StoryOverlay.Rect(p, name, position, size); r.gameObject.AddComponent<Image>().color = new Color(.025f, .06f, .1f, .96f); return r;
        }
        RectTransform Modal(string name)
        {
            HideModal(); hud.gameObject.SetActive(false);
            if (epilogue) return EpiloguePanel(name);
            modal = Panel(canvas, "Modal", Vector2.zero, new Vector2(4000, 3000));
            modal.GetComponent<Image>().color = new Color(.01f, .02f, .04f, .82f);
            var panel = Panel(modal, name, Vector2.zero, new Vector2(1220, 850));
            Text(panel, "Heading", name, new Vector2(0, 355), new Vector2(1120, 70), 32); return panel;
        }
        public void HideModal()
        {
            pauseCanvas?.Hide();
            if (ownsChoiceCursor)
            {
                Cursor.lockState = previousChoiceLock;
                Cursor.visible = cursorWasVisible;
                ownsChoiceCursor = false;
            }
            if (!preserveQuestKataOnModal && questKataUI != null && questKataUI.IsOpen)
                questKataUI.ClosePuzzle();
            puzzleVisible = false;
            advanceDialogue = null;
            BullyingGame.NPC.FaceController.Silence();
            if (epilogue) epilogue.EndTalk();
            HasDialoguePages = false;
            if (readingRoutine != null) StopCoroutine(readingRoutine);
            readingRoutine = null;
            if (advanceHint != null) advanceHint.SetActive(false);
            dialogueVersion++;
            if (tutorialDialogue != null)
            {
                tutorialDialogue.ApplyDirectionalOffset(Vector2.zero);
                tutorialDialogue.SetVisible(false);
            }
            HideCardArtwork();
            cancelModal = null;
            journalScroll = null;
            controlHelp = null;
            puzzleHelp = null;
            if (modal == null) return;
            var events = UnityEngine.EventSystems.EventSystem.current;
            var focused = events != null ? events.currentSelectedGameObject : null;
            if (focused != null && focused.transform.IsChildOf(modal))
                events.SetSelectedGameObject(null);
            if (usingAuthoredDirectionalLayout)
            {
                authoredDirectionalLayout.Hide();
                usingAuthoredDirectionalLayout = false;
            }
            else
            {
                modal.gameObject.SetActive(false);
                Destroy(modal.gameObject);
            }
            modal = null;
        }
        public void CancelModal()
        {
            if (pauseCanvas != null && pauseCanvas.TryCloseTutorial()) return;
            cancelModal?.Invoke();
        }

        public void ScrollJournal(float delta)
        {
            if (journalScroll != null && Mathf.Abs(delta) > .001f)
                journalScroll.verticalNormalizedPosition = Mathf.Clamp01(journalScroll.verticalNormalizedPosition + delta);
        }

        public void ShowLines(string[] lines, Action finished)
            => PresentDialogue(lines?.Select(DialogueReading.ParseNamed).ToArray(), null, finished, skippable: false);

        public void ShowDialogueData(BullyingGame.Dialogue.DialogueData data, Action<BullyingGame.Dialogue.DialogueLine> onLineDisplayed, Action finished)
            => ShowDialogueLines(data != null ? data.lines : null, onLineDisplayed, finished);

        public void ShowDialogueLines(DialogueLine[] lines, Action<DialogueLine> onLineDisplayed, Action finished)
            => PresentDialogue(lines, onLineDisplayed, finished, skippable: false);

        public void ShowCinematicLines(string[] lines, Action finished)
            => PresentDialogue(lines?.Select(DialogueReading.ParseNamed).ToArray(), null, finished, skippable: true);

        private void PresentDialogue(DialogueLine[] lines, Action<DialogueLine> onLineDisplayed,
            Action finished, bool skippable, string[] correctPhrases = null)
        {
            if (lines == null || lines.Length == 0) { finished?.Invoke(); return; }
            var pages = DialogueReading.Paginate(lines);
            if (pages.Length == 0) { finished?.Invoke(); return; }
            HideModal();
            hud.gameObject.SetActive(false);
            modal = StoryOverlay.Rect(canvas, "Dialog", Vector2.zero, Vector2.zero);
            modal.anchorMin = Vector2.zero;
            modal.anchorMax = Vector2.one;
            modal.sizeDelta = Vector2.zero;
            var owner = modal;
            GameObject hint;
            TMP_Text speaker = null, body = null, counter = null;
            Button skipButton = null;
            bool reading = true;
            int index = 0;
            bool ended = false;

            void Finish()
            {
                if (ended || reading || DialogueReading.IsPaused || Time.frameCount == dialogueOpenedFrame) return;
                ended = true;
                HideModal();
                finished?.Invoke();
            }

            if (tutorialDialogue != null)
            {
                if (advanceHint != null) advanceHint.SetActive(false);
                var nextHint = (RectTransform)KeyHint.Next(modal, 54).transform;
                nextHint.anchorMin = nextHint.anchorMax = new Vector2(.75f, .085f);
                hint = nextHint.gameObject;
                if (skippable)
                {
                    skipButton = StoryOverlay.Button(modal, "Lewati adegan", Vector2.zero, new Vector2(215, 50), Finish);
                    KeyHint.Dress(skipButton, 64, false);
                    AnchorDialogueButton(skipButton, -70);
                    ((RectTransform)skipButton.transform).anchoredPosition += new Vector2(0, 16);
                }
            }
            else
            {
                var panel = Panel(modal, "Percakapan", Vector2.zero, Vector2.zero);
                panel.anchorMin = new Vector2(.07f, 0);
                panel.anchorMax = new Vector2(.93f, 0);
                panel.pivot = new Vector2(.5f, 0);
                panel.sizeDelta = new Vector2(0, 230);
                panel.anchoredPosition = new Vector2(0, 24);
                speaker = Text(panel, "Speaker", "", Vector2.zero, Vector2.zero, 31);
                body = Text(panel, "Dialogue", "", Vector2.zero, Vector2.zero, 32);
                StretchDialogueText(speaker, 165, 53);
                StretchDialogueText(body, 65, 100);
                speaker.color = new Color32(255, 212, 111, 255);
                if (speakerFont != null) speaker.font = speakerFont;
                if (dialogueFont != null) body.font = dialogueFont;
                body.enableAutoSizing = true;
                body.fontSizeMin = 22;
                body.fontSizeMax = 32;
                body.alignment = TextAlignmentOptions.MidlineLeft;
                counter = Text(panel, "Page", "", Vector2.zero, new Vector2(160, 44), 22);
                counter.rectTransform.anchorMin = counter.rectTransform.anchorMax = Vector2.zero;
                counter.rectTransform.anchoredPosition = new Vector2(115, 34);
                var next = StoryOverlay.Button(panel, "Lanjut", Vector2.zero, new Vector2(180, 50), AdvanceDialogue);
                KeyHint.Dress(next, 50, true);
                AnchorDialogueButton(next, -122);
                hint = next.gameObject;
                if (skippable)
                {
                    skipButton = StoryOverlay.Button(panel, "Lewati adegan", Vector2.zero, new Vector2(215, 50), Finish);
                    KeyHint.Dress(skipButton, 54, false);
                    AnchorDialogueButton(skipButton, -250);
                }
            }

            void Display()
            {
                var line = pages[index];
                string name = line.speakerName ?? "";
                string text = line.text ?? "";
                if (tutorialDialogue != null && index == 0 && correctPhrases != null) tutorialDialogue.ShowCorrectSentence(correctPhrases);
                else if (tutorialDialogue != null) tutorialDialogue.ShowLine(name, text);
                else
                {
                    speaker.text = name;
                    body.text = text;
                    BullyingGame.NPC.FaceController.Speak(name, text);
                    counter.text = (index + 1) + " / " + pages.Length;
                }
                float delay = DialogueReading.InteractiveDelay(text);
                reading = delay > 0f;
                hint.SetActive(!reading);
                if (skipButton != null) skipButton.gameObject.SetActive(!reading);
                dialogueOpenedFrame = Time.frameCount;
                int version = ++dialogueVersion;
                if (reading)
                {
                    readingRoutine = StartCoroutine(RevealDialogueAdvance(delay, owner, version, () =>
                    {
                        reading = false;
                        hint.SetActive(true);
                        if (skipButton != null) skipButton.gameObject.SetActive(true);
                    }));
                }
                if (!line.ContinuesPreviousLine)
                {
                    if (line.voiceClip != null) BullyingGame.Audio.AudioManager.Instance?.PlaySFX(line.voiceClip);
                    onLineDisplayed?.Invoke(line);
                    if (epilogue) epilogue.Speak(name);
                }
            }

            advanceDialogue = () =>
            {
                if (reading || DialogueReading.IsPaused) return;
                UIAudio.Confirm();
                if (index + 1 == pages.Length) Finish();
                else { index++; Display(); }
            };
            HasDialoguePages = true;
            cancelModal = Finish;
            Display();
        }

        private IEnumerator RevealDialogueAdvance(float delay, RectTransform owner, int version, Action reveal)
        {
            yield return DialogueReading.Wait(delay);
            readingRoutine = null;
            if (owner && modal == owner && dialogueVersion == version)
            {
                dialogueOpenedFrame = Time.frameCount;
                reveal();
            }
        }
        static void StretchDialogueText(TMP_Text text, float bottom, float height)
        {
            var rect = text.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.right;
            rect.offsetMin = new Vector2(36, bottom);
            rect.offsetMax = new Vector2(-36, bottom + height);
        }
        static void AnchorDialogueButton(Button button, float offset)
        {
            var rect = (RectTransform)button.transform;
            rect.anchorMin = rect.anchorMax = Vector2.right;
            rect.anchoredPosition = new Vector2(offset, 34);
        }
        public void SetGameplayVisible(bool visible) => hud.gameObject.SetActive(visible);
        public void RefreshCampaign(string questTitle, string currentObjective, string interaction, string saveWarning, bool modalOpen,
            Transform player = null, Transform destination = null)
        {
            hud.gameObject.SetActive(!modalOpen);
            if (questMessage == null)
            {
                var assets = Level03PresentationAssets.Load();
                questMessage = CreateTopObjective(hud, assets?.ObjectiveBackground);
            }
            if (questMap != null) questMap.SetMinimapTarget(destination);
            actionPanel.gameObject.SetActive(false);
            trackerPanel.gameObject.SetActive(false);
            questMessage.text = currentObjective;
            if (epilogue)
            {
                int separator = interaction.IndexOf("] ", StringComparison.Ordinal);
                SetStoryScreenPrompt(separator > 0 ? interaction.Substring(1, separator - 1) : "",
                    separator > 0 ? interaction.Substring(separator + 2) : interaction);
            }
            else
            {
                prompt.text = interaction;
                promptBackdrop.gameObject.SetActive(!string.IsNullOrEmpty(interaction));
            }
            saveText.text = saveWarning;
        }

        /// <summary>Confirmations and short notices, on the same card as the main menu.</summary>
        public void ShowNotice(string heading, string body, string[] options, Action<int> picked, Action back = null)
        {
            HideModal();
            hud.gameObject.SetActive(false);
            modal = DialogCard.Backdrop(canvas, "Modal");
            cancelModal = back;
            DialogCard.Build(modal, heading, body, options, picked);
        }

        public void ShowOptions(string heading, string body, string[] options, Action<int> picked, Action back = null)
        {
            var panel = Modal(heading);
            cancelModal = back;
            var task = Text(panel, "Task", body, new Vector2(0, 160), new Vector2(1090, 280), 28);
            if (epilogue) StyleEpilogueText(task);
            float height = Mathf.Min(74, 290f / Mathf.Max(1, options.Length));
            for (int i = 0; i < options.Length; i++)
            {
                int index = i;
                float y = epilogue ? -45 - i * (height + 23) : -35 - i * (height + 9);
                var button = StoryOverlay.Button(panel, options[i], new Vector2(0, y),
                    new Vector2(1080, height), () => picked(index));
                if (epilogue) StyleEpilogueButton(button);
                if (i == 0) Select(button);
            }
        }

        public void ShowDirectionalChoices(string question, string[] answers, int lives, float seconds,
            float duration, Action<int, float> finished)
        {
            HideModal();
            hud.gameObject.SetActive(false);
            bool confirmOnly = duration <= 0f && answers.Count(answer => !string.IsNullOrEmpty(answer)) == 1;
            if (authoredDirectionalLayout != null)
            {
                bool canvasDialogue = tutorialDialogue != null && tutorialDialogue.IsConfigured;
                modal = authoredDirectionalLayout.Show(answers, lives, duration > 0f, confirmOnly,
                    out var authoredCards, out var authoredLabels, out var authoredBar);
                usingAuthoredDirectionalLayout = true;
                if (canvasDialogue)
                {
                    int colon = question.IndexOf(':');
                    string speaker = colon > 0 ? question.Substring(0, colon) : "Memet";
                    string line = colon > 0 ? question.Substring(colon + 1).TrimStart() : question;
                    tutorialDialogue.ShowLine(speaker, line);
                    tutorialDialogue.ApplyDirectionalOffset(authoredDirectionalLayout.DialogueOffset);
                }
                StartDirectionalInput(null, authoredCards, authoredLabels, authoredBar,
                    authoredDirectionalLayout.HighlightText, authoredDirectionalLayout.Highlight,
                    authoredDirectionalLayout.TimerFull, authoredDirectionalLayout.TimerEmpty,
                    seconds, duration, confirmOnly, finished);
                return;
            }

            modal = StoryOverlay.Rect(canvas, "Quest Kata - Pilihan Arah", Vector2.zero, Vector2.zero);
            modal.anchorMin = Vector2.zero;
            modal.anchorMax = Vector2.one;
            modal.sizeDelta = Vector2.zero;

            var panel = StoryOverlay.Rect(modal, "Pilihan", choicePanelPosition, new Vector2(1190, 290));
            panel.anchorMin = panel.anchorMax = new Vector2(.5f, 0);
            var questionText = Text(panel, "Pertanyaan", question, choiceQuestionPosition, new Vector2(1090, 46), choiceFontSize + 4);
            questionText.alignment = TextAlignmentOptions.Center;
            questionText.color = choiceTextColor;
            if (directionalChoiceFont != null) questionText.font = directionalChoiceFont;
            var cards = new Image[4];
            var labels = new TMP_Text[4];
            var positions = new[] { choiceUp, choiceLeft, choiceRight, choiceDown };
            var arrows = new[] { "↑", "←", "→", "↓" };
            var idleColor = choiceBackground;
            var activeColor = choiceHighlight;
            for (int i = 0; i < answers.Length; i++)
            {
                var size = directionalChoiceSizes != null && i < directionalChoiceSizes.Length &&
                    directionalChoiceSizes[i].x > 24f && directionalChoiceSizes[i].y > 4f
                    ? directionalChoiceSizes[i] : choiceSize;
                var tile = StoryOverlay.Rect(panel, "Pilihan " + arrows[i], positions[i], size);
                cards[i] = tile.gameObject.AddComponent<Image>();
                cards[i].raycastTarget = false;
                labels[i] = Text(tile, "Jawaban", confirmOnly ? answers[i] : arrows[i] + "  " + answers[i], Vector2.zero,
                    size - new Vector2(24, 4), choiceFontSize);
                labels[i].color = choiceTextColor;
                if (directionalChoiceFont != null) labels[i].font = directionalChoiceFont;
                labels[i].alignment = TextAlignmentOptions.Center;
                labels[i].enableAutoSizing = true;
                labels[i].fontSizeMin = Mathf.Max(10, choiceFontSize - 5);
                labels[i].fontSizeMax = choiceFontSize;
                labels[i].raycastTarget = false;
                cards[i].color = idleColor;
                tile.gameObject.SetActive(!string.IsNullOrEmpty(answers[i]));
            }

            var clock = StoryOverlay.Rect(panel, "Jalur timer", choiceTimerPosition, choiceTimerSize);
            var track = clock.gameObject.AddComponent<Image>();
            track.color = new Color32(20, 35, 48, 225);
            track.raycastTarget = false;
            var fill = StoryOverlay.Rect(clock, "Sisa waktu", Vector2.zero, choiceTimerSize);
            fill.anchorMin = fill.anchorMax = new Vector2(0, .5f);
            fill.pivot = new Vector2(0, .5f);
            var bar = fill.gameObject.AddComponent<Image>();
            bar.raycastTarget = false;
            clock.gameObject.SetActive(duration > 0f);
            var hint = Text(panel, "Petunjuk", confirmOnly ? $"[{StoryInput.TalkKey}] Konfirmasi" : lives < 0 ? "Tombol panah atau analog kanan" :
                duration > 0f ? $"Tombol panah atau analog kanan  •  Nyawa {lives}/3" : $"Geser mouse atau stik kanan  •  [{StoryInput.TalkKey}] Konfirmasi",
                choiceHintPosition, new Vector2(670, 38), choiceFontSize - 2);
            hint.alignment = TextAlignmentOptions.Center;
            hint.color = choiceTextColor;
            if (directionalChoiceFont != null) hint.font = directionalChoiceFont;

            StartDirectionalInput(panel, cards, labels, bar, idleColor, activeColor,
                choiceTimerFull, choiceTimerEmpty, seconds, duration, confirmOnly, finished);
        }

        void StartDirectionalInput(RectTransform panel, Graphic[] cards, TMP_Text[] labels, Graphic bar,
            Color highlightText, Color active, Color timerFull, Color timerEmpty,
            float seconds, float duration, bool confirmOnly, Action<int, float> finished)
        {
            previousChoiceLock = Cursor.lockState;
            cursorWasVisible = Cursor.visible;
            ownsChoiceCursor = true;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            dialogueOpenedFrame = Time.frameCount;
            StartCoroutine(TrackDirectionalChoice(modal, panel, cards, labels, bar, highlightText, active,
                timerFull, timerEmpty, seconds, duration, confirmOnly, finished));
        }

        // The answer array is ordered up, left, right, down.
        static int QuickResponseDirection(ref bool stickReady)
        {
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.upArrowKey.wasPressedThisFrame) return 0;
                if (keyboard.leftArrowKey.wasPressedThisFrame) return 1;
                if (keyboard.rightArrowKey.wasPressedThisFrame) return 2;
                if (keyboard.downArrowKey.wasPressedThisFrame) return 3;
            }

            var stick = UnityEngine.InputSystem.Gamepad.current?.rightStick.ReadValue() ?? Vector2.zero;
            if (stick.sqrMagnitude < .25f * .25f) stickReady = true;
            if (!stickReady || stick.sqrMagnitude < .62f * .62f) return -1;
            float x = Mathf.Abs(stick.x), y = Mathf.Abs(stick.y);
            if (Mathf.Abs(x - y) < .12f) return -1;
            stickReady = false;
            return x > y ? (stick.x < 0 ? 1 : 2) : (stick.y > 0 ? 0 : 3);
        }

        IEnumerator TrackDirectionalChoice(RectTransform root, RectTransform panel, Graphic[] cards,
            TMP_Text[] labels, Graphic bar, Color highlightText, Color active, Color timerFull, Color timerEmpty,
            float remaining, float duration, bool confirmOnly,
            Action<int, float> finished)
        {
            int selected = -1;
            bool confirmed = false;
            bool timed = duration > 0f;
            bool stickReady = false;
            Vector2 gesture = Vector2.zero;
            var idleColors = cards.Select(card => card.color).ToArray();
            var textColors = labels.Select(label => label.color).ToArray();
            if (confirmOnly)
            {
                selected = Array.FindIndex(cards, card => card != null && card.gameObject.activeSelf);
                if (selected >= 0)
                {
                    cards[selected].color = active;
                    labels[selected].color = highlightText;
                }
            }

            advanceDialogue = () =>
            {
                if (selected < 0 || confirmed) return;
                UIAudio.Confirm();
                confirmed = true;
            };
            while (root != null && root.gameObject.activeInHierarchy)
            {
                float fraction = timed ? Mathf.Clamp01(remaining / duration) : 1f;
                if (bar is ResponseArt ring)
                    authoredDirectionalLayout.UpdateClock(ring, fraction, remaining);
                else
                {
                    bar.rectTransform.localScale = new Vector3(fraction, 1f, 1f);
                    bar.color = Color.Lerp(timerEmpty, timerFull, fraction);
                }
                if (panel != null)
                    panel.localScale = Vector3.one * Mathf.Min(1f, root.rect.width / 1190f, root.rect.height / 420f);
                if ((timed && remaining <= 0f) || confirmed) break;
                if (timed)
                {
                    if (DialogueReading.IsPaused || Time.frameCount == dialogueOpenedFrame)
                    {
                        stickReady = false;
                        yield return null;
                        continue;
                    }
                    int response = QuickResponseDirection(ref stickReady);
                    if (response >= 0 && cards[response].gameObject.activeInHierarchy)
                    {
                        selected = response;
                        cards[selected].color = active;
                        labels[selected].color = highlightText;
                        UIAudio.Confirm();
                        confirmed = true;
                        var tile = cards[selected].rectTransform;
                        var scale = tile.localScale;
                        for (float t = 0; t < 1 && root && root.gameObject.activeInHierarchy;
                             t += Time.unscaledDeltaTime / .22f)
                        {
                            tile.localScale = scale * (1f + .07f * Mathf.Sin(t * Mathf.PI));
                            yield return null;
                        }
                        if (tile) tile.localScale = scale;
                        break;
                    }
                }
                else if (!confirmOnly)
                {
                    int candidate = QuickResponseDirection(ref stickReady);
                    var delta = UnityEngine.InputSystem.Mouse.current?.delta.ReadValue() ?? Vector2.zero;
                    gesture = gesture * Mathf.Exp(-10f * Time.unscaledDeltaTime) + delta;
                    if (candidate < 0 && gesture.sqrMagnitude >= 14f * 14f)
                        candidate = Mathf.Abs(gesture.x) > Mathf.Abs(gesture.y)
                            ? (gesture.x < 0 ? 1 : 2) : (gesture.y > 0 ? 0 : 3);
                    if (candidate >= 0 && candidate < cards.Length)
                    {
                        if (candidate != selected && cards[candidate].gameObject.activeInHierarchy)
                        {
                            selected = candidate;
                            UIAudio.Hover();
                        }
                        gesture = Vector2.zero;
                        for (int i = 0; i < cards.Length; i++)
                        {
                            cards[i].color = i == selected ? active : idleColors[i];
                            labels[i].color = i == selected ? highlightText : textColors[i];
                        }
                    }
                }
                yield return null;
                if (timed) remaining -= Time.unscaledDeltaTime;
            }
            if (root == null) yield break;
            for (int i = 0; i < cards.Length; i++)
            {
                cards[i].color = idleColors[i];
                labels[i].color = textColors[i];
            }
            if (!root.gameObject.activeInHierarchy) yield break;
            HideModal();
            finished((!timed || remaining > 0f) && confirmed ? selected : -1, Mathf.Max(0, remaining));
        }

        // Every quest opens with the same card animation.
        internal void ShowWordQuestIntro(string objective, Action finished)
        {
            var sprite = wordCardImage && wordCardImage.sprite ? wordCardImage.sprite : Level03PresentationAssets.Load()?.WordCard;
            if (sprite) ShowQuestIntro(sprite, objective, finished);
            else ShowCard("Kartu Kata", objective, finished);
        }

        public void ShowActionCard(string objectiveText, Action finished)
        {
            ShowActionCardArtwork(objectiveText, finished);
        }

        public void ShowActionCardArtwork(string objectiveText, Action finished)
        {
            var shared = Level03PresentationAssets.Load();
            var sprite = actionCardImage != null && actionCardImage.sprite != null
                ? actionCardImage.sprite : shared?.ActionCard;
            if (sprite == null)
            {
                ShowCard("Kartu Aksi", objectiveText, finished);
                return;
            }

            ShowQuestIntro(sprite, objectiveText, () =>
            {
                if (questMessage != null) questMessage.text = "";
                finished?.Invoke();
            }, actionCard: true);
        }

        void ShowCardArtwork(CanvasGroup artwork, Image image, Action finished, string message = null, bool useRealTime = false,
            float? holdSeconds = null)
        {
            if (artwork == null || image == null || image.sprite == null)
            {
                finished();
                return;
            }

            HideModal();
            SetGameplayVisible(false);
            UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(null);
            activeCardArtwork = artwork;
            activeCardImage = image;
            cardRestScale = image.rectTransform.localScale;
            cardOrigin = image.rectTransform.anchoredPosition;
            if (message != null)
            {
                cardObjective = Text(artwork.transform, "Tujuan kartu", message, Vector2.zero, new Vector2(500, 300), 46);
                StyleQuest(cardObjective);
                cardObjective.alpha = 0;
            }
            artwork.alpha = 0f;
            artwork.gameObject.SetActive(true);
            cardReveal = StartCoroutine(RevealCardArtwork(finished, useRealTime, holdSeconds));
        }

        IEnumerator RevealCardArtwork(Action finished, bool useRealTime, float? holdSeconds)
        {
            const float popEnd = .36f;
            const float flipEnd = 1.26f;
            float exitStart = holdSeconds ?? (cardObjective != null ? 5f : 2f);
            float exitEnd = exitStart + .28f;
            float elapsed = 0f;
            double started = Time.realtimeSinceStartupAsDouble;
            while (elapsed < exitEnd)
            {
                float pop = Mathf.Clamp01(elapsed / popEnd);
                float flip = Mathf.InverseLerp(popEnd, flipEnd, elapsed);
                float exit = Mathf.InverseLerp(exitStart, exitEnd, elapsed);
                float scale = Mathf.Lerp(.58f, 1f, Mathf.SmoothStep(0f, 1f, pop))
                    + Mathf.Sin(pop * Mathf.PI) * .17f;
                scale *= Mathf.Lerp(1f, .83f, exit);
                float width = Mathf.Max(.02f, Mathf.Abs(Mathf.Cos(flip * 2f * Mathf.PI)));
                activeCardImage.rectTransform.localScale = Vector3.Scale(cardRestScale, new Vector3(scale * width, scale, 1f));
                if (cardObjective != null)
                {
                    float slide = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(flipEnd, 2f, elapsed));
                    float widthAvailable = ((RectTransform)activeCardArtwork.transform).rect.width;
                    activeCardImage.rectTransform.anchoredPosition = cardOrigin + Vector2.left * (widthAvailable * .21f * slide);
                    activeCardImage.rectTransform.localScale *= Mathf.Lerp(1f, .79f, slide);
                    cardObjective.rectTransform.anchoredPosition = new Vector2(widthAvailable * .19f, 0);
                    cardObjective.rectTransform.sizeDelta = new Vector2(widthAvailable * .42f, 300);
                    cardObjective.alpha = slide;
                }
                activeCardArtwork.alpha = Mathf.Clamp01(pop * 3f) * (1f - exit);
                yield return null;
                elapsed = useRealTime ? (float)(Time.realtimeSinceStartupAsDouble - started) : elapsed + Mathf.Min(Time.unscaledDeltaTime, .09f);
            }

            cardReveal = null;
            HideCardArtwork();
            finished();
        }

        void HideCardArtwork()
        {
            if (cardReveal != null)
            {
                StopCoroutine(cardReveal);
                cardReveal = null;
            }
            wordIntro?.Dispose();
            wordIntro = null;
            if (activeCardArtwork != null) activeCardArtwork.gameObject.SetActive(false);
            if (activeCardImage != null)
            {
                activeCardImage.rectTransform.localScale = cardRestScale;
                activeCardImage.rectTransform.anchoredPosition = cardOrigin;
            }
            if (cardObjective != null) Destroy(cardObjective.gameObject);
            cardObjective = null;
            activeCardArtwork = null;
            activeCardImage = null;
        }

        void OnDisable() => HideCardArtwork();

        public void ShowCard(string heading, string objectiveText, Action finished)
        {
            var panel = Modal(heading.ToUpperInvariant());
            Text(panel, "Objective", objectiveText, Vector2.zero, new Vector2(1060, 260), 46);
            if (finished != null)
                Select(StoryOverlay.Button(panel, "Lanjut", new Vector2(400, -345), new Vector2(260, 65), finished));
            StartCoroutine(RevealCard(panel));
        }
        static System.Collections.IEnumerator RevealCard(RectTransform panel)
        {
            float elapsed = 0;
            while (panel != null && panel.gameObject.activeInHierarchy && elapsed < .3f)
            {
                elapsed += Time.unscaledDeltaTime;
                panel.localScale = Vector3.one * Mathf.Lerp(.88f, 1f, elapsed / .3f);
                yield return null;
            }
        }
        static void Select(Button button) => UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(button.gameObject);
        public void ShowDayTwoPuzzle(WordCardData data, LevelOneSaveData progress, Action completed, Action close, Action saved)
        {
            if (wordCardImage == null || wordCardImage.sprite == null)
            {
                BeginWordPuzzleAttempt(data, completed);
                return;
            }

            string objectiveText = gameObject.scene.name == ChapterSceneFlow.LevelOneSceneName && !string.IsNullOrWhiteSpace(data.Context)
                ? data.Context
                : string.IsNullOrWhiteSpace(data.Title) ? "Susun rangkaian kata yang tepat." : data.Title;
            ShowQuestIntro(wordCardImage.sprite, objectiveText, () => BeginWordPuzzleAttempt(data, completed));
        }

        internal void ShowQuestIntro(Sprite sprite, string objectiveText, Action finished, bool actionCard = false, bool chooseResponse = false)
        {
            HideModal();
            SetGameplayVisible(false);
            UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(null);
            var assets = Level03PresentationAssets.Load();
            wordIntro = new WordPuzzleIntro(transform, sprite, speakerFont != null ? speakerFont : assets?.SpeakerFont,
                dialogueFont != null ? dialogueFont : assets?.ObjectiveFont, objectiveText, actionCard, chooseResponse);
            cardReveal = StartCoroutine(RevealQuestIntro(finished));
        }

        IEnumerator RevealQuestIntro(Action finished)
        {
            yield return wordIntro.Play();
            cardReveal = null;
            HideCardArtwork();
            finished?.Invoke();
        }

        void ShowWordResult(WordCardData data, Action completed)
        {
            HideModal();
            SetGameplayVisible(false);
            previousChoiceLock = Cursor.lockState;
            cursorWasVisible = Cursor.visible;
            ownsChoiceCursor = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            var root = WordPuzzleIntro.CreateCanvas(transform, "Hasil Rangkai Kata");
            modal = (RectTransform)root.transform;
            var result = root.AddComponent<WordPuzzleResult>();
            dialogueOpenedFrame = Time.frameCount;
            advanceDialogue = result.Continue;
            string[] phrases = data.Answer.Select(data.TextFor).ToArray();
            result.Show(tutorialDialogue != null ? tutorialDialogue.AjiPortrait : null,
                speakerFont, dialogueFont, phrases, () =>
                {
                    string[] replies = !string.IsNullOrWhiteSpace(data.Response)
                        ? data.Response.Split('\n').Where(l => !string.IsNullOrWhiteSpace(l)).ToArray()
                        : gameObject.scene.name == ChapterSceneFlow.LevelOneSceneName ? new[]
                        {
                            "Raka: Met, udahlah. Kayaknya kita keterlaluan.",
                            "Memet: Terserah!",
                            "Raka: Ji, botolnya ada di atas tumpukan peti. Bekalnya ada di meja kelas VIII B.",
                            "Memet: Rak! Kenapa kamu kasih tahu dia?!"
                        } : Array.Empty<string>();
                    var lines = new[] { "Aji: " + string.Join(" ", phrases) }.Concat(replies).ToArray();
                    PresentDialogue(lines.Select(DialogueReading.ParseNamed).ToArray(), null, completed, skippable: false, correctPhrases: phrases);
                });
        }

        void BeginWordPuzzleAttempt(WordCardData data, Action completed)
        {
            if (questKataUI == null)
                questKataUI = FindFirstObjectByType<QuestKataUIController>(FindObjectsInactive.Include);

            if (questKataUI != null)
            {
                HideModal();
                SetGameplayVisible(false);
                if (questMessage != null)
                {
                    puzzleVisible = false;
                    questMessage.text = "";
                }

                questKataUI.OpenPuzzle(
                    data,
                    onSucceeded: () =>
                    {
                        puzzleVisible = false;
                        ShowWordResult(data, completed);
                    },
                    onFailed: failReason =>
                    {
                        puzzleVisible = false;
                        if (gameOverUI == null)
                            gameOverUI = FindFirstObjectByType<GameOverUIController>(FindObjectsInactive.Include);

                        if (gameOverUI != null)
                        {
                            HideModal();
                            bool shown = gameOverUI.TryShow(
                                QuestFailureType.Word,
                                failReason,
                                () =>
                                {
                                    BeginWordPuzzleAttempt(data, completed);
                                    return true;
                                },
                                null,
                                () => HideModal());
                            if (shown) return;
                        }

                        ShowLines(
                            new[]
                            {
                                failReason == QuestFailureReason.AttemptsExhausted
                                    ? "Nyawa habis. Coba susun kata yang tepat sekali lagi."
                                    : "Waktu habis. Coba susun kata yang tepat sekali lagi."
                            },
                            () => BeginWordPuzzleAttempt(data, completed));
                    },
                    showBackdrop: true);
                return;
            }

            if (wordLayout != null)
            {
                StartCoroutine(WordAttempt(data, completed));
            }
        }

        RectTransform BottomPanel(float height)
        {
            HideModal();
            modal = Panel(canvas, "Percakapan", Vector2.zero, new Vector2(1230, height));
            modal.anchorMin = modal.anchorMax = new Vector2(.5f, 0);
            modal.pivot = new Vector2(.5f, 0);
            modal.anchoredPosition = new Vector2(0, 18);
            return modal;
        }

        internal void Caption(string speaker, string line)
        {
            if (IsQuestKataOpen) return;
            if (tutorialDialogue != null) { HideModal(); tutorialDialogue.ShowLine(speaker, line); return; }
            var panel = BottomPanel(125);
            Text(panel, "Dialog", speaker + "  •  " + line, Vector2.zero, new Vector2(1160, 110), 31);
            BullyingGame.NPC.FaceController.Speak(speaker, line);
        }

        IEnumerator WordAttempt(WordCardData data, Action completed)
        {
            int attemptId = ++wordAttemptVersion;
            HideModal();
            var panel = modal = Instantiate(wordLayout, canvas, false);
            BullyingGame.Audio.StoryMusic.FollowQuiz(panel.gameObject);
            panel.gameObject.SetActive(true);
            if (questMessage != null)
            {
                puzzleVisible = true;
                Announce(data.Hint);
            }
            var status = panel.Find("Instruksi").GetComponent<TMP_Text>();
            var bar = (RectTransform)panel.Find("Sisa waktu");
            var slots = new RectTransform[data.Answer.Length];
            var filled = new bool[slots.Length];
            for (int i = 0; i < slots.Length; i++)
                slots[i] = (RectTransform)panel.Find("Slot " + (i+1));
            int lives = data.MaxAttempts;
            string feedbackBanner = "";
            float feedbackUntil = -1f;
            var distractors = data.Phrases.Where(p => !data.Answer.Contains(p.id)).ToArray();
            var columnButtons = new Button[slots.Length, 2];
            Button firstButton = null;

            void FocusNextAvailable()
            {
                for (int c = 0; c < slots.Length; c++)
                {
                    if (filled[c]) continue;
                    for (int r = 0; r < 2; r++)
                    {
                        var btn = columnButtons[c, r];
                        if (btn != null && btn.gameObject.activeInHierarchy && btn.interactable)
                        {
                            Select(btn);
                            return;
                        }
                    }
                }
            }

            for (int column = 0; column < slots.Length; column++)
            {
                int slot = column;
                int correctRow = UnityEngine.Random.Range(0, 2);
                for (int row = 0; row < 2; row++)
                {
                    bool correct = row == correctRow;
                    var group = data.SlotGroups != null && slot < data.SlotGroups.Length ? data.SlotGroups[slot] : null;
                    string id = correct ? data.Answer[slot] : group?.optionIds?.FirstOrDefault(p => p != data.Answer[slot])
                        ?? distractors[slot % distractors.Length].id;
                    string label = data.TextFor(id);
                    var tile = panel.Find("Pilihan " + (slot+1) + "-" + (row+1));
                    tile.GetComponentInChildren<TMP_Text>().text = label;

                    void TryPlace()
                    {
                        if (filled[slot]) return;
                        UIAudio.Confirm();
                        if (!correct)
                        {
                            lives--;
                            feedbackBanner = data.Correction(slot, data.MaxAttempts - lives);
                            feedbackUntil = Time.unscaledTime + 5f;
                            return;
                        }
                        filled[slot] = true;
                        slots[slot].GetComponentInChildren<TMP_Text>().text = label;
                        for (int r2 = 0; r2 < 2; r2++)
                        {
                            var b2 = columnButtons[slot, r2];
                            if (b2 != null) b2.interactable = false;
                        }
                        tile.gameObject.SetActive(false);
                        FocusNextAvailable();
                    }

                    // Keep mouse drag-and-drop support
                    tile.gameObject.AddComponent<WordTileDrag>().Dropped = pointer =>
                    {
                        if (filled[slot] || !RectTransformUtility.RectangleContainsScreenPoint(slots[slot], pointer)) return;
                        TryPlace();
                    };

                    // Add full Mouse Click / Keyboard / Gamepad navigation & submit support
                    var btn = tile.GetComponent<Button>();
                    if (btn == null) btn = tile.gameObject.AddComponent<Button>();
                    var colors = btn.colors;
                    colors.normalColor = Color.white;
                    colors.highlightedColor = new Color(1f, 0.94f, 0.72f, 1f);
                    colors.selectedColor = new Color(1f, 0.86f, 0.42f, 1f);
                    colors.pressedColor = new Color(0.88f, 0.74f, 0.30f, 1f);
                    colors.disabledColor = new Color(0.7f, 0.7f, 0.7f, 0.45f);
                    btn.colors = colors;
                    btn.navigation = new Navigation { mode = Navigation.Mode.Automatic };
                    btn.onClick.RemoveAllListeners();
                    btn.onClick.AddListener(TryPlace);
                    columnButtons[slot, row] = btn;
                    if (firstButton == null) firstButton = btn;
                }
            }

            if (firstButton != null) Select(firstButton);

            float remaining = data.TimeLimitSeconds;
            while (remaining > 0 && lives > 0 && !filled.All(x=>x) && panel != null && panel.gameObject.activeSelf)
            {
                bool pausedOrUnfocused = !Application.isFocused ||
                    (BullyingGame.Core.GameStateManager.Instance != null &&
                     BullyingGame.Core.GameStateManager.Instance.CurrentState == BullyingGame.Core.GameState.Paused);
                if (!pausedOrUnfocused)
                {
                    remaining -= Time.unscaledDeltaTime;
                }
                if (UnityEngine.EventSystems.EventSystem.current != null &&
                    UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject == null)
                {
                    FocusNextAvailable();
                }
                float fraction = Mathf.Clamp01(remaining / data.TimeLimitSeconds);
                bar.localScale = new Vector3(fraction, 1, 1);
                bar.GetComponent<Image>().color = Color.Lerp(Color.red, Color.green, fraction);
                string hint = Time.unscaledTime < feedbackUntil && !string.IsNullOrEmpty(feedbackBanner)
                    ? feedbackBanner
                    : $"Pilih satu di tiap kolom (Klik / Enter / A)   •   Nyawa {lives}/{data.MaxAttempts}";
                status.text = hint;
                yield return null;
            }
            if (panel == null || !panel.gameObject.activeSelf || attemptId != wordAttemptVersion) yield break;
            if (filled.All(x=>x))
            {
                ShowWordResult(data, completed);
            }
            else
            {
                // Deterministic priority if both hit 0 on same frame: AttemptsExhausted > TimeExpired
                QuestFailureReason failReason = lives <= 0
                    ? QuestFailureReason.AttemptsExhausted
                    : QuestFailureReason.TimeExpired;

                if (gameOverUI == null)
                    gameOverUI = FindFirstObjectByType<GameOverUIController>(FindObjectsInactive.Include);

                if (gameOverUI != null)
                {
                    HideModal();
                    bool shown = gameOverUI.TryShow(
                        QuestFailureType.Word,
                        failReason,
                        () =>
                        {
                            StartCoroutine(WordAttempt(data, completed));
                            return true;
                        },
                        null,
                        () => HideModal());
                    if (shown) yield break;
                }

                ShowLines(new[] { lives <= 0 ? "Nyawa habis. Coba susun kata yang tepat sekali lagi." : "Waktu habis. Coba susun kata yang tepat sekali lagi." }, () => StartCoroutine(WordAttempt(data, completed)));
            }
        }
        void RedrawPuzzle()
        {
            puzzleFeedback = PuzzleInstructions;
            if (dayTwoProgress != null)
            {
                dayTwoProgress.wordSlots = selected.ToArray();
                save?.Invoke();
            }
            DrawPuzzle();
        }
        public void ShowPuzzle(WordCardData data, int[] attempts, Action completed, Action saved)
        {
            dayTwoProgress = null; puzzle = data; failures = attempts; solved = completed; save = saved; selected.Clear();
            puzzleFeedback = PuzzleInstructions;
            ShowCardArtwork(wordCardArtwork, wordCardImage, DrawPuzzle);
        }
        void DrawPuzzle()
        {
            var panel = Modal(puzzle.Title);
            BullyingGame.Audio.StoryMusic.FollowQuiz(panel.gameObject);
            var heading = panel.Find("Heading")?.GetComponent<TMP_Text>();
            if (heading)
            {
                if (speakerFont) heading.font = speakerFont;
                heading.color = new Color32(255, 219, 99, 255);
                heading.fontSize = 43;
                heading.alignment = TextAlignmentOptions.Center;
            }
            var context = Text(panel, "Context", puzzle.Context, new Vector2(0, 250), new Vector2(1100, 100), 30);
            context.alignment = TextAlignmentOptions.Center;
            if (dialogueFont) context.font = dialogueFont;
            for (int i = 0; i < 3; i++)
            {
                int slot = i;
                string guide = puzzle.SlotGroups != null && i < puzzle.SlotGroups.Length ? puzzle.SlotGroups[i]?.label : null;
                string label = i < selected.Count ? puzzle.TextFor(selected[i]) :
                    string.IsNullOrWhiteSpace(guide) ? "Kotak " + (i + 1) : guide;
                var slotButton = StoryOverlay.Button(panel, label, new Vector2((i - 1) * 360, 130), new Vector2(345, 95), () =>
                {
                    selected.RemoveAt(slot);
                    RedrawPuzzle();
                });
                slotButton.interactable = slot < selected.Count;
                slotButton.image.color = slotButton.interactable ? new Color32(39, 119, 100, 255) : new Color32(28, 69, 124, 255);
            }
            // Stable, shuffled presentation; correct phrases are never preselected.
            var phrases = dayTwoProgress == null
                ? puzzle.Phrases.OrderBy(p => p.id).ToArray()
                : puzzle.Phrases.OrderBy(p => Array.IndexOf(dayTwoProgress.wordOrder, p.id)).ToArray();
            Button firstFreeTile = null;
            for (int i = 0; i < phrases.Length; i++)
            {
                var phrase = phrases[i];
                int row = i / 3;
                float center = (Mathf.Min(3, phrases.Length - row * 3) - 1) * .5f;
                var b = StoryOverlay.Button(panel, phrase.text, new Vector2((i % 3 - center) * 360, -row * 95), new Vector2(345, 80), () => { if (selected.Count < 3 && !selected.Contains(phrase.id)) { selected.Add(phrase.id); RedrawPuzzle(); } });
                b.interactable = selected.Count < 3 && !selected.Contains(phrase.id);
                if (b.interactable && firstFreeTile == null) firstFreeTile = b;
            }
            int failureIndex = puzzle.Id == "K-01" ? 0 : puzzle.Id == "K-02" ? 1 : 2;
            string feedback = puzzleFeedback + "\nPetunjuk: " + puzzle.Hint;
            var tip = Text(panel, "Feedback", feedback, new Vector2(0, -208), new Vector2(1120, 96), 26);
            tip.alignment = TextAlignmentOptions.Center;
            if (dialogueFont) tip.font = dialogueFont;
            puzzleHelp = Text(panel, "Control hint", FormatControl(submitPrompt, "Pilih tombol yang disorot"),
                new Vector2(0, -272), new Vector2(1100, 40), 22);
            StoryOverlay.Button(panel, "Susun ulang", new Vector2(-400, -345), new Vector2(260, 65), () => { selected.Clear(); RedrawPuzzle(); });
            if (dayTwoProgress != null) StoryOverlay.Button(panel, "Kembali", new Vector2(0, -345), new Vector2(260, 65), closePuzzle);
            else if (puzzle.ShowExample(failures[failureIndex])) StoryOverlay.Button(panel, "Bantu susun", new Vector2(0, -345), new Vector2(260, 65), () => { selected.Clear(); selected.AddRange(puzzle.Answer); DrawPuzzle(); });
            var check = StoryOverlay.Button(panel, dayTwoProgress != null ? "Periksa" : "Ucapkan", new Vector2(400, -345), new Vector2(260, 65), () =>
            {
                if (selected.Count != 3) { puzzleFeedback = "Isi ketiga kotak dulu, ya."; DrawPuzzle(); return; }
                if (!puzzle.IsCorrect(selected))
                {
                    failures[failureIndex]++;
                    save?.Invoke();
                    int wrong = Enumerable.Range(0, 3).First(i => selected[i] != puzzle.Answer[i]);
                    puzzleFeedback = puzzle.ShowExample(failures[failureIndex]) ? puzzle.Correction(wrong, failures[failureIndex]) : puzzle.Feedback;
                    DrawPuzzle();
                    Debug.Log("[Level01 PRD] " + puzzle.Id + " retry " + failures[failureIndex]); return;
                }
                Debug.Log("[Level01 PRD] " + puzzle.Id + " solved, retries=" + failures[failureIndex]);
                ShowLines(new[] { "Aji: “" + string.Join(" ", selected.Select(puzzle.TextFor)) + "”", puzzle.Response, puzzle.Feedback }, solved);
            });
            if (dayTwoProgress != null)
            {
                check.interactable = selected.Count == 3;
                cancelModal = closePuzzle;
            }
            foreach (var button in panel.GetComponentsInChildren<Button>())
            {
                var label = button.GetComponentInChildren<TMP_Text>();
                if (!label) continue;
                if (dialogueFont) label.font = dialogueFont;
                label.enableAutoSizing = true;
                label.fontSizeMin = 22;
                label.fontSizeMax = 28;
            }
            Select(firstFreeTile != null ? firstFreeTile : check);
        }
        public void ShowJournal(string body, Action close)
        {
            var panel = Modal("JURNAL • TUJUAN, PETUNJUK & PEMBELAJARAN");
            var viewport = StoryOverlay.Rect(panel, "Viewport", new Vector2(0, 5), new Vector2(1100, 590));
            viewport.gameObject.AddComponent<Image>().color = Color.clear; viewport.gameObject.AddComponent<RectMask2D>();
            var scroll = journalScroll = viewport.gameObject.AddComponent<ScrollRect>(); scroll.horizontal = false; scroll.movementType = ScrollRect.MovementType.Clamped;
            var text = Text(viewport, "Entries", string.IsNullOrEmpty(body) ? "Catatan akan muncul saat Aji memahami kejadian." : body, Vector2.zero, new Vector2(1060, 590), 26);
            var rect = text.rectTransform; rect.anchorMin = new Vector2(0, 1); rect.anchorMax = new Vector2(1, 1); rect.pivot = new Vector2(.5f, 1); rect.anchoredPosition = Vector2.zero; rect.sizeDelta = new Vector2(-30, 590);
            if (epilogue) { text.font = dialogueFont; text.color = new Color32(14, 38, 78, 255); }
            text.ForceMeshUpdate(); rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Max(590, text.preferredHeight + 30));
            scroll.viewport = viewport; scroll.content = rect;
            cancelModal = close;
            var back = StoryOverlay.Button(panel, "Kembali", new Vector2(400, -345), new Vector2(260, 65), close);
            if (epilogue) StyleEpilogueButton(back);
            Select(back);
        }
        TMP_Text controlHelp, puzzleHelp;
        string controlsText, submitPrompt;
        static string FormatControl(string input, string action) =>
            string.IsNullOrEmpty(input) ? action : $"[{input}] {action}";

        public void SetControlPrompts(string move, string look, string sprint, string jump,
            string interact, string journal, string pause, string submit)
        {
            controlsText = string.Join("\n", new[] { move, look, sprint, jump, interact, journal, pause }
                .Where(label => !string.IsNullOrEmpty(label)));
            submitPrompt = submit;
            if (controlHelp != null) controlHelp.text = controlsText;
            if (puzzleHelp != null) puzzleHelp.text = FormatControl(submitPrompt, "Pilih tombol yang disorot");
        }

        public void ShowPause(Action close, Action saveAction, Action restart, Action returnToMenu = null, Action openTutorial = null)
        {
            if (pauseCanvas != null)
            {
                HideModal();
                hud.gameObject.SetActive(false);
                cancelModal = close;
                pauseCanvas.Show(close, restart, returnToMenu, controlsText);
                return;
            }
            var p = Modal("JEDA");
            controlHelp = Text(p, "Controls", controlsText ?? "", new Vector2(0, 80), new Vector2(1100, 420), 28);
            cancelModal = close;
            if (returnToMenu != null)
            {
                Select(StoryOverlay.Button(p, "Lanjut", new Vector2(-430, -270), new Vector2(240, 62), close));
                StoryOverlay.Button(p, "Simpan", new Vector2(-145, -270), new Vector2(240, 62), saveAction);
                StoryOverlay.Button(p, "Mulai ulang", new Vector2(145, -270), new Vector2(240, 62), restart);
                StoryOverlay.Button(p, "Menu Utama", new Vector2(430, -270), new Vector2(240, 62), returnToMenu);
                if (openTutorial != null)
                    StoryOverlay.Button(p, "Panduan Kontrol", new Vector2(0, -355), new Vector2(300, 58), openTutorial);
            }
            else
            {
                Select(StoryOverlay.Button(p, "Lanjut", new Vector2(-380, -345), new Vector2(260, 65), close));
                StoryOverlay.Button(p, "Simpan", new Vector2(0, -345), new Vector2(260, 65), saveAction);
                StoryOverlay.Button(p, "Mulai ulang", new Vector2(380, -345), new Vector2(260, 65), restart);
            }
        }
        public void ConfirmRestart(Action yes, Action no, string message = "Progres pada bagian ini akan dimulai ulang.")
        {
            // Cancel must return to the same puzzle, including the player's unfinished answer.
            var previous = preserveQuestKataOnModal;
            preserveQuestKataOnModal = true;
            try
            {
                ShowNotice("Ulang bagian ini?", message, new[] { "Batal", "Ulang" },
                    index => (index == 0 ? no : yes)?.Invoke(), no);
            }
            finally { preserveQuestKataOnModal = previous; }
        }
    }
}
