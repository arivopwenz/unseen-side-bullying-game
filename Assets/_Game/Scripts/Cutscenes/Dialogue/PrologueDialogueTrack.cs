using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using BullyingGame.Dialogue;
namespace UnseenSide.Cutscenes
{
    [TrackColor(0.96f,0.72f,0.30f)]
    [TrackClipType(typeof(PrologueDialogueClip))]
    [TrackBindingType(typeof(PrologueDialoguePanel))]
    public sealed class PrologueDialogueTrack : TrackAsset
    {
        public override Playable CreateTrackMixer(PlayableGraph graph, GameObject go, int inputCount)
        {
            var director = go.GetComponent<PlayableDirector>();
            var panel = director ? director.GetGenericBinding(this) as PrologueDialoguePanel : null;
            if (panel) panel.Bind(director);
            return ScriptPlayable<PrologueDialogueMixer>.Create(graph, inputCount);
        }
    }
    public sealed class PrologueDialogueMixer : PlayableBehaviour
    {
        private PrologueDialoguePanel panel;
        public override void ProcessFrame(Playable playable, FrameData info, object playerData)
        {
            panel = playerData as PrologueDialoguePanel;
            if (!panel) return;
            int selected = -1;
            float best = 0;
            for (int i=0;i<playable.GetInputCount();i++)
            {
                float weight = playable.GetInputWeight(i);
                if (weight > best) { best = weight; selected = i; }
            }
            if (selected < 0) { panel.Hide(); return; }
            var input = (ScriptPlayable<PrologueDialogueBehaviour>)playable.GetInput(selected);
            var b = input.GetBehaviour();
            double time = input.GetTime();
            double remaining = input.GetDuration() - time;
            float fade = Mathf.Clamp01((float)(time / 0.12)) * Mathf.Clamp01((float)(remaining / 0.18));
            double duration = input.GetDuration();
            string page = DialogueReading.TimedPage(b.pages, b.readingSeconds, duration > 0 ? (float)(time / duration) : 0f);
            panel.Show(b.speaker, page, b.sequence, fade * best, (float)duration / Mathf.Max(1, b.pages.Length));
        }
        public override void OnGraphStop(Playable playable) { if (panel) panel.Hide(); }
        public override void OnPlayableDestroy(Playable playable) { if (panel) panel.Hide(); }
    }
}
