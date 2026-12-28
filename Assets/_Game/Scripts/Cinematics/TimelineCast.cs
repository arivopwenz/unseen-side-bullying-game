using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using BullyingGame.Player;

namespace BullyingGame.Cinematics
{
    internal static class TimelineCast
    {
        // Only for standalone cutscene scenes. These actors are unloaded after the shot.
        // A gameplay controller keeps advancing while the director holds frame zero.
        internal static void PrepareStandalone(PlayableDirector director)
        {
            if (!(director.playableAsset is TimelineAsset timeline)) return;
            foreach (var track in timeline.GetOutputTracks())
            {
                if (!(track is AnimationTrack animation) || track.mutedInHierarchy ||
                    !(director.GetGenericBinding(track) is Animator actor) || !actor.isHuman ||
                    actor.gameObject.scene != director.gameObject.scene || !StartsInPose(animation)) continue;

                if (actor.TryGetComponent(out PlayerMovement movement))
                {
                    movement.enabled = false;
                    if (actor.TryGetComponent(out PlayerInputHandler input)) input.enabled = false;
                    if (actor.TryGetComponent(out PrototypeCharacterMotion motion)) motion.enabled = false;
                    if (actor.TryGetComponent(out NavMeshAgent agent)) agent.enabled = false;
                }
                actor.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                if (actor.runtimeAnimatorController) actor.runtimeAnimatorController = null;
            }
        }

        private static bool StartsInPose(AnimationTrack track)
        {
            foreach (var clip in track.GetClips())
                if (clip.start == 0 && clip.easeInDuration == 0 && clip.animationClip) return true;
            return false;
        }
    }
}
