using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace BullyingGame.Campaign
{
    // The school remains explorable. Only the two participants turn and play gestures.
    public sealed class EpiloguePerformance : MonoBehaviour
    {
        [SerializeField] private CinemachineCamera conversation;
        [SerializeField] private AnimationClip idle, explain, respond, greet;
        private CampaignChapterDirector director;
        private Transform player, partner;
        private readonly Dictionary<string, Transform> cast = new();
        private readonly Dictionary<Transform, Pose> poses = new();
        private readonly Dictionary<Transform, UnityEngine.Pose> home = new();
        private Transform speaker, exhibitCamera;
        private Renderer exhibit;
        private float elapsed;

        private sealed class Pose
        {
            internal Animator actor;
            internal PlayableGraph graph;
            internal AnimationMixerPlayable mixer;
            internal AnimationClipPlayable gesture;
            internal float weight;
            internal bool rootMotion;
            internal Quaternion facing;
        }

        private void Awake()
        {
            director = GetComponent<CampaignChapterDirector>();
            player = director.Player.transform;
            foreach (Transform actor in transform.Find("Characters")) cast[actor.name] = actor;
            var artwork = transform.Find("Properti misi/Karya Sikka");
            if (artwork) exhibit = artwork.GetComponent<Renderer>();
        }

        internal Transform NearestFriend()
        {
            float limit = 2.65f * 2.65f;
            Transform nearest = null;
            foreach (var actor in cast.Values)
            {
                float distance = (player.position - actor.position).sqrMagnitude;
                if (!actor.gameObject.activeInHierarchy || distance >= limit) continue;
                if (Physics.Linecast(player.position + Vector3.up, actor.position + Vector3.up, out var hit,
                        ~0, QueryTriggerInteraction.Ignore) && !hit.transform.IsChildOf(actor) &&
                        !hit.transform.IsChildOf(player)) continue;
                nearest = actor;
                limit = distance;
            }
            return nearest;
        }

        // Gather the participants at their authored marks during the cut to dialogue.
        private void Gather(string firstSpeaker)
        {
            string location = director.Step?.id switch
            {
                "L05-Q02-station-c" => "Kantin",
                "L05-Q03" or "L05-Q06" => "Kelas",
                "L05-Q05" when firstSpeaker == "Laura" => "Pameran",
                _ => null
            };
            if (location == null) return;
            var marks = transform.Find("Pertemuan/" + location);
            if (!marks) return;
            exhibitCamera = marks.Find("Kamera karya");
            foreach (Transform mark in marks)
            {
                if (!cast.TryGetValue(mark.name, out var actor)) continue;
                var direction = Vector3.ProjectOnPlane(player.position - mark.position, Vector3.up);
                if (direction.sqrMagnitude < .85f * .85f) continue;
                home.Add(actor, new UnityEngine.Pose(actor.position, actor.rotation));
                actor.SetPositionAndRotation(mark.position, Quaternion.LookRotation(direction));
            }
        }

        internal void Speak(string name)
        {
            if (string.IsNullOrEmpty(name)) return;
            if (poses.Count == 0 && home.Count == 0) Gather(name);
            bool self = name.StartsWith("Aji");
            if (!self && !cast.TryGetValue(name, out partner)) partner = null;
            if (!partner && director.Step != null) cast.TryGetValue(director.Step.actor, out partner);
            if (!partner) partner = NearestFriend();
            if (!partner) return;
            elapsed = 0;
            speaker = self ? player : partner;
            Prepare(player, explain);
            Prepare(partner, name == "Vivi" && director.Step?.id == "L05-Q02-materials" ? greet :
                name is "Bu Ratna" or "Pak Damar" ? explain : respond);
            Frame(speaker, self ? partner : player);
        }

        private void Prepare(Transform root, AnimationClip clip)
        {
            if (poses.TryGetValue(root, out var current))
            {
                if (root == speaker && current.gesture.IsValid()) current.gesture.SetTime(0);
                return;
            }
            var pose = new Pose { actor = root.GetComponentInChildren<Animator>(), facing = root.rotation };
            poses.Add(root, pose);
            if (!pose.actor || !pose.actor.isHuman) return;
            pose.rootMotion = pose.actor.applyRootMotion;
            pose.actor.applyRootMotion = false;
            var graph = pose.graph = PlayableGraph.Create("Epilog " + root.name);
            var output = AnimationPlayableOutput.Create(graph, "Percakapan", pose.actor);
            var mixer = pose.mixer = AnimationMixerPlayable.Create(graph, 2);
            var rest = AnimationClipPlayable.Create(graph, idle);
            rest.SetTime(poses.Count * .55);
            pose.gesture = AnimationClipPlayable.Create(graph, clip);
            graph.Connect(rest, 0, mixer, 0);
            graph.Connect(pose.gesture, 0, mixer, 1);
            mixer.SetInputWeight(0, 1);
            output.SetSourcePlayable(mixer);
            graph.Play();
        }

        private void Frame(Transform focus, Transform listener)
        {
            if (exhibitCamera && focus.name == "Laura")
            {
                Vector3 sight = Vector3.ProjectOnPlane(focus.position - exhibitCamera.position, Vector3.up);
                if (!Blocks(player, focus, -sight.normalized, sight.magnitude))
                {
                    conversation.transform.SetPositionAndRotation(exhibitCamera.position, exhibitCamera.rotation);
                    conversation.gameObject.SetActive(true);
                    return;
                }
            }
            Vector3 toward = Vector3.ProjectOnPlane(listener.position - focus.position, Vector3.up);
            if (toward.sqrMagnitude < .01f) toward = focus.forward;
            toward.Normalize();
            float height = focus.name.StartsWith("Pak ") || focus.name.StartsWith("Bu ") ? 1.49f : 1.22f;
            Vector3 look = focus.position + Vector3.up * height;
            Vector3 best = look + toward;
            float bestScore = -1;
            foreach (float angle in new[] { 35f, -35f, 63f, -63f, 90f, -90f, 0f })
            {
                Vector3 dir = Quaternion.Euler(0, angle, 0) * toward;
                float distance = Physics.SphereCast(look, .12f, dir, out var hit, 2.48f,
                    ~0, QueryTriggerInteraction.Ignore) ? Mathf.Max(.4f, hit.distance - .1f) : 2.48f;
                var point = look + dir * distance;
                float score = distance - Mathf.Abs(angle) * .002f;
                foreach (var entry in cast.Values)
                    if (entry != focus && Blocks(entry, focus, dir, distance)) score -= 2;
                if (player != focus && Blocks(player, focus, dir, distance)) score -= 2;
                if (HiddenByExhibit(point, look)) score -= 2;
                if (score <= bestScore) continue;
                bestScore = score;
                best = point;
            }
            best.y += .25f;
            conversation.transform.SetPositionAndRotation(best, Quaternion.LookRotation(look - best));
            conversation.gameObject.SetActive(true);
        }

        // The artwork has no collider, so the camera sweep cannot see it.
        private bool HiddenByExhibit(Vector3 point, Vector3 look)
        {
            if (!exhibit || !exhibit.gameObject.activeInHierarchy) return false;
            var board = exhibit.bounds;
            if (board.SqrDistance(point) < .8f * .8f) return true;
            board.Expand(.35f);
            return board.IntersectRay(new Ray(point, look - point), out float hit) && hit < Vector3.Distance(point, look);
        }

        private static bool Blocks(Transform actor, Transform focus, Vector3 dir, float distance)
        {
            Vector3 delta = Vector3.ProjectOnPlane(actor.position - focus.position, Vector3.up);
            float along = Vector3.Dot(delta, dir);
            return along > 0 && along < distance + .35f && (delta - dir * along).sqrMagnitude < .35f;
        }

        private void Update()
        {
            if (!speaker) return;
            elapsed += Time.deltaTime;
            foreach (var pair in poses)
            {
                Transform root = pair.Key;
                var pose = pair.Value;
                bool engaged = root == player || root == partner;
                var dir = Vector3.ProjectOnPlane((root == player ? partner : player).position - root.position, Vector3.up);
                var target = engaged && dir.sqrMagnitude > .01f ? Quaternion.LookRotation(dir) : pose.facing;
                if (!pose.actor && root == speaker && elapsed < 1.1f)
                    target *= Quaternion.Euler(3.5f * Mathf.Sin(elapsed * Mathf.PI / 1.1f), 0, 0);
                root.rotation = Quaternion.RotateTowards(root.rotation, target, Time.deltaTime * 285);
                if (!pose.graph.IsValid()) continue;
                bool talking = root == speaker && elapsed < pose.gesture.GetAnimationClip().length - .18f;
                pose.weight = Mathf.MoveTowards(pose.weight, talking ? 1 : 0, Time.deltaTime * 5);
                pose.mixer.SetInputWeight(0, 1 - pose.weight);
                pose.mixer.SetInputWeight(1, pose.weight);
            }
        }

        internal void EndTalk()
        {
            foreach (var pair in poses)
            {
                var pose = pair.Value;
                if (pose.graph.IsValid()) pose.graph.Destroy();
                if (pose.actor && pose.actor.isHuman) pose.actor.applyRootMotion = pose.rootMotion;
                if (pair.Key && !pose.actor) pair.Key.rotation = pose.facing;
            }
            poses.Clear();
            foreach (var pair in home)
                if (pair.Key) pair.Key.SetPositionAndRotation(pair.Value.position, pair.Value.rotation);
            home.Clear();
            if (conversation) conversation.gameObject.SetActive(false);
            speaker = partner = exhibitCamera = null;
        }

        private void OnDisable() => EndTalk();
    }
}
