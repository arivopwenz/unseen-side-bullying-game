using TMPro;
using BullyingGame.UI;
using UnityEngine;
using UnityEngine.UI;

namespace BullyingGame.LevelOne
{
    public partial class LevelOneView
    {
        RectTransform stealth, attention, searchTrack;
        TMP_Text suspicionText, stealthHint, alertSign;
        Image suspicionFill, searchFill, alertBack;
        readonly Image[] shelfChips = new Image[4];
        readonly TMP_Text[] shelfNumbers = new TMP_Text[4];
        readonly RectTransform[] checkMarks = new RectTransform[4];
        int lastMask = -1;
        static readonly Color32 SearchInk = new(17, 38, 73, 238);
        static readonly Color32 SearchGold = new(255, 206, 75, 255);
        static readonly Color32 SearchMint = new(100, 225, 184, 255);

        void BuildSearchHud()
        {
            stealth = Panel(questLayer, "Patroli perpustakaan", new Vector2(205,-104), new Vector2(348,148));
            stealth.anchorMin = stealth.anchorMax = Vector2.up;
            stealth.GetComponent<Image>().color = SearchInk;
            TMP_Text Label(Transform parent, string title, Vector2 offset, float size)
            {
                var label = Text(parent, title, "", offset, new Vector2(336, 35), size);
                label.font = questMessage.font;
                label.alignment = TextAlignmentOptions.Center;
                label.raycastTarget = false;
                return label;
            }
            Image Bar(RectTransform root)
            {
                var fill = Panel(root, "Isi", Vector2.zero, root.sizeDelta);
                fill.pivot = fill.anchorMin = fill.anchorMax = new Vector2(0,.5f);
                return fill.GetComponent<Image>();
            }
            suspicionText = Label(stealth, "Kecurigaan", new Vector2(0,48), 26);
            var line = Panel(stealth, "Meter", new Vector2(0,25), new Vector2(304,8));
            line.GetComponent<Image>().color = new Color32(67,93,135,255);
            suspicionFill = Bar(line);
            stealthHint = Label(stealth, "Petunjuk", new Vector2(0,2), 20);
            stealthHint.enableAutoSizing = true;
            stealthHint.fontSizeMin = 16;
            stealthHint.fontSizeMax = 21;
            for (int i = 0; i < 4; i++)
            {
                var chip = Panel(stealth, "Rak " + (i+1), new Vector2(-117+i*78,-39), new Vector2(70,36));
                shelfChips[i] = chip.GetComponent<Image>();
                shelfNumbers[i] = Label(chip,"Status",Vector2.zero,19);
                var mark = checkMarks[i] = StoryOverlay.Rect(chip, "Selesai", new Vector2(21,0), new Vector2(20,20));
                var tail = Panel(mark, "Pendek", new Vector2(-5,-2), new Vector2(9,4));
                var tip = Panel(mark, "Panjang", new Vector2(3,0), new Vector2(16,4));
                tail.localRotation = Quaternion.Euler(0,0,-45);
                tip.localRotation = Quaternion.Euler(0,0,50);
                tail.GetComponent<Image>().color = tip.GetComponent<Image>().color = SearchInk;
            }
            searchTrack = Panel(stealth, "Periksa rak", new Vector2(0,-69), new Vector2(348,8));
            searchFill = Bar(searchTrack);
            searchFill.color = SearchGold;
            attention = Panel(stealth,"Perhatian Memet",Vector2.zero,new Vector2(44,46));
            alertBack = attention.GetComponent<Image>();
            alertSign = Label(attention,"Tanda",Vector2.zero,38);
            foreach (var graphic in stealth.GetComponentsInChildren<Graphic>()) graphic.raycastTarget = false;
        }

        void UpdateSearchHud(LevelOneDayTwoFlow flow, bool modalOpen)
        {
            if (!flow.Patrolling || modalOpen)
            {
                if (stealth) stealth.gameObject.SetActive(false);
                return;
            }
            if (!stealth) BuildSearchHud();
            stealth.gameObject.SetActive(true);
            var risk = flow.Suspicion;
            var tint = risk > 60 ? new Color32(255,104,82,255) : risk > 30 ? SearchGold : SearchMint;
            suspicionText.SetText("Kecurigaan Memet  {0}%", risk);
            suspicionText.color = suspicionFill.color = tint;
            suspicionFill.rectTransform.localScale = new Vector3(risk * .01f, 1, 1);
            stealthHint.text = flow.SearchHint;
            stealthHint.color = flow.GuardAlert ? SearchGold : Color.white;
            searchTrack.gameObject.SetActive(flow.SearchFraction > 0);
            searchFill.rectTransform.localScale = new Vector3(flow.SearchFraction,1,1);
            int mask = flow.CheckedShelves | (flow.SuggestedShelf + 1) << 4;
            if (mask != lastMask)
            {
                lastMask = mask;
                for (int i = 0; i < 4; i++)
                {
                    bool done = (mask & (1 << i)) != 0;
                    bool near = flow.SuggestedShelf == i;
                    shelfChips[i].color = done ? SearchMint : near ? SearchGold : new Color32(48,77,120,255);
                    checkMarks[i].gameObject.SetActive(done);
                    shelfNumbers[i].rectTransform.anchoredPosition = done ? new Vector2(-10,0) : Vector2.zero;
                    shelfNumbers[i].SetText("Rak {0}", i+1);
                    shelfNumbers[i].color = done || near ? SearchInk : Color.white;
                }
            }
            var cam = UnityEngine.Camera.main;
            var actor = flow.ActivePursuer;
            bool show = false;
            if (actor && cam && flow.GuardAlert)
            {
                var screen = cam.WorldToScreenPoint(actor.position + Vector3.up * 2.15f);
                if (screen.z > 0 && RectTransformUtility.ScreenPointToLocalPointInRectangle(stealth, screen, null, out var p))
                {
                    attention.anchoredPosition = p;
                    alertBack.color = Color.Lerp(SearchGold, new Color32(234,70,65,255), flow.Detection);
                    alertSign.color = SearchInk;
                    alertSign.text = flow.Detection > .65f ? "!" : "?";
                    show = true;
                }
            }
            attention.gameObject.SetActive(show);
        }
    }
}
