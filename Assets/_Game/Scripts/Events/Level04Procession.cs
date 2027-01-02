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
        // The way there, back from each mark: between the porch pillar and the wall, then across the open
        // yard towards the library corridor where they met Raka. Straight lines would start inside the library.
        private static readonly Vector2[][] Ways =
        {
            new Vector2[] { new(46.86f,-1.55f), new(46.45f,-6.3f), new(42.6f,-10.2f), new(40.9f,-14.5f) },
            new Vector2[] { new(46.02f,-3.46f), new(45.45f,-6.5f), new(41.9f,-9.6f), new(39.9f,-13.5f) },
            new Vector2[] { new(48.04f,-3.23f), new(47.35f,-6.7f), new(43.5f,-10.2f), new(41.7f,-14.5f) },
            new Vector2[] { new(44.96f,-3.13f), new(45.25f,-6.4f), new(41.3f,-9.3f), new(39.3f,-13f) },
            new Vector2[] { new(47.11f,-4.56f), new(46.5f,-7.3f), new(42.5f,-10.2f), new(40.9f,-14.5f) }
        };
        // 1.43 m/s puts a foot down every .44 s, in time with the footsteps on the Timeline.
        private const float Pace = 1.43f, SlowDown = .6f, Braking = 2.4f;
        // Into the office, back from where each of them stops: clear of Aji's path between the desks. Radit and
        // Raka end up behind the open door leaf, so they go round its tip, between it and the desk.
        private static readonly Vector2[][] Inside =
        {
            null,
            new Vector2[] { new(51.31f,1.38f), new(50.7f,-.6f), new(49.4f,-1.3f), new(48.1f,-1.6f), new(46.02f,-3.46f) },
            new Vector2[] { new(51.26f,-3.95f), new(51.75f,-3f), new(51.78f,-1.85f), new(51.1f,-1.25f), new(49.4f,-1.3f), new(48.5f,-1.9f), new(48.04f,-3.23f) },
            new Vector2[] { new(51.28f,.25f), new(50.5f,-1.05f), new(49.4f,-1.3f), new(47.6f,-1.7f), new(44.96f,-3.13f) },
            new Vector2[] { new(51.25f,-3f), new(51.72f,-2.8f), new(51.78f,-1.85f), new(51.1f,-1.25f), new(49.4f,-1.3f), new(48.2f,-2f), new(47.11f,-4.56f) }
        };
        // One after another through the door, the nearest first.
        private static readonly float[] Queue = { 0, 1f, 0, 1.3f, .2f };
        private readonly RaycastHit[] ground = new RaycastHit[8];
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
                // Ease out over the last steps instead of freezing in mid-stride.
                float distance = remaining > SlowDown ? Pace * (remaining - SlowDown * .5f)
                    : Pace * remaining * remaining / (2 * SlowDown);
                var point = Along(Ways[i], distance, out var heading);
                point.y = Mathf.Lerp(.008f, .105f, Mathf.InverseLerp(-5.64f, -5.26f, point.z));
                Vector3 look = i == 0 ? marks[1] : i == 3 ? marks[1] : marks[0];
                var facing = Quaternion.LookRotation(look - marks[i]);
                float turn = Mathf.SmoothStep(0, 1, (seconds - stop + .22f) / .85f);
                p.Root.SetPositionAndRotation(point, Quaternion.Slerp(Quaternion.LookRotation(heading), facing, turn));
                p.Stride(Pace * Mathf.Clamp01(remaining / SlowDown));
                p.Weight(Mathf.Clamp01(remaining / SlowDown), false);
            }
        }

        // Point on the route, measured back from the mark. Corners are rounded so nobody turns on the spot.
        private static Vector3 Along(Vector2[] way, float distance, out Vector3 heading, float corner = 1.3f)
        {
            Vector2 ahead = Straight(way, Mathf.Max(0, distance - corner)), behind = Straight(way, distance + corner);
            Vector2 point = Vector2.zero;
            float reach = Mathf.Min(corner, distance);
            const int samples = 8;
            for (int i = 0; i <= samples; i++) point += Straight(way, distance + reach * (2f * i / samples - 1f));
            point /= samples + 1;
            heading = new Vector3(ahead.x - behind.x, 0, ahead.y - behind.y);
            return new Vector3(point.x, 0, point.y);
        }

        private static Vector2 Straight(Vector2[] way, float distance)
        {
            for (int i = 1; i < way.Length; i++)
            {
                float length = Vector2.Distance(way[i - 1], way[i]);
                if (distance <= length || i == way.Length - 1)
                    return Vector2.LerpUnclamped(way[i - 1], way[i], distance / length);
                distance -= length;
            }
            return way[0];
        }

        /// <summary>Middle of the walking group, for the camera.</summary>
        internal Vector3 Centre
        {
            get
            {
                Vector3 sum = Vector3.zero;
                foreach (var p in pupils) sum += p.Root.position;
                return sum / pupils.Length;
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
                if (arrivalTime < Queue[i]) continue;
                if (p.Left < 0) p.Left = Length(Inside[i]);
                Along(Inside[i], p.Left, out var heading, .45f);
                heading.Normalize();
                // Slow down for the last steps, and wait rather than walk through somebody.
                float target = p.Left < .01f || Blocked(i, heading) ? 0 : Mathf.Min(Pace, Mathf.Sqrt(2 * Braking * p.Left));
                p.Speed = Mathf.MoveTowards(p.Speed, target, 1.5f * Braking * Time.deltaTime);
                p.Left = Mathf.Max(0, p.Left - p.Speed * Time.deltaTime);
                var point = Along(Inside[i], p.Left, out _, .45f);
                point.y = Mathf.MoveTowards(p.Root.position.y, Floor(point + heading * .1f, p.Root.position.y), 1.1f * Time.deltaTime);
                p.Root.position = point;
                p.Stride(p.Speed);
                p.Weight(Mathf.Clamp01(p.Speed / .8f), false);
                if (p.Left > .25f)
                    p.Root.rotation = Quaternion.RotateTowards(p.Root.rotation, Quaternion.LookRotation(heading), 300 * Time.deltaTime);
                else
                {
                    Vector3 dir = Vector3.ProjectOnPlane(Teacher.position - p.Root.position, Vector3.up);
                    p.Root.rotation = Quaternion.RotateTowards(p.Root.rotation, Quaternion.LookRotation(dir), 200 * Time.deltaTime);
                }
            }
        }

        private bool Blocked(int index, Vector3 heading)
        {
            for (int i = 0; i < pupils.Length; i++)
            {
                if (i == index) continue;
                var gap = Vector3.ProjectOnPlane(pupils[i].Root.position - pupils[index].Root.position, Vector3.up);
                if (gap.magnitude < .75f && Vector3.Dot(gap.normalized, heading) > .6f) return true;
            }
            return false;
        }

        private float Floor(Vector3 point, float height)
        {
            point.y = height + .6f;
            int count = Physics.RaycastNonAlloc(point, Vector3.down, ground, 1.2f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MinValue;
            for (int i = 0; i < count; i++)
                if (!Array.Exists(pupils, p => ground[i].transform.IsChildOf(p.Root))) best = Mathf.Max(best, ground[i].point.y);
            return best > float.MinValue ? best : height;
        }

        private static float Length(Vector2[] way)
        {
            float sum = 0;
            for (int i = 1; i < way.Length; i++) sum += Vector2.Distance(way[i - 1], way[i]);
            return sum;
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
            private readonly CharacterController body;
            private readonly bool bodyEnabled;
            private PlayableGraph graph;
            private AnimationMixerPlayable mixer;
            private readonly float gait;
            private AnimationClipPlayable steps;
            private float talk;
            internal float Left = -1, Speed;

            internal Pupil(Transform root, AnimationClip walk, int index)
            {
                Root = root;
                gait = index == 0 ? 1.1f : index == 3 ? 1.2f : 1.05f; // ground speed of the walk clip on this rig
                body = root.GetComponent<CharacterController>();
                bodyEnabled = body && body.enabled;
                if (body) body.enabled = false;
                // The routes are fixed here, so the agent must not hold on to the position.
                if (root.TryGetComponent<NavMeshAgent>(out var agent)) agent.enabled = false;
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
                    if (input == 1) { steps = motion; steps.SetApplyFootIK(true); }
                    graph.Connect(motion, 0, mixer, input++);
                }
                mixer.SetInputWeight(0, 1);
                graph.Play();
            }

            // Play the walk as fast as the ground passes, otherwise the feet slide.
            internal void Stride(float speed)
            {
                if (graph.IsValid()) steps.SetSpeed(Mathf.Clamp(speed / gait, 0f, 2f));
                BullyingGame.NPC.SchoolFootPlant.Track(Animator, speed);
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

            internal void Restore()
            {
                if (!graph.IsValid()) return;
                graph.Destroy();
                EnableBody();
            }
        }
    }
}
