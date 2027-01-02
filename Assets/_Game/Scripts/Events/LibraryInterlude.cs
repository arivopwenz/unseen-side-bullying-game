using System;
using System.Collections;
using BullyingGame.UI;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnseenSide.Cutscenes;

namespace BullyingGame.LevelOne
{
    // Both shots take place in the gameplay scene, under the existing library modal.
    internal sealed class LibraryInterlude : IDisposable
    {
        private readonly PrologueDialoguePanel panel;
        private readonly CinemachineCamera camera;
        private readonly CinemachineBrain brain;
        private PlayableGraph graph;
        private readonly AudioSource voice;
        private string line;
        private bool dark, voicePaused;

        internal LibraryInterlude(PrologueDialoguePanel panel)
        {
            this.panel = panel;
            var mainCamera = UnityEngine.Camera.main;
            if (mainCamera) brain = mainCamera.GetComponent<CinemachineBrain>();
            var rig = new GameObject("Perpustakaan - Kembali ke kelas");
            rig.SetActive(false);
            camera = rig.AddComponent<CinemachineCamera>();
            camera.Priority = 1500;
            voice = rig.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            graph = PlayableGraph.Create(rig.name);
        }

        internal void Animate(Animator actor, AnimationClip clip, float offset = 0f, float walkSpeed = 0f)
        {
            var motion = AnimationClipPlayable.Create(graph, clip);
            motion.SetTime(offset);
            if (walkSpeed > 0)
            {
                motion.SetApplyFootIK(true);
                motion.SetSpeed(walkSpeed / 1.04f);
            }
            AnimationPlayableOutput.Create(graph, actor.name, actor).SetSourcePlayable(motion);
        }

        internal void Frame(Vector3 position, Vector3 target, float fov)
        {
            var lens = camera.Lens;
            lens.FieldOfView = fov;
            camera.Lens = lens;
            camera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(target - position));
        }

        // Call every frame while the line is on screen, so its recording follows the pause menu.
        internal void Line(int recording, string speaker, string text)
        {
            bool pause = Time.timeScale == 0f;
            if (pause != voicePaused)
            {
                voicePaused = pause;
                if (pause) voice.Pause();
                else voice.UnPause();
            }
            if (line == text) return;
            line = text;
            voice.Stop();
            voice.clip = recording > 0 ? Resources.Load<AudioClip>($"Voice/Level02Library/{recording:00}-{speaker}") : null;
            panel.Show(speaker, text, "", 1f, voice.clip ? voice.clip.length : 0f);
            if (voice.clip) voice.Play();
        }

        internal IEnumerator Say(int recording, string speaker, string text, float duration)
        {
            Line(recording, speaker, text);
            if (voice.clip) duration = Mathf.Max(duration, voice.clip.length + .2f);
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                Line(recording, speaker, text);
                yield return null;
            }
        }

        internal IEnumerator Darken()
        {
            panel.Hide();
            dark = true;
            FadeController.FadeOut(.32f);
            yield return new WaitForSeconds(.36f);
        }

        internal void Reveal()
        {
            camera.gameObject.SetActive(true);
            // The aisle, corridor and reading table are separated by solid walls.
            if (brain) brain.ResetState();
            panel.gameObject.SetActive(true);
            graph.Play();
            dark = false;
            FadeController.FadeIn(.4f);
        }

        internal IEnumerator Finish()
        {
            graph.Destroy();
            camera.gameObject.SetActive(false);
            if (brain) brain.ResetState();
            panel.gameObject.SetActive(false);
            yield return null;
            dark = false;
            FadeController.FadeIn(.32f);
            yield return new WaitForSeconds(.32f);
        }

        public void Dispose()
        {
            if (graph.IsValid()) graph.Destroy();
            if (camera) UnityEngine.Object.Destroy(camera.gameObject);
            if (panel) panel.gameObject.SetActive(false);
            if (dark) FadeController.FadeIn(.25f);
        }
    }
}
