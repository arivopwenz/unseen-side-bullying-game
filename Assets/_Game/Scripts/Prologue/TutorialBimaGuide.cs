using System.Collections.Generic;
using UnityEngine;
using BullyingGame.Core;
using BullyingGame.Interaction;

namespace BullyingGame.Prologue
{
    /// <summary>
    /// Guides Bima along a smooth grounded path toward Triger-Cutscene (Kelas VIII A)
    /// after Aji finishes talking to him in scene Tutorial.
    /// Drives Bima's existing Animator (Speed/Grounded), waits if Aji falls too far behind,
    /// and automatically opens the classroom SwingDoor when approaching.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class TutorialBimaGuide : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform playerTransform;
        [SerializeField] private Transform destinationTarget;
        [SerializeField] private SwingDoor classroomDoor;
        [SerializeField] private Animator animator;
        [SerializeField] private CharacterController characterController;

        [Header("Route Waypoints (Transform first, then optional World Positions)")]
        [SerializeField] private List<Transform> waypointTransforms = new List<Transform>();
        [SerializeField] private List<Vector3> waypoints = new List<Vector3>();

        [Header("Movement Settings")]
        [SerializeField, Min(0.5f)] private float walkSpeed = 3.2f;
        [SerializeField, Min(1f)] private float turnSpeed = 8f;
        [SerializeField, Min(0.2f)] private float arriveDistance = 0.85f;
        [SerializeField, Min(2f)] private float maxLeadDistance = 9.0f;
        [SerializeField, Min(1f)] private float resumeFollowDistance = 6.5f;
        [SerializeField, Min(1f)] private float doorOpenDistance = 3.5f;

        public bool IsGuiding => _isGuiding;
        public bool HasArrived => _hasArrived;

        private readonly List<Vector3> _route = new List<Vector3>();
        private int _routeIndex;
        private bool _isGuiding;
        private bool _hasArrived;
        private bool _waitingForPlayer;
        private bool _doorOpened;
        private float _verticalVelocity;
        private float _animSpeed;

        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int GroundedHash = Animator.StringToHash("Grounded");

        private void Awake()
        {
            if (characterController == null) characterController = GetComponent<CharacterController>();
            if (animator == null) animator = GetComponent<Animator>();
        }

        /// <summary>
        /// Starts Bima walking from his current position to the Kelas VIII A trigger.
        /// </summary>
        public void StartGuiding()
        {
            _route.Clear();
            if (waypointTransforms != null)
            {
                for (int i = 0; i < waypointTransforms.Count; i++)
                {
                    if (waypointTransforms[i] != null)
                    {
                        _route.Add(waypointTransforms[i].position);
                    }
                }
            }

            if (waypoints != null)
            {
                for (int i = 0; i < waypoints.Count; i++)
                {
                    _route.Add(waypoints[i]);
                }
            }

            if (destinationTarget != null)
            {
                _route.Add(destinationTarget.position);
            }

            if (_route.Count == 0)
            {
                Debug.LogWarning("[TutorialBimaGuide] destinationTarget belum diisi.");
                return;
            }

            _routeIndex = 0;
            _hasArrived = false;
            _waitingForPlayer = false;
            _doorOpened = false;
            _isGuiding = true;
        }

        private void Update()
        {
            ApplyGravityOnly();

            if (!_isGuiding)
            {
                UpdateAnimator(0f);
                return;
            }

            if (GameStateManager.Instance != null && GameStateManager.Instance.CurrentState != GameState.Playing)
            {
                UpdateAnimator(0f);
                return;
            }

            // Open classroom door automatically as Bima gets near it
            if (!_doorOpened && classroomDoor != null)
            {
                Vector3 doorDiff = classroomDoor.InteractionPosition - transform.position;
                doorDiff.y = 0f;
                if (doorDiff.sqrMagnitude <= doorOpenDistance * doorOpenDistance)
                {
                    classroomDoor.Open();
                    _doorOpened = true;
                }
            }

            // If Bima arrived at final target, turn gently toward Aji and wait
            if (_hasArrived)
            {
                FaceTarget(playerTransform != null ? playerTransform.position : transform.position + transform.forward);
                UpdateAnimator(0f);
                return;
            }

            // Wait politely if Aji falls too far behind
            if (playerTransform != null)
            {
                Vector3 toPlayer = playerTransform.position - transform.position;
                toPlayer.y = 0f;
                float playerDist = toPlayer.magnitude;

                if (!_waitingForPlayer && playerDist > maxLeadDistance)
                {
                    _waitingForPlayer = true;
                }
                else if (_waitingForPlayer && playerDist <= resumeFollowDistance)
                {
                    _waitingForPlayer = false;
                }

                if (_waitingForPlayer)
                {
                    FaceTarget(playerTransform.position);
                    UpdateAnimator(0f);
                    return;
                }
            }

            // Move toward current waypoint
            Vector3 targetPos = _route[_routeIndex];
            Vector3 toTarget = targetPos - transform.position;
            toTarget.y = 0f;
            float dist = toTarget.magnitude;

            if (dist <= arriveDistance)
            {
                _routeIndex++;
                if (_routeIndex >= _route.Count)
                {
                    _hasArrived = true;
                    UpdateAnimator(0f);
                    return;
                }
                return;
            }

            Vector3 dir = toTarget / dist;
            FaceDirection(dir);

            float step = Mathf.Min(walkSpeed * Time.deltaTime, dist);
            if (characterController != null && characterController.enabled)
            {
                characterController.Move(dir * step);
            }
            else
            {
                transform.position += dir * step;
            }

            UpdateAnimator(walkSpeed);
        }

        private void ApplyGravityOnly()
        {
            if (characterController == null || !characterController.enabled) return;

            if (characterController.isGrounded && _verticalVelocity < 0f)
            {
                _verticalVelocity = -2f;
            }
            else
            {
                _verticalVelocity += Physics.gravity.y * Time.deltaTime;
            }

            characterController.Move(Vector3.up * (_verticalVelocity * Time.deltaTime));
        }

        private void FaceTarget(Vector3 worldPos)
        {
            Vector3 dir = worldPos - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.001f)
            {
                FaceDirection(dir.normalized);
            }
        }

        private void FaceDirection(Vector3 dir)
        {
            Quaternion targetRot = Quaternion.LookRotation(dir, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * turnSpeed);
        }

        private void UpdateAnimator(float targetSpeed)
        {
            if (animator == null) return;

            _animSpeed = Mathf.MoveTowards(_animSpeed, targetSpeed, Time.deltaTime * 10f);
            animator.SetFloat(SpeedHash, _animSpeed);
            BullyingGame.NPC.SchoolFootPlant.Track(animator, _animSpeed);
            animator.SetBool(GroundedHash, characterController == null || characterController.isGrounded);
        }
    }
}
