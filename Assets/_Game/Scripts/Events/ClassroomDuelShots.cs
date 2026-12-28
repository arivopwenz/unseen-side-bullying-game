using Unity.Cinemachine;
using UnityEngine;

namespace BullyingGame.Events
{
    internal sealed class ClassroomDuelShots
    {
        internal enum Shot { Duel, Aji, Memet, Dodge, Push, Grab, Raka, Fatimah, FatimahEntry, Knockdown, Fallen, Beside, Report, Witnesses, Teacher }

        private readonly CinemachineCamera camera;
        private readonly Transform aji, memet, raka, fatimah, reportStart, buRatna;
        private Vector3 duelForward;
        private bool initialized;
        private float impactTime;
        private Vector3 shakeOffset;
        private Quaternion shakeRotation = Quaternion.identity;

        private Vector3 entryDoor, entryEye;
        private float entryPush;
        private Vector3 witnessEye;

        // Follow a run through the doorway from inside the classroom.
        internal void FrameEntry(Vector3 door, Vector3 eye)
        {
            entryDoor = door;
            entryEye = eye;
            entryPush = 0f;
        }

        internal void PushEntry(float amount) => entryPush = Mathf.Clamp01(amount);

        internal void Impact() => impactTime = .24f;
        private readonly RaycastHit[] blockers = new RaycastHit[24];

        internal ClassroomDuelShots(CinemachineCamera camera, Transform aji, Transform memet,
            Transform raka, Transform fatimah, Vector3 initialForward, Transform reportStart, Transform buRatna)
        {
            this.camera = camera;
            this.aji = aji;
            this.memet = memet;
            this.raka = raka;
            this.fatimah = fatimah;
            this.reportStart = reportStart;
            this.buRatna = buRatna;
            duelForward = initialForward;
        }

        internal Vector3 MovementForward => duelForward;
        // Side of the Aji and Bu Ratna pair that the report camera films from.
        internal Vector3 ReportSide
        {
            get
            {
                var axis = Flat(buRatna.position - aji.position).normalized;
                var angle = -reportStart.forward;
                return Mathf.Abs(Vector3.Dot(axis, angle)) > .9f
                    ? (angle + Vector3.Cross(Vector3.up, axis)).normalized : angle;
            }
        }

        // Square to the line between Aji and Bu Ratna, on the report camera's side.
        private Vector3 ReportAcross
        {
            get
            {
                var across = Vector3.Cross(Vector3.up, Flat(buRatna.position - aji.position).normalized);
                return Vector3.Dot(across, ReportSide) < 0f ? -across : across;
            }
        }

        // Desks decide where Fatimah can stand, so look for the angle that shows both faces side by side.
        private Vector3 WitnessEye(Vector3 focus)
        {
            Vector3 toTeacher = Flat(buRatna.position - aji.position).normalized, best = focus + toTeacher;
            float bestScore = float.MinValue;
            var props = new System.Collections.Generic.List<Bounds>();
            foreach (var renderer in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude))
            {
                var size = renderer.bounds.size;
                if (renderer.enabled && Mathf.Max(size.x, size.y, size.z) < 2.6f && renderer.bounds.SqrDistance(focus) < 9f)
                    props.Add(renderer.bounds);
            }
            foreach (float angle in new[] { 30f, -30f, 50f, -50f, 72f, -72f, 90f, -90f })
            foreach (float height in new[] { .2f, .65f })
            {
                Vector3 eye = ClearShot(focus, focus + Quaternion.Euler(0f, angle, 0f) * toTeacher * 2.25f + Vector3.up * height);
                Vector3 toFatimah = Flat(fatimah.position - eye), toAji = Flat(aji.position - eye);
                float score = Mathf.Min(Vector3.Angle(toFatimah, toAji), 24f) - Mathf.Abs(angle) * .12f
                    - Mathf.Max(0f, 2f - Vector3.Distance(eye, focus)) * 14f
                    - (Flat(buRatna.position - eye).magnitude < 1.05f ? 30f : 0f) - height * 6f
                    - Blocked(props, eye, focus);
                if (score <= bestScore) continue;
                bestScore = score;
                best = eye;
            }
            return best;
        }

        // Computers and folders have no colliders, so test what the lens would actually see.
        private static float Blocked(System.Collections.Generic.List<Bounds> props, Vector3 eye, Vector3 focus)
        {
            Vector3 look = focus - eye;
            float cost = 0f;
            foreach (float turn in new[] { -26f, -13f, 0f, 13f, 26f })
            {
                var ray = new Ray(eye, Quaternion.Euler(0f, turn, 0f) * look);
                foreach (var prop in props)
                    if (prop.Contains(eye) || prop.IntersectRay(ray, out float distance) && distance < look.magnitude - .2f)
                    {
                        cost += Mathf.Abs(turn) < 20f ? 18f : 10f;
                        break;
                    }
            }
            return cost;
        }

        // Point the shoulder shots along a staged pair instead of the last fight direction.
        internal void Align(Vector3 direction) => duelForward = Flat(direction).normalized;

        internal void Cut() => initialized = false;

        internal void Update(Shot shot, float dt)
        {
            if (shot == Shot.Duel)
            {
                Vector3 facing = Flat(memet.position - aji.position);
                if (facing.sqrMagnitude > .04f)
                    duelForward = Vector3.Slerp(duelForward, facing.normalized, Blend(6f, dt)).normalized;
            }

            Vector3 forward = duelForward;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            Vector3 pairFocus = Vector3.Lerp(aji.position, memet.position, .46f);
            Vector3 focus = pairFocus + Vector3.up * 1.04f;
            // Match the last classroom shot. The side angle keeps Memet visible past Aji's head.
            // High enough to look over the desks and bags around them.
            Vector3 position = aji.position - forward * 1.35f + right * 2.05f + Vector3.up * 2.45f;
            float fov = 55f;
            switch (shot)
            {
                case Shot.Aji:
                    focus = aji.position + Vector3.up * 1.37f;
                    position = focus + forward * 1.65f + right * .69f + Vector3.up * .12f;
                    fov = 45f;
                    break;
                case Shot.Memet:
                    focus = memet.position + Vector3.up * 1.34f;
                    position = focus - forward * 1.62f + right * .72f + Vector3.up * .07f;
                    fov = 45f;
                    break;
                case Shot.Push:
                    position = focus + right * 2.65f - forward * .25f + Vector3.up * .21f;
                    fov = 48f;
                    break;
                case Shot.Grab:
                    // Square to the pair, so neither head hides the other.
                    position = focus + right * 2.75f + forward * .1f + Vector3.up * .2f;
                    fov = 46f;
                    break;
                case Shot.Dodge:
                    focus += forward * .16f;
                    position = aji.position - forward * 1.12f + right * 1.98f + Vector3.up * 2.35f;
                    fov = 52f;
                    break;
                case Shot.Raka:
                    focus = raka.position + Vector3.up * 1.30f;
                    position = focus + Flat(raka.forward).normalized * 1.6f + right * .42f + Vector3.up * .10f;
                    fov = 44f;
                    break;
                case Shot.Fatimah when fatimah != null:
                    focus = fatimah.position + Vector3.up * 1.29f;
                    position = focus + Flat(fatimah.forward).normalized * 1.65f + right * .42f + Vector3.up * .12f;
                    fov = 47f;
                    break;
                case Shot.FatimahEntry when fatimah != null:
                    Vector3 face = fatimah.position + Vector3.up * 1.2f;
                    focus = Vector3.Lerp(entryDoor + Vector3.up * 1.2f, face, .35f + .65f * entryPush);
                    position = Vector3.Lerp(entryEye, face + (entryEye - face).normalized * 2.05f, entryPush);
                    fov = Mathf.Lerp(50f, 44f, entryPush);
                    break;
                case Shot.Knockdown:
                    focus = aji.position + Vector3.up * .43f;
                    position = focus + right * 1.92f - forward * .55f + Vector3.up * 1.28f;
                    fov = 48f;
                    break;
                case Shot.Report:
                    focus = (aji.position + buRatna.position) * .5f + Vector3.up * 1.28f;
                    // A little wider than a two-shot, because Fatimah stands with them.
                    position = focus + ReportSide * 2.7f + Vector3.up * .5f;
                    fov = 50f;
                    break;
                case Shot.Fallen:
                    // Low enough for a boy sitting on the floor, with room for Raka behind him.
                    focus = memet.position + Vector3.up * .58f;
                    position = focus - forward * 1.5f + right * 1.95f + Vector3.up * .5f;
                    fov = 48f;
                    break;
                case Shot.Beside:
                    // Raka stands over Memet: from the side, so Memet's head stays clear of Raka's face.
                    focus = Vector3.Lerp(memet.position, raka.position, .7f) + Vector3.up * 1.12f;
                    position = focus - forward * 1.05f + right * 2.25f + Vector3.up * .35f;
                    fov = 46f;
                    break;
                case Shot.Witnesses when fatimah != null && fatimah.gameObject.activeInHierarchy:
                    // Aji and Fatimah as Bu Ratna sees them.
                    focus = Vector3.Lerp(aji.position, fatimah.position, .5f) + Vector3.up * 1.27f;
                    // Nobody moves while they talk, so one search per cut is enough.
                    if (!initialized) witnessEye = WitnessEye(focus);
                    position = witnessEye;
                    fov = 54f;
                    break;
                case Shot.Witnesses:
                    focus = aji.position + Vector3.up * 1.3f;
                    position = focus + Flat(buRatna.position - aji.position).normalized * 1.6f + ReportAcross * .9f + Vector3.up * .15f;
                    fov = 45f;
                    break;
                case Shot.Teacher:
                    focus = buRatna.position + Vector3.up * 1.36f;
                    position = focus + Flat(aji.position - buRatna.position).normalized * 1.3f + ReportAcross * 1.15f + Vector3.up * .1f;
                    fov = 45f;
                    break;
            }
            // The door leaf swings through this shot; its eye is already placed in open floor.
            if (shot != Shot.FatimahEntry) position = ClearShot(focus, position);
            var rig = camera.transform;
            float blend = initialized ? Blend(5.8f, dt) : 1f;
            initialized = true;
            Vector3 next = Vector3.Lerp(rig.position - shakeOffset, position, blend);
            Vector3 look = focus - next;
            if (look.sqrMagnitude > .01f)
            {
                Quaternion stable = rig.rotation * Quaternion.Inverse(shakeRotation);
                Quaternion rotation = Quaternion.Slerp(stable, Quaternion.LookRotation(look), blend);
                float kick = Mathf.Sin((.24f - impactTime) * 68f + 1.1f) * (impactTime / .24f);
                shakeOffset = rotation * new Vector3(.048f, .023f, 0f) * kick;
                shakeRotation = Quaternion.Euler(.9f * kick, 1.1f * kick, 1.7f * kick);
                rig.SetPositionAndRotation(next + shakeOffset, rotation * shakeRotation);
                impactTime = Mathf.Max(0f, impactTime - dt);
            }
            var lens = camera.Lens;
            lens.FieldOfView = Mathf.Lerp(lens.FieldOfView, fov, blend);
            camera.Lens = lens;
        }

        private Vector3 ClearShot(Vector3 focus, Vector3 position)
        {
            Vector3 delta = position - focus;
            if (delta.sqrMagnitude < .01f) return position;
            Vector3 direction = delta.normalized;
            int count = Physics.SphereCastNonAlloc(focus, .12f, direction, blockers, delta.magnitude,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float distance = delta.magnitude;
            for (int i = 0; i < count; i++)
            {
                var hit = blockers[i];
                if (hit.distance > .3f && !hit.transform.IsChildOf(aji) &&
                    (buRatna == null || !hit.transform.IsChildOf(buRatna)) &&
                    !hit.transform.IsChildOf(memet) && !hit.transform.IsChildOf(raka) &&
                    (fatimah == null || !hit.transform.IsChildOf(fatimah)))
                    distance = Mathf.Min(distance, Mathf.Max(.45f, hit.distance - .18f));
            }
            return focus + direction * distance;
        }

        private static Vector3 Flat(Vector3 value) => Vector3.ProjectOnPlane(value, Vector3.up);
        private static float Blend(float speed, float dt) => 1f - Mathf.Exp(-speed * dt);
    }
}
