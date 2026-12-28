using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using BullyingGame.Core;
using BullyingGame.Interaction;
using BullyingGame.Quest;
using BullyingGame.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace BullyingGame.LevelOne
{
    [DefaultExecutionOrder(300)]
    public class LevelOneDirector : MonoBehaviour
    {
        [Header("Scene bindings — points remain freely movable")]
        [SerializeField] private LevelOneContent content;
        [SerializeField] private GameObject player;
        [SerializeField] private LevelOnePoint[] points;
        [SerializeField] private LevelOneView view;
        [SerializeField] private Behaviour[] modalControls;
        [SerializeField] private LevelOneStaging staging;
        [Header("Use the scene's original guide, trigger zones and cutscenes")]
        [SerializeField] private bool useExistingFlow;
        [SerializeField] private LevelOneDayTwoFlow dayTwo;
        [SerializeField] private LevelOneBottleGrab bottleGrab;
        [SerializeField] private GameOverUIController gameOverUI;
        [SerializeField] private UnityEngine.Playables.PlayableDirector recessOpening;
        [SerializeField] private SwingDoor classroomExit;
        public bool IsDayTwo => dayTwo != null;
        public bool UsesExistingFlow => useExistingFlow;
        public event Action ProgressChanged;
        [Header("Rebindable UI actions")]
        [SerializeField] private InputAction journalAction = new InputAction("Journal", InputActionType.Button, "<Keyboard>/tab");
        readonly InputAction gamepadJournal = new InputAction("Gamepad Journal", InputActionType.Button, "<Gamepad>/select");
        readonly InputAction gamepadCancel = new InputAction("Gamepad Cancel", InputActionType.Button, "<Gamepad>/buttonEast");
        readonly InputAction gamepadScroll = new InputAction("Gamepad Journal Scroll", InputActionType.Value, "<Gamepad>/rightStick/y");
        [SerializeField] private InputAction cardOne = new InputAction("CardOne", InputActionType.Button, "<Keyboard>/1");
        [SerializeField] private InputAction cardTwo = new InputAction("CardTwo", InputActionType.Button, "<Keyboard>/2");
        [SerializeField] private InputAction cardThree = new InputAction("CardThree", InputActionType.Button, "<Keyboard>/3");
        public LevelOneSaveData Progress { get; private set; }
        public GameObject Player => player;
        public int StepIndex => Progress == null ? 0 : Progress.step;
        public bool Complete => content != null && Progress != null && StepIndex >= content.Steps.Length;
        public LevelOneStep Step => Complete || content == null ? null : content.Steps[StepIndex];
        public bool Searching => Step != null && Step.search;
        public bool IsModal { get; private set; }
        public LevelOnePoint Nearest { get; private set; }
        public LevelOneDayTwoFlow DayTwoFlow => dayTwo;
        public LevelOnePoint Target => Complete ? null : Searching ? points.FirstOrDefault(p => p != null && p.Id == (!Progress.bottleTaken ? "P3" : "P5")) : points.FirstOrDefault(p => p != null && p.Id == Step.nodeId);
        public int HeldCount => Progress == null || Progress.returned ? 0 : (Progress.bottleTaken ? 1 : 0) + (Progress.lunchTaken ? 1 : 0);
        public bool SaveFailed { get; private set; }
        public bool Ready { get; private set; }
        GameInputActions input;
        ActiveInputDeviceTracker promptDevice;
        PlayerInteraction playerInteraction;
        public string InteractPrompt { get; private set; }
        internal bool HoldingInteract => input.Movement.Interact.IsPressed();
        public string PausePrompt { get; private set; }
        public string JournalPrompt { get; private set; }

        void RefreshPrompts()
        {
            if (input == null || promptDevice == null) return;
            var device = promptDevice.Device;
            InteractPrompt = InputPromptResolver.Label(input.Movement.Interact, device);
            PausePrompt = InputPromptResolver.Label(input.Movement.Pause, device);
            JournalPrompt = InputPromptResolver.Label(device is Gamepad ? gamepadJournal : journalAction, device);
            var ui = EventSystem.current?.GetComponent<InputSystemUIInputModule>();
            var submit = InputPromptResolver.Label(ui?.submit?.action, device);
            view.SetControlPrompts(
                FormatPrompt(input.Movement.Move, "Gerak"),
                FormatPrompt(input.Movement.Look, "Kamera"),
                FormatPrompt(input.Movement.Sprint, "Lari"),
                FormatPrompt(input.Movement.Jump, "Lompat"),
                device is Gamepad ? $"[{InteractPrompt}] Objek   [{StoryInput.TalkKey}] Bicara" : FormatPrompt(input.Movement.Interact, "Interaksi"),
                string.IsNullOrEmpty(JournalPrompt) ? "" : $"[{JournalPrompt}] Jurnal",
                string.IsNullOrEmpty(PausePrompt) ? "" : $"[{PausePrompt}] Jeda",
                submit);
            string FormatPrompt(InputAction action, string caption)
            {
                string label = InputPromptResolver.Label(action, device);
                return string.IsNullOrEmpty(label) ? "" : $"[{label}] {caption}";
            }
        }
        bool[] controlStates;
        BullyingGame.Player.PlayerMovement playerBody;
        bool talkQueued, interactQueued;
        internal bool PlayerGrounded => playerBody == null || playerBody.IsGrounded;
        float lastProgress;
        int dismissedFrame;
        SwingDoor cachedNearbyDoor;
        readonly List<LevelOneAction> cards = new List<LevelOneAction>();
        int selectedCard;
        void OnEnable()
        {
            input = new GameInputActions();
            input.Movement.Interact.Enable();
            input.Movement.Pause.Enable();
            journalAction.Enable(); cardOne.Enable(); cardTwo.Enable(); cardThree.Enable();
            gamepadJournal.Enable(); gamepadCancel.Enable(); gamepadScroll.Enable();
            promptDevice = new ActiveInputDeviceTracker();
            promptDevice.Changed += RefreshPrompts;
        }
        void Start()
        {
            if (IsDayTwo) BullyingGame.Audio.StoryMusic.FollowSearch(this);
            if (player != null) playerBody = player.GetComponent<BullyingGame.Player.PlayerMovement>();
            RefreshPrompts();
            LevelOneCheckpoint.UseDayTwo = IsDayTwo;
            bool fresh = ChapterSceneFlow.ConsumeFreshLevelOneStart(gameObject.scene);
            bool library = dayTwo != null && dayTwo.HasLibraryRoute;
            Progress = fresh ? LevelOneCheckpoint.NewProgress() : library
                ? LevelOneCheckpoint.LoadLibraryTrial(content.Steps.Length)
                : LevelOneCheckpoint.Load(content.Steps.Length);
            // A terminal save is history, never a new playable objective.
            if (Progress.step >= content.Steps.Length)
                Progress = LevelOneCheckpoint.NewProgress();
            if (fresh && !Campaign.CampaignCheckpoint.BeginChapter(1))
                Debug.LogWarning(Campaign.CampaignCheckpoint.LastError, this);
            if (IsDayTwo && !Progress.gardenRoute)
            {
                if (Progress.step >= 3 && Progress.step <= 5)
                {
                    Progress.step = 3;
                    Progress.bottleTaken = Progress.bottleFound = Progress.lunchTaken = Progress.returned = false;
                }
                if (Progress.returned) Progress.lunchTaken = true;
                Progress.gardenRoute = true;
            }
            // Idempotent save migration for revised Day Two flow (no mandatory clue step, preserve progress)
            if (IsDayTwo)
            {
                if (Step?.id == "clue" && (Progress.actionCardShown || Progress.comfortShown))
                {
                    Progress.comfortShown = true;
                    Progress.actionCardShown = true;
                    Progress.step = Array.FindIndex(content.Steps, s => s.id == "words");
                }
                if (Progress.bottleTaken && !Progress.chaseIntroShown)
                    Progress.chaseIntroShown = true;
                if (Progress.returned && Step?.action == LevelOneAction.Return)
                {
                    Progress.safeZoneReached = true;
                    int reportIdx = Array.FindIndex(content.Steps, s => s.id == "report");
                    if (reportIdx >= 0) Progress.step = reportIdx;
                }
            }
            if (Progress.externalCompleted == null) Progress.externalCompleted = new string[0];
            QuestManager.Instance.RestoreProgress(Progress.quests, content.Quests);
            EnsureQuest();
            bool classroomOpening = IsDayTwo && Step?.id == "greet";
            if (!classroomOpening && Progress.hasPosition && UnityEngine.AI.NavMesh.SamplePosition(Progress.position, out var hit, 3, UnityEngine.AI.NavMesh.AllAreas))
            {
                var controller = player.GetComponent<CharacterController>(); controller.enabled = false;
                player.transform.position = hit.position; controller.enabled = true;
            }
            if (!classroomOpening) dayTwo?.RestoreBima(Progress);
            Time.timeScale = 1f;
            if (!IsModal && GameStateManager.Instance != null && GameStateManager.Instance.CurrentState != GameState.Playing)
                GameStateManager.Instance.SetState(GameState.Playing);
            if (!IsModal && player != null)
            {
                var pm = player.GetComponent<BullyingGame.Player.PlayerMovement>();
                if (pm != null && !pm.enabled) pm.enabled = true;
                var pih = player.GetComponent<BullyingGame.Player.PlayerInputHandler>();
                if (pih != null && !pih.enabled) pih.enabled = true;
                var cc = player.GetComponent<CharacterController>();
                if (cc != null && !cc.enabled) cc.enabled = true;
            }
            lastProgress = Time.unscaledTime; Ready = true;
            staging?.Apply(this);
            if (useExistingFlow) ConsumeExternalSteps();
            Save();
            if (recessOpening != null && recessOpening.playableAsset != null &&
                IsDayTwo && !dayTwo.HasLibraryRoute && Step?.id == "greet" && !Progress.recessSeen)
                StartCoroutine(PlayRecess());
            if (IsDayTwo && Step?.id == "clue")
                BeginComfortAndActionCard();
            if (dayTwo != null && dayTwo.HasLibraryRoute && Step?.id == "greet" &&
                !Progress.libraryOpeningSeen && gameObject.scene.name == LibraryStoryScenes.TrialScene)
                StartCoroutine(StartLibraryOpening());
        }

        System.Collections.IEnumerator StartLibraryOpening()
        {
            OpenLibraryModal();
            view.SetGameplayVisible(false);
            while (LoadingScreenController.Instance != null && LoadingScreenController.Instance.IsLoading)
                yield return null;
            if (!LibraryStoryScenes.TryLoad(Progress, opening: true))
                CloseLibraryModal();
        }
        System.Collections.IEnumerator PlayRecess()
        {
            SetModal(GameState.Cinematic);
            view.SetGameplayVisible(false);
            while (LoadingScreenController.Instance != null && LoadingScreenController.Instance.IsLoading)
                yield return null;

            recessOpening.Play();
            bool opened = false;
            while (recessOpening.state == UnityEngine.Playables.PlayState.Playing)
            {
                if (!opened && recessOpening.time >= 7.5)
                {
                    classroomExit?.Open();
                    opened = true;
                }
                yield return null;
            }
            Progress.recessSeen = true;
            CloseModal();
            Save();
        }

        internal AudioClip SearchTrack(AudioClip chase)
        {
            if (!Ready || Complete || !IsDayTwo || content == null) return null;
            if (dayTwo.HasLibraryRoute) return dayTwo.Patrolling ? dayTwo.LibraryMusic : null;
            if (Progress.safeZoneReached || Progress.returned) return null;
            if (dayTwo.IsChaseActive) return chase;
            return Step?.id == "bottle" ? content.SearchMusic : null;
        }

        void Update()
        {
            if (StoryOverlay.Current != null || StoryOverlay.DismissedFrame == Time.frameCount) return;
            if (Ready && Complete && !IsModal && gameObject.scene.name == ChapterSceneFlow.LevelOneSceneName) return;
            if (playerInteraction == null && player != null)
                playerInteraction = player.GetComponent<PlayerInteraction>();
            var door = Ready && !IsModal && dismissedFrame != Time.frameCount &&
                PlayerInteraction.CanUseInteraction() && playerInteraction != null && !playerInteraction.enabled
                ? playerInteraction.FindNearbyDoor() : null;
            cachedNearbyDoor = door;
            if (playerInteraction != null && !playerInteraction.enabled)
                playerInteraction.ShowDoorPrompt(door, InteractPrompt);
            if (!Ready) return;
            if (GameStateManager.Instance != null && GameStateManager.Instance.CurrentState == GameState.Cinematic)
            {
                if (view.HasDialoguePages && StoryInput.TalkPressed) view.AdvanceDialogue();
                return;
            }
            if (Cinematics.CutsceneControls.Active != null) return;
            if (gameOverUI != null && gameOverUI.IsShowing) return;
            if (IsModal)
            {
                if (view.IsQuestKataOpen)
                {
                    if (input.Movement.Pause.WasPressedThisFrame())
                    {
                        if (GameStateManager.Instance != null && GameStateManager.Instance.CurrentState == GameState.Paused)
                            view.CancelModal();
                        else
                            ShowPauseOverQuestKata();
                    }
                    return;
                }
                if (StoryInput.TalkPressed) { view.AdvanceDialogue(); return; }
                if ((!view.HasDialoguePages && gamepadCancel.WasPressedThisFrame()) || input.Movement.Pause.WasPressedThisFrame())
                    view.CancelModal();
                if (IsModal) view.ScrollJournal(gamepadScroll.ReadValue<float>() * Time.unscaledDeltaTime);
                return;
            }
            if (journalAction.WasPressedThisFrame() || gamepadJournal.WasPressedThisFrame()) ShowJournal();
            else if (input.Movement.Pause.WasPressedThisFrame()) ShowPause();
            if (IsModal || dismissedFrame == Time.frameCount) return;
            Nearest = points.Where(p => p != null && p.CanInteract() && IsReachable(p)).OrderBy(p => (p.transform.position - player.transform.position).sqrMagnitude).FirstOrDefault();
            var available = points.Where(p => p != null && IsRelevant(p) && IsReachable(p)).Select(ActionFor).Distinct().Take(3).ToArray();
            if (!cards.SequenceEqual(available)) { cards.Clear(); cards.AddRange(available); selectedCard = 0; }
            if (cardOne.WasPressedThisFrame()) selectedCard = 0;
            if (cardTwo.WasPressedThisFrame() && cards.Count > 1) selectedCard = 1;
            if (cardThree.WasPressedThisFrame() && cards.Count > 2) selectedCard = 2;
            // Remember a press made mid-jump and use it on landing, so a scene never starts with Aji in the air.
            talkQueued |= StoryInput.TalkPressed;
            interactQueued |= input.Movement.Interact.WasPressedThisFrame();
            bool talk = talkQueued && PlayerGrounded;
            bool interact = interactQueued && PlayerGrounded;
            if (PlayerGrounded) talkQueued = interactQueued = false;
            if (talk || interact)
            {
                if (dayTwo != null && dayTwo.LibraryActive && !string.IsNullOrEmpty(dayTwo.LibraryPrompt))
                {
                    if (dayTwo.LibraryConversation ? talk : interact) dayTwo.InspectLibrary();
                }
                else if (dayTwo != null && dayTwo.HasLibraryRoute && Step?.id == "greet" && Vector3.Distance(player.transform.position, dayTwo.LibraryGuide.position) <= 2.5f)
                {
                    if (!talk) return;
                    var opening = Step;
                    SetModal(GameState.Dialogue);
                    dayTwo.BeginShot(dayTwo.LibraryGuide);
                    view.ShowLines(new[] { "Aji: Dit, kita ke perpustakaan bareng, yuk?", "Radit: Yuk, Ji. Ikuti aku." }, () => Resolve(opening));
                }
                else if (dayTwo != null && dayTwo.CanAsk)
                {
                    if (talk) dayTwo.AskStudent();
                }
                else if (door != null && interact) door.Interact(player);
                else if (Nearest != null)
                {
                    var selected = cards.Count > 0 ? cards[selectedCard] : ActionFor(Nearest);
                    var target = points.Where(p => p != null && p.CanInteract() && IsReachable(p) && ActionFor(p) == selected).OrderBy(p => (p.transform.position-player.transform.position).sqrMagnitude).FirstOrDefault();
                    if (target != null && (StoryInput.IsConversation(target) ? talk : interact)) target.Interact(player);
                }
                else if (talk)
                {
                    var optionalNpc = BullyingGame.Dialogue.NPCDialogueInteraction.FindClosestEligible(player.transform, this);
                    if (optionalNpc != null) optionalNpc.TryInteract(player.transform);
                }
            }
            view.Refresh(this, cards.Select(ActionName).ToArray(), selectedCard);
        }

        public bool CanStartOptionalDialogue()
        {
            if (!Ready || IsModal || dismissedFrame == Time.frameCount) return false;
            if (LoadingScreenController.Instance != null && LoadingScreenController.Instance.IsLoading) return false;
            if (GameStateManager.Instance != null && GameStateManager.Instance.CurrentState != GameState.Playing) return false;
            if (dayTwo != null && dayTwo.IsChaseActive && !dayTwo.IsInSafeZone) return false;
            return true;
        }

        public bool HasHigherPriorityTarget()
        {
            if (cachedNearbyDoor != null) return true;
            if (Nearest != null) return true;
            if (dayTwo != null && (dayTwo.CanAsk || (dayTwo.LibraryActive && !string.IsNullOrEmpty(dayTwo.LibraryPrompt)))) return true;
            return false;
        }

        public bool TryStartOptionalDialogue(
            BullyingGame.Dialogue.DialogueData data,
            Action<BullyingGame.Dialogue.DialogueLine> onLineDisplayed,
            Action onFinished)
            => TryStartOptionalDialogue(data != null ? data.lines : null, onLineDisplayed, onFinished);

        public bool TryStartOptionalDialogue(
            BullyingGame.Dialogue.DialogueLine[] lines,
            Action<BullyingGame.Dialogue.DialogueLine> onLineDisplayed,
            Action onFinished)
        {
            if (!CanStartOptionalDialogue() || lines == null || lines.Length == 0)
                return false;

            SetModal(GameState.Dialogue);
            view.ShowDialogueLines(lines, onLineDisplayed, () =>
            {
                onFinished?.Invoke();
                CloseModal();
            });
            return true;
        }
        public static string ActionName(LevelOneAction action)
        {
            switch (action) { case LevelOneAction.Ask: return "TANYA"; case LevelOneAction.Inspect: return "PERIKSA"; case LevelOneAction.Take: return "AMBIL"; case LevelOneAction.Return: return "KEMBALIKAN"; case LevelOneAction.Record: return "CATAT"; default: return "AMATI"; }
        }
        public LevelOneAction ActionFor(LevelOnePoint point)
        {
            if (Searching)
            {
                if (IsDayTwo) return LevelOneAction.Take;
                if (point.Id == "Staff") return LevelOneAction.Ask;
                if (point.Id == "P3" && Progress.bottleFound && !Progress.bottleTaken || point.Id == "P5" && Progress.lunchFound && !Progress.lunchTaken) return LevelOneAction.Take;
                return LevelOneAction.Inspect;
            }
            return Step != null ? Step.action : LevelOneAction.Observe;
        }
        public bool IsRelevant(LevelOnePoint point)
        {
            if (!Ready || Complete) return false;
            if (Searching && IsDayTwo) return point.Id == (Progress.bottleTaken ? "P5" : "P3");
            if (Searching) return point.Id == "Staff" && !Progress.permission || point.Id.StartsWith("P") && point.Id.Length == 2 &&
                !(point.Id == "P3" && Progress.bottleTaken) && !(point.Id == "P5" && Progress.lunchTaken);
            return point.Id == Step.nodeId;
        }
        public bool CanUse(LevelOnePoint point) => Ready && !IsModal && IsRelevant(point) &&
            !(dayTwo != null && dayTwo.HasLibraryRoute && Step?.id == "greet") &&
            (!IsDayTwo || dayTwo.CanInteract(point)) &&
            (!useExistingFlow || StepIndex == 5 || StepIndex >= 7) &&
            (StepIndex != 1 || staging == null || staging.BimaNear(point.transform)) &&
            GameStateManager.Instance != null && GameStateManager.Instance.CurrentState == GameState.Playing;
        public bool IsReachable(LevelOnePoint point)
        {
            if (player == null || point == null) return false;
            Vector3 diff = player.transform.position - point.transform.position;
            if (point.MaxVerticalDelta > 0f)
            {
                if (Mathf.Abs(diff.y) > point.MaxVerticalDelta) return false;
                if (new Vector2(diff.x, diff.z).magnitude > point.Radius) return false;
            }
            else if (diff.magnitude > point.Radius) return false;

            Vector3 origin = player.transform.position + Vector3.up * 1.25f;
            Vector3 end = point.transform.position + Vector3.up * 1.25f;
            Vector3 dir = end - origin;
            float dist = dir.magnitude;
            if (dist < 0.05f) return true;
            foreach (var hit in Physics.RaycastAll(origin, dir / dist, dist, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.transform.IsChildOf(player.transform) || hit.transform == player.transform || hit.transform.IsChildOf(point.transform) || hit.transform == point.transform) continue;
                // Other actors are not opaque walls; they must not block a conversation.
                if (hit.collider is CharacterController || hit.collider is CapsuleCollider) continue;
                return false;
            }
            return true;
        }
        public void Use(LevelOnePoint point)
        {
            if (!CanUse(point) || !IsReachable(point)) return;
            if (IsDayTwo && Step.id == "incident") { dayTwo.StartIncident(); return; }
            if (Searching) { Search(point); return; }
            if (Step.action == LevelOneAction.Return && (!Progress.bottleTaken || !Progress.lunchTaken))
            {
                if (IsDayTwo) Present(new[] { "Cari botol dan bekal Bima terlebih dahulu." });
                return;
            }
            if (IsDayTwo && Step.action == LevelOneAction.Return)
            {
                if (!Progress.safeZoneReached)
                {
                    Present(new[] { "Pergi ke tempat yang aman terlebih dahulu sebelum menyerahkan barang Bima." });
                    return;
                }
                var returnStep = Step;
                BeginIncident();
                Action finishHandover = () =>
                {
                    dayTwo?.ReturnLunch();
                    dayTwo?.BeginStoryShot();
                    view.ShowLines(new[]
                    {
                        "Aji: Bim, ini botol sama bekalmu.",
                        "Bima: Makasih, Ji.",
                        "Aji: Kalau kamu mau, kita cerita ke Bu Ratna bareng.",
                        "Bima: Iya, aku mau."
                    }, () => Resolve(returnStep));
                };
                StartCoroutine(dayTwo.PlayReturnScene(completed =>
                {
                    if (completed)
                    {
                        dayTwo.ReturnLunch();
                        Resolve(returnStep);
                        return;
                    }
                    GameStateManager.Instance.SetState(GameState.Dialogue);
                    if (bottleGrab != null) bottleGrab.HandOver(finishHandover);
                    else finishHandover();
                }));
                return;
            }
            if (IsDayTwo && Step.puzzle != null)
            {
                OpenDayTwoPuzzle();
                return;
            }
            var current = Step;
            SetModal(GameState.Dialogue);
            Action show = () =>
            {
                dayTwo?.BeginStoryShot();
                view.ShowLines(current.lines, () =>
            {
                if (current.puzzle != null) view.ShowPuzzle(current.puzzle, Progress.puzzleFailures, () => Resolve(current), Save);
                else if ((StepIndex == 2 || StepIndex == 6) && staging != null) staging.Depart(() => Resolve(current));
                else Resolve(current);
                });
            };
            if (IsDayTwo && current.action == LevelOneAction.Return && bottleGrab != null)
            {
                view.SetGameplayVisible(false);
                bottleGrab.HandOver(show);
            }
            else if ((StepIndex == 2 || StepIndex == 6) && staging != null) staging.Approach(show);
            else show();
        }
        void Resolve(LevelOneStep current)
        {
            if (current != Step) return;
            if (current.nodeId == "Sikka") Progress.sikka = true;
            if (current.action == LevelOneAction.Return) Progress.returned = true;
            if (!string.IsNullOrEmpty(current.journal)) AddJournal(current.journal);
            QuestManager.Instance.UpdateObjective(content.Quests[current.questIndex], current.id);
            Progress.step++; lastProgress = Time.unscaledTime;
            EnsureQuest(); staging?.Apply(this); Save();
            ProgressChanged?.Invoke();
            if (Complete)
            {
                AddJournal(content.Reflection); Save();
                if (IsDayTwo) { CloseModal(); return; }
                view.ShowLines(new[] { "LEVEL 1 SELESAI — LANGKAH PERTAMA", content.Reflection, "Pelajaran tersimpan di jurnal. TAB untuk membacanya lagi. Level 2 belum diubah oleh implementasi ini." }, CloseModal);
            }
            else CloseModal();
        }
        void OpenDayTwoPuzzle()
        {
            var current = Step;
            BullyingGame.Audio.StoryMusic.SetTheme(BullyingGame.Audio.StoryMusic.Theme.Mischief);
            SetModal(GameState.Dialogue);
            dayTwo.BeginStoryShot();
            void Open() => view.ShowDayTwoPuzzle(current.puzzle, Progress, () =>
            {
                AddJournal($"Menurut Raka, botol Bima ada di atas tumpukan peti di {dayTwo.BottleSearchLocation}. Bekalnya ada di meja kelas VIII B.");
                Resolve(current);
            }, CloseModal, Save);
            view.ShowLines(new[]
            {
                "Aji: Met, Rak! Mana barangnya Bima?",
                "Memet: Udah nggak ada sama kita.",
                "Aji: Kalian taruh di mana?",
                "Raka: Udahlah, Ji. Kita cuma bercanda.",
                "Memet: Ngapain sih kamu ikut campur?"
            }, Open);
        }
        public void BeginIncident()
        {
            SetModal(GameState.Cinematic);
            view.SetGameplayVisible(false);
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
        public void FinishIncident(bool completed)
        {
            if (!IsDayTwo || Step?.id != "incident") return;
            if (!completed)
            {
                GameStateManager.Instance.SetState(GameState.Dialogue);
                view.ShowLines(new[] { "Adegan kantin gagal dimuat. Dekati penanda dan gunakan tombol interaksi untuk mencoba lagi." }, CloseModal);
                return;
            }
            // Advance incident -> clue silently, then run automatic ComfortBima -> ActionCard -> MeetBullies (words)
            var incidentStep = Step;
            if (!string.IsNullOrEmpty(incidentStep.journal)) AddJournal(incidentStep.journal);
            QuestManager.Instance.UpdateObjective(content.Quests[incidentStep.questIndex], incidentStep.id);
            Progress.step++;
            Save();
            BeginComfortAndActionCard();
        }
        void BeginComfortAndActionCard()
        {
            SetModal(GameState.Dialogue);
            Action showCardAndAdvance = () =>
            {
                Progress.comfortShown = true;
                Action finishClue = () =>
                {
                    Progress.actionCardShown = true;
                    // Auto-complete obsolete manual clue step so Aji goes straight to MeetBullies (words)
                    if (Step?.id == "clue")
                    {
                        QuestManager.Instance.UpdateObjective(content.Quests[Step.questIndex], Step.id);
                        Progress.step++;
                    }
                    EnsureQuest();
                    Save();
                    ProgressChanged?.Invoke();
                    CloseModal();
                };
                if (!Progress.actionCardShown)
                    view.ShowActionCard("Temukan Barang Bima\nSusul Memet dan Raka untuk mengetahui keberadaan botol dan bekal Bima.", finishClue);
                else
                    finishClue();
            };

            if (!Progress.comfortShown)
            {
                dayTwo?.BeginStoryShot();
                view.ShowLines(new[]
                {
                    "Bima: Yah... bekal sama botolku dibawa mereka lagi.",
                    "Aji: Kamu nggak apa-apa, Bim?",
                    "Bima: Aku nggak apa-apa, Ji. Cuma... itu bekal dari ibuku.",
                    "Aji: Tunggu di tempat ramai, ya. Tadi aku lihat mereka pergi ke arah sana.",
                    "Bima: Hati-hati, Ji."
                }, showCardAndAdvance);
            }
            else showCardAndAdvance();
        }
        public void PresentActionCard()
        {
            if (IsModal || Progress.actionCardShown || Step?.id != "clue") return;
            BeginComfortAndActionCard();
        }
        internal void CorridorExchange(string question, string answer, System.Action answering, System.Action finished)
        {
            SetModal(GameState.Dialogue);
            view.ShowLines(new[] { "Aji: " + question }, () =>
            {
                answering();
                view.ShowLines(new[] { answer }, () => { finished(); CloseModal(); });
            });
        }

        internal LevelOnePoint Point(string id) => points.First(p => p.Id == id);

        internal void Caught()
        {
            if (gameOverUI == null)
                gameOverUI = FindFirstObjectByType<GameOverUIController>(FindObjectsInactive.Include);

            if (gameOverUI != null)
            {
                if (gameOverUI.IsShowing) return;
                SetModal(GameState.Paused);
                bool shown = gameOverUI.TryShow(
                    QuestFailureType.Action,
                    QuestFailureReason.Caught,
                    RetryCurrentActionCheckpoint,
                    null,
                    () =>
                    {
                        dayTwo?.ResetChaseAfterCatch();
                        view?.HideModal();
                    });
                if (shown) return;
                CloseModal();
            }

            // Fallback if no CanvasGameOver exists in scene
            RetryCurrentActionCheckpoint();
            Present(new[] { "Memet menyusul Aji. Coba lagi dan cari tempat aman." });
        }

        private bool RetryCurrentActionCheckpoint()
        {
            if (player == null || dayTwo == null) return false;

            // Phase-nearest checkpoint retry: preserve items already collected, never replay ChaseIntro!
            Vector3 respawn = Progress.lunchTaken ? dayTwo.LunchCheckpoint : dayTwo.BottleGroundCheckpoint;
            if (UnityEngine.AI.NavMesh.SamplePosition(respawn, out var hit, 3f, UnityEngine.AI.NavMesh.AllAreas))
                respawn = hit.position;

            var controller = player.GetComponent<CharacterController>();
            if (controller != null) controller.enabled = false;
            player.transform.position = respawn;
            if (controller != null) controller.enabled = true;

            Progress.position = respawn;
            Progress.hasPosition = true;
            Progress.checkpointPosition = respawn;
            Progress.hasCheckpointPosition = true;
            dayTwo.ResetChaseAfterCatch();
            EnsureQuest();
            Save();
            CloseModal();
            return true;
        }

        void Present(string[] lines)
        {
            SetModal(GameState.Dialogue);
            view.ShowLines(lines, CloseModal);
        }
        public bool ExternalDone(string id) => Progress != null && Progress.externalCompleted.Contains(id);
        public void CompleteExternal(string id)
        {
            if (!useExistingFlow || !Ready || ExternalDone(id)) return;
            Progress.externalCompleted = Progress.externalCompleted.Concat(new[] { id }).ToArray();
            ConsumeExternalSteps(); Save(); ProgressChanged?.Invoke();
        }
        void ConsumeExternalSteps()
        {
            while (!Complete && ExternalDone(Step.id))
            {
                EnsureQuest();
                if (!string.IsNullOrEmpty(Step.journal)) AddJournal(Step.journal);
                QuestManager.Instance.UpdateObjective(content.Quests[Step.questIndex], Step.id);
                Progress.step++;
            }
            EnsureQuest();
        }
        public void PlayExternalWordCard(string stepId, Action finished)
        {
            if (!useExistingFlow || IsModal || ExternalDone(stepId)) return;
            var step = content.Steps.FirstOrDefault(s => s.id == stepId);
            if (step == null || step.puzzle == null) return;
            SetModal(GameState.Dialogue);
            view.ShowPuzzle(step.puzzle, Progress.puzzleFailures, () =>
            {
                CompleteExternal(stepId); CloseModal(); finished?.Invoke();
            }, Save);
        }
        void Search(LevelOnePoint point)
        {
            if (IsDayTwo)
            {
                SetModal(GameState.Dialogue);
                if (Progress.bottleTaken)
                {
                    Progress.lunchTaken = true;
                    Progress.checkpointPosition = dayTwo.LunchCheckpoint;
                    Progress.hasCheckpointPosition = true;
                    dayTwo.TakeLunch();
                    Resolve(Step);
                }
                else
                {
                    void PickedUp()
                    {
                        Progress.bottleFound = Progress.bottleTaken = true;
                        Progress.checkpointPosition = dayTwo.BottleGroundCheckpoint;
                        Progress.hasCheckpointPosition = true;
                        if (!Progress.chaseIntroShown)
                        {
                            Progress.chaseIntroShown = true;
                            Save();
                            StartCoroutine(dayTwo.ChaseIntro(view, CloseModal));
                        }
                        else
                        {
                            Save();
                            dayTwo.StartChaseGrace();
                            CloseModal();
                        }
                    }
                    if (bottleGrab != null) bottleGrab.PickUp(PickedUp);
                    else PickedUp();
                }
                return;
            }
            string message;
            if (point.Id == "Staff") { Progress.permission = true; message = "Aji: Bu, boleh ambil botol biru berlabel Bima di rak?\nPetugas kantin: Boleh. Saya dampingi, ya. Tunggu di sisi pengunjung; jangan masuk area kerja."; }
            else if (point.Id == "P3")
            {
                if (!Progress.bottleFound) { Progress.bottleFound = true; message = "Botol biru berlabel Bima terlihat di rak. Minta izin petugas sebelum mengambilnya. Pilih AMBIL setelah mendapat izin."; }
                else if (!Progress.permission) message = "Area kerja kantin. TANYA petugas di penanda Petugas Kantin dahulu; Aji tidak masuk tanpa izin.";
                else { Progress.bottleTaken = true; message = "BOTOL BIMA diperoleh. Petugas menyerahkan botol dari area kerja. Barang milik teman harus dikembalikan."; }
            }
            else if (point.Id == "P5")
            {
                if (!Progress.lunchFound) { Progress.lunchFound = true; message = "Kotak bekal Bima ada di bawah bangku terbuka. Aman dijangkau. Gunakan AMBIL untuk menyimpannya."; }
                else { Progress.lunchTaken = true; message = "BEKAL BIMA diperoleh. Tidak perlu mengejar Memet ke tempat sepi."; }
            }
            else if (point.Id == "P2") message = "Aji: Ini bukan barang Bima, jangan kuambil.\nTas ini tetap di tempatnya. Menghormati barang orang lain juga bagian dari membantu.";
            else if (point.Id == "P4") message = "Jejak langkah menuju bangku pojok terbuka (P5). Coba periksa bagian bawah bangku.";
            else message = "Fatimah: Memet melewati sisi meja ini. Aku lihat botol biru dekat rak troli (P3); bekalnya mungkin dekat bangku pojok (P5).";
            if (!Progress.inspected.Contains(point.Id)) { var list = Progress.inspected.ToList(); list.Add(point.Id); Progress.inspected = list.ToArray(); }
            AddJournal(message); Save(); lastProgress = Time.unscaledTime;
            SetModal(GameState.Dialogue);
            view.ShowLines(new[] { message }, () =>
            {
                if (Progress.bottleTaken && Progress.lunchTaken) Resolve(Step);
                else CloseModal();
            });
        }
        void EnsureQuest()
        {
            if (Complete) return;
            var quest = content.Quests[Step.questIndex];
            QuestManager.Instance.MakeQuestAvailable(quest); QuestManager.Instance.TryStartQuest(quest);
        }
        void AddJournal(string text)
        {
            if (Progress.journal.Contains(text)) return;
            var list = Progress.journal.ToList(); list.Add(text); Progress.journal = list.ToArray();
            Debug.Log("[Level01 PRD] " + text);
        }
        public string QuestTitle => Complete ? "Level 1 selesai" : content.Quests[Step.questIndex].questTitle;
        internal LevelOneView LibraryView => view;
        internal void OpenLibraryModal() => SetModal(GameState.Dialogue);
        internal void CloseLibraryModal() => CloseModal();
        public string Objective => Complete ? "Bagian 1 selesai." :
            dayTwo != null && dayTwo.LibraryActive ? dayTwo.LibraryObjective :
            dayTwo != null && dayTwo.HasLibraryRoute && Step?.id == "greet" ? "Ajak Radit ke perpustakaan." :
            IsDayTwo && Step.id == "greet" ? "Sapa Bima di kelas." :
            IsDayTwo && Step.id == "incident" && !Progress.bimaPackedLunch && !dayTwo.HasLibraryRoute ? "Tunggu Bima mengambil bekalnya." :
            IsDayTwo && Step.id == "incident" && (Progress.bimaPackedLunch || dayTwo.HasLibraryRoute) ? dayTwo.CanteenObjective :
            IsDayTwo && Step.id == "words" ? "Susul Memet dan Raka." :
            IsDayTwo && Searching && !Progress.bottleTaken ? $"Cari botol Bima di {dayTwo.BottleSearchLocation}." :
            IsDayTwo && Searching && Progress.bottleTaken ? "Hindari Memet dan ambil bekal di kelas VIII B." :
            IsDayTwo && Step.id == "return" && !Progress.safeZoneReached ? "Pergi ke tempat yang aman." :
            IsDayTwo && Step.id == "return" && Progress.safeZoneReached ? "Kembalikan botol dan bekal kepada Bima." :
            IsDayTwo && Step.id == "report" ? "Temui Bu Ratna bersama Bima." :
            Step.objective + (Searching && !IsDayTwo ? " (" + HeldCount + "/2)" : "");
        public bool HintActive => Searching && Time.unscaledTime - lastProgress > 90;
        public string JournalText => IsDayTwo
            ? string.Join("\n\n", Progress.journal) + "\n\nTujuan saat ini: " + Objective
            : string.Join("\n\n", Progress.journal) + "\n\nBarang: " + (Progress.returned ? "2/2 sudah dikembalikan kepada Bima." : HeldCount + "/2 — " + (Progress.bottleTaken ? "BOTOL-BIMA " : "") + (Progress.lunchTaken ? "BEKAL-BIMA" : "")) + "\n\nTujuan saat ini: " + Objective;
        public void ShowJournal()
        {
            SetModal(GameState.Paused); view.ShowJournal(JournalText, CloseModal);
        }
        void ShowPauseOverQuestKata()
        {
            view.SetQuestKataPaused(true);
            Time.timeScale = 0f;
            GameStateManager.Instance?.SetState(GameState.Paused);
            Action resume = () =>
            {
                view.HideModalPreserveQuestKata();
                Time.timeScale = 1f;
                GameStateManager.Instance?.SetState(GameState.Dialogue);
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                view.SetQuestKataPaused(false);
            };
            var tutorialCtrl = FindFirstObjectByType<ControlTutorialController>(FindObjectsInactive.Include);
            Action openTutorial = tutorialCtrl != null ? () =>
            {
                view.HideModalPreserveQuestKata();
                tutorialCtrl.OpenReferenceTutorial();
            } : null;
            view.ShowPauseOverQuestKata(
                resume,
                () => { Save(); resume(); },
                () => view.ConfirmRestart(() =>
                {
                    SaveFailed = !WriteCheckpoint(LevelOneCheckpoint.NewProgress());
                    if (SaveFailed) { ShowPauseOverQuestKata(); return; }
                    Time.timeScale = 1f;
                    string activeName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
                    if (!ChapterSceneFlow.Load(activeName))
                    {
                        GameStateManager.Instance?.SetState(GameState.Loading);
                        UnityEngine.SceneManagement.SceneManager.LoadScene(activeName);
                    }
                }, ShowPauseOverQuestKata),
                () =>
                {
                    Save();
                    Time.timeScale = 1f;
                    if (!ChapterSceneFlow.Load("01_MainMenu"))
                        UnityEngine.SceneManagement.SceneManager.LoadScene("01_MainMenu");
                },
                openTutorial);
        }

        void ShowPause()
        {
            SetModal(GameState.Paused);
            var tutorialCtrl = FindFirstObjectByType<ControlTutorialController>(FindObjectsInactive.Include);
            Action openTutorial = tutorialCtrl != null ? () =>
            {
                view.HideModal();
                tutorialCtrl.OpenReferenceTutorial();
            } : null;
            view.ShowPause(
                CloseModal,
                () => { Save(); CloseModal(); },
                () => view.ConfirmRestart(() =>
                {
                    SaveFailed = !WriteCheckpoint(LevelOneCheckpoint.NewProgress());
                    if (SaveFailed) { ShowPause(); return; }
                    Time.timeScale = 1f;
                    string activeName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
                    if (!ChapterSceneFlow.Load(activeName))
                    {
                        GameStateManager.Instance?.SetState(GameState.Loading);
                        UnityEngine.SceneManagement.SceneManager.LoadScene(activeName);
                    }
                }, ShowPause),
                () =>
                {
                    Save();
                    Time.timeScale = 1f;
                    if (!ChapterSceneFlow.Load("01_MainMenu"))
                        UnityEngine.SceneManagement.SceneManager.LoadScene("01_MainMenu");
                },
                openTutorial);
        }
        void SetModal(GameState state)
        {
            if (!IsModal)
            {
                controlStates = modalControls.Select(c => c != null && c.enabled).ToArray();
                for (int i = 0; i < modalControls.Length; i++) if (modalControls[i] != null) modalControls[i].enabled = false;
            }
            IsModal = true;
            talkQueued = interactQueued = false;
            Time.timeScale = state == GameState.Paused ? 0f : 1f;
            GameStateManager.Instance.SetState(state);
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        }
        void CloseModal()
        {
            if (IsDayTwo) BullyingGame.Audio.StoryMusic.SetTheme(BullyingGame.Audio.StoryMusic.Theme.None);
            dayTwo?.EndShot();
            view.HideModal(); IsModal = false; dismissedFrame = Time.frameCount;
            Time.timeScale = 1f;
            GameStateManager.Instance.SetState(GameState.Playing);
            if (controlStates != null) for (int i = 0; i < modalControls.Length; i++) if (modalControls[i] != null) modalControls[i].enabled = controlStates[i];
            Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
        }
        public void Save()
        {
            if (Progress == null || player == null || QuestManager.Instance == null) return;
            dayTwo?.CaptureBima(Progress);
            Progress.quests = QuestManager.Instance.CaptureProgress(); Progress.position = player.transform.position; Progress.hasPosition = true;
            SaveFailed = !WriteCheckpoint(Progress);
        }
        bool WriteCheckpoint(LevelOneSaveData progress) => dayTwo != null && dayTwo.HasLibraryRoute
            ? LevelOneCheckpoint.WriteLibraryTrial(progress)
            : LevelOneCheckpoint.Write(progress);
        void OnApplicationQuit() { if (Ready) Save(); }
        void OnApplicationPause(bool pause) { if (pause && Ready) Save(); }
        void OnDestroy()
        {
            gamepadJournal.Dispose();
            gamepadCancel.Dispose();
            gamepadScroll.Dispose();
        }
        void OnDisable()
        {
            dayTwo?.EndShot();
            if (promptDevice != null)
            {
                promptDevice.Changed -= RefreshPrompts;
                promptDevice.Dispose();
                promptDevice = null;
            }
            if (input != null)
            {
                input.Movement.Disable();
                input.Dispose();
                input = null;
            }
            journalAction.Disable(); cardOne.Disable(); cardTwo.Disable(); cardThree.Disable();
            gamepadJournal.Disable(); gamepadCancel.Disable(); gamepadScroll.Disable();
        }
    }
}
