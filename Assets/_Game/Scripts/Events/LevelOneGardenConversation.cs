using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Experimental.Animations;
using UnityEngine.Playables;

namespace BullyingGame.LevelOne
{
    [RequireComponent(typeof(CinemachineCamera))]
    public sealed class LevelOneGardenConversation : MonoBehaviour
    {
        [SerializeField] private LevelOneDirector director;
        [SerializeField] private AnimationClip memetTalk, rakaTalk;

        private CinemachineCamera shot;
        private Transform aji, memet, raka;
        private PlayableGraph gestures;
        private AnimationPlayableOutput memetPose, rakaPose;
        private float exchangeTime, turnTime, returnTime;
        private bool inDialogue;

        private void Awake()
        {
            shot = GetComponent<CinemachineCamera>();
            var props = director.GetComponent<LevelOneIncidentProps>();
            memet = props.Pursuer.transform;
            raka = props.Raka;
            aji = director.Player.transform;
        }

        internal void BeginDialogue()
        {
            inDialogue = true;
            turnTime = 0f;
            FrameGroup();
            shot.PreviousStateIsValid = false;
            shot.Priority = 1000;
        }

        internal void EndDialogue()
        {
            if (!inDialogue) return;
            inDialogue = false;
            returnTime = .65f;
            if (shot != null) shot.Priority = -1000;
        }

        private void OnDisable()
        {
            EndDialogue();
            if (gestures.IsValid()) gestures.Destroy();
        }

        private void LateUpdate()
        {
            if (!director.Ready) return;
            bool waiting = director.Step?.id == "words";
            if (!waiting)
            {
                if (gestures.IsValid()) gestures.Destroy();
                if (returnTime <= 0f || director.Step?.id != "bottle" || director.Progress.bottleTaken) return;
                returnTime -= Time.deltaTime;
            }

            if (inDialogue)
            {
                turnTime += Time.deltaTime;
                Turn(aji, (memet.position + raka.position) * .5f);
                Turn(memet, aji.position);
                if (turnTime > .1f) Turn(raka, aji.position);
            }
            else
            {
                Turn(memet, raka.position);
                Turn(raka, memet.position);
            }

            if (waiting && memetTalk && rakaTalk) UpdateGestures();
        }

        private static void Turn(Transform actor, Vector3 target)
        {
            Vector3 direction = Vector3.ProjectOnPlane(target - actor.position, Vector3.up);
            if (direction.sqrMagnitude > .01f)
                actor.rotation = Quaternion.RotateTowards(actor.rotation, Quaternion.LookRotation(direction), 320f * Time.deltaTime);
        }

        // Blend over the existing idle poses, leaving both locomotion controllers intact.
        private void UpdateGestures()
        {
            if (!gestures.IsValid())
            {
                gestures = PlayableGraph.Create("Memet dan Raka");
                memetPose = TalkingPose(memet, memetTalk);
                rakaPose = TalkingPose(raka, rakaTalk);
                gestures.Play();
            }

            exchangeTime += Time.deltaTime;
            bool memetSpeaking = exchangeTime % 5.6f < 2.8f;
            float fade = 4f * Time.deltaTime;
            memetPose.SetWeight(Mathf.MoveTowards(memetPose.GetWeight(), !inDialogue && memetSpeaking ? 1f : 0f, fade));
            rakaPose.SetWeight(Mathf.MoveTowards(rakaPose.GetWeight(), !inDialogue && !memetSpeaking ? 1f : 0f, fade));
        }

        private AnimationPlayableOutput TalkingPose(Transform actor, AnimationClip clip)
        {
            var output = AnimationPlayableOutput.Create(gestures, actor.name, actor.GetComponent<Animator>());
            output.SetAnimationStreamSource(AnimationStreamSource.PreviousInputs);
            output.SetSourcePlayable(AnimationClipPlayable.Create(gestures, clip));
            output.SetWeight(0f);
            return output;
        }

        private void FrameGroup()
        {
            Vector3 pair = (memet.position + raka.position) * .5f;
            Vector3 heading = Vector3.ProjectOnPlane(pair - aji.position, Vector3.up);
            float distance = Mathf.Max(3.35f, 2.5f + .65f * heading.magnitude);
            heading = heading.sqrMagnitude > .01f ? heading.normalized : aji.forward;
            Vector3 focus = Vector3.Lerp(pair, aji.position, .36f) + Vector3.up * 1.17f;
            Vector3 best = focus - heading * distance;
            float bestScore = float.NegativeInfinity;

            // Compare both shoulders. Maximize screen-space separation, keeping faces inside the frame.
            foreach (float angle in new[] { 32f, -32f, 45f, -45f, 58f, -58f, 18f, -18f, 0f })
            {
                Vector3 forward = Quaternion.AngleAxis(angle, Vector3.up) * heading;
                Vector3 position = focus - forward * distance + Vector3.up * .63f;
                Vector3 right = Vector3.Cross(Vector3.up, forward);
                float ScreenX(Transform actor)
                {
                    Vector3 delta = actor.position - position;
                    return Vector3.Dot(delta, right) / Mathf.Max(.1f, Vector3.Dot(delta, forward));
                }
                float a = ScreenX(aji), m = ScreenX(memet), r = ScreenX(raka);
                float gap = Mathf.Min(Mathf.Abs(a - m), Mathf.Abs(a - r), Mathf.Abs(m - r));
                float edge = Mathf.Max(Mathf.Abs(a), Mathf.Abs(m), Mathf.Abs(r));
                float score = gap - 3f * Mathf.Max(0f, edge - .43f);
                if (Obstructed(position, aji) || Obstructed(position, memet) || Obstructed(position, raka))
                    score -= 10f;
                if (score <= bestScore) continue;
                bestScore = score;
                best = position;
            }
            transform.SetPositionAndRotation(best, Quaternion.LookRotation(focus - best));
        }

        private bool Obstructed(Vector3 position, Transform actor)
        {
            Vector3 ray = actor.position + Vector3.up * 1.45f - position;
            foreach (var hit in Physics.RaycastAll(position, ray.normalized, ray.magnitude, ~0, QueryTriggerInteraction.Ignore))
            {
                if (!hit.transform.IsChildOf(aji) && !hit.transform.IsChildOf(memet) && !hit.transform.IsChildOf(raka))
                    return true;
            }
            return false;
        }
    }
}
