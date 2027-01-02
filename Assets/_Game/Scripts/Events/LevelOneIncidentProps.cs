using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Playables;

namespace BullyingGame.LevelOne
{
    public sealed class LevelOneIncidentProps : MonoBehaviour
    {
        [SerializeField] private Transform lunchBox, bottle, pickupSpot, bottleRecovery;
        [SerializeField] private Transform bimaLunchGrip, bimaBottleGrip;
        [SerializeField] private Animator bima, memet;
        [SerializeField] private NavMeshAgent memetAgent, rakaAgent;
        [SerializeField] private Transform memetBehindCanteen, rakaBehindCanteen;
        [SerializeField] private double transferTime = 27.85;
        [SerializeField, Min(.01f)] private float transferDuration = .35f;

        private enum Stage { Desk, Reaching, Carrying, Timeline, AfterIncident, Returned }
        private Stage stage;
        private Arm bimaRight, bimaLeft, memetRight, shotBimaRight, shotBimaLeft, shotMemet, shotRaka;
        private PlayableDirector timeline;
        private Renderer[] hiddenGameplayProps;
        private Transform lunchHome, bottleHome;
        private Quaternion lunchRotation, bottleRotation;
        private Vector3 lunchDesk, bottleDesk, lunchCenter, bottleCenter;
        private float lunchHalfHeight, bottleHalfHeight;
        private float reach;
        private static readonly int Speed = Animator.StringToHash("Speed");
        private Transform spine, head;

        public Vector3 PickupPosition => pickupSpot.position;

        private void Awake()
        {
            // Must happen before DistanceRenderCuller collects the props in Start.
            lunchBox.gameObject.AddComponent<Core.CarriedProp>();
            bottle.gameObject.AddComponent<Core.CarriedProp>();
            bimaRight = new Arm(bima, true);
            bimaLeft = new Arm(bima, false);
            if (bima != null && bima.isHuman)
            {
                spine = bima.GetBoneTransform(HumanBodyBones.Spine);
                head = bima.GetBoneTransform(HumanBodyBones.Head);
            }
            memetRight = new Arm(memet, true);
            lunchHome = lunchBox.parent;
            bottleHome = bottle.parent;
            lunchDesk = lunchBox.position;
            bottleDesk = bottle.position;
            lunchRotation = lunchBox.rotation;
            bottleRotation = bottle.rotation;
            lunchCenter = MeshCenterOffset(lunchBox);
            bottleCenter = MeshCenterOffset(bottle);
            lunchHalfHeight = HalfHeight(lunchBox);
            bottleHalfHeight = HalfHeight(bottle);
        }

        private static Vector3 MeshCenterOffset(Transform prop)
        {
            var renderer = prop.GetComponentInChildren<Renderer>();
            return renderer != null ? prop.InverseTransformPoint(renderer.bounds.center) : Vector3.zero;
        }

        // Both props stand upright on the desk when this is measured.
        private static float HalfHeight(Transform prop)
        {
            var renderer = prop.GetComponentInChildren<Renderer>(true);
            return renderer != null ? renderer.bounds.extents.y : .1f;
        }

        public IEnumerator PickUp()
        {
            var actor = bima.transform;
            var agent = actor.GetComponent<NavMeshAgent>();
            var start = actor.position;
            var rotation = actor.rotation;
            var center = (lunchDesk + bottleDesk) * .5f;
            var forward = Vector3.Cross(lunchDesk - bottleDesk, Vector3.up).normalized;
            if (forward.sqrMagnitude < .001f) forward = actor.forward;
            if (Vector3.Dot(forward, center - start) < 0f) forward = -forward;
            var stance = center - forward * .36f;
            stance.y = start.y;
            var facing = Quaternion.LookRotation(forward);
            // The baked aisle ends before the desk edge. Step in and return to the agent.
            bool syncPosition = agent != null && agent.updatePosition;
            bool syncRotation = agent != null && agent.updateRotation;
            if (agent != null) agent.updatePosition = agent.updateRotation = false;
            try
            {
                float approach = Mathf.Max(.38f, Vector3.Distance(start, stance) / 1.25f);
                for (float time = 0f; time < approach; time += Time.deltaTime)
                {
                    float t = Mathf.SmoothStep(0f, 1f, time / approach);
                    var next = Vector3.Lerp(start, stance, t);
                    float speed = Vector3.Distance(next, actor.position) / Mathf.Max(.001f, Time.deltaTime);
                    bima.SetFloat(Speed, speed, .08f, Time.deltaTime);
                    BullyingGame.NPC.SchoolFootPlant.Track(bima, speed);
                    actor.SetPositionAndRotation(next, Quaternion.Slerp(rotation, facing, t));
                    yield return null;
                }
                actor.SetPositionAndRotation(stance, facing);
                stage = Stage.Reaching;
                for (float time = 0f; time < 2.1f; time += Time.deltaTime)
                {
                    reach = time / 2.1f;
                    var next = Vector3.Lerp(stance, start, Smooth(.49f, .79f, reach));
                    float speed = Vector3.Distance(next, actor.position) / Mathf.Max(.001f, Time.deltaTime);
                    bima.SetFloat(Speed, speed);
                    BullyingGame.NPC.SchoolFootPlant.Track(bima, speed);
                    actor.position = next;
                    actor.rotation = Quaternion.Slerp(facing, rotation, Smooth(.77f, 1f, reach));
                    yield return null;
                }
                Carry();
            }
            finally
            {
                if (actor != null) actor.SetPositionAndRotation(start, rotation);
                if (bima != null) bima.SetFloat(Speed, 0f);
                if (agent != null)
                {
                    if (agent.isOnNavMesh && syncPosition) agent.nextPosition = start;
                    agent.updatePosition = syncPosition;
                    agent.updateRotation = syncRotation;
                }
            }
        }

        public void Carry()
        {
            RestoreGameplayProps();
            stage = Stage.Carrying;
        }

        public void PlayTimeline(PlayableDirector director)
        {
            lunchBox.SetParent(lunchHome, true);
            bottle.SetParent(bottleHome, true);
            timeline = director;
            foreach (var output in director.playableAsset.outputs)
            {
                if (!(output.sourceObject is BekalPropsTrack) ||
                    !(director.GetGenericBinding(output.sourceObject) is BekalCutsceneProps props) || !props.IsConfigured) continue;

                hiddenGameplayProps = lunchBox.GetComponentsInChildren<Renderer>(true)
                    .Concat(bottle.GetComponentsInChildren<Renderer>(true))
                    .Where(renderer => !renderer.forceRenderingOff).ToArray();
                foreach (var renderer in hiddenGameplayProps) renderer.forceRenderingOff = true;
                stage = Stage.Timeline;
                return;
            }
            foreach (var output in director.playableAsset.outputs)
            {
                if (!(director.GetGenericBinding(output.sourceObject) is Animator actor) || !actor.isHuman) continue;
                switch (actor.name)
                {
                    case "Bima_Guide":
                        shotBimaRight = new Arm(actor, true);
                        shotBimaLeft = new Arm(actor, false);
                        break;
                    case "Memet": shotMemet = new Arm(actor, true); break;
                    case "Raka": shotRaka = new Arm(actor, true); break;
                }
            }
            stage = Stage.Timeline;
        }

        public void AfterIncident(bool bottleTaken)
        {
            RestoreGameplayProps();
            timeline = null;
            stage = Stage.AfterIncident;
            PlaceAtExit(memetAgent, memetBehindCanteen);
            PlaceAtExit(rakaAgent, rakaBehindCanteen);
            if (!bottleTaken)
            {
                bottle.SetParent(bottleHome, true);
                bottle.SetPositionAndRotation(bottleRecovery.position, bottleRecovery.rotation);
            }
        }

        public NavMeshAgent Pursuer => memetAgent;
        internal Transform LunchBox => lunchBox;
        private Transform playerLunchHand;
        public Transform Raka => rakaAgent.transform;
        public void PlaceLunch(Vector3 surface, Transform carryingHand = null)
        {
            stage = Stage.Desk;
            playerLunchHand = carryingHand;
            lunchBox.gameObject.SetActive(true);
            if (carryingHand != null)
            {
                lunchBox.SetParent(carryingHand, true);
                return;
            }
            lunchBox.SetParent(lunchHome, true);
            lunchBox.rotation = lunchRotation;
            lunchBox.position = surface;
            var renderer = lunchBox.GetComponentInChildren<Renderer>(true);
            if (renderer != null) lunchBox.position += Vector3.up * (surface.y - renderer.bounds.min.y);
        }

        /// <summary>Bima has both items back, so this component now poses both of his arms.</summary>
        internal bool BimaHoldsReturnedItems => stage == Stage.Returned;

        public void ReturnLunch()
        {
            playerLunchHand = null;
            lunchBox.gameObject.SetActive(true);
            lunchBox.SetParent(bimaLeft.Valid ? bimaLeft.Hand : bimaLunchGrip, true);
            stage = Stage.Returned;
        }

        private void RestoreGameplayProps()
        {
            if (hiddenGameplayProps == null) return;
            foreach (var renderer in hiddenGameplayProps)
                if (renderer != null) renderer.forceRenderingOff = false;
            hiddenGameplayProps = null;
        }

        private static void PlaceAtExit(NavMeshAgent actor, Transform destination)
        {
            if (actor == null || destination == null) return;

            if (actor.isActiveAndEnabled && actor.Warp(destination.position))
                actor.ResetPath();
            else
                actor.transform.position = destination.position;
            actor.transform.rotation = destination.rotation;
        }

        private void LateUpdate()
        {
            if (playerLunchHand && lunchBox.parent == playerLunchHand)
            {
                var actor = playerLunchHand.GetComponentInParent<Animator>().transform;
                LevelOneBottleGrab.PoseCarryWrist(playerLunchHand, actor.forward, Vector3.down, 1f);
                lunchBox.rotation = actor.rotation * lunchRotation;
                var renderer = lunchBox.GetComponentInChildren<Renderer>();
                var bounds = renderer.bounds;
                var handle = new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);
                var palm = playerLunchHand.position + playerLunchHand.up * .16f + playerLunchHand.forward * .045f;
                lunchBox.position += palm - handle;
            }
            switch (stage)
            {
                case Stage.Reaching:
                    float lean = Smooth(0f, .25f, reach) * (1f - Smooth(.74f, .98f, reach));
                    if (spine != null && head != null)
                    {
                        var upright = Vector3.up + bima.transform.forward * .12f;
                        var correction = Quaternion.FromToRotation(head.position - spine.position, upright);
                        spine.rotation = Quaternion.Slerp(Quaternion.identity, correction, lean) * spine.rotation;
                        var gaze = bima.transform.forward - Vector3.up * .38f;
                        var nod = Quaternion.FromToRotation(head.forward, gaze);
                        head.rotation = Quaternion.Slerp(Quaternion.identity, nod, lean) * head.rotation;
                    }
                    ReachFor(bimaRight, lunchBox, lunchDesk, lunchCenter, lunchRotation, .055f, reach);
                    ReachFor(bimaLeft, bottle, bottleDesk, bottleCenter, bottleRotation, .035f, reach - .055f);
                    break;
                case Stage.Carrying:
                    PositionAtGrip(lunchBox, lunchCenter, lunchRotation, bimaRight, bimaLunchGrip, .055f);
                    PositionAtGrip(bottle, bottleCenter, bottleRotation, bimaLeft, bimaBottleGrip, .035f);
                    break;
                case Stage.Timeline:
                    if (hiddenGameplayProps != null) break;
                    float transfer = Mathf.SmoothStep(0f, 1f,
                        Mathf.Clamp01((float)(timeline.time - transferTime) / transferDuration));
                    PositionDuringTransfer(lunchBox, lunchCenter, lunchRotation, bimaLunchGrip, shotBimaRight, shotMemet, transfer);
                    PositionDuringTransfer(bottle, bottleCenter, bottleRotation, bimaBottleGrip, shotBimaLeft, shotRaka, transfer);
                    break;
                case Stage.AfterIncident:
                    memetRight.Pose(memetRight.HoldPosition);
                    PositionAtHand(lunchBox, lunchCenter, lunchRotation, memetRight, memetRight, 0f);
                    break;
                case Stage.Returned:
                    // Same hands as the end of the handover cutscene: bottle right, lunch left.
                    RestOnPalm(bimaLeft, lunchBox, lunchCenter, lunchHalfHeight, 0f);
                    if (bimaRight.Valid && bottle.IsChildOf(bimaRight.Hand))
                        RestOnPalm(bimaRight, bottle, bottleCenter, bottleHalfHeight, 25f);
                    break;
            }
        }

        // Matches the final pose of BimaHandoffClip, so nothing jumps when the cutscene ends.
        private static void RestOnPalm(Arm arm, Transform prop, Vector3 center, float halfHeight, float turn)
        {
            if (!arm.Valid) return;
            var forward = arm.Forward;
            var middle = arm.Shoulder + forward * .38f - Vector3.up * .17f;
            arm.Pose(middle - forward * .13f - Vector3.up * (halfHeight + .018f));
            arm.Hand.rotation = Quaternion.LookRotation(Vector3.up, forward);
            // The idle clip curls the fingers up, straight through whatever rests on the palm.
            foreach (Transform finger in arm.Hand)
                if (finger != prop && finger.name.Contains("Hand") && !finger.name.Contains("Thumb"))
                    StraightenFinger(finger, forward - Vector3.up * .12f);
            prop.rotation = Quaternion.LookRotation(-forward, Vector3.up) * Quaternion.Euler(-90f, turn, 0f);
            prop.position = middle - prop.TransformVector(center);
        }

        private static void StraightenFinger(Transform joint, Vector3 direction)
        {
            while (joint.childCount > 0)
            {
                var next = joint.GetChild(0);
                joint.rotation = Quaternion.FromToRotation(next.position - joint.position, direction) * joint.rotation;
                joint = next;
            }
        }

        private static void PositionAtGrip(Transform prop, Vector3 center, Quaternion rotation, Arm arm, Transform grip, float height)
        {
            if (!arm.Valid) return;
            if (grip != null && prop.parent != grip) prop.SetParent(grip, true);
            arm.Pose(arm.CarryPosition);
            arm.AlignWrist(1f);
            AlignToPalm(arm, prop, center, rotation, height);
        }

        private static void PositionDuringTransfer(Transform prop, Vector3 center, Quaternion rotation,
            Transform grip, Arm from, Arm to, float blend)
        {
            if (grip == null || !from.Valid)
            {
                PositionAtHand(prop, center, rotation, from, to, blend);
                return;
            }

            var source = from.Hand.TransformPoint(grip.localPosition);
            var sourceRotation = from.Hand.rotation * grip.localRotation;
            if (!to.Valid)
            {
                prop.SetPositionAndRotation(source, sourceRotation);
                return;
            }

            prop.rotation = rotation;
            var destination = to.Hand.position - prop.TransformVector(center);
            prop.SetPositionAndRotation(Vector3.Lerp(source, destination, blend),
                Quaternion.Slerp(sourceRotation, rotation, blend));
        }

        private static float Smooth(float start, float end, float time) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, end, time));

        private static void AlignToPalm(Arm arm, Transform prop, Vector3 center, Quaternion rotation, float height)
        {
            prop.rotation = rotation;
            prop.position = arm.Palm - Vector3.up * height - prop.TransformVector(center);
        }

        private static void ReachFor(Arm arm, Transform prop, Vector3 desk, Vector3 center, Quaternion rotation, float height, float time)
        {
            if (!arm.Valid) return;
            var contact = desk + prop.TransformVector(center) + Vector3.up * height - arm.PalmOffset;
            float extend = Smooth(0f, .26f, time);
            float lift = Smooth(.29f, .43f, time);
            float retract = Smooth(.73f, .94f, time);
            var raised = contact + Vector3.up * (.09f * lift)
                + Vector3.ProjectOnPlane(arm.CarryPosition - contact, Vector3.up) * lift;
            var target = Vector3.Lerp(raised, arm.CarryPosition, retract);
            float arc = Mathf.Sin(extend * Mathf.PI) * .11f;
            arm.Pose(Vector3.Lerp(arm.Hand.position, target, extend) + Vector3.up * arc);
            arm.AlignWrist(extend);
            if (time >= .29f) AlignToPalm(arm, prop, center, rotation, height);
        }

        private static void PositionAtHand(Transform prop, Vector3 center, Quaternion rotation, Arm from, Arm to, float blend)
        {
            if (!from.Valid) from = to;
            if (!to.Valid) to = from;
            if (!from.Valid) return;
            prop.rotation = rotation;
            prop.position = Vector3.Lerp(from.Hand.position, to.Hand.position, blend) - prop.TransformVector(center);
        }

        private readonly struct Arm
        {
            private readonly Transform actor, upper, lower;
            private readonly float side;
            public readonly Transform Hand;
            public bool Valid => Hand != null && upper != null && lower != null;
            public Vector3 Shoulder => upper.position;
            public Vector3 Forward => actor.forward;
            public Vector3 HoldPosition => !Valid ? Vector3.zero :
                upper.position + actor.forward * .21f - Vector3.up * .24f + actor.right * (side * .07f);
            public Vector3 CarryPosition => upper.position + actor.forward * .23f - Vector3.up * .08f + actor.right * (side * .045f);
            public Vector3 PalmOffset => actor.forward * .085f;
            public Vector3 Palm => Hand.position + PalmOffset;

            public void AlignWrist(float weight)
            {
                var turn = Quaternion.FromToRotation(Hand.up, actor.forward - Vector3.up * .2f);
                Hand.rotation = Quaternion.Slerp(Quaternion.identity, turn, weight) * Hand.rotation;
            }

            public Arm(Animator animator, bool right)
            {
                side = right ? 1f : -1f;
                bool human = animator != null && animator.isHuman;
                if (human && !animator.hasTransformHierarchy)
                    AnimatorUtility.DeoptimizeTransformHierarchy(animator.gameObject);
                actor = human ? animator.transform : null;
                upper = human ? animator.GetBoneTransform(right ? HumanBodyBones.RightUpperArm : HumanBodyBones.LeftUpperArm) : null;
                lower = human ? animator.GetBoneTransform(right ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm) : null;
                Hand = human ? animator.GetBoneTransform(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand) : null;
            }

            public void Pose(Vector3 target)
            {
                if (Valid) LevelOneBottleGrab.ReachArm(upper, lower, Hand, actor.right * side, target);
            }
        }
    }
}
