using UnityEngine;

namespace BullyingGame.NPC
{
    // Invoked only by travelling characters. Seated poses, dialogue and timelines own their feet.
    [DefaultExecutionOrder(950), DisallowMultipleComponent]
    internal sealed class SchoolFootPlant : MonoBehaviour
    {
        struct Leg
        {
            internal Transform thigh, shin, foot;
            internal float sole, weight, age;
            internal Vector3 anchor, previous;
            internal bool planted;
        }

        Leg left, right;
        Animator actor;
        Vector3 previousPosition;
        int lastStep = -10;
        float speed;
        readonly RaycastHit[] hits = new RaycastHit[12];

        internal static void Track(Animator actor, float speed)
        {
            if (!actor || !actor.isActiveAndEnabled || !actor.isHuman || speed < .08f) return;
            if (!actor.TryGetComponent(out SchoolFootPlant plant))
                plant = actor.gameObject.AddComponent<SchoolFootPlant>();
            plant.speed = speed;
            plant.lastStep = Time.frameCount;
            plant.enabled = true;
        }

        void Awake()
        {
            actor = GetComponent<Animator>();
            left = Rig(HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, actor.leftFeetBottomHeight);
            right = Rig(HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, actor.rightFeetBottomHeight);
        }

        Leg Rig(HumanBodyBones thigh, HumanBodyBones shin, HumanBodyBones foot, float sole) => new Leg
        {
            thigh = actor.GetBoneTransform(thigh), shin = actor.GetBoneTransform(shin),
            foot = actor.GetBoneTransform(foot), sole = Mathf.Clamp(sole, .035f, .19f)
        };

        void OnEnable()
        {
            previousPosition = transform.position;
            ResetLeg(ref left);
            ResetLeg(ref right);
        }

        static void ResetLeg(ref Leg leg)
        {
            leg.planted = false;
            leg.age = leg.weight = 0;
            if (leg.foot) leg.previous = leg.foot.position;
        }

        void LateUpdate()
        {
            if (!actor || !actor.isActiveAndEnabled || Time.frameCount != lastStep)
            {
                enabled = false;
                return;
            }
            var travel = transform.position - previousPosition;
            previousPosition = transform.position;
            if (Time.deltaTime <= 0f || travel.sqrMagnitude > 1f || Mathf.Abs(travel.y) > .23f)
            {
                ResetLeg(ref left);
                ResetLeg(ref right);
                return;
            }
            travel.y = 0;
            Solve(ref left, travel);
            Solve(ref right, travel);
        }

        void Solve(ref Leg leg, Vector3 travel)
        {
            if (!leg.foot || !leg.shin || !leg.thigh) return;
            var foot = leg.foot.position;
            var relativeStep = foot - leg.previous - travel;
            leg.previous = foot;
            var probe = new Vector3(foot.x, transform.position.y + .32f, foot.z);
            int count = Physics.RaycastNonAlloc(probe, Vector3.down, hits, .72f, ~0, QueryTriggerInteraction.Ignore);
            float ground = float.NegativeInfinity;
            for (int i = 0; i < count; i++)
            {
                var hit = hits[i];
                if (hit.normal.y < .68f || hit.collider is CharacterController || hit.transform.IsChildOf(transform)) continue;
                ground = Mathf.Max(ground, hit.point.y);
            }
            if (float.IsNegativeInfinity(ground)) { ResetLeg(ref leg); return; }

            float dt = Time.deltaTime;
            float sole = ground + leg.sole;
            float clearance = foot.y - sole;
            float forward = Vector3.Dot(relativeStep, travel.normalized) / dt;
            // Capture the stance foot on its rearward stroke. Release before toe-off.
            if (leg.planted)
            {
                leg.age += dt;
                if (forward > .2f || clearance > .13f || (leg.anchor - foot).sqrMagnitude > .055f ||
                    leg.age > Mathf.Clamp(.83f / speed, .16f, .56f))
                    leg.planted = false;
            }
            else if (forward < -.08f && clearance < .1f && clearance > -.15f && relativeStep.y < .018f)
            {
                leg.planted = true;
                leg.age = 0;
                leg.anchor = new Vector3(foot.x, sole, foot.z);
            }
            leg.weight = Mathf.MoveTowards(leg.weight, leg.planted ? 1 : 0, dt * 18);
            var target = Vector3.Lerp(foot, leg.anchor, leg.weight);
            if (clearance < 0 && clearance > -.15f) target.y = Mathf.Max(sole, target.y);
            if ((target - foot).sqrMagnitude < .000001f) return;

            // Solve both leg segments without stretching them or changing the animated ankle rotation.
            var hip = leg.thigh.position;
            var knee = leg.shin.position;
            var rotation = leg.foot.rotation;
            float upper = Vector3.Distance(hip, knee), lower = Vector3.Distance(knee, foot);
            var direction = (target - hip).normalized;
            float distance = Mathf.Clamp(Vector3.Distance(hip, target), Mathf.Abs(upper - lower) + .001f, upper + lower - .001f);
            float along = (upper * upper - lower * lower + distance * distance) / (2 * distance);
            var bend = Vector3.ProjectOnPlane(knee - hip, (foot - hip).normalized);
            if (bend.sqrMagnitude < .0001f) bend = transform.forward;
            bend = Vector3.ProjectOnPlane(bend, direction).normalized;
            var wanted = direction * along + bend * Mathf.Sqrt(Mathf.Max(0, upper * upper - along * along));
            leg.thigh.rotation = Quaternion.FromToRotation(knee - hip, wanted) * leg.thigh.rotation;
            leg.shin.rotation = Quaternion.FromToRotation(leg.foot.position - leg.shin.position,
                hip + direction * distance - leg.shin.position) * leg.shin.rotation;
            leg.foot.rotation = rotation;
        }
    }
}
