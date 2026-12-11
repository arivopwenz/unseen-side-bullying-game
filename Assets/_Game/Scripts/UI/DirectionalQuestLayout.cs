using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BullyingGame.LevelOne
{
    public sealed class DirectionalQuestLayout : MonoBehaviour
    {
        [SerializeField] private RectTransform layout;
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

        internal RectTransform Show(string[] answers, int lives, bool timed, bool confirmOnly,
            out Image[] cards, out TMP_Text[] labels, out Image timer)
        {
            var content = layout;
            content.Find("Petunjuk").GetComponent<TMP_Text>().text =
                confirmOnly ? "[E] Konfirmasi" :
                timed ? $"Geser mouse  •  [E] Konfirmasi  •  Nyawa {lives}/3" : "Geser mouse ke atas atau bawah  •  [E] Konfirmasi";
            var directions = new[] { "Atas", "Kiri", "Kanan", "Bawah" };
            var arrows = new[] { "↑", "←", "→", "↓" };
            cards = new Image[directions.Length];
            labels = new TMP_Text[directions.Length];
            for (int i = 0; i < directions.Length; i++)
            {
                var tile = content.Find(directions[i]);
                cards[i] = tile.GetComponent<Image>();
                labels[i] = tile.GetComponentInChildren<TMP_Text>(true);
                tile.gameObject.SetActive(!string.IsNullOrEmpty(answers[i]));
                labels[i].text = confirmOnly ? answers[i] : arrows[i] + "  " + answers[i];
            }
            timer = content.Find("Timer/Isi").GetComponent<Image>();
            timer.transform.parent.gameObject.SetActive(timed);
            content.gameObject.SetActive(true);
            transform.parent.gameObject.SetActive(true);
            gameObject.SetActive(true);
            return content;
        }
    }
}
