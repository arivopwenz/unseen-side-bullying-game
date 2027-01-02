using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace BullyingGame.LevelOne
{
    internal static class LibraryMemetWalkout
    {
        internal static IEnumerator Play(Transform actor, Animator animator, PlayableDirector encounter,
            Transform aji, Transform exit, NavMeshQueryFilter filter)
        {
            if (!NavMesh.SamplePosition(actor.position, out var start, .85f, filter)) yield break;

            Vector3 away = Vector3.ProjectOnPlane(actor.position - aji.position, Vector3.up).normalized;
            Vector3 forward = Vector3.ProjectOnPlane(actor.forward, Vector3.up).normalized;
            var path = new NavMeshPath();
            bool FindExit(Vector3 target, float tolerance)
            {
                if (!NavMesh.SamplePosition(target, out var end, tolerance, filter) ||
                    (end.position - start.position).sqrMagnitude < .65f * .65f) return false;
                // The walkout takes place in the aisle. Avoid routes that double back through shelves.
                return !NavMesh.Raycast(start.position, end.position, out _, filter)
                    && NavMesh.CalculatePath(start.position, end.position, filter, path)
                    && path.status == NavMeshPathStatus.PathComplete;
            }

            if (!(exit != null && FindExit(exit.position, 1f)) &&
                !FindExit(start.position + away * 2.4f, .8f) &&
                !FindExit(start.position - forward * 2.1f, .8f) &&
                !FindExit(start.position + actor.right * 2.1f, .8f) &&
                !FindExit(start.position - actor.right * 2.1f, .8f))
                yield break;

            var walk = FindWalkClip(encounter, animator);
            var graph = default(PlayableGraph);
            var mix = default(AnimationMixerPlayable);
            var clip = default(AnimationClipPlayable);
            bool blendIdle = false;
            if (walk != null && animator != null)
            {
                graph = PlayableGraph.Create("Memet - keluar perpustakaan");
                var output = AnimationPlayableOutput.Create(graph, "Memet", animator);
                clip = AnimationClipPlayable.Create(graph, walk);
                clip.SetApplyFootIK(true);
                if (animator.runtimeAnimatorController != null)
                {
                    blendIdle = true;
                    mix = AnimationMixerPlayable.Create(graph, 2);
                    var idle = AnimatorControllerPlayable.Create(graph, animator.runtimeAnimatorController);
                    graph.Connect(idle, 0, mix, 0);
                    graph.Connect(clip, 0, mix, 1);
                    mix.SetInputWeight(0, 1f);
                    output.SetSourcePlayable(mix);
                }
                else output.SetSourcePlayable(clip);
                graph.Play();
            }

            const float walkSpeed = 1.35f;
            float speed = 0f;
            float groundOffset = actor.position.y - start.position.y;
            try
            {
                var corners = path.corners;
                for (int i = 1; i < corners.Length; i++)
                {
                    Vector3 corner = corners[i] + Vector3.up * groundOffset;
                    while ((actor.position - corner).sqrMagnitude > .025f * .025f)
                    {
                        Vector3 direction = Vector3.ProjectOnPlane(corner - actor.position, Vector3.up);
                        float turnFraction = 1f;
                        if (direction.sqrMagnitude > .0001f)
                        {
                            Quaternion turn = Quaternion.LookRotation(direction);
                            actor.rotation = Quaternion.RotateTowards(actor.rotation, turn, 440f * Time.deltaTime);
                            turnFraction = Mathf.Clamp01((100f - Quaternion.Angle(actor.rotation, turn)) / 75f);
                        }

                        float braking = i == corners.Length - 1
                            ? Mathf.Clamp(Vector3.Distance(actor.position, corner) * 4f, .24f, walkSpeed)
                            : walkSpeed;
                        speed = Mathf.MoveTowards(speed, braking * turnFraction, 5f * Time.deltaTime);
                        actor.position = Vector3.MoveTowards(actor.position, corner, speed * Time.deltaTime);
                        if (clip.IsValid()) clip.SetSpeed(speed / 1.27f);
                        BullyingGame.NPC.SchoolFootPlant.Track(animator, speed);
                        if (blendIdle)
                        {
                            float weight = Mathf.Clamp01(speed / .55f);
                            mix.SetInputWeight(0, 1f - weight);
                            mix.SetInputWeight(1, weight);
                        }
                        yield return null;
                    }
                    actor.position = corner;
                }
            }
            finally
            {
                if (graph.IsValid()) graph.Destroy();
            }
        }

        private static AnimationClip FindWalkClip(PlayableDirector director, Animator actor)
        {
            if (director == null || actor == null || !(director.playableAsset is TimelineAsset timeline)) return null;
            return timeline.GetOutputTracks().OfType<AnimationTrack>()
                .Where(track => director.GetGenericBinding(track) == actor)
                .SelectMany(track => track.GetClips())
                .Select(clip => (clip.asset as AnimationPlayableAsset)?.clip)
                .FirstOrDefault(animation => animation != null &&
                    animation.name.Equals("Walking", System.StringComparison.OrdinalIgnoreCase));
        }
    }
}
