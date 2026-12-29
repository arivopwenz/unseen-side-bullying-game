using UnityEngine;

namespace BullyingGame.LevelOne
{
    public sealed class BekalCutsceneProps : MonoBehaviour
    {
        [SerializeField] private Renderer bimaLunchBox, bimaBottle, memetLunchBox, rakaBottle;
        [SerializeField] private double transferTime = 28.05;

        // Small acting layer on top of the Timeline clips: where someone looks and how far they lean.
        [System.Serializable]
        public struct Beat
        {
            public Animator actor;
            [Tooltip("Whose head to look at. Empty: turn by Yaw.")] public Animator lookAt;
            public float yaw, pitch, lean;
            public float start, end, fade;
        }
        [SerializeField] private Beat[] acting = System.Array.Empty<Beat>();

        public Renderer BimaLunchBox => bimaLunchBox;
        public Renderer BimaBottle => bimaBottle;
        public Renderer MemetLunchBox => memetLunchBox;
        public Renderer RakaBottle => rakaBottle;
        public bool IsConfigured => bimaLunchBox != null && bimaBottle != null && memetLunchBox != null && rakaBottle != null;

        const float BottleDelay = .29f;

        public void Evaluate(double time)
        {
            if (!IsConfigured) return;
            bool transferred = time >= transferTime;
            bimaLunchBox.enabled = !transferred;
            memetLunchBox.enabled = transferred;
            rakaBottle.enabled = time >= transferTime + BottleDelay;
            bimaBottle.enabled = !rakaBottle.enabled;
        }

        internal void Pose(double time)
        {
            foreach (var beat in acting) Act(beat, (float)time);
            if (!IsConfigured) return;
            float t = (float)(time - transferTime);
            Carry(bimaLunchBox, memetLunchBox, t, false);
            Carry(bimaBottle, rakaBottle, t - BottleDelay, true);
        }

        static void Act(Beat beat, float time)
        {
            if (!beat.actor || !beat.actor.isHuman) return;
            float fade = Mathf.Max(.05f, beat.fade);
            float w = Ease(time, beat.start, beat.start + fade) * (1 - Ease(time, beat.end - fade, beat.end));
            if (w <= 0) return;
            var root = beat.actor.transform;
            var spine = beat.actor.GetBoneTransform(HumanBodyBones.Spine);
            var chest = beat.actor.GetBoneTransform(HumanBodyBones.Chest);
            var neck = beat.actor.GetBoneTransform(HumanBodyBones.Neck);
            var head = beat.actor.GetBoneTransform(HumanBodyBones.Head);
            float yaw = beat.yaw, pitch = beat.pitch;
            var target = beat.lookAt ? beat.lookAt.GetBoneTransform(HumanBodyBones.Head) : null;
            if (target && head)
            {
                var local = root.InverseTransformDirection(target.position - head.position);
                yaw += Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, -80, 80);
                pitch += Mathf.Clamp(-Mathf.Atan2(local.y, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg, -25, 25);
            }
            // The shoulders follow a wide turn; the neck alone would look broken.
            float torso = yaw * .3f * Mathf.InverseLerp(25, 70, Mathf.Abs(yaw));
            Turn(spine, root, torso * .5f * w, beat.lean * .6f * w);
            Turn(chest, root, torso * .5f * w, beat.lean * .4f * w);
            Turn(neck, root, (yaw - torso) * .4f * w, (pitch - beat.lean * .5f) * .4f * w);
            Turn(head, root, (yaw - torso) * .6f * w, (pitch - beat.lean * .5f) * .6f * w);
        }

        static void Turn(Transform bone, Transform root, float yaw, float pitch)
        {
            if (bone) bone.rotation = Quaternion.AngleAxis(yaw, root.up) * Quaternion.AngleAxis(pitch, root.right) * bone.rotation;
        }

        static float Ease(float t, float a, float b) =>
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, t));

        static void Carry(Renderer original, Renderer stolen, float t, bool bottle)
        {
            var from = new Grip(original);
            var to = new Grip(stolen, bottle);
            if (!from.Valid || !to.Valid) return;
            var contact = (from.Shoulder + to.Shoulder) * .5f - Vector3.up * (bottle ? .08f : .145f);
            float reach = Ease(t, -.45f, -.04f);
            float pull = Ease(t, .03f, .51f);
            var offer = Vector3.Lerp(from.Rest, contact, reach);
            var take = Vector3.Lerp(contact, to.Rest, pull);
            // Both hands share one bottle for a moment: Bima keeps the lower half, Raka takes the upper.
            var low = bottle ? Vector3.down * (.08f * reach) : Vector3.zero;
            var grasp = from.Hold(offer + low, 1 - Ease(t, .04f, .55f), bottle, true) - low;
            // Keep the pickup continuous even when Bima reaches his arm's limit.
            if (t <= .51f) take = Vector3.Lerp(grasp, to.Rest, pull);
            float arrive = Ease(t, -.52f, -.035f);
            if (bottle)
            {
                var held = to.HoldBottle(take, arrive, Ease(t, -.16f, .02f));
                if (t >= 0) take = held;
            }
            else to.Hold(take, arrive, false, false);
            var item = t < 0 ? original : stolen;
            var center = t < 0 ? grasp : take;
            var facing = pull >= 1 ? -to.Forward : Vector3.Slerp(from.Forward, -to.Forward, pull);
            item.transform.rotation = Quaternion.LookRotation(facing, Vector3.up) * Quaternion.Euler(-90, 0, 0);
            item.transform.position += center - item.transform.TransformPoint(item.localBounds.center);
        }

        // Both copies live below a grip on the corresponding Mixamo hand.
        readonly struct Grip
        {
            // The bottle's body, measured from its mesh: its axis sits a little behind the bounds
            // centre, and the strap on its side lies between the body and the palm.
            const float PalmReach = .105f, PalmGap = .088f, AxisBack = .013f, GripHeight = .002f, BodyRadius = .069f;

            readonly Transform hand, lower, upper, root;
            readonly bool holdsBottle;
            public bool Valid => upper && root;
            public Vector3 Shoulder => upper.position;
            public Vector3 Forward => root.forward;
            public Vector3 Rest => holdsBottle
                ? Shoulder + Forward * .33f - Vector3.up * .2f - root.right * .05f
                : Shoulder + Forward * .31f - Vector3.up * .18f;

            public Grip(Renderer item, bool takesBottle = false)
            {
                holdsBottle = takesBottle;
                hand = item.transform.parent.parent;
                lower = hand.parent;
                upper = lower.parent;
                root = item.GetComponentInParent<Animator>().transform;
            }

            public Vector3 Hold(Vector3 center, float weight, bool bottle, bool bima)
            {
                if (weight <= 0) return center;
                var u = upper.localRotation;
                var l = lower.localRotation;
                var h = hand.localRotation;
                var palm = bottle ? root.right : Vector3.down;
                var offset = Forward * .085f - Vector3.up * (bottle ? .035f : .09f);
                if (bima)
                    offset = bottle ? Forward * .09f + palm * .099f
                        : Forward * .102f + palm * .114f;
                var target = center - offset;
                var side = Vector3.Dot(Shoulder - root.position, root.right) < 0 ? -root.right : root.right;
                LevelOneBottleGrab.ReachArm(upper, lower, hand, side, target);
                hand.rotation = bima ? Quaternion.LookRotation(palm, Forward)
                    : Quaternion.FromToRotation(hand.up, Forward - Vector3.up * .4f) * hand.rotation;
                if (bima) CurlFingers(weight, bottle);
                var gripPoint = hand.position + offset;
                hand.localRotation = Quaternion.Slerp(h, hand.localRotation, weight);
                lower.localRotation = Quaternion.Slerp(l, lower.localRotation, weight);
                upper.localRotation = Quaternion.Slerp(u, upper.localRotation, weight);
                return gripPoint;
            }

            // Raka's right hand: palm on the side of the bottle, fingers around the front, thumb around the back.
            public Vector3 HoldBottle(Vector3 center, float weight, float close)
            {
                if (weight <= 0) return center;
                var u = upper.localRotation;
                var l = lower.localRotation;
                var h = hand.localRotation;
                var palm = -root.right;
                var offset = Forward * (PalmReach + AxisBack) + palm * PalmGap - Vector3.up * GripHeight;
                // Come in from the side with an open hand, then close on the bottle.
                LevelOneBottleGrab.ReachArm(upper, lower, hand, root.right, center - offset - palm * (.05f * (1 - close)));
                hand.rotation = Quaternion.LookRotation(palm, Forward);
                Wrap("Index", BodyRadius - .006f, 1, close);
                Wrap("Middle", BodyRadius, 1, close);
                Wrap("Ring", BodyRadius, 1, close);
                Wrap("Thumb", BodyRadius, -1, close);
                var gripPoint = hand.position + offset;
                hand.localRotation = Quaternion.Slerp(h, hand.localRotation, weight);
                lower.localRotation = Quaternion.Slerp(l, lower.localRotation, weight);
                upper.localRotation = Quaternion.Slerp(u, upper.localRotation, weight);
                return gripPoint;
            }

            // Lays each finger segment on a circle around the bottle, so nothing sinks in or hovers.
            void Wrap(string finger, float radius, float turn, float weight)
            {
                var joint = hand.Find("mixamorig:RightHand" + finger + "1");
                var axis = hand.position + hand.up * PalmReach + hand.forward * PalmGap;
                for (int i = 0; i < 3 && joint && joint.childCount > 0; i++)
                {
                    var next = joint.GetChild(0);
                    float length = Vector3.Distance(joint.position, next.position);
                    var inward = Vector3.ProjectOnPlane(axis - joint.position, hand.right);
                    float distance = inward.magnitude;
                    if (length < .001f || distance < .001f) return;
                    float cos = distance * distance > radius * radius + length * length
                        ? Mathf.Sqrt(1 - radius * radius / (distance * distance))
                        : (distance * distance + length * length - radius * radius) / (2 * distance * length);
                    float angle = Mathf.Acos(Mathf.Clamp(cos, -1, 1)) * Mathf.Rad2Deg;
                    var direction = Quaternion.AngleAxis(-angle * turn, hand.right) * inward;
                    var bend = Quaternion.FromToRotation(next.position - joint.position, direction);
                    joint.rotation = Quaternion.Slerp(Quaternion.identity, bend, weight) * joint.rotation;
                    joint = next;
                }
            }

            // LittleScholar uses one shared finger chain per hand. Align each segment
            // in palm space so the walking and turning clips cannot twist the grip.
            void CurlFingers(float weight, bool bottle)
            {
                var joint = hand.Find(bottle ? "mixamorig:LeftHandIndex1" : "mixamorig:RightHandIndex1");
                for (int i = 0; i < 3 && joint && joint.childCount > 0; i++)
                {
                    var next = joint.GetChild(0);
                    float angle = i == 0 ? 32f : i == 1 ? 92f : (bottle ? 144f : 168f);
                    var direction = Quaternion.AngleAxis(angle, hand.right) * hand.up;
                    var bend = Quaternion.FromToRotation(next.position - joint.position, direction);
                    joint.rotation = Quaternion.Slerp(Quaternion.identity, bend, weight) * joint.rotation;
                    joint = next;
                }
            }
        }
    }
}
