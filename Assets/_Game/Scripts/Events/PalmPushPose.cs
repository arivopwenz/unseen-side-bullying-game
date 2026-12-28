using UnityEngine;

namespace BullyingGame.Events
{
    /// <summary>
    /// Turns the push clip into a hand-to-hand shove: the back comes upright and both palms meet the rival's.
    /// The cast has short arms and large heads, so the clip alone drives the heads through each other.
    /// Runs after the Animator, which writes these bones again every frame.
    /// </summary>
    internal sealed class PalmPushPose
    {
        private struct Arm
        {
            internal Transform Upper, Fore, Hand;
            internal Vector3 Fingers, Palm;
            internal float Side;
        }

        private readonly Transform root, hips, spine, head;
        private readonly Arm left, right;
        private readonly bool ready;

        internal float Weight;

        internal PalmPushPose(Transform root)
        {
            this.root = root;
            hips = Find("Hips");
            spine = Find("Spine");
            head = Find("Head");
            left = FindArm("Left", -1f);
            right = FindArm("Right", 1f);
            ready = hips && spine && head && left.Hand && right.Hand;
        }

        internal Vector3 HeadPosition => head ? head.position : root.position + Vector3.up * 1.4f;

        /// <param name="meeting">Point between the two chests where the palms touch.</param>
        /// <param name="forward">Direction from this actor to the rival.</param>
        /// <param name="lean">Degrees the back tips towards the rival; negative means being pushed back.</param>
        internal void Apply(Vector3 meeting, Vector3 forward, float lean)
        {
            if (!ready || Weight <= .001f) return;
            Vector3 across = Vector3.Cross(Vector3.up, forward);
            Vector3 back = head.position - spine.position;
            float current = Mathf.Atan2(Vector3.Dot(back, forward), back.y) * Mathf.Rad2Deg;
            spine.rotation = Quaternion.AngleAxis((lean - current) * Weight, across) * spine.rotation;
            // Eyes on the rival, not on the floor.
            Vector3 gaze = Vector3.ProjectOnPlane(head.forward, across);
            float nod = Vector3.SignedAngle(gaze, forward, across);
            head.rotation = Quaternion.AngleAxis(Mathf.Clamp(nod, -40f, 40f) * Weight, across) * head.rotation;
            Reach(left, meeting, forward, across);
            Reach(right, meeting, forward, across);
        }

        private void Reach(Arm arm, Vector3 meeting, Vector3 forward, Vector3 across)
        {
            Vector3 shoulder = arm.Upper.position;
            // The wrist stays behind the palm by the thickness of the hand.
            Vector3 wrist = meeting + across * (arm.Side * .17f) - forward * .045f - Vector3.up * .05f;
            float upper = Vector3.Distance(shoulder, arm.Fore.position), fore = Vector3.Distance(arm.Fore.position, arm.Hand.position);
            Vector3 line = wrist - shoulder;
            float reach = Mathf.Clamp(line.magnitude, .05f, (upper + fore) * .985f);
            line = line.normalized;
            Vector3 hint = Vector3.ProjectOnPlane(Vector3.down * .8f + across * (arm.Side * .6f), line).normalized;
            float along = (upper * upper + reach * reach - fore * fore) / (2f * reach);
            Vector3 elbow = shoulder + line * along + hint * Mathf.Sqrt(Mathf.Max(0f, upper * upper - along * along));
            Vector3 end = shoulder + line * reach;

            Quaternion upperRest = arm.Upper.rotation, foreRest = arm.Fore.rotation, handRest = arm.Hand.rotation;
            Quaternion upperGoal = Quaternion.FromToRotation(arm.Fore.position - shoulder, elbow - shoulder) * upperRest;
            arm.Upper.rotation = Quaternion.Slerp(upperRest, upperGoal, Weight);
            Quaternion foreNow = arm.Fore.rotation;
            Quaternion foreGoal = Quaternion.FromToRotation(arm.Hand.position - arm.Fore.position, end - arm.Fore.position) * foreNow;
            arm.Fore.rotation = Quaternion.Slerp(foreRest, foreGoal, Weight);
            // Fingers up, palm flat against the other palm.
            Quaternion handGoal = Quaternion.LookRotation(forward, Vector3.up) *
                Quaternion.Inverse(Quaternion.LookRotation(arm.Palm, arm.Fingers));
            arm.Hand.rotation = Quaternion.Slerp(handRest, handGoal, Weight);
        }

        private Arm FindArm(string name, float side)
        {
            var arm = new Arm { Upper = Find(name + "Arm"), Fore = Find(name + "ForeArm"), Hand = Find(name + "Hand"), Side = side };
            if (!arm.Upper || !arm.Fore || !arm.Hand || !hips || !head) return default;
            // Read which way fingers and palm point from the T-pose the mesh was bound in.
            foreach (var skin in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (!skin.sharedMesh) continue;
                var bones = skin.bones;
                var binds = skin.sharedMesh.bindposes;
                int hand = System.Array.IndexOf(bones, arm.Hand), fore = System.Array.IndexOf(bones, arm.Fore);
                int low = System.Array.IndexOf(bones, hips), high = System.Array.IndexOf(bones, head);
                if (hand < 0 || fore < 0 || low < 0 || high < 0) continue;
                Vector3 At(int i) => binds[i].inverse.MultiplyPoint3x4(Vector3.zero);
                Vector3 up = (At(high) - At(low)).normalized;
                arm.Fingers = binds[hand].MultiplyVector(At(hand) - At(fore)).normalized;
                arm.Palm = Vector3.ProjectOnPlane(binds[hand].MultiplyVector(-up), arm.Fingers).normalized;
                return arm;
            }
            return default;
        }

        private Transform Find(string bone)
        {
            foreach (var child in root.GetComponentsInChildren<Transform>(true))
            {
                if (!child.gameObject.activeInHierarchy) continue;
                string name = child.name;
                int colon = name.LastIndexOf(':');
                if ((colon < 0 ? name : name.Substring(colon + 1)) == bone) return child;
            }
            return null;
        }
    }
}
