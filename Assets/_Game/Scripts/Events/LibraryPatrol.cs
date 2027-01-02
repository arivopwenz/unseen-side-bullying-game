using UnityEngine;
using UnityEngine.AI;

namespace BullyingGame.LevelOne
{
    // Walk the existing library actor on the same NavMesh as Radit. The confrontation
    // has its own Timeline actor, so it never competes with this path for root motion.
    internal sealed class LibraryPatrol
    {
        readonly Transform guard, player;
        readonly Animator animator;
        readonly NavMeshQueryFilter filter;
        readonly NavMeshPath path = new();
        readonly Vector3[] corners = new Vector3[24];
        readonly Vector3[] route;
        readonly RaycastHit[] sightHits = new RaycastHit[12];
        readonly BullyingGame.Player.PlayerMovement movement;
        readonly CharacterController controller;
        readonly int speed = Animator.StringToHash("Speed");
        int destination, corner, count;
        float dwell, look, sampleDelay, grace, follow, repath, awareness;
        bool sees, hears;
        Quaternion facing;

        internal float Awareness => awareness;
        internal bool Following => follow > 0;
        internal bool Alert => hears || awareness > .03f || Following;

        internal LibraryPatrol(Transform actor, Transform aji, Vector3[] patrol, NavMeshQueryFilter nav)
        {
            guard = actor;
            player = aji;
            route = patrol;
            filter = nav;
            movement = aji.GetComponent<BullyingGame.Player.PlayerMovement>();
            controller = aji.GetComponent<CharacterController>();
            animator = actor.GetComponent<Animator>();
            guard.gameObject.SetActive(true);
            animator.SetBool("Grounded", true);
            Reset();
        }

        internal void Reset()
        {
            guard.position = NavMesh.SamplePosition(route[0], out var start, 2f, filter) ? start.position : route[0];
            var direction = Flat(route[1] - route[0]);
            if (direction.sqrMagnitude > .001f) guard.rotation = Quaternion.LookRotation(direction);
            destination = 0;
            Resume(false);
            grace = 3f;
        }

        internal void Resume(bool shadow)
        {
            awareness = dwell = sampleDelay = repath = 0f;
            follow = shadow ? 4f : 0f;
            grace = follow + 4f;
            hears = sees = false;
            count = corner = 0;
        }

        internal void Stop()
        {
            animator.SetFloat(speed, 0);
            guard.gameObject.SetActive(false);
        }

        internal void Idle() => animator.SetFloat(speed, 0f);
        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }

        bool PathTo(Vector3 position)
        {
            count = corner = 0;
            if (!NavMesh.SamplePosition(position, out var goal, 1.5f, filter) ||
                !NavMesh.CalculatePath(guard.position, goal.position, filter, path) ||
                path.status != NavMeshPathStatus.PathComplete) return false;
            count = path.GetCornersNonAlloc(corners);
            return count > 0;
        }

        bool ClearSight(Vector3 delta)
        {
            Vector3 eye = guard.position + Vector3.up * 1.32f;
            int n = Physics.RaycastNonAlloc(eye, delta.normalized, sightHits, delta.magnitude, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var t = sightHits[i].transform;
                if (!t.IsChildOf(guard) && !t.IsChildOf(player)) return false;
            }
            return true;
        }

        internal bool Tick(float dt, int suspicion, bool searching)
        {
            grace -= dt;
            var delta = Flat(player.position - guard.position);
            float distance = delta.magnitude;
            float risk = suspicion / 100f;
            sampleDelay -= dt;
            if (sampleDelay <= 0)
            {
                sampleDelay = .1f;
                bool running = movement && movement.IsSprinting && controller && Flat(controller.velocity).sqrMagnitude > 1f;
                hears = grace <= 0 && running && distance < 6.5f;
                bool facingPlayer = distance < 1.2f || Vector3.Dot(guard.forward, delta.normalized) > .64f - risk * .2f;
                sees = grace <= 0 && facingPlayer && distance < 6.2f + risk * 2f && ClearSight(delta);
            }
            float gain = (searching ? 1.25f : .79f) + risk * .5f;
            awareness = Mathf.MoveTowards(awareness, sees ? 1 : 0, dt * (sees ? gain : 1.6f));
            if (awareness >= 1) { Idle(); return true; }

            if (follow > 0)
            {
                follow -= dt;
                if (follow <= 0) { count = 0; return false; }
                if ((repath -= dt) <= 0) { PathTo(player.position); repath = .5f; }
                if (distance < 2.25f) { Face(delta, dt); SetSpeed(0, dt); }
                else Walk(dt, 2f);
            }
            else if (hears || sees)
            {
                Face(delta, dt);
                SetSpeed(0, dt);
            }
            else if (count > 0 && distance < .85f && Vector3.Dot(guard.forward, delta) > 0)
            {
                // Turn back instead of walking through Aji during the grace period.
                count = corner = 0;
                destination = (destination + route.Length - 2) % route.Length;
                guard.rotation = Quaternion.RotateTowards(guard.rotation, Quaternion.LookRotation(-delta.normalized), 240f * dt);
                SetSpeed(0, dt);
            }
            else if (dwell > 0)
            {
                dwell -= dt;
                look += dt * (2.7f + risk);
                guard.rotation = Quaternion.RotateTowards(guard.rotation,
                    facing * Quaternion.Euler(0, 65f * Mathf.Sin(look), 0), dt * 145f);
                SetSpeed(0, dt);
            }
            else
            {
                if (corner >= count)
                {
                    destination = (destination + 1) % route.Length;
                    if (!PathTo(route[destination])) { SetSpeed(0, dt); return false; }
                }
                if (!Walk(dt, 1.42f + risk * .68f))
                {
                    dwell = 1.35f + risk * .65f;
                    look = 0;
                    facing = guard.rotation;
                }
            }
            return false;
        }

        void Face(Vector3 delta, float dt)
        {
            if (delta.sqrMagnitude > .001f)
                guard.rotation = Quaternion.RotateTowards(guard.rotation, Quaternion.LookRotation(delta), dt * 255f);
        }

        void SetSpeed(float value, float dt) => animator.SetFloat(speed, value, .12f, dt);

        bool Walk(float dt, float pace)
        {
            while (corner < count && Flat(corners[corner] - guard.position).sqrMagnitude < .018f) corner++;
            if (corner >= count) { SetSpeed(0, dt); return false; }
            Vector3 next = corners[corner];
            var dir = Flat(next - guard.position).normalized;
            Face(dir, dt);
            var step = pace * Mathf.Clamp01(Vector3.Dot(guard.forward, dir));
            guard.position = Vector3.MoveTowards(guard.position, next, step * dt);
            SetSpeed(step, dt);
            BullyingGame.NPC.SchoolFootPlant.Track(animator, step);
            return true;
        }

        internal void Approach() => PathTo(player.position);

        internal bool FacePlayer(float dt)
        {
            var delta = Flat(player.position - guard.position);
            if (delta.magnitude > 1.65f && Walk(dt, 2.65f)) return false;
            Face(delta, dt);
            SetSpeed(0, dt);
            return true;
        }
    }
}
