using System;
using UnityEngine;
using UnityEngine.UI;
using BullyingGame.UI;
using TMPro;

namespace BullyingGame.Prologue
{
    [DisallowMultipleComponent]
    public sealed class PrologueDialogueCanvas : MonoBehaviour
    {
        [Serializable]
        public sealed class CharacterPortrait
        {
            public GameObject character;
            public string speakerName;
            [Tooltip("Drag sprite karakter ke sini.")]
            public Sprite sprite;
        }

        [Header("Canvas dan teks di Hierarchy")]
        [SerializeField] private GameObject canvasUtama;
        [SerializeField] private Image imageKarakter;
        [SerializeField] private Text teksDialogue;
        [SerializeField] private Text namaKarakter;

        [Header("Aji dari Canvas yang sudah dibuat")]
        [SerializeField] private Sprite ajiSprite;
        internal Sprite AjiPortrait => ajiSprite;
        internal Sprite RatnaPortrait => FindPortrait(null, "Bu Ratna");

        [Header("Sprite semua karakter")]
        [SerializeField] private CharacterPortrait[] characters = Array.Empty<CharacterPortrait>();

        public bool IsConfigured => canvasUtama != null && imageKarakter != null && teksDialogue != null;

        private void Awake()
        {
            if (ajiSprite == null && imageKarakter != null) ajiSprite = imageKarakter.sprite;
            ApplyStoryStyle(Level03PresentationAssets.Load()?.SpeakerFont);
        }

        private Vector2 directionalOffset;
        private Texture2D fatherPortrait, motherPortrait;
        private Material familyMaterial;
        private RawImage familyBanner;
        private TMP_Text familyName;
        private RectTransform correctSentence;
        private TMP_Text fallbackName, nextHint;

        // One readable dialogue box for every chapter.
        private void ApplyStoryStyle(TMP_FontAsset font)
        {
            if (!IsConfigured || fallbackName) return;
            var panel = StoryOverlay.Rect(canvasUtama.transform, "Latar dialog", Vector2.zero, Vector2.zero);
            panel.anchorMin = Vector2.zero;
            panel.anchorMax = Vector2.one;
            panel.SetAsFirstSibling();
            var tile = panel.gameObject.AddComponent<WordResultTile>();
            tile.Style = WordResultTile.TileStyle.Dialogue;
            tile.raycastTarget = false;
            if (canvasUtama.TryGetComponent<Image>(out var oldBackground)) oldBackground.enabled = false;
            // Three lines fit below the name plate.
            var box = (RectTransform)canvasUtama.transform;
            box.sizeDelta = new Vector2(box.sizeDelta.x, 172);
            var textBox = teksDialogue.rectTransform;
            textBox.sizeDelta = new Vector2(textBox.sizeDelta.x, 112);
            textBox.anchoredPosition = box.anchoredPosition + new Vector2(0, -16);
            teksDialogue.fontSize = 27;
            teksDialogue.resizeTextForBestFit = true;
            teksDialogue.resizeTextMinSize = 18;
            teksDialogue.resizeTextMaxSize = 27;

            var badge = StoryOverlay.Rect(canvasUtama.transform, "Nama pembicara", new Vector2(118, 0), new Vector2(214, 62));
            badge.anchorMin = badge.anchorMax = Vector2.up;
            badge.gameObject.AddComponent<WordResultTile>().Style = WordResultTile.TileStyle.Continue;
            fallbackName = StoryOverlay.Text(badge, "Nama", "", Vector2.zero, new Vector2(188, 46), 26);
            fallbackName.alignment = TextAlignmentOptions.Center;
            if (font) fallbackName.font = font;
            fallbackName.color = new Color32(14, 38, 78, 255);
            badge.gameObject.SetActive(false);
        }

        internal void ShowNextHint(bool visible)
        {
            if (!nextHint)
            {
                if (!visible) return;
                var chip = StoryOverlay.Rect(transform, "Latar lanjut", Vector2.zero, new Vector2(202, 50));
                chip.anchorMin = chip.anchorMax = new Vector2(.75f, .085f);
                var tile = chip.gameObject.AddComponent<WordResultTile>();
                tile.Style = WordResultTile.TileStyle.Dialogue;
                tile.raycastTarget = false;
                nextHint = StoryOverlay.Text(chip, "Lanjut dialog", "", Vector2.zero, new Vector2(190, 46), 23);
                nextHint.alignment = TextAlignmentOptions.Center;
                var font = Level03PresentationAssets.Load()?.ObjectiveFont;
                if (font) nextHint.font = font;
            }
            nextHint.text = StoryInput.NextHint;
            nextHint.transform.parent.gameObject.SetActive(visible);
        }

        internal void SetFamilyPortraits(Texture2D father, Texture2D mother, Shader shader, TMP_FontAsset font)
        {
            if (shader == null || imageKarakter == null || (father == null && mother == null)) return;
            fatherPortrait = father;
            motherPortrait = mother;
            familyMaterial = new Material(shader);
            var rect = StoryOverlay.Rect(imageKarakter.transform, "Profil keluarga Memet", Vector2.zero, Vector2.zero);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            familyBanner = rect.gameObject.AddComponent<RawImage>();
            familyBanner.material = familyMaterial;
            familyBanner.raycastTarget = false;
            familyName = StoryOverlay.Text(rect, "Nama keluarga", "", Vector2.zero, Vector2.zero, 96);
            familyName.rectTransform.anchorMin = new Vector2(.40f, .34f);
            familyName.rectTransform.anchorMax = new Vector2(.98f, .66f);
            familyName.alignment = TextAlignmentOptions.Center;
            familyName.color = new Color32(25, 47, 81, 255);
            if (font != null) familyName.font = font;
            familyBanner.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (familyMaterial != null) Destroy(familyMaterial);
        }

        internal void ApplyDirectionalOffset(Vector2 offset)
        {
            Vector2 movement = offset - directionalOffset;
            if (movement == Vector2.zero) return;
            foreach (Transform child in transform)
                if (child is RectTransform rect) rect.anchoredPosition += movement;
            directionalOffset = offset;
        }

        internal void SetVisible(bool visible)
        {
            if (correctSentence != null) correctSentence.gameObject.SetActive(false);
            if (!visible) { ShowNextHint(false); BullyingGame.NPC.FaceController.Silence(); }
            if (canvasUtama != null) canvasUtama.SetActive(visible);
            if (imageKarakter != null) imageKarakter.gameObject.SetActive(visible);
            if (teksDialogue != null) teksDialogue.gameObject.SetActive(visible);
            if (namaKarakter != null) namaKarakter.gameObject.SetActive(visible);
        }

        internal void ShowLine(PrologueDialogueActor actor, PrologueDialogueActor.Line line)
        {
            if (correctSentence != null && correctSentence.gameObject.activeSelf) SetVisible(true);
            string speaker = SpeakerName(string.IsNullOrWhiteSpace(line?.speaker) ? actor.DisplayName : line.speaker);
            teksDialogue.text = line?.text ?? "";
            BullyingGame.NPC.FaceController.Speak(speaker, line?.text);
            if (namaKarakter != null) namaKarakter.text = speaker;

            Sprite sprite = line?.portrait;
            if (sprite == null) sprite = FindPortrait(actor, speaker);
            RenderPortrait(speaker, sprite);
        }

        internal void ShowLine(string speaker, string text, float seconds = 0f)
        {
            SetVisible(true);
            speaker = SpeakerName(speaker);
            teksDialogue.text = text;
            BullyingGame.NPC.FaceController.Speak(speaker, text, seconds);
            if (namaKarakter != null) namaKarakter.text = speaker;
            string name = speaker.Split('(')[0].Trim();
            RenderPortrait(name, FindPortrait(null, name));
        }

        internal void ShowCorrectSentence(string[] phrases)
        {
            string sentence = string.Join(" ", phrases);
            ShowLine("Aji", sentence);
            if (!canvasUtama || !teksDialogue || phrases.Length == 0) return;

            if (correctSentence == null)
            {
                correctSentence = StoryOverlay.Rect(canvasUtama.transform, "Rangkaian benar", Vector2.zero, Vector2.zero);
                correctSentence.anchorMin = Vector2.zero;
                correctSentence.anchorMax = Vector2.one;
                correctSentence.SetAsFirstSibling();
                var panel = correctSentence.gameObject.AddComponent<Image>();
                panel.color = new Color32(15, 29, 61, 247);
                panel.raycastTarget = false;

                void AddLabel(string name, Vector2 min, Vector2 max, int size, Color color)
                {
                    var rect = StoryOverlay.Rect(correctSentence, name, Vector2.zero, Vector2.zero);
                    rect.anchorMin = min;
                    rect.anchorMax = max;
                    var label = rect.gameObject.AddComponent<Text>();
                    label.font = teksDialogue.font;
                    label.fontSize = size;
                    label.resizeTextForBestFit = true;
                    label.resizeTextMinSize = 14;
                    label.resizeTextMaxSize = size;
                    label.alignment = TextAnchor.MiddleLeft;
                    label.color = color;
                    label.raycastTarget = false;
                }

                AddLabel("Rangkaianmu benar", new Vector2(.31f, .72f), new Vector2(.94f, .97f), 19,
                    new Color32(255, 235, 166, 255));
                correctSentence.GetChild(0).GetComponent<Text>().text = "RANGKAIANMU BENAR";
                AddLabel("Nasihat Aji", new Vector2(.13f, .22f), new Vector2(.95f, .72f), 24,
                    new Color32(255, 209, 73, 255));
            }
            var body = correctSentence.GetChild(1).GetComponent<Text>();
            body.text = string.Join("\n", phrases);
            teksDialogue.gameObject.SetActive(false);
            correctSentence.gameObject.SetActive(true);
        }

        // Timelines store some names in capitals.
        internal static string SpeakerName(string name) =>
            string.IsNullOrEmpty(name) || name != name.ToUpperInvariant() ? name :
                System.Globalization.CultureInfo.InvariantCulture.TextInfo.ToTitleCase(name.ToLowerInvariant());

        private void RenderPortrait(string name, Sprite sprite)
        {
            if (fallbackName)
            {
                fallbackName.text = name;
                fallbackName.transform.parent.gameObject.SetActive(!sprite && !string.IsNullOrWhiteSpace(name));
            }
            if (familyBanner != null)
            {
                Texture2D familyPhoto = name switch
                {
                    "Ayah" => fatherPortrait,
                    "Ibu" => motherPortrait,
                    _ => null
                };
                familyBanner.gameObject.SetActive(familyPhoto != null);
                if (familyPhoto != null)
                {
                    familyBanner.texture = familyPhoto;
                    familyMaterial.SetFloat("_PortraitAspect", familyPhoto.width / (float)familyPhoto.height);
                    familyName.text = name;
                    imageKarakter.enabled = false;
                    return;
                }
            }
            imageKarakter.sprite = sprite;
            imageKarakter.enabled = sprite != null;
        }

        private Sprite FindPortrait(PrologueDialogueActor actor, string speaker)
        {
            if (string.Equals(speaker.Trim(), "Aji", StringComparison.OrdinalIgnoreCase)) return ajiSprite;
            foreach (var entry in characters)
            {
                if (entry == null) continue;
                bool namedSpeaker = string.Equals(entry.speakerName?.Trim(), speaker.Trim(), StringComparison.OrdinalIgnoreCase);
                bool ownSpeaker = actor != null && entry.character == actor.gameObject &&
                    string.Equals(speaker, actor.DisplayName, StringComparison.OrdinalIgnoreCase);
                if (namedSpeaker || ownSpeaker) return entry.sprite;
            }
            return Level03PresentationAssets.Load()?.Portrait(speaker.Trim());
        }
    }
}
