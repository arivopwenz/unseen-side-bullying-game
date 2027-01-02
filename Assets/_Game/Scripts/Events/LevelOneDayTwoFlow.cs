using System.Collections;
using System.Linq;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using BullyingGame.UI;
using BullyingGame.UI.Transitions;
using BullyingGame.Interaction;

namespace BullyingGame.LevelOne
{
    public partial class LevelOneDayTwoFlow : MonoBehaviour
    {
        [Header("Day two route")]
        [SerializeField] private LevelOneDirector director;
        [SerializeField] private NavMeshAgent bima;
        [SerializeField] private Vector3[] libraryRoute;
        public bool HasLibraryRoute => libraryRoute?.Length > 0;
        private int libraryWaypoint;
        private int requestedLibraryWaypoint = -1;
        [Tooltip("Waktu untuk menjawab dua pertanyaan Memet tentang kacamata Radit.")]
        [SerializeField, Min(10f)] private float libraryChoiceSeconds = 75f;
        [Tooltip("Waktu menjawab tiap pertanyaan Memet saat mencari kacamata.")]
        [SerializeField, Min(5f)] private float librarySearchReplySeconds = 20f;
        [SerializeField] private Transform libraryMemet;
        [SerializeField] private Transform libraryEncounterPoint;
        [SerializeField] private PlayableDirector libraryEncounter;
        [SerializeField] private Animator timelineMemet;
        [SerializeField] private Transform libraryMemetMover;
        [Tooltip("Kamera depan Aji saat kaget mendengar Memet.")]
        [SerializeField] private CinemachineCamera ajiStartleCamera;
        [SerializeField] private AnimationClip ajiStartleClip;
        [Tooltip("Jalur lari Memet dari balik rak, relatif ke induk mover. Titik akhirnya Library Memet End Local.")]
        [SerializeField] private Vector3[] memetRushPath =
        {
            new(31.77f, .01f, -52.55f), new(31.79f, .01f, -51.95f), new(31.70f, .01f, -51.45f), new(31.35f, .01f, -51.12f),
            new(30.95f, .01f, -50.88f), new(30.37f, .01f, -50.60f), new(29.60f, .01f, -50.54f)
        };
        [SerializeField] private Vector3 libraryMemetEndLocal = new Vector3(28.6900005f, .00819456577f, -50.4900017f);
        [SerializeField] private CinemachineCamera libraryQuizCamera;
        private PrioritySettings libraryQuizPreviousPriority;
        private bool libraryQuizCameraActive;
        [SerializeField] private NavMeshAgent timelineMemetAgent;
        [SerializeField] private Animator libraryLaura;
        [SerializeField] private PlayableDirector libraryArrival, libraryFailure;
        [SerializeField] private LibrarySeating librarySeating;

        [Header("Kacamata dan akhir Chapter 2")]
        [SerializeField] private Transform libraryShelfGlasses;
        [SerializeField] private Transform libraryPickupPoint, libraryMemetExit, classroomMemetPoint;
        [SerializeField] private Vector3 libraryGlassesGripEuler;
        [SerializeField] private PlayableDirector libraryStudyCutscene, libraryClosingCutscene;
        [SerializeField] private Vector3 classroomMemetLocal = new Vector3(-8.85999966f, .00899999961f, -2.6500001f);
        [SerializeField] private float classroomMemetYaw = 86.424f;
        [SerializeField] private string libraryPartTwoScene;
        private Vector3 memetModelLocalPosition;
        private Quaternion memetModelLocalRotation;
        private bool loadingLibraryPartTwo;
        [SerializeField] private Transform[] librarySearchWaypoints;
        [SerializeField] private Vector3[] searchOffsets =
        {
            new Vector3(1.5f, 0, -1.5f), new Vector3(3.5f, 0, -3f),
            new Vector3(1.5f, 0, -5f), new Vector3(4.5f, 0, -6f)
        };
        Transform[] searchPoints;
        Transform libraryDestination;
        GameObject glasses;
        Transform libraryPickupTarget, classroomReturnTarget, classroomMemet;
        LibraryGlassesGrip glassesGrip;
        int libraryReturnWaypoint;
        bool libraryStudyFinished, libraryClassArrived, libraryChapterComplete;
        int inspectedLibrarySites, foundGlassesIndex = -1;
        bool libraryEncounterSeen;
        Vector3 libraryMemetEndPosition;
        Quaternion libraryMemetEndRotation;
        bool libraryStarted, awaitingLibraryEncounter, permissionGranted, holdingGlasses, libraryDone;
        Transform glassesLocation;
        internal bool LibraryActive => HasLibraryRoute && director.Step?.id == "incident";
        internal Transform LibraryTarget { get; private set; }
        internal bool LibraryConversation => libraryDone && libraryClassArrived;
        internal string LibraryPrompt
        {
            get
            {
                if (!libraryStarted || awaitingLibraryEncounter || libraryChapterComplete || LibraryTarget == null) return "";
                if (Patrolling) return InSearchRange() ? "Tahan 2 detik untuk periksa rak" : "";
                float range = permissionGranted && !holdingGlasses && !libraryDone ? 1.05f : 2f;
                if ((LibraryTarget.position - director.Player.transform.position).sqrMagnitude > range * range) return "";
                if (libraryDone) return libraryClassArrived ? "Bicara dengan Memet" : "";
                return holdingGlasses ? "Kembalikan kacamata" : permissionGranted ? "Ambil kacamata" : "Periksa rak buku";
            }
        }
        internal Transform LibraryGuide => bima.transform;
        internal string LibraryObjective => libraryChapterComplete ? "Chapter 02 \u2022 Bagian 1 selesai." :
            libraryClassArrived ? "Bicara dengan Memet di kelas." :
            libraryDone ? "Ikuti Radit ke kelas untuk menemui Memet." :
            holdingGlasses ? "Kembalikan kacamata ke Radit." : permissionGranted ? "Ambil kacamata Radit." :
            awaitingLibraryEncounter ? "Temui Memet di ujung lorong rak." :
            libraryStarted ? "Cari kacamata Radit. Hindari pandangan Memet." : "Ikuti Radit menuju perpustakaan.";
        [SerializeField] private Animator[] corridorStudents = new Animator[0];
        static readonly string[] Questions = {
            "Sahrul, kapan ejekan termasuk perundungan?",
            "Vivi, apa yang bisa dirasakan teman yang sering dirundung?",
            "Nando, kalau kita melihatnya, apa yang bisa kita lakukan?"
        };
        static readonly string[] Answers = {
            "Sahrul: Kalau seseorang terus mengejek teman yang sulit membela diri, itu perundungan. Misalnya, satu kelompok terus memanggil dia dengan julukan yang menyakitkan.",
            "Vivi: Dia bisa merasa takut masuk kelas atau sulit konsentrasi. Kadang dia diam karena takut diejek lagi. Kita bisa menemaninya dan mendengarkan ceritanya.",
            "Nando: Teman yang dirundung bisa takut masuk kelas. Kalau yang melihat ikut tertawa, teman lain bisa mengira ejekan itu wajar. Kita bisa menemani teman itu dan mengajaknya bicara dengan guru yang dia percaya."
        };
        [SerializeField] private Vector3 interviewWaitPoint = new Vector3(12.45f, .1f, 20.9f);
        private float escortSpeed;
        private bool reachedDoor;
        private CinemachineCamera conversationCamera;
        [SerializeField] private LevelOneGardenConversation gardenConversation;
        private BullyingGame.Prologue.PrologueDialogueShot currentShot;
        private Transform reportTeacher;
        private bool previousBimaRotationControl;

        internal void BeginShot(Transform actor, Transform other = null)
        {
            EndShot();
            if (actor == null || !actor.gameObject.activeInHierarchy) return;
            if (conversationCamera == null)
            {
                var rig = new GameObject("Level01 Dialogue Camera");
                rig.transform.SetParent(transform, false);
                conversationCamera = rig.AddComponent<CinemachineCamera>();
                conversationCamera.Priority = -1000;
                var lens = conversationCamera.Lens;
                lens.FieldOfView = 48f;
                conversationCamera.Lens = lens;
            }
            currentShot = actor.GetComponent<BullyingGame.Prologue.PrologueDialogueShot>();
            if (currentShot == null) currentShot = actor.gameObject.AddComponent<BullyingGame.Prologue.PrologueDialogueShot>();
            currentShot.EnterLevelShot(other != null ? other : director.Player.transform, conversationCamera,
                IsWaitingWithBima(actor) ? bima.transform : null);
        }

        internal void BeginStoryShot()
        {
            var teacher = director.Step.id == "report" ? GameObject.Find("IbuGuru_Kelas") : null;
            if (director.Step.id == "words")
            {
                if (gardenConversation != null)
                {
                    EndShot();
                    gardenConversation.BeginDialogue();
                }
                else BeginShot(incidentProps.Pursuer.transform);
                return;
            }
            BeginShot(teacher != null ? teacher.transform : bima.transform);
            if (teacher != null && bima != null)
            {
                reportTeacher = teacher.transform;
                previousBimaRotationControl = bima.updateRotation;
                bima.updateRotation = false;
                if (bima.isOnNavMesh) bima.isStopped = true;
                FaceReportTeacher();
            }
        }

        void LateUpdate()
        {
            if (inspecting) ReachForShelf();
            if (reportTeacher != null && bima != null) FaceReportTeacher();
        }

        private void FaceReportTeacher()
        {
            var heading = Vector3.ProjectOnPlane(reportTeacher.position - bima.transform.position, Vector3.up);
            if (heading.sqrMagnitude > .001f) bima.transform.rotation = Quaternion.LookRotation(heading);
        }

        internal void EndShot()
        {
            HideShelfCamera();
            if (!ReferenceEquals(reportTeacher, null))
            {
                if (bima != null) bima.updateRotation = previousBimaRotationControl;
                reportTeacher = null;
            }
            if (gardenConversation != null) gardenConversation.EndDialogue();
            if (libraryQuizCameraActive)
            {
                libraryQuizCamera.Priority = libraryQuizPreviousPriority;
                libraryQuizCameraActive = false;
            }
            if (currentShot != null) currentShot.Exit();
            currentShot = null;
        }

        [Header("Revisi Alur — Escort & Dynamic Companion Guidance")]
        [SerializeField] private bool requireCorridorInterviews = false;
        [SerializeField, Min(1f)] private float slowDownDistance = 6f;
        [SerializeField, Min(2f)] private float stopDistance = 10f;
        [SerializeField, Min(1f)] private float resumeDistance = 4f;
        [SerializeField, Min(0.2f)] private float wrongDirectionDelay = 1.5f;
        [SerializeField, Min(1f)] private float dialogueDuration = 3.5f;
        [SerializeField, Min(1f)] private float dialogueCooldown = 8f;
        [SerializeField, Min(2f)] private float reminderInterval = 10f;
        [SerializeField] private string[] guidanceLines = new[]
        {
            "Eh, Ji! Kantinnya lewat sini.",
            "Mau ke mana, Ji? Ayo, nanti keburu bel masuk.",
            "Aku tunggu di sini, ya."
        };
        [SerializeField] private string guidanceResumeLine = "Nah, ayo lanjut!";

        [Header("Revisi Alur — Search Area, Chase & SafeZone")]
        [SerializeField] private Transform bottleSearchAreaMarker;
        [SerializeField] private string bottleSearchLocation = "taman dekat pohon besar";
        public string BottleSearchLocation => bottleSearchLocation;
        [SerializeField] private Transform bottleGroundCheckpoint;
        [SerializeField] private Transform lunchCheckpoint;
        [SerializeField] private Transform safeZoneMarker;
        [SerializeField, Min(2f)] private float bottleRevealDistance = 8f;
        [SerializeField, Min(5f)] private float bottleHintDelay = 25f;
        [SerializeField, Min(1f)] private float chaseSpeedBeforeLunch = 3.8f;
        [SerializeField, Min(1f)] private float chaseSpeedAfterLunch = 4.8f;
        [SerializeField, Min(0.3f)] private float catchRadius = 0.85f;
        [SerializeField, Min(0f)] private float chaseStartGrace = 1.8f;

        bool InterviewPending => requireCorridorInterviews && corridorStudents.Length >= 3 && director.Progress.corridorInterviews < 2;
        public Animator InterviewStudent => director.Ready && director.Step?.id == "incident" &&
            reachedDoor && InterviewPending
            ? corridorStudents[director.Progress.corridorInterviews == 0 ? 0 : 2] : null;
        public string StudentName => director.Progress.corridorInterviews == 0 ? "Sahrul" : "Nando";
        public bool CanAsk => InterviewStudent != null &&
            Vector3.Distance(director.Player.transform.position, InterviewStudent.transform.position) <= 2.3f;
        public Transform PlayerTransform => director != null && director.Player != null ? director.Player.transform : null;
        public bool IsGuidingBackToBima => waitingForGuidance;
        public bool IsInSafeZone => activeSafeZones.Count > 0;
        internal Transform ActivePursuer => Patrolling ? libraryMemet :
            IsChaseActive && incidentProps != null && incidentProps.Pursuer != null
            ? incidentProps.Pursuer.transform : null;
        public bool IsChaseActive => director != null && director.Ready && director.Progress != null &&
            director.Progress.bottleTaken && !director.Progress.safeZoneReached && !director.Progress.returned;
        public bool EscapeActive => director != null && director.Ready && director.Progress != null &&
            director.Progress.bottleTaken && director.Progress.lunchTaken && !director.Progress.safeZoneReached && !director.Progress.returned;
        public Vector3 BottleGroundCheckpoint => bottleGroundCheckpoint != null
            ? bottleGroundCheckpoint.position
            : (director.Point("P3").transform.position + new Vector3(3.7f, -2.1f, 1.7f));
        public Vector3 LunchCheckpoint => lunchCheckpoint != null
            ? lunchCheckpoint.position
            : new Vector3(12.33f, 0.05f, 20.50f);
        public Vector3 SafeZonePosition => safeZoneMarker != null
            ? safeZoneMarker.position
            : director.Point("Bench").transform.position;
        public string CanteenObjective => libraryRoute?.Length > 0 ? "Ikuti Radit menuju perpustakaan." : InterviewStudent != null
            ? $"Tanya {StudentName} tentang perundungan ({director.Progress.corridorInterviews}/2). Bima menunggu di koridor."
            : "Ikuti Bima menuju kantin.";
        [SerializeField] private SwingDoor classroomExit;
        [SerializeField] private SwingDoor reportClassroomDoor;
        [SerializeField] private LevelOneIncidentProps incidentProps;
        [SerializeField] private GameObject[] cinematicStandIns;
        [Header("L01-C01")]
        [SerializeField] private string incidentScene;
        [SerializeField] private AreaSekolahGraphicsController gameplayEnvironment;
        [SerializeField] private string timelineName = "Timeline Canteen";
        [SerializeField] private bool useTransitionOnReturn = true;
        bool playing, incidentZoneOccupied, propsInitialized, pickingUp;
        bool waitingForGuidance, bottleHintShown, jumpHintShown, shelterHintShown, memetRetreating;
        float wrongDirTimer, lastGuidanceTime = -99f, lastReminderTime = -99f, chaseGraceUntil = -1f, bottleSearchTimer;
        int guidanceLineIndex;
        Vector3 lastPlayerPos;
        readonly System.Collections.Generic.HashSet<LevelOneSafeZone> activeSafeZones = new System.Collections.Generic.HashSet<LevelOneSafeZone>();
        Animator bimaAnimator;
        BullyingGame.NPC.SchoolGait escortGait;

        void OnDisable() => escortGait?.Stop();

        void EscortStride(float speed)
        {
            if (escortGait != null) escortGait.Move(speed);
            else if (bimaAnimator) bimaAnimator.SetFloat(Speed, speed, .09f, Time.deltaTime);
        }
        static readonly int Speed = Animator.StringToHash("Speed");
        string lastStep;
        [SerializeField] private Transform waitingStudent;
        bool walkingToStudent, reachedStudent;
        float previousStopDistance;

        public void SetPlayerInSafeZone(LevelOneSafeZone zone, bool inside)
        {
            if (zone == null) return;
            if (inside) activeSafeZones.Add(zone);
            else activeSafeZones.Remove(zone);

            if (!inside || director == null || !director.Ready || director.Progress == null) return;

            if (director.Progress.bottleTaken && director.Progress.lunchTaken && !director.Progress.safeZoneReached && !director.Progress.returned)
            {
                director.Progress.safeZoneReached = true;
                memetRetreating = true;
                StopAndRetreatPursuer();
                director.Save();
                director.LibraryView?.ShowCompanionGuidance("Aji", "Sudah aman di dekat orang dewasa. Sekarang kembalikan barang Bima.", 3.5f);
            }
            else if (director.Progress.bottleTaken && !director.Progress.lunchTaken && !shelterHintShown)
            {
                shelterHintShown = true;
                director.LibraryView?.ShowCompanionGuidance("Ibu Kantin", "Kamu aman di sini. Lanjutkan ambil bekal Bima di kelas VIII B saat jalan aman.", 4f);
            }
        }

        private void StopAndRetreatPursuer()
        {
            if (incidentProps == null || incidentProps.Pursuer == null) return;
            var pursuer = incidentProps.Pursuer;
            if (!pursuer.isActiveAndEnabled || !pursuer.isOnNavMesh) return;
            pursuer.speed = 3.2f;
            pursuer.isStopped = false;
            Vector3 retreat = incidentProps.Raka != null ? incidentProps.Raka.position : director.Point("SafeWords").transform.position;
            if (NavMesh.SamplePosition(retreat, out var hit, 3f, NavMesh.AllAreas))
                pursuer.SetDestination(hit.position);
            else
                pursuer.isStopped = true;
        }

        public Vector3 GetActiveNavigationPosition(LevelOnePoint defaultTarget, out string label)
        {
            label = defaultTarget != null ? defaultTarget.Label : "";
            if (director == null || !director.Ready) return defaultTarget != null ? defaultTarget.transform.position : Vector3.zero;
            string step = director.Step?.id;
            if (step == "incident" && waitingForGuidance && bima != null)
            {
                label = "Bima";
                return bima.transform.position;
            }
            if (step == "bottle" && !director.Progress.bottleTaken && defaultTarget != null)
            {
                Vector3 exact = defaultTarget.transform.position;
                float dist = Vector3.Distance(director.Player.transform.position, exact);
                if (dist > bottleRevealDistance && !bottleHintShown)
                {
                    label = "Cari di " + bottleSearchLocation;
                    return bottleSearchAreaMarker != null ? bottleSearchAreaMarker.position : (exact + new Vector3(3.2f, 0f, 1.8f));
                }
                label = "Botol Bima (di atas tumpukan peti)";
                return exact;
            }
            if (step == "return" && !director.Progress.safeZoneReached)
            {
                label = "Tempat Aman · Kantin";
                return SafeZonePosition;
            }
            return defaultTarget != null ? defaultTarget.transform.position : Vector3.zero;
        }

        // Memet's shouts while he chases Aji: Resources/Voice/Level01Chase/NN-Memet.
        private const string ChaseVoice = "Voice/Level01Chase/";
        private static readonly (string clip, string line)[] ChaseShouts =
        {
            ("03-Memet", "Woy, awas kau, Ji!"),
            ("02-Memet", "Woy! Tunggu dulu, Ji!"),
            ("04-Memet", "Jangan lari, Ji! Sini kau!")
        };
        private AudioSource chaseVoice;
        private float nextShout;
        private int shout;

        private float ShoutFrom(Transform speaker, string clip, bool cinematic = false)
        {
            var sound = Resources.Load<AudioClip>(ChaseVoice + clip);
            if (sound == null) return 0f;
            if (chaseVoice == null)
            {
                chaseVoice = new GameObject("Suara Kejar Memet").AddComponent<AudioSource>();
                chaseVoice.playOnAwake = false;
                chaseVoice.dopplerLevel = 0f;
                chaseVoice.rolloffMode = AudioRolloffMode.Linear;
                chaseVoice.minDistance = 4f;
                chaseVoice.maxDistance = 32f;
            }
            chaseVoice.transform.SetParent(speaker, false);
            chaseVoice.transform.localPosition = Vector3.up * 1.2f;
            // The intro shot can be far from Aji, where the listener may still be.
            chaseVoice.spatialBlend = cinematic ? 0f : .8f;
            chaseVoice.Stop();
            chaseVoice.clip = sound;
            chaseVoice.Play();
            return sound.length;
        }

        // Memet's run clip covers about 2.5 m per second; step faster so the feet do not slide.
        private Animator pursuerBody;
        private void MatchPursuerStride(NavMeshAgent pursuer, bool chasing)
        {
            if (pursuer == null) return;
            if (pursuerBody == null) pursuerBody = pursuer.GetComponentInChildren<Animator>();
            if (pursuerBody == null) return;
            float moving = pursuer.velocity.magnitude;
            float stride = chasing && moving > 2.8f ? Mathf.Clamp(moving / 2.5f, 1f, 1.8f) : 1f;
            pursuerBody.speed = Mathf.MoveTowards(pursuerBody.speed, stride, Time.deltaTime * 2f);
        }

        private void ShoutWhileChasing(Transform memet, float distance)
        {
            if (Time.time < nextShout || distance > 26f || (chaseVoice != null && chaseVoice.isPlaying)) return;
            var (clip, line) = ChaseShouts[shout++ % ChaseShouts.Length];
            float length = ShoutFrom(memet, clip);
            nextShout = Time.time + Mathf.Max(2f, length) + Random.Range(5f, 8f);
            // A hint on screen matters more than the subtitle.
            var view = director.LibraryView;
            if (view != null && !view.GuidanceShowing) view.ShowCompanionGuidance("Memet", line, Mathf.Max(1.6f, length));
            else BullyingGame.NPC.FaceController.Speak("Memet", line, Mathf.Max(1.6f, length));
        }

        internal void StartChaseGrace()
        {
            nextShout = Time.time + chaseStartGrace + .8f;
            chaseGraceUntil = Time.time + chaseStartGrace;
            memetRetreating = false;
        }

        internal void ReturnLunch() => incidentProps?.ReturnLunch();

        internal void ResetChaseAfterCatch()
        {
            shelterHintShown = false;
            memetRetreating = false;
            var pursuer = incidentProps?.Pursuer;
            if (pursuer != null && pursuer.isActiveAndEnabled && pursuer.isOnNavMesh)
            {
                pursuer.ResetPath();
                pursuer.isStopped = true;
                Vector3 safeMemetSpot = incidentProps.Raka != null
                    ? incidentProps.Raka.position + Vector3.right * 1.4f
                    : director.Point("SafeWords").transform.position;
                if (director.Progress.lunchTaken)
                {
                    // Place Memet safely behind the 8B corridor away from player respawn
                    Vector3 far = new Vector3(24.5f, 0.05f, 20.5f);
                    if (NavMesh.SamplePosition(far, out var fHit, 3f, NavMesh.AllAreas)) safeMemetSpot = fHit.position;
                }
                else
                {
                    // Place Memet away from the garden bottle checkpoint
                    if (NavMesh.SamplePosition(safeMemetSpot, out var sHit, 3f, NavMesh.AllAreas)) safeMemetSpot = sHit.position;
                }
                pursuer.Warp(safeMemetSpot);
            }
            StartChaseGrace();
        }

        void Awake()
        {
            escortSpeed = bima.speed;
            if (HasLibraryRoute)
            {
                bima.autoTraverseOffMeshLink = false;
                if (libraryShelfGlasses != null)
                {
                    glasses = libraryShelfGlasses.gameObject;
                    glasses.SetActive(false);
                }
                if (libraryLaura != null)
                {
                    libraryLaura.enabled = true;
                    libraryLaura.SetBool("Grounded", true);
                    libraryLaura.SetFloat(Speed, 0f);
                    libraryLaura.ResetTrigger("Jump");
                }
                if (libraryStudyCutscene != null) libraryStudyCutscene.playOnAwake = false;
                if (libraryClosingCutscene != null) libraryClosingCutscene.playOnAwake = false;
                if (libraryEncounter != null)
                {
                    libraryEncounter.playOnAwake = false;
                    libraryEncounter.Stop();
                    libraryEncounter.time = 0;
                }
                if (timelineMemet != null)
                {
                    var spline = timelineMemet.GetComponentInParent<UnityEngine.Splines.SplineAnimate>();
                    if (spline != null) { spline.Pause(); spline.enabled = false; }
                    if (timelineMemetAgent != null) timelineMemetAgent.enabled = false;
                    timelineMemet.applyRootMotion = false;
                    memetModelLocalPosition = timelineMemet.transform.localPosition;
                    memetModelLocalRotation = timelineMemet.transform.localRotation;
                    timelineMemet.gameObject.SetActive(false);
                }
            }
            var animator = bima.GetComponentInChildren<Animator>();
            if (animator != null && animator.parameters.Any(parameter =>
                    parameter.nameHash == Speed && parameter.type == AnimatorControllerParameterType.Float))
                bimaAnimator = animator;
            // Use the same single-cycle clips for all student rigs. Radit's override contains
            // several consecutive steps, so its duration is not a single stride.
            var playerRig = director.Player.GetComponentsInChildren<Animator>(true)
                .FirstOrDefault(rig => rig.isHuman && rig.runtimeAnimatorController);
            if (playerRig && animator && animator.isHuman)
            {
                var clips = playerRig.runtimeAnimatorController.animationClips;
                var walk = clips.FirstOrDefault(c => c.name == "Walking");
                var run = clips.FirstOrDefault(c => c.name == "Running");
                if (walk && run)
                {
                    escortGait = new BullyingGame.NPC.SchoolGait(animator, walk, run);
                    if (librarySeating) librarySeating.SetWalkingAnimation(walk, run);
                }
            }
        }

        public void RestoreBima(LevelOneSaveData progress)
        {
            if (progress.hasBimaPosition)
            {
                var position = progress.bimaPosition;
                var filter = new NavMeshQueryFilter { agentTypeID = bima.agentTypeID, areaMask = bima.areaMask };
                if (NavMesh.SamplePosition(position, out var hit, 2f, filter) && bima.Warp(hit.position))
                {
                    bima.ResetPath();
                    bima.isStopped = true;
                }
                else if (HasLibraryRoute) bima.transform.position = position;
            }
            if (!HasLibraryRoute) return;
            if (!progress.hasLibraryCheckpoint)
            {
                if (progress.hasBimaPosition && progress.hasPosition &&
                    (progress.position - libraryRoute[^1]).sqrMagnitude < 18f * 18f)
                {
                    libraryWaypoint = libraryRoute.Length;
                    if ((bima.transform.position - libraryRoute[^1]).sqrMagnitude > 12f * 12f &&
                        NavMesh.SamplePosition(libraryRoute[^1], out var arrival, 2f, NavMesh.AllAreas))
                        bima.Warp(arrival.position);
                }
                else if (progress.hasBimaPosition)
                    libraryWaypoint = Enumerable.Range(0, libraryRoute.Length)
                        .OrderBy(index => (libraryRoute[index] - bima.transform.position).sqrMagnitude).First();
                return;
            }
            libraryWaypoint = Mathf.Clamp(progress.libraryWaypoint, 0, libraryRoute.Length);
            bima.transform.rotation = progress.libraryRaditRotation;
            if (!progress.libraryDone && (progress.librarySearchStarted || libraryWaypoint == libraryRoute.Length))
                ParkRaditAtLibrary();
            if (!progress.librarySearchStarted) return;
            libraryWaypoint = libraryRoute.Length;
            libraryStarted = true;
            libraryEncounterSeen = progress.libraryEncounterSeen;
            permissionGranted = progress.libraryPermission;
            holdingGlasses = progress.libraryHolding;
            libraryDone = progress.libraryDone;
            inspectedLibrarySites = progress.libraryInspectedMask & 15;
            foundGlassesIndex = progress.libraryGlassesIndex;
            BuildLibrarySearchPoints(libraryRoute[^1]);
            SetupLibrarySearch(progress);
            if (librarySeating != null)
            {
                librarySeating.SeatGroup(bima, seatRadit: !libraryDone);
                if (!libraryDone && progress.librarySeatIntroPending)
                {
                    director.OpenLibraryModal();
                    StartCoroutine(StandAjiFromSeat());
                }
                else if (!libraryDone && !permissionGranted && inspectedLibrarySites == 0 && progress.hasPosition)
                    librarySeating.RestoreSearchStart(director.Player.transform, progress.position);
            }
            for (int i = 0; i < searchPoints.Length; i++)
                if ((inspectedLibrarySites & (1 << i)) != 0)
                {
                    if (i == foundGlassesIndex) glassesLocation = searchPoints[i];
                    searchPoints[i] = null;
                }
            if (libraryDone)
            {
                libraryStudyFinished = progress.libraryStudyFinished;
                libraryReturnWaypoint = Mathf.Clamp(progress.libraryReturnWaypoint, 0, libraryRoute.Length - 1);
                libraryClassArrived = progress.libraryClassArrived;
                libraryChapterComplete = progress.libraryChapterComplete;
                if (glasses != null && (!BindGlassesGrip() || !glassesGrip.RestoreReceived()))
                    glasses.SetActive(false);
                if (libraryClassArrived) ShowMemetInClass();
                return;
            }
            if (glassesLocation == null)
            {
                StartLibraryPatrol();
                return;
            }
            if (holdingGlasses && BindGlassesGrip())
                glassesGrip.RestoreCarry();
            else if (holdingGlasses)
                holdingGlasses = false;
            awaitingLibraryEncounter = !permissionGranted;
            LibraryTarget = holdingGlasses ? bima.transform : awaitingLibraryEncounter ?
                (libraryEncounterPoint != null ? libraryEncounterPoint : glassesLocation) : GetLibraryPickupTarget();
            if (libraryEncounterSeen)
            {
                libraryMemetEndPosition = progress.libraryMemetPosition;
                libraryMemetEndRotation = progress.libraryMemetRotation;
                if (timelineMemet != null) libraryMemet = timelineMemet.transform;
                if (!progress.libraryMemetEndAnchored && libraryMemetMover != null && libraryMemet != null)
                {
                    libraryMemetMover.localPosition = libraryMemetEndLocal;
                    libraryMemetEndPosition = libraryMemet.position;
                }
                else if (libraryMemetMover != null)
                {
                    // Earlier Trial saves used the old mover anchor. Translate the saved pose with the anchor.
                    Vector3 previousAnchor = progress.libraryMemetAnchor
                        ?? new Vector3(31.7358303f, .00819456577f, -53.2630081f);
                    Vector3 offset = libraryMemetEndLocal - previousAnchor;
                    libraryMemetEndPosition += libraryMemetMover.parent != null
                        ? libraryMemetMover.parent.TransformVector(offset) : offset;
                }
                if (!permissionGranted) PlaceMemetAtEncounterEnd();
            }
        }

        public void CaptureBima(LevelOneSaveData progress)
        {
            if (bima.isOnNavMesh || HasLibraryRoute)
            {
                progress.bimaPosition = bima.transform.position;
                progress.hasBimaPosition = true;
            }
            if (!HasLibraryRoute) return;
            progress.hasLibraryCheckpoint = true;
            progress.libraryWaypoint = libraryWaypoint;
            progress.libraryRaditRotation = bima.transform.rotation;
            progress.librarySearchStarted = libraryStarted;
            progress.libraryInspectedMask = inspectedLibrarySites;
            progress.libraryGlassesIndex = foundGlassesIndex;
            progress.libraryHideSlot = hidingSlot;
            progress.librarySuspicion = suspicion;
            progress.libraryStops = stops;
            progress.libraryReply = lastReply;
            progress.libraryEncounterSeen = libraryEncounterSeen;
            progress.libraryPermission = permissionGranted;
            progress.libraryHolding = holdingGlasses;
            progress.libraryDone = libraryDone;
            progress.libraryStudyFinished = libraryStudyFinished;
            progress.libraryReturnWaypoint = libraryReturnWaypoint;
            progress.libraryClassArrived = libraryClassArrived;
            progress.libraryChapterComplete = libraryChapterComplete;
            if (libraryEncounterSeen && libraryMemet != null)
            {
                progress.libraryMemetEndAnchored = true;
                progress.libraryMemetAnchorPosition = libraryMemetEndLocal;
                progress.hasLibraryMemetAnchor = true;
                progress.libraryMemetPosition = libraryMemetEndPosition;
                progress.libraryMemetRotation = libraryMemetEndRotation;
            }
        }

        public bool CanInteract(LevelOnePoint point)
        {
            if (director.Step.id == "incident" && libraryRoute?.Length > 0) return false;
            switch (director.Step.id)
            {
                case "incident":
                    return !InterviewPending && !playing && (incidentProps == null || director.Progress.bimaPackedLunch) &&
                        IsBimaNear(point.transform, 3f);
                case "return":
                    return director.Progress.bottleTaken && director.Progress.lunchTaken &&
                        director.Progress.safeZoneReached && IsBimaNear(point.transform, 3.2f);
                case "report":
                    return IsBimaNear(point.transform, 5.5f);
                default:
                    return true;
            }
        }

        void GuideToLibrary()
        {
            if (Patrolling)
            {
                TickLibrarySearch();
                return;
            }
            if (libraryDone)
            {
                GuideBackToClass();
                return;
            }
            if (!bima.isOnNavMesh) return;
            bool paused = director.IsModal;
            if (!libraryStarted)
                librarySeating?.WalkToLibrary(LibraryNavMesh, libraryRoute[^1], paused);
            if (paused)
            {
                GroundMarker.ClearTarget();
                Minimap.ClearMissionTarget();
            }
            else
            {
                if (LibraryTarget != null && !libraryDone)
                {
                    GroundMarker.SetTarget(LibraryTarget.position);
                    Minimap.SetMissionTarget(LibraryTarget.position);
                }
            }

            if (bima.isOnOffMeshLink)
            {
                WalkLibraryLink(paused);
                return;
            }

            if (libraryWaypoint < libraryRoute.Length &&
                Vector3.ProjectOnPlane(libraryRoute[libraryWaypoint] - bima.transform.position, Vector3.up).sqrMagnitude <= 4f &&
                !paused)
            {
                libraryWaypoint++;
                if (libraryWaypoint == libraryRoute.Length)
                {
                    ParkRaditAtLibrary();
                    director.Save();
                }
            }

            bima.isStopped = paused || libraryWaypoint == libraryRoute.Length ||
                Vector3.Distance(bima.transform.position, director.Player.transform.position) > 10f;
            if (!bima.isStopped)
            {
                OpenNearbyDoor(classroomExit);
                OpenNearbyDoor(reportClassroomDoor);
                if (requestedLibraryWaypoint != libraryWaypoint || (!bima.pathPending && !bima.hasPath))
                {
                    WalkTo(libraryRoute[libraryWaypoint]);
                    requestedLibraryWaypoint = libraryWaypoint;
                }
            }
            if (!libraryStarted)
                escortGait?.Pace(bima, escortSpeed, (bima.transform.position - director.Player.transform.position).sqrMagnitude < 36f);
            EscortStride(bima.isStopped || libraryStarted ? 0f : bima.velocity.magnitude);
            if (!libraryStarted)
            {
                if (libraryDestination == null)
                {
                    libraryDestination = new GameObject("Tujuan perpustakaan").transform;
                    libraryDestination.SetParent(transform);
                    libraryDestination.position = libraryRoute[^1];
                }
                LibraryTarget = libraryWaypoint < libraryRoute.Length ? bima.transform : libraryDestination;
                if (!paused && libraryWaypoint == libraryRoute.Length &&
                    Vector3.Distance(director.Player.transform.position, libraryDestination.position) <= 3f &&
                    (librarySeating == null || !librarySeating.WaitForClassmates(Time.deltaTime)))
                    StartCoroutine(BeginLibrarySearch());
            }
            else if (!paused && awaitingLibraryEncounter && LibraryTarget != null &&
                     (director.Player.transform.position - LibraryTarget.position).sqrMagnitude <= 1.2f * 1.2f)
            {
                awaitingLibraryEncounter = false;
                LibraryTarget = glassesLocation;
                director.OpenLibraryModal();
                StartCoroutine(BeginLibraryEncounter());
            }
        }

        void ParkRaditAtLibrary()
        {
            libraryWaypoint = libraryRoute.Length;
            var filter = new NavMeshQueryFilter { agentTypeID = bima.agentTypeID, areaMask = bima.areaMask };
            if (NavMesh.SamplePosition(libraryRoute[^1], out var end, 2f, filter)) bima.Warp(end.position);
            if (!bima.isOnNavMesh) return;
            bima.ResetPath();
            bima.isStopped = true;
        }

        void WalkLibraryLink(bool paused)
        {
            if (paused)
            {
                EscortStride(0f);
                return;
            }

            var end = bima.currentOffMeshLinkData.endPos + Vector3.up * bima.baseOffset;
            float speed = Mathf.Clamp(escortSpeed, 1f, 2.6f);
            var actor = bima.transform;
            var heading = Vector3.ProjectOnPlane(end - actor.position, Vector3.up);
            foreach (var door in SwingDoor.ActiveDoors)
                OpenNearbyDoor(door);
            if (heading.sqrMagnitude > .0001f)
                actor.rotation = Quaternion.RotateTowards(actor.rotation, Quaternion.LookRotation(heading),
                    bima.angularSpeed * Time.deltaTime);
            actor.position = Vector3.MoveTowards(actor.position, end, speed * Time.deltaTime);
            EscortStride(speed);
            if ((actor.position - end).sqrMagnitude <= .0001f) bima.CompleteOffMeshLink();
        }

        IEnumerator BeginLibrarySearch()
        {
            LibraryTarget = null;
            director.OpenLibraryModal();
            director.Save();
            if (LibraryStoryScenes.TryLoad(director.Progress, opening: false)) yield break;

            libraryStarted = true;
            BuildLibrarySearchPoints(libraryRoute[^1]);
            SetupLibrarySearch(director.Progress);
            StartLibraryPatrol();
            director.Save();
            yield return PlayLibraryTimeline(libraryArrival);
            director.LibraryView.ShowLines(new[] { "Radit: Memet mengambil kacamataku, Ji. Terakhir kulihat dia ke arah rak buku.",
                "Aji: Aku cek tempat-tempat di sekitar rak, ya." }, () =>
            {
                if (librarySeating == null) director.CloseLibraryModal();
                else
                {
                    librarySeating.SeatGroup(bima);
                    StartCoroutine(StandAjiFromSeat());
                }
            });
        }

        IEnumerator StandAjiFromSeat()
        {
            yield return librarySeating.SeatAjiBriefly(director.Player.transform, LibraryNavMesh);
            director.Progress.librarySeatIntroPending = false;
            director.Save();
            director.CloseLibraryModal();
        }

        void BuildLibrarySearchPoints(Vector3 origin)
        {
            searchPoints = new Transform[4];
            bool hasManualWaypoints = librarySearchWaypoints != null && librarySearchWaypoints.Length == searchPoints.Length &&
                librarySearchWaypoints.All(waypoint => waypoint != null) &&
                librarySearchWaypoints.Distinct().Count() == searchPoints.Length;
            for (int i = 0; i < searchPoints.Length; i++)
            {
                if (hasManualWaypoints)
                {
                    searchPoints[i] = librarySearchWaypoints[i];
                    continue;
                }
                var point = new GameObject("Titik pencarian kacamata " + (i + 1)).transform;
                point.SetParent(transform);
                var position = origin + searchOffsets[i];
                point.position = NavMesh.SamplePosition(position, out var hit, 1f, NavMesh.AllAreas) ? hit.position : position;
                searchPoints[i] = point;
            }
        }


        Transform GetLibraryPickupTarget()
        {
            if (libraryPickupPoint != null) return libraryPickupPoint;
            if (glasses == null || libraryShelfGlasses == null) return glassesLocation;
            if (libraryPickupTarget == null)
            {
                Vector3 floor = glasses.transform.position;
                floor.y = libraryRoute[^1].y;
                if (NavMesh.SamplePosition(floor, out var hit, 2f, LibraryNavMesh))
                    floor = hit.position;
                libraryPickupTarget = CreateLibraryTarget("Tempat mengambil kacamata", floor);
            }
            return libraryPickupTarget;
        }

        bool BindGlassesGrip()
        {
            if (glassesGrip != null) return true;
            if (glasses == null) return false;
            var grip = gameObject.AddComponent<LibraryGlassesGrip>();
            if (!grip.Bind(director.Player.transform, bima.transform, glasses.transform,
                    GetComponent<LevelOneBottleGrab>(), libraryGlassesGripEuler))
            {
                Destroy(grip);
                return false;
            }
            glassesGrip = grip;
            return true;
        }

        internal void InspectLibrary()
        {
            if (!libraryStarted || string.IsNullOrEmpty(LibraryPrompt)) return;
            if (Patrolling)
            {
                inspecting = true;
                return;
            }
            director.OpenLibraryModal();
            if (libraryDone)
            {
                director.Save();
                if (LibraryStoryScenes.TryPlayClassroomArrival(director.Progress, libraryPartTwoScene))
                {
                    director.LibraryView.SetGameplayVisible(false);
                    return;
                }
                StartCoroutine(FinishLibraryChapter());
                return;
            }
            if (holdingGlasses)
            {
                StartCoroutine(ReturnGlasses());
                return;
            }
            if (permissionGranted)
            {
                if (BindGlassesGrip()) StartCoroutine(TakeGlasses());
                else
                {
                    Debug.LogWarning("Grip kacamata Aji belum tersedia.", this);
                    director.CloseLibraryModal();
                }
                return;
            }
            director.CloseLibraryModal();
        }

        IEnumerator BeginLibraryEncounter()
        {
            var view = director.LibraryView;
            view.HideModal();
            view.SetGameplayVisible(false);
            if (!libraryEncounterSeen && timelineMemet != null && libraryMemetMover != null && libraryQuizCamera != null)
                StartCoroutine(MemetRushesIn());      // The first line opens right away, over the rush.
            else
            {
                yield return PrepareMemetEncounter();
                RememberMemetSpot();
                BeginLibraryQuizShot();
            }
            view.ShowLines(new[] { "Memet: Tunggu, Ji. Radit belum selesai ngerjain rangkumanku." }, () =>
                director.LibraryView.ShowQuestIntro(null,
                    "Bantu Radit mendapat kacamatanya. Jawab dengan tenang tanpa mengejek Memet.",
                    () => LibraryQuestion(0, 3, libraryChoiceSeconds), chooseResponse: true));
        }

        const float ReactionSeconds = .95f, RushStartsAt = .7f, RushSpeed = 3.9f;
        bool memetArriving;

        // "Tunggu, Ji!" makes Aji jump, then the shot cuts to Memet running out from behind the shelf.
        IEnumerator MemetRushesIn()
        {
            memetArriving = true;
            var aji = director.Player.transform;
            var ajiFace = aji.GetComponentInChildren<BullyingGame.NPC.FaceController>();
            var memetFace = timelineMemet.GetComponentInChildren<BullyingGame.NPC.FaceController>(true);
            var previousOverride = CinemachineCore.GetBlendOverride;
            CinemachineBlendDefinition CutToShot(ICinemachineCamera from, ICinemachineCamera to,
                CinemachineBlendDefinition fallback, Object owner) =>
                ReferenceEquals(to, libraryQuizCamera) || (ajiStartleCamera != null && ReferenceEquals(to, ajiStartleCamera))
                    ? new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0f)
                    : previousOverride != null ? previousOverride(from, to, fallback, owner) : fallback;
            CinemachineCore.GetBlendOverrideDelegate scopedOverride = CutToShot;
            CinemachineCore.GetBlendOverride = scopedOverride;
            var startlePriority = ajiStartleCamera != null ? ajiStartleCamera.Priority : default;
            try
            {
                if (ajiStartleCamera != null)
                {
                    ajiStartleCamera.PreviousStateIsValid = false;
                    ajiStartleCamera.Priority = 1100;
                }
                BeginLibraryQuizShot();
                if (ajiFace) ajiFace.SetMood(BullyingGame.NPC.FaceMood.Kaget);
                StartCoroutine(StartleAji(aji));
                float reaction = ajiStartleCamera != null ? ReactionSeconds : 0f;
                float rush = ajiStartleCamera != null ? RushStartsAt : 0f;
                for (float t = 0f; t < rush; t += Time.deltaTime) yield return null;

                if (timelineMemetAgent != null) timelineMemetAgent.enabled = false;
                libraryMemet = timelineMemet.transform;
                libraryMemet.SetLocalPositionAndRotation(memetModelLocalPosition, memetModelLocalRotation);
                var path = memetRushPath ?? System.Array.Empty<Vector3>();
                libraryMemetMover.localPosition = path.Length > 0 ? path[0] : libraryMemetEndLocal;
                timelineMemet.gameObject.SetActive(true);
                timelineMemet.SetBool("Grounded", true);
                if (memetFace) memetFace.SetMood(BullyingGame.NPC.FaceMood.Marah);

                // Track a single distance along the route. Transform round trips through a
                // scaled parent can leave a nonzero gap after the last metre is consumed.
                var parent = libraryMemetMover.parent;
                var points = new Vector3[path.Length + 1];
                float total = 0;
                for (int i = 0; i < points.Length; i++)
                {
                    Vector3 local = i < path.Length ? path[i] : libraryMemetEndLocal;
                    points[i] = parent ? parent.TransformPoint(local) : local;
                    if (i > 0) total += Vector3.Distance(points[i - 1], points[i]);
                }
                int next = 1;
                float elapsed = rush, travelled = 0f, segmentStart = 0f;
                while (travelled < total && next < points.Length)
                {
                    float speed = Mathf.Clamp(Mathf.Sqrt(14f * (total - travelled)), .7f, RushSpeed);
                    travelled = Mathf.MoveTowards(travelled, total, speed * Time.deltaTime);
                    var previous = libraryMemetMover.position;
                    while (next < points.Length)
                    {
                        float length = Vector3.Distance(points[next - 1], points[next]);
                        if (length > .0001f && travelled < segmentStart + length)
                        {
                            libraryMemetMover.position = Vector3.Lerp(points[next - 1], points[next],
                                (travelled - segmentStart) / length);
                            break;
                        }
                        segmentStart += length;
                        libraryMemetMover.position = points[next++];
                    }
                    Vector3 heading = Vector3.ProjectOnPlane(libraryMemetMover.position - previous, Vector3.up);
                    if (heading.sqrMagnitude > .000001f)
                        libraryMemetMover.rotation = Quaternion.RotateTowards(libraryMemetMover.rotation,
                            Quaternion.LookRotation(heading), elapsed == rush ? 360f : 420f * Time.deltaTime);
                    timelineMemet.SetFloat(Speed, speed);
                    BullyingGame.NPC.SchoolFootPlant.Track(timelineMemet, speed);
                    elapsed += Time.deltaTime;
                    if (ajiStartleCamera != null && elapsed >= reaction) ajiStartleCamera.Priority = startlePriority;
                    yield return null;
                }
                libraryMemetMover.localPosition = libraryMemetEndLocal;
                var direction = Vector3.ProjectOnPlane(aji.position - libraryMemetMover.position, Vector3.up);
                var facing = direction.sqrMagnitude > .0001f ? Quaternion.LookRotation(direction) : libraryMemetMover.rotation;
                var from = libraryMemetMover.rotation;
                float turnTime = Mathf.Max(.14f, Quaternion.Angle(from, facing) / 200f);
                for (float t = 0; t < turnTime; t += Time.deltaTime)
                {
                    timelineMemet.SetFloat(Speed, Mathf.Max(0, .7f - 5f * t));
                    libraryMemetMover.rotation = Quaternion.Slerp(from, facing, t / turnTime);
                    yield return null;
                }
                timelineMemet.SetFloat(Speed, 0f);
                libraryMemetMover.rotation = facing;
            }
            finally
            {
                if (ajiStartleCamera != null) ajiStartleCamera.Priority = startlePriority;
                if (CinemachineCore.GetBlendOverride == scopedOverride)
                    CinemachineCore.GetBlendOverride = previousOverride;
                if (ajiFace) ajiFace.ClearMood();
                if (memetFace) memetFace.ClearMood();
                memetArriving = false;
            }
            RememberMemetSpot();
        }

        IEnumerator StartleAji(Transform aji)
        {
            const float hopSeconds = .24f, hopHeight = .11f, hopBack = .2f;
            const float clipStart = 1.35f, clipSpeed = 1.7f, clipSeconds = 1.7f;
            var controller = aji.GetComponent<CharacterController>();
            var animator = aji.GetComponentInChildren<Animator>();
            // The camera cut hides him being put on the mark; he hops back onto it.
            Vector3 mark = libraryEncounterPoint ? libraryEncounterPoint.position : aji.position;
            mark.y = aji.position.y;
            bool collides = controller && controller.enabled;
            if (collides) controller.enabled = false;
            aji.SetPositionAndRotation(mark + Vector3.right * hopBack, Quaternion.LookRotation(Vector3.right));
            if (collides) controller.enabled = true;

            var model = animator && animator.transform != aji ? animator.transform : null;
            Vector3 modelPosition = model ? model.localPosition : Vector3.zero;
            var graph = default(PlayableGraph);
            var output = default(UnityEngine.Animations.AnimationPlayableOutput);
            if (ajiStartleClip != null && animator)
            {
                graph = PlayableGraph.Create("Aji - kaget");
                output = UnityEngine.Animations.AnimationPlayableOutput.Create(graph, "Aji", animator);
                var clip = UnityEngine.Animations.AnimationClipPlayable.Create(graph, ajiStartleClip);
                clip.SetTime(clipStart);
                clip.SetSpeed(clipSpeed);
                output.SetSourcePlayable(clip);
                output.SetWeight(0f);
                graph.Play();
            }
            try
            {
                for (float t = 0f; t < clipSeconds; t += Time.deltaTime)
                {
                    float hop = Mathf.Clamp01(t / hopSeconds);
                    if (controller && controller.enabled)
                        controller.Move(Vector3.ProjectOnPlane(mark + Vector3.right * (hopBack * (1f - hop)) - aji.position, Vector3.up));
                    if (model) model.localPosition = modelPosition + Vector3.up * (hopHeight * 4f * hop * (1f - hop));
                    if (graph.IsValid())
                        output.SetWeight(Mathf.SmoothStep(0f, 1f, t / .1f) * Mathf.SmoothStep(0f, 1f, (clipSeconds - t) / .45f));
                    yield return null;
                }
            }
            finally
            {
                if (model) model.localPosition = modelPosition;
                if (graph.IsValid()) graph.Destroy();
            }
        }

        void RememberMemetSpot()
        {
            if (!libraryEncounterSeen && libraryMemet != null)
            {
                libraryMemetEndPosition = libraryMemet.position;
                libraryMemetEndRotation = libraryMemet.rotation;
                libraryEncounterSeen = true;
            }
            director.Save();
        }

        IEnumerator PrepareMemetEncounter()
        {
            if (libraryQuizCamera != null) yield return TurnToLibraryCamera();
            else if (libraryMemet != null) BeginShot(libraryMemet);

            if (libraryEncounterSeen && libraryMemet != null)
                PlaceMemetAtEncounterEnd();
            else if (libraryMemet != null)
            {
                var stand = libraryEncounterPoint != null ? libraryEncounterPoint.position :
                    LibraryTarget.position + Vector3.right * 1.3f;
                if (NavMesh.SamplePosition(stand, out var hit, .8f, NavMesh.AllAreas)) stand = hit.position;
                libraryMemet.position = stand;
                libraryMemet.gameObject.SetActive(true);
            }
        }

        void PlaceMemetAtEncounterEnd()
        {
            if (libraryMemet == null) return;
            libraryMemet.gameObject.SetActive(true);
            if (libraryMemetMover != null) libraryMemetMover.localPosition = libraryMemetEndLocal;
            libraryMemet.SetPositionAndRotation(libraryMemetEndPosition, libraryMemetEndRotation);
        }

        IEnumerator TurnToLibraryCamera()
        {
            const float turnDuration = .75f;
            var aji = director.Player.transform;
            var start = aji.rotation;
            // Finish the last step on the mark before Memet enters the shot.
            var origin = aji.position;
            var step = libraryEncounterPoint ? Vector3.ProjectOnPlane(libraryEncounterPoint.position - origin, Vector3.up) : Vector3.zero;
            var controller = aji.GetComponent<CharacterController>();
            var animator = aji.GetComponentInChildren<Animator>();
            var forward = Vector3.ProjectOnPlane(libraryQuizCamera.transform.forward, Vector3.up);
            var facing = Quaternion.LookRotation(libraryEncounterPoint ? Vector3.right : forward);
            var walking = step.sqrMagnitude > .04f ? Quaternion.LookRotation(step) : facing;
            var previousOverride = CinemachineCore.GetBlendOverride;
            CinemachineBlendDefinition DirectedBlend(ICinemachineCamera from, ICinemachineCamera to,
                CinemachineBlendDefinition fallback, Object owner) => to == libraryQuizCamera
                ? new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, turnDuration)
                : previousOverride != null ? previousOverride(from, to, fallback, owner) : fallback;
            CinemachineCore.GetBlendOverrideDelegate scopedOverride = DirectedBlend;
            CinemachineCore.GetBlendOverride = scopedOverride;
            try
            {
                BeginLibraryQuizShot();
                for (float t = 0; t < turnDuration; t += Time.deltaTime)
                {
                    float phase = t / turnDuration;
                    float fraction = Mathf.SmoothStep(0f, 1f, phase);
                    if (controller && controller.enabled)
                    {
                        Vector3 delta = Vector3.ProjectOnPlane(origin + step * fraction - aji.position, Vector3.up);
                        controller.Move(delta);
                        if (animator) animator.SetFloat(Speed, step.magnitude * 6f * phase * (1f - phase) / turnDuration);
                    }
                    var turn = Quaternion.Slerp(start, walking, Mathf.SmoothStep(0,1,phase * 3));
                    aji.rotation = Quaternion.Slerp(turn, facing, Mathf.SmoothStep(0,1,(phase - .52f) / .48f));
                    yield return null;
                }
                aji.rotation = facing;
            }
            finally
            {
                if (animator) animator.SetFloat(Speed, 0f);
                if (CinemachineCore.GetBlendOverride == scopedOverride)
                    CinemachineCore.GetBlendOverride = previousOverride;
            }
        }

        void BeginLibraryQuizShot()
        {
            BullyingGame.Audio.StoryMusic.SetTheme(BullyingGame.Audio.StoryMusic.Theme.Threat);
            var ajiAnimator = director.Player.GetComponentInChildren<Animator>();
            if (ajiAnimator != null && ajiAnimator.runtimeAnimatorController != null)
            {
                ajiAnimator.enabled = true;
                ajiAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                ajiAnimator.speed = 1f;
                int locomotion = Animator.StringToHash("Base Layer.Locomotion");
                if (ajiAnimator.HasState(0, locomotion))
                {
                    ajiAnimator.ResetTrigger("Jump");
                    ajiAnimator.SetBool("Grounded", true);
                    ajiAnimator.SetFloat(Speed, 0f);
                    ajiAnimator.CrossFadeInFixedTime(locomotion, .15f);
                }
            }
            if (libraryQuizCamera == null)
            {
                BeginShot(libraryMemet);
                return;
            }
            if (libraryQuizCameraActive) return;
            EndShot();
            libraryQuizPreviousPriority = libraryQuizCamera.Priority;
            libraryQuizCamera.BlendHint = CinemachineCore.BlendHints.IgnoreTarget;
            libraryQuizCamera.PreviousStateIsValid = false;
            libraryQuizCamera.Priority = 1000;
            libraryQuizCameraActive = true;
        }

        void LibraryQuestion(int round, int lives, float seconds)
        {
            var view = director.LibraryView;
            string[] answers = round == 0
                ? new[] { "Biar aku yang kerjakan.", "Itu tugasmu, Met. Radit perlu kacamatanya buat baca.", "Suruh Radit kerjakan dulu.", "Simpan saja kacamatanya." }
                : new[] { "Aku cuma mau Radit bisa baca lagi, Met.", "Iya, biar semua ketawa.", "Aku ambil barangmu juga.", "Ya sudah, aku pergi." };
            string reason = round == 0 ? "Radit perlu kacamatanya untuk baca. Tugas Memet tetap tugas Memet."
                : "Jelaskan apa yang Radit butuhkan tanpa mengancam Memet.";
            view.ShowDirectionalChoices(
                round == 0 ? "Memet: Kalau kacamatanya kubalikin, siapa yang ngerjain tugasku?" : "Memet: Kamu mau bikin aku malu?",
                answers, lives, seconds, libraryChoiceSeconds, (choice, remaining) =>
                {
                    if (choice < 0)
                    {
                        StartCoroutine(LibraryRetry($"Bantu Radit. Jawab dua pertanyaan dalam {libraryChoiceSeconds:0} detik.", QuestFailureReason.TimeExpired));
                        return;
                    }
                    if (choice == (round == 0 ? 1 : 0))
                    {
                        if (round == 0) LibraryQuestion(1, lives, remaining);
                        else view.ShowLines(new[] { "Memet: Ya udah, ambil aja. Rak, cabut, yuk! Kita balik ke kelas duluan." },
                            () => StartCoroutine(LibraryWalkout()));
                    }
                    else if (lives > 1) view.ShowLines(new[] { reason }, () => LibraryQuestion(round, lives - 1, remaining));
                    else StartCoroutine(LibraryRetry(reason, QuestFailureReason.AttemptsExhausted));
                });
        }

        IEnumerator LibraryWalkout()
        {
            director.LibraryView.HideModal();
            director.LibraryView.SetGameplayVisible(false);
            while (memetArriving) yield return null;

            if (libraryMemet != null)
            {
                yield return LibraryMemetWalkout.Play(libraryMemet, timelineMemet, libraryEncounter,
                    director.Player.transform, libraryMemetExit, LibraryNavMesh);
                if (librarySeating && timelineMemet && libraryRoute.Length >= 4)
                    yield return librarySeating.LeaveTogether(timelineMemet, libraryRoute[3], libraryRoute[2], EndShot);
                libraryMemet.gameObject.SetActive(false);
            }
            permissionGranted = true;
            LibraryTarget = GetLibraryPickupTarget();
            director.Save();
            director.CloseLibraryModal();
        }

        IEnumerator TakeGlasses()
        {
            director.LibraryView.SetGameplayVisible(false);
            FrameShelf(glassesLocation);
            yield return glassesGrip.PickUp();
            holdingGlasses = true;
            LibraryTarget = bima.transform;
            director.Save();
            director.CloseLibraryModal();
        }

        IEnumerator ReturnGlasses()
        {
            director.LibraryView.SetGameplayVisible(false);
            librarySeating?.StandRadit(bima, LibraryNavMesh);
            yield return glassesGrip.HandOver();
            if (!glassesGrip.IsReceived) glasses.SetActive(false);
            holdingGlasses = false;
            libraryDone = true;
            LibraryTarget = null;
            director.Save();
            BeginShot(bima.transform);
            director.LibraryView.ShowLines(new[]
            {
                "Aji: Dit, ini kacamatamu.",
                "Radit: Makasih, Ji. Aku capek disuruh ngerjain tugas Memet terus.",
                "Aji: Kamu mau bilang ke Memet kalau kamu nggak mau lagi?",
                "Radit: Mau. Nanti di kelas, temani aku, ya?",
                "Aji: Iya, Dit. Kita selesaikan rangkuman kita dulu, yuk."
            }, () => StartCoroutine(PlayStudyCutscene()));
        }

        IEnumerator PlayStudyCutscene()
        {
            director.OpenLibraryModal();
            director.LibraryView.HideModal();
            EndShot();
            director.LibraryView.SetGameplayVisible(false);
            if (libraryStudyCutscene && libraryStudyCutscene.playableAsset)
                yield return PlayLibraryTimeline(libraryStudyCutscene);
            else if (librarySeating)
                yield return librarySeating.FinishSummaries(director.Player.transform, bima);
            libraryStudyFinished = true;
            director.Save();
            director.CloseLibraryModal();
        }

        void GuideBackToClass()
        {
            if (!libraryStudyFinished && !director.IsModal)
            {
                StartCoroutine(PlayStudyCutscene());
                return;
            }

            if (classroomReturnTarget == null)
                classroomReturnTarget = CreateLibraryTarget("Tujuan kembali ke kelas", libraryRoute[0]);
            var playerPosition = director.Player.transform.position;
            if (!director.IsModal && !libraryChapterComplete && !libraryClassArrived &&
                (classroomReturnTarget.position - playerPosition).sqrMagnitude <= 2f * 2f)
            {
                // Reaching the door only changes the objective. Talking to Memet starts the scene.
                ShowMemetInClass();
                libraryClassArrived = true;
                director.Save();
            }
            LibraryTarget = libraryChapterComplete ? null :
                libraryClassArrived && classroomMemet != null ? classroomMemet : classroomReturnTarget;

            bool paused = director.IsModal;
            if (paused || LibraryTarget == null)
            {
                GroundMarker.ClearTarget();
                Minimap.ClearMissionTarget();
            }
            else
            {
                GroundMarker.SetTarget(LibraryTarget.position);
                Minimap.SetMissionTarget(LibraryTarget.position);
            }

            if (libraryChapterComplete && !paused && !loadingLibraryPartTwo &&
                !string.IsNullOrEmpty(libraryPartTwoScene))
            {
                StartCoroutine(ContinueLibraryPartTwo());
                return;
            }

            if (!bima.isOnNavMesh) return;
            if (bima.isOnOffMeshLink)
            {
                WalkLibraryLink(paused);
                return;
            }

            bool waiting = !libraryClassArrived && (bima.transform.position - playerPosition).sqrMagnitude > 100f;
            bima.isStopped = paused || waiting;
            if (!bima.isStopped)
            {
                int routeIndex = libraryRoute.Length - 2 - libraryReturnWaypoint;
                Vector3 destination = libraryRoute[Mathf.Max(0, routeIndex)];
                if (libraryClassArrived && classroomMemet != null)
                {
                    // Leave the aisle in front of Memet free for Aji.
                    routeIndex = 0;
                    destination = classroomMemet.position + Vector3.right * 3f + Vector3.back;
                }
                float radius = routeIndex > 0 ? 1.1f : .75f;
                Vector3 toDestination = Vector3.ProjectOnPlane(destination - bima.transform.position, Vector3.up);
                bool arrived = toDestination.sqrMagnitude <= radius * radius ||
                    (bima.hasPath && (bima.destination - destination).sqrMagnitude < 1f &&
                     !bima.pathPending && bima.pathStatus == NavMeshPathStatus.PathComplete &&
                     bima.remainingDistance <= bima.stoppingDistance + .12f);
                if (arrived && routeIndex > 0)
                {
                    libraryReturnWaypoint++;
                    WalkTo(libraryRoute[routeIndex - 1]);
                    director.Save();
                }
                else if (arrived)
                {
                    bima.isStopped = true;
                    if (!libraryClassArrived && classroomMemet == null) ShowMemetInClass();
                }
                else
                {
                    if (!bima.pathPending && (!bima.hasPath || (bima.destination - destination).sqrMagnitude > 1f))
                        WalkTo(destination);
                    OpenNearbyDoor(classroomExit);
                    OpenNearbyDoor(reportClassroomDoor);
                }
            }
            escortGait?.Pace(bima, escortSpeed, !libraryClassArrived && (bima.transform.position - playerPosition).sqrMagnitude < 36f);
            EscortStride(bima.isStopped ? 0f : bima.velocity.magnitude);
        }

        NavMeshQueryFilter LibraryNavMesh => new NavMeshQueryFilter
        {
            agentTypeID = bima.agentTypeID,
            areaMask = bima.areaMask
        };

        Transform CreateLibraryTarget(string targetName, Vector3 position)
        {
            var target = new GameObject(targetName).transform;
            target.SetParent(transform);
            target.position = position;
            return target;
        }

        void ShowMemetInClass()
        {
            librarySeating?.ClearClassroom();
            classroomMemet = timelineMemet != null ? timelineMemet.transform : libraryMemet;
            if (classroomMemet == null) return;
            if (libraryMemetMover != null && classroomMemet.parent == libraryMemetMover)
            {
                if (classroomMemetPoint != null)
                    libraryMemetMover.SetPositionAndRotation(classroomMemetPoint.position, classroomMemetPoint.rotation);
                else
                    libraryMemetMover.SetLocalPositionAndRotation(classroomMemetLocal, Quaternion.Euler(0f, classroomMemetYaw, 0f));
                classroomMemet.SetLocalPositionAndRotation(memetModelLocalPosition, memetModelLocalRotation);
                classroomMemet.gameObject.SetActive(true);
                return;
            }

            Vector3 classroom = libraryRoute[0];
            Vector3 fallback = classroom + Vector3.left * 1.7f;
            if (NavMesh.SamplePosition(fallback, out var hit, 1f, LibraryNavMesh)) fallback = hit.position;
            Vector3 position = classroomMemetPoint != null ? classroomMemetPoint.position : fallback;
            Quaternion rotation = classroomMemetPoint != null ? classroomMemetPoint.rotation : Quaternion.LookRotation(Vector3.right);
            classroomMemet.SetPositionAndRotation(position, rotation);
            classroomMemet.gameObject.SetActive(true);
        }

        IEnumerator FinishLibraryChapter()
        {
            BullyingGame.Audio.StoryMusic.SetTheme(BullyingGame.Audio.StoryMusic.Theme.Threat);
            director.LibraryView.SetGameplayVisible(false);
            if (libraryClosingCutscene != null && libraryClosingCutscene.playableAsset != null)
                yield return PlayLibraryTimeline(libraryClosingCutscene);
            else
            {
                BeginShot(classroomMemet);
                bool finished = false;
                director.LibraryView.ShowCinematicLines(new[]
                {
                    "Radit: Met, aku nggak mau ngerjain tugasmu lagi.",
                    "Memet: Aku kan cuma bercanda, Dit.",
                    "Aji: Radit nggak suka, Met. Jangan ambil kacamatanya lagi."
                }, () => finished = true);
                yield return new WaitUntil(() => finished);
            }

            libraryChapterComplete = true;
            LibraryTarget = null;
            director.Save();
            director.CloseLibraryModal();
        }

        IEnumerator ContinueLibraryPartTwo()
        {
            loadingLibraryPartTwo = true;
            int buildIndex = SceneUtility.GetBuildIndexByScenePath(libraryPartTwoScene);
            if (buildIndex < 0)
            {
                Debug.LogWarning("Scene Chapter 2 Bagian 2 belum terdaftar: " + libraryPartTwoScene, this);
                yield break;
            }

            yield return new WaitForSecondsRealtime(.8f);
            yield return new WaitUntil(() => !director.IsModal);
            director.OpenLibraryModal();
            director.LibraryView.SetGameplayVisible(false);
            if (LibraryStoryScenes.TryPlayClassroomArrival(director.Progress, libraryPartTwoScene)) yield break;
            string sceneName = System.IO.Path.GetFileNameWithoutExtension(libraryPartTwoScene);
            if (!BullyingGame.Core.ChapterSceneFlow.Load(sceneName))
                director.CloseLibraryModal();
        }

        IEnumerator LibraryRetry(string reason, QuestFailureReason failReason = QuestFailureReason.AttemptsExhausted)
        {
            director.LibraryView.HideModal();
            EndShot();
            yield return PlayLibraryTimeline(libraryFailure);
            var gameOver = FindFirstObjectByType<GameOverUIController>(FindObjectsInactive.Include);
            if (gameOver != null)
            {
                bool shown = gameOver.TryShow(
                    QuestFailureType.Response,
                    failReason,
                    () =>
                    {
                        BeginLibraryQuizShot();
                        LibraryQuestion(0, 3, libraryChoiceSeconds);
                        return true;
                    },
                    reason,
                    () => EndShot());
                if (shown) yield break;
            }
            director.LibraryView.ShowLines(new[] { "Pilih Respons belum berhasil. " + reason }, () =>
            {
                BeginLibraryQuizShot();
                LibraryQuestion(0, 3, libraryChoiceSeconds);
            });
        }

        static IEnumerator PlayLibraryTimeline(PlayableDirector timeline)
        {
            if (timeline == null || timeline.playableAsset == null) yield break;
            timeline.extrapolationMode = DirectorWrapMode.None;
            timeline.time = 0;
            timeline.Play();
            yield return null;
            while (timeline.state == PlayState.Playing) yield return null;
        }

        bool IsBimaNear(Transform point, float distance) =>
            (bima.transform.position - point.position).sqrMagnitude <= distance * distance;

        void Update()
        {
            if (!director.Ready) return;
            var step = director.Step?.id;
            var target = director.Target;
            if (step == "incident" && libraryRoute?.Length > 0)
            {
                GuideToLibrary();
                return;
            }
            if (HasLibraryRoute && step == "greet")
            {
                if (bima.isOnNavMesh) bima.isStopped = true;
                return;
            }
            if (!propsInitialized)
            {
                propsInitialized = true;
                if (incidentProps != null && step == "incident")
                {
                    // Older checkpoints can already be on the way to the canteen.
                    if ((bima.transform.position - incidentProps.PickupPosition).sqrMagnitude > 8f * 8f)
                        director.Progress.bimaPackedLunch = true;
                    if (director.Progress.bimaPackedLunch) incidentProps.Carry();
                }
                else if (incidentProps != null && step != "greet")
                    incidentProps.AfterIncident(director.Progress.bottleTaken);
            }
            if (step != lastStep && (step == "bottle" || step == "return" || step == "report"))
            {
                incidentProps.PlaceLunch(director.Point("P5").transform.position, director.Progress.lunchTaken ? LunchHand : null);
                if (director.Progress.returned) incidentProps.ReturnLunch();
            }
            var pursuer = incidentProps.Pursuer;
            bool chaseShouldRun = director.Progress.bottleTaken && !director.Progress.safeZoneReached && !director.Progress.returned;
            MatchPursuerStride(pursuer, chaseShouldRun);
            if (chaseShouldRun && pursuer != null && pursuer.isActiveAndEnabled && pursuer.isOnNavMesh)
            {
                bool inGrace = Time.time < chaseGraceUntil;
                bool shelteredBeforeLunch = IsInSafeZone && !director.Progress.lunchTaken;
                bool doorBlockingPursuer = EnsureDoorsOpenForAgent(pursuer.transform);
                pursuer.isStopped = (director.IsModal && !chaseFirstStep) || inGrace || doorBlockingPursuer;
                if (!director.IsModal && !inGrace && !doorBlockingPursuer)
                {
                    if (shelteredBeforeLunch)
                    {
                        pursuer.speed = 3.0f;
                        Vector3 holdPos = incidentProps.Raka != null ? incidentProps.Raka.position : director.Point("SafeWords").transform.position;
                        if (NavMesh.SamplePosition(holdPos, out var holdHit, 3f, NavMesh.AllAreas))
                            pursuer.SetDestination(holdHit.position);
                    }
                    else
                    {
                        pursuer.speed = director.Progress.lunchTaken ? chaseSpeedAfterLunch : chaseSpeedBeforeLunch;
                        pursuer.stoppingDistance = .15f;
                        pursuer.SetDestination(director.Player.transform.position);
                        float distToPlayer = Vector3.Distance(pursuer.transform.position, director.Player.transform.position);
                        ShoutWhileChasing(pursuer.transform, distToPlayer);
                        if (distToPlayer < catchRadius && HasClearCatchLine(pursuer.transform.position, director.Player.transform.position))
                        {
                            pursuer.ResetPath();
                            director.Caught();
                            return;
                        }
                    }
                }
            }
            else if (pursuer != null && pursuer.isActiveAndEnabled && pursuer.isOnNavMesh)
            {
                if (memetRetreating)
                {
                    if (!pursuer.pathPending && pursuer.remainingDistance <= 1.5f)
                    {
                        pursuer.isStopped = true;
                        memetRetreating = false;
                    }
                }
                else
                {
                    pursuer.isStopped = true;
                }
            }
            if (step != lastStep)
            {
                if (lastStep == null && step == "greet")
                {
                    var bell = Resources.Load<AudioClip>("Voice/bell");
                    if (bell != null) AudioSource.PlayClipAtPoint(bell, bima.transform.position + Vector3.up, .8f);
                }
                if (step != "incident")
                {
                    waitingForGuidance = false;
                    wrongDirTimer = 0f;
                    director.LibraryView?.HideGuidanceToast();
                }
                if (step == "bottle")
                {
                    bottleSearchTimer = 0f;
                    bottleHintShown = false;
                }
                lastStep = step;
            }
            // The jump key stays on screen near the crates until the bottle is within reach.
            jumpHintShown = step == "bottle" && target != null && !director.IsModal && !director.Progress.bottleTaken &&
                director.Nearest == null &&
                Vector3.Distance(director.Player.transform.position, target.transform.position) <= (jumpHintShown ? 7.5f : 6.5f);
            director.LibraryView?.ShowJumpHint(jumpHintShown && !director.LibraryView.GuidanceShowing);
            if (director.IsModal || target == null)
            {
                if (bima.isOnNavMesh) bima.isStopped = true;
                EscortStride(0f);
                GroundMarker.ClearTarget();
                Minimap.ClearMissionTarget();
                if (director.IsModal && !showingChaseIntro) director.LibraryView?.HideGuidanceToast();
                return;
            }

            Vector3 markerPos = GetActiveNavigationPosition(target, out _);
            GroundMarker.SetTarget(markerPos);
            Minimap.SetMissionTarget(markerPos);

            // Bottle search hint & Jump Up control prompt
            if (step == "bottle" && !director.Progress.bottleTaken)
            {
                bottleSearchTimer += Time.deltaTime;
                float distToBottle = Vector3.Distance(director.Player.transform.position, target.transform.position);
                if (!bottleHintShown && (distToBottle <= bottleRevealDistance || bottleSearchTimer >= bottleHintDelay))
                {
                    bottleHintShown = true;
                    if (distToBottle > bottleRevealDistance)
                        director.LibraryView?.ShowCompanionGuidance("Aji", $"Coba cek tumpukan peti di {bottleSearchLocation}.", 4f);
                }
            }

            if (!bima.isOnNavMesh) return;
            if (step == "incident")
            {
                if (incidentProps != null && !director.Progress.bimaPackedLunch) ApproachLunch();
                else if (InterviewPending)
                {
                    float reach = Mathf.Max(.55f, bima.stoppingDistance + .15f);
                    reachedDoor = Vector3.ProjectOnPlane(interviewWaitPoint - bima.transform.position, Vector3.up).sqrMagnitude <= reach * reach;
                    if (!reachedDoor)
                    {
                        bima.speed = Mathf.Max(escortSpeed, 4.2f);
                        bima.isStopped = false;
                        WalkTo(interviewWaitPoint);
                        EscortStride(bima.velocity.magnitude);
                        return;
                    }
                    bima.speed = escortSpeed;
                    bima.isStopped = true;
                    if (!director.Progress.waitingForInterviews)
                    {
                        director.Progress.waitingForInterviews = true;
                        director.Save();
                    }
                    Face(bima.transform, director.Player.transform.position);
                    GroundMarker.SetTarget(InterviewStudent.transform.position);
                    Minimap.SetMissionTarget(InterviewStudent.transform.position);
                }
                else
                {
                    UpdateCompanionGuidance(target);
                    bool ready = CanInteract(target) && director.IsReachable(target);
                    if (ready && !incidentZoneOccupied)
                    {
                        waitingForGuidance = false;
                        director.LibraryView?.HideGuidanceToast();
                        StartIncident();
                    }
                    incidentZoneOccupied = ready;
                }
            }
            else if (step == "report")
            {
                if (walkingToStudent) FinishWalkToStudent();
                bima.speed = escortSpeed;
                bima.isStopped = false;
                Vector3 playerPosition = director.Player.transform.position;
                WalkTo(playerPosition);
                OpenNearbyDoor(reportClassroomDoor);
            }
            else if (step == "words" || step == "bottle" || step == "return" ||
                     (step == "clue" && director.Progress.comfortShown))
            {
                WaitWithStudent();
            }
            else
            {
                bima.isStopped = true;
                if (step == "greet") Face(bima.transform, director.Player.transform.position);
            }
            EscortStride(pickingUp || bima.isStopped ? 0f : bima.velocity.magnitude);
        }

        internal bool IsWaitingWithBima(Transform student) =>
            reachedStudent && student == waitingStudent && !director.Progress.returned &&
            (student.position - bima.transform.position).sqrMagnitude < 4f;

        void WaitWithStudent()
        {
            if (!bima.isOnNavMesh) return;
            var bench = director.Point("Bench").transform.position;
            bool hasFriend = waitingStudent && waitingStudent.gameObject.activeInHierarchy;
            var destination = hasFriend
                ? Vector3.MoveTowards(waitingStudent.position, bench, 1.3f)
                : bench;
            if (!reachedStudent)
            {
                if (!walkingToStudent)
                {
                    previousStopDistance = bima.stoppingDistance;
                    walkingToStudent = true;
                    bima.stoppingDistance = .12f;
                    bima.speed = Mathf.Min(escortSpeed, 2.25f);
                    bima.ResetPath();
                }
                bima.isStopped = false;
                if (bima.pathPending) return;
                if (Vector3.ProjectOnPlane(destination - bima.transform.position, Vector3.up).sqrMagnitude > .35f * .35f)
                {
                    if (!bima.hasPath) WalkTo(destination);
                    return;
                }
                FinishWalkToStudent();
            }
            if (!hasFriend) return;
            Face(bima.transform, waitingStudent.position);
            Face(waitingStudent, bima.transform.position);
        }

        void FinishWalkToStudent()
        {
            bima.isStopped = true;
            bima.ResetPath();
            bima.stoppingDistance = previousStopDistance;
            bima.speed = escortSpeed;
            walkingToStudent = false;
            reachedStudent = true;
        }

        private void UpdateCompanionGuidance(LevelOnePoint canteenTarget)
        {
            Vector3 playerPos = director.Player.transform.position;
            Vector3 bimaPos = bima.transform.position;
            float dist = Vector3.Distance(bimaPos, playerPos);

            // Track if player is deliberately walking away from Bima while beyond slowDownDistance
            Vector3 playerMove = playerPos - lastPlayerPos;
            lastPlayerPos = playerPos;
            bool movingAway = false;
            if (playerMove.sqrMagnitude > 0.0004f && dist > slowDownDistance)
            {
                Vector3 toBima = Vector3.ProjectOnPlane(bimaPos - playerPos, Vector3.up).normalized;
                Vector3 moveDir = Vector3.ProjectOnPlane(playerMove, Vector3.up).normalized;
                movingAway = Vector3.Dot(moveDir, toBima) < -0.35f;
            }
            wrongDirTimer = movingAway ? wrongDirTimer + Time.deltaTime : Mathf.Max(0f, wrongDirTimer - Time.deltaTime * 1.5f);

            // Hysteresis transitions for waitingForGuidance
            if (!waitingForGuidance && (dist > stopDistance || wrongDirTimer >= wrongDirectionDelay))
            {
                waitingForGuidance = true;
                wrongDirTimer = 0f;
                TryShowGuidanceLine(false);
            }
            else if (waitingForGuidance && dist <= resumeDistance)
            {
                waitingForGuidance = false;
                wrongDirTimer = 0f;
                TryShowGuidanceLine(true);
            }

            if (waitingForGuidance)
            {
                bima.isStopped = true;
                Face(bima.transform, playerPos);
                if (Time.time - lastReminderTime >= reminderInterval)
                {
                    TryShowGuidanceLine(false);
                }
            }
            else
            {
                bima.isStopped = false;
                if (dist > slowDownDistance)
                {
                    float t = Mathf.InverseLerp(slowDownDistance, stopDistance, dist);
                    bima.speed = Mathf.Lerp(escortSpeed, escortSpeed * 0.45f, t);
                }
                else if (escortGait != null) escortGait.Pace(bima, escortSpeed, true);
                else bima.speed = escortSpeed;
                WalkTo(canteenTarget.transform.position);
            }
        }

        private void TryShowGuidanceLine(bool resuming)
        {
            if (director.IsModal || BullyingGame.UI.LoadingScreenController.Instance != null && BullyingGame.UI.LoadingScreenController.Instance.IsLoading)
                return;
            if (Time.time - lastGuidanceTime < (resuming ? 2.5f : dialogueCooldown)) return;
            lastGuidanceTime = Time.time;
            lastReminderTime = Time.time;
            string line = resuming
                ? guidanceResumeLine
                : (guidanceLines != null && guidanceLines.Length > 0
                    ? guidanceLines[guidanceLineIndex++ % guidanceLines.Length]
                    : "Eh, Ji! Kantinnya lewat sini.");
            if (!string.IsNullOrEmpty(line))
                director.LibraryView?.ShowCompanionGuidance("Bima", line, dialogueDuration);
        }

        private bool EnsureDoorsOpenForAgent(Transform agentTransform)
        {
            bool waitingForSwing = false;
            foreach (var door in SwingDoor.ActiveDoors)
            {
                if (door == null || !door.CanInteract()) continue;
                float sqr = (door.DoorwayPosition - agentTransform.position - Vector3.up).sqrMagnitude;
                if (sqr < 2.6f * 2.6f)
                {
                    if (!door.IsOpeningOrOpen) door.Open();
                    if (!door.IsOpen) waitingForSwing = true;
                }
            }
            return waitingForSwing;
        }

        private bool HasClearCatchLine(Vector3 pursuerPos, Vector3 playerPos)
        {
            Vector3 start = pursuerPos + Vector3.up * 1.1f;
            Vector3 end = playerPos + Vector3.up * 1.1f;
            Vector3 delta = end - start;
            float dist = delta.magnitude;
            if (dist < 0.05f) return true;
            foreach (var hit in Physics.RaycastAll(start, delta / dist, dist, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.transform == director.Player.transform || hit.transform.IsChildOf(director.Player.transform)) continue;
                if (incidentProps?.Pursuer != null && (hit.transform == incidentProps.Pursuer.transform || hit.transform.IsChildOf(incidentProps.Pursuer.transform))) continue;
                if (hit.collider is CharacterController || hit.collider is CapsuleCollider) continue;
                return false;
            }
            return true;
        }

        static void Face(Transform actor, Vector3 point)
        {
            var direction = Vector3.ProjectOnPlane(point - actor.position, Vector3.up);
            if (direction.sqrMagnitude > .01f)
                actor.rotation = Quaternion.RotateTowards(actor.rotation, Quaternion.LookRotation(direction), 270f * Time.deltaTime);
        }

        public void AskStudent()
        {
            if (!CanAsk || director.IsModal) return;
            int i = director.Progress.corridorInterviews == 0 ? 0 : 2;
            var student = corridorStudents[i];
            var player = director.Player.transform.position;
            student.transform.LookAt(new Vector3(player.x, student.transform.position.y, player.z));
            BeginShot(student.transform);
            director.CorridorExchange(Questions[i], Answers[i],
                () => student.CrossFadeInFixedTime("Base Layer.Talking", .15f),
                () => {
                    student.CrossFadeInFixedTime("Base Layer.Idle", .15f);
                    director.Progress.corridorInterviews++;
                    director.Save();
                });
        }

        private Transform LunchHand => director.Player.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.LeftHand);

        internal void TakeLunch() => incidentProps.PlaceLunch(director.Point("P5").transform.position, LunchHand);

        internal void ResetSearch()
        {
            incidentProps.AfterIncident(false);
            incidentProps.PlaceLunch(director.Point("P5").transform.position);
        }

        private bool chaseFirstStep;
        private bool showingChaseIntro;

        internal IEnumerator ChaseIntro(LevelOneView view, System.Action resume)
        {
            var pursuer = incidentProps.Pursuer;
            EndShot();
            var memet = pursuer.transform;
            var raka = incidentProps.Raka;
            var player = director.Player.transform;
            // GardenDialogueBlends cuts across campus. Only the local camera moves.
            var rig = new GameObject("Level01 - Seruan Memet");
            rig.transform.SetParent(transform, false);
            var shot = rig.AddComponent<CinemachineCamera>();
            var lens = shot.Lens;
            lens.FieldOfView = 42f;
            shot.Lens = lens;
            var pair = (memet.position + raka.position) * .5f;
            var side = Vector3.Cross(Vector3.up, memet.position - raka.position).normalized;
            if (Vector3.Dot(side, player.position - pair) < 0f) side = -side;
            var start = pair + side * 2.85f + Vector3.up * 1.35f;
            var end = memet.position + side * 2.18f + Vector3.up * 1.24f;
            var facing = memet.rotation;
            var callDirection = Vector3.ProjectOnPlane(player.position - memet.position, Vector3.up);
            var callRotation = Quaternion.LookRotation(callDirection);
            var focus = pair + Vector3.up * 1.04f;
            var close = memet.position + Vector3.up * 1.21f;
            rig.transform.SetPositionAndRotation(start, Quaternion.LookRotation(focus - start));
            shot.Priority = 1100;
            showingChaseIntro = true;
            try
            {
                view.HideGuidanceToast();
                view.SetGameplayVisible(false);
                view.Caption("Raka", "Met, udahlah. Jangan bikin masalah lagi.");
                ShoutFrom(raka, "01-Raka", true);
                bool called = false;
                for (float t = 0; t < 5.6f; t += Time.unscaledDeltaTime)
                {
                    float push = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(2.4f, 4.6f, t));
                    var position = Vector3.Lerp(start, end, push);
                    var aim = Vector3.Lerp(focus, close, push);
                    rig.transform.SetPositionAndRotation(position, Quaternion.LookRotation(aim - position));
                    if (t < 5.25f)
                        memet.rotation = Quaternion.Slerp(facing, callRotation,
                            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(2.75f, 3.4f, t)));
                    if (!called && t >= 3.3f)
                    {
                        called = true;
                        view.Caption("Memet", "Woy! Tunggu dulu, Ji!");
                        ShoutFrom(memet, "02-Memet", true);
                    }
                    if (!chaseFirstStep && t >= 5.25f && pursuer.isActiveAndEnabled && pursuer.isOnNavMesh)
                    {
                        chaseFirstStep = true;
                        pursuer.speed = chaseSpeedBeforeLunch;
                        pursuer.isStopped = false;
                        pursuer.SetDestination(player.position);
                    }
                    yield return null;
                }
            }
            finally
            {
                showingChaseIntro = false;
                chaseFirstStep = false;
                if (shot) shot.Priority = -1000;
                if (rig) Destroy(rig);
            }
            StartChaseGrace();
            resume();
        }

        void ApproachLunch()
        {
            if (pickingUp) return;
            var delta = Vector3.ProjectOnPlane(incidentProps.PickupPosition - bima.transform.position, Vector3.up);
            if (delta.sqrMagnitude > .35f * .35f)
            {
                if (!approachingDesk)
                {
                    originalStoppingDistance = bima.stoppingDistance;
                    approachingDesk = true;
                    bima.stoppingDistance = .08f;
                }
                bima.isStopped = false;
                WalkTo(incidentProps.PickupPosition);
                return;
            }
            bima.isStopped = true;
            bima.ResetPath();
            if (approachingDesk)
            {
                bima.stoppingDistance = originalStoppingDistance;
                approachingDesk = false;
            }
            StartCoroutine(PackLunch());
        }

        private bool approachingDesk;
        private float originalStoppingDistance;

        IEnumerator PackLunch()
        {
            pickingUp = true;
            yield return incidentProps.PickUp();
            director.Progress.bimaPackedLunch = true;
            pickingUp = false;
            director.Save();
        }

        void WalkTo(Vector3 destination)
        {
            var filter = new NavMeshQueryFilter { agentTypeID = bima.agentTypeID, areaMask = bima.areaMask };
            if (!NavMesh.SamplePosition(destination, out var position, 2f, filter)) return;
            bima.SetDestination(position.position);

            OpenNearbyDoor(classroomExit);
        }

        void OpenNearbyDoor(SwingDoor door)
        {
            if (door != null && door.CanInteract() &&
                (door.DoorwayPosition - bima.transform.position - Vector3.up).sqrMagnitude < 2.5f * 2.5f)
                door.Open();
        }

        public void StartIncident()
        {
            if (playing || director.IsModal || director.Step?.id != "incident" ||
                !CanInteract(director.Target) || !director.IsReachable(director.Target)) return;
            playing = true;
            director.BeginIncident();
            StartCoroutine(PlayIncident());
        }

        const string ReturnScene = "Assets/_Game/Scenes/Levels/Level_01/cutscene/BekalKembali.unity";

        internal IEnumerator PlayReturnScene(System.Action<bool> finished) =>
            PlaySchoolCutscene(ReturnScene, "Cutscene Botol Bima", false, finished);

        IEnumerator PlayIncident() => PlaySchoolCutscene(incidentScene, timelineName, true, Finish);

        IEnumerator PlaySchoolCutscene(string scenePath, string directorName, bool theft, System.Action<bool> finished)
        {
            if (!Application.CanStreamedLevelBeLoaded(scenePath))
            {
                Debug.LogError("Cutscene is missing from the build scene list: " + scenePath);
                finished(false);
                yield break;
            }
            if (bima.isOnNavMesh) bima.isStopped = true;

            // The school floor is switched off below, so Aji has to be standing on it first.
            for (float wait = 0f; !director.PlayerGrounded && wait < 1.5f; wait += Time.unscaledDeltaTime)
                yield return null;

            using var wipe = new SpiralPuzzleWipe(transform);
            yield return wipe.Close();
            yield return null;

            // Swap environments and cameras while covered.
            var hub = gameObject.scene;
            var school = gameplayEnvironment != null ? gameplayEnvironment.gameObject : null;
            var schoolRenderers = school != null ? school.GetComponentsInChildren<Renderer>()
                .Where(renderer => renderer.enabled && !renderer.forceRenderingOff).ToArray() : System.Array.Empty<Renderer>();
            var schoolLights = school != null ? school.GetComponentsInChildren<Light>()
                .Where(light => light.enabled).ToArray() : System.Array.Empty<Light>();
            var schoolVolumes = school != null ? school.GetComponentsInChildren<UnityEngine.Rendering.Volume>()
                .Where(volume => volume.enabled).ToArray() : System.Array.Empty<UnityEngine.Rendering.Volume>();
            var schoolProbes = school != null ? school.GetComponentsInChildren<ReflectionProbe>()
                .Where(probe => probe.enabled).ToArray() : System.Array.Empty<ReflectionProbe>();
            var schoolColliders = school != null ? school.GetComponentsInChildren<Collider>()
                .Where(collider => collider.enabled).ToArray() : System.Array.Empty<Collider>();
            // Keep the gameplay NavMeshSurface loaded while hiding the overlapping campus.
            foreach (var renderer in schoolRenderers) renderer.forceRenderingOff = true;
            foreach (var light in schoolLights) light.enabled = false;
            foreach (var volume in schoolVolumes) volume.enabled = false;
            foreach (var probe in schoolProbes) probe.enabled = false;
            foreach (var collider in schoolColliders) collider.enabled = false;

            var renderers = cinematicStandIns.Where(actor => actor)
                .Concat(theft ? System.Array.Empty<GameObject>() : hub.GetRootGameObjects()
                    .Where(root => root.name == "[03] CHARACTERS" || root.name == "[02] PLAYER"))
                .SelectMany(actor => actor.GetComponentsInChildren<Renderer>())
                .Where(renderer => renderer.enabled).Distinct().ToArray();
            foreach (var renderer in renderers) renderer.enabled = false;

            var gameplayCamera = UnityEngine.Camera.main;
            var gameplayBrain = gameplayCamera != null ? gameplayCamera.GetComponent<CinemachineBrain>() : null;
            var gameplayListener = gameplayCamera != null ? gameplayCamera.GetComponent<AudioListener>() : null;
            bool brainWasEnabled = gameplayBrain != null && gameplayBrain.enabled;
            bool listenerWasEnabled = gameplayListener != null && gameplayListener.enabled;
            if (gameplayCamera != null) gameplayCamera.enabled = false;
            if (brainWasEnabled) gameplayBrain.enabled = false;
            if (listenerWasEnabled) gameplayListener.enabled = false;

            AsyncOperation load = null;
            try { load = SceneManager.LoadSceneAsync(scenePath, LoadSceneMode.Additive); }
            catch (System.Exception exception) { Debug.LogException(exception); }
            if (load != null) yield return load;
            var scene = SceneManager.GetSceneByPath(scenePath);
            var timeline = scene.IsValid() && scene.isLoaded
                ? scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<PlayableDirector>())
                    .FirstOrDefault(candidate => candidate.name == directorName)
                : null;
            bool completed = false;
            bool revealed = false;
            if (scene.IsValid() && scene.isLoaded && SceneManager.SetActiveScene(scene))
            {
                var cutsceneEnvironment = scene.GetRootGameObjects()
                    .Select(root => root.GetComponent<AreaSekolahGraphicsController>())
                    .FirstOrDefault(graphics => graphics != null && graphics.gameObject.activeInHierarchy);
                cutsceneEnvironment?.ApplyGraphicsMode();
            }
            var brain = timeline?.playableAsset?.outputs
                .Where(output => output.outputTargetType == typeof(CinemachineBrain))
                .Select(output => timeline.GetGenericBinding(output.sourceObject) as CinemachineBrain)
                .FirstOrDefault();
            if (brain != null && brain.gameObject.scene == scene && brain.isActiveAndEnabled &&
                brain.TryGetComponent<UnityEngine.Camera>(out var cutsceneCamera) && cutsceneCamera.isActiveAndEnabled &&
                timeline.duration > 0 && !double.IsInfinity(timeline.duration))
            {
                timeline.timeUpdateMode = DirectorUpdateMode.UnscaledGameTime;
                timeline.extrapolationMode = DirectorWrapMode.Hold;
                double duration = timeline.duration;
                if (theft) incidentProps?.PlayTimeline(timeline);

                // Keep the gameplay scene's virtual cameras out of the cutscene brain's camera queue.
                brain.ChannelMask = OutputChannels.Channel08;
                foreach (var camera in scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<CinemachineVirtualCameraBase>(true)))
                {
                    camera.OutputChannel = OutputChannels.Channel08;
                    camera.PreviousStateIsValid = false;
                }

                // Evaluate the opening Timeline shot and resolve the Cinemachine blend before uncovering.
                var cameraUpdate = brain.UpdateMethod;
                brain.UpdateMethod = CinemachineBrain.UpdateMethods.ManualUpdate;
                timeline.Play();
                timeline.Pause();
                const double firstSample = 1.0 / 120.0;
                timeline.time = System.Math.Min(firstSample, duration * .5);
                timeline.Evaluate();
                brain.ManualUpdate(Time.frameCount, 0f);
                brain.UpdateMethod = cameraUpdate;
                yield return null;

                if (brain.ActiveVirtualCamera != null)
                {
                    timeline.Resume();
                    double deadline = Time.unscaledTimeAsDouble + duration + 5;
                    yield return wipe.Reveal();
                    revealed = true;

                    double end = duration - .04;
                    bool coverReturn = !theft || useTransitionOnReturn;
                    double coverAt = coverReturn ? end - WordPuzzleSpiral.LockTime : end;
                    while (timeline.state == PlayState.Playing && timeline.time < coverAt &&
                        Time.unscaledTimeAsDouble < deadline)
                        yield return null;

                    if (coverReturn)
                    {
                        yield return wipe.Close();
                        revealed = false;
                    }
                    while (timeline.state == PlayState.Playing && timeline.time < end &&
                        Time.unscaledTimeAsDouble < deadline)
                        yield return null;
                    completed = timeline.time >= end;
                }
                timeline.Stop();
            }
            if (theft && incidentProps != null)
            {
                if (completed) incidentProps.AfterIncident(director.Progress.bottleTaken);
                else incidentProps.Carry();
            }
            if (!completed) Debug.LogWarning("Timeline did not complete: " + scenePath);
            if (hub.IsValid() && hub.isLoaded) SceneManager.SetActiveScene(hub);
            if (scene.IsValid() && scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
            foreach (var renderer in schoolRenderers) if (renderer != null) renderer.forceRenderingOff = false;
            foreach (var light in schoolLights) if (light != null) light.enabled = true;
            foreach (var volume in schoolVolumes) if (volume != null) volume.enabled = true;
            foreach (var probe in schoolProbes) if (probe != null) probe.enabled = true;
            foreach (var collider in schoolColliders) if (collider != null) collider.enabled = true;
            if (gameplayEnvironment != null) gameplayEnvironment.ApplyGraphicsMode();
            if (gameplayCamera != null) gameplayCamera.enabled = true;
            if (brainWasEnabled && gameplayBrain != null) gameplayBrain.enabled = true;
            if (listenerWasEnabled && gameplayListener != null) gameplayListener.enabled = true;
            foreach (var renderer in renderers) if (renderer != null) renderer.enabled = true;

            // Allow one frame for Cinemachine to restore the gameplay camera.
            yield return null;
            if (!revealed) yield return wipe.Reveal();

            finished(completed);
        }

        void Finish(bool completed)
        {
            playing = false;
            director.FinishIncident(completed);
        }
    }
}
