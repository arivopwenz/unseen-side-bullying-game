using BullyingGame.Core;
using UnityEngine;
using UnityEngine.AI;

namespace BullyingGame.NPC
{
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class Level03SchoolFollower : MonoBehaviour
    {
        private static readonly int Speed = Animator.StringToHash("Speed");
        private NavMeshAgent agent;
        private Animator animator;
        private Transform target;
        private Vector3 offset;
        private bool animateSpeed;
        private float nextPath;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            animator = GetComponentInChildren<Animator>();
            if (animator == null) return;
            foreach (var parameter in animator.parameters)
                if (parameter.nameHash == Speed && parameter.type == AnimatorControllerParameterType.Float) animateSpeed = true;
        }

        public void Follow(Transform player, Vector3 formationOffset)
        {
            target = player;
            offset = formationOffset;
            if (!agent.enabled) agent.enabled = true;
            if (!agent.isOnNavMesh && NavMesh.SamplePosition(transform.position, out var hit, 3f, NavMesh.AllAreas))
                agent.Warp(hit.position);
        }

        private void Update()
        {
            if (!agent.enabled || !agent.isOnNavMesh) return;
            bool playing = GameStateManager.Instance?.CurrentState == GameState.Playing;
            agent.isStopped = !playing || target == null;
            if (!agent.isStopped && Time.time >= nextPath)
            {
                nextPath = Time.time + .28f;
                Vector3 goal = target.TransformPoint(offset);
                if (NavMesh.SamplePosition(goal, out var hit, 2.5f, NavMesh.AllAreas))
                {
                    if ((target.position - transform.position).sqrMagnitude > 22f * 22f) agent.Warp(hit.position);
                    else agent.SetDestination(hit.position);
                }
            }
            if (animateSpeed) animator.SetFloat(Speed, agent.isStopped ? 0f : agent.velocity.magnitude, .13f, Time.deltaTime);
        }
    }
}
