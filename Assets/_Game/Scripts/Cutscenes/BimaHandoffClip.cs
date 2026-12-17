using BullyingGame.LevelOne;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace BullyingGame.Cutscenes
{
    public sealed class BimaHandoffClip : PlayableAsset, ITimelineClipAsset
    {
        [SerializeField] private ExposedReference<Animator> aji, bima;
        [SerializeField] private ExposedReference<Transform> bottle, lunch;
        [Header("Contact times in clip seconds")]
        [SerializeField] private float bottleContact = 9.1f, lunchContact = 9.8f;

        public ClipCaps clipCaps => ClipCaps.None;

        internal void RegisterProps(PlayableDirector director, IPropertyCollector driver)
        {
            foreach (var prop in new[] { bottle.Resolve(director), lunch.Resolve(director) })
            {
                if (!prop) continue;
                driver.AddFromComponent(prop.gameObject, prop);
            }
        }

        public override Playable CreatePlayable(PlayableGraph graph, GameObject owner)
        {
            var resolver = graph.GetResolver();
            var playable = ScriptPlayable<Handoff>.Create(graph);
            var giver = aji.Resolve(resolver);
            var receiver = bima.Resolve(resolver);
            if (giver && receiver)
            {
                var pose = playable.GetBehaviour();
                pose.Bottle = new Transfer(giver, receiver, bottle.Resolve(resolver), true, bottleContact);
                pose.Lunch = new Transfer(giver, receiver, lunch.Resolve(resolver), false, lunchContact);
            }
            return playable;
        }

        private sealed class Handoff : PlayableBehaviour
        {
            public Transfer Bottle, Lunch;
            private float time;
            private bool pending;

            public override void OnPlayableCreate(Playable playable) =>
                CinemachineCore.CameraUpdatedEvent.AddListener(ApplyPose);

            public override void OnPlayableDestroy(Playable playable) =>
                CinemachineCore.CameraUpdatedEvent.RemoveListener(ApplyPose);

            public override void ProcessFrame(Playable playable, FrameData info, object playerData)
            {
                pending = info.effectiveWeight > 0f;
                time = (float)playable.GetTime();
            }

            // Timeline evaluates script tracks before humanoid animation. Solve once after
            // both rigs have their final pose, including when scrubbing in Scene view.
            private void ApplyPose(CinemachineBrain brain)
            {
                if (!pending) return;
                pending = false;
                Bottle?.Evaluate(time);
                Lunch?.Evaluate(time);
            }
        }

        private sealed class Transfer
        {
            readonly Arm giver, receiver;
            readonly Transform prop;
            readonly float contact;
            readonly bool isBottle;

            public Transfer(Animator aji, Animator bima, Transform item, bool bottle, float seconds)
            {
                giver = new Arm(aji, !bottle);
                receiver = new Arm(bima, bottle);
                prop = item;
                contact = seconds;
                isBottle = bottle;
            }

            // Both palms share a contact point. Sampling only clip time also supports reverse scrubbing.
            public void Evaluate(float time)
            {
                if (!prop || !giver.Valid || !receiver.Valid) return;
                float t = time - contact;
                float present = Ease(t, -1.5f, -.22f);
                float accept = Ease(t, .2f, 1.25f);
                Vector3 midpoint = (giver.Shoulder + receiver.Shoulder) * .5f;
                midpoint.y += isBottle ? .035f : -.045f;
                Vector3 offered = Vector3.Lerp(giver.Carry, midpoint, present);
                Vector3 received = Vector3.Lerp(midpoint, receiver.Carry, accept);
                Vector3 center = t < 0 ? offered : received;
                float support = isBottle ? .145f : .09f;
                giver.Support(offered, support, 1f - Ease(t, .1f, .95f));
                receiver.Support(received, support, Ease(t, -1.05f, -.08f));
                var facing = Quaternion.LookRotation(giver.Forward, Vector3.up);
                var endFacing = Quaternion.LookRotation(-receiver.Forward, Vector3.up);
                prop.SetPositionAndRotation(center, Quaternion.Slerp(facing, endFacing, accept) *
                    Quaternion.Euler(-90f, isBottle ? 25f : 0f, 0f));
            }

            static float Ease(float t, float from, float to) =>
                Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, t));
        }

        private readonly struct Arm
        {
            readonly Transform root, upper, lower, hand;
            readonly float side;
            public bool Valid => upper && lower && hand;
            public Vector3 Shoulder => upper.position;
            public Vector3 Forward => root.forward;
            public Vector3 Carry => Shoulder + Forward * .38f - Vector3.up * .17f;

            public Arm(Animator actor, bool right)
            {
                root = actor.transform;
                side = right ? 1f : -1f;
                upper = actor.GetBoneTransform(right ? HumanBodyBones.RightUpperArm : HumanBodyBones.LeftUpperArm);
                lower = actor.GetBoneTransform(right ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm);
                hand = actor.GetBoneTransform(right ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
            }

            public void Support(Vector3 center, float height, float weight)
            {
                if (weight <= 0f) return;
                Vector3 target = center - Forward * .13f - Vector3.up * height;
                var upperRest = upper.localRotation;
                var lowerRest = lower.localRotation;
                var handRest = hand.localRotation;
                LevelOneBottleGrab.ReachArm(upper, lower, hand, root.right * side, target);
                hand.rotation = Quaternion.LookRotation(Vector3.up, Forward);
                hand.localRotation = Quaternion.Slerp(handRest, hand.localRotation, weight);
                lower.localRotation = Quaternion.Slerp(lowerRest, lower.localRotation, weight);
                upper.localRotation = Quaternion.Slerp(upperRest, upper.localRotation, weight);
            }
        }
    }
}
