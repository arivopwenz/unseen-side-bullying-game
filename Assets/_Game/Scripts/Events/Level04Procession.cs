using System;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Animations;
using UnityEngine.Playables;
using BullyingGame.Player;

namespace BullyingGame.Events
{
    // Coordinates are on the covered walkway outside the staff room in Level04_PanggilanBK.
    internal sealed class Level04Procession
    {
        private readonly Pupil[] pupils;
        private readonly PlayerMovement movement;
        private readonly Vector3[] marks =
        {
            new(46.86f,.105f,-1.55f), new(46.02f,.105f,-3.46f), new(48.04f,.105f,-3.23f),
            new(44.96f,.105f,-3.13f), new(47.11f,.105f,-4.56f)
        };
        // Stop just inside the entrance, clear of Aji's path between the desks.
        private readonly Vector3[] waiting =
        {
            default, new(51.31f,.28f,1.38f), new(51.26f,.28f,-3.73f),
            new(51.28f,.28f,.25f), new(51.2f,.28f,-2.62f)
        };
        private bool entering;
        private float arrivalTime;
        internal Transform Aji => pupils[0].Root;
        internal Animator AjiAnimator => pupils[0].Animator;
        internal Transform Teacher { get; }
        internal Transform Speaker(string name) => name switch
        {
            "Bima" => pupils[1].Root, "Radit" => pupils[2].Root, "Fatimah" => pupils[3].Root,
            "Raka" => pupils[4].Root, "Bu Ratna" => Teacher, _ => Aji
        };

        internal Level04Procession(Transform[] group, Transform raka)
        {
            Teacher = group[4];
            movement = group[0].GetComponent<PlayerMovement>();
            movement.enabled = false;
            var walk = Array.Find(group[0].GetComponentInChildren<Animator>().runtimeAnimatorController.animationClips,
                c => c.name == "Walking");
            pupils = new Pupil[5];
            for (int i = 0; i < pupils.Length; i++)
                pupils[i] = new Pupil(i == 4 ? raka : group[i], walk, i);
            Approach(0);
        }

        internal void Approach(float seconds)
        {
            for (int i = 0; i < pupils.Length; i++)
            {
                var p = pupils[i];
                float stop = i == 1 ? 5.2f : 5.85f + i * .13f;
                float remaining = Mathf.Max(0, stop - seconds);
                var point = marks[i] - Vector3.forward * (remaining * 1.28f);
                point.y = Mathf.Lerp(.008f, .105f, Mathf.InverseLerp(-5.64f, -5.26f, point.z));
                Vector3 look = i == 0 ? marks[1] : i == 3 ? marks[1] : marks[0];
                var facing = Quaternion.LookRotation(look - marks[i]);
                float turn = Mathf.SmoothStep(0, 1, (seconds - stop + .22f) / .85f);
                p.Root.SetPositionAndRotation(point, Quaternion.Slerp(Quaternion.identity, facing, turn));
                p.Weight(Mathf.Clamp01(remaining * 2.4f), false);
            }
        }

        internal void Converse(string speaker, bool holdingPhone)
        {
            var target = Speaker(speaker);
            for (int i = 0; i < pupils.Length; i++)
            {
                var p = pupils[i];
                bool talking = target == p.Root;
                p.Weight(0, talking && !(i == 0 && holdingPhone));
                var look = talking ? (i == 0 ? marks[1] : marks[0]) : target.position;
                if (i == 0 && speaker == "Radit") look = marks[2];
                if (i == 0 && holdingPhone && talking) look = (marks[1] + marks[2]) * .5f;
                Vector3 direction = Vector3.ProjectOnPlane(look - p.Root.position, Vector3.up);
                if (direction.sqrMagnitude > .1f)
                    p.Root.rotation = Quaternion.RotateTowards(p.Root.rotation, Quaternion.LookRotation(direction), 130 * Time.deltaTime);
            }
        }

        internal void FaceDoor(float t)
        {
            foreach (var p in pupils)
            {
                p.Weight(0, false);
                var toDoor = new Vector3(49.46f, .105f, -1.43f) - p.Root.position;
                p.Root.rotation = Quaternion.Slerp(p.Root.rotation, Quaternion.LookRotation(toDoor), t);
            }
        }

        internal void GiveControl()
        {
            FaceDoor(1);
            pupils[0].Restore();
            movement.enabled = true;
            for (int i = 1; i < pupils.Length; i++) pupils[i].EnableBody();
        }

        internal void FollowInside()
        {
            if (!entering && Aji.position.x > 50f && Aji.position.z > -5 && Aji.position.z < 5) entering = true;
            if (!entering) return;
            arrivalTime += Time.deltaTime;
            for (int i = 1; i < pupils.Length; i++)
            {
                var p = pupils[i];
                if (arrivalTime < (i - 1) * .45f) continue;
                if (!p.Agent.enabled) p.StartWalking(waiting[i]);
                if (!p.Agent.isOnNavMesh) continue;
                bool arrived = !p.Agent.pathPending && p.Agent.remainingDistance < .35f;
                p.Weight(arrived ? 0 : Mathf.Clamp01(p.Agent.velocity.magnitude / 1.5f), false);
                if (arrived)
                {
                    Vector3 dir = Vector3.ProjectOnPlane(Teacher.position - p.Root.position, Vector3.up);
                    p.Root.rotation = Quaternion.RotateTowards(p.Root.rotation, Quaternion.LookRotation(dir), 200 * Time.deltaTime);
                }
            }
        }

        internal void Restore()
        {
            foreach (var p in pupils) p.Restore();
            if (movement) movement.enabled = true;
        }

        // The three school NPC controllers only have idle/talking states. Mix in Aji's
        // humanoid walk for the approach without changing their shared controllers.
        private sealed class Pupil
        {
            internal readonly Transform Root;
            internal readonly Animator Animator;
            internal readonly NavMeshAgent Agent;
            private readonly CharacterController body;
            private readonly bool bodyEnabled;
            private readonly float speed, stopping;
            private readonly int priority;
            private PlayableGraph graph;
            private AnimationMixerPlayable mixer;
            private float talk;

            internal Pupil(Transform root, AnimationClip walk, int index)
            {
                Root = root;
                body = root.GetComponent<CharacterController>();
                bodyEnabled = body && body.enabled;
                if (body) body.enabled = false;
                Agent = root.GetComponent<NavMeshAgent>();
                if (Agent)
                {
                    speed = Agent.speed;
                    stopping = Agent.stoppingDistance;
                    priority = Agent.avoidancePriority;
                    Agent.enabled = false;
                }
                Animator = root.GetComponentInChildren<Animator>();
                var clips = Animator.runtimeAnimatorController.animationClips;
                var idle = Array.Find(clips, c => c.name.Contains("Idle")) ?? clips[0];
                var speech = Array.Find(clips, c => c.name.Contains("Talking")) ?? idle;
                graph = PlayableGraph.Create("CH4 - " + root.name);
                mixer = AnimationMixerPlayable.Create(graph, 3);
                var output = AnimationPlayableOutput.Create(graph, "Gerak", Animator);
                output.SetSourcePlayable(mixer);
                int input = 0;
                foreach (var clip in new[] { idle, walk ?? idle, speech })
                {
                    var motion = AnimationClipPlayable.Create(graph, clip);
                    motion.SetTime(index * .17f);
                    graph.Connect(motion, 0, mixer, input++);
                }
                mixer.SetInputWeight(0, 1);
                graph.Play();
            }

            internal void Weight(float walk, bool speaking)
            {
                if (!graph.IsValid()) return;
                talk = Mathf.MoveTowards(talk, speaking ? 1 : 0, 5 * Time.deltaTime);
                mixer.SetInputWeight(0, (1 - walk) * (1 - talk));
                mixer.SetInputWeight(1, walk);
                mixer.SetInputWeight(2, (1 - walk) * talk);
            }

            internal void EnableBody()
            {
                if (body) body.enabled = bodyEnabled;
            }

            internal void StartWalking(Vector3 point)
            {
                Agent.speed = 2.05f;
                Agent.stoppingDistance = .15f;
                Agent.avoidancePriority = 40;
                Agent.enabled = true;
                if (Agent.isOnNavMesh) Agent.SetDestination(point);
            }

            internal void Restore()
            {
                if (!graph.IsValid()) return;
                graph.Destroy();
                if (Agent)
                {
                    Agent.enabled = false;
                    Agent.speed = speed;
                    Agent.stoppingDistance = stopping;
                    Agent.avoidancePriority = priority;
                }
                EnableBody();
            }
        }
    }
}
