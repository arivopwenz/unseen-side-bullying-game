using BullyingGame.Core;
using UnityEngine;
using UnityEngine.AI;

namespace BullyingGame.NPC
{
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class Level03SchoolFollower : MonoBehaviour
    {
        private static readonly int Speed = Animator.StringToHash("Speed");
        private static readonly int Gait = Animator.StringToHash("Gait");

        [Header("Langkah: kecepatan asli animasi (m/dtk) dan lama satu siklus (dtk)")]
        [SerializeField, Min(.1f)] private float walkSpeed = 1.04f;
        [SerializeField, Min(.1f)] private float walkCycle = 1.2f;
        [SerializeField, Min(.1f)] private float runSpeed = 3.8f;
        [SerializeField, Min(.1f)] private float runCycle = .667f;
        [SerializeField, Min(1f)] private float topSpeed = 6.8f;

        private NavMeshAgent agent;
        private Animator animator;
        private Transform target;
        private Vector3 offset;
        private bool animateSpeed, matchStride, walking;
        private float nextPath, playerSpeed, shownSpeed;
        private Vector3 lastTarget, heading;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            animator = GetComponentInChildren<Animator>();
            if (animator == null) return;
            foreach (var parameter in animator.parameters)
            {
                if (parameter.type != AnimatorControllerParameterType.Float) continue;
                if (parameter.nameHash == Speed) animateSpeed = true;
                // Only controllers with an idle/walk/run tree and a playback rate can match the feet to the ground.
                if (parameter.nameHash == Gait) matchStride = true;
            }
        }

        public void Follow(Transform player, Vector3 formationOffset)
        {
            target = player;
            offset = formationOffset;
            lastTarget = player.position;
            heading = Vector3.ProjectOnPlane(player.forward, Vector3.up).normalized;
            if (!agent.enabled) agent.enabled = true;
            if (!agent.isOnNavMesh && NavMesh.SamplePosition(transform.position, out var hit, 3f, NavMesh.AllAreas))
                agent.Warp(hit.position);
            if (!matchStride) return;
            agent.updateRotation = false;
            agent.autoBraking = false;
            agent.stoppingDistance = 0f;
        }

        /// <summary>Stand still at a staged spot, for example when everyone gathers for a conversation.</summary>
        internal void StandAt(Vector3 position, Vector3 lookAt)
        {
            target = null;
            walking = false;
            shownSpeed = 0f;
            if (NavMesh.SamplePosition(position, out var hit, 1f, NavMesh.AllAreas)) position = hit.position;
            if (agent.enabled && agent.isOnNavMesh)
            {
                agent.Warp(position);
                agent.velocity = Vector3.zero;
            }
            else transform.position = position;
            Vector3 facing = Vector3.ProjectOnPlane(lookAt - position, Vector3.up);
            if (facing.sqrMagnitude > .001f) transform.rotation = Quaternion.LookRotation(facing);
            if (animateSpeed) animator.SetFloat(Speed, 0f);
            if (matchStride) animator.SetFloat(Gait, 1f);
        }

        private void Update()
        {
            if (!agent.enabled || !agent.isOnNavMesh) return;
            bool playing = GameStateManager.Instance?.CurrentState == GameState.Playing;
            if (matchStride)
            {
                FollowInStride(playing && target != null);
                return;
            }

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
            if (!agent.isStopped) SchoolFootPlant.Track(animator, agent.velocity.magnitude);
        }

        private void FollowInStride(bool active)
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            if (active)
            {
                Vector3 step = Vector3.ProjectOnPlane(target.position - lastTarget, Vector3.up);
                float speed = Mathf.Min(step.magnitude / dt, topSpeed);
                playerSpeed = Mathf.Lerp(playerSpeed, speed, 1f - Mathf.Exp(-8f * dt));
                // The formation trails the route, so looking around does not swing everyone about.
                if (speed > .5f) heading = Vector3.Slerp(heading, step.normalized, 1f - Mathf.Exp(-4f * dt)).normalized;
                Vector3 place = target.position + Quaternion.LookRotation(heading) * offset;
                if (Time.time >= nextPath)
                {
                    nextPath = Time.time + .12f;
                    // Aim a little ahead: the path must not run out before the next one is ready.
                    if (NavMesh.SamplePosition(place + heading * (playerSpeed * .25f), out var hit, 2.5f, NavMesh.AllAreas))
                    {
                        if ((target.position - transform.position).sqrMagnitude > 22f * 22f) agent.Warp(hit.position);
                        else agent.SetDestination(hit.position);
                    }
                }

                // Measured from the live place in the formation, so the pace does not pulse with every new path.
                Vector3 gap = Vector3.ProjectOnPlane(place - transform.position, Vector3.up);
                bool keepingUp = playerSpeed > .5f && gap.magnitude < 2.5f;
                float left = keepingUp ? Vector3.Dot(gap, heading)
                    : Vector3.ProjectOnPlane(agent.destination - transform.position, Vector3.up).magnitude;
                walking = walking ? left > .25f || playerSpeed > .5f : gap.magnitude > .9f && left > .3f || left > .9f;
                // Match the player, then close or open the gap a little. Slow to a walk for the last steps.
                float pace = Mathf.Clamp(playerSpeed + (keepingUp ? left : left - .3f) * 1.2f, walkSpeed, topSpeed);
                agent.speed = Mathf.MoveTowards(agent.speed, pace, 9f * dt);
            }
            else
            {
                walking = false;
                playerSpeed = 0f;
            }
            if (target != null) lastTarget = target.position;
            agent.isStopped = !walking;

            Vector3 velocity = Vector3.ProjectOnPlane(agent.velocity, Vector3.up);
            float actual = velocity.magnitude;
            // Face the way the feet travel, otherwise they slide sideways through every corner.
            if (actual > .2f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(velocity), 540f * dt);
            shownSpeed = Mathf.Lerp(shownSpeed, actual, 1f - Mathf.Exp(-18f * dt));
            Stride(shownSpeed);
            SchoolFootPlant.Track(animator, actual);
        }

        // Blend tree: 0 idle, 1 walk, 2 run. The blend and the playback rate together make a stride cover the ground travelled.
        private void Stride(float speed)
        {
            float blend, rate = 1f;
            if (speed < .04f) blend = 0f;
            else if (speed <= walkSpeed) blend = speed / walkSpeed;
            else if (speed < runSpeed)
            {
                // Clip lengths are blended too, so weigh the ground covered per cycle instead of the speed itself.
                float fromWalk = walkCycle * (speed - walkSpeed), fromRun = runCycle * (runSpeed - speed);
                blend = 1f + fromWalk / (fromWalk + fromRun);
            }
            else
            {
                blend = 2f;
                rate = speed / runSpeed;
            }
            animator.SetFloat(Speed, blend);
            animator.SetFloat(Gait, rate);
        }
    }
}
