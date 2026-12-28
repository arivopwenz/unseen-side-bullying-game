using UnityEngine;
using TMPro;
namespace UnseenSide.Cutscenes
{
    public sealed class PrologueDialoguePanel : MonoBehaviour
    {
        private UnityEngine.Playables.PlayableDirector boundDirector;
        public void Bind(UnityEngine.Playables.PlayableDirector director)
        {
            if (boundDirector) boundDirector.stopped -= OnDirectorStopped;
            boundDirector = director;
            if (boundDirector) boundDirector.stopped += OnDirectorStopped;
        }
        private void OnDirectorStopped(UnityEngine.Playables.PlayableDirector director) { Hide(); }
        public BullyingGame.Prologue.PrologueDialogueCanvas sceneDialogue;
        public CanvasGroup visibility;
        public TMP_Text speakerLabel;
        public TMP_Text dialogueLabel;
        public TMP_Text sequenceLabel;
        public UnityEngine.UI.Image speakerAccent;
        private Transform plate;
        public void Show(string speaker, string line, string sequence, float alpha, float seconds = 0f)
        {
            if (sceneDialogue && sceneDialogue.IsConfigured)
            {
                sceneDialogue.ShowLine(speaker, line, seconds);
                if (visibility) visibility.alpha = alpha;
                return;
            }
            if (!visibility) return;
            visibility.alpha = alpha;
            visibility.interactable = false;
            visibility.blocksRaycasts = false;
            // Narration has no speaker, so it needs no name plate.
            if (!plate && dialogueLabel) plate = dialogueLabel.transform.parent.Find("Canvas");
            if (plate) plate.gameObject.SetActive(!string.IsNullOrWhiteSpace(speaker));
            if (speakerLabel) speakerLabel.text = BullyingGame.Prologue.PrologueDialogueCanvas.SpeakerName(speaker);
            if (dialogueLabel) dialogueLabel.text = line;
            BullyingGame.NPC.FaceController.Speak(speaker, line, seconds);
            if (sequenceLabel) sequenceLabel.text = sequence;
            var color = new Color32(255,204,112,255);
            if (speakerAccent) speakerAccent.color = color;
            if (speakerLabel) speakerLabel.color = color;
        }
        public void Hide()
        {
            if (sceneDialogue)
            {
                sceneDialogue.SetVisible(false);
                if (visibility) visibility.alpha = 1;
            }
            else if (visibility) { visibility.alpha = 0; BullyingGame.NPC.FaceController.Silence(); }
        }
        private void OnDisable() { Hide(); if (boundDirector) boundDirector.stopped -= OnDirectorStopped; }
    }
}
