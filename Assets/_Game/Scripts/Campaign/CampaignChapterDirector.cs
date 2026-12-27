using System;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.EventSystems;
using BullyingGame.Core;
using BullyingGame.LevelOne;
using BullyingGame.Quest;
using BullyingGame.UI;

namespace BullyingGame.Campaign
{
    [DefaultExecutionOrder(300)]
    [RequireComponent(typeof(LevelOneView), typeof(CampaignChallenges), typeof(CampaignCinematic))]
    public sealed class CampaignChapterDirector : MonoBehaviour
    {
        [SerializeField] private CampaignChapterData content;
        [SerializeField] private GameObject player;
        [SerializeField] private Transform[] points;
        [SerializeField] private Behaviour[] modalControls;
        [SerializeField] private CampaignEvade evade;
        [SerializeField] private CampaignWorldState world;
        [Header("Pembuka perpustakaan")]
        [SerializeField] private Transform classroomRadit;
        [SerializeField] private Transform[] glassesSearchSites = Array.Empty<Transform>();
        Transform searchTarget;
        [SerializeField] private Transform classroomMemet;
        [SerializeField] private RuntimeAnimatorController raditLocomotion;
        [SerializeField] private UnityEngine.Playables.PlayableDirector libraryArrivalTimeline;
        private bool raditArrived;
        [Header("Quest Kata - perpustakaan")]
        [SerializeField] private UnityEngine.Playables.PlayableDirector failureTimeline;
        [SerializeField] private Transform walkoutTarget;
        [SerializeField] private UnityEngine.Events.UnityEvent onEncounterOpened, onAnswerCorrect, onAnswerWrong, onWalkout;
        CampaignProgress data;
        CampaignChapterProgress progress;
        LevelOneView view;
        CampaignChallenges challenges;
        GameInputActions input;
        ActiveInputDeviceTracker device;
        readonly InputAction journal = new InputAction("Journal", InputActionType.Button);
        readonly InputAction back = new InputAction("Back", InputActionType.Button);
        readonly InputAction scroll = new InputAction("Scroll Journal", InputActionType.Value, "<Gamepad>/rightStick/y");
        bool[] controlStates;
        bool modal, loading, unreadable, prepared, freeEpilogue;
        bool saveFailed;
        GameOverUIController cachedGameOverUI;
        Transform markedPoint;
        string chapterHeading;
        int dismissedFrame;
        string interactLabel, pauseLabel, journalLabel, dodgeLabel;
        EpiloguePerformance epilogue;

        public CampaignChapterData Content => content;
        public CampaignProgress Data => data;
        public CampaignChapterProgress Progress => progress;
        public CampaignStep Step => Ready && progress.step < content.steps.Length ? content.steps[progress.step] : null;
        public Transform Target => searchTarget != null ? searchTarget : Step != null ? points[progress.step] : null;
        public bool Ready { get; private set; }
        public bool IsModal => modal;
        public bool Complete => Ready && Step == null;
        public GameObject Player => player;

        void Awake()
        {
            view = GetComponent<LevelOneView>();
            epilogue = GetComponent<EpiloguePerformance>();
            if (content != null && (content.chapter == 2 || content.chapter == 5)) view.UseTutorialDialogue();
            challenges = GetComponent<CampaignChallenges>();
            BootstrapLauncher.EnsurePersistentSystems();
            if (QuestManager.Instance == null) new GameObject("QuestManager").AddComponent<QuestManager>();
            journal.AddBinding("<Keyboard>/tab");
            journal.AddBinding("<Gamepad>/select");
            back.AddBinding("<Keyboard>/escape");
            back.AddBinding("<Gamepad>/buttonEast");
        }
        void OnEnable()
        {
            input = new GameInputActions();
            input.Movement.Interact.Enable();
            input.Movement.Pause.Enable();
            journal.Enable(); back.Enable(); scroll.Enable();
            device = new ActiveInputDeviceTracker();
            device.Changed += RefreshPrompts;
        }
        void Start()
        {
            data = CampaignCheckpoint.Load();
            unreadable = CampaignCheckpoint.LastError != null;
            progress = CampaignCheckpoint.Chapter(data, content.chapter);
            if (!string.IsNullOrEmpty(progress.stepId))
            {
                int index = Array.FindIndex(content.steps, step => step.id == progress.stepId);
                if (index >= 0) progress.step = index;
                else if (content.chapter == 2 && progress.stepId.StartsWith("L02-Q02-"))
                {
                    progress.step = 0;
                    progress.question = progress.failures = 0;
                    progress.actionPresented = progress.hasPosition = false;
                }
            }
            // An interrupted final screen can leave a terminal index without a completed story.
            if (content.chapter == 5 && !data.complete && progress.step >= content.steps.Length)
            {
                CampaignCheckpoint.BeginChapter(data, 5);
                progress = CampaignCheckpoint.Chapter(data, 5);
            }
            progress.step = Mathf.Clamp(progress.step, 0, content.steps.Length);
            var quests = content.steps.Select(step => step.quest).ToArray();
            QuestManager.Instance.RestoreProgress(null, quests);
            for (int i = 0; i < progress.step; i++)
            {
                QuestManager.Instance.MakeQuestAvailable(quests[i]);
                QuestManager.Instance.TryStartQuest(quests[i]);
                QuestManager.Instance.UpdateObjective(quests[i], content.steps[i].id);
            }
            world?.Initialize();
            if (classroomRadit != null)
            {
                var previousRadit = transform.Find("Characters/Radit");
                if (previousRadit != null)
                {
                    var grip = previousRadit.Find("Glasses");
                    var animator = classroomRadit.GetComponentInChildren<Animator>();
                    if (grip != null && animator != null && animator.isHuman)
                        grip.SetParent(animator.GetBoneTransform(HumanBodyBones.Head), false);
                    previousRadit.gameObject.SetActive(false);
                }
            }
            view.EnableQuestDirection(player.transform, 1.5f, includeMap: classroomRadit != null || epilogue);
            if (epilogue) view.ConfigureEpilogue(epilogue);
            data.activeChapter = content.chapter;
            data.unlockedChapter = Mathf.Max(data.unlockedChapter, content.chapter);
            var spawn = content.spawn;
            if (progress.hasPosition && NavMesh.SamplePosition(progress.position, out var savedPoint, 2f, NavMesh.AllAreas))
            {
                var path = new NavMeshPath();
                if (NavMesh.CalculatePath(spawn, savedPoint.position, NavMesh.AllAreas, path) &&
                    path.status == NavMeshPathStatus.PathComplete)
                    spawn = savedPoint.position;
            }
            Teleport(spawn);
            Ready = true;
            freeEpilogue = content.chapter == 5 && data.complete && Complete;
            ActivateStep();
            RefreshPrompts();
            GameStateManager.Instance.SetState(GameState.Playing);
            Save();
        }
        void Update()
        {
            if (!Ready || loading || ChapterClosingTransition.IsOpening ||
                StoryOverlay.Current != null || StoryOverlay.DismissedFrame == Time.frameCount) return;
            bool cutscene = Cinematics.CutsceneControls.Active != null;
            if (cutscene && GameStateManager.Instance.CurrentState == GameState.Paused) return;
            if (modal)
            {
                if (view.IsQuestKataOpen && input.Movement.Pause.WasPressedThisFrame())
                {
                    if (GameStateManager.Instance.CurrentState == GameState.Paused) view.CancelModal();
                    else PauseWordPuzzle();
                    return;
                }
                if (StoryInput.TalkPressed) { view.AdvanceDialogue(); return; }
                if ((!view.HasDialoguePages && back.WasPressedThisFrame()) || (!cutscene && input.Movement.Pause.WasPressedThisFrame())) view.CancelModal();
                view.ScrollJournal(scroll.ReadValue<float>() * Time.unscaledDeltaTime);
                return;
            }
            if (dismissedFrame == Time.frameCount) return;
            if (cachedGameOverUI == null) cachedGameOverUI = FindFirstObjectByType<GameOverUIController>(FindObjectsInactive.Include);
            if (cachedGameOverUI != null && cachedGameOverUI.IsShowing) return;
            if (input.Movement.Pause.WasPressedThisFrame()) { Pause(); return; }
            if (journal.WasPressedThisFrame()) { Journal(); return; }
            if (Complete)
            {
                if (!freeEpilogue) ChapterResult();
                else
                {
                    GreetFriend(true);
                }
                return;
            }
            string objective = evade != null && evade.Running ? evade.Instruction(dodgeLabel) : Step.objective;
            if (SearchingLibrary)
            {
                SelectSearchSite();
                objective = $"Cari kacamata Radit di perpustakaan ({SitesChecked()}/4).";
            }
            bool near = CanUse();
            if (Target != null && Target != markedPoint)
            {
                markedPoint = Target;
                GroundMarker.SetTarget(Target.position);
                Minimap.SetMissionTarget(Target.position);
            }
            if (!near && Step.id == "L05-Q07" && GreetFriend(false)) return;
            bool escort = Step.kind == CampaignTaskKind.LibraryEscort;
            bool talk = Step.kind is CampaignTaskKind.Talk or CampaignTaskKind.Choice ||
                (Step.kind == CampaignTaskKind.Cinematic && Step.id != "L05-Q07");
            string key = talk ? StoryInput.TalkKey : interactLabel;
            view.RefreshCampaign(chapterHeading, objective,
                near && !escort && !(evade != null && evade.Running) ? "[" + key + "] " + Step.title : "",
                saveFailed ? "Progres belum tersimpan. Buka menu jeda untuk mencoba lagi." : "",
                false, player.transform, Target);
            if (near && (escort || (talk ? StoryInput.TalkPressed : input.Movement.Interact.WasPressedThisFrame())) && !(evade != null && evade.Running)) Use();
        }
        bool GreetFriend(bool freeWalk)
        {
            var friend = epilogue ? epilogue.NearestFriend() : null;
            if (!friend && !freeWalk) return false;
            view.RefreshCampaign(content.title, freeWalk ? "Jelajahi sekolah. Buka jeda untuk kembali ke menu utama." : Step.objective,
                friend ? $"[{StoryInput.TalkKey}] Sapa {friend.name}" : "", "", false, player.transform, Target);
            if (friend && StoryInput.TalkPressed)
            {
                SetModal(GameState.Dialogue);
                view.ShowLines(new[] { EpilogueLine(friend.name) }, CloseModal);
            }
            return true;
        }

        static string EpilogueLine(string actor)
        {
            switch (actor)
            {
                case "Bima": return "Bima: Aku lebih tenang sekarang. Kalau ada masalah, aku tahu siapa yang bisa dimintai bantuan.";
                case "Radit": return "Radit: Aku mau baca di perpustakaan. Sekarang aku nggak khawatir kacamataku diambil.";
                case "Sikka": return "Sikka: Aku mau lanjut desain dengan caraku sendiri. Makasih sudah menghargai pilihanku.";
                case "Memet": return "Memet: Aku masih menjalani pendampingan. Aku harus membuktikan perubahan lewat tindakan.";
                case "Raka": return "Raka: Aku berhenti ikut mengejek. Kalau ada yang kesulitan, aku akan cari bantuan.";
                default: return actor + ": Kita jaga suasana kelas yang nyaman bersama-sama, ya.";
            }
        }

        public bool CanUse()
        {
            if (Step == null || modal || loading || GameStateManager.Instance.CurrentState != GameState.Playing) return false;
            if (Vector3.Distance(player.transform.position, Target.position) > 2.8f) return false;
            if (Step.kind == CampaignTaskKind.LibraryEscort) return raditArrived;
            Vector3 from = player.transform.position + Vector3.up;
            Vector3 to = Target.position + Vector3.up;
            return !Physics.RaycastAll(from, (to - from).normalized, Vector3.Distance(from, to), ~0,
                    QueryTriggerInteraction.Ignore)
                .Any(hit => !hit.transform.IsChildOf(player.transform) && hit.transform != player.transform &&
                    !hit.transform.IsChildOf(Target) && !(hit.collider is CapsuleCollider) && !(hit.collider is CharacterController));
        }

        public void Use()
        {
            if (!CanUse()) return;
            int index = progress.step;
            SetModal(GameState.Dialogue);
            if (Step.kind == CampaignTaskKind.LibraryEscort)
            {
                StartCoroutine(LibraryArrival(index));
                return;
            }
            if (Step.kind == CampaignTaskKind.DialogueEncounter)
            {
                if (SearchingLibrary)
                {
                    int site = Array.IndexOf(glassesSearchSites, searchTarget);
                    progress.librarySitesMask |= 1 << site;
                    int count = SitesChecked();
                    if (count < 4)
                    {
                        Save();
                        string clue = count == 1 ? "Di sini cuma ada buku. Aku cek tempat lain."
                            : count == 2 ? "Itu penjepit kertas. Belum ketemu juga." : "Masih ada satu tempat yang belum kuperiksa.";
                        view.ShowLines(new[] { "Aji: " + clue }, CloseModal);
                        return;
                    }
                    progress.glassesSite = site;
                    Save();
                    RevealGlasses();
                }
                var speaker = transform.Find("Characters/" + Step.actor);
                if (speaker != null)
                {
                    if (searchTarget != null) PlaceActor(speaker, searchTarget);
                    speaker.gameObject.SetActive(true);
                }
                onEncounterOpened?.Invoke();
            }
            Action run = () =>
            {
                if (!modal || progress.step != index) return;
                view.ShowLines(Step.lines, () => RunTask(index));
            };
            if (Step.actionCard && !progress.actionPresented)
            {
                view.ShowActionCard(Step.objective, () =>
                {
                    progress.actionPresented = true;
                    Save();
                    run();
                });
            }
            else run();
        }
        void RunTask(int index)
        {
            if (Step == null || progress.step != index || !modal) return;
            if (Step.kind == CampaignTaskKind.DialogueEncounter)
            {
                view.ShowQuestIntro(null, "Pilih ucapan Aji untuk membantu Radit mengambil kembali kacamatanya.",
                    () => EncounterQuestion(index, 0, 3), chooseResponse: true);
                return;
            }
            if (Step.words != null)
            {
                view.ShowDayTwoPuzzle(Step.words, progress.wordProgress, () => After(index), CloseModal, () => Save());
                return;
            }
            if (!string.IsNullOrEmpty(Step.scenePath))
            {
                GameStateManager.Instance.SetState(GameState.Cinematic);
                StartCoroutine(GetComponent<CampaignCinematic>().Play(Step.scenePath, Step.afterLines, view, success =>
                {
                    if (progress.step != index) return;
                    if (success) Commit(index);
                    else view.ShowOptions("Adegan gagal dimuat", "Progres berada sebelum adegan. Coba lagi.",
                        new[] { "Coba lagi", "Kembali" }, option => { if (option == 0) RunTask(index); else CloseModal(); }, CloseModal);
                }));
                return;
            }
            if (Step.kind == CampaignTaskKind.Evade)
            {
                view.ShowOptions("Menuju tempat aman", "Jaga jarak dari Memet. Tiga ancaman ditandai sebelum terjadi. " +
                    "Dua peringatan mengulang latihan. [" + dodgeLabel + "] Menghindar.",
                    new[] { "Mulai", "Mode mudah", "Kembali" }, option =>
                    {
                        if (option == 2) { CloseModal(); return; }
                        CloseModal();
                        evade.Begin(option == 1, success =>
                        {
                            SetModal(GameState.Dialogue);
                            if (success) After(index);
                            else
                            {
                                var gameOver = FindFirstObjectByType<GameOverUIController>(FindObjectsInactive.Include);
                                if (gameOver != null && gameOver.TryShow(
                                    QuestFailureType.Action,
                                    QuestFailureReason.Caught,
                                    () => { RunTask(index); return true; },
                                    "Kamu belum berhasil menghindari ancaman. Coba lagi dan cari tempat aman.",
                                    () => view?.HideModal()))
                                {
                                    return;
                                }
                                view.ShowLines(new[] { "Kembali ke awal jalur. Perhatikan tanda ancaman dan cari bantuan orang dewasa." },
                                    () => RunTask(index));
                            }
                        });
                    }, CloseModal);
                return;
            }
            if (Step.kind == CampaignTaskKind.Order || Step.questions?.Length > 0)
            {
                challenges.Open(Step, progress, () => After(index), () => Save(), CloseModal);
                return;
            }
            After(index);
        }
        void EncounterQuestion(int index, int round, int lives)
        {
            var question = Step.questions[round];
            view.ShowOptions($"Quest Kata   •   Nyawa {lives}/3", question.text, question.options, choice =>
            {
                if (choice == question.answer)
                {
                    onAnswerCorrect?.Invoke();
                    if (round + 1 < Step.questions.Length) EncounterQuestion(index, round + 1, lives);
                    else view.ShowLines(Step.afterLines, () => StartCoroutine(Walkout(index)));
                    return;
                }
                onAnswerWrong?.Invoke();
                if (lives == 1) StartCoroutine(EncounterFailure(index, question.feedback));
                else view.ShowLines(new[] { question.feedback }, () => EncounterQuestion(index, round, lives - 1));
            });
        }

        System.Collections.IEnumerator EncounterFailure(int index, string reason)
        {
            view.HideModal();
            if (failureTimeline != null && failureTimeline.playableAsset != null)
            {
                GameStateManager.Instance.SetState(GameState.Cinematic);
                failureTimeline.time = 0;
                failureTimeline.Play();
                yield return null;
                while (failureTimeline.state == UnityEngine.Playables.PlayState.Playing) yield return null;
                GameStateManager.Instance.SetState(GameState.Dialogue);
            }
            var gameOver = FindFirstObjectByType<GameOverUIController>(FindObjectsInactive.Include);
            if (gameOver != null && gameOver.TryShow(
                QuestFailureType.Word,
                QuestFailureReason.AttemptsExhausted,
                () =>
                {
                    view.ShowLines(Step.lines, () => EncounterQuestion(index, 0, 3));
                    return true;
                },
                reason,
                () => view?.HideModal()))
            {
                yield break;
            }
            view.ShowLines(new[] { "Quest Kata gagal. " + reason, "Coba lagi dari awal percakapan." },
                () => view.ShowLines(Step.lines, () => EncounterQuestion(index, 0, 3)));
        }

        System.Collections.IEnumerator Walkout(int index)
        {
            view.HideModal();
            onWalkout?.Invoke();
            var actor = transform.Find("Characters/" + Step.actor);
            if (actor != null)
            {
                var destination = walkoutTarget != null ? walkoutTarget.position : actor.position - actor.forward * 3f;
                if (NavMesh.SamplePosition(actor.position, out var start, 1f, NavMesh.AllAreas) &&
                    NavMesh.SamplePosition(destination, out var end, 2f, NavMesh.AllAreas))
                {
                    var path = new NavMeshPath();
                    if (NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, path))
                        foreach (var corner in path.corners)
                            while (Vector3.Distance(actor.position, corner) > .05f)
                            {
                                var direction = Vector3.ProjectOnPlane(corner - actor.position, Vector3.up);
                                if (direction.sqrMagnitude > .001f) actor.rotation = Quaternion.LookRotation(direction);
                                actor.position = Vector3.MoveTowards(actor.position, corner, 2f * Time.unscaledDeltaTime);
                                yield return null;
                            }
                }
            }
            Commit(index);
        }

        void After(int index)
        {
            if (progress.step != index || !modal) return;
            if (!string.IsNullOrEmpty(Step.choiceKey))
            {
                if (Step.choiceKey == "exhibit") data.exhibitChoice = new[] { "PRIVATE", "LIMITED", "SHOW" }[progress.question];
                if (Step.choiceKey == "report") data.reportChoice = new[] { "DIRECT", "MESSAGE", "ACCOMPANY" }[progress.question];
            }
            string[] lines = Step.afterLines ?? Array.Empty<string>();
            if (Step.choiceKey == "exhibit")
            {
                if (data.exhibitChoice == "SHOW") world?.ShowExhibit();
                if (data.exhibitChoice == "PRIVATE")
                    lines = new[] { "Sikka: Hari ini mau kusimpan dulu, Ji.", "Aji: Oke. Aku bantu bereskan mejanya, ya." };
                else if (data.exhibitChoice == "LIMITED")
                    lines = new[] { "Sikka: Aku mau tunjukkan ke Laura dulu. Aku sendiri yang ajak dia lihat.",
                        "Aji: Oke, Sik. Papannya kita pakai buat yang lain." };
                else if (lines.Length == 0)
                    lines = new[] { "Sikka: Yang ini boleh dipajang. Aku mau ikut pilih tempatnya." };
            }
            if (data.reportChoice != "DIRECT" && data.reportChoice != "UNSET" && content.chapter == 3 &&
                Step.id.EndsWith("Q06"))
                lines = data.reportChoice == "MESSAGE"
                    ? new[] { "Aji: Bu, Sikka menitipkan pesan pendek ini. Dia ingin Ibu membacanya sendiri.",
                        "Bu Ratna: Ibu baca secara pribadi. Terima kasih sudah menyampaikannya." }
                    : new[] { "Aji: Bu, Sikka ingin ditemani dulu. Dia belum siap bertemu hari ini.",
                        "Bu Ratna: Baik. Bilang ke Sikka, dia boleh memilih waktu kalau sudah siap." };
            view.ShowLines(lines, () => Commit(index));
        }
        void Commit(int index)
        {
            if (progress.step != index || !modal) return;
            string id = Step.id;
            if (!data.completedStepIds.Contains(id)) data.completedStepIds = data.completedStepIds.Concat(new[] { id }).ToArray();
            CampaignCheckpoint.AddJournal(data, Step.insight);
            QuestManager.Instance.UpdateObjective(Step.quest, id);
            progress.step++;
            progress.stepId = progress.step < content.steps.Length ? content.steps[progress.step].id : "";
            progress.question = 0;
            progress.failures = 0;
            progress.selectedOrder = Array.Empty<string>();
            progress.orderBank = Array.Empty<string>();
            progress.actionPresented = false;
            progress.wordProgress = new LevelOneSaveData();
            prepared = false;
            Save();
            ActivateStep();
            CloseModal();
        }
        void ActivateStep()
        {
            searchTarget = null;
            world?.Apply(data);
            if (Step == null) return;
            if (SearchingLibrary) SelectSearchSite();
            else if ((Step.kind == CampaignTaskKind.DialogueEncounter || Step.id == "L02-Q03-glasses")
                && progress.librarySitesMask == 15 && progress.glassesSite >= 0 && progress.glassesSite < glassesSearchSites.Length)
            {
                searchTarget = glassesSearchSites[progress.glassesSite];
                RevealGlasses();
            }
            if (classroomMemet != null && !Step.id.StartsWith("L02-intro-"))
                PrepareMemet();
            chapterHeading = content.title + "   ·   " + (progress.step + 1) + "/" + content.steps.Length;
            var cast = transform.Find("Characters");
            var actor = cast != null ? cast.Find(Step.actor ?? "") : null;
            if (classroomRadit != null && Step.actor == "Radit") actor = classroomRadit;
            if (Step.kind == CampaignTaskKind.LibraryEscort) StartCoroutine(EscortRadit());
            if (actor != null && !epilogue && Step.kind != CampaignTaskKind.Evade)
            {
                PlaceActor(actor, Target);
                if (Step.kind == CampaignTaskKind.DialogueEncounter) actor.gameObject.SetActive(false);
            }
            QuestManager.Instance.MakeQuestAvailable(Step.quest);
            QuestManager.Instance.TryStartQuest(Step.quest);
        }

        bool SearchingLibrary => Step?.id == "L02-Q03" && glassesSearchSites.Length == 4 && progress.librarySitesMask != 15;

        int SitesChecked()
        {
            int count = 0;
            for (int i = 0; i < 4; i++)
                if ((progress.librarySitesMask & (1 << i)) != 0) count++;
            return count;
        }

        void SelectSearchSite()
        {
            float nearest = float.PositiveInfinity;
            for (int i = 0; i < glassesSearchSites.Length; i++)
            {
                if ((progress.librarySitesMask & (1 << i)) != 0) continue;
                float distance = (glassesSearchSites[i].position - player.transform.position).sqrMagnitude;
                if (distance >= nearest) continue;
                nearest = distance;
                searchTarget = glassesSearchSites[i];
            }
        }

        void RevealGlasses()
        {
            world?.RevealGlasses(searchTarget.position + Vector3.up * .12f);
        }

        void PlaceActor(Transform actor, Transform target)
        {
            Vector3 stand = target.position;
            for (int i = 0; i < 8; i++)
            {
                var offset = Quaternion.Euler(0, i * 45, 0) * Vector3.right * 1.3f;
                if (!NavMesh.SamplePosition(target.position + offset, out var hit, .8f, NavMesh.AllAreas) ||
                    NavMesh.Raycast(target.position, hit.position, out _, NavMesh.AllAreas)) continue;
                // Several epilogue conversations share the same classroom doorway.
                if (content.chapter == 5 && actor.parent != null && actor.parent.Cast<Transform>().Any(other =>
                    other != actor && other.gameObject.activeInHierarchy &&
                    (other.position - hit.position).sqrMagnitude < .85f * .85f)) continue;
                stand = hit.position;
                break;
            }
            actor.position = stand;
            Vector3 facing = Vector3.ProjectOnPlane(target.position - stand, Vector3.up);
            if (facing.sqrMagnitude > .01f) actor.rotation = Quaternion.LookRotation(facing);
        }

        System.Collections.IEnumerator EscortRadit()
        {
            raditArrived = false;
            var animator = classroomRadit.GetComponentInChildren<Animator>();
            var previous = animator != null ? animator.runtimeAnimatorController : null;
            var rootMotion = animator != null && animator.applyRootMotion;
            var path = new NavMeshPath();
            while (!NavMesh.SamplePosition(classroomRadit.position, out var start, 3f, NavMesh.AllAreas) ||
                   !NavMesh.SamplePosition(Target.position, out var end, 3f, NavMesh.AllAreas) ||
                   !NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, path) ||
                   path.status != NavMeshPathStatus.PathComplete)
                yield return new WaitForSeconds(1f);

            if (animator != null && raditLocomotion != null)
            {
                animator.runtimeAnimatorController = raditLocomotion;
                animator.applyRootMotion = false;
                animator.SetBool("Grounded", true);
            }
            foreach (var corner in path.corners)
                while (Vector3.Distance(classroomRadit.position, corner) > .05f)
                {
                    if (animator != null && raditLocomotion != null) animator.SetFloat("Speed", modal ? 0 : .65f);
                    if (!modal)
                    {
                        var direction = Vector3.ProjectOnPlane(corner - classroomRadit.position, Vector3.up);
                        if (direction.sqrMagnitude > .001f)
                            classroomRadit.rotation = Quaternion.RotateTowards(classroomRadit.rotation, Quaternion.LookRotation(direction), 480 * Time.deltaTime);
                        classroomRadit.position = Vector3.MoveTowards(classroomRadit.position, corner, 2.5f * Time.deltaTime);
                    }
                    yield return null;
                }
            if (animator != null && raditLocomotion != null)
            {
                animator.runtimeAnimatorController = previous;
                animator.applyRootMotion = rootMotion;
            }
            raditArrived = true;
        }

        System.Collections.IEnumerator LibraryArrival(int index)
        {
            GameStateManager.Instance.SetState(GameState.Cinematic);
            var memet = PrepareMemet();
            if (memet != null)
            {
                memet.gameObject.SetActive(true);
                memet.position = classroomRadit.position + classroomRadit.right * 1.3f;
                memet.LookAt(classroomRadit.position);
            }
            if (libraryArrivalTimeline != null && libraryArrivalTimeline.playableAsset != null)
            {
                libraryArrivalTimeline.time = 0;
                libraryArrivalTimeline.Play();
                yield return null;
                while (libraryArrivalTimeline.state == UnityEngine.Playables.PlayState.Playing) yield return null;
            }
            else
            {
                bool finished = false;
                view.ShowCinematicLines(new[] { "Memet: Dit, rangkumin bukuku sekalian, ya.",
                    "Radit: Aku masih harus ngerjain tugasku sendiri, Met.",
                    "Memet: Kacamatamu aku pegang dulu. Nanti balik kalau tugasku selesai." }, () => finished = true);
                while (!finished) yield return null;
            }
            if (memet != null) memet.gameObject.SetActive(false);
            Commit(index);
        }

        Transform PrepareMemet()
        {
            var actor = transform.Find("Characters/Memet");
            if (actor != null && classroomMemet != null && classroomMemet.parent != actor)
            {
                foreach (Transform placeholder in actor) placeholder.gameObject.SetActive(false);
                classroomMemet.SetParent(actor, true);
                classroomMemet.localPosition = Vector3.zero;
                classroomMemet.localRotation = Quaternion.identity;
                classroomMemet.gameObject.SetActive(true);
            }
            return actor;
        }
        bool Save()
        {
            if (data == null || unreadable) return false;
            progress.position = player.transform.position;
            progress.hasPosition = true;
            progress.stepId = Step?.id ?? "";
            saveFailed = !CampaignCheckpoint.Write(data);
            return !saveFailed;
        }
        void SetModal(GameState state)
        {
            if (!modal)
            {
                controlStates = modalControls.Select(control => control != null && control.enabled).ToArray();
                for (int i = 0; i < modalControls.Length; i++)
                    if (modalControls[i] != null) modalControls[i].enabled = false;
            }
            modal = true;
            view.SetGameplayVisible(false);
            markedPoint = null;
            GroundMarker.ClearTarget(); Minimap.ClearMissionTarget();
            GameStateManager.Instance.SetState(state);
            if (state == GameState.Paused) Time.timeScale = 0f;
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        }
        void CloseModal()
        {
            view.HideModal();
            modal = false;
            dismissedFrame = Time.frameCount;
            if (GameStateManager.Instance.CurrentState == GameState.Paused) Time.timeScale = 1f;
            GameStateManager.Instance.SetState(GameState.Playing);
            if (controlStates != null)
                for (int i = 0; i < modalControls.Length; i++)
                    if (modalControls[i] != null) modalControls[i].enabled = controlStates[i];
            Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
        }
        void ConfirmChapterRestart(Action cancel)
        {
            view.ConfirmRestart(() =>
            {
                if (ChapterSceneFlow.StartChapter(gameObject.scene.name)) loading = true;
                else SaveError(cancel);
            }, cancel, "Misi di bagian ini akan dimulai dari awal. Bagian lain tetap terbuka.");
        }
        void Pause()
        {
            SetModal(GameState.Paused);
            void LeaveFor(string scene)
            {
                if (!Save()) { SaveError(Pause); return; }
                if (ChapterSceneFlow.Load(scene)) { loading = true; return; }
                Pause();
            }
            view.ShowPause(CloseModal, () => { if (Save()) CloseModal(); else SaveError(Pause); },
                () => ConfirmChapterRestart(Pause),
                () => LeaveFor("01_MainMenu"));
        }
        void Journal()
        {
            SetModal(GameState.Paused);
            string current = Step == null ? content.reflection : "Tujuan sekarang\n" + Step.objective;
            view.ShowJournal(current + "\n\n" + string.Join("\n\n", data.journal.Reverse()), CloseModal);
        }
        void PauseWordPuzzle()
        {
            var states = GameStateManager.Instance;
            GameState previous = states.CurrentState;
            float previousTimeScale = Time.timeScale;
            states.SetState(GameState.Paused);
            Time.timeScale = 0f;
            view.SetQuestKataPaused(true);
            void Resume()
            {
                view.HideModalPreserveQuestKata();
                Time.timeScale = previousTimeScale;
                states.SetState(previous);
                view.SetQuestKataPaused(false);
            }
            void LeaveFor(string scene)
            {
                if (Save() && ChapterSceneFlow.Load(scene)) loading = true;
            }
            view.ShowPauseOverQuestKata(Resume, () => { if (Save()) Resume(); },
                () => ConfirmChapterRestart(Resume), () => LeaveFor("01_MainMenu"));
        }
        void SaveError(Action retry) => view.ShowOptions("Progres belum tersimpan", CampaignCheckpoint.LastError ??
            "Coba simpan kembali.", new[] { "Coba lagi" }, _ => retry());
        void ChapterResult()
        {
            if (prepared) return;
            prepared = true;
            SetModal(GameState.Result);
            CampaignCheckpoint.AddJournal(data, content.reflection);
            bool end = content.chapter == 5;
            int next = Mathf.Min(5, content.chapter + 1);
            string destination = end ? "01_MainMenu" : content.nextScene;
            bool saveFailed = false;
            bool SaveResult()
            {
                data.activeChapter = next;
                data.unlockedChapter = Mathf.Max(data.unlockedChapter, next);
                data.complete = end;
                saveFailed = !Save();
                return !saveFailed;
            }
            ChapterClosingTransition.Play(end ? "UNSEEN SIDE — TAMAT" : content.title + " selesai", () =>
            {
                if (!ChapterSceneFlow.CanLoad(destination) || !SaveResult()) return false;
                loading = ChapterSceneFlow.Load(destination);
                if (loading) view.HideModal();
                return loading;
            }, () =>
            {
                prepared = false;
                if (saveFailed) SaveError(ChapterResult);
                else view.ShowOptions("Perpindahan tertunda", "Chapter berikutnya belum bisa dibuka.",
                    new[] { "Coba lagi" }, _ => ChapterResult());
            }, content.reflection, SaveResult, last: end);
        }
        void RefreshPrompts()
        {
            if (device == null) return;
            string Label(InputAction action) => InputPromptResolver.Label(action, device.Device);
            interactLabel = Label(input.Movement.Interact);
            pauseLabel = Label(input.Movement.Pause);
            journalLabel = Label(journal);
            dodgeLabel = evade != null ? Label(evade.Dodge) : "";
            var ui = EventSystem.current?.GetComponent<InputSystemUIInputModule>();
            view.SetControlPrompts("[" + Label(input.Movement.Move) + "] Gerak",
                "[" + Label(input.Movement.Look) + "] Kamera", "[" + Label(input.Movement.Sprint) + "] Lari",
                "[" + Label(input.Movement.Jump) + "] Lompat", device.Device is Gamepad ? $"[{interactLabel}] Objek   [{StoryInput.TalkKey}] Bicara" : "[" + interactLabel + "] Interaksi",
                "[" + journalLabel + "] Jurnal", "[" + pauseLabel + "] Jeda", Label(ui?.submit?.action));
        }
        void Teleport(Vector3 destination)
        {
            var cc = player.GetComponent<CharacterController>();
            cc.enabled = false; player.transform.position = destination; cc.enabled = true;
        }
        void OnApplicationQuit() { if (Ready && !loading) Save(); }
        void OnApplicationPause(bool paused) { if (paused && Ready && !loading) Save(); }
        void OnDisable()
        {
            device?.Dispose(); device = null;
            input?.Movement.Disable(); input?.Dispose(); input = null;
            journal.Disable(); back.Disable(); scroll.Disable();
        }
        void OnDestroy() { journal.Dispose(); back.Dispose(); scroll.Dispose(); }
    }
}
