using System;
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
            public float eyeHeight = 1.24f;
            private Transform hips, leftFoot, rightFoot, leftToes, rightToes;
            private float standingFootHeight;
            private int returnState;
            private bool returning;
            private AnimatorCullingMode previousCulling;

            public bool IsSpeaking => returnState != 0 && !returning;

            public void StartTalking()
            {
                if (animator == null || !animator.isActiveAndEnabled || !animator.HasState(0, Talking)) return;
                if (returnState == 0)
                {
                    animator.Update(0f);
                    int current = animator.GetCurrentAnimatorStateInfo(0).fullPathHash;
                    int next = animator.IsInTransition(0) ? animator.GetNextAnimatorStateInfo(0).fullPathHash : 0;
                    returnState = IsReturnState(next) ? next : IsReturnState(current) ? current
                        : animator.HasState(0, Locomotion) ? Locomotion : Idle;
                    if (!animator.HasState(0, returnState))
                    {
                        returnState = 0;
                        return;
                    }

                    previousCulling = animator.cullingMode;
                    animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    RememberFootHeight();
                }
                returning = false;
                animator.CrossFadeInFixedTime(Talking, .18f, 0, 0f);
            }

            private static bool IsReturnState(int state) => state != 0 && state != Talking;

            private void RememberFootHeight()
            {
                if (!animator.isHuman) return;
                if (!animator.hasTransformHierarchy)
                {
                    AnimatorUtility.DeoptimizeTransformHierarchy(animator.gameObject);
                    animator.Update(0f);
                }
                leftFoot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
                rightFoot = animator.GetBoneTransform(HumanBodyBones.RightFoot);
                if (leftFoot == null || rightFoot == null) return;
                hips = animator.GetBoneTransform(HumanBodyBones.Hips);
                leftToes = animator.GetBoneTransform(HumanBodyBones.LeftToes);
                rightToes = animator.GetBoneTransform(HumanBodyBones.RightToes);
                standingFootHeight = LowestFootY() - root.position.y;
            }

            public void StopTalking(bool immediate = false)
            {
                if (returnState == 0) return;
                if (animator != null && animator.isActiveAndEnabled)
                {
                    if (immediate)
                    {
                        animator.Play(returnState, 0, 0f);
                        animator.Update(0f);
                    }
                    else if (!returning)
                    {
                        returning = true;
                        animator.CrossFadeInFixedTime(returnState, .2f, 0, 0f);
                        return;
                    }
                }
                if (immediate || !returning) FinishTalking();
            }

            public void KeepFeetDown()
            {
                if (returnState == 0) return;
                if (animator == null || !animator.isActiveAndEnabled ||
                    (returning && !animator.IsInTransition(0) &&
                     animator.GetCurrentAnimatorStateInfo(0).fullPathHash != Talking))
                {
                    FinishTalking();
                    return;
                }

                // Anchor the lowest foot to the actor's pre-dialogue stance without moving the collider.
                if (hips == null) return;
                float drift = LowestFootY() - root.position.y - standingFootHeight;
                hips.position -= Vector3.up * drift;
            }

            private void FinishTalking()
            {
                if (animator != null) animator.cullingMode = previousCulling;
                returnState = 0;
                returning = false;
                hips = null;
            }

            private float LowestFootY()
            {
                float left = leftToes == null ? leftFoot.position.y : Mathf.Min(leftFoot.position.y, leftToes.position.y);
                float right = rightToes == null ? rightFoot.position.y : Mathf.Min(rightFoot.position.y, rightToes.position.y);
                return Mathf.Min(left, right);
            }
        }

        [SerializeField] private CinemachineCamera dialogueCamera;
        [SerializeField] private Actor[] actors;
        [Tooltip("Teman ketiga yang ikut bicara mendapat gambar sendiri. Hanya dipakai di Level 3 bagian 2.")]
        [SerializeField] private bool frameBystanders;
        private static readonly int Talking = Animator.StringToHash("Base Layer.Talking");
        private static readonly int Locomotion = Animator.StringToHash("Base Layer.Locomotion");
        private static readonly int Idle = Animator.StringToHash("Base Layer.Idle");
        private Actor aji, visitor, speaker;
        private Vector3 velocity;
        private bool active;
        private float shoulderSide;
        private bool compactRoom;
        private bool fixedShoulder;
        private bool framingBystander, cutNext;
        /// <summary>Everyone stands in a circle around the visitor: Aji also gets a shot of his own.</summary>
        internal bool Gathered { get; set; }
        private float bystanderSide;

        internal void ConfigureHome(CinemachineCamera camera, Animator player, Animator mother, Animator father)
        {
            dialogueCamera = camera;
            compactRoom = true;
            actors = new[]
            {
                new Actor { name = "Memet", root = player.transform, animator = player, eyeHeight = 1.12f },
                new Actor { name = "Ibu", root = mother.transform, animator = mother, eyeHeight = 1.61f },
                new Actor { name = "Ayah", root = father.transform, animator = father, eyeHeight = 1.81f }
            };
        }

        internal void Begin(Transform other) => Begin(null, other);

        internal void Begin(Transform player, Transform other, bool lockToPlayerShoulder = false)
        {
            if (active) speaker?.StopTalking();
            aji = Array.Find(actors, actor => player == null ? actor.name == "Aji" : actor.root == player);
            visitor = Array.Find(actors, actor => actor.root == other);
            if (aji == null || visitor == null) return;
            active = true;
            framingBystander = cutNext = false;
            fixedShoulder = lockToPlayerShoulder;
            speaker = visitor;
            shoulderSide = 0f;
            velocity = Vector3.zero;
            UpdateShot(true);
            dialogueCamera.gameObject.SetActive(true);
        }

        internal void Speak(string name)
        {
            var next = Array.Find(actors, actor => actor.name == name);
            if (next == speaker && next != null && next.IsSpeaking) return;
            speaker?.StopTalking();
            speaker = next;
            if (!compactRoom) speaker?.StartTalking();
            bool bystander = frameBystanders && active && !compactRoom && !fixedShoulder && speaker != null && speaker != visitor && (Gathered || speaker != aji);
            // Someone else in the group is talking: cut to a shot of their own, and cut back afterwards.
            if (bystander || framingBystander) cutNext = true;
            framingBystander = bystander;
            if (bystander) bystanderSide = 0f;
        }

        internal void End()
        {
            speaker?.StopTalking();
            active = false;
            speaker = null;
            Gathered = false;
            velocity = Vector3.zero;
            if (dialogueCamera != null) dialogueCamera.gameObject.SetActive(false);
        }

        internal void HoldShot()
        {
            speaker?.StopTalking();
            speaker = null;
            framingBystander = false;
        }

        private void OnDisable()
        {
            End();
            if (actors != null)
                foreach (var actor in actors) actor.StopTalking(immediate: true);
        }

        private void LateUpdate()
        {
            foreach (var actor in actors)
                actor.KeepFeetDown();
            if (active) UpdateShot(false);
        }

        private void UpdateShot(bool snap)
        {
            snap |= cutNext;
            cutNext = false;
            if (framingBystander)
            {
                FrameBystander(snap);
                return;
            }
            Vector3 toward = Vector3.ProjectOnPlane(visitor.root.position - aji.root.position, Vector3.up).normalized;
            if (toward.sqrMagnitude < .01f) toward = aji.root.forward;
            float dt = Time.unscaledDeltaTime;
            aji.root.rotation = Quaternion.RotateTowards(aji.root.rotation, Quaternion.LookRotation(toward), 370f * dt);
            visitor.root.rotation = Quaternion.RotateTowards(visitor.root.rotation, Quaternion.LookRotation(-toward), 370f * dt);

            Vector3 side = Vector3.Cross(Vector3.up, toward);
            Vector3 headAji = Eye(aji);
            Vector3 headGuest = Eye(visitor);
            if (fixedShoulder)
            {
                // Step far enough aside that the listener's hair and headband stay at the edge, and leave the target visible above the puzzle.
                Vector3 behind = aji.root.position - toward * 1.0f +
                    Vector3.up * (headAji.y - aji.root.position.y + .10f);
                Vector3 right = behind + side * 1.02f;
                Vector3 left = behind - side * 1.02f;
                Vector3 target = headGuest - Vector3.up * .17f;
                if (shoulderSide == 0f)
                    shoulderSide = HasClearView(right, headGuest) || !HasClearView(left, headGuest) ? 1f : -1f;
                Vector3 position = shoulderSide > 0f ? right : left;
                if (!HasClearView(position, headGuest))
                {
                    Vector3 opposite = shoulderSide > 0f ? left : right;
                    if (HasClearView(opposite, headGuest)) position = opposite;
                }
                ApplyShot(position, target, snap, dt);
                return;
            }
            bool guestSpeaking = speaker != aji;
            Vector3 look = Vector3.Lerp(headAji, headGuest,
                guestSpeaking ? .78f : compactRoom ? .28f : .49f) - Vector3.up * .12f;
            Vector3 basePoint = headAji - toward * (guestSpeaking ? .41f : .08f) + Vector3.up * .12f;
            float offset = guestSpeaking ? 1.52f : 1.85f;
            if (compactRoom)
            {
                Vector3 speakerShoulder = guestSpeaking ? headGuest : headAji;
                basePoint = Vector3.Lerp(headAji, speakerShoulder, .36f)
                    + toward * (guestSpeaking ? -.66f : .55f) + Vector3.up * .12f;
                offset = guestSpeaking ? 1.18f : 1.30f;
            }
            if (shoulderSide == 0f)
            {
                Vector3 right = basePoint + side * offset;
                Vector3 left = basePoint - side * offset;
                shoulderSide = ShotScore(left, headAji, headGuest) > ShotScore(right, headAji, headGuest) ? -1f : 1f;
            }
            Vector3 desired = basePoint + side * (offset * shoulderSide);
            Vector3 subject = compactRoom && !guestSpeaking ? headAji : headGuest;
            if (!HasClearView(desired, subject))
            {
                Vector3 openSide = Vector3.Lerp(headAji, headGuest, .42f) + side * (offset * shoulderSide) + Vector3.up * .13f;
                Vector3 otherSide = basePoint - side * (offset * shoulderSide);
                desired = ShotScore(openSide, headAji, headGuest) >= ShotScore(otherSide, headAji, headGuest) ? openSide : otherSide;
                if (compactRoom && !HasClearView(desired, subject))
                {
                    foreach (float sign in new[] { shoulderSide, -shoulderSide })
                    {
                        Vector3 close = subject + toward * (guestSpeaking ? -.53f : .53f)
                            + side * (.67f * sign) + Vector3.up * .11f;
                        if (!HasClearView(close, subject)) continue;
                        desired = close;
                        break;
                    }
                }
            }
            var shot = dialogueCamera.transform;
            if (compactRoom && !snap && !HasClearView(shot.position, subject))
            {
                snap = true;
                velocity = Vector3.zero;
            }
            ApplyShot(desired, look, snap, dt);
        }

        private void FrameBystander(bool snap)
        {
            float dt = Time.unscaledDeltaTime;
            Vector3 listening = Vector3.ProjectOnPlane(speaker.root.position - visitor.root.position, Vector3.up);
            if (listening.sqrMagnitude > .01f)
                visitor.root.rotation = Quaternion.RotateTowards(visitor.root.rotation, Quaternion.LookRotation(listening), 260f * dt);

            Vector3 head = Eye(speaker);
            Vector3 Spot(float side) => head + Quaternion.Euler(0f, side, 0f) * speaker.root.forward * 1.45f + Vector3.up * .08f;
            if (bystanderSide == 0f)
            {
                // Nearly straight on, so whoever stands next to the speaker does not fill the frame.
                bystanderSide = 14f;
                foreach (float side in new[] { 14f, -14f, 24f, -24f, 40f, -40f })
                {
                    if (!HasClearView(Spot(side), head, speaker.root)) continue;
                    bystanderSide = side;
                    break;
                }
            }
            ApplyShot(Spot(bystanderSide), head - Vector3.up * .2f, snap, dt);
        }

        private void ApplyShot(Vector3 desired, Vector3 look, bool snap, float dt)
        {
            var shot = dialogueCamera.transform;
            Vector3 position = snap ? desired : Vector3.SmoothDamp(shot.position, desired, ref velocity, .21f, Mathf.Infinity, dt);
            Quaternion rotation = Quaternion.LookRotation(look - position, Vector3.up);
            shot.SetPositionAndRotation(position, snap ? rotation : Quaternion.Slerp(shot.rotation, rotation, 1f - Mathf.Exp(-10f * dt)));
        }

        private static Vector3 Eye(Actor actor)
        {
            var head = actor.animator != null && actor.animator.isHuman && actor.animator.hasTransformHierarchy
                ? actor.animator.GetBoneTransform(HumanBodyBones.Head) : null;
            return head != null ? head.position + Vector3.up * .11f : actor.root.position + Vector3.up * actor.eyeHeight;
        }

        private float ShotScore(Vector3 position, Vector3 headAji, Vector3 headGuest)
        {
            float angle = Vector3.Angle(headAji - position, headGuest - position);
            return angle + (HasClearView(position, headGuest) ? 100f : 0f) + (HasClearView(position, headAji) ? 50f : 0f);
        }

        private bool HasClearView(Vector3 position, Vector3 focus, Transform only = null)
        {
            Vector3 ray = focus - position;
            foreach (var hit in Physics.SphereCastAll(position, .13f, ray.normalized, ray.magnitude, ~0, QueryTriggerInteraction.Ignore))
                if (only != null ? !hit.transform.IsChildOf(only)
                    : !hit.transform.IsChildOf(aji.root) && !hit.transform.IsChildOf(visitor.root)) return false;
            return true;
        }

        /// <summary>Low side view of someone bending over a spot on the ground, below the leaves of a tree.</summary>
        internal void WatchGround(Transform actor, Vector3 spot)
        {
            Vector3 toward = Vector3.ProjectOnPlane(spot - actor.position, Vector3.up).normalized;
            Vector3 focus = spot - toward * .3f + Vector3.up * .62f;
            Vector3 position = focus;
            // Stay on the player's side of the actor, so the camera does not sweep through his head on the way.
            var view = UnityEngine.Camera.main;
            float near = view != null && Vector3.Dot(view.transform.position - actor.position, Vector3.Cross(Vector3.up, toward)) < 0f ? -1f : 1f;
            foreach (float option in new[] { 95f, 75f, 115f, -95f, -75f, -115f })
            {
                float angle = option * near;
                Vector3 candidate = focus + Quaternion.Euler(0f, angle, 0f) * toward * 2.9f + Vector3.up * .55f;
                bool clear = true;
                foreach (var hit in Physics.SphereCastAll(focus, .16f, (candidate - focus).normalized, 3f, ~0, QueryTriggerInteraction.Ignore))
                    if (!hit.transform.IsChildOf(actor) && hit.distance > .35f) clear = false;
                // Friends trail behind him and carry no collider, so keep them out of the line of sight by distance.
                foreach (var friend in actors)
                {
                    if (friend.root == null || friend.root == actor) continue;
                    Vector3 line = Vector3.ProjectOnPlane(candidate - focus, Vector3.up);
                    Vector3 away = Vector3.ProjectOnPlane(friend.root.position - focus, Vector3.up);
                    float along = Mathf.Clamp01(Vector3.Dot(away, line) / line.sqrMagnitude);
                    if ((away - line * along).magnitude < .8f * along + .25f) clear = false;
                }
                if (position == focus || clear) position = candidate;
                if (clear) break;
            }
            dialogueCamera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(focus - position));
            dialogueCamera.gameObject.SetActive(true);
        }

        internal void BeginSearch(Transform spot, Transform opening, bool showActor = false)
        {
            Vector3 forward = Vector3.ProjectOnPlane(opening.position - spot.position, Vector3.up).normalized;
            Vector3 side = Vector3.Cross(Vector3.up, forward);
            Vector3 focus = Vector3.Lerp(spot.position, opening.position, .55f);
            focus.y = opening.position.y + (showActor ? .06f : 0f);
            float distance = showActor ? 1.88f : 1.62f;
            Vector3 position = focus - forward * .72f + side * distance + Vector3.up * .66f;
            Vector3 alternate = position - side * (2f * distance);
            if (Physics.Linecast(position, focus, ~0, QueryTriggerInteraction.Ignore) &&
                !Physics.Linecast(alternate, focus, ~0, QueryTriggerInteraction.Ignore)) position = alternate;
            dialogueCamera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(focus - position));
            dialogueCamera.gameObject.SetActive(true);
        }
    }
}
