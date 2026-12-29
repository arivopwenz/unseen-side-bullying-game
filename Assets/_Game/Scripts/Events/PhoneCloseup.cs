using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using BullyingGame.UI;
using Unity.Cinemachine;

namespace BullyingGame.Events
{
    [DefaultExecutionOrder(-75)]
    public sealed class PhoneCloseup : MonoBehaviour
    {
        [Header("Pemeran")]
        [FormerlySerializedAs("memet")]
        [SerializeField] private Animator actor;
        [SerializeField] private Transform seat;
        [SerializeField] private Transform phone;
        [SerializeField] private Transform shot;
        [SerializeField] private bool preserveHead;

        [Header("Ketukan")]
        [SerializeField] private AudioSource tapAudio;
        [SerializeField] private AudioClip tapClip;

        private const float ContactTime = .086f;
        private const float ReleaseTime = .23f;
        private static readonly HumanBodyBones[] LeftFingers =
        {
            HumanBodyBones.LeftIndexProximal, HumanBodyBones.LeftMiddleProximal,
            HumanBodyBones.LeftRingProximal, HumanBodyBones.LeftLittleProximal
        };
        private static readonly HumanBodyBones[] RightFingers =
        {
            HumanBodyBones.RightIndexProximal, HumanBodyBones.RightMiddleProximal,
            HumanBodyBones.RightRingProximal, HumanBodyBones.RightLittleProximal
        };

        private Arm left;
        private Arm right;
        private Transform hips;
        private Transform head;
        private float composeOffset;
        private float emphasis;
        private float emphasisTarget;
        private float tapTime = 1f;
        private bool composing;
        private bool seated;
        private Vector2 tapTarget;
        private Vector2 previousTapTarget;
        private float pressAtStart;
        private float press;
        private Vector2 tapPosition;
        private Vector3 fullHeadScale;
        private float revealTime;
        private bool revealing;
        private bool lowering;
        private float phoneDrop;
        private Quaternion headAtReveal;
        private float motionTime;
        private float notificationAge = 1f;

        private void Awake()
        {
            if (actor == null || !actor.isHuman || phone == null || shot == null || seat == null)
            {
                Debug.LogError("PhoneCloseup requires a humanoid Avatar, seat, phone and POV shot.", this);
                enabled = false;
                return;
            }

            actor.applyRootMotion = false;
            actor.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            if (!actor.hasTransformHierarchy) AnimatorUtility.DeoptimizeTransformHierarchy(actor.gameObject);
            left = new Arm(actor, true);
            right = new Arm(actor, false);
            head = actor.GetBoneTransform(HumanBodyBones.Head);
            hips = actor.GetBoneTransform(HumanBodyBones.Hips);
            if (!left.Ready || !right.Ready || head == null || hips == null)
            {
                Debug.LogError("The phone actor's Avatar is missing arm, head, hip or finger bones.", this);
                enabled = false;
            }
            else
            {
                fullHeadScale = head.localScale;
                HandsetView.FitChat(phone, preserveHead);
                if (shot.TryGetComponent<CinemachineCamera>(out var camera))
                {
                    var lens = camera.Lens;
                    lens.FieldOfView = preserveHead ? 64f : 58f;
                    camera.Lens = lens;
                }
            }
        }

        internal void SetComposing(bool value) => composing = value;
        internal void SetEmphasis(float amount) => emphasisTarget = Mathf.Clamp01(amount);
        internal void RevealFace()
        {
            composing = false;
            headAtReveal = head.localRotation;
            revealTime = 0f;
            revealing = true;
        }

        internal void LowerPhone() => lowering = true;

        internal void ReturnToPhone()
        {
            revealing = lowering = false;
            phoneDrop = 0f;
            head.localRotation = headAtReveal;
            if (!preserveHead) head.localScale = Vector3.one * .001f;
        }

        internal IEnumerator UnsentDraft(TMP_Text field, string draft)
        {
            field.gameObject.SetActive(true);
            for (int i = 1; i <= draft.Length; i++)
            {
                field.text = draft.Substring(0, i) + "|";
                if (i % 3 == 1) Tap((i % 4) / 3f);
                yield return new WaitForSecondsRealtime(.09f);
            }
            yield return new WaitForSecondsRealtime(1.15f);
            Tap(.94f);
            for (int i = draft.Length - 1; i >= 0; i--)
            {
                field.text = draft.Substring(0, i) + "|";
                yield return new WaitForSecondsRealtime(.035f);
            }
            field.text = "";
        }

        internal void Tap(float lane) => BeginTap(new Vector2(Mathf.Lerp(.012f, .054f, lane), -.066f));
        internal void TapSend() => BeginTap(new Vector2(.061f, -.113f));
        internal void Notify() => notificationAge = 0f;

        private void BeginTap(Vector2 target)
        {
            previousTapTarget = tapPosition;
            tapTarget = target;
            pressAtStart = press;
            tapTime = 0f;
        }

        private void LateUpdate()
        {
            if (!seated)
            {
                // Align the pelvis once and leave the seated clip's small idle motions intact.
                actor.transform.position += seat.position - hips.position;
                seated = true;
                if (!preserveHead) head.localScale = Vector3.one * .001f;
            }

            float dt = Time.timeScale > 0 ? Time.unscaledDeltaTime : 0f;
            motionTime += dt;
            notificationAge += dt;
            composeOffset = Mathf.Lerp(composeOffset, composing ? 1f : 0f, 1f - Mathf.Exp(-10f * dt));
            emphasis = Mathf.MoveTowards(emphasis, emphasisTarget, dt * 2f);
            float previousTime = tapTime;
            tapTime += dt;
            if (previousTime < ContactTime && tapTime >= ContactTime && tapAudio != null && tapClip != null)
                tapAudio.PlayOneShot(tapClip, .23f);

            float approach = Mathf.SmoothStep(0f, 1f, tapTime / ContactTime);
            tapPosition = Vector2.Lerp(previousTapTarget, tapTarget, approach);
            press = Mathf.Lerp(pressAtStart, 1f, approach)
                * (1f - Mathf.SmoothStep(0f, 1f, (tapTime - ContactTime - .026f) / ReleaseTime));
            float sinceContact = Mathf.Max(0f, tapTime - ContactTime);
            float vibration = Mathf.Sin(sinceContact * 140f) * Mathf.Exp(-sinceContact * 34f);
            if (notificationAge < .5f)
                vibration += Mathf.Sin(notificationAge * 64f) * Mathf.Exp(-notificationAge * 7f);

            Transform body = actor.transform;
            Vector3 shoulders = (left.UpperArm.position + right.UpperArm.position) * .5f;
            Vector3 atRest = shoulders + body.forward * .278f + body.up * .016f;
            Vector3 eye = shoulders + body.up * (.295f - .013f * emphasis) + body.forward * (.089f + .007f * emphasis);
            Quaternion view = Quaternion.LookRotation(atRest - eye, body.up);
            float lift = 1f - Mathf.SmoothStep(0f, 1f, motionTime / .78f);
            float breath = Mathf.Sin(motionTime * 1.85f);
            float lower = revealing ? Mathf.SmoothStep(0, 1, revealTime / .75f) : 0f;
            if (lowering) phoneDrop = Mathf.MoveTowards(phoneDrop, 1f, dt);
            float drop = Mathf.SmoothStep(0f, 1f, phoneDrop);
            var offset = new Vector3(.0016f * Mathf.Sin(motionTime * 1.3f),
                -.014f + .002f * breath - .065f * lift - .0016f * vibration - .055f * lower, .015f * lift + .002f * press);
            phone.SetPositionAndRotation(atRest + view * offset - body.up * (.14f * drop),
                view * Quaternion.Euler(-5f - lift * 15f + .65f * vibration - 22f * drop, 3f * composeOffset,
                    -2.4f + 1.2f * composeOffset + .48f * breath - 5f * lift));
            PoseHands(body);
            if (revealing)
            {
                revealTime += dt;
                RevealActor(body, shoulders, drop);
            }
            else
            {
                Vector3 eyeClearance = preserveHead ? view * Vector3.forward * .036f : Vector3.zero;
                shot.SetPositionAndRotation(eye + eyeClearance + view * Vector3.right * (.177f * composeOffset), view);
            }
        }

        private void RevealActor(Transform body, Vector3 shoulders, float drop)
        {
            // Cut outside the head for the reverse shot, then slowly push in.
            float amount = Mathf.SmoothStep(0f, 1f, revealTime / 4f);
            head.localScale = fullHeadScale;
            // Keep the seated idle's head turns from taking the eyes off the phone.
            float glance = Mathf.Sin(revealTime * 1.7f) * 1.6f;
            head.rotation = body.rotation * Quaternion.Euler(10f + 4f * amount + 6f * drop, glance, -2f);
            Vector3 face = shoulders + body.up * .36f + body.forward * .13f;
            Vector3 location = face + body.forward * (1.04f - .11f * amount) + body.right * .35f - body.up * .04f;
            shot.SetPositionAndRotation(location, Quaternion.LookRotation(face - location, body.up));
        }

        private void PoseHands(Transform body)
        {
            Vector3 leftElbow = left.UpperArm.position - body.right * .28f - body.up * .38f;
            Vector3 rightElbow = right.UpperArm.position + body.right * .28f - body.up * .38f;

            Vector3 grip = revealing ? new Vector3(-.125f, -.23f, .06f) : new Vector3(-.18f, -.31f, .063f);
            left.Reach(phone.TransformPoint(grip),
                phone.rotation * Quaternion.Euler(17f, -10f, -20f), leftElbow);
            float resting = 1f - press;
            Vector3 target = preserveHead
                ? new Vector3(.24f + .13f * resting, -.35f - .17f * resting, .025f)
                : new Vector3(.265f - .074f * press + .115f * resting, -.357f + .035f * press - .077f * resting, -.026f);
            Vector3 roll = preserveHead
                ? new Vector3(-5f, 22f, -9f + 17f * press)
                : new Vector3(-30f, 20f, 31f - 10f * press);
            if (revealing) target = new Vector3(.125f, -.235f, .06f);
            right.Reach(phone.TransformPoint(target), phone.rotation * Quaternion.Euler(roll), rightElbow);

            // Imported Avatars can use different finger axes. The Aji rig needs a
            // palm-relative curl and less wrist roll to keep the knuckles off the glass.
            if (left.Thumb.Ready)
            {
                left.CurlFingers(-1f, 51f, preserveHead);
                left.Thumb.Reach(phone.TransformPoint(new Vector3(-.123f, -.089f, -.018f)));
            }
            if (right.Thumb.Ready)
            {
                right.CurlFingers(1f, preserveHead ? 31f : 42f, preserveHead);
                Vector3 hover = phone.TransformPoint(revealing
                    ? new Vector3(.12f, -.095f, -.018f)
                    : new Vector3(.299f, -.343f, preserveHead ? .015f : -.052f));
                Vector3 touch = phone.TransformPoint(new Vector3(tapPosition.x, tapPosition.y, -.004f) / phone.localScale.x);
                right.Thumb.Reach(Vector3.Lerp(hover, touch, press));
            }
        }

        internal sealed class Arm
        {
            public Transform UpperArm { get; }
            public Thumb Thumb { get; }
            public bool Ready => UpperArm != null && forearm != null && wrist != null;

            private readonly Transform forearm;
            private readonly Transform wrist;
            private readonly Transform[][] fingers = new Transform[4][];
            private readonly Quaternion[][] fingerRest = new Quaternion[4][];

            public Arm(Animator animator, bool left)
            {
                var fingerBones = left ? LeftFingers : RightFingers;
                UpperArm = animator.GetBoneTransform(left ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm);
                forearm = animator.GetBoneTransform(left ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);
                wrist = animator.GetBoneTransform(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
                Thumb = new Thumb(animator, left);

                for (int i = 0; i < fingers.Length; i++)
                {
                    fingers[i] = new Transform[3];
                    fingerRest[i] = new Quaternion[3];
                    for (int joint = 0; joint < 3; joint++)
                    {
                        Transform bone = animator.GetBoneTransform(fingerBones[i] + joint);
                        fingers[i][joint] = bone;
                        if (bone != null) fingerRest[i][joint] = bone.localRotation;
                    }
                }

                // A single chain curls from the bind pose, so the grip does not depend on the clip playing now.
                if (Mitten)
                    foreach (var part in animator.avatar.humanDescription.skeleton)
                        for (int joint = 0; joint < 3; joint++)
                            if (fingers[0][joint] != null && fingers[0][joint].name == part.name)
                                fingerRest[0][joint] = part.rotation;
            }

            public void Reach(Vector3 target, Quaternion handRotation, Vector3 pole)
            {
                Vector3 shoulder = UpperArm.position;
                float upperLength = Vector3.Distance(shoulder, forearm.position);
                float lowerLength = Vector3.Distance(forearm.position, wrist.position);
                Vector3 direction = (target - shoulder).normalized;
                float distance = Mathf.Clamp(Vector3.Distance(shoulder, target),
                    Mathf.Abs(upperLength - lowerLength) + .002f, upperLength + lowerLength - .002f);
                Vector3 bend = Vector3.ProjectOnPlane(pole - shoulder, direction).normalized;
                float along = (distance * distance + upperLength * upperLength - lowerLength * lowerLength) / (2f * distance);
                float height = Mathf.Sqrt(Mathf.Max(0f, upperLength * upperLength - along * along));
                Vector3 elbow = shoulder + direction * along + bend * height;
                UpperArm.rotation = Quaternion.FromToRotation(forearm.position - shoulder, elbow - shoulder) * UpperArm.rotation;
                Vector3 reach = shoulder + direction * distance;
                forearm.rotation = Quaternion.FromToRotation(wrist.position - forearm.position, reach - forearm.position) * forearm.rotation;
                wrist.rotation = handRotation;
            }

            // Aji's hand has one bone chain that moves all fingers, and no thumb bones.
            public bool Mitten => fingers[0][0] != null && fingers[3][0] == null && !Thumb.Ready;

            public void CurlMitten(float knuckle, float middle, float tip)
            {
                for (int joint = 0; joint < 3; joint++)
                {
                    var bone = fingers[0][joint];
                    if (bone == null) return;
                    bone.localRotation = fingerRest[0][joint];
                    bone.rotation = Quaternion.AngleAxis(joint == 0 ? knuckle : joint == 1 ? middle : tip, wrist.right) * bone.rotation;
                }
            }

            public void CurlFingers(float side, float amount, bool anatomical)
            {
                Vector3 across = Vector3.zero;
                if (anatomical && fingers[0][0] != null && fingers[3][0] != null)
                    across = (fingers[0][0].position - fingers[3][0].position).normalized * side;
                for (int finger = 0; finger < fingers.Length; finger++)
                {
                    for (int joint = 0; joint < 3; joint++)
                    {
                        var bone = fingers[finger][joint];
                        if (bone == null) continue;
                        float angle = amount * (joint == 0 ? .72f : joint == 1 ? 1f : .56f);
                        bone.localRotation = fingerRest[finger][joint];
                        if (across.sqrMagnitude > .5f)
                            bone.rotation = Quaternion.AngleAxis(angle, across) * bone.rotation;
                        else
                            bone.localRotation *= Quaternion.AngleAxis(side * angle, Vector3.right);
                    }
                }
            }
        }

        internal sealed class Thumb
        {
            public bool Ready => joints[0] != null && joints[1] != null && joints[2] != null;

            private readonly Transform[] joints = new Transform[3];
            private readonly Quaternion[] rest = new Quaternion[3];
            private readonly Vector3 tip;

            public Thumb(Animator animator, bool left)
            {
                var first = left ? HumanBodyBones.LeftThumbProximal : HumanBodyBones.RightThumbProximal;
                for (int i = 0; i < joints.Length; i++)
                {
                    joints[i] = animator.GetBoneTransform(first + i);
                    if (joints[i] != null) rest[i] = joints[i].localRotation;
                }
                var distal = joints[2];
                if (distal == null || joints[1] == null) return;
                Vector3 fingerLength = distal.position - joints[1].position;
                tip = distal.InverseTransformVector(fingerLength * .72f);
                for (int i = 0; i < distal.childCount; i++)
                {
                    Transform child = distal.GetChild(i);
                    Vector3 towardChild = child.position - distal.position;
                    if (Vector3.Dot(towardChild.normalized, fingerLength.normalized) < .7f ||
                        towardChild.magnitude < fingerLength.magnitude * .3f ||
                        towardChild.magnitude > fingerLength.magnitude * 1.5f) continue;
                    tip = child.localPosition;
                    break;
                }
            }

            public void Reach(Vector3 goal)
            {
                for (int i = 0; i < joints.Length; i++) joints[i].localRotation = rest[i];
                for (int pass = 0; pass < 5; pass++)
                {
                    for (int i = joints.Length - 1; i >= 0; i--)
                    {
                        Transform joint = joints[i];
                        var correction = Quaternion.FromToRotation(joints[2].TransformPoint(tip) - joint.position, goal - joint.position);
                        joint.rotation = correction * joint.rotation;
                        joint.localRotation = Quaternion.RotateTowards(rest[i], joint.localRotation, i == 0 ? 64f : 47f);
                    }
                }
            }
        }
    }
}
