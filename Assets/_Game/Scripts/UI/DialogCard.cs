using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace BullyingGame.UI
{
    /// <summary>
    /// The one "are you sure?" card used by the menu and every level: a paper card sized to its
    /// message, a gold title ribbon and a row of tiles. The first answer is the safe one, so it
    /// is gold and starts focused.
    /// </summary>
    internal sealed class DialogCard : MonoBehaviour
    {
        internal static readonly Color32 Ink = new Color32(14, 38, 78, 255);
        private static readonly Color32 Shade = new Color32(6, 18, 41, 184);

        private const float MinWidth = 1080f, MaxWidth = 1240f;
        private const float TopSpace = 92f, BottomSpace = 62f, ButtonGap = 40f, ButtonHeight = 88f;
        private const float MinBody = 96f, MaxBody = 600f;
        private const float PopSeconds = .2f;

        internal RectTransform Content { get; private set; }
        internal TMP_Text Body { get; private set; }

        private RectTransform card, area;
        private CanvasGroup fade;
        private float age;

        internal static RectTransform Backdrop(Transform parent, string name = "Backdrop")
        {
            var dim = StoryOverlay.Rect(parent, name, Vector2.zero, Vector2.zero);
            dim.anchorMin = Vector2.zero;
            dim.anchorMax = Vector2.one;
            dim.gameObject.AddComponent<Image>().color = Shade;
            return dim;
        }

        internal static DialogCard Build(RectTransform parent, string title, string body, string[] labels, Action<int> clicked)
        {
            var fonts = Level03PresentationAssets.Load();
            var headingFont = fonts ? fonts.SpeakerFont : null;
            var bodyFont = fonts ? fonts.ObjectiveFont : null;

            var view = Frame(parent, new Vector2(MinWidth, 400));
            var card = view.card;

            float width = view.BuildButtons(labels, clicked, headingFont);

            float textWidth = width - 150f;
            var viewport = StoryOverlay.Rect(card, "Viewport", Vector2.zero, Vector2.zero);
            viewport.gameObject.AddComponent<Image>().color = Color.clear;
            viewport.gameObject.AddComponent<RectMask2D>();
            view.Content = StoryOverlay.Rect(viewport, "Content", Vector2.zero, Vector2.zero);
            view.Body = StoryOverlay.Text(view.Content, "Body", body, Vector2.zero, Vector2.zero,
                34 * PlayerPrefs.GetFloat("Story.TextScale", 1));
            if (bodyFont) view.Body.font = bodyFont;
            view.Body.color = Ink;
            view.Body.lineSpacing = 8;

            float needed = view.Body.GetPreferredValues(body, textWidth, 0).y + 12f;
            float visible = Mathf.Clamp(needed, MinBody, MaxBody);
            bool scrolls = needed > visible + 1f;
            view.Body.alignment = scrolls ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.Center;
            // Even out centred lines, so the last one is never a lone word.
            if (!scrolls)
                while (textWidth > 520f && view.Body.GetPreferredValues(body, textWidth - 20f, 0).y + 12f <= needed + 1f)
                    textWidth -= 20f;

            float height = TopSpace + visible + ButtonGap + ButtonHeight + BottomSpace;
            card.sizeDelta = new Vector2(width, height);
            card.anchoredPosition = new Vector2(0, -22);
            viewport.sizeDelta = new Vector2(textWidth, visible);
            viewport.anchoredPosition = new Vector2(0, height / 2 - TopSpace - visible / 2);
            FillTop(view.Content, Mathf.Max(needed, visible));
            FillTop(view.Body.rectTransform, Mathf.Max(needed, visible));
            if (scrolls)
            {
                var scroll = viewport.gameObject.AddComponent<ScrollRect>();
                scroll.horizontal = false;
                scroll.movementType = ScrollRect.MovementType.Clamped;
                scroll.scrollSensitivity = 40;
                scroll.viewport = viewport;
                scroll.content = view.Content;
            }

            view.Ribbon(title);
            view.Pose(0);
            return view;
        }

        /// <summary>The bare paper card, for screens that lay out their own content.</summary>
        internal static DialogCard Frame(RectTransform parent, Vector2 size)
        {
            var card = StoryOverlay.Rect(parent, "Panel", new Vector2(0, -22), size);
            var view = card.gameObject.AddComponent<DialogCard>();
            view.card = card;
            view.area = parent;
            view.fade = card.gameObject.AddComponent<CanvasGroup>();
            card.gameObject.AddComponent<WordResultTile>().Style = WordResultTile.TileStyle.Paper;
            return view;
        }

        /// <summary>Gold title across the top edge. Call it after the card has its final size.</summary>
        internal void Ribbon(string title)
        {
            var ribbon = StoryOverlay.Rect(card, "Judul", new Vector2(0, card.sizeDelta.y / 2 - 4), new Vector2(480, 104));
            ribbon.gameObject.AddComponent<WordResultTile>().Style = WordResultTile.TileStyle.Continue;
            var fonts = Level03PresentationAssets.Load();
            var heading = Label(ribbon, "Title", title, fonts ? fonts.SpeakerFont : null, 42);
            float width = Mathf.Clamp(heading.GetPreferredValues(title, 4000, 0).x + 130, 480, card.sizeDelta.x - 120);
            ribbon.sizeDelta = new Vector2(width, 104);
            heading.rectTransform.sizeDelta = new Vector2(width - 80, 66);
        }

        /// <summary>A button tile in the card style. The object is named after its caption.</summary>
        internal static Button Tile(Transform parent, string name, bool gold, Vector2 position, Vector2 size, Action clicked)
        {
            var rect = StoryOverlay.Rect(parent, name, position, size);
            var face = rect.gameObject.AddComponent<WordResultTile>();
            face.Style = gold ? WordResultTile.TileStyle.Continue : WordResultTile.TileStyle.Paper;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            button.onClick.AddListener(() => clicked?.Invoke());
            // Navy, because the usual pale gold brackets fade into the paper.
            rect.gameObject.AddComponent<UICornerSelectIndicator>().SetFocusColor(Ink);
            return button;
        }

        private float BuildButtons(string[] labels, Action<int> clicked, TMP_FontAsset font)
        {
            float gap = labels.Length > 3 ? 18f : 34f;
            var buttons = new Button[labels.Length];
            var widths = new float[labels.Length];
            float total = gap * (labels.Length - 1);
            for (int i = 0; i < labels.Length; i++)
            {
                int index = i;
                // The object keeps the caption as its name so tests can find an answer.
                buttons[i] = Tile(card, labels[i], i == 0, Vector2.zero, Vector2.zero, () => clicked?.Invoke(index));
                var rect = (RectTransform)buttons[i].transform;
                var label = Label(rect, "Label", labels[i], font, 34);
                widths[i] = Mathf.Max(labels.Length > 3 ? 180 : 270, label.GetPreferredValues(labels[i], 4000, 0).x + 84);
                total += widths[i];
            }

            float width = Mathf.Clamp(total + 130, MinWidth, MaxWidth);
            float shrink = Mathf.Min(1, (width - 130) / total);
            float x = -total * shrink / 2;
            for (int i = 0; i < buttons.Length; i++)
            {
                var rect = (RectTransform)buttons[i].transform;
                float w = widths[i] * shrink;
                rect.anchorMin = rect.anchorMax = new Vector2(.5f, 0);
                rect.anchoredPosition = new Vector2(x + w / 2, BottomSpace + ButtonHeight / 2);
                rect.sizeDelta = new Vector2(w, ButtonHeight);
                ((RectTransform)rect.Find("Label")).sizeDelta = new Vector2(w - 44, 60);
                x += w + gap * shrink;

                // Explicit links keep the stick from leaving the card for the menu behind it.
                var before = i > 0 ? buttons[i - 1] : null;
                var after = i + 1 < buttons.Length ? buttons[i + 1] : null;
                buttons[i].navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnLeft = before, selectOnUp = before, selectOnRight = after, selectOnDown = after
                };
            }

            if (buttons.Length == 0) return width;
            Focus(card, buttons[0]);
            return width;
        }

        // Some levels keep their EventSystem under an inactive root. The card then brings its own.
        internal static void Focus(RectTransform card, Button button)
        {
            if (EventSystem.current == null)
                new GameObject("Dialog EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule))
                    .transform.SetParent(card, false);
            EventSystem.current?.SetSelectedGameObject(button.gameObject);
        }

        internal static TMP_Text Label(RectTransform parent, string name, string value, TMP_FontAsset font, float size)
        {
            var label = StoryOverlay.Text(parent, name, value, new Vector2(0, 5), Vector2.zero, size);
            if (font) label.font = font;
            label.color = Ink;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.enableAutoSizing = true;
            label.fontSizeMin = 20;
            label.fontSizeMax = size;
            return label;
        }

        private static void FillTop(RectTransform rect, float height)
        {
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(.5f, 1);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(0, height);
        }

        private void OnEnable()
        {
            age = 0;
            if (card) Pose(0);
        }

        // Unscaled time: these cards open while the game is paused.
        private void Update()
        {
            age += Time.unscaledDeltaTime;
            Pose(Mathf.Clamp01(age / PopSeconds));
        }

        private void Pose(float t)
        {
            float back = t - 1;
            float ease = 1 + 2.4f * back * back * back + 1.4f * back * back;
            float fit = area.rect.width < 1 ? 1 : Mathf.Min(1, area.rect.width / (card.sizeDelta.x + 60),
                area.rect.height / (card.sizeDelta.y + 150));
            card.localScale = Vector3.one * (fit * Mathf.LerpUnclamped(.86f, 1, ease));
            fade.alpha = Mathf.Clamp01(t * 1.6f);
        }
    }
}
