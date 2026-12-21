using System.Collections;
using System.Linq;
using BullyingGame.Campaign;
using BullyingGame.UI;
using TMPro;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using UnityEngine.UI;

namespace BullyingGame.LevelOne
{
    public partial class LevelOneView
    {
        private EpiloguePerformance epilogue;
        private string epilogueNext = "[E] Lanjut";

        internal void ConfigureEpilogue(EpiloguePerformance actors)
        {
            epilogue = actors;
            Level03PresentationAssets.ConfigureScreenPrompt(this);
            if (tutorialDialogue) tutorialDialogue.PrepareEpilogue(speakerFont);
            trackerPanel.gameObject.SetActive(false);
            actionPanel.gameObject.SetActive(false);
            promptBackdrop.gameObject.SetActive(false);
        }

        internal IEnumerator PlayEpilogue(PlayableDirector director, TrackAsset subtitles)
        {
            HideModal();
            SetGameplayVisible(false);
            var cues = subtitles.GetClips().OrderBy(c => c.start).ToArray();
            bool done = false;
            modal = StoryOverlay.Rect(canvas, "Kontrol cutscene", Vector2.zero, Vector2.zero);
            modal.anchorMin = Vector2.zero;
            modal.anchorMax = Vector2.one;
            var skip = StoryOverlay.Button(modal, "Lewati", Vector2.zero, new Vector2(155, 60), () => done = true);
            StyleEpilogueButton(skip);
            var rect = (RectTransform)skip.transform;
            rect.anchorMin = rect.anchorMax = Vector2.one;
            rect.anchoredPosition = new Vector2(-115, -68);
            cancelModal = () => done = true;
            dialogueOpenedFrame = Time.frameCount;
            advanceDialogue = () =>
            {
                var next = cues.FirstOrDefault(c => c.start > director.time + .05);
                if (next == null) { done = true; return; }
                director.time = next.start + .1;
                director.Evaluate();
            };
            HasDialoguePages = true;
            while (!done && director && director.state == PlayState.Playing &&
                   director.time < director.duration - .01) yield return null;
            HideModal();
        }

        private RectTransform EpiloguePanel(string titleText)
        {
            modal = Panel(canvas, "Latar", Vector2.zero, Vector2.zero);
            modal.anchorMin = Vector2.zero;
            modal.anchorMax = Vector2.one;
            modal.sizeDelta = Vector2.zero;
            modal.GetComponent<Image>().color = new Color32(6, 18, 41, 173);
            var panel = StoryOverlay.Rect(modal, "Panel epilog", Vector2.zero, new Vector2(1220, 850));
            panel.localScale = Vector3.one * Mathf.Min(1f, canvas.rect.width / 1300f, canvas.rect.height / 960f);
            var card = panel.gameObject.AddComponent<WordResultTile>();
            card.Style = WordResultTile.TileStyle.Paper;
            var header = StoryOverlay.Rect(panel, "Judul", new Vector2(0, 357), new Vector2(1090, 108));
            header.gameObject.AddComponent<WordResultTile>().Style = WordResultTile.TileStyle.Continue;
            var label = Text(header, "Heading", titleText, Vector2.zero, new Vector2(1020, 80), 42);
            StyleEpilogueText(label);
            label.font = speakerFont;
            label.fontSizeMax = 42;
            return panel;
        }

        private void StyleEpilogueText(TMP_Text label)
        {
            label.font = dialogueFont;
            label.alignment = TextAlignmentOptions.Center;
            label.color = new Color32(14, 38, 78, 255);
            label.enableAutoSizing = true;
            label.fontSizeMin = 23;
            label.fontSizeMax = 34;
        }

        private void StyleEpilogueButton(Button button)
        {
            var image = button.GetComponent<Image>();
            image.enabled = false;
            var tile = StoryOverlay.Rect(button.transform, "Kartu", Vector2.zero, Vector2.zero);
            tile.SetAsFirstSibling();
            tile.anchorMin = Vector2.zero;
            tile.anchorMax = Vector2.one;
            var shape = tile.gameObject.AddComponent<WordResultTile>();
            shape.Style = WordResultTile.TileStyle.Continue;
            button.targetGraphic = shape;
            button.colors = ColorBlock.defaultColorBlock;
            var label = button.GetComponentInChildren<TMP_Text>();
            StyleEpilogueText(label);
            label.fontSizeMax = 30;
        }
    }
}
