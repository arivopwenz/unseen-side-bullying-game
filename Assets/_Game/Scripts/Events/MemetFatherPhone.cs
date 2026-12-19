using BullyingGame.UI;
using TMPro;
using UnityEngine;

namespace BullyingGame.Events
{
    [DefaultExecutionOrder(-80)]
    internal sealed class MemetFatherPhone : MonoBehaviour
    {
        private const float Scale = .000228f;
        private Transform actor, wrist, head;
        private Vector3 headScale;
        private bool closeup;
        private PhoneCloseup.Arm arm;
        private BettingResultGraphic reels;
        private TMP_Text result, balance, heading;
        private float motion, insertWeight, lowered;
        private bool inserting, dismissed;

        internal static MemetFatherPhone Create(Animator father)
        {
            if (!father || !father.isHuman) return null;
            if (!father.hasTransformHierarchy)
                AnimatorUtility.DeoptimizeTransformHierarchy(father.gameObject);
            var left = new PhoneCloseup.Arm(father, true);
            if (!left.Ready) return null;
            father.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var prop = new GameObject("HP Ayah - hasil taruhan");
            prop.transform.SetParent(father.transform, false);
            prop.transform.localScale = Vector3.one / Mathf.Max(.001f, father.transform.lossyScale.x);
            var phone = prop.AddComponent<MemetFatherPhone>();
            phone.actor = father.transform;
            phone.arm = left;
            phone.wrist = father.GetBoneTransform(HumanBodyBones.LeftHand);
            phone.head = father.GetBoneTransform(HumanBodyBones.Head);
            phone.Build();
            return phone;
        }

        private void Build()
        {
            var screen = new GameObject("Layar hasil taruhan", typeof(RectTransform), typeof(Canvas));
            screen.transform.SetParent(transform, false);
            screen.transform.localScale = Vector3.one * Scale;
            screen.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            var area = screen.GetComponent<RectTransform>();
            area.sizeDelta = HandsetView.DisplaySize;
            var display = StoryOverlay.Rect(area, "Ronde", Vector2.zero, area.sizeDelta);
            reels = display.gameObject.AddComponent<BettingResultGraphic>();
            reels.raycastTarget = false;
            HandsetView.Fit(transform, area, Scale, "16:12");
            HandsetView.Label(area, "JUDI ONLINE", 357, 43, new Color32(255,218,139,255));
            heading = HandsetView.Label(area, "HASIL TARUHAN", 264, 25, Color.white);
            result = HandsetView.Label(area, "KALAH", -91, 72, Color.white);
            HandsetView.Label(area, "Saldo tersisa", -260, 31, new Color32(202,191,213,255));
            balance = HandsetView.Label(area, "Rp 0", -332, 62, Color.white);
            Sample(0);
        }

        internal void BeginInsert() => inserting = true;
        internal void Dismiss() => dismissed = true;

        internal void EnterCloseup()
        {
            if (!head || closeup) return;
            // The POV sits inside the oversized head during the forward part of the idle clip.
            headScale = head.localScale;
            closeup = true;
            head.localScale = headScale * .01f;
        }

        private void RestoreHead()
        {
            if (head && closeup) head.localScale = headScale;
            closeup = false;
        }

        private void OnDisable() => RestoreHead();

        internal void EndInsert()
        {
            RestoreHead();
            inserting = false;
            Sample(4);
        }

        internal void Sample(float seconds)
        {
            reels.Sample(seconds);
            float t = Mathf.SmoothStep(0, 1, (seconds - 1.62f) / .24f);
            result.alpha = t;
            result.rectTransform.localScale = Vector3.one * (.78f + .22f * t + .11f * Mathf.Sin(t * Mathf.PI));
            bool resolved = seconds >= 1.56f;
            heading.text = resolved ? "RONDE SELESAI" : "HASIL TARUHAN";
            balance.text = resolved ? "Rp 0" : "—";
            balance.color = resolved ? new Color32(255,144,150,255) : Color.white;
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (head && closeup) head.localScale = headScale * .01f;
            motion += dt;
            insertWeight = Mathf.MoveTowards(insertWeight, inserting ? 1 : 0, dt * 2.3f);
            lowered = Mathf.MoveTowards(lowered, dismissed ? 1 : 0, dt * 1.5f);
            var up = actor.up;
            var forward = actor.forward;
            var side = actor.right;
            float lift = Mathf.SmoothStep(0, 1, insertWeight);
            float drop = Mathf.SmoothStep(0, 1, lowered);
            float sway = Mathf.Sin(motion * 1.9f);
            var shoulder = arm.UpperArm.position;
            var centre = shoulder + forward * (.35f + .044f * lift - .11f * drop)
                - up * (.096f - .067f * lift + .16f * drop - .006f * sway) + side * .09f;
            var rotation = Quaternion.LookRotation(forward - up * (.86f + .3f * drop) - side * .13f, up)
                * Quaternion.Euler(sway * 1.7f, 0, -6f + lift * 4f);
            // Wrist axes on Ayah's avatar: fingers along +Y, palm toward +Z.
            var grip = rotation * Quaternion.Euler(0, 0, 14f) * Quaternion.LookRotation(Vector3.back, Vector3.right);
            var target = centre + rotation * new Vector3(-.132f, -.092f, .082f);
            arm.Reach(target, grip, shoulder - up * .36f - side * .22f);
            // If an animation pushes the shoulder out of reach, keep the prop in the hand.
            centre += wrist.position - target;
            transform.SetPositionAndRotation(centre, rotation);
            if (arm.Thumb.Ready)
                arm.Thumb.Reach(centre + rotation * new Vector3(-.092f, -.045f, -.014f));
        }
    }
}
