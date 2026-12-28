using BullyingGame.Events;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BullyingGame.UI
{
    internal sealed class ClassroomDuelView
    {
        private readonly GameObject root;
        private readonly TMP_Text objective, clock, feedback, exitLabel, countdown;
        private readonly RectTransform choices;
        private readonly TMP_Text[] answerLabels;
        private readonly WordResultTile[] answerCards;
        private readonly RectTransform responseFill, dodgeCard;
        private readonly TMP_Text dodgeHeading, dodgeInstruction;
        private readonly TMP_Text[] buttonLabels = new TMP_Text[3];
        private readonly DodgeSequenceBar sequenceBar;
        private readonly RectTransform escapeCard;
        private readonly TMP_Text escapeLabel;
        private readonly Image escapeIcon, escapeAction;
        private readonly DodgeTimerRing escapeRing;
        private readonly PushBar escapeBar;
        private readonly KeyHint pushHint, exitHint;
        private int shownPresses;
        private float pressKick;
        private readonly Image[] lifePips;
        private readonly DuelImpactGraphic impactGraphic;
        private readonly RectTransform impactRect;
        private readonly Color gold = new Color32(255, 214, 112, 255);

        internal ClassroomDuelView(Transform parent, int maxLives, Sprite heartIcon)
        {
            root = new GameObject("Chapter 2 duel HUD", typeof(Canvas), typeof(CanvasScaler));
            root.transform.SetParent(parent, false);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 320;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;

            var assets = Level03PresentationAssets.Load();
            var status = Backdrop(root.transform, "Status", new Vector2(0, -32), new Vector2(880, 88));
            status.anchorMin = status.anchorMax = new Vector2(.5f, 1);
            status.pivot = new Vector2(.5f, 1);
            if (assets != null && assets.ObjectiveBackground != null)
            {
                var background = status.GetComponent<Image>();
                background.sprite = assets.ObjectiveBackground;
                background.color = Color.white;
                Backdrop(status, "Kontras", Vector2.zero, new Vector2(870, 56));
            }
            clock = Text(status, "Waktu", Vector2.left * 345, new Vector2(160, 50), 32);
            clock.color = gold;
            objective = Text(status, "Tujuan", Vector2.right * 70, new Vector2(670, 50), 30);
            objective.enableAutoSizing = true;
            objective.fontSizeMin = 20;
            objective.fontSizeMax = 30;
            if (assets != null && assets.SpeakerFont != null) clock.font = assets.SpeakerFont;
            if (assets != null && assets.ObjectiveFont != null) objective.font = assets.ObjectiveFont;

            var lifePanel = StoryOverlay.Rect(root.transform, "Nyawa Aji", new Vector2(39, -40),
                new Vector2(64 * maxLives, 60));
            lifePanel.anchorMin = lifePanel.anchorMax = new Vector2(0, 1);
            lifePanel.pivot = new Vector2(0, 1);
            lifePips = new Image[maxLives];
            for (int i = 0; i < lifePips.Length; i++)
            {
                var heart = KeyIcon(lifePanel, new Vector2(32 + 64 * i, 0), new Vector2(62, 56));
                heart.name = "HP " + (i + 1);
                heart.sprite = heartIcon;
                heart.rectTransform.anchorMin = heart.rectTransform.anchorMax = new Vector2(0, .5f);
                var shadow = heart.gameObject.AddComponent<Shadow>();
                shadow.effectColor = new Color32(10, 24, 55, 175);
                shadow.effectDistance = new Vector2(1, -4);
                lifePips[i] = heart;
            }
            SetLives(maxLives);

            var prompt = Backdrop(root.transform, "Petunjuk", Vector2.up * 55, new Vector2(810, 58));
            prompt.anchorMin = prompt.anchorMax = new Vector2(.5f, 0);
            feedback = Text(prompt, "Aksi", Vector2.zero, new Vector2(780, 54), 28);
            if (assets != null && assets.ObjectiveFont != null) feedback.font = assets.ObjectiveFont;
            feedback.enableAutoSizing = true;
            feedback.fontSizeMin = 20;
            feedback.fontSizeMax = 28;

            var ready = StoryOverlay.Rect(root.transform, "Hitung mundur", Vector2.down * 245, new Vector2(142, 134));
            var tile = ready.gameObject.AddComponent<WordResultTile>();
            tile.Style = WordResultTile.TileStyle.Continue;
            tile.raycastTarget = false;
            countdown = Text(ready, "Detik", Vector2.up * 4, new Vector2(120, 118), 88);
            if (assets != null && assets.SpeakerFont != null) countdown.font = assets.SpeakerFont;
            countdown.color = new Color32(14, 38, 78, 255);
            ready.gameObject.SetActive(false);

            exitLabel = Text(root.transform, "Penanda pintu", Vector2.zero, new Vector2(186, 50), 24);
            exitLabel.color = gold;
            exitLabel.gameObject.SetActive(false);

            dodgeCard = StoryOverlay.Rect(root.transform, "QTE Hindar", new Vector2(0, -245), new Vector2(856, 238));
            var paper = dodgeCard.gameObject.AddComponent<WordResultTile>();
            paper.Style = WordResultTile.TileStyle.Paper;
            paper.raycastTarget = false;
            sequenceBar = StoryOverlay.Rect(dodgeCard, "Urutan dan waktu", Vector2.zero, dodgeCard.sizeDelta)
                .gameObject.AddComponent<DodgeSequenceBar>();
            sequenceBar.raycastTarget = false;
            for (int i = 0; i < buttonLabels.Length; i++)
            {
                buttonLabels[i] = Text(dodgeCard, "Tombol " + (i + 1), Vector2.zero, new Vector2(96, 90), 52);
                if (assets != null && assets.SpeakerFont != null) buttonLabels[i].font = assets.SpeakerFont;
            }
            dodgeHeading = Text(dodgeCard, "Aksi", new Vector2(-194, 53), new Vector2(390, 58), 39);
            dodgeInstruction = Text(dodgeCard, "Kontrol", new Vector2(-194, -3), new Vector2(380, 52), 29);
            dodgeInstruction.color = new Color32(35, 76, 133, 255);
            if (assets != null && assets.SpeakerFont != null) dodgeHeading.font = assets.SpeakerFont;
            if (assets != null && assets.ObjectiveFont != null) dodgeInstruction.font = assets.ObjectiveFont;
            dodgeHeading.enableAutoSizing = dodgeInstruction.enableAutoSizing = true;
            dodgeHeading.fontSizeMin = 26;
            dodgeHeading.fontSizeMax = 39;
            dodgeInstruction.fontSizeMin = 20;
            dodgeInstruction.fontSizeMax = 29;
            dodgeCard.gameObject.SetActive(false);

            impactRect = StoryOverlay.Rect(root.transform, "Benturan", Vector2.zero, new Vector2(150, 150));
            impactGraphic = impactRect.gameObject.AddComponent<DuelImpactGraphic>();
            impactGraphic.raycastTarget = false;
            impactRect.gameObject.SetActive(false);

            escapeCard = StoryOverlay.Rect(root.transform, "QTE Lepas Pegangan", new Vector2(0, -330), new Vector2(560, 280));
            // The key to tap, then what it does inside the time ring. The bar fills with every press.
            escapeRing = StoryOverlay.Rect(escapeCard, "Sisa waktu", new Vector2(132, 34), new Vector2(188, 188))
                .gameObject.AddComponent<DodgeTimerRing>();
            escapeRing.raycastTarget = false;
            escapeIcon = KeyIcon(escapeCard, new Vector2(-118, 34), new Vector2(270, 104));
            escapeLabel = Text(escapeCard, "Nama tombol", new Vector2(-118, 34), new Vector2(240, 80), 44);
            escapeLabel.color = gold;
            escapeAction = KeyIcon(escapeCard, new Vector2(132, 34), new Vector2(124, 96));
            escapeAction.sprite = assets != null ? assets.PushIcon : null;
            escapeAction.enabled = escapeAction.sprite;
            escapeBar = StoryOverlay.Rect(escapeCard, "Tenaga dorong", new Vector2(0, -98), new Vector2(460, 36))
                .gameObject.AddComponent<PushBar>();
            escapeBar.raycastTarget = false;
            escapeCard.gameObject.SetActive(false);

            pushHint = KeyHint.Push(root.transform, 88);
            exitHint = KeyHint.Exit(root.transform, 88);
            foreach (var hint in new[] { pushHint, exitHint })
            {
                var rect = (RectTransform)hint.transform;
                rect.anchorMin = rect.anchorMax = new Vector2(.5f, 0);
                rect.anchoredPosition = new Vector2(0, 104);
                hint.gameObject.SetActive(false);
            }

            choices = StoryOverlay.Rect(root.transform, "Respons Raka", new Vector2(0, -210), new Vector2(1180, 290));
            choices.gameObject.AddComponent<WordResultTile>().Style = WordResultTile.TileStyle.Dialogue;
            var question = Text(choices, "Raka", Vector2.up * 89, new Vector2(1090, 48), 30);
            question.text = "Raka menoleh. Apa respons Aji?";
            answerLabels = new TMP_Text[3];
            answerCards = new WordResultTile[3];
            for (int i = 0; i < answerLabels.Length; i++)
            {
                var card = StoryOverlay.Rect(choices, "Pilihan " + (i + 1), new Vector2((i - 1) * 372, -4), new Vector2(350, 118));
                answerCards[i] = card.gameObject.AddComponent<WordResultTile>();
                answerCards[i].Style = WordResultTile.TileStyle.Paper;
                answerLabels[i] = Text(card, "Jawaban", Vector2.up * 5, new Vector2(312, 78), 28);
                answerLabels[i].enableAutoSizing = true;
                answerLabels[i].fontSizeMin = 20;
                answerLabels[i].fontSizeMax = 28;
                answerLabels[i].color = new Color32(16, 39, 79, 255);
            }
            var bar = Backdrop(choices, "Waktu respons", Vector2.down * 92, new Vector2(420, 8));
            responseFill = StoryOverlay.Rect(bar, "Isi", Vector2.zero, new Vector2(420, 8));
            responseFill.anchorMin = responseFill.anchorMax = new Vector2(0, .5f);
            responseFill.pivot = new Vector2(0, .5f);
            responseFill.GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
            responseFill.gameObject.AddComponent<Image>().color = gold;
            choices.gameObject.SetActive(false);
            root.SetActive(false);
        }

        internal void Show(bool visible) => root.SetActive(visible);

        internal void Countdown(int seconds)
        {
            countdown.transform.parent.gameObject.SetActive(seconds > 0);
            countdown.text = seconds.ToString();
        }

        internal void Status(float time, string goal, string action, bool cue)
        {
            pushHint.gameObject.SetActive(false);
            exitHint.gameObject.SetActive(false);
            // A negative time hides the clock while the round is on hold.
            clock.text = time < 0f ? "" : Mathf.CeilToInt(time).ToString("00") + " dtk";
            objective.text = goal;
            feedback.transform.parent.gameObject.SetActive(!string.IsNullOrEmpty(action));
            feedback.text = action;
            feedback.color = cue ? gold : Color.white;
        }

        // Call after Status, which clears both.
        internal void ShowPush() => pushHint.gameObject.SetActive(true);
        internal void ShowExit() => exitHint.gameObject.SetActive(true);

        internal void HideBattlePrompts()
        {
            pushHint.gameObject.SetActive(false);
            exitHint.gameObject.SetActive(false);
            clock.transform.parent.gameObject.SetActive(false);
            feedback.transform.parent.gameObject.SetActive(false);
            choices.gameObject.SetActive(false);
            exitLabel.gameObject.SetActive(false);
        }

        internal void HideDodgePrompt() => dodgeCard.gameObject.SetActive(false);

        internal void DodgePrompt(DodgeCombo combo, float timeLeft, bool gamepad)
        {
            dodgeCard.gameObject.SetActive(true);
            bool success = combo.Result == DodgeResult.Success;
            bool missed = combo.Result == DodgeResult.Late || combo.Result == DodgeResult.WrongKey;
            dodgeHeading.text = combo.Result switch
            {
                DodgeResult.Success => "Berhasil menghindar!",
                DodgeResult.WrongKey => "Kombinasi keliru!",
                DodgeResult.Late => "Waktu habis!",
                _ => "Hindari pukulan!"
            };
            dodgeHeading.color = success ? new Color32(14, 112, 83, 255) : missed ?
                new Color32(185, 51, 38, 255) : DodgeSequenceBar.Navy;
            dodgeInstruction.text = success ? "Tetap jaga jarak." : missed ? "Coba lagi saat diserang." : "Tekan kombinasi tombol!";
            for (int i = 0; i < buttonLabels.Length; i++)
            {
                var label = buttonLabels[i];
                bool visible = i < combo.Sequence.Length;
                label.gameObject.SetActive(visible);
                if (!visible) continue;
                int index = DodgeCombo.Buttons.IndexOf(combo.Sequence[i]);
                string key = gamepad ? DodgeCombo.Buttons : DodgeCombo.Keys;
                label.text = key[index].ToString();
                label.color = i == combo.Completed && !missed ? DodgeSequenceBar.Navy : Color.white;
                label.rectTransform.anchoredPosition = new Vector2(DodgeSequenceBar.Center(i, combo.Sequence.Length), 27);
            }
            sequenceBar.Show(combo, timeLeft, gamepad);
        }

        internal void SetLives(int lives)
        {
            for (int i = 0; i < lifePips.Length; i++)
                lifePips[i].color = i < lives ? Color.white : new Color32(56, 56, 56, 255);
        }

        internal void EscapePrompt(string key, int presses, int required, float elapsed, Sprite icon = null)
        {
            escapeCard.gameObject.SetActive(key != null);
            if (key == null) return;
            escapeIcon.sprite = icon;
            escapeIcon.enabled = icon != null;
            escapeLabel.text = icon != null ? "" : key;
            if (presses > shownPresses) pressKick = 1f;
            shownPresses = presses;
            pressKick = Mathf.MoveTowards(pressKick, 0f, Time.unscaledDeltaTime * 7f);
            // The key keeps tapping by itself, so it reads as "press again and again".
            float tap = Mathf.Abs(Mathf.Sin(Time.unscaledTime * 11f));
            escapeIcon.rectTransform.localScale = Vector3.one * (1f - .13f * tap);
            escapeAction.rectTransform.localScale = Vector3.one * (1f + .16f * pressKick);
            escapeRing.EscapeTime(elapsed);
            escapeBar.Fill(presses / (float)required);
        }

        internal void Impact(Vector3? point, float strength)
        {
            var camera = point.HasValue ? UnityEngine.Camera.main : null;
            impactRect.gameObject.SetActive(camera != null);
            if (camera == null) return;
            Vector3 screen = camera.WorldToViewportPoint(point.Value);
            if (screen.z <= 0f) { impactRect.gameObject.SetActive(false); return; }
            impactRect.anchorMin = impactRect.anchorMax = new Vector2(screen.x, screen.y);
            impactGraphic.Strength(strength);
        }

        internal void TrackExit(Vector3? point, float distance)
        {
            var camera = point.HasValue ? UnityEngine.Camera.main : null;
            bool visible = point.HasValue && camera != null;
            exitLabel.gameObject.SetActive(visible);
            if (!visible) return;
            Vector3 screen = camera.WorldToViewportPoint(point.Value + Vector3.up * 1.45f);
            if (screen.z < 0f) screen.x = screen.x > .5f ? 0f : 1f;
            var rect = exitLabel.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(Mathf.Clamp(screen.x, .085f, .915f),
                Mathf.Clamp(screen.y, .15f, .82f));
            exitLabel.text = "Pintu • " + Mathf.CeilToInt(distance) + " m";
        }

        internal void SetChoices(string[] answers)
        {
            choices.gameObject.SetActive(answers != null);
            if (answers == null) return;
            for (int i = 0; i < answers.Length; i++) answerLabels[i].text = answers[i];
        }

        internal void Highlight(int selected, float remaining)
        {
            for (int i = 0; i < answerLabels.Length; i++)
            {
                var style = i == selected ? WordResultTile.TileStyle.Continue : WordResultTile.TileStyle.Paper;
                if (answerCards[i].Style == style) continue;
                answerCards[i].Style = style;
                answerCards[i].SetVerticesDirty();
            }
            responseFill.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, Mathf.Clamp01(remaining) * 420f);
        }

        private static Image KeyIcon(Transform parent, Vector2 position, Vector2 size)
        {
            var icon = StoryOverlay.Rect(parent, "Ikon tombol", position, size).gameObject.AddComponent<Image>();
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            return icon;
        }

        private static RectTransform Backdrop(Transform parent, string name, Vector2 position, Vector2 size)
        {
            var panel = StoryOverlay.Rect(parent, name, position, size);
            var image = panel.gameObject.AddComponent<Image>();
            image.color = new Color32(13, 32, 65, 226);
            image.raycastTarget = false;
            return panel;
        }

        private static TMP_Text Text(Transform parent, string name, Vector2 position, Vector2 size, int pointSize)
        {
            var text = StoryOverlay.Text(parent, name, "", position, size, pointSize);
            text.alignment = TextAlignmentOptions.Center;
            var font = Level03PresentationAssets.Load()?.ObjectiveFont;
            if (font) text.font = font;
            return text;
        }
    }

    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class DodgeSequenceBar : MaskableGraphic
    {
        internal static readonly Color32 Navy = new Color32(14, 38, 78, 255);
        private static readonly Color32 Gold = new Color32(255, 211, 74, 255);
        private static readonly Color32 Green = new Color32(14, 133, 94, 255);
        private static readonly Color32 Red = new Color32(201, 62, 44, 255);
        private DodgeCombo combo;
        private float timeLeft;
        private bool gamepad;

        internal static float Center(int index, int count) => 194 + (index - (count - 1) * .5f) * 137;

        internal void Show(DodgeCombo current, float time, bool pad)
        {
            combo = current;
            timeLeft = time;
            gamepad = pad;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (combo == null) return;
            int count = combo.Sequence.Length;
            bool missed = combo.Result == DodgeResult.WrongKey || combo.Result == DodgeResult.Late;
            for (int i = 0; i < count; i++)
            {
                float x = Center(i, count);
                bool current = i == combo.Completed;
                float size = current ? 104 : 92;
                Color32 fill = i < combo.Completed ? Green : current ? (missed ? Red : Gold) : new Color32(64, 90, 123, 255);
                RoundMesh.Round(mesh, x, 24, size, size, gamepad ? size / 2 : 20, Navy);
                RoundMesh.Round(mesh, x, 27, size - 10, size - 10, gamepad ? (size - 10) / 2 : 16, fill);
                if (i == count - 1) continue;
                int tip = mesh.currentVertCount;
                mesh.AddVert(new Vector2(x + 63, 15), Navy, Vector2.zero);
                mesh.AddVert(new Vector2(x + 78, 26), Navy, Vector2.zero);
                mesh.AddVert(new Vector2(x + 63, 37), Navy, Vector2.zero);
                mesh.AddTriangle(tip, tip + 1, tip + 2);
            }

            RoundMesh.Round(mesh, 0, -66, 766, 32, 16, Navy);
            float width = 754 * timeLeft;
            if (width > 0)
            {
                Color32 tint = combo.Result == DodgeResult.Success ? Green :
                    missed || timeLeft < .22f ? Red : new Color32(44, 184, 255, 255);
                RoundMesh.Round(mesh, (width - 754) * .5f, -66, width, 20, Mathf.Min(width / 2, 10), tint);
            }
        }
    }

    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class DodgeTimerRing : MaskableGraphic
    {
        private const int Segments = 64;
        private float needle;

        internal void EscapeTime(float time)
        {
            needle = Mathf.Clamp01(time);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            float radius = Mathf.Min(rectTransform.rect.width, rectTransform.rect.height) * .5f - 2f;
            DrawEscapeDial(mesh, radius);
        }

        private void DrawEscapeDial(VertexHelper mesh, float radius)
        {
            const float start = 225f;
            const float sweep = 360f;
            float inner = radius - 10f;
            DrawBand(mesh, inner - 2f, radius + 1f, 1f, new Color32(17, 29, 43, 225), start, sweep);
            DrawBand(mesh, inner, radius - 1f, 1f, new Color32(231, 237, 241, 255), start, sweep);
            DrawBand(mesh, inner, radius - 1f, needle, new Color32(151, 223, 70, 255), start, sweep);

            float pointer = start - sweep * needle;
            DrawBand(mesh, inner - 3f, radius + 2f, 1f, new Color32(17, 29, 43, 255), pointer + 6.5f, 13f);
            DrawBand(mesh, inner - 1f, radius, 1f, new Color32(255, 255, 255, 255), pointer + 4.7f, 9.4f);
        }

        private static void DrawBand(VertexHelper mesh, float inner, float outer, float amount, Color32 color,
            float startAngle = 90f, float sweep = 360f)
        {
            int count = Mathf.CeilToInt(Segments * amount);
            for (int i = 0; i < count; i++)
            {
                float a = (startAngle - sweep * i / Segments) * Mathf.Deg2Rad;
                float b = (startAngle - sweep * Mathf.Min((i + 1f) / Segments, amount)) * Mathf.Deg2Rad;
                var first = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                var second = new Vector2(Mathf.Cos(b), Mathf.Sin(b));
                int start = mesh.currentVertCount;
                mesh.AddVert(first * inner, color, Vector2.zero);
                mesh.AddVert(first * outer, color, Vector2.zero);
                mesh.AddVert(second * outer, color, Vector2.zero);
                mesh.AddVert(second * inner, color, Vector2.zero);
                mesh.AddTriangle(start, start + 1, start + 2);
                mesh.AddTriangle(start, start + 2, start + 3);
            }
        }
    }

    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class PushBar : MaskableGraphic
    {
        private float amount;

        internal void Fill(float value)
        {
            value = Mathf.Clamp01(value);
            if (Mathf.Approximately(value, amount)) return;
            amount = value;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            float w = rectTransform.rect.width, h = rectTransform.rect.height, inner = w - 12, tall = h - 12;
            RoundMesh.Round(mesh, 0, 0, w, h, h / 2, new Color32(18, 42, 80, 255));
            RoundMesh.Round(mesh, 0, 0, inner, tall, tall / 2, new Color32(64, 90, 123, 255));
            float width = inner * amount;
            if (width > 0f)
                RoundMesh.Round(mesh, (width - inner) * .5f, 0, width, tall, Mathf.Min(width, tall) / 2, new Color32(255, 211, 74, 255));
        }
    }

    internal sealed class DuelImpactGraphic : MaskableGraphic
    {
        private float strength;

        internal void Strength(float value)
        {
            strength = Mathf.Clamp01(value);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            float size = Mathf.Min(rectTransform.rect.width, rectTransform.rect.height) * .5f;
            float radius = size * Mathf.Lerp(.46f, .96f, 1f - strength);
            for (int i = 0; i < 9; i++)
            {
                float angle = i * Mathf.PI * 2f / 9 + .27f;
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                var side = new Vector2(-direction.y, direction.x);
                byte alpha = (byte)(240f * strength);
                var core = new Color32(255, 245, 193, alpha);
                var tip = new Color32(255, 170, 78, alpha);
                int start = mesh.currentVertCount;
                float length = i % 2 == 0 ? 1f : .75f;
                mesh.AddVert(direction * (radius * length), tip, Vector2.zero);
                mesh.AddVert(direction * (radius * .62f) + side * 3f, core, Vector2.zero);
                mesh.AddVert(direction * (radius * .31f), core, Vector2.zero);
                mesh.AddVert(direction * (radius * .62f) - side * 3f, core, Vector2.zero);
                mesh.AddTriangle(start, start + 1, start + 2);
                mesh.AddTriangle(start, start + 2, start + 3);
            }
        }
    }
}
