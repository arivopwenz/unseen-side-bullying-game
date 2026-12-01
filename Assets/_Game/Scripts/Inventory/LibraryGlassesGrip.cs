using System.Collections;
using System.Linq;
using UnityEngine;

namespace BullyingGame.LevelOne
{
    [DefaultExecutionOrder(100)]
    internal sealed class LibraryGlassesGrip : MonoBehaviour
    {
        private Transform aji, radit, prop;
        private CharacterController controller;
        private Arm ajiArm, raditArm;
        private Transform ajiGrip, raditGrip;
        private static readonly Vector3 AjiCarriedScale = new Vector3(25.1221676f, 25.1221752f, 25.1221657f);
        private Vector3 meshCenter, target;
        private Quaternion gripRotation;
        private float reachWeight;
        private bool carrying, handingOver;

        internal bool Bind(Transform player, Transform recipient, Transform glasses, LevelOneBottleGrab bottleRig,
            Vector3 gripEulerAngles)
        {
            aji = player;
            radit = recipient;
            prop = glasses;
            controller = aji.GetComponent<CharacterController>();
            ajiArm = Arm.Find(aji);
            if (bottleRig != null && bottleRig.AjiHand != null && bottleRig.AjiHand.IsChildOf(aji))
            {
                ajiArm = new Arm(bottleRig.AjiUpperArm, bottleRig.AjiForearm, bottleRig.AjiHand);
                ajiGrip = bottleRig.AjiGrip;
            }
            if (!ajiArm.Valid) return false;
            if (ajiGrip == null) ajiGrip = CreatePalmGrip(ajiArm.Hand, "Grip Kacamata Aji");

            raditArm = Arm.Find(radit, exposeHumanoid: true);
            if (raditArm.Valid) raditGrip = CreatePalmGrip(raditArm.Hand, "Grip Kacamata Radit");

            var mesh = prop.GetComponentInChildren<MeshFilter>();
            if (mesh != null && mesh.sharedMesh != null)
                meshCenter = prop.InverseTransformPoint(mesh.transform.TransformPoint(mesh.sharedMesh.bounds.center));
            gripRotation = Quaternion.Euler(gripEulerAngles);
            return true;
        }

        internal bool IsReceived => raditGrip != null && prop.parent == raditGrip;

        internal bool RestoreReceived()
        {
            if (raditGrip == null) return false;
            prop.SetParent(ajiGrip, false);
            prop.localScale = AjiCarriedScale;
            prop.SetParent(raditGrip, true);
            SeatInGrip();
            return true;
        }

        internal void RestoreCarry()
        {
            carrying = true;
            prop.SetParent(ajiGrip, true);
            prop.localScale = AjiCarriedScale;
            SeatInGrip();
        }

        internal IEnumerator PickUp()
        {
            target = prop.TransformPoint(meshCenter);
            yield return Approach(target, .55f);
            yield return BlendReach(0f, 1f, .36f);
            carrying = true;
            yield return Settle(ajiGrip);
        }

        internal IEnumerator HandOver()
        {
            yield return Approach(radit.position, .85f);
            Vector3 facing = Vector3.ProjectOnPlane(aji.position - radit.position, Vector3.up);
            if (facing.sqrMagnitude > .001f)
            {
                var start = radit.rotation;
                var end = Quaternion.LookRotation(facing);
                for (float time = 0f; time < .22f; time += Time.deltaTime)
                {
                    radit.rotation = Quaternion.Slerp(start, end, Ease(time / .22f));
                    yield return null;
                }
                radit.rotation = end;
            }

            target = ajiArm.Upper.position + aji.forward * .39f - Vector3.up * .18f;
            if (raditArm.Valid)
                target = (ajiArm.Upper.position + raditArm.Upper.position) * .5f - Vector3.up * .18f;
            handingOver = true;
            yield return BlendReach(0f, 1f, .32f);
            carrying = false;
            if (raditGrip != null) yield return Settle(raditGrip);
            else yield return BlendReach(1f, 0f, .24f);
            handingOver = false;
        }

        private IEnumerator Approach(Vector3 point, float distance)
        {
            Vector3 delta = Vector3.ProjectOnPlane(point - aji.position, Vector3.up);
            if (delta.sqrMagnitude < .001f) yield break;
            var initialFacing = aji.rotation;
            var facing = Quaternion.LookRotation(delta);
            float step = Mathf.Clamp(delta.magnitude - distance, 0f, 1.25f);
            float lastFraction = 0f;
            for (float time = 0f; time < .32f; time += Time.deltaTime)
            {
                float fraction = Ease(time / .32f);
                aji.rotation = Quaternion.Slerp(initialFacing, facing, fraction);
                if (controller != null && controller.enabled)
                    controller.Move(delta.normalized * (step * (fraction - lastFraction)));
                lastFraction = fraction;
                yield return null;
            }
            aji.rotation = facing;
            if (controller != null && controller.enabled)
                controller.Move(delta.normalized * (step * (1f - lastFraction)));
        }

        private IEnumerator Settle(Transform grip)
        {
            prop.SetParent(grip, true);
            var startPosition = prop.localPosition;
            var startRotation = prop.localRotation;
            var startScale = prop.localScale;
            var endScale = grip == ajiGrip ? AjiCarriedScale : startScale;
            for (float time = 0f; time < .34f; time += Time.deltaTime)
            {
                float fraction = Ease(time / .34f);
                reachWeight = 1f - fraction;
                prop.localScale = Vector3.Lerp(startScale, endScale, fraction);
                prop.localRotation = Quaternion.Slerp(startRotation, gripRotation, fraction);
                prop.localPosition = Vector3.Lerp(startPosition, GripPosition(), fraction);
                yield return null;
            }
            reachWeight = 0f;
            prop.localScale = endScale;
            SeatInGrip();
        }

        private void SeatInGrip()
        {
            prop.localRotation = gripRotation;
            prop.localPosition = GripPosition();
        }

        private Vector3 GripPosition() => -(prop.localRotation * Vector3.Scale(prop.localScale, meshCenter));

        private IEnumerator BlendReach(float start, float end, float seconds)
        {
            for (float time = 0f; time < seconds; time += Time.deltaTime)
            {
                reachWeight = Mathf.Lerp(start, end, Ease(time / seconds));
                yield return null;
            }
            reachWeight = end;
        }

        private void LateUpdate()
        {
            if (prop == null || !prop.gameObject.activeInHierarchy || !ajiArm.Valid) return;
            if (carrying || reachWeight > 0f)
            {
                Vector3 hold = ajiArm.Upper.position + aji.forward * .28f - Vector3.up * .28f;
                Vector3 rest = carrying ? hold : ajiArm.Hand.position;
                ajiArm.Reach(aji, Vector3.Lerp(rest, target, reachWeight));
            }
            if (handingOver && raditArm.Valid && reachWeight > 0f)
            {
                Vector3 hold = raditArm.Upper.position + radit.forward * .2f - Vector3.up * .32f;
                raditArm.Reach(radit, Vector3.Lerp(IsReceived ? hold : raditArm.Hand.position, target, reachWeight));
            }
        }

        private static Transform CreatePalmGrip(Transform hand, string gripName)
        {
            var grip = new GameObject(gripName).transform;
            grip.SetParent(hand, false);
            grip.position += hand.up * .065f;
            return grip;
        }

        private static float Ease(float value) => Mathf.SmoothStep(0f, 1f, value);

        private readonly struct Arm
        {
            internal readonly Transform Upper, Forearm, Hand;
            internal bool Valid => Upper != null && Forearm != null && Hand != null;

            internal Arm(Transform upper, Transform forearm, Transform hand)
            {
                Upper = upper;
                Forearm = forearm;
                Hand = hand;
            }

            internal static Arm Find(Transform actor, bool exposeHumanoid = false)
            {
                var animator = actor.GetComponentsInChildren<Animator>().FirstOrDefault(candidate => candidate.isHuman);
                if (animator != null)
                {
                    // Radit's imported avatar optimizes away its hand transforms.
                    // Expose them on this runtime instance when the handoff needs them.
                    if (exposeHumanoid && !animator.hasTransformHierarchy)
                    {
                        AnimatorUtility.DeoptimizeTransformHierarchy(animator.gameObject);
                        animator.Update(0f);
                    }

                    var arm = new Arm(animator.GetBoneTransform(HumanBodyBones.RightUpperArm),
                        animator.GetBoneTransform(HumanBodyBones.RightLowerArm),
                        animator.GetBoneTransform(HumanBodyBones.RightHand));
                    if (arm.Valid) return arm;
                }

                var hand = actor.GetComponentsInChildren<Transform>().FirstOrDefault(bone =>
                    bone.name == "RightHand" || bone.name.EndsWith(":RightHand", System.StringComparison.Ordinal));
                return hand != null && hand.parent != null ? new Arm(hand.parent.parent, hand.parent, hand) : default;
            }

            internal void Reach(Transform actor, Vector3 point) =>
                LevelOneBottleGrab.ReachArm(Upper, Forearm, Hand, actor.right, point);
        }
    }
}
