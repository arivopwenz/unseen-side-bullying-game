using System.Collections;
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Animations;
using UnityEngine.Playables;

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
