using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BullyingGame.UI
{
    internal sealed class EpilogueEnding
    {
        private readonly CanvasGroup sky, photo, heading, finish;
        private readonly TMP_Text reflection;
        private static readonly Color32 Ink = new(40, 28, 69, 255);
        private static readonly Color32 Cream = new(255, 249, 224, 255);

        internal EpilogueEnding(Transform root, TMP_Text title, TMP_Text message)
        {
            var assets = Level03PresentationAssets.Load();
            var scene = StoryOverlay.Rect(root, "Senja di sekolah", Vector2.zero, Vector2.zero);
            scene.anchorMin = Vector2.zero;
            scene.anchorMax = Vector2.one;
            scene.SetSiblingIndex(title.transform.GetSiblingIndex());
            scene.gameObject.AddComponent<EpilogueSunset>().raycastTarget = false;
            sky = scene.gameObject.AddComponent<CanvasGroup>();
            sky.blocksRaycasts = false;
            sky.alpha = 0;
            var picture = Resources.Load<Texture2D>("ChapterFiveOpening");
            if (picture) photo = ClassPhoto(scene, picture);

            string[] words = title.text.Split('—');
            float x = picture ? -431 : 0;
            var logo = assets?.ChapterLogo;
            if (logo)
            {
                var mark = StoryOverlay.Rect(scene, "Logo Unseen Side", new Vector2(x, 310), new Vector2(535, 340));
                var image = mark.gameObject.AddComponent<Image>();
                image.sprite = logo;
                image.preserveAspect = true;
                image.raycastTarget = false;
                heading = mark.gameObject.AddComponent<CanvasGroup>();
            }
            else
            {
                var fallback = StoryOverlay.Text(scene, "Nama game", "", Vector2.zero, Vector2.zero);
                heading = Lettering(scene, fallback, assets?.SpeakerFont, words[0].Trim(),
                    new Vector2(x, 302), 818, 156, Cream, new Color32(255, 224, 181, 255));
            }
            finish = Lettering(scene, title, assets?.SpeakerFont, words.Length > 1 ? words[1].Trim() : "TAMAT",
                new Vector2(x, logo ? 32 : 119), 774, logo ? 232 : 265,
                new Color32(255, 238, 105, 255), new Color32(255, 159, 41, 255));
            reflection = message;
            if (reflection)
            {
                reflection.rectTransform.anchoredPosition = new Vector2(0, -240);
                reflection.rectTransform.sizeDelta = new Vector2(1470, 94);
                reflection.color = Cream;
                if (assets?.ObjectiveFont) reflection.font = assets.ObjectiveFont;
                reflection.enableAutoSizing = true;
                reflection.fontSizeMin = 30;
                reflection.fontSizeMax = 40;
            }
            Reveal(0);
        }

        private static CanvasGroup ClassPhoto(Transform parent, Texture2D picture)
        {
            var frame = StoryOverlay.Rect(parent, "Foto perpisahan", new Vector2(445, 147), new Vector2(780, 474));
            void Strip(string name, Vector2 position, Vector2 size, Color32 color, float angle = 0)
            {
                var strip = StoryOverlay.Rect(frame, name, position, size);
                strip.localRotation = Quaternion.Euler(0, 0, angle);
                strip.gameObject.AddComponent<Image>().color = color;
            }
            Strip("Bayangan", new Vector2(9, -16), frame.sizeDelta, new Color32(41, 24, 59, 123));
            Strip("Kertas foto", Vector2.zero, frame.sizeDelta, Cream);
            var print = StoryOverlay.Rect(frame, "Di gerbang", new Vector2(0, 25), new Vector2(734, 367));
            print.gameObject.AddComponent<RawImage>().texture = picture;
            Strip("Selotip", new Vector2(-24, 231), new Vector2(233, 66), new Color32(255, 204, 119, 208), 9);
            var pen = new Color32(204, 91, 79, 255);
            for (int i = -1; i <= 1; i += 2)
            {
                Strip("Garis", new Vector2(i * 101, -196), new Vector2(116, 3), pen);
                Strip("Hati", new Vector2(i * 7, -196), new Vector2(19, 32), pen, -i * 45);
            }
            return frame.gameObject.AddComponent<CanvasGroup>();
        }

        private static CanvasGroup Lettering(Transform parent, TMP_Text face, TMP_FontAsset font, string value,
            Vector2 pos, float width, float size, Color32 top, Color32 bottom)
        {
            var row = StoryOverlay.Rect(parent, value, pos, new Vector2(width, size * 1.4f));
            row.localRotation = Quaternion.Euler(0, 0, 4);
            var shade = StoryOverlay.Text(row, "Bayangan", value, new Vector2(0, -size * .065f), row.sizeDelta);
            face.rectTransform.SetParent(row, false);
            face.rectTransform.anchoredPosition = Vector2.zero;
            face.rectTransform.sizeDelta = row.sizeDelta;
            foreach (var label in new[] { shade, face })
            {
                if (font) label.font = font;
                label.text = value;
                label.alignment = TextAlignmentOptions.Midline;
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.enableAutoSizing = true;
                label.fontSizeMin = size * .55f;
                label.fontSizeMax = size;
                label.outlineColor = Ink;
                label.outlineWidth = label == shade ? .27f : .19f;
                label.fontMaterial.EnableKeyword("OUTLINE_ON");
                label.UpdateMeshPadding();
            }
            shade.color = Ink;
            face.color = Color.white;
            face.enableVertexGradient = true;
            face.colorGradient = new VertexGradient(top, top, bottom, bottom);
            return row.gameObject.AddComponent<CanvasGroup>();
        }

        internal void FadeSky(float alpha) => sky.alpha = alpha;

        internal void Reveal(float t)
        {
            float a = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, .56f, t));
            float b = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.25f, .86f, t));
            heading.alpha = a;
            heading.transform.localScale = Vector3.one * Mathf.Lerp(.84f, 1, a);
            finish.alpha = b;
            finish.transform.localScale = Vector3.one * (1 + .19f * (1 - b) - .085f * Mathf.Sin(b * Mathf.PI));
            if (photo)
            {
                photo.alpha = a;
                photo.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(4, -5, a));
            }
            if (reflection) reflection.alpha = Mathf.InverseLerp(.56f, 1, t);
        }
    }
}
