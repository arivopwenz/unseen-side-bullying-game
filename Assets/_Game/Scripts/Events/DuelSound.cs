using System.Collections.Generic;
using UnityEngine;

namespace BullyingGame.Events
{
    // Swings, contacts, footsteps and the one shouted line of the classroom duel.
    internal sealed class DuelSound
    {
        private const float MasterGain = .9f;
        private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        private readonly AudioSource[] effects = new AudioSource[4];
        private readonly AudioSource voice;
        private readonly AudioClip[] steps;
        private int nextEffect, nextStep;
        private bool paused;

        internal DuelSound(GameObject owner)
        {
            for (int i = 0; i < effects.Length; i++) effects[i] = AddSource(owner);
            voice = AddSource(owner);
            steps = Resources.LoadAll<AudioClip>("SFX/PlayerSteps");
        }

        internal bool Speaking => voice.isPlaying || (paused && voice.clip);

        private static AudioSource AddSource(GameObject owner)
        {
            var source = owner.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            return source;
        }

        internal void Play(string name, float volume, float pitch = 1f)
        {
            if (!clips.TryGetValue(name, out var clip))
                clips[name] = clip = Resources.Load<AudioClip>("SFX/Duel/" + name);
            Play(clip, volume, pitch);
        }

        internal void Step(float volume, float pitch = 1f)
        {
            if (steps.Length > 0) Play(steps[nextStep++ % steps.Length], volume, pitch);
        }

        // Each actor keeps its own stride, so a stop never triggers a stray step.
        internal bool Walked(ref float stride, float distance, float length)
        {
            stride += distance;
            if (stride < length) return false;
            stride = 0f;
            return true;
        }

        private void Play(AudioClip clip, float volume, float pitch)
        {
            if (!clip) return;
            var source = effects[nextEffect++ % effects.Length];
            source.clip = clip;
            source.volume = volume * MasterGain;
            source.pitch = pitch;
            source.Play();
        }

        internal float Speak(string path)
        {
            voice.clip = Resources.Load<AudioClip>(path);
            if (!voice.clip) return 0f;
            voice.Play();
            return voice.clip.length;
        }

        internal void StopVoice()
        {
            voice.Stop();
            voice.clip = null;
        }

        internal void Pause(bool value)
        {
            paused = value;
            foreach (var source in effects)
                if (value) source.Pause(); else source.UnPause();
            if (value) voice.Pause(); else voice.UnPause();
        }
    }
}
