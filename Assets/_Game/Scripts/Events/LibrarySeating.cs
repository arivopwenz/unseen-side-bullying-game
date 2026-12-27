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
        private AnimationClip classmateWalk;

        private sealed class LibraryWalker
        {
            internal NavMeshAgent Agent;
            internal Vector3 Destination;
            internal Animator Animator;
            internal PlayableGraph Graph;
            internal AnimationClipPlayable Clip;
        }

        private readonly List<LibraryWalker> walkers = new List<LibraryWalker>();
        private readonly Queue<Animator> departingClassmates = new Queue<Animator>();
        private bool walkStarted;
        private float nextDeparture, arrivalWait;
        private const float DepartureInterval = 1.15f;
        private bool ReadyAtLibrary
        {
            get
            {
                if (departingClassmates.Count > 0) return false;
                foreach (var walker in walkers)
                    if (walker.Agent.enabled && walker.Agent.isOnNavMesh &&
                        (walker.Agent.pathPending || walker.Agent.remainingDistance > .75f)) return false;
                return true;
            }
        }

        internal void SetWalkingAnimation(AnimationClip clip) => classmateWalk = clip;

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
                foreach (var actor in classmates) QueueClassmate(actor);
            }

            foreach (var walker in walkers)
            {
                var agent = walker.Agent;
                if (!agent.enabled || !agent.isOnNavMesh) continue;
                agent.isStopped = paused;
                if (!paused && !agent.pathPending && !agent.hasPath &&
                    (agent.transform.position - walker.Destination).sqrMagnitude > 1f)
                    agent.SetDestination(walker.Destination);

                float speed = paused ? 0f : agent.velocity.magnitude;
                if (classmateWalk != null && walker.Animator.isHuman)
                {
                    if (paused && walker.Graph.IsValid()) walker.Clip.SetSpeed(0);
                    else if (!paused) AnimateWalk(walker, speed);
                }
            }
            if (paused) return;

            nextDeparture -= Time.deltaTime;
            if (nextDeparture > 0f || departingClassmates.Count == 0) return;
            StartClassmate(departingClassmates.Dequeue(), filter, destination);
            nextDeparture = DepartureInterval;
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
            Vector3 offset = new Vector3(1.15f * (index % 3 - 1), 0f, 1.05f * (index / 3 + 1));
            if (!NavMesh.SamplePosition(destination + offset, out var end, 1.3f, filter)) return;

            var path = new NavMeshPath();
            if (!NavMesh.CalculatePath(start.position, end.position, filter, path) ||
                path.status != NavMeshPathStatus.PathComplete) return;
            if (go.TryGetComponent<BullyingGame.NPC.GuideController>(out var guide)) guide.enabled = false;
            if (go.TryGetComponent<BullyingGame.Player.PlayerMovement>(out var movement)) movement.enabled = false;
            if (go.TryGetComponent<LevelOneCompanion>(out var companion)) companion.enabled = false;
            if (agent == null) agent = go.AddComponent<NavMeshAgent>();
            agent.enabled = false;
            agent.agentTypeID = filter.agentTypeID;
            agent.areaMask = filter.areaMask;
            agent.radius = .23f;
            agent.height = 1.6f;
            agent.speed = 2.05f + .1f * (index % 3);
            agent.angularSpeed = 420f;
            agent.stoppingDistance = .55f;
            agent.avoidancePriority = 60 + index;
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
            agent.SetDestination(end.position);
            walkers.Add(new LibraryWalker { Agent = agent, Animator = actor, Destination = end.position });
        }

        private void AnimateWalk(LibraryWalker walker, float speed)
        {
            if (speed < .12f)
            {
                if (walker.Graph.IsValid()) walker.Graph.Destroy();
                return;
            }
            if (!walker.Graph.IsValid())
            {
                walker.Graph = PlayableGraph.Create("Classmate walking");
                var output = AnimationPlayableOutput.Create(walker.Graph, walker.Animator.name, walker.Animator);
                walker.Clip = AnimationClipPlayable.Create(walker.Graph, classmateWalk);
                output.SetSourcePlayable(walker.Clip);
                walker.Graph.Play();
            }
            if (walker.Clip.GetTime() >= classmateWalk.length)
                walker.Clip.SetTime(walker.Clip.GetTime() % classmateWalk.length);
            walker.Clip.SetSpeed(Mathf.Clamp(speed / 2.1f, .55f, 1.3f));
        }

        private void EndWalk()
        {
            foreach (var walker in walkers)
            {
                if (walker.Graph.IsValid()) walker.Graph.Destroy();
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
                shot.Animate(memet, classmateWalk);
                shot.Animate(raka, classmateWalk, .38f);
                shot.Reveal();
                for (float t = 0; t < 6.5f; t += Time.deltaTime)
                {
                    Vector3 center = corridor + forward * (t * 1.45f) + Vector3.up * .09f;
                    float turn = Mathf.SmoothStep(0, 1, t - .3f) - Mathf.SmoothStep(0, 1, t - 4.5f);
                    memet.transform.SetPositionAndRotation(center + right * .52f, facing * Quaternion.Euler(0, -18f * turn, 0));
                    rakaRoot.SetPositionAndRotation(center - right * .52f - forward * .36f, facing * Quaternion.Euler(0, 24f * turn, 0));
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
