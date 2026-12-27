using Unity.Cinemachine;
using UnityEngine;

namespace BullyingGame.Camera
{
    // Runs after the deoccluder. When walls push the camera into the character, look over the head instead.
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class TightSpaceCamera : CinemachineExtension
    {
        [SerializeField] private float headHeight = 1.25f;
        [SerializeField] private float startDistance = 1.6f;
        [SerializeField] private float closestDistance = .55f;
        [SerializeField] private float lift = 1.05f;
        [SerializeField] private float lookAhead = .8f;
        [SerializeField] private float damping = .15f;

        private sealed class State : VcamExtraStateBase
        {
            internal float amount;
        }

        protected override void PostPipelineStageCallback(CinemachineVirtualCameraBase vcam,
            CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
        {
            if (stage != CinemachineCore.Stage.Aim || vcam.Follow == null) return;
            var extra = GetExtraState<State>(vcam);
            Vector3 head = vcam.Follow.position + Vector3.up * headHeight;
            Vector3 position = state.GetCorrectedPosition();
            float target = Mathf.SmoothStep(0f, 1f,
                Mathf.InverseLerp(startDistance, closestDistance, Vector3.Distance(position, head)));
            // Rise at once so the head never fills a frame; settle back gently.
            extra.amount = deltaTime < 0f || !vcam.PreviousStateIsValid || target > extra.amount
                ? target : Mathf.Lerp(extra.amount, target, 1f - Mathf.Exp(-deltaTime / damping));
            if (extra.amount < .001f) return;

            float rise = lift * extra.amount;
            if (Physics.SphereCast(position, .08f, Vector3.up, out var ceiling, rise + .1f,
                    ~0, QueryTriggerInteraction.Ignore) && !ceiling.transform.IsChildOf(vcam.Follow.root))
                rise = Mathf.Max(0f, ceiling.distance - .1f);
            Vector3 ahead = Vector3.ProjectOnPlane(state.RawOrientation * Vector3.forward, Vector3.up).normalized;
            Vector3 raised = position + Vector3.up * rise;
            state.PositionCorrection += Vector3.up * rise;
            state.RawOrientation = Quaternion.Slerp(state.RawOrientation,
                Quaternion.LookRotation(head + ahead * lookAhead - raised), extra.amount);
        }
    }
}
