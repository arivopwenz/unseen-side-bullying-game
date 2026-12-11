using System;
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;

namespace BullyingGame.Camera
{
    public sealed class Level03DialoguePresentation : MonoBehaviour
    {
        [Serializable]
        private sealed class Actor
        {
            public string name;
            public Transform root;
            public Animator animator;
            private Transform hips, leftFoot, rightFoot;
            private float standingFootHeight;

            public void RememberFootHeight()
            {
                if (hips != null || !animator.isHuman) return;
                if (!animator.hasTransformHierarchy)
                {
                    AnimatorUtility.DeoptimizeTransformHierarchy(animator.gameObject);
                    animator.Update(0f);
                }
                leftFoot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
                rightFoot = animator.GetBoneTransform(HumanBodyBones.RightFoot);
                if (leftFoot == null || rightFoot == null) return;
                hips = animator.GetBoneTransform(HumanBodyBones.Hips);
                standingFootHeight = LowestFootY() - animator.transform.position.y;
            }

            public void KeepFeetDown(bool talking)
            {
                if (hips == null) return;
                if (!talking && !animator.IsInTransition(0))
                {
                    hips = null;
                    return;
                }

                // The retargeted Talking pose can lift both feet with no root movement.
                // Correct the skeleton while keeping the actor and its collider in place.
                float rise = LowestFootY() - animator.transform.position.y - standingFootHeight;
                if (rise > 0f) hips.position -= Vector3.up * rise;
            }

            private float LowestFootY() => Mathf.Min(leftFoot.position.y, rightFoot.position.y);
        }

        [SerializeField] private CinemachineCamera dialogueCamera;
        [SerializeField] private Actor[] actors;
        private static readonly int Talking = Animator.StringToHash("Base Layer.Talking");
        private readonly Dictionary<Animator, int> returnStates = new();
        private Actor aji, visitor, speaker;
        private Vector3 velocity;
        private bool active;
        private float shoulderSide;

        internal void Begin(Transform other) => Begin(null, other);

        internal void Begin(Transform player, Transform other)
        {
            if (active) StopTalking();
            aji = Array.Find(actors, actor => player == null ? actor.name == "Aji" : actor.root == player);
            visitor = Array.Find(actors, actor => actor.root == other);
            if (aji == null || visitor == null) return;
            active = true;
            speaker = visitor;
            shoulderSide = 0f;
            UpdateShot(true);
            dialogueCamera.gameObject.SetActive(true);
        }

        internal void Speak(string name)
        {
            var next = Array.Find(actors, actor => actor.name == name);
            if (next == speaker && next != null && returnStates.ContainsKey(next.animator)) return;
            StopTalking();
            speaker = next;
            if (speaker?.animator == null || !speaker.animator.HasState(0, Talking)) return;
            speaker.RememberFootHeight();
            var state = speaker.animator.GetCurrentAnimatorStateInfo(0);
            if (state.fullPathHash != 0) returnStates[speaker.animator] = state.fullPathHash;
            speaker.animator.CrossFadeInFixedTime(Talking, .18f, 0);
        }

        internal void End()
        {
            StopTalking();
            active = false;
            speaker = null;
            velocity = Vector3.zero;
            if (dialogueCamera != null) dialogueCamera.gameObject.SetActive(false);
        }

        private void StopTalking()
        {
            if (speaker?.animator == null || !returnStates.Remove(speaker.animator, out int state)) return;
            speaker.animator.CrossFadeInFixedTime(state, .2f, 0);
        }

        private void LateUpdate()
        {
            foreach (var actor in actors)
                actor.KeepFeetDown(actor == speaker && actor.animator != null && returnStates.ContainsKey(actor.animator));
            if (active) UpdateShot(false);
        }

        private void UpdateShot(bool snap)
        {
            Vector3 toward = Vector3.ProjectOnPlane(visitor.root.position - aji.root.position, Vector3.up).normalized;
            if (toward.sqrMagnitude < .01f) toward = aji.root.forward;
            float dt = Time.unscaledDeltaTime;
            aji.root.rotation = Quaternion.RotateTowards(aji.root.rotation, Quaternion.LookRotation(toward), 370f * dt);
            visitor.root.rotation = Quaternion.RotateTowards(visitor.root.rotation, Quaternion.LookRotation(-toward), 370f * dt);

            Vector3 side = Vector3.Cross(Vector3.up, toward);
            Vector3 headAji = Eye(aji);
            Vector3 headGuest = Eye(visitor);
            bool listening = speaker != aji;
            Vector3 look = Vector3.Lerp(headAji, headGuest, listening ? .78f : .49f) - Vector3.up * .12f;
            Vector3 basePoint = headAji - toward * (listening ? .41f : .08f) + Vector3.up * .12f;
            float offset = listening ? 1.52f : 1.85f;
            if (shoulderSide == 0f)
            {
                Vector3 right = basePoint + side * offset;
                Vector3 left = basePoint - side * offset;
                shoulderSide = ShotScore(left, headAji, headGuest) > ShotScore(right, headAji, headGuest) ? -1f : 1f;
            }
            Vector3 desired = basePoint + side * (offset * shoulderSide);
            if (!HasClearView(desired, headGuest))
            {
                Vector3 openSide = Vector3.Lerp(headAji, headGuest, .42f) + side * (offset * shoulderSide) + Vector3.up * .13f;
                Vector3 otherSide = basePoint - side * (offset * shoulderSide);
                desired = ShotScore(openSide, headAji, headGuest) >= ShotScore(otherSide, headAji, headGuest) ? openSide : otherSide;
            }
            var shot = dialogueCamera.transform;
            Vector3 position = snap ? desired : Vector3.SmoothDamp(shot.position, desired, ref velocity, .21f, Mathf.Infinity, dt);
            Quaternion rotation = Quaternion.LookRotation(look - position, Vector3.up);
            shot.SetPositionAndRotation(position, snap ? rotation : Quaternion.Slerp(shot.rotation, rotation, 1f - Mathf.Exp(-10f * dt)));
        }

        private static Vector3 Eye(Actor actor)
        {
            var head = actor.animator != null && actor.animator.isHuman ? actor.animator.GetBoneTransform(HumanBodyBones.Head) : null;
            return head != null ? head.position + Vector3.up * .11f : actor.root.position + Vector3.up * 1.24f;
        }

        private float ShotScore(Vector3 position, Vector3 headAji, Vector3 headGuest)
        {
            float angle = Vector3.Angle(headAji - position, headGuest - position);
            return angle + (HasClearView(position, headGuest) ? 100f : 0f) + (HasClearView(position, headAji) ? 50f : 0f);
        }

        private bool HasClearView(Vector3 position, Vector3 focus)
        {
            Vector3 ray = focus - position;
            foreach (var hit in Physics.SphereCastAll(position, .13f, ray.normalized, ray.magnitude, ~0, QueryTriggerInteraction.Ignore))
                if (!hit.transform.IsChildOf(aji.root) && !hit.transform.IsChildOf(visitor.root)) return false;
            return true;
        }

        internal void BeginSearch(Transform spot, Transform opening)
        {
            Vector3 forward = Vector3.ProjectOnPlane(opening.position - spot.position, Vector3.up).normalized;
            Vector3 side = Vector3.Cross(Vector3.up, forward);
            Vector3 focus = Vector3.Lerp(spot.position, opening.position, .55f);
            focus.y = opening.position.y;
            Vector3 position = focus - forward * .72f + side * 1.62f + Vector3.up * .66f;
            Vector3 alternate = position - side * 3.24f;
            if (Physics.Linecast(position, focus, ~0, QueryTriggerInteraction.Ignore) &&
                !Physics.Linecast(alternate, focus, ~0, QueryTriggerInteraction.Ignore)) position = alternate;
            dialogueCamera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(focus - position));
            dialogueCamera.gameObject.SetActive(true);
        }
    }
}
