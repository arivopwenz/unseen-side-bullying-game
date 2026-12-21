using UnityEngine;
using UnityEngine.Playables;

namespace BullyingGame.Prologue
{
    // Layer eyelines and reactions over the authored humanoid clips.
    [RequireComponent(typeof(Animator))]
    public sealed class ProloguePerformance : MonoBehaviour
    {
        [SerializeField] private PlayableDirector director;
        [SerializeField] private AnimationCurve turn;
        [SerializeField] private AnimationCurve nod;
        private Transform head, chest;
        private double lastSample = -1;

        private void Awake()
        {
            var actor = GetComponent<Animator>();
            if (!actor.hasTransformHierarchy)
                AnimatorUtility.DeoptimizeTransformHierarchy(gameObject);
            head = actor.GetBoneTransform(HumanBodyBones.Head);
            chest = actor.GetBoneTransform(HumanBodyBones.Chest);
        }

        private void OnEnable() => lastSample = -1;

        private void LateUpdate()
        {
            if (!director || director.state != PlayState.Playing || !head || !chest) return;
            if (lastSample == director.time) return;
            lastSample = director.time;
            float time = (float)lastSample;
            float yaw = turn.Evaluate(time);
            float pitch = nod.Evaluate(time);
            Vector3 up = transform.up;
            chest.rotation = Quaternion.AngleAxis(yaw * .22f, up) * chest.rotation;
            head.rotation = Quaternion.AngleAxis(yaw * .78f, up)
                          * Quaternion.AngleAxis(pitch, transform.right) * head.rotation;
        }
    }
}
