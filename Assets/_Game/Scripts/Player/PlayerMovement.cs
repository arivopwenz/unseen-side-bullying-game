using UnityEngine;

namespace BullyingGame.Player
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerMovement : MonoBehaviour
    {
        public event System.Action Jumped;

        [Header("Movement")]
        [SerializeField] private float moveSpeed = 4f;
        [SerializeField] private float sprintSpeed = 6f;

        [Header("Rotation")]
        [SerializeField] private float rotationSpeed = 12f;
        [SerializeField] private Transform cameraTransform;

        [Header("Gravity")]
        [SerializeField] private float gravity = -20f;

        private CharacterController characterController;
        private SchoolPerimeter perimeter;
        private readonly Collider[] nearbyColliders = new Collider[16];
        private Vector2 moveInput;
        private bool isSprinting;
        internal bool IsSprinting => isSprinting;

        [Header("Animation")]
        [SerializeField] private string speedParameterName = "Speed";
        [SerializeField] private float animationDampTime = 0.12f;
        [SerializeField] private bool animateActualMovement;

        private Animator animator;
        internal Animator MovementAnimator => animator;
        private float verticalVelocity;

        [Header("Jump")]
        [SerializeField] private float jumpForce = 8f;
        [SerializeField] private string jumpTriggerName = "Jump";
        [SerializeField] private string groundedBoolName = "Grounded";

        private bool hasSpeedParam;
        private bool hasJumpTriggerParam;
        private bool hasGroundedParam;

        private bool jumpRequested;
        private Coroutine landing;

        internal bool IsGrounded => characterController == null || !characterController.enabled || characterController.isGrounded;

        private void Awake()
        {
            characterController = GetComponent<CharacterController>();
            animator = GetComponent<Animator>();
            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }
            CacheAnimatorParams();
        }

        private void OnDisable()
        {
            // When movement is disabled (dialogue, cinematic, pause), zero the
            // locomotion Speed immediately; otherwise the blend tree keeps
            // looping with the last damped Speed value.
            if (animator != null && hasSpeedParam)
            {
                animator.SetFloat(speedParameterName, 0f);
            }

            moveInput = Vector2.zero;
            isSprinting = false;
            jumpRequested = false;

            // A dialogue or cutscene can take control mid-jump. Without this the
            // player would hang in the air until movement is enabled again.
            if (!IsGrounded && gameObject.activeInHierarchy && gameObject.scene.isLoaded)
                landing = StartCoroutine(Land());
        }

        private void OnEnable()
        {
            if (landing != null) StopCoroutine(landing);
            landing = null;
        }

        private System.Collections.IEnumerator Land()
        {
            Vector3 expected = transform.position;
            for (float time = 0f; time < 3f && !IsGrounded; time += Time.deltaTime)
            {
                if (Time.deltaTime <= 0f) { yield return null; continue; }      // paused: keep the jump as it is
                // Another script has started placing the player: leave it in charge.
                if ((transform.position - expected).sqrMagnitude > .0025f) break;
                verticalVelocity = Mathf.Min(verticalVelocity, 0f) + gravity * Time.deltaTime;
                characterController.Move(Vector3.up * (verticalVelocity * Time.deltaTime));
                expected = transform.position;
                yield return null;
            }
            verticalVelocity = -2f;
            if (animator != null && hasGroundedParam) animator.SetBool(groundedBoolName, true);
            landing = null;
        }


        private void Start()
        {
            FindCamera();
            foreach (var area in FindObjectsByType<SchoolPerimeter>(FindObjectsSortMode.None))
            {
                if (area.gameObject.scene != gameObject.scene) continue;
                perimeter = area;
                break;
            }
        }

        private void FindCamera()
        {
            if (cameraTransform != null) return;

            if (UnityEngine.Camera.main != null)
            {
                cameraTransform = UnityEngine.Camera.main.transform;
            }
            else
            {
                var cam = FindAnyObjectByType<UnityEngine.Camera>();
                if (cam != null)
                {
                    cameraTransform = cam.transform;
                }
            }
        }

        public void SetMoveInput(Vector2 input)
        {
            moveInput = Vector2.ClampMagnitude(input, 1f);
        }

        public void SetSprintInput(bool sprinting)
        {
            isSprinting = sprinting;
        }

        public void RequestJump()
        {
            jumpRequested = true;
        }


        private void Update()
        {
            Move(Time.deltaTime);
        }

        private void Move(float deltaTime)
        {
            Vector3 movement = CalculateCameraRelativeDirection(moveInput);
            float speed = isSprinting ? sprintSpeed : moveSpeed;
            Vector3 horizontalStep = movement * (speed * deltaTime);
            bool canMove = characterController != null && characterController.enabled;
            bool overCharacter = canMove && KeepOffCharacters(ref horizontalStep, deltaTime);
            bool limited = canMove && perimeter && perimeter.isActiveAndEnabled &&
                perimeter.LimitStep(characterController, ref horizontalStep);
            bool isGrounded = canMove && !overCharacter && characterController.isGrounded;

            HandleJump(isGrounded);

            if (isGrounded && verticalVelocity < 0f)
            {
                verticalVelocity = -2f;
            }

            verticalVelocity += gravity * deltaTime;

            if (canMove)
            {
                characterController.Move(horizontalStep + Vector3.up * (verticalVelocity * deltaTime));
            }

            if (animator != null && hasGroundedParam)
            {
                animator.SetBool(groundedBoolName, canMove && !overCharacter && characterController.isGrounded);
            }

            UpdateAnimation((animateActualMovement || limited) && canMove ? characterController.velocity : movement * speed);
            if (canMove && !overCharacter && characterController.isGrounded)
                BullyingGame.NPC.SchoolFootPlant.Track(animator,
                    Vector3.ProjectOnPlane(characterController.velocity, Vector3.up).magnitude);
            RotateTowardsMovement(movement);
        }

        // Keep the sides of character capsules vertical at head height. Otherwise
        // the controller can step up the rounded cap and treat it as ground.
        private bool KeepOffCharacters(ref Vector3 step, float deltaTime)
        {
            Bounds body = characterController.bounds;
            Vector3 feet = body.center - Vector3.up * body.extents.y;
            float radius = body.extents.x + characterController.skinWidth + Physics.defaultContactOffset;
            float reach = characterController.stepOffset + radius;
            // Controller shapes can be smaller in overlap queries than in Move.
            // Gather a wider set, then use the full bounds for separation.
            int count = Physics.OverlapCapsuleNonAlloc(feet, feet - Vector3.up * reach,
                2f * radius + step.magnitude, nearbyColliders, Physics.AllLayers, QueryTriggerInteraction.Ignore);

            bool overCharacter = false;
            for (int i = 0; i < count; i++)
            {
                Collider other = nearbyColliders[i];
                if (other == characterController || other is not (CharacterController or CapsuleCollider)) continue;
                if (other.transform.IsChildOf(transform)) continue;

                Bounds obstacle = other.bounds;
                if (feet.y + body.extents.x < obstacle.center.y || feet.y > obstacle.max.y + reach) continue;
                // Scenery such as tree trunks also uses capsule colliders.
                if (other is CapsuleCollider && other.GetComponentInChildren<Animator>(true) == null) continue;

                Vector3 offset = feet - obstacle.center;
                offset.y = 0f;
                float distance = offset.magnitude;
                float otherSkin = other is CharacterController controller ? controller.skinWidth : 0f;
                float separation = radius + obstacle.extents.x + otherSkin - distance;
                Vector3 outward = distance > 0.001f ? offset / distance : -transform.forward;

                // Preserve tangential movement. If a moving NPC gets underneath
                // the player, slide off even with no input or input toward the NPC.
                float minStep = Mathf.Min(separation, moveSpeed * deltaTime);
                step += outward * Mathf.Max(0f, minStep - Vector3.Dot(step, outward));
                overCharacter |= separation > 0.001f;
            }

            return overCharacter;
        }

        private void UpdateAnimation(Vector3 velocity)
        {
            if (animator == null || !hasSpeedParam)
            {
                return;
            }

            float horizontalSpeed = new Vector3(velocity.x, 0f, velocity.z).magnitude;
            animator.SetFloat(speedParameterName, horizontalSpeed, animationDampTime, Time.deltaTime);
        }

        private void HandleJump(bool isGrounded)
        {
            if (!jumpRequested)
            {
                return;
            }

            jumpRequested = false;

            if (isGrounded)
            {
                verticalVelocity = jumpForce;
                Jumped?.Invoke();
                if (animator != null)
                {
                    if (hasJumpTriggerParam)
                    {
                        animator.SetTrigger(jumpTriggerName);
                    }

                    if (hasGroundedParam)
                    {
                        animator.SetBool(groundedBoolName, false);
                    }
                }
            }
        }

        private void CacheAnimatorParams()
        {
            hasSpeedParam = HasAnimatorParam(speedParameterName);
            hasJumpTriggerParam = HasAnimatorParam(jumpTriggerName);
            hasGroundedParam = HasAnimatorParam(groundedBoolName);
        }

        private bool HasAnimatorParam(string paramName)
        {
            if (animator == null || string.IsNullOrEmpty(paramName))
            {
                return false;
            }

            foreach (var p in animator.parameters)
            {
                if (p.name == paramName)
                {
                    return true;
                }
            }

            return false;
        }




        private Vector3 CalculateCameraRelativeDirection(Vector2 input)
        {
            if (cameraTransform == null)
            {
                FindCamera();
                if (cameraTransform == null)
                {
                    return new Vector3(input.x, 0f, input.y);
                }
            }

            Vector3 cameraForward = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up);
            Vector3 cameraRight = Vector3.ProjectOnPlane(cameraTransform.right, Vector3.up);

            if (cameraForward.sqrMagnitude > 0.001f)
                cameraForward.Normalize();

            if (cameraRight.sqrMagnitude > 0.001f)
                cameraRight.Normalize();

            Vector3 direction = cameraForward * input.y + cameraRight * input.x;
            return Vector3.ClampMagnitude(direction, 1f);
        }

        private void RotateTowardsMovement(Vector3 movementDirection)
        {
            if (movementDirection.sqrMagnitude > 0.001f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(movementDirection);
                transform.rotation = Quaternion.Slerp(
                    transform.rotation,
                    targetRotation,
                    rotationSpeed * Time.deltaTime
                );
            }
        }
    }
}
