using System.Collections.Generic;
using UnityEngine;

namespace BullyingGame.Interaction
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(MeshFilter), typeof(MeshCollider))]
    public sealed class SwingDoor : MonoBehaviour, IInteractable
    {
        internal static readonly HashSet<SwingDoor> ActiveDoors = new HashSet<SwingDoor>();
        [SerializeField] private bool reverseHinge;
        [SerializeField] private bool reverseSwing;
        [SerializeField, Min(1f)] private float degreesPerSecond = 240f;
        [SerializeField, Range(0f, 1f)] private float soundVolume = .9f;

        private MeshCollider doorCollider;
        private AudioSource doorAudio;
        private AudioClip openSound, swingSound, shutSound;
        private bool swingingOpen;
        private Vector3 hinge;
        private Vector3 hingeAxis;
        private Vector3 closedPosition;
        private Vector3 interactionAnchor;
        private Quaternion closedRotation;
        private float angle;
        private float targetAngle;

        public Vector3 InteractionPosition => doorCollider.bounds.center;
        internal Vector3 DoorwayPosition => transform.parent.TransformPoint(interactionAnchor);
        public bool IsOpen => Mathf.Abs(angle) > 45f;
        public bool IsOpeningOrOpen => targetAngle != 0f;
        private Vector3 closedNormal;

        [SerializeField] private bool startsOpen;
        [SerializeField, HideInInspector] private Vector3 initialClosedPosition;
        [SerializeField, HideInInspector] private Quaternion initialClosedRotation;

        private void Awake()
        {
            if (startsOpen)
            {
                transform.SetLocalPositionAndRotation(initialClosedPosition, initialClosedRotation);
                Physics.SyncTransforms();
            }
            InitializeHinge();
            if (startsOpen) OpenInstantly();
        }

#if UNITY_EDITOR
        public void AuthorOpenPosition()
        {
            if (startsOpen) return;
            InitializeHinge();
            initialClosedPosition = closedPosition;
            initialClosedRotation = closedRotation;
            startsOpen = true;
            OpenInstantly();
        }
#endif

        private void OpenInstantly()
        {
            Open();
            angle = targetAngle;
            ApplySwing();
        }

        private void InitializeHinge()
        {
            openSound = Resources.Load<AudioClip>("SFX/Doors/Open");
            swingSound = Resources.Load<AudioClip>("SFX/Doors/Swing");
            shutSound = Resources.Load<AudioClip>("SFX/Doors/Shut");
            doorCollider = GetComponent<MeshCollider>();
            var worldBounds = doorCollider.bounds;
            interactionAnchor = transform.parent.InverseTransformPoint(worldBounds.center);
            closedNormal = transform.parent.InverseTransformDirection(transform.up);
            var bounds = GetComponent<MeshFilter>().sharedMesh.bounds;
            var localHinge = bounds.center;
            localHinge.x = reverseHinge ? bounds.max.x : bounds.min.x;
            hinge = transform.parent.InverseTransformPoint(transform.TransformPoint(localHinge));
            hingeAxis = transform.parent.InverseTransformDirection(Vector3.up);
            closedPosition = transform.localPosition;
            closedRotation = transform.localRotation;
        }

        private void OnEnable() => ActiveDoors.Add(this);
        private void OnDisable() => ActiveDoors.Remove(this);

        public bool CanInteract() => isActiveAndEnabled;

        public string GetPromptText() => targetAngle == 0f ? "Buka" : "Tutup";

        public Vector3 GetPromptPosition(Vector3 viewer)
        {
            var center = DoorwayPosition;
            var normal = transform.parent.TransformDirection(closedNormal);
            float side = Vector3.Dot(viewer - center, normal) < 0f ? -1f : 1f;
            return center + normal * (side * .38f);
        }

        public void Interact(GameObject interactor)
        {
            if (targetAngle != 0f)
            {
                targetAngle = 0f;
                return;
            }

            Open();
        }

        public void Open()
        {
            if (targetAngle != 0f) return;

            if (angle != 0f)
            {
                targetAngle = Mathf.Sign(angle) * 90f;
                return;
            }

            var swingDirection = Vector3.Cross(hingeAxis, interactionAnchor - hinge);
            float inwardAngle = Vector3.Dot(swingDirection, closedNormal) < 0f ? -90f : 90f;
            targetAngle = reverseSwing ? -inwardAngle : inwardAngle;
        }

        private void PlayDoorSound(AudioClip clip, float gain)
        {
            if (clip == null || soundVolume <= 0f) return;
            if (doorAudio == null)
            {
                doorAudio = gameObject.AddComponent<AudioSource>();
                doorAudio.playOnAwake = false;
                doorAudio.spatialBlend = 1f;
                doorAudio.dopplerLevel = 0f;
                doorAudio.rolloffMode = AudioRolloffMode.Linear;
                doorAudio.minDistance = 6f;
                doorAudio.maxDistance = 18f;
            }

            // A reversal replaces the previous sound on this door only.
            doorAudio.clip = clip;
            doorAudio.volume = soundVolume * gain;
            doorAudio.Play();
        }

        private void ApplySwing()
        {
            var swing = Quaternion.AngleAxis(angle, hingeAxis);
            transform.localPosition = hinge + swing * (closedPosition - hinge);
            transform.localRotation = swing * closedRotation;
        }

        private void Update()
        {
            if (angle == targetAngle || Time.deltaTime <= 0f) return;

            float previousAngle = angle;
            angle = Mathf.MoveTowards(angle, targetAngle, degreesPerSecond * Time.deltaTime);
            ApplySwing();

            // Follow actual motion so player and NPC requests share the same cues.
            bool opening = targetAngle != 0f;
            if (angle == 0f) PlayDoorSound(shutSound, .86f);
            else if (previousAngle == 0f) PlayDoorSound(openSound, 1f);
            else if (opening != swingingOpen) PlayDoorSound(swingSound, .17f);
            swingingOpen = opening;
        }
    }
}
