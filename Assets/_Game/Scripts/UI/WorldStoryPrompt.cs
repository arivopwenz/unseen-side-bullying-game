using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BullyingGame.UI
{
    internal sealed class WorldStoryPrompt : MonoBehaviour
    {
        private CanvasGroup group;
        private Image icon;
        private Sprite keyboardIcon, gamepadIcon, talkIcon;
        private TMP_Text label;
        private UnityEngine.Camera sceneCamera;
        private string shownKey, shownAction;

        internal static WorldStoryPrompt Create(Transform owner, TMP_FontAsset font, Sprite keyIcon,
            Sprite padIcon, Sprite talkIcon, Sprite panelArt)
        {
            var root = new GameObject("Interaksi — World Space", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
            root.layer = owner.gameObject.layer;
            root.transform.SetParent(owner, false);
            var rect = root.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(344f, 76f);
            rect.localScale = Vector3.one * .00195f;
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var prompt = root.AddComponent<WorldStoryPrompt>();
            prompt.group = root.GetComponent<CanvasGroup>();
            prompt.group.interactable = false;
            prompt.group.blocksRaycasts = false;

            var plate = StoryOverlay.Rect(rect, "Latar", Vector2.zero, rect.sizeDelta).gameObject.AddComponent<Image>();
            plate.sprite = panelArt;
            plate.color = panelArt != null ? new Color(1f, 1f, 1f, .88f) : new Color32(20, 38, 61, 200);
            plate.raycastTarget = false;
            prompt.icon = StoryOverlay.Rect(rect, "Ikon Interaksi", new Vector2(-132f, 0), new Vector2(50f, 50f))
                .gameObject.AddComponent<Image>();
            prompt.keyboardIcon = keyIcon;
            prompt.gamepadIcon = padIcon;
            prompt.talkIcon = talkIcon;
            prompt.icon.preserveAspect = true;
            prompt.icon.raycastTarget = false;
            prompt.label = StoryOverlay.Text(rect, "Aksi", "", new Vector2(24f, 0f), new Vector2(244f, 64f), 30f);
            prompt.label.alignment = TextAlignmentOptions.Center;
            if (font != null) prompt.label.font = font;
            prompt.Hide();
            return prompt;
        }

        internal void Show(Vector3 worldPosition, string key, string action, bool inRange, Sprite buttonIcon = null)
        {
            transform.position = worldPosition;
            if (shownKey != key || shownAction != action)
            {
                shownKey = key;
                shownAction = action;
                icon.sprite = buttonIcon != null ? buttonIcon
                    : key == "A" ? talkIcon
                    : key == "X" ? gamepadIcon
                    : string.Equals(key, "E", StringComparison.OrdinalIgnoreCase) ? keyboardIcon : null;
                bool hasIcon = icon.sprite != null;
                icon.enabled = hasIcon;
                label.text = hasIcon ? action : $"[{key}] {action}";
                label.rectTransform.anchoredPosition = new Vector2(hasIcon ? 24f : 0f, 0f);
                label.rectTransform.sizeDelta = new Vector2(hasIcon ? 244f : 318f, 64f);
            }
            group.alpha = inRange ? 1f : .64f;
            gameObject.SetActive(true);
        }

        internal void Hide() => gameObject.SetActive(false);

        private void LateUpdate()
        {
            if (sceneCamera == null) sceneCamera = UnityEngine.Camera.main;
            if (sceneCamera != null) transform.rotation = sceneCamera.transform.rotation;
        }
    }
}
