using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BullyingGame.UI
{
    // "Next line", "skip" and "jump" hints drawn only with sprites: the key to press, then what it does.
    // A skip hint puts the key inside a ring that fills up while the key is held.
    internal sealed class KeyHint : MonoBehaviour
    {
        private static readonly Color32 Gold = new(255, 211, 74, 255);
        private Image key, action, ring;
        private TMP_Text keyName;
        private string shownKey;
        private float size, held;
        private System.Func<string> source = () => StoryInput.TalkKey;
        private bool wide;
        private string Key => source();

        internal static KeyHint Next(Transform parent, float size) => Create(parent, "Lanjut dialog", size, false);
        internal static KeyHint Skip(Transform parent, float size) => Create(parent, "Lewati", size, true);

        internal static KeyHint Jump(Transform parent, float size)
        {
            return Action(parent, "Lompat", size, () => StoryInput.JumpKey, Level03PresentationAssets.Load()?.JumpIcon);
        }

        internal static KeyHint Push(Transform parent, float size) =>
            Action(parent, "Dorong", size, () => StoryInput.InteractKey, Level03PresentationAssets.Load()?.PushIcon);

        // Pushes the taunts away in the counselling room, with the key that advances a conversation.
        internal static KeyHint Shout(Transform parent, float size) =>
            Action(parent, "Ungkapkan", size, () => StoryInput.TalkKey, Level03PresentationAssets.Load()?.PushIcon);

        internal static KeyHint Exit(Transform parent, float size) =>
            Action(parent, "Keluar", size, () => StoryInput.InteractKey, Level03PresentationAssets.Load()?.ExitIcon);

        private static KeyHint Action(Transform parent, string name, float size, System.Func<string> key, Sprite icon)
        {
            var hint = Create(parent, name, size, false);
            hint.source = key;
            hint.wide = true;
            hint.action.sprite = icon;
            hint.action.rectTransform.sizeDelta = new Vector2(size * 1.5f, size * 1.28f);
            hint.Refresh();
            return hint;
        }

        private static KeyHint Create(Transform parent, string name, float size, bool hold)
        {
            var art = Level03PresentationAssets.Load();
            float icon = size * (hold ? .62f : .9f);
            float iconWidth = hold ? icon * 344f / 256f : icon;
            float gap = size * (hold ? .1f : .04f), width = size + gap + iconWidth;
            var root = StoryOverlay.Rect(parent, name, Vector2.zero, new Vector2(width, size));
            var hint = root.gameObject.AddComponent<KeyHint>();
            hint.size = size;
            var slot = new Vector2((size - width) * .5f, 0);
            if (hold)
            {
                Picture(root, "Cincin", art?.HoldRing, slot, new Vector2(size, size));
                hint.ring = Picture(root, "Cincin terisi", art?.HoldRingFill, slot, new Vector2(size, size));
                hint.ring.color = Gold;
                hint.ring.type = Image.Type.Filled;
                hint.ring.fillMethod = Image.FillMethod.Radial360;
                hint.ring.fillOrigin = (int)Image.Origin360.Top;
                hint.ring.fillAmount = 0;
            }
            float keySize = hold ? size * .5f : size;
            hint.key = Picture(root, "Tombol", null, slot, new Vector2(keySize, keySize));
            hint.keyName = StoryOverlay.Text(root, "Nama tombol", "", slot, new Vector2(keySize * 1.3f, keySize), keySize * .5f);
            hint.keyName.alignment = TextAlignmentOptions.Center;
            hint.keyName.enableAutoSizing = true;
            hint.keyName.fontSizeMin = 8;
            hint.keyName.fontSizeMax = keySize * .5f;
            hint.keyName.color = Gold;
            if (art?.ObjectiveFont) hint.keyName.font = art.ObjectiveFont;
            hint.action = Picture(root, "Ikon", hold ? art?.SkipIcon : art?.NextIcon,
                new Vector2((width - iconWidth) * .5f, 0), new Vector2(iconWidth, icon));
            hint.Refresh();
            return hint;
        }

        /// <summary>Turns a labelled button into a sprite button. With a key, it also shows what to press.</summary>
        internal static void Dress(Button button, float size, bool withKey)
        {
            foreach (var label in button.GetComponentsInChildren<TMP_Text>(true)) label.enabled = false;
            foreach (var label in button.GetComponentsInChildren<Text>(true)) label.enabled = false;
            if (button.TryGetComponent<Image>(out var background)) background.enabled = false;
            var rect = (RectTransform)button.transform;
            Image face;
            if (withKey)
            {
                var hint = Next(rect, size);
                face = hint.action;
                hint.key.raycastTarget = true;
                rect.sizeDelta = ((RectTransform)hint.transform).sizeDelta;
            }
            else
            {
                face = Picture(rect, "Ikon", Level03PresentationAssets.Load()?.SkipButton, Vector2.zero, new Vector2(size, size));
                rect.sizeDelta = new Vector2(size, size);
            }
            face.raycastTarget = true;
            Tint(button, face);
        }

        // The default green highlight would discolour the artwork; only dim it when pressed.
        private static void Tint(Button button, Image face)
        {
            button.targetGraphic = face;
            var colors = button.colors;
            colors.normalColor = colors.highlightedColor = colors.selectedColor = Color.white;
            colors.pressedColor = new Color(.8f, .8f, .8f);
            button.colors = colors;
        }

        /// <summary>For plain subtitle text: keeps one "next" hint just under the text.</summary>
        internal static void Under(Graphic text, bool visible)
        {
            if (!text) return;
            var hint = text.GetComponentInChildren<KeyHint>(true);
            if (!hint)
            {
                if (!visible) return;
                hint = Next(text.transform, 46);
                var rect = (RectTransform)hint.transform;
                rect.anchorMin = rect.anchorMax = new Vector2(.5f, 0);
                rect.pivot = new Vector2(.5f, 1);
                rect.anchoredPosition = new Vector2(0, -6);
            }
            hint.gameObject.SetActive(visible);
        }

        internal void Clickable(Button button)
        {
            action.raycastTarget = key.raycastTarget = true;
            Tint(button, action);
        }

        /// <summary>How far the hold has come, 0 to 1.</summary>
        internal void Hold(float progress)
        {
            held = Mathf.Clamp01(progress);
            if (ring) ring.fillAmount = held;
        }

        private static Image Picture(Transform parent, string name, Sprite sprite, Vector2 position, Vector2 size)
        {
            var image = StoryOverlay.Rect(parent, name, position, size).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        private void Update()
        {
            if (shownKey != Key) Refresh();
            // The key dips now and then; a skip key stays down a little longer because it must be held.
            float beat = Mathf.Repeat(Time.unscaledTime, 1.6f) / (ring ? .9f : .4f);
            float press = held > 0 ? 1 : beat < 1 ? Mathf.Sin(beat * Mathf.PI) : 0;
            key.rectTransform.localScale = Vector3.one * (1 - .1f * press);
        }

        // Follows the device in use, so the sprite changes as soon as a gamepad is picked up.
        private void Refresh()
        {
            shownKey = Key;
            key.sprite = Level03PresentationAssets.Load()?.KeyIcon(shownKey);
            key.enabled = key.sprite;
            // PlayStation keys have no sprite yet; their name is the only thing left to show.
            keyName.text = key.enabled ? "" : shownKey;
            if (ring) return;
            // The space bar is much wider than a letter key.
            float keyWidth = key.enabled ? size * key.sprite.rect.width / key.sprite.rect.height : size;
            float iconWidth = action.rectTransform.sizeDelta.x, width = keyWidth + size * (wide ? .2f : .04f) + iconWidth;
            ((RectTransform)transform).sizeDelta = new Vector2(width, size);
            key.rectTransform.sizeDelta = new Vector2(keyWidth, size);
            key.rectTransform.anchoredPosition = keyName.rectTransform.anchoredPosition = new Vector2((keyWidth - width) * .5f, 0);
            action.rectTransform.anchoredPosition = new Vector2((width - iconWidth) * .5f, wide ? size * .1f : 0);
        }
    }
}
