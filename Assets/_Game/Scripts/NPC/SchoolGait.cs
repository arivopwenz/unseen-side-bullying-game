using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace BullyingGame.NPC
{
    // One cadence for both clips. Their measured speeds on the student rig are
    // 1.04 and 3.8 m/s. Mixing by distance per cycle keeps a footfall in phase.
    internal sealed class SchoolGait
    {
        readonly Animator actor;
        readonly AnimationClip walk, run, idle;
        readonly float scale;
        PlayableGraph graph;
        AnimationMixerPlayable mixer;
        AnimationClipPlayable slow, fast;
        float phase;
        float nextChange, targetSpeed;
        readonly System.Random random = new();

        internal SchoolGait(Animator actor, AnimationClip walk, AnimationClip run)
        {
            this.actor = actor;
            this.walk = walk;
            this.run = run;
            if (actor && actor.runtimeAnimatorController)
                idle = System.Array.Find(actor.runtimeAnimatorController.animationClips,
                    c => c && c.name.IndexOf("idle", System.StringComparison.OrdinalIgnoreCase) >= 0);
            scale = actor && actor.isHuman ? Mathf.Clamp(actor.humanScale / .799f, .8f, 1.2f) : 1f;
            phase = Range(0, 1);
        }

        float Range(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());

        // Change pace over several strides. Slow for corners, doors and the last steps.
        internal void Pace(NavMeshAgent agent, float cruise, bool canRun)
        {
            if (!agent || !agent.isOnNavMesh || agent.isStopped || agent.isOnOffMeshLink) return;
            if (Time.time >= nextChange || targetSpeed <= 0f)
            {
                bool jog = random.NextDouble() < .43;
                targetSpeed = jog ? Range(3.35f, 4.18f) : cruise * Range(.75f, 1.04f);
                nextChange = Time.time + (jog ? Range(1.25f, 2.6f) : Range(1.7f, 3.8f));
            }
            float speed = canRun ? targetSpeed : Mathf.Min(cruise, targetSpeed);
            if (agent.hasPath && !agent.pathPending)
            {
                var toCorner = agent.steeringTarget - agent.transform.position;
                if (toCorner.sqrMagnitude < 2.25f || agent.remainingDistance < 2.3f)
                    speed = Mathf.Min(speed, 1.75f);
            }
            agent.speed = Mathf.MoveTowards(agent.speed, speed, Time.deltaTime * 3.3f);
        }

        internal void Move(float speed)
        {
            if (!actor || !actor.isActiveAndEnabled || !actor.isHuman || !walk || !run || speed < .07f)
            {
                Stop();
                return;
            }
            if (!graph.IsValid())
            {
                graph = PlayableGraph.Create("Langkah " + actor.name);
                mixer = AnimationMixerPlayable.Create(graph, 3);
                slow = Add(walk, 0);
                fast = Add(run, 1);
                if (idle) { var rest = Add(idle, 2); rest.SetSpeed(1); }
                AnimationPlayableOutput.Create(graph, "Langkah", actor).SetSourcePlayable(mixer);
                graph.Play();
            }
            // Door links can report a one-frame velocity spike when the agent reconnects.
            speed = Mathf.Min(speed, 4.8f * scale);
            float blend = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.27f * scale, 3.5f * scale, speed));
            float length = Mathf.Lerp(1.04f * walk.length, 3.8f * run.length, blend) * scale;
            float weight = idle ? Mathf.Clamp01(speed / (.85f * scale)) : 1f;
            phase = Mathf.Repeat(phase + Time.deltaTime * speed / Mathf.Max(.1f, length * weight), 1f);
            slow.SetTime(phase * walk.length);
            fast.SetTime(phase * run.length);
            mixer.SetInputWeight(0, weight * (1 - blend));
            mixer.SetInputWeight(1, weight * blend);
            if (idle) mixer.SetInputWeight(2, 1 - weight);
            SchoolFootPlant.Track(actor, speed);
        }

        AnimationClipPlayable Add(AnimationClip clip, int index)
        {
            var node = AnimationClipPlayable.Create(graph, clip);
            node.SetSpeed(0);
            node.SetApplyFootIK(true);
            graph.Connect(node, 0, mixer, index);
            return node;
        }

        internal void Stop()
        {
            if (graph.IsValid()) graph.Destroy();
        }
    }
}
