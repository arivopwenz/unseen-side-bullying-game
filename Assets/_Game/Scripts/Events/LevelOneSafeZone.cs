using UnityEngine;

namespace BullyingGame.LevelOne
{
    [RequireComponent(typeof(BoxCollider))]
    public sealed class LevelOneSafeZone : MonoBehaviour
    {
        [SerializeField] private LevelOneDayTwoFlow dayTwoFlow;
        [SerializeField] private Color gizmoColor = new Color(0.2f, 0.9f, 0.45f, 0.35f);

        private BoxCollider triggerCollider;

        private void Awake()
        {
            triggerCollider = GetComponent<BoxCollider>();
            if (triggerCollider != null)
            {
                triggerCollider.isTrigger = true;
            }
        }

        private bool IsPlayerCollider(Collider other)
        {
            if (other == null) return false;
            var flow = ResolveFlow();
            if (flow == null || flow.PlayerTransform == null) return false;
            Transform playerRoot = flow.PlayerTransform;
            return other.transform == playerRoot || other.transform.IsChildOf(playerRoot);
        }

        private LevelOneDayTwoFlow ResolveFlow()
        {
            if (dayTwoFlow == null)
            {
                dayTwoFlow = FindFirstObjectByType<LevelOneDayTwoFlow>();
            }
            return dayTwoFlow;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!IsPlayerCollider(other)) return;
            ResolveFlow()?.SetPlayerInSafeZone(this, true);
        }

        private void OnTriggerStay(Collider other)
        {
            if (!IsPlayerCollider(other)) return;
            ResolveFlow()?.SetPlayerInSafeZone(this, true);
        }

        private void OnTriggerExit(Collider other)
        {
            if (!IsPlayerCollider(other)) return;
            ResolveFlow()?.SetPlayerInSafeZone(this, false);
        }

        private void OnDisable()
        {
            if (dayTwoFlow != null)
            {
                dayTwoFlow.SetPlayerInSafeZone(this, false);
            }
        }

        private void OnDrawGizmos()
        {
            var box = GetComponent<BoxCollider>();
            if (box == null) return;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = gizmoColor;
            Gizmos.DrawCube(box.center, box.size);
            Gizmos.color = new Color(gizmoColor.r, gizmoColor.g, gizmoColor.b, 0.9f);
            Gizmos.DrawWireCube(box.center, box.size);
        }
    }
}
