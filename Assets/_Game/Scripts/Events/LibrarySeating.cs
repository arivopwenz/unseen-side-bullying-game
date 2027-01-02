using System.Collections;
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Animations;
using UnityEngine.Playables;
using BullyingGame.Audio;
using BullyingGame.UI;
using UnseenSide.Cutscenes;

namespace BullyingGame.LevelOne
{
    internal sealed class LibrarySeating : MonoBehaviour
    {
        [SerializeField] private AnimationClip sittingIdle;
        [SerializeField] private Animator[] classmates;
        [SerializeField] private Transform[] classmateSeats;
        [SerializeField] private Animator ajiAnimator, raditAnimator;
        [SerializeField] private Transform ajiSeat, raditSeat;
        [SerializeField] private Transform ajiSearchStart, previousAjiSearchStart;
        [SerializeField] private GameObject[] classroomExtras;
        [Header("Kembali ke kelas")]
        [SerializeField] private Animator raka;
        [SerializeField] private PrologueDialoguePanel interludePanel;
        private PlayableGraph classmatesGraph, ajiGraph, raditGraph;
        private bool raditUpdatesPosition;
        private AnimationClip classmateWalk, classmateRun;
        readonly System.Random variation = new();
        float Range(float min, float max) => Mathf.Lerp(min, max, (float)variation.NextDouble());

        private sealed class LibraryWalker
        {
            internal NavMeshAgent Agent;
            internal Vector3 Destination;
            internal bool PassingWaypoint;
            internal BullyingGame.NPC.SchoolGait Gait;
            internal float Cruise;
        }

        private readonly List<LibraryWalker> walkers = new List<LibraryWalker>();
        private readonly Queue<Animator> departingClassmates = new Queue<Animator>();
        private bool walkStarted;
        private float nextDeparture, arrivalWait;
        private int clusterLeft;
        private bool ReadyAtLibrary
        {
            get
            {
                if (departingClassmates.Count > 0) return false;
                foreach (var walker in walkers)
                    if (walker.Agent && walker.Agent.enabled && walker.Agent.isOnNavMesh &&
                        (walker.PassingWaypoint || walker.Agent.pathPending || walker.Agent.remainingDistance > .75f)) return false;
                return true;
            }
        }

        internal void SetWalkingAnimation(AnimationClip walk, AnimationClip run)
        {
            classmateWalk = walk;
            classmateRun = run;
        }

        internal bool WaitForClassmates(float deltaTime)
        {
            arrivalWait += deltaTime;
            return !ReadyAtLibrary && arrivalWait < 8f;
        }

        internal void WalkToLibrary(NavMeshQueryFilter filter, Vector3 destination, bool paused)
        {
            if (!walkStarted)
            {
                if (paused) return;
                walkStarted = true;
                var shuffled = new List<Animator>(classmates);
                while (shuffled.Count > 0)
                {
                    int index = variation.Next(shuffled.Count);
                    QueueClassmate(shuffled[index]);
                    shuffled.RemoveAt(index);
                }
            }

            foreach (var walker in walkers)
            {
                var agent = walker.Agent;
                if (!agent || !agent.enabled || !agent.isOnNavMesh) { walker.Gait.Stop(); continue; }
                agent.isStopped = paused;
                if (!paused && !agent.pathPending && !agent.isOnOffMeshLink)
                {
                    // Aim past the offset before the agent brakes for it.
                    if (walker.PassingWaypoint && (agent.remainingDistance < 2.7f || !agent.hasPath ||
                        agent.pathStatus != NavMeshPathStatus.PathComplete))
                        walker.PassingWaypoint = !agent.SetDestination(walker.Destination);
                    else if (!agent.hasPath && (agent.transform.position - walker.Destination).sqrMagnitude > 1f)
                        agent.SetDestination(walker.Destination);
                }

                if (!paused) walker.Gait.Pace(agent, walker.Cruise, true);
                walker.Gait.Move(paused ? 0 : agent.velocity.magnitude);
            }
            if (paused) return;

            nextDeparture -= Time.deltaTime;
            if (nextDeparture > 0f || departingClassmates.Count == 0) return;
            StartClassmate(departingClassmates.Dequeue(), filter, destination);
            // Pairs and single students clear the door with different head starts.
            if (clusterLeft == 0) clusterLeft = variation.Next(1, 4);
            nextDeparture = --clusterLeft > 0 ? Range(.17f, .49f) : Range(.78f, 1.62f);
        }

        private void QueueClassmate(Animator actor)
        {
            if (actor != null && actor.gameObject.activeInHierarchy && !departingClassmates.Contains(actor))
                departingClassmates.Enqueue(actor);
        }

        private void StartClassmate(Animator actor, NavMeshQueryFilter filter, Vector3 destination)
        {
            var agent = actor.GetComponentInParent<NavMeshAgent>();
            var go = agent != null ? agent.gameObject : actor.gameObject;
            if (!NavMesh.SamplePosition(go.transform.position, out var start, 1.2f, filter)) return;
            int index = walkers.Count;
            float angle = index * 2.4f + Range(-.32f, .32f);
            float radius = Mathf.Min(2.65f, .67f * Mathf.Sqrt(index + 1));
            Vector3 offset = new Vector3(radius * Mathf.Cos(angle), 0f, 1.25f + radius * Mathf.Sin(angle));
            var path = new NavMeshPath();
            bool Reachable(Vector3 point, out NavMeshHit hit) =>
                NavMesh.SamplePosition(point, out hit, 1.3f, filter) &&
                NavMesh.CalculatePath(start.position, hit.position, filter, path) &&
                path.status == NavMeshPathStatus.PathComplete;
            if (!Reachable(destination + offset, out var end) && !Reachable(destination, out end)) return;
            if (go.TryGetComponent<BullyingGame.NPC.GuideController>(out var guide)) guide.enabled = false;
            if (go.TryGetComponent<BullyingGame.Player.PlayerMovement>(out var movement)) movement.enabled = false;
            if (go.TryGetComponent<LevelOneCompanion>(out var companion)) companion.enabled = false;
            if (agent == null) agent = go.AddComponent<NavMeshAgent>();
            agent.enabled = false;
            agent.agentTypeID = filter.agentTypeID;
            agent.areaMask = filter.areaMask;
            agent.radius = .23f;
            agent.height = 1.6f;
            agent.speed = Range(1.96f, 3.02f);
            agent.acceleration = Range(5.8f, 8.5f);
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.HighQualityObstacleAvoidance;
            agent.angularSpeed = 420f;
            agent.stoppingDistance = .55f;
            agent.avoidancePriority = variation.Next(44, 80);
            agent.autoTraverseOffMeshLink = true;
            agent.updatePosition = agent.updateRotation = true;
            go.transform.position = start.position + Vector3.up * agent.baseOffset;
            agent.enabled = true;
            if (!agent.isOnNavMesh)
            {
                agent.enabled = false;
                return;
            }

            actor.enabled = true;
            actor.applyRootMotion = false;
            actor.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            agent.isStopped = false;
            bool passing = TrySpread(path.corners, filter, out var waypoint) && agent.SetDestination(waypoint);
            if (!passing) agent.SetDestination(end.position);
            walkers.Add(new LibraryWalker {
                PassingWaypoint = passing,
                Agent = agent, Destination = end.position, Cruise = agent.speed,
                Gait = new BullyingGame.NPC.SchoolGait(actor, classmateWalk, classmateRun)
            });
        }

        // Fan out on the longest open stretch. Keep the original route at doors and links.
        private bool TrySpread(Vector3[] corners, NavMeshQueryFilter filter, out Vector3 waypoint)
        {
            waypoint = default;
            float longest = 10f;
            int end = 0;
            for (int i = 1; i < corners.Length; i++)
            {
                float length = Vector3.Distance(corners[i - 1], corners[i]);
                if (length <= longest) continue;
                longest = length;
                end = i;
            }
            if (end == 0) return false;
            Vector3 a = corners[end - 1], b = corners[end];
            Vector3 center = Vector3.Lerp(a, b, Range(.4f, .6f));
            Vector3 side = Vector3.Cross(Vector3.up, b - a).normalized * Range(.6f, 1.65f);
            if (variation.Next(2) == 0) side = -side;
            for (int i = 0; i < 2; i++, side = -side)
            {
                if (!NavMesh.SamplePosition(center + side, out var hit, .3f, filter) ||
                    NavMesh.Raycast(a, hit.position, out _, filter) ||
                    NavMesh.Raycast(hit.position, b, out _, filter)) continue;
                waypoint = hit.position;
                return true;
            }
            return false;
        }

        private void EndWalk()
        {
            foreach (var walker in walkers)
            {
                walker.Gait.Stop();
                if (walker.Agent != null) walker.Agent.enabled = false;
            }
            walkers.Clear();
            departingClassmates.Clear();
        }

        internal void SeatGroup(NavMeshAgent radit, bool seatRadit = true)
        {
            if (sittingIdle == null || classmatesGraph.IsValid()) return;
            EndWalk();
            classmatesGraph = PlayableGraph.Create("Library classmates");
            for (int i = 0; i < classmates.Length; i++)
            {
                var actor = classmates[i];
                var seat = classmateSeats[i];
                if (actor == null || seat == null) continue;
                actor.gameObject.SetActive(true);
                if (actor.TryGetComponent<BullyingGame.NPC.GuideController>(out var guide)) guide.enabled = false;
                var agent = actor.GetComponentInParent<NavMeshAgent>();
                if (agent != null)
                {
                    if (agent.TryGetComponent<LevelOneCompanion>(out var companion)) companion.enabled = false;
                    agent.enabled = false;
                    if (agent.transform != actor.transform)
                        agent.transform.position += seat.position - actor.transform.position;
                }
                if (actor.TryGetComponent<BullyingGame.Player.PlayerMovement>(out var movement)) movement.enabled = false;
                actor.enabled = true;
                actor.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                actor.applyRootMotion = false;
                actor.transform.SetPositionAndRotation(seat.position, seat.rotation);
                AddSittingAnimation(classmatesGraph, actor);
            }
            classmatesGraph.Play();

            if (!seatRadit || raditAnimator == null || raditSeat == null || !radit.isOnNavMesh) return;
            radit.isStopped = true;
            raditUpdatesPosition = radit.updatePosition;
            radit.updatePosition = false;
            radit.transform.SetPositionAndRotation(raditSeat.position, raditSeat.rotation);
            raditGraph = PlayableGraph.Create("Radit sitting");
            AddSittingAnimation(raditGraph, raditAnimator);
            raditGraph.Play();
        }

        internal IEnumerator SeatAjiBriefly(Transform player, NavMeshQueryFilter filter)
        {
            if (sittingIdle == null || ajiAnimator == null || ajiSeat == null) yield break;
            Vector3 standing = ajiSearchStart != null ? ajiSearchStart.position :
                FindStandingPosition(ajiSeat, filter, player.position);
            Quaternion facing = ajiSeat.rotation;
            MovePlayer(player, ajiSeat.position, facing);
            ajiGraph = PlayableGraph.Create("Aji sitting");
            AddSittingAnimation(ajiGraph, ajiAnimator);
            ajiGraph.Play();
            yield return new WaitForSecondsRealtime(.85f);
            ajiGraph.Destroy();
            MovePlayer(player, standing, ajiSearchStart != null ? ajiSearchStart.rotation : facing);
        }

        internal void ReturnToSearchStart(Transform player)
        {
            if (ajiSearchStart != null) MovePlayer(player, ajiSearchStart.position, ajiSearchStart.rotation);
        }

        internal void RestoreSearchStart(Transform player, Vector3 savedPosition)
        {
            if (previousAjiSearchStart == null || ajiSearchStart == null) return;
            if ((savedPosition - previousAjiSearchStart.position).sqrMagnitude <= .75f * .75f)
                MovePlayer(player, ajiSearchStart.position, ajiSearchStart.rotation);
        }

        internal void StandRadit(NavMeshAgent radit, NavMeshQueryFilter filter)
        {
            if (!raditGraph.IsValid()) return;
            raditGraph.Destroy();
            Vector3 standing = FindStandingPosition(raditSeat, filter, radit.nextPosition);
            if (radit.Warp(standing))
                radit.transform.position = standing;
            radit.updatePosition = raditUpdatesPosition;
        }

        internal void ClearClassroom()
        {
            foreach (var extra in classroomExtras)
                if (extra != null) extra.SetActive(false);
        }

        internal IEnumerator LeaveTogether(Animator memet, Vector3 corridor, Vector3 towardClass, System.Action releaseAisleCamera)
        {
            if (!raka || !classmateWalk || !interludePanel) yield break;
            Vector3 forward = Vector3.ProjectOnPlane(towardClass - corridor, Vector3.up).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            Quaternion facing = Quaternion.LookRotation(forward);
            var rakaRoot = raka.transform;
            var origin = new Pose(rakaRoot.position, rakaRoot.rotation);
            var agent = raka.GetComponent<NavMeshAgent>();
            bool navigating = agent && agent.enabled;
            bool visible = raka.gameObject.activeSelf;
            bool wasEnabled = raka.enabled;
            bool rootMotion = raka.applyRootMotion;
            StoryMusic.SetTheme(StoryMusic.Theme.Trouble);
            using var shot = new LibraryInterlude(interludePanel);
            yield return shot.Darken();
            releaseAisleCamera();
            if (navigating) agent.enabled = false;
            raka.gameObject.SetActive(true);
            raka.enabled = true;
            raka.applyRootMotion = false;
            try
            {
                shot.Animate(memet, classmateWalk, walkSpeed: 1.45f);
                shot.Animate(raka, classmateWalk, .38f, 1.45f);
                shot.Reveal();
                for (float t = 0; t < 6.5f; t += Time.deltaTime)
                {
                    Vector3 center = corridor + forward * (t * 1.45f) + Vector3.up * .09f;
                    BullyingGame.NPC.SchoolFootPlant.Track(memet, 1.45f);
                    BullyingGame.NPC.SchoolFootPlant.Track(raka, 1.45f);
                    float turn = Mathf.SmoothStep(0, 1, t - .3f) - Mathf.SmoothStep(0, 1, t - 4.5f);
                    memet.transform.SetPositionAndRotation(center + right * .52f, facing * Quaternion.Euler(0, -18f * turn, 0));
                    rakaRoot.SetPositionAndRotation(center - right * (.58f + .09f * Mathf.Sin(t * 1.4f))
                        - forward * (.36f + .18f * Mathf.Cos(t * 1.7f)), facing * Quaternion.Euler(0, 24f * turn, 0));
                    var aim = center + Vector3.up * 1.05f;
                    shot.Frame(aim + forward * (3.55f - .11f * t) + right * .42f + Vector3.up * .21f, aim, 43f);
                    if (t < 3.1f) shot.Line(1, "Raka", "Met, bukumu masih di meja Radit, kan?");
                    else shot.Line(2, "Memet", "Biar dia yang bawa ke kelas. Ayo, Rak!");
                    yield return null;
                }
                yield return shot.Darken();
            }
            finally
            {
                rakaRoot.SetPositionAndRotation(origin.position, origin.rotation);
                raka.applyRootMotion = rootMotion;
                raka.enabled = wasEnabled;
                raka.gameObject.SetActive(visible);
                if (navigating) agent.enabled = true;
                memet.gameObject.SetActive(false);
            }
            yield return shot.Finish();
        }

        internal IEnumerator FinishSummaries(Transform player, NavMeshAgent radit)
        {
            var activeAji = player.GetComponentInChildren<Animator>();
            if (!interludePanel || !sittingIdle || !ajiSeat || !raditSeat || !activeAji || !raditAnimator)
                yield break;
            var ajiStart = new Pose(player.position, player.rotation);
            var raditStart = new Pose(radit.transform.position, radit.transform.rotation);
            bool updatePosition = radit.updatePosition, updateRotation = radit.updateRotation;
            StoryMusic.SetTheme(StoryMusic.Theme.Calm);
            using var shot = new LibraryInterlude(interludePanel);
            yield return shot.Darken();
            radit.updatePosition = radit.updateRotation = false;
            try
            {
                MovePlayer(player, ajiSeat.position, ajiSeat.rotation);
                radit.transform.SetPositionAndRotation(raditSeat.position, raditSeat.rotation);
                shot.Animate(activeAji, sittingIdle, .7f);
                shot.Animate(raditAnimator, sittingIdle);
                var middle = (ajiSeat.position + raditSeat.position) * .5f;
                var aim = middle + Vector3.up * 1.02f;
                var forward = ajiSeat.forward;
                var right = ajiSeat.right;
                shot.Frame(aim + forward * 2.38f + Vector3.up * .8f - right * .55f, aim, 45f);
                shot.Reveal();
                studyAjiHead = activeAji.GetBoneTransform(HumanBodyBones.Head);
                studyRaditHead = raditAnimator.GetBoneTransform(HumanBodyBones.Head);
                studyTime = 0f;
                yield return shot.Say(3, "Radit", "Ji, kalau rangkuman Memet nggak aku kerjain, dia marah lagi nggak, ya?", 4.6f);
                yield return shot.Say(4, "Aji", "Kamu selesain punyamu aja, Dit. Nanti kita balikin bukunya bareng.", 4.3f);
                yield return shot.Darken();
                shot.Frame(middle + Vector3.up * 2.36f + forward * 1.32f,
                    middle + Vector3.up * .8f + forward * .48f, 52f);
                shot.Reveal();
                yield return shot.Say(0, "Perpustakaan", "Beberapa menit kemudian…", 2f);
                yield return shot.Darken();
                shot.Frame(aim + forward * 2.42f + right * .64f + Vector3.up * .45f, aim, 46f);
                shot.Reveal();
                yield return shot.Say(5, "Radit", "Nah, selesai juga. Punyamu udah, Ji?", 2.9f);
                yield return shot.Say(6, "Aji", "Udah. Yuk, balik ke kelas. Kita kumpulin ke Bu Ratna.", 3.8f);
                yield return shot.Darken();
            }
            finally
            {
                studyAjiHead = studyRaditHead = null;
                MovePlayer(player, ajiStart.position, ajiStart.rotation);
                radit.transform.SetPositionAndRotation(raditStart.position, raditStart.rotation);
                radit.updatePosition = updatePosition;
                radit.updateRotation = updateRotation;
            }
            // The narrow space behind the chairs leaves no room for the orbit camera.
            if (ajiSearchStart && radit.isOnNavMesh)
            {
                var facing = ajiSearchStart.rotation;
                var aisle = ajiSearchStart.position + ajiSearchStart.forward * 1.55f;
                var lead = aisle + ajiSearchStart.forward * 1.35f - ajiSearchStart.right * 1.2f;
                var filter = new NavMeshQueryFilter { agentTypeID = radit.agentTypeID, areaMask = radit.areaMask };
                if (NavMesh.SamplePosition(lead, out var hit, 1.3f, filter) && radit.Warp(hit.position))
                {
                    radit.ResetPath();
                    radit.transform.rotation = facing;
                    MovePlayer(player, aisle, facing);
                    foreach (var orbit in FindObjectsByType<CinemachineOrbitalFollow>(FindObjectsSortMode.None))
                    {
                        var cam = orbit.GetComponent<CinemachineCamera>();
                        if (!cam || cam.Follow != player) continue;
                        orbit.HorizontalAxis.Value = facing.eulerAngles.y;
                        orbit.VerticalAxis.Value = 15f;
                        cam.PreviousStateIsValid = false;
                    }
                }
            }
            yield return shot.Finish();
        }

        private Transform studyAjiHead, studyRaditHead;
        private float studyTime;

        private void LateUpdate()
        {
            if (!studyAjiHead || !studyRaditHead) return;
            studyTime += Time.deltaTime;
            // Look up from the books, listen, then turn back to finish the summary.
            float Glance(float start, float end) => Mathf.SmoothStep(0f, 1f, (studyTime - start) * 2f)
                - Mathf.SmoothStep(0f, 1f, (studyTime - end) * 1.7f);
            float radit = Glance(.6f, 7.7f) + Glance(12.2f, 18f);
            float aji = Glance(1.35f, 8.3f) + Glance(12.8f, 17.6f);
            studyRaditHead.rotation = raditSeat.rotation * Quaternion.Euler(21f - radit * 18f, radit * 49f, -2f);
            studyAjiHead.rotation = ajiSeat.rotation * Quaternion.Euler(19f - aji * 16f, -aji * 46f, 1f);
        }

        private void AddSittingAnimation(PlayableGraph graph, Animator actor)
        {
            var clip = AnimationClipPlayable.Create(graph, sittingIdle);
            var output = AnimationPlayableOutput.Create(graph, actor.name, actor);
            output.SetSourcePlayable(clip);
        }

        private static Vector3 FindStandingPosition(Transform seat, NavMeshQueryFilter filter, Vector3 fallback)
        {
            Vector3 aside = seat.position - seat.forward * .9f;
            return NavMesh.SamplePosition(aside, out var hit, 2f, filter) ? hit.position : fallback;
        }

        private static void MovePlayer(Transform player, Vector3 point, Quaternion facing)
        {
            var controller = player.GetComponent<CharacterController>();
            bool enabled = controller != null && controller.enabled;
            if (enabled) controller.enabled = false;
            Vector3 displacement = point - player.position;
            player.SetPositionAndRotation(point, facing);
            if (enabled) controller.enabled = true;
            CinemachineCore.OnTargetObjectWarped(player, displacement);
        }

        private void OnDestroy()
        {
            EndWalk();
            if (classmatesGraph.IsValid()) classmatesGraph.Destroy();
            if (ajiGraph.IsValid()) ajiGraph.Destroy();
            if (raditGraph.IsValid()) raditGraph.Destroy();
        }
    }
}
