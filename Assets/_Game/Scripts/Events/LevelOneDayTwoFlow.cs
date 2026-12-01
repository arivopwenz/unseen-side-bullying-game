using System.Collections;
using System.Linq;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using BullyingGame.UI;
using BullyingGame.Interaction;

namespace BullyingGame.LevelOne
{
    public class LevelOneDayTwoFlow : MonoBehaviour
    {
        [Header("Day two route")]
        [SerializeField] private LevelOneDirector director;
        [SerializeField] private NavMeshAgent bima;
        [SerializeField] private Vector3[] libraryRoute;
        public bool HasLibraryRoute => libraryRoute?.Length > 0;
        private int libraryWaypoint;
        private int requestedLibraryWaypoint = -1;
        private const float LibraryChoiceSeconds = 40f;
        [SerializeField] private Transform libraryMemet;
        [SerializeField] private Transform libraryEncounterPoint;
        [SerializeField] private PlayableDirector libraryEncounter;
        [SerializeField] private Animator timelineMemet;
        [SerializeField] private Transform libraryMemetMover;
        [SerializeField] private Vector3 libraryMemetEndLocal = new Vector3(31.7358303f, .00819456577f, -53.2630081f);
        [SerializeField] private CinemachineCamera libraryQuizCamera;
        private PrioritySettings libraryQuizPreviousPriority;
        private bool libraryQuizCameraActive;
        [SerializeField] private NavMeshAgent timelineMemetAgent;
        [SerializeField] private GameObject glassesModel;
        [SerializeField] private PlayableDirector libraryArrival, libraryFailure;
        [SerializeField] private Transform[] librarySearchWaypoints;
        [SerializeField] private Vector3[] searchOffsets =
        {
            new Vector3(1.5f, 0, -1.5f), new Vector3(3.5f, 0, -3f),
            new Vector3(1.5f, 0, -5f), new Vector3(4.5f, 0, -6f)
        };
        Transform[] searchPoints;
        Transform libraryDestination;
        GameObject glasses;
        int checkedSites;
        int inspectedLibrarySites, foundGlassesIndex = -1;
        bool libraryEncounterSeen;
        Vector3 libraryMemetEndPosition;
        Quaternion libraryMemetEndRotation;
        bool libraryStarted, awaitingLibraryEncounter, permissionGranted, holdingGlasses, libraryDone;
        Transform glassesLocation;
        internal bool LibraryActive => HasLibraryRoute && director.Step?.id == "incident";
        internal Transform LibraryTarget { get; private set; }
        internal string LibraryPrompt => !libraryStarted || awaitingLibraryEncounter || libraryDone || LibraryTarget == null ||
            Vector3.Distance(LibraryTarget.position, director.Player.transform.position) > 2f ? "" :
            holdingGlasses ? "Kembalikan kacamata" : permissionGranted ? "Ambil kacamata" : "Periksa titik";
        internal Transform LibraryGuide => bima.transform;
        internal string LibraryObjective => libraryDone ? "Kacamata Radit sudah kembali." :
            holdingGlasses ? "Kembalikan kacamata ke Radit." : permissionGranted ? "Ambil kacamata Radit." :
            awaitingLibraryEncounter ? "Dekati titik pertemuan di perpustakaan." :
            libraryStarted ? $"Cari kacamata Radit ({checkedSites}/4)." : "Ikuti Radit menuju perpustakaan.";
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
        private BullyingGame.Prologue.PrologueDialogueShot currentShot;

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
            currentShot.EnterLevelShot(other != null ? other : director.Player.transform, conversationCamera);
        }

        internal void BeginStoryShot()
        {
            var teacher = director.Step.id == "report" ? GameObject.Find("IbuGuru_Kelas") : null;
            if (director.Step.id == "words") { BeginShot(incidentProps.Pursuer.transform); return; }
            BeginShot(teacher != null ? teacher.transform : bima.transform);
        }

        internal void EndShot()
        {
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
            : waitingForGuidance ? "Kembali mengikuti Bima." : "Ikuti Bima menuju kantin.";
        [SerializeField] private SwingDoor classroomExit;
        [SerializeField] private SwingDoor reportClassroomDoor;
        [SerializeField] private LevelOneIncidentProps incidentProps;
        [SerializeField] private GameObject[] cinematicStandIns;
        [Header("L01-C01")]
        [SerializeField] private string incidentScene;
        [SerializeField] private AreaSekolahGraphicsController gameplayEnvironment;
        [SerializeField] private string timelineName = "Timeline Canteen";
        [SerializeField] private BullyingGame.UI.Transitions.CircularPuzzleTransitionController cutsceneTransition;
        [SerializeField] private bool useTransitionOnReturn = true;
        bool playing, incidentZoneOccupied, propsInitialized, pickingUp;
        bool waitingForGuidance, bottleHintShown, jumpHintShown, shelterHintShown, memetRetreating;
        float wrongDirTimer, lastGuidanceTime = -99f, lastReminderTime = -99f, chaseGraceUntil = -1f, bottleSearchTimer;
        int guidanceLineIndex;
        Vector3 lastPlayerPos;
        readonly System.Collections.Generic.HashSet<LevelOneSafeZone> activeSafeZones = new System.Collections.Generic.HashSet<LevelOneSafeZone>();
        Animator bimaAnimator;
        static readonly int Speed = Animator.StringToHash("Speed");
        string lastStep, placedStep;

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
                director.LibraryView?.ShowCompanionGuidance("Ibu Kantin", "Kamu aman di sini. Lanjutkan ambil bekal Bima di kelas 8B saat jalan aman.", 4f);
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
                    label = "Area Taman · Dekat Pohon Besar";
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

        internal void StartChaseGrace()
        {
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
                    timelineMemet.gameObject.SetActive(false);
                }
            }
            var animator = bima.GetComponentInChildren<Animator>();
            if (animator != null && animator.parameters.Any(parameter =>
                    parameter.nameHash == Speed && parameter.type == AnimatorControllerParameterType.Float))
                bimaAnimator = animator;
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
            if (progress.librarySearchStarted || libraryWaypoint == libraryRoute.Length)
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
            for (int i = 0; i < searchPoints.Length; i++)
                if ((inspectedLibrarySites & (1 << i)) != 0)
                {
                    checkedSites++;
                    if (i == foundGlassesIndex) glassesLocation = searchPoints[i];
                    searchPoints[i] = null;
                }
            if (glassesLocation == null || libraryDone) return;
            if (!holdingGlasses) SpawnLibraryGlasses();
            awaitingLibraryEncounter = !permissionGranted;
            LibraryTarget = holdingGlasses ? bima.transform : awaitingLibraryEncounter ?
                (libraryEncounterPoint != null ? libraryEncounterPoint : glassesLocation) : glassesLocation;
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
            progress.libraryEncounterSeen = libraryEncounterSeen;
            progress.libraryPermission = permissionGranted;
            progress.libraryHolding = holdingGlasses;
            progress.libraryDone = libraryDone;
            if (libraryEncounterSeen && libraryMemet != null)
            {
                progress.libraryMemetEndAnchored = true;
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
            if (!bima.isOnNavMesh) return;
            bool paused = director.IsModal;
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
            if (bimaAnimator != null)
                bimaAnimator.SetFloat(Speed, bima.isStopped ? 0f : bima.velocity.magnitude, .15f, Time.deltaTime);
            if (!libraryStarted)
            {
                if (libraryDestination == null)
                {
                    libraryDestination = new GameObject("Tujuan perpustakaan").transform;
                    libraryDestination.SetParent(transform);
                    libraryDestination.position = libraryRoute[^1];
                }
                LibraryTarget = libraryDestination;
                if (!paused && libraryWaypoint == libraryRoute.Length &&
                    Vector3.Distance(director.Player.transform.position, libraryDestination.position) <= 3f)
                    StartCoroutine(BeginLibrarySearch());
            }
            else if (!paused && !permissionGranted && checkedSites < 4 && LibraryTarget == null)
                LibraryTarget = searchPoints.Where(point => point != null)
                    .OrderBy(point => (point.position - director.Player.transform.position).sqrMagnitude).FirstOrDefault();
            else if (!paused && awaitingLibraryEncounter &&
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
                if (bimaAnimator != null) bimaAnimator.SetFloat(Speed, 0f, .15f, Time.deltaTime);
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
            if (bimaAnimator != null) bimaAnimator.SetFloat(Speed, speed, .15f, Time.deltaTime);
            if ((actor.position - end).sqrMagnitude <= .0001f) bima.CompleteOffMeshLink();
        }

        IEnumerator BeginLibrarySearch()
        {
            libraryStarted = true;
            LibraryTarget = null;
            director.OpenLibraryModal();
            BuildLibrarySearchPoints(libraryRoute[^1]);
            director.Save();
            yield return PlayLibraryTimeline(libraryArrival);
            director.LibraryView.ShowLines(new[] { "Radit: Memet mengambil kacamataku, Ji. Terakhir kulihat dia ke arah rak buku.",
                "Aji: Aku cek tempat-tempat di sekitar rak, ya." }, director.CloseLibraryModal);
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

        void SpawnLibraryGlasses()
        {
            if (glassesModel != null && glasses == null)
                glasses = Instantiate(glassesModel, glassesLocation.position + Vector3.up * .12f, Quaternion.identity);
        }

        internal void InspectLibrary()
        {
            if (!libraryStarted || libraryDone || string.IsNullOrEmpty(LibraryPrompt)) return;
            var view = director.LibraryView;
            director.OpenLibraryModal();
            if (holdingGlasses)
            {
                holdingGlasses = false;
                libraryDone = true;
                LibraryTarget = null;
                if (glasses != null) Destroy(glasses);
                director.Save();
                BeginShot(bima.transform);
                view.ShowLines(new[] { "Aji: Dit, ini kacamatamu.", "Radit: Sekarang aku bisa baca lagi. Makasih, Ji." }, director.CloseLibraryModal);
                return;
            }
            if (permissionGranted)
            {
                holdingGlasses = true;
                if (glasses != null) glasses.SetActive(false);
                LibraryTarget = bima.transform;
                director.Save();
                director.CloseLibraryModal();
                return;
            }
            int site = System.Array.IndexOf(searchPoints, LibraryTarget);
            inspectedLibrarySites |= 1 << site;
            searchPoints[site] = null;
            if (++checkedSites < 4)
            {
                LibraryTarget = null;
                director.Save();
                view.ShowLines(new[] { "Aji: Kacamatanya tidak ada di sini. Coba tempat lain." }, director.CloseLibraryModal);
                return;
            }
            glassesLocation = LibraryTarget;
            foundGlassesIndex = site;
            SpawnLibraryGlasses();
            director.Save();
            if (libraryEncounterPoint == null)
            {
                StartCoroutine(BeginLibraryEncounter());
                return;
            }
            awaitingLibraryEncounter = true;
            LibraryTarget = libraryEncounterPoint;
            view.ShowLines(new[] { "Aji: Itu kacamatanya! Aku dekati dari sisi rak." }, director.CloseLibraryModal);
        }

        IEnumerator BeginLibraryEncounter()
        {
            var view = director.LibraryView;
            view.HideModal();
            view.SetGameplayVisible(false);
            if (libraryEncounterSeen && libraryMemet != null)
            {
                PlaceMemetAtEncounterEnd();
            }
            else if (libraryEncounter != null && libraryEncounter.playableAsset != null &&
                libraryEncounter.gameObject.activeInHierarchy && timelineMemet != null)
            {
                if (timelineMemetAgent != null) timelineMemetAgent.enabled = false;
                timelineMemet.gameObject.SetActive(true);
                libraryMemet = timelineMemet.transform;
                libraryEncounter.extrapolationMode = DirectorWrapMode.Hold;
                libraryEncounter.time = 0;
                libraryEncounter.Play();
                yield return null;
                while (libraryEncounter.state == PlayState.Playing &&
                       libraryEncounter.time < libraryEncounter.duration - .001)
                    yield return null;
                Vector3 localPosition = libraryMemet.localPosition;
                Quaternion localRotation = libraryMemet.localRotation;
                Quaternion moverRotation = libraryMemetMover != null ? libraryMemetMover.localRotation : Quaternion.identity;
                libraryEncounter.Stop();
                if (libraryMemetMover != null)
                    libraryMemetMover.SetLocalPositionAndRotation(libraryMemetEndLocal, moverRotation);
                libraryMemet.SetLocalPositionAndRotation(localPosition, localRotation);
            }
            else if (libraryMemet != null)
            {
                var stand = libraryEncounterPoint != null ? libraryEncounterPoint.position :
                    LibraryTarget.position + Vector3.right * 1.3f;
                if (NavMesh.SamplePosition(stand, out var hit, .8f, NavMesh.AllAreas)) stand = hit.position;
                libraryMemet.position = stand;
                libraryMemet.gameObject.SetActive(true);
            }
            if (!libraryEncounterSeen && libraryMemet != null)
            {
                libraryMemetEndPosition = libraryMemet.position;
                libraryMemetEndRotation = libraryMemet.rotation;
                libraryEncounterSeen = true;
            }
            director.Save();
            BeginLibraryQuizShot();
            view.ShowLines(new[] { "Memet: Tunggu, Ji. Radit belum selesai ngerjain rangkumanku." }, () =>
                view.ShowDialogueQuestCard("Pilih respons Aji untuk membantu Radit.", () => LibraryQuestion(0, 3, LibraryChoiceSeconds)));
        }

        void PlaceMemetAtEncounterEnd()
        {
            if (libraryMemet == null) return;
            libraryMemet.gameObject.SetActive(true);
            if (libraryMemetMover != null) libraryMemetMover.localPosition = libraryMemetEndLocal;
            libraryMemet.SetPositionAndRotation(libraryMemetEndPosition, libraryMemetEndRotation);
        }

        void BeginLibraryQuizShot()
        {
            if (libraryQuizCamera == null)
            {
                BeginShot(libraryMemet);
                return;
            }
            EndShot();
            libraryQuizPreviousPriority = libraryQuizCamera.Priority;
            libraryQuizCamera.PreviousStateIsValid = false;
            libraryQuizCamera.Priority = 1000;
            libraryQuizCameraActive = true;
        }

        void LibraryQuestion(int round, int lives, float seconds)
        {
            var view = director.LibraryView;
            string[] answers = round == 0
                ? new[] { "Aku kerjakan tugasmu saja.", "Itu tugasmu, Met. Radit perlu kacamatanya untuk membaca.", "Biar Radit kerjakan dulu.", "Simpan saja kacamatanya." }
                : new[] { "Aku mau Radit bisa baca lagi. Kita bisa bicara baik-baik.", "Biar semua orang tahu dan menertawakanmu.", "Kalau begitu aku ambil barangmu juga.", "Aku diam saja dan pergi." };
            string reason = round == 0 ? "Menukar kacamata dengan tugas membuat pemaksaan tetap berlangsung."
                : "Ancaman dan ejekan memperkeruh keadaan. Fokus pada kebutuhan Radit.";
            view.ShowDirectionalChoices(
                round == 0 ? "Memet: Kalau kacamatanya kamu ambil, siapa yang kerjakan tugasku?" : "Memet: Kamu mau bikin aku malu?",
                answers, lives, seconds, LibraryChoiceSeconds, (choice, remaining) =>
                {
                    if (choice < 0)
                    {
                        StartCoroutine(LibraryRetry("Waktu habis sebelum Aji menyelesaikan percakapan.", QuestFailureReason.TimeExpired));
                        return;
                    }
                    if (choice == (round == 0 ? 1 : 0))
                    {
                        if (round == 0) LibraryQuestion(1, lives, remaining);
                        else view.ShowLines(new[] { "Memet: Ya sudah, ambil sendiri. Aku pergi." }, () => StartCoroutine(LibraryWalkout()));
                    }
                    else if (lives > 1) view.ShowLines(new[] { reason }, () => LibraryQuestion(round, lives - 1, remaining));
                    else StartCoroutine(LibraryRetry(reason, QuestFailureReason.AttemptsExhausted));
                });
        }

        IEnumerator LibraryWalkout()
        {
            EndShot();
            if (libraryMemet != null)
            {
                var end = libraryMemet.position - libraryMemet.forward * 2f;
                if (NavMesh.SamplePosition(end, out var hit, 1f, NavMesh.AllAreas) &&
                    !NavMesh.Raycast(libraryMemet.position, hit.position, out _, NavMesh.AllAreas))
                {
                    var heading = Vector3.ProjectOnPlane(hit.position - libraryMemet.position, Vector3.up);
                    if (heading.sqrMagnitude > .001f) libraryMemet.rotation = Quaternion.LookRotation(heading);
                    while ((libraryMemet.position - hit.position).sqrMagnitude > .01f)
                    {
                        libraryMemet.position = Vector3.MoveTowards(libraryMemet.position, hit.position, 2f * Time.deltaTime);
                        yield return null;
                    }
                }
                libraryMemet.gameObject.SetActive(false);
            }
            permissionGranted = true;
            director.Save();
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
                    QuestFailureType.Word,
                    failReason,
                    () =>
                    {
                        BeginShot(libraryMemet);
                        LibraryQuestion(0, 3, LibraryChoiceSeconds);
                        return true;
                    },
                    reason,
                    () => EndShot());
                if (shown) yield break;
            }
            director.LibraryView.ShowLines(new[] { "Quest Kata gagal. " + reason }, () =>
            {
                BeginLibraryQuizShot();
                LibraryQuestion(0, 3, LibraryChoiceSeconds);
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
                    jumpHintShown = false;
                }
                lastStep = step;
            }
            if (director.IsModal || target == null)
            {
                if (bima.isOnNavMesh) bima.isStopped = true;
                if (bimaAnimator != null) bimaAnimator.SetFloat(Speed, 0);
                GroundMarker.ClearTarget();
                Minimap.ClearMissionTarget();
                if (director.IsModal) director.LibraryView?.HideGuidanceToast();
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
                        director.LibraryView?.ShowCompanionGuidance("Aji", "Coba lihat di atas tumpukan peti dekat pohon besar di taman.", 4f);
                }
                if (!jumpHintShown && distToBottle <= 6.5f)
                {
                    jumpHintShown = true;
                    director.LibraryView?.ShowCompanionGuidance("Kontrol", "Gunakan [Spasi] / [A] untuk melompat ke atas peti.", 4f);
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
                        if (bimaAnimator != null) bimaAnimator.SetFloat(Speed, bima.velocity.magnitude, .15f, Time.deltaTime);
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
                bima.speed = escortSpeed;
                bima.isStopped = false;
                Vector3 playerPosition = director.Player.transform.position;
                WalkTo(playerPosition);
                OpenNearbyDoor(reportClassroomDoor);
            }
            else
            {
                bima.isStopped = true;
                if (step == "greet") Face(bima.transform, director.Player.transform.position);
                if (placedStep != "pillar" && (step == "clue" || step == "words" || step == "bottle" || step == "return"))
                {
                    if (NavMesh.SamplePosition(director.Point("Bench").transform.position + Vector3.right * 1.4f, out var position, 2, NavMesh.AllAreas) &&
                        bima.Warp(position.position))
                        placedStep = "pillar";
                }
            }
            if (bimaAnimator != null) bimaAnimator.SetFloat(Speed, bima.velocity.magnitude, .15f, Time.deltaTime);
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
                else
                {
                    bima.speed = escortSpeed;
                }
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

        internal IEnumerator ChaseIntro(LevelOneView view, System.Action resume)
        {
            view.Caption("Raka", "Met, udahlah. Jangan bikin masalah lagi.");
            yield return new WaitForSecondsRealtime(1.6f);
            var pursuer = incidentProps.Pursuer;
            BeginShot(pursuer.transform, incidentProps.Raka);
            view.Caption("Memet", "Ji, tunggu dulu!");
            yield return new WaitForSecondsRealtime(1.5f);
            // Let the audience see Memet turn towards Aji before cutting back.
            chaseFirstStep = true;
            pursuer.speed = chaseSpeedBeforeLunch;
            pursuer.isStopped = false;
            pursuer.SetDestination(director.Player.transform.position);
            yield return new WaitForSecondsRealtime(.35f);
            chaseFirstStep = false;
            EndShot();
            StartChaseGrace();
            resume();
            view.ChaseCall();
        }

        void ApproachLunch()
        {
            if (pickingUp) return;
            var delta = Vector3.ProjectOnPlane(incidentProps.PickupPosition - bima.transform.position, Vector3.up);
            float reach = Mathf.Max(bima.stoppingDistance + .1f, .28f);
            if (delta.sqrMagnitude > reach * reach)
            {
                bima.isStopped = false;
                WalkTo(incidentProps.PickupPosition);
                return;
            }
            bima.isStopped = true;
            bima.ResetPath();
            StartCoroutine(PackLunch());
        }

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

        IEnumerator PlayIncident()
        {
            if (!Application.CanStreamedLevelBeLoaded(incidentScene))
            {
                Debug.LogError("L01-C01 is missing from the build scene list: " + incidentScene);
                cutsceneTransition?.ResetVisuals();
                Finish(false);
                yield break;
            }
            if (bima.isOnNavMesh) bima.isStopped = true;

            // 1. Play Circular Puzzle Close WHILE gameplay & gameplayCamera are still 100% visible
            if (cutsceneTransition != null)
            {
                yield return cutsceneTransition.Close();
                if (cutsceneTransition.IsTransitionEnabled && !cutsceneTransition.IsCovered)
                {
                    Debug.LogError("[LevelOneDayTwoFlow] CircularPuzzleTransition gagal mencapai state Covered; membatalkan transisi.");
                    cutsceneTransition.ResetVisuals();
                    Finish(false);
                    yield break;
                }
                yield return null;
            }

            // 2. Now behind the opaque cover: hide overlapping campus & gameplay camera, then load BekalCutscene additively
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

            var renderers = cinematicStandIns.SelectMany(actor => actor.GetComponentsInChildren<Renderer>())
                .Where(renderer => renderer.enabled).ToArray();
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
            try { load = SceneManager.LoadSceneAsync(incidentScene, LoadSceneMode.Additive); }
            catch (System.Exception exception) { Debug.LogException(exception); }
            if (load != null) yield return load;
            var scene = SceneManager.GetSceneByPath(incidentScene);
            var timeline = scene.IsValid() && scene.isLoaded
                ? scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<PlayableDirector>())
                    .FirstOrDefault(candidate => candidate.name == timelineName)
                : null;
            bool completed = false;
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
                timeline.extrapolationMode = DirectorWrapMode.None;
                double duration = timeline.duration;
                bool stopped = false;
                void OnStopped(PlayableDirector source) => stopped = source == timeline;
                timeline.stopped += OnStopped;
                incidentProps?.PlayTimeline(timeline);

                // Prepare pose at time 0 while still covered, wait 1 frame for cutsceneCamera to render, then Reveal BEFORE Play()!
                timeline.time = 0;
                timeline.Evaluate();
                yield return null;

                if (cutsceneTransition != null && cutsceneTransition.IsCovered)
                {
                    yield return cutsceneTransition.Reveal();
                }

                timeline.Play();
                double start = Time.unscaledTimeAsDouble;
                double deadline = start + duration + 5;
                double observedTime = 0;
                while (!stopped && Time.unscaledTimeAsDouble < deadline)
                {
                    observedTime = System.Math.Max(observedTime, timeline.time);
                    yield return null;
                }
                completed = stopped && (observedTime >= duration - .35 ||
                    Time.unscaledTimeAsDouble - start >= duration - .35);
                timeline.stopped -= OnStopped;
                timeline.Stop();

                // Close transition before unloading cutscene & switching back to gameplay camera so no frame is ever without a camera
                if (cutsceneTransition != null && useTransitionOnReturn)
                {
                    yield return cutsceneTransition.Close();
                    yield return null;
                }
            }
            if (incidentProps != null)
            {
                if (completed) incidentProps.AfterIncident(director.Progress.bottleTaken);
                else incidentProps.Carry();
            }
            if (!completed) Debug.LogError("L01-C01 did not complete its authored Timeline.");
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

            // Allow one frame for gameplayCamera to render restored campus before revealing
            yield return null;
            if (cutsceneTransition != null && cutsceneTransition.IsCovered)
            {
                yield return cutsceneTransition.Reveal();
            }
            else
            {
                cutsceneTransition?.ResetVisuals();
            }

            Finish(completed);
        }

        void Finish(bool completed)
        {
            playing = false;
            director.FinishIncident(completed);
        }
    }
}
