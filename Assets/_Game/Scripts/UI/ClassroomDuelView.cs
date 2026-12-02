using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BullyingGame.UI
{
    internal sealed class ClassroomDuelView
    {
        private readonly GameObject root;
        private readonly TMP_Text objective, clock, feedback, exitLabel;
        private readonly RectTransform choices;
        private readonly TMP_Text[] answerLabels;
        private readonly Image[] answerCards;
        private readonly RectTransform responseFill, dodgeCard;
        private readonly TMP_Text dodgeLabel;
        private readonly DodgeTimerRing dodgeRing;
        private readonly RectTransform escapeCard;
        private readonly TMP_Text escapeLabel;
        private readonly Image dodgeIcon, escapeIcon;
        private readonly DodgeTimerRing escapeRing;
        private readonly Image[] lifePips;
        private readonly DuelImpactGraphic impactGraphic;
        private readonly RectTransform impactRect;
        private readonly Color gold = new Color32(255, 214, 112, 255);

        internal ClassroomDuelView(Transform parent, int maxLives)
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

            var status = Backdrop(root.transform, "Status", new Vector2(0, -30), new Vector2(630, 100));
            status.anchorMin = status.anchorMax = new Vector2(.5f, 1);
            status.pivot = new Vector2(.5f, 1);
            clock = Text(status, "Waktu", Vector2.up * 23, new Vector2(180, 45), 32);
            clock.color = gold;
            objective = Text(status, "Tujuan", Vector2.down * 23, new Vector2(600, 44), 23);

            var lifePanel = Backdrop(root.transform, "Nyawa Aji", new Vector2(36, -30),
                new Vector2(134 + 30 * maxLives, 54));
            lifePanel.anchorMin = lifePanel.anchorMax = new Vector2(0, 1);
            lifePanel.pivot = new Vector2(0, 1);
            var lifeTitle = Text(lifePanel, "Label", new Vector2(52, 0), new Vector2(100, 48), 20);
            lifeTitle.text = "NYAWA";
            lifeTitle.color = gold;
            lifeTitle.rectTransform.anchorMin = lifeTitle.rectTransform.anchorMax = new Vector2(0, .5f);
            lifePips = new Image[maxLives];
            for (int i = 0; i < lifePips.Length; i++)
            {
                var pip = Backdrop(lifePanel, "Nyawa " + (i + 1), new Vector2(109 + 30 * i, 0),
                    new Vector2(20, 15));
                pip.anchorMin = pip.anchorMax = new Vector2(0, .5f);
                pip.localRotation = Quaternion.Euler(0, 0, 14f);
                lifePips[i] = pip.GetComponent<Image>();
            }
            SetLives(maxLives);

            var prompt = Backdrop(root.transform, "Petunjuk", Vector2.up * 55, new Vector2(810, 58));
            prompt.anchorMin = prompt.anchorMax = new Vector2(.5f, 0);
            feedback = Text(prompt, "Aksi", Vector2.zero, new Vector2(780, 54), 24);

            exitLabel = Text(root.transform, "Penanda pintu", Vector2.zero, new Vector2(186, 50), 24);
            exitLabel.color = gold;
            exitLabel.gameObject.SetActive(false);

            dodgeCard = StoryOverlay.Rect(root.transform, "QTE Hindar", new Vector2(0, -175), new Vector2(86, 86));
            dodgeRing = dodgeCard.gameObject.AddComponent<DodgeTimerRing>();
            dodgeRing.raycastTarget = false;
            dodgeLabel = Text(dodgeCard, "Tombol hindar", Vector2.zero, new Vector2(75, 60), 19);
            dodgeIcon = KeyIcon(dodgeCard, Vector2.zero, new Vector2(59, 49));
            dodgeCard.gameObject.SetActive(false);

            impactRect = StoryOverlay.Rect(root.transform, "Benturan", Vector2.zero, new Vector2(150, 150));
            impactGraphic = impactRect.gameObject.AddComponent<DuelImpactGraphic>();
            impactGraphic.raycastTarget = false;
            impactRect.gameObject.SetActive(false);

            escapeCard = StoryOverlay.Rect(root.transform, "QTE Lepas Pegangan", new Vector2(0, -148), new Vector2(124, 124));
            escapeRing = escapeCard.gameObject.AddComponent<DodgeTimerRing>();
            escapeRing.raycastTarget = false;
            escapeIcon = KeyIcon(escapeCard, new Vector2(-25, -81), new Vector2(31, 31));
            escapeLabel = Text(escapeCard, "Tombol dan jumlah tekanan", Vector2.down * 81, new Vector2(90, 32), 18);
            escapeLabel.color = gold;
            escapeCard.gameObject.SetActive(false);

            choices = Backdrop(root.transform, "Respons Raka", new Vector2(0, -210), new Vector2(1140, 270));
            var question = Text(choices, "Raka", Vector2.up * 89, new Vector2(1090, 48), 30);
            question.text = "Raka menoleh. Apa respons Aji?";
            answerLabels = new TMP_Text[3];
            answerCards = new Image[3];
            for (int i = 0; i < answerLabels.Length; i++)
            {
                var card = Backdrop(choices, "Pilihan " + (i + 1), new Vector2((i - 1) * 355, 0), new Vector2(330, 92));
                answerCards[i] = card.GetComponent<Image>();
                answerLabels[i] = Text(card, "Jawaban", Vector2.zero, new Vector2(306, 84), 22);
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

        internal void Status(float time, string goal, string action, bool cue)
        {
            clock.text = Mathf.CeilToInt(time).ToString("00") + " dtk";
            objective.text = goal;
            feedback.text = action;
            feedback.color = cue ? gold : Color.white;
        }

        internal void DodgePrompt(string prompt, float fraction, bool accepted, Sprite icon = null)
        {
            dodgeCard.gameObject.SetActive(prompt != null);
            if (prompt == null) return;
            dodgeIcon.sprite = icon;
            dodgeIcon.enabled = !accepted && icon != null;
            dodgeLabel.enabled = !dodgeIcon.enabled;
            dodgeLabel.text = prompt;
            Color color = accepted ? new Color32(133, 237, 181, 255) :
                fraction < .3f ? new Color32(255, 146, 113, 255) : gold;
            dodgeLabel.color = color;
            dodgeRing.Progress(fraction, color);
        }

        internal void SetLives(int lives)
        {
            for (int i = 0; i < lifePips.Length; i++)
                lifePips[i].color = i < lives ? gold : new Color32(91, 97, 116, 255);
        }

        internal void EscapePrompt(string key, int presses, int required, float elapsed, Sprite icon = null)
        {
            escapeCard.gameObject.SetActive(key != null);
            if (key == null) return;
            escapeIcon.sprite = icon;
            escapeIcon.enabled = icon != null;
            escapeLabel.rectTransform.anchoredPosition = new Vector2(icon != null ? 22 : 0, -81);
            escapeLabel.text = icon != null ? $"{presses}/{required}" : $"[{key}] {presses}/{required}";
            escapeRing.EscapeTime(elapsed);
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
            exitLabel.text = "◆ Pintu • " + Mathf.CeilToInt(distance) + " m";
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
                answerCards[i].color = i == selected ? gold : new Color32(40, 56, 78, 255);
                answerLabels[i].color = i == selected ? new Color32(28, 31, 45, 255) : Color.white;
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
            image.color = new Color32(25, 35, 53, 226);
            image.raycastTarget = false;
            return panel;
        }

        private static TMP_Text Text(Transform parent, string name, Vector2 position, Vector2 size, int pointSize)
        {
            var text = StoryOverlay.Text(parent, name, "", position, size, pointSize);
            text.alignment = TextAlignmentOptions.Center;
            return text;
        }
    }

    internal sealed class DodgeTimerRing : MaskableGraphic
    {
        private const int Segments = 64;
        private float fraction = 1f;
        private Color32 accent;
        private float needle = -1f;

        internal void EscapeTime(float time)
        {
            needle = Mathf.Clamp01(time);
            SetVerticesDirty();
        }

        internal void Progress(float value, Color32 tint)
        {
            fraction = Mathf.Clamp01(value);
            accent = tint;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            float radius = Mathf.Min(rectTransform.rect.width, rectTransform.rect.height) * .5f - 2f;
            if (needle >= 0f)
            {
                DrawEscapeDial(mesh, radius);
                return;
            }

            DrawBand(mesh, 0f, radius - 4f, 1f, new Color32(20, 29, 46, 237));
            DrawBand(mesh, radius - 6f, radius, 1f, new Color32(93, 104, 122, 240));
            DrawBand(mesh, radius - 6f, radius, fraction, accent);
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
