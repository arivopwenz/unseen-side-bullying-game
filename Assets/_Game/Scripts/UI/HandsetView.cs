using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BullyingGame.UI
{
    // The mesh and display use the same design units. The glass faces local -Z.
    internal static class HandsetView
    {
        internal static readonly Vector2 DisplaySize = new(536, 898);

        internal static void Fit(Transform body, RectTransform screen, float scale, string clock)
        {
            var model = Object.Instantiate(Resources.Load<GameObject>("Handset"), body, false);
            model.transform.localScale = Vector3.one * scale;
            var status = StoryOverlay.Rect(screen, "Status perangkat", Vector2.zero, DisplaySize);
            status.SetAsLastSibling();
            var time = Label(status, clock, 423, 22, Color.white);
            time.rectTransform.anchoredPosition = new Vector2(-180, 423);
            time.rectTransform.sizeDelta = new Vector2(104, 36);
            for (int i = 0; i < 4; i++)
                Bar(status, 151 + i * 7, 417 + i * 2, 5, 6 + i * 4, Color.white);
            Bar(status, 206, 423, 37, 18, Color.white);
            Bar(status, 226, 423, 3, 8, Color.white);
            Bar(status, 206, 423, 33, 14, new Color32(24, 34, 50, 255));
            Bar(status, 202, 423, 22, 10, Color.white);
            Bar(status, 0, -428, 136, 6, new Color32(224, 235, 244, 255));
        }

        internal static void FitChat(Transform body, bool aji)
        {
            var canvas = body.GetComponentInChildren<Canvas>(true);
            if (!canvas) return;
            var frame = canvas.transform.GetChild(0);
            var screen = frame.Find("Layar") as RectTransform;
            if (!screen) return;
            foreach (string name in new[] { "Bayangan", "Rangka", "Bezel", "Layar/Earpiece", "Layar/Home Indicator" })
                frame.Find(name)?.gameObject.SetActive(false);
            screen.GetComponent<Image>().sprite = null;
            Fit(body, screen, canvas.transform.localScale.x, aji ? "16:32" : "16:30");
            var header = screen.Find("Grup Kelas/Header");
            if (header)
            {
                header.GetComponent<Image>().color = new Color32(30, 71, 82, 255);
                header.Find("Ikon Grup").GetComponent<Image>().color = new Color32(44, 137, 140, 255);
            }
        }

        private static void Bar(RectTransform parent, float x, float y, float w, float h, Color color)
        {
            var bar = StoryOverlay.Rect(parent, "Detail", new Vector2(x, y), new Vector2(w, h));
            var image = bar.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
        }

        internal static TMP_Text Label(RectTransform parent, string value, float y, float size, Color color)
        {
            var label = StoryOverlay.Text(parent, value, value, Vector2.up * y, new Vector2(510, size * 1.5f), size);
            label.alignment = TextAlignmentOptions.Center;
            label.color = color;
            label.fontStyle = FontStyles.Bold;
            return label;
        }
    }
}
