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

        [Header("Sprite semua karakter")]
        [SerializeField] private CharacterPortrait[] characters = Array.Empty<CharacterPortrait>();

        public bool IsConfigured => canvasUtama != null && imageKarakter != null && teksDialogue != null;

        private void Awake()
        {
            if (ajiSprite == null && imageKarakter != null) ajiSprite = imageKarakter.sprite;
        }

        private Vector2 directionalOffset;
        private Texture2D fatherPortrait, motherPortrait;
        private Material familyMaterial;
        private RawImage familyBanner;
        private TMP_Text familyName;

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
            if (canvasUtama != null) canvasUtama.SetActive(visible);
            if (imageKarakter != null) imageKarakter.gameObject.SetActive(visible);
            if (teksDialogue != null) teksDialogue.gameObject.SetActive(visible);
            if (namaKarakter != null) namaKarakter.gameObject.SetActive(visible);
        }

        internal void ShowLine(PrologueDialogueActor actor, PrologueDialogueActor.Line line)
        {
            string speaker = string.IsNullOrWhiteSpace(line?.speaker) ? actor.DisplayName : line.speaker;
            teksDialogue.text = line?.text ?? "";
            if (namaKarakter != null) namaKarakter.text = speaker;

            Sprite sprite = line?.portrait;
            if (sprite == null) sprite = FindPortrait(actor, speaker);
            RenderPortrait(speaker, sprite);
        }

        internal void ShowLine(string speaker, string text)
        {
            SetVisible(true);
            teksDialogue.text = text;
            if (namaKarakter != null) namaKarakter.text = speaker;
            string name = speaker.Split('(')[0].Trim();
            RenderPortrait(name, FindPortrait(null, name));
        }

        private void RenderPortrait(string name, Sprite sprite)
        {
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
            return null;
        }
    }
}
