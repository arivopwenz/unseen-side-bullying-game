using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace BullyingGame.Interaction
{
    /// <summary>Stirs the combined leaf mesh near moving feet without individual physics bodies.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class FootstepLeaves : MonoBehaviour
    {
        // FallenLeaves uses five rows of three vertices and a four-vertex stem per leaf.
        public const int Stride = 19;
        private const int Midrib = 7;
        private const float SampleInterval = 0.08f;

        [SerializeField, Min(0.1f)] private float radius = 0.95f;
        [SerializeField, Min(0.1f)] private float lift = 0.6f;

        private struct Leaf
        {
            public Vector3 origin, start, end;
            public float age, duration, height, yaw, turn;
        }

        private readonly Collider[] hits = new Collider[128];
        private Dictionary<Transform, Vector3> previous = new Dictionary<Transform, Vector3>();
        private Dictionary<Transform, Vector3> current = new Dictionary<Transform, Vector3>();
        private Mesh mesh;
        private Vector3[] rest, vertices, restNormals, normals;
        private Leaf[] leaves;
        private Bounds patch;
        private float elapsed;
        private bool animating;

        private void Awake()
        {
            var filter = GetComponent<MeshFilter>();
            if (!filter.sharedMesh || !filter.sharedMesh.isReadable || filter.sharedMesh.vertexCount % Stride != 0)
            {
                enabled = false;
                return;
            }

            mesh = filter.mesh;
            mesh.MarkDynamic();
            patch = mesh.bounds;
            // The resting bounds are only a few centimetres high. Keep airborne leaves in view.
            var flight = patch;
            flight.Expand(new Vector3(2f, 2f * (lift + .3f), 2f));
            mesh.bounds = flight;
            elapsed = (Mathf.Abs(patch.center.x + transform.position.x) % 1f) * SampleInterval;
            rest = mesh.vertices;
            vertices = mesh.vertices;
            restNormals = mesh.normals;
            normals = mesh.normals;
            leaves = new Leaf[rest.Length / Stride];
            for (int i = 0; i < leaves.Length; i++)
            {
                Vector3 center = rest[i * Stride + Midrib];
                leaves[i] = new Leaf { origin = center, end = center };
            }
        }

        private void OnDestroy()
        {
            if (mesh) Destroy(mesh);
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            elapsed += dt;
            if (elapsed >= SampleInterval)
            {
                SampleSteps();
                elapsed = 0f;
            }

            if (!animating) return;
            animating = false;
            for (int i = 0; i < leaves.Length; i++)
            {
                ref Leaf leaf = ref leaves[i];
                if (leaf.age >= leaf.duration) continue;
                leaf.age += dt;
                float t = Mathf.Clamp01(leaf.age / leaf.duration);
                float arc = 4f * t * (1f - t);
                float flutter = Mathf.Sin(t * 12f + i) * arc;
                Vector3 center = Vector3.Lerp(leaf.start, leaf.end, t * (2f - t));
                center.y += arc * leaf.height;
                center.x += flutter * 0.075f;
                Quaternion spin = Quaternion.Euler(42f * flutter, leaf.yaw + t * leaf.turn, 56f * arc);
                for (int v = i * Stride; v < (i + 1) * Stride; v++)
                {
                    vertices[v] = center + spin * (rest[v] - leaf.origin);
                    normals[v] = spin * restNormals[v];
                }
                if (t < 1f) animating = true;
                else leaf.yaw = (leaf.yaw + leaf.turn) % 360f;
            }

            mesh.SetVertices(vertices, 0, vertices.Length, UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);
            mesh.SetNormals(normals);
        }

        private void SampleSteps()
        {
            Vector3 extent = patch.extents + Vector3.one * (radius + 0.65f);
            extent.y = 0.24f;
            int count = Physics.OverlapBoxNonAlloc(transform.TransformPoint(patch.center + Vector3.up * 0.36f),
                Vector3.Scale(extent, transform.lossyScale), hits, transform.rotation, ~0, QueryTriggerInteraction.Collide);
            current.Clear();
            for (int i = 0; i < count; i++)
            {
                Collider hit = hits[i];
                Transform actor;
                if (hit is CharacterController) actor = hit.transform;
                else if (hit.TryGetComponent(out NavMeshAgent agent)) actor = agent.transform;
                else if (hit.TryGetComponent(out Animator animator) && animator.isHuman) actor = animator.transform;
                else continue;

                Vector3 foot = transform.InverseTransformPoint(actor.position);
                if (Mathf.Abs(foot.y) > 0.4f || current.ContainsKey(actor)) continue;
                current.Add(actor, foot);
                if (!previous.TryGetValue(actor, out Vector3 last)) continue;
                Vector3 step = foot - last;
                step.y = 0f;
                float speed = step.magnitude / elapsed;
                if (speed > 0.1f && speed < 14f) Stir(last, step, speed);
            }
            (previous, current) = (current, previous);
        }

        private void Stir(Vector3 last, Vector3 step, float speed)
        {
            for (int i = 0; i < leaves.Length; i++)
            {
                ref Leaf leaf = ref leaves[i];
                if (leaf.age < leaf.duration) continue;
                Vector3 away = leaf.end - last;
                away.y = 0f;
                away -= step * Mathf.Clamp01(Vector3.Dot(away, step) / step.sqrMagnitude);
                if (away.sqrMagnitude > radius * radius) continue;

                float force = Mathf.Lerp(0.55f, 1f, speed / 5f) * (1f - 0.45f * away.magnitude / radius);
                // A small crosswind separates leaves caught directly under the same stride.
                Vector3 side = new Vector3(step.z, 0, -step.x).normalized;
                Vector3 push = (away.normalized + 0.55f * step.normalized + side * (.34f * Mathf.Sin(i * 2.4f))) * force;
                leaf.start = leaf.end;
                leaf.end = leaf.origin + Vector3.ClampMagnitude(leaf.start + push - leaf.origin, 0.65f);
                leaf.height = lift * force * (0.88f + 0.13f * (i % 5));
                leaf.duration = 0.58f + 0.045f * (i % 7) + 0.18f * force;
                leaf.turn = (i % 2 == 0 ? 1 : -1) * (95f + 27f * (i % 6));
                leaf.age = 0f;
                animating = true;
            }
        }
    }
}
