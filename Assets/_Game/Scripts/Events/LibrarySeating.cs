using System.Collections;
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
        [SerializeField] private Transform ajiSearchStart;
        [SerializeField] private GameObject[] classroomExtras;
        private PlayableGraph classmatesGraph, ajiGraph, raditGraph;
        private bool raditUpdatesPosition;

        internal void SeatGroup(NavMeshAgent radit, bool seatRadit = true)
        {
            if (sittingIdle == null || classmatesGraph.IsValid()) return;
            classmatesGraph = PlayableGraph.Create("Library classmates");
            for (int i = 0; i < classmates.Length; i++)
            {
                var actor = classmates[i];
                var seat = classmateSeats[i];
                if (actor == null || seat == null) continue;
                actor.gameObject.SetActive(true);
                if (actor.TryGetComponent<BullyingGame.NPC.GuideController>(out var guide)) guide.enabled = false;
                if (actor.TryGetComponent<NavMeshAgent>(out var agent)) agent.enabled = false;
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
            player.SetPositionAndRotation(point, facing);
            if (enabled) controller.enabled = true;
        }

        private void OnDestroy()
        {
            if (classmatesGraph.IsValid()) classmatesGraph.Destroy();
            if (ajiGraph.IsValid()) ajiGraph.Destroy();
            if (raditGraph.IsValid()) raditGraph.Destroy();
        }
    }
}
