using UnityEngine;

namespace BullyingGame.LevelOne
{
    public sealed class BekalCutsceneProps : MonoBehaviour
    {
        [SerializeField] private Renderer bimaLunchBox, bimaBottle, memetLunchBox, rakaBottle;
        [SerializeField] private double transferTime = 28.05;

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
            if (!IsConfigured) return;
            float t = (float)(time - transferTime);
            Carry(bimaLunchBox, memetLunchBox, t, false);
            Carry(bimaBottle, rakaBottle, t - BottleDelay, true);
        }

        static float Ease(float t, float a, float b) =>
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, t));

        static void Carry(Renderer original, Renderer stolen, float t, bool bottle)
        {
            var from = new Grip(original);
            var to = new Grip(stolen);
            if (!from.Valid || !to.Valid) return;
            var contact = (from.Shoulder + to.Shoulder) * .5f - Vector3.up * (bottle ? .08f : .145f);
            float reach = Ease(t, -.45f, -.04f);
            float pull = Ease(t, .03f, .51f);
            var offer = Vector3.Lerp(from.Rest, contact, reach);
            var take = Vector3.Lerp(contact, to.Rest, pull);
            var grasp = from.Hold(offer, 1 - Ease(t, .04f, .55f), bottle, true);
            // Keep the pickup continuous even when Bima reaches his arm's limit.
            if (t <= .51f) take = Vector3.Lerp(grasp, to.Rest, pull);
            to.Hold(take, Ease(t, -.52f, -.035f), bottle, false);
            var item = t < 0 ? original : stolen;
            var center = t < 0 ? grasp : take;
            var facing = pull >= 1 ? -to.Forward : Vector3.Slerp(from.Forward, -to.Forward, pull);
            item.transform.rotation = Quaternion.LookRotation(facing, Vector3.up) * Quaternion.Euler(-90, 0, 0);
            item.transform.position += center - item.transform.TransformPoint(item.localBounds.center);
        }

        // Both copies live below a grip on the corresponding Mixamo hand.
        readonly struct Grip
        {
            readonly Transform hand, lower, upper, root;
            public bool Valid => upper && root;
            public Vector3 Shoulder => upper.position;
            public Vector3 Forward => root.forward;
            public Vector3 Rest => Shoulder + Forward * .31f - Vector3.up * .18f;

            public Grip(Renderer item)
            {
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
