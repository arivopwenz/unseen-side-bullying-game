using UnityEngine;
using UnityEngine.Playables;

namespace BullyingGame.LevelOne
{
    // Layer the hand contacts over the seated Humanoid clips, using the director clock
    // so skipping or seeking the cutscene also restores the correct glasses pose.
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(PlayableDirector))]
    public sealed class RaditGlassesPerformance : MonoBehaviour
    {
        [SerializeField] private Animator radit;
        [SerializeField] private Animator memet;
        [SerializeField] private Transform glasses;
        [SerializeField] private bool library;

        private PlayableDirector director;
        private Transform head, shoulder;
        private LibraryGlassesGrip.Arm raditArm, memetArm;
        private Vector3 fittedPosition;
        private Quaternion fittedRotation;

        private void Awake()
        {
            director = GetComponent<PlayableDirector>();
            head = radit.GetBoneTransform(HumanBodyBones.Head);
            raditArm = LibraryGlassesGrip.Arm.Find(radit.transform);
            if (library) return;
            memetArm = LibraryGlassesGrip.Arm.Find(memet.transform, exposeHumanoid: true);
            shoulder = memet.GetBoneTransform(HumanBodyBones.RightShoulder);
            fittedPosition = glasses.localPosition;
            fittedRotation = glasses.localRotation;
        }

        private static float Ramp(float time, float a, float b) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, time));

        private void LateUpdate()
        {
            if (director.state != PlayState.Playing || Time.deltaTime <= 0f) return;
            float t = (float)director.time;
            if (library)
            {
                float recall = Ramp(t, 17.969f, 18.869f) - Ramp(t, 20.369f, 21.469f);
                head.localRotation *= Quaternion.Euler(9f * recall, 0f, -5f * recall);
                TouchTemple(recall);
                return;
            }

            // The reach and hand contact keep their original spacing after the new dialogue.
            float turn = Ramp(t, 34.739f, 35.415f);
            t += 33.839f;
            turn -= Ramp(t, 82f, 82.55f);
            float flinch = Ramp(t, 82.05f, 82.36f) - Ramp(t, 82.36f, 83.3f);
            float lower = Ramp(t, 82.65f, 84f);
            head.localRotation *= Quaternion.Euler(13f * lower - 12f * flinch, -15f * turn, -8f * flinch);
            TouchTemple(Ramp(t, 82.4f, 83.2f) - Ramp(t, 85f, 86.4f));

            glasses.SetLocalPositionAndRotation(fittedPosition, fittedRotation);
            if (t < 80.7f || !memetArm.Valid) return;
            var root = memet.transform;
            var reach = Ramp(t, 80.7f, 81.8f);
            var pull = Ramp(t, 81.9f, 82.8f);
            var relax = Ramp(t, 84f, 85.7f);
            if (shoulder != null)
                shoulder.rotation = Quaternion.AngleAxis(28f * reach * (1f - relax), root.forward) * shoulder.rotation;
            var contact = glasses.position - head.right * .17f + head.forward * .1f;
            var hold = memetArm.Upper.position + root.forward * .23f + Vector3.up * (.26f - .45f * relax);
            var grip = Vector3.Lerp(contact, hold, pull) + radit.transform.forward * (.13f * Mathf.Sin(Mathf.PI * pull));
            memetArm.Touch(root, grip, reach);
            if (pull <= 0f) return;

            // Slide the temples clear of Radit's face before lowering the frame.
            var rotation = Quaternion.Slerp(head.rotation, root.rotation * Quaternion.Euler(15f, -65f, -18f), pull);
            var fingers = memetArm.Hand.position + memetArm.Hand.up * .12f;
            var center = Vector3.Lerp(grip, fingers, pull) + rotation * new Vector3(.17f, 0f, -.1f);
            glasses.SetPositionAndRotation(center, rotation * fittedRotation);
        }

        private void TouchTemple(float weight)
        {
            if (weight <= 0f || !raditArm.Valid) return;
            raditArm.Touch(radit.transform, head.TransformPoint(.18f, .18f, .14f), weight);
        }
    }
}
