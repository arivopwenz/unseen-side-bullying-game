using UnityEngine;

namespace BullyingGame.Player
{
    // Entrance_Refresh is the same local origin in the campaign and the shifted tutorial campus.
    [DisallowMultipleComponent]
    public sealed class SchoolPerimeter : MonoBehaviour
    {
        [Tooltip("Local X and Z limits, in metres. The front edge follows the far side of the opposite sidewalk.")]
        [SerializeField] private Rect limits = Rect.MinMaxRect(-75.8f, -73.5f, 76f, 49f);
        [SerializeField] private Vector3 gate = new(0, .22f, -49.2f);

        internal bool LimitStep(CharacterController body, ref Vector3 step)
        {
            var p = transform.InverseTransformPoint(body.transform.position);
            float r = body.radius;
            float minX = limits.xMin + r, maxX = limits.xMax - r;
            float minZ = limits.yMin + r, maxZ = limits.yMax - r;

            // A pre-boundary checkpoint may be beyond the end of the map.
            if (p.x < minX - .5f || p.x > maxX + .5f || p.z < minZ - .5f || p.z > maxZ + .5f)
            {
                body.enabled = false;
                body.transform.position = transform.TransformPoint(gate);
                body.enabled = true;
                step = Vector3.zero;
                return true;
            }

            // Limit each axis independently so a diagonal input slides along the edge.
            var delta = transform.InverseTransformDirection(step);
            var target = p + delta;
            if (target.x >= minX && target.x <= maxX && target.z >= minZ && target.z <= maxZ)
                return false;
            delta.x = Mathf.Clamp(target.x, minX, maxX) - p.x;
            delta.z = Mathf.Clamp(target.z, minZ, maxZ) - p.z;
            step = transform.TransformDirection(delta);
            return true;
        }

        private void OnDrawGizmosSelected()
        {
            var previous = Gizmos.matrix;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(new Vector3(limits.center.x, 1, limits.center.y),
                new Vector3(limits.width, 2, limits.height));
            Gizmos.DrawWireSphere(gate, .32f);
            Gizmos.matrix = previous;
        }
    }
}
