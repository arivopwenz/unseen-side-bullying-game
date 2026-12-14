using Unity.Cinemachine;
using UnityEngine;

namespace BullyingGame.Events
{
    // A single override keeps the gameplay orbit live behind the four cuts.
    internal sealed class MemetHomeOpening
    {
        private const float PortraitEnd = 2.8f;
        private const float LookEnd = PortraitEnd + 3.6f;
        private const float MotherEnd = LookEnd + 2.6f;
        private const float End = MotherEnd + 3.1f;
        private readonly CinemachineBrain brain;
        private readonly CinemachineCamera shot;
        private readonly CinemachineInputAxisController orbit;
        private readonly Transform boy, mother, father;
        private float elapsed;
        private int handle = -1;

        internal MemetHomeOpening(CinemachineBrain brain, Transform root, Transform boy,
            Transform mother, Transform father)
        {
            this.brain = brain;
            this.boy = boy;
            this.mother = mother;
            this.father = father;
            orbit = root.GetComponentInChildren<CinemachineInputAxisController>();
            if (orbit != null && orbit.enabled) orbit.enabled = false;
            else orbit = null;

            var rig = new GameObject("CM - Memet pulang");
            rig.transform.SetParent(root, false);
            shot = rig.AddComponent<CinemachineCamera>();
            shot.Priority = -100;
            Advance(0f);
        }

        internal bool Advance(float dt)
        {
            elapsed += dt;
            if (elapsed >= End || !brain || !shot || !boy || !mother || !father) return false;

            if (elapsed < PortraitEnd)
                Portrait(boy, 1.55f, Ease(0, PortraitEnd), .07f, -.03f);
            else if (elapsed < LookEnd)
            {
                // Let the gaze settle briefly before and after the turn.
                float t = Ease(PortraitEnd + .25f, LookEnd - .35f);
                var eyes = boy.position + Vector3.up * 1.12f + boy.forward * .12f;
                var gaze = Quaternion.AngleAxis(-45f * (1f - t), Vector3.up) * boy.forward;
                Frame(eyes, gaze - Vector3.up * (.052f + .022f * Mathf.Sin(Mathf.PI * t)), 64f, .49f);
            }
            else if (elapsed < MotherEnd)
                Portrait(mother, 2.05f, Ease(LookEnd, MotherEnd), -.28f, -.12f);
            else
                Portrait(father, 2.32f, Ease(MotherEnd, End), .21f, .13f);

            handle = brain.SetCameraOverride(handle, 100, null, shot, 1f, dt);
            return true;
        }

        private float Ease(float from, float to) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, elapsed));

        private void Portrait(Transform actor, float height, float t, float angle, float lead)
        {
            bool child = actor == boy;
            // Allow headroom for the hair and the forward lean in the idle pose.
            float fraction = child ? .70f : .61f;
            float span = height * (fraction - t * .045f);
            float fov = child ? 35f : actor == father ? 52f : 48f;
            float distance = span / (2f * Mathf.Tan(fov * Mathf.Deg2Rad * .5f));
            Vector3 aim = actor.position + Vector3.up * (height - span * .38f)
                + actor.right * (lead * span);
            Vector3 direction = (actor.forward + actor.right * (angle + t * .07f)).normalized;
            Vector3 position = aim + direction * distance + Vector3.up * (actor == father ? -.12f : .07f);
            Frame(position, aim - position, fov, .035f);
        }

        private void Frame(Vector3 position, Vector3 direction, float fov, float near)
        {
            shot.transform.SetPositionAndRotation(position, Quaternion.LookRotation(direction));
            var lens = shot.Lens;
            lens.FieldOfView = fov;
            lens.NearClipPlane = near;
            shot.Lens = lens;
        }

        internal void Close()
        {
            if (brain && handle >= 0) brain.ReleaseCameraOverride(handle);
            if (orbit) orbit.enabled = true;
            if (shot) Object.Destroy(shot.gameObject);
        }
    }
}
