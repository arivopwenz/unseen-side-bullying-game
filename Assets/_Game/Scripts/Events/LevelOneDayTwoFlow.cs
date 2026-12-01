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
        int checkedSites;
        int inspectedLibrarySites, foundGlassesIndex = -1;
        bool libraryEncounterSeen;
        Vector3 libraryMemetEndPosition;
        Quaternion libraryMemetEndRotation;
        bool libraryStarted, awaitingLibraryEncounter, permissionGranted, holdingGlasses, libraryDone;
        Transform glassesLocation;
        internal bool LibraryActive => HasLibraryRoute && director.Step?.id == "incident";
        internal Transform LibraryTarget { get; private set; }
        internal string LibraryPrompt
        {
            get
            {
                if (!libraryStarted || awaitingLibraryEncounter || libraryChapterComplete || LibraryTarget == null) return "";
                float range = permissionGranted && !holdingGlasses && !libraryDone ? 1.05f : 2f;
                if ((LibraryTarget.position - director.Player.transform.position).sqrMagnitude > range * range) return "";
                if (libraryDone) return libraryClassArrived ? "Bicara dengan Memet" : "";
                return holdingGlasses ? "Kembalikan kacamata" : permissionGranted ? "Ambil kacamata" : "Periksa titik";
            }
        }
        internal Transform LibraryGuide => bima.transform;
        internal string LibraryObjective => libraryChapterComplete ? "Chapter 2 Bagian 1 selesai." :
            libraryClassArrived ? "Bicara dengan Memet di kelas." :
            libraryDone ? "Ikuti Radit kembali ke kelas." :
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

        bool InterviewPending => corridorStudents.Length >= 3 && director.Progress.corridorInterviews < 2;
        public Animator InterviewStudent => director.Ready && director.Step?.id == "incident" &&
            reachedDoor && InterviewPending
            ? corridorStudents[director.Progress.corridorInterviews == 0 ? 0 : 2] : null;
        public string StudentName => director.Progress.corridorInterviews == 0 ? "Sahrul" : "Nando";
        public bool CanAsk => InterviewStudent != null &&
            Vector3.Distance(director.Player.transform.position, InterviewStudent.transform.position) <= 2.3f;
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
        bool playing, incidentZoneOccupied, propsInitialized, pickingUp;
        Animator bimaAnimator;
        static readonly int Speed = Animator.StringToHash("Speed");
        string lastStep, placedStep;

        void Awake()
        {
            escortSpeed = bima.speed;
            if (HasLibraryRoute)
            {
                bima.autoTraverseOffMeshLink = false;
                if (libraryShelfGlasses != null) glasses = libraryShelfGlasses.gameObject;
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
            if (librarySeating != null)
            {
                librarySeating.SeatGroup(bima, seatRadit: !libraryDone);
                if (!libraryDone && progress.librarySeatIntroPending)
                {
                    director.OpenLibraryModal();
                    StartCoroutine(StandAjiFromSeat());
                }
            }
            for (int i = 0; i < searchPoints.Length; i++)
                if ((inspectedLibrarySites & (1 << i)) != 0)
                {
                    checkedSites++;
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
            if (glassesLocation == null) return;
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
                    return IsBimaNear(point.transform, 2.6f);
                case "report":
                    return IsBimaNear(point.transform, 4.5f);
                default:
                    return true;
            }
        }

        void GuideToLibrary()
        {
            if (libraryDone)
            {
                GuideBackToClass();
                return;
            }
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
                LibraryTarget = searchPoints.FirstOrDefault(point => point != null);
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
            LibraryTarget = null;
            director.OpenLibraryModal();
            director.Save();
            if (LibraryStoryScenes.TryLoad(director.Progress, opening: false)) yield break;

            libraryStarted = true;
            BuildLibrarySearchPoints(libraryRoute[^1]);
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
            var view = director.LibraryView;
            director.OpenLibraryModal();
            if (libraryDone)
            {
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
            bool playArrival = !libraryEncounterSeen && libraryEncounter != null &&
                libraryEncounter.playableAsset != null && libraryEncounter.isActiveAndEnabled && timelineMemet != null;
            yield return PrepareMemetEncounter(playArrival);

            if (playArrival)
            {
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
            if (!libraryEncounterSeen && libraryMemet != null)
            {
                libraryMemetEndPosition = libraryMemet.position;
                libraryMemetEndRotation = libraryMemet.rotation;
                libraryEncounterSeen = true;
            }
            director.Save();
            BeginLibraryQuizShot();
            view.ShowLines(new[] { "Memet: Tunggu, Ji. Radit belum selesai ngerjain rangkumanku." }, () =>
                StartCoroutine(BeginLibraryWordQuest()));
        }

        IEnumerator BeginLibraryWordQuest()
        {
            var loadingScreen = LoadingScreenController.EnsureInstance();
            if (loadingScreen != null && loadingScreen.isActiveAndEnabled)
                yield return loadingScreen.PlayInterstitial();

            director.LibraryView.ShowDialogueQuestCard("Pilih respons Aji untuk membantu Radit.",
                () => LibraryQuestion(0, 3, LibraryChoiceSeconds));
        }

        IEnumerator PrepareMemetEncounter(bool playArrival)
        {
            if (libraryQuizCamera != null) yield return TurnToLibraryCamera();
            else if (libraryMemet != null) BeginShot(libraryMemet);

            if (libraryEncounterSeen && libraryMemet != null)
                PlaceMemetAtEncounterEnd();
            else if (playArrival)
            {
                if (timelineMemetAgent != null) timelineMemetAgent.enabled = false;
                timelineMemet.gameObject.SetActive(true);
                libraryMemet = timelineMemet.transform;
                libraryEncounter.extrapolationMode = DirectorWrapMode.Hold;
                libraryEncounter.time = 0;
                libraryEncounter.Play();
                yield return null;
            }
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
                yield return null;
                yield return new WaitForSecondsRealtime(turnDuration);
            }
            finally
            {
                if (CinemachineCore.GetBlendOverride == scopedOverride)
                    CinemachineCore.GetBlendOverride = previousOverride;
            }
        }

        void BeginLibraryQuizShot()
        {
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
                        StartCoroutine(LibraryRetry("Waktu habis sebelum Aji menyelesaikan percakapan."));
                        return;
                    }
                    if (choice == (round == 0 ? 1 : 0))
                    {
                        if (round == 0) LibraryQuestion(1, lives, remaining);
                        else view.ShowLines(new[] { "Memet: Ya sudah, ambil sendiri. Aku pergi." }, () => StartCoroutine(LibraryWalkout()));
                    }
                    else if (lives > 1) view.ShowLines(new[] { reason }, () => LibraryQuestion(round, lives - 1, remaining));
                    else StartCoroutine(LibraryRetry(reason));
                });
        }

        IEnumerator LibraryWalkout()
        {
            director.LibraryView.HideModal();
            permissionGranted = true;
            LibraryTarget = GetLibraryPickupTarget();
            director.Save();

            if (libraryMemet != null)
            {
                yield return LibraryMemetWalkout.Play(libraryMemet, timelineMemet, libraryEncounter,
                    director.Player.transform, libraryMemetExit, LibraryNavMesh);
                libraryMemet.gameObject.SetActive(false);
            }
            director.CloseLibraryModal();
        }

        IEnumerator TakeGlasses()
        {
            director.LibraryView.SetGameplayVisible(false);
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
            director.LibraryView.ShowLines(new[] { "Aji: Dit, ini kacamatamu.", "Radit: Sekarang aku bisa baca lagi. Makasih, Ji." },
                () => StartCoroutine(PlayStudyCutscene()));
        }

        IEnumerator PlayStudyCutscene()
        {
            director.OpenLibraryModal();
            director.LibraryView.HideModal();
            EndShot();
            yield return PlayLibraryTimeline(libraryStudyCutscene);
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

            var playerPosition = director.Player.transform.position;
            bool waiting = (bima.transform.position - playerPosition).sqrMagnitude > 100f;
            bima.isStopped = paused || waiting || libraryClassArrived;
            if (!bima.isStopped)
            {
                int routeIndex = libraryRoute.Length - 2 - libraryReturnWaypoint;
                Vector3 destination = libraryRoute[Mathf.Max(0, routeIndex)];
                float radius = routeIndex > 0 ? 1.1f : .75f;
                Vector3 toDestination = Vector3.ProjectOnPlane(destination - bima.transform.position, Vector3.up);
                bool arrived = toDestination.sqrMagnitude <= radius * radius ||
                    (bima.hasPath && !bima.pathPending && bima.pathStatus == NavMeshPathStatus.PathComplete &&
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
                    if (classroomMemet == null) ShowMemetInClass();
                    if ((classroomReturnTarget.position - playerPosition).sqrMagnitude <= 3f * 3f)
                    {
                        libraryClassArrived = true;
                        director.Save();
                    }
                }
                else
                {
                    if (!bima.pathPending && !bima.hasPath) WalkTo(destination);
                    OpenNearbyDoor(classroomExit);
                    OpenNearbyDoor(reportClassroomDoor);
                }
            }
            if (bimaAnimator != null)
                bimaAnimator.SetFloat(Speed, bima.isStopped ? 0f : bima.velocity.magnitude, .15f, Time.deltaTime);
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
            director.LibraryView.SetGameplayVisible(false);
            if (libraryClosingCutscene != null && libraryClosingCutscene.playableAsset != null)
                yield return PlayLibraryTimeline(libraryClosingCutscene);
            else
            {
                BeginShot(classroomMemet);
                bool finished = false;
                director.LibraryView.ShowCinematicLines(new[]
                {
                    "Memet: Ji, jangan pikir urusan kita selesai. Nanti pulang sekolah, tunggu di luar.",
                    "Aji: Dit, kita pulang bareng nanti."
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
            string sceneName = System.IO.Path.GetFileNameWithoutExtension(libraryPartTwoScene);
            if (!BullyingGame.Core.ChapterSceneFlow.Load(sceneName))
                director.CloseLibraryModal();
        }

        IEnumerator LibraryRetry(string reason)
        {
            director.LibraryView.HideModal();
            EndShot();
            yield return PlayLibraryTimeline(libraryFailure);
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
            if (director.Progress.bottleTaken && !director.Progress.returned && pursuer.isActiveAndEnabled && pursuer.isOnNavMesh)
            {
                pursuer.isStopped = director.IsModal && !chaseFirstStep;
                if (!director.IsModal)
                {
                    pursuer.speed = director.Progress.lunchTaken ? 5.8f : 3.8f;
                    pursuer.stoppingDistance = .15f;
                    pursuer.SetDestination(director.Player.transform.position);
                    if (Vector3.Distance(pursuer.transform.position, director.Player.transform.position) < .85f)
                    {
                        pursuer.ResetPath();
                        director.Caught();
                        return;
                    }
                }
            }
            else if (director.Progress.returned && pursuer.isActiveAndEnabled && pursuer.isOnNavMesh)
                pursuer.isStopped = true;
            if (step != lastStep)
            {
                if (lastStep == null && step == "greet")
                {
                    var bell = Resources.Load<AudioClip>("Voice/bell");
                    if (bell != null) AudioSource.PlayClipAtPoint(bell, bima.transform.position + Vector3.up, .8f);
                }
                lastStep = step;
            }
            if (director.IsModal || target == null)
            {
                if (bima.isOnNavMesh) bima.isStopped = true;
                if (bimaAnimator != null) bimaAnimator.SetFloat(Speed, 0);
                GroundMarker.ClearTarget();
                Minimap.ClearMissionTarget();
                return;
            }
            GroundMarker.SetTarget(target.transform.position);
            Minimap.SetMissionTarget(target.transform.position);
            if (step == "clue") director.PresentActionCard();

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
                    bima.isStopped = Vector3.Distance(bima.transform.position, director.Player.transform.position) > 10f;
                    if (!bima.isStopped) WalkTo(target.transform.position);
                    else Face(bima.transform, director.Player.transform.position);
                    bool ready = CanInteract(target) && director.IsReachable(target);
                    if (ready && !incidentZoneOccupied) StartIncident();
                    incidentZoneOccupied = ready;
                }
            }
            else if (step == "report")
            {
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
            view.Caption("Raka", "Met!");
            yield return new WaitForSecondsRealtime(.6f);
            var pursuer = incidentProps.Pursuer;
            BeginShot(pursuer.transform, incidentProps.Raka);
            view.Caption("Raka", "Met, kalau Bima cerita ke guru gimana?");
            yield return new WaitForSecondsRealtime(2.7f);
            // Let the audience see Memet turn towards Aji before cutting back.
            chaseFirstStep = true;
            pursuer.speed = 3.8f;
            pursuer.isStopped = false;
            pursuer.SetDestination(director.Player.transform.position);
            yield return new WaitForSecondsRealtime(.35f);
            chaseFirstStep = false;
            EndShot();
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
                Finish(false);
                yield break;
            }
            if (bima.isOnNavMesh) bima.isStopped = true;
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
            Finish(completed);
        }

        void Finish(bool completed)
        {
            playing = false;
            director.FinishIncident(completed);
        }
    }
}
