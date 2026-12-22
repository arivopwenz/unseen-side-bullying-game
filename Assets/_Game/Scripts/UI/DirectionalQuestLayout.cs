using TMPro;
using BullyingGame.UI;
using UnityEngine;
using UnityEngine.UI;

namespace BullyingGame.LevelOne
{
    public sealed class DirectionalQuestLayout : MonoBehaviour
    {
        [SerializeField] private RectTransform layout;
        [SerializeField] private TMP_Text secondsLabel;
        [SerializeField] private Image[] hearts = new Image[0];
        [SerializeField] private Color highlight = new Color32(255, 210, 102, 255);
        [SerializeField] private Color highlightText = new Color32(20, 35, 48, 255);
        [SerializeField] private Color timerFull = new Color32(92, 232, 104, 255);
        [SerializeField] private Color timerEmpty = new Color32(231, 63, 66, 255);

        internal Color Highlight => highlight;
        internal Color HighlightText => highlightText;
        internal Color TimerFull => timerFull;
        internal Color TimerEmpty => timerEmpty;

        [SerializeField] private Vector2 dialogueOffset;
        internal Vector2 DialogueOffset => dialogueOffset;
        internal void Hide() => transform.parent.gameObject.SetActive(false);

        internal void UpdateClock(ResponseArt ring, float fraction, float remaining)
        {
            ring.SetCountdown(fraction);
            ring.color = Color.Lerp(timerEmpty, timerFull, Mathf.InverseLerp(3, 11, remaining));
            if (secondsLabel)
            {
                secondsLabel.SetText("{0}", Mathf.Ceil(remaining));
                secondsLabel.color = remaining <= 6 ? timerEmpty : Color.white;
            }
        }

        internal RectTransform Show(string[] answers, int lives, bool timed, bool confirmOnly,
            out Graphic[] cards, out TMP_Text[] labels, out Graphic timer)
        {
            var content = layout;
            for (int i = 0; i < hearts.Length; i++)
            {
                hearts[i].gameObject.SetActive(timed && lives >= 0);
                hearts[i].color = i < lives ? Color.white : new Color32(56, 56, 56, 255);
            }

            content.Find("Petunjuk").GetComponent<TMP_Text>().text =
                confirmOnly ? $"[{StoryInput.TalkKey}] Konfirmasi" :
                timed && (hearts.Length > 0 || lives < 0) ? "Tombol panah atau analog kanan" :
                timed ? $"Tombol panah atau analog kanan  •  Nyawa {lives}/3" : $"Geser mouse atau stik kanan  •  [{StoryInput.TalkKey}] Konfirmasi";
            var directions = new[] { "Atas", "Kiri", "Kanan", "Bawah" };
            var arrows = new[] { "↑", "←", "→", "↓" };
            cards = new Graphic[directions.Length];
            labels = new TMP_Text[directions.Length];
            for (int i = 0; i < directions.Length; i++)
            {
                var tile = content.Find(directions[i]);
                cards[i] = tile.GetComponent<Graphic>();
                labels[i] = tile.GetComponentInChildren<TMP_Text>(true);
                tile.gameObject.SetActive(!string.IsNullOrEmpty(answers[i]));
                labels[i].text = confirmOnly || tile.Find("Arah") != null
                    ? answers[i] : arrows[i] + "  " + answers[i];
            }
            timer = content.Find("Timer/Isi").GetComponent<Graphic>();
            timer.transform.parent.gameObject.SetActive(timed);
            content.gameObject.SetActive(true);
            transform.parent.gameObject.SetActive(true);
            gameObject.SetActive(true);
            return content;
        }
    }
}
