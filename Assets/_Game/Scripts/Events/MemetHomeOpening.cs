using Unity.Cinemachine;
using UnityEngine;
using UnseenSide.Cutscenes;

namespace BullyingGame.Events
{
    // A single override keeps the gameplay orbit live behind the cuts.
    internal sealed class MemetHomeOpening
    {
        private const float PortraitEnd = 3.2f;
        private const float LookEnd = PortraitEnd + 3.6f;
        private const float MotherEnd = LookEnd + 3.5f;
        private const float FatherEnd = MotherEnd + 3.9f;
        private const float ReactionStart = FatherEnd + 1.7f;
        private const float DialogueEnd = FatherEnd + 3.4f;
        private const float End = DialogueEnd + .75f;
        private static readonly (float start, string speaker, string text)[] Lines =
        {
            (.45f, "Ayah", "Sial! Kalah lagi!"),
            (PortraitEnd, "Ibu", "Pak, kok amplop uang belanja kosong?"),
            (LookEnd, "Ibu", "Kamu pakai buat judi lagi?!"),
            (MotherEnd, "Ayah", "Aku hampir menang tadi, Bu! Jangan teriak terus!"),
            (FatherEnd, "Ibu", "Terus besok Memet makan apa, Pak?!"),
            (DialogueEnd, null, null)
        };
        private readonly System.Action<string, int> onSpeakerChanged;
        private readonly PrologueDialoguePanel subtitles;
        private int lineIndex = -1;
        private readonly CinemachineBrain brain;
        private readonly CinemachineCamera shot;
        private readonly CinemachineInputAxisController orbit;
        private readonly Transform boy, mother, father;
        private float elapsed;
        private int handle = -1;

        internal MemetHomeOpening(CinemachineBrain brain, Transform root, Transform boy,
            Transform mother, Transform father, System.Action<string, int> onSpeakerChanged)
        {
            this.brain = brain;
            this.boy = boy;
            this.mother = mother;
            this.father = father;
            this.onSpeakerChanged = onSpeakerChanged;
            subtitles = Object.Instantiate(Resources.Load<PrologueDialoguePanel>("CutsceneDialogueCanvas"), root);
            subtitles.gameObject.SetActive(false);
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

            int previous = lineIndex;
            while (lineIndex + 1 < Lines.Length && elapsed >= Lines[lineIndex + 1].start)
                lineIndex++;
            if (previous != lineIndex)
            {
                var line = Lines[lineIndex];
                onSpeakerChanged(line.speaker, lineIndex + 1);
                subtitles.gameObject.SetActive(line.text != null);
                if (line.text != null)
                    subtitles.Show(line.speaker.ToUpperInvariant(), line.text, null, 0f);
            }
            if (lineIndex >= 0 && lineIndex + 1 < Lines.Length)
            {
                // Match the fade timings of PrologueDialogueMixer.
                float fadeIn = Mathf.Clamp01((elapsed - Lines[lineIndex].start) / .12f);
                float fadeOut = Mathf.Clamp01((Lines[lineIndex + 1].start - elapsed) / .18f);
                subtitles.visibility.alpha = fadeIn * fadeOut;
            }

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
            else if (elapsed < FatherEnd)
                Portrait(father, 2.32f, Ease(MotherEnd, FatherEnd), .21f, .13f);
            else if (elapsed < ReactionStart)
                Portrait(mother, 2.05f, Ease(FatherEnd, ReactionStart), -.18f, -.08f);
            else
                Portrait(boy, 1.55f, Ease(ReactionStart, End), -.09f, .04f);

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
            if (subtitles)
            {
                subtitles.gameObject.SetActive(false);
                Object.Destroy(subtitles.gameObject);
            }
            if (brain && handle >= 0) brain.ReleaseCameraOverride(handle);
            if (orbit) orbit.enabled = true;
            if (shot) Object.Destroy(shot.gameObject);
        }
    }
}
