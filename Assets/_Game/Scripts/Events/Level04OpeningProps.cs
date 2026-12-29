using BullyingGame.UI;
using UnityEngine;
using UnityEngine.UI;

namespace BullyingGame.Events
{
    internal sealed class Level04OpeningProps
    {
        private readonly Transform aji, head, wrist, teacher, teacherHead, teacherWrist;
        private readonly PhoneCloseup.Arm arm, teacherArm;
        private readonly Transform folder;
        internal Transform Phone { get; }
        internal float Lift;
        internal float Greet;
        internal bool Reading;
        private float glance;

        internal Level04OpeningProps(Level04Procession cast, Transform root)
        {
            aji = cast.Aji;
            var animator = cast.AjiAnimator;
            arm = new PhoneCloseup.Arm(animator, true);
            head = animator.GetBoneTransform(HumanBodyBones.Head);
            wrist = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            Phone = new GameObject("HP Aji - grup kelas").transform;
            Phone.SetParent(root, false);
            const float scale = .000192f;
            var screen = Screen(Phone, HandsetView.DisplaySize, scale, new Color32(23,43,77,255));
            HandsetView.Fit(Phone, screen, scale, "09:15");
            HandsetView.Label(screen, "GRUP KELAS", 327, 40, Color.white);
            HandsetView.Label(screen, "Semalam", 188, 26, Level04PhoneView.Mint);
            HandsetView.Label(screen, "Memet", 88, 42, Level04PhoneView.Gold);
            HandsetView.Label(screen, "Foto dan pesan", 20, 34, Color.white);
            HandsetView.Label(screen, "Bima keluar dari grup", -130, 30, Color.white);
            HandsetView.Label(screen, "Radit keluar dari grup", -204, 30, Color.white);
            Phone.gameObject.SetActive(false);

            teacher = cast.Teacher;
            var ratna = teacher.GetComponentInChildren<Animator>();
            if (!ratna.hasTransformHierarchy) AnimatorUtility.DeoptimizeTransformHierarchy(ratna.gameObject);
            teacherHead = ratna.GetBoneTransform(HumanBodyBones.Head);
            teacherWrist = ratna.GetBoneTransform(HumanBodyBones.LeftHand);
            teacherArm = new PhoneCloseup.Arm(ratna, true);
            folder = new GameObject("Map Bu Ratna").transform;
            folder.SetParent(root, false);
            var paper = Screen(folder, new Vector2(420, 550), .00062f, new Color32(33, 92, 112, 255));
            var page = StoryOverlay.Rect(paper, "Lembar", Vector2.zero, new Vector2(382,510));
            page.gameObject.AddComponent<Image>().color = new Color32(255,248,226,255);
            HandsetView.Label(page, "KELAS VIII A", 176, 25, Level04PhoneView.Ink);
            for (int i = 0; i < 9; i++)
                StoryOverlay.Rect(page, "Baris", Vector2.up * (112-i*34), new Vector2(303,4))
                    .gameObject.AddComponent<Image>().color = new Color32(131,151,165,255);
        }

        private static RectTransform Screen(Transform parent, Vector2 size, float scale, Color color)
        {
            var go = new GameObject("Layar", typeof(RectTransform), typeof(Canvas), typeof(Image));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.sizeDelta = size;
            rect.localScale = Vector3.one * scale;
            go.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            go.GetComponent<Image>().color = color;
            return rect;
        }

        internal void Pose()
        {
            Phone.gameObject.SetActive(Lift > .04f && arm.Ready);
            if (Phone.gameObject.activeSelf)
            {
                glance = Mathf.MoveTowards(glance, Reading ? 1 : 0, 2.5f * Time.deltaTime);
                Hold(aji, wrist, head, arm, Phone, Lift, false, glance);
            }
            folder.gameObject.SetActive(teacherArm.Ready);
            if (folder.gameObject.activeSelf)
                Hold(teacher, teacherWrist, teacherHead, teacherArm, folder, 1 - Greet, true);
        }

        private static void Hold(Transform actor, Transform hand, Transform head, PhoneCloseup.Arm arm,
            Transform prop, float lift, bool papers, float glance = 1)
        {
            var shoulder = arm.UpperArm.position;
            var up = actor.up;
            var right = actor.right;
            var pose = Quaternion.LookRotation(actor.forward - up * (papers ? 1.4f : .72f), up);
            var target = shoulder + actor.forward * (.12f + .22f * lift) - up * (.43f - .28f * lift) + right * (.07f * lift);
            bool cradle = !papers && arm.Mitten;
            var rotation = pose * Quaternion.Euler(0, 0, cradle ? 25 : 14) * Quaternion.LookRotation(Vector3.back, Vector3.right);
            arm.Reach(target, rotation, shoulder - up * .35f - right * .24f);
            if (cradle)
            {
                // The palm and thumb carry the back while the fingers close round the far edge.
                arm.CurlMitten(10, 70, 50);
                prop.SetPositionAndRotation(hand.position + hand.rotation * new Vector3(.02f, .135f, .066f), pose);
            }
            else
            {
                arm.CurlFingers(-1, papers ? 22 : 48, true);
                prop.SetPositionAndRotation(hand.position + pose * new Vector3(papers ? .13f : .102f, .085f, -.055f), pose);
            }
            if (!papers && arm.Thumb.Ready)
                arm.Thumb.Reach(prop.position + pose * new Vector3(-.047f, -.051f, -.014f));
            if (head) head.rotation = Quaternion.AngleAxis(18 * lift * glance, right) * head.rotation;
        }
    }
}
