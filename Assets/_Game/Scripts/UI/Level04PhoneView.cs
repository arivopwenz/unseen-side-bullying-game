using System;
using BullyingGame.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace BullyingGame.UI
{
    internal sealed class Level04PhoneView : MonoBehaviour
    {
        internal static readonly Color Ink = new Color32(18, 47, 85, 255);
        internal static readonly Color Paper = new Color32(245, 249, 255, 255);
        internal static readonly Color Gold = new Color32(255, 210, 76, 255);
        internal static readonly Color Mint = new Color32(122, 236, 206, 255);
        private static readonly Color Blue = new Color32(34, 72, 120, 255);
        private Level03PresentationAssets assets;
        private RectTransform page;
        private TMP_Text preview, message, counter;
        private GameObject first, focus;
        private CanvasGroup group;
        private float scale;

        private void Awake()
        {
            if (!FindFirstObjectByType<EventSystem>())
                new GameObject("BK EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            gameObject.AddComponent<GraphicRaycaster>();
            group = gameObject.AddComponent<CanvasGroup>();
            var shade = gameObject.AddComponent<Image>();
            shade.color = new Color32(5, 16, 39, 205);
            assets = Level03PresentationAssets.Load();
            scale = PlayerPrefs.GetFloat("Story.TextScale", 1f);
        }

        private void LateUpdate()
        {
            bool active = GameStateManager.Instance?.CurrentState != GameState.Paused;
            group.interactable = group.blocksRaycasts = active;
            group.alpha = active ? 1 : 0;
            var events = EventSystem.current;
            if (!active || !events || !first) return;
            var selected = events.currentSelectedGameObject;
            if (selected && selected.transform.IsChildOf(page)) focus = selected;
            else events.SetSelectedGameObject(focus ? focus : first);
        }

        internal void Page(string badge, string title, string instruction, string context, string action, Action submit)
        {
            if (page)
            {
                page.gameObject.SetActive(false);
                Destroy(page.gameObject);
            }
            first = focus = null;
            page = StoryOverlay.Rect(transform, "Panel BK", Vector2.zero, new Vector2(1660, 860));
            Box(page, "Shadow", 0, -11, 1668, 870, new Color32(6, 21, 49, 255), 50);
            Box(page, "Frame", 0, 0, 1668, 870, new Color32(85, 134, 185, 255), 50);
            Box(page, "Body", 0, 0, 1656, 858, Ink, 46);
            Box(page, "Context", -519, 0, 555, 794, Blue, 32);
            Box(page, "Badge", -519, 325, 470, 70, Gold, 32);
            Label(page, badge, -519, 326, 450, 60, 31, Ink, true);
            Label(page, context, -519, 213, 460, 120, 34, Paper);
            Box(page, "Bubble", -519, -30, 481, 310, Paper, 24);
            preview = Label(page, "", -519, -30, 420, 270, 34, Ink);
            counter = Label(page, "", -519, -280, 476, 126, 33, Mint);
            Label(page, title, 294, 343, 995, 88, 52, Gold, true);
            Label(page, instruction, 294, 255, 991, 85, 33, Paper);
            message = Label(page, "", 109, -316, 620, 126, 30, Mint);
            var button = Control(action, 625, -316, 330, 100, Gold, submit);
            Label(button.transform, action, 0, 1, 304, 84, 35, Ink, true);
            first = button.gameObject;
        }

        internal void Info(string text, string status, string hint, bool retry = false)
        {
            preview.text = text;
            counter.text = status;
            message.text = hint;
            message.color = retry ? new Color32(255, 184, 144, 255) : Mint;
        }

        internal Button Option(int index, int columns, string text, Action choose, Sprite photo = null)
        {
            float width = 1014f / columns;
            float x = 294 + (index % columns - (columns - 1) * .5f) * width;
            var button = Control("Option " + index, x, 133 - index / columns * 147, width - 24, 121, Paper, choose);
            if (index == 0) first = button.gameObject;
            float inset = photo ? 110 : 0;
            if (photo)
            {
                var frame = StoryOverlay.Rect(button.transform, "Photo", new Vector2(-width / 2 + 83, 0), new Vector2(104, 104));
                var image = frame.gameObject.AddComponent<Image>();
                image.sprite = photo;
                image.preserveAspect = true;
                image.raycastTarget = false;
            }
            Label(button.transform, text, inset * .5f, 0, width - 62 - inset, 105, 30, Ink);
            return button;
        }

        internal void Receipt(string text)
        {
            Box(page, "Sent", 295, 0, 976, 350, Mint, 30);
            Label(page, text, 295, 0, 874, 300, 39, Ink);
        }

        private Button Control(string id, float x, float y, float w, float h, Color tint, Action action)
        {
            var graphic = Box(page, id, x, y, w, h, tint, 22);
            graphic.raycastTarget = true;
            var button = graphic.gameObject.AddComponent<Button>();
            button.targetGraphic = graphic;
            var colors = button.colors;
            colors.highlightedColor = colors.selectedColor = new Color(1, .94f, .74f);
            button.colors = colors;
            button.gameObject.AddComponent<UICornerSelectIndicator>();
            button.onClick.AddListener(() =>
            {
                if (button.isActiveAndEnabled && GameStateManager.Instance?.CurrentState == GameState.Quest)
                    action();
            });
            return button;
        }

        private static Level04PhonePanel Box(Transform root, string id, float x, float y, float w, float h, Color tint, float radius)
        {
            var rect = StoryOverlay.Rect(root, id, new Vector2(x, y), new Vector2(w, h));
            var panel = rect.gameObject.AddComponent<Level04PhonePanel>();
            panel.Radius = radius;
            panel.color = tint;
            panel.raycastTarget = false;
            return panel;
        }

        private TMP_Text Label(Transform root, string text, float x, float y, float w, float h, float size, Color tint, bool heading = false)
        {
            var label = StoryOverlay.Text(root, "Label", text, new Vector2(x, y), new Vector2(w, h), size);
            if (assets) label.font = heading ? assets.SpeakerFont : assets.ObjectiveFont;
            label.alignment = TextAlignmentOptions.Center;
            label.color = tint;
            label.enableAutoSizing = true;
            label.fontSizeMin = 21;
            label.fontSizeMax = size * scale;
            return label;
        }
    }
}
