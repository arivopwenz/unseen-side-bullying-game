using System.Collections;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.UI;

namespace BullyingGame.LevelOne
{
    // The chase can be paused, while the word puzzle runs with the story camera active.
    // Only Aji and this shot need to keep moving in either case.
    internal sealed class LevelOneFailureShot
    {
        static readonly int Lose = Animator.StringToHash("Base Layer.Lose");
        static readonly int Locomotion = Animator.StringToHash("Base Layer.Locomotion");
        readonly Animator actor;
        AnimatorUpdateMode previousMode;
        AnimatorCullingMode previousCulling;
        float previousSpeed;
        CinemachineCamera shot;
        CinemachineBrain brain;
        bool previousClock, running;
        CinemachineBlendDefinition previousBlend;

        internal static LevelOneFailureShot ForPlayer(LevelOneDirector director)
        {
            if (!director || !director.Player) return null;
            var player = director.Player.GetComponentInChildren<Animator>();
            if (!player || !player.isActiveAndEnabled || !player.runtimeAnimatorController ||
                !player.HasState(0, Lose) || !player.HasState(0, Locomotion)) return null;
            return new LevelOneFailureShot(player);
        }

        LevelOneFailureShot(Animator player) => actor = player;

        internal IEnumerator Play(Image curtain)
        {
            previousMode = actor.updateMode;
            previousCulling = actor.cullingMode;
            previousSpeed = actor.speed;
            running = true;
            actor.updateMode = AnimatorUpdateMode.UnscaledTime;
            actor.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            actor.speed = 1;
            actor.ResetTrigger("Jump");
            actor.CrossFadeInFixedTime(Lose, .16f, 0, 0);

            var output = UnityEngine.Camera.main;
            brain = output ? output.GetComponent<CinemachineBrain>() : null;
            var head = actor.isHuman ? actor.GetBoneTransform(HumanBodyBones.Head) : null;
            var origin = actor.transform.position;
            float height = head ? Mathf.Clamp(head.position.y - origin.y, 1f, 2.1f) : 1.45f;
            var focus = origin + Vector3.up * height * .94f;
            var forward = Vector3.ProjectOnPlane(actor.transform.forward, Vector3.up).normalized;
            Vector3 direction = forward;
            float distance = 0;
            if (brain && brain.isActiveAndEnabled)
            {
                // Prefer a three-quarter portrait, with a second angle for walls and nearby NPCs.
                foreach (float yaw in new[] { 32f, -32f, 0f, 57f, -57f })
                {
                    Vector3 candidate = Quaternion.AngleAxis(yaw, Vector3.up) * forward;
                    float room = height * 2.3f;
                    if (Physics.SphereCast(focus, .19f, candidate, out var hit, room, Physics.DefaultRaycastLayers,
                        QueryTriggerInteraction.Ignore)) room = Mathf.Max(.65f, hit.distance - .12f);
                    if (room > distance) { direction = candidate; distance = room; }
                    if (distance >= height * 2.15f) break;
                }

                previousClock = brain.IgnoreTimeScale;
                previousBlend = brain.DefaultBlend;
                brain.IgnoreTimeScale = true;
                brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, .65f);
                shot = new GameObject("Aji - Tugas Gagal").AddComponent<CinemachineCamera>();
                shot.Priority = 3000;
                var lens = shot.Lens;
                lens.FieldOfView = 38;
                shot.Lens = lens;
                shot.PreviousStateIsValid = false;
            }
            else brain = null;

            for (float t = 0; t < 4.05f && actor; t += Time.unscaledDeltaTime)
            {
                if (shot)
                {
                    float push = Mathf.SmoothStep(0, 1, t / 3.55f);
                    var position = origin + direction * distance * (1 - .27f * push)
                        + Vector3.up * height * (1.13f - .32f * push);
                    var target = focus + Vector3.up * (.12f * push * height);
                    if (head) target.y += (head.position.y - origin.y - height) * .65f;
                    shot.transform.SetPositionAndRotation(position, Quaternion.LookRotation(target - position));
                }
                curtain.color = new Color(0, 0, 0, Mathf.SmoothStep(0, 1, (t - 3.32f) / .73f));
                yield return null;
            }
            curtain.color = Color.black;
            yield return null;
            // Cut back under black, before the paused chase can resume at a new checkpoint.
            if (brain && shot)
            {
                brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0);
                shot.gameObject.SetActive(false);
                yield return null;
            }
            Restore();
            yield return new WaitForSecondsRealtime(.16f);
        }

        internal void Restore()
        {
            if (!running) return;
            running = false;
            if (shot)
            {
                shot.gameObject.SetActive(false);
                Object.Destroy(shot.gameObject);
            }
            if (brain)
            {
                brain.IgnoreTimeScale = previousClock;
                brain.DefaultBlend = previousBlend;
            }
            if (!actor) return;
            actor.Play(Locomotion, 0, 0);
            actor.updateMode = previousMode;
            actor.cullingMode = previousCulling;
            actor.speed = previousSpeed;
        }
    }
}
