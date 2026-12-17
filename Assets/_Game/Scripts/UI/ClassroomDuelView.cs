using BullyingGame.Events;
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
        private readonly TMP_Text dodgeLabel, dodgeHeading, dodgeInstruction;
        private readonly WordResultTile dodgeSuccess;
        private readonly DodgeTimingBar timingBar;
        private readonly RectTransform escapeCard;
        private readonly TMP_Text escapeLabel;
        private readonly Image dodgeIcon, escapeIcon;
        private readonly DodgeTimerRing escapeRing;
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

            exitLabel = Text(root.transform, "Penanda pintu", Vector2.zero, new Vector2(186, 50), 24);
            exitLabel.color = gold;
            exitLabel.gameObject.SetActive(false);

            dodgeCard = StoryOverlay.Rect(root.transform, "QTE Hindar", new Vector2(0, -245), new Vector2(856, 238));
            var paper = dodgeCard.gameObject.AddComponent<WordResultTile>();
            paper.Style = WordResultTile.TileStyle.Paper;
            paper.raycastTarget = false;
            var dial = StoryOverlay.Rect(dodgeCard, "Input", new Vector2(-336, 48), new Vector2(112, 112));
            timingBar = StoryOverlay.Rect(dodgeCard, "Waktu hindar", new Vector2(0, -51), new Vector2(768, 74))
                .gameObject.AddComponent<DodgeTimingBar>();
            timingBar.raycastTarget = false;
            dodgeLabel = Text(dial, "Tombol hindar", Vector2.zero, new Vector2(94, 80), 56);
            dodgeIcon = KeyIcon(dial, Vector2.zero, new Vector2(98, 86));
            dodgeSuccess = StoryOverlay.Rect(dial, "Berhasil", Vector2.zero, new Vector2(90, 90))
                .gameObject.AddComponent<WordResultTile>();
            dodgeSuccess.Style = WordResultTile.TileStyle.Badge;
            dodgeSuccess.raycastTarget = false;
            dodgeHeading = Text(dodgeCard, "Aksi", new Vector2(55, 72), new Vector2(668, 58), 40);
            dodgeInstruction = Text(dodgeCard, "Kontrol", new Vector2(55, 22), new Vector2(668, 50), 32);
            dodgeInstruction.color = new Color32(35, 76, 133, 255);
            if (assets != null && assets.SpeakerFont != null)
                dodgeHeading.font = dodgeLabel.font = assets.SpeakerFont;
            if (assets != null && assets.ObjectiveFont != null) dodgeInstruction.font = assets.ObjectiveFont;
            dodgeHeading.enableAutoSizing = dodgeInstruction.enableAutoSizing = true;
            dodgeHeading.fontSizeMin = 26;
            dodgeHeading.fontSizeMax = 40;
            dodgeInstruction.fontSizeMin = 22;
            dodgeInstruction.fontSizeMax = 32;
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
            feedback.transform.parent.gameObject.SetActive(!string.IsNullOrEmpty(action));
            feedback.text = action;
            feedback.color = cue ? gold : Color.white;
        }

        internal void HideBattlePrompts()
        {
            clock.transform.parent.gameObject.SetActive(false);
            feedback.transform.parent.gameObject.SetActive(false);
            choices.gameObject.SetActive(false);
            exitLabel.gameObject.SetActive(false);
        }

        internal void HideDodgePrompt() => dodgeCard.gameObject.SetActive(false);

        internal void DodgePrompt(string key, float marker, DodgeResult result, Sprite icon, bool gamepad)
        {
            dodgeCard.gameObject.SetActive(true);
            bool success = result == DodgeResult.Success;
            bool waiting = result == DodgeResult.Waiting;
            bool inside = marker >= DodgeTiming.Start && marker <= DodgeTiming.End;
            bool missed = !success && (!waiting || marker > DodgeTiming.End);
            dodgeIcon.sprite = icon;
            dodgeIcon.enabled = !success && icon != null;
            dodgeSuccess.enabled = success;
            dodgeLabel.enabled = !success && !dodgeIcon.enabled;
            dodgeLabel.text = gamepad ? "Y" : key;
            dodgeLabel.color = new Color32(14, 38, 78, 255);
            dodgeHeading.text = success ? "Berhasil menghindar!" : missed ? DodgeTiming.MissReason(result) :
                inside ? "Tekan sekarang!" : "Hindari pukulan Memet!";
            dodgeHeading.color = success ? new Color32(14, 112, 83, 255) : missed ? new Color32(185, 51, 38, 255) :
                inside ? new Color32(0, 102, 195, 255) : new Color32(14, 38, 78, 255);
            string control = UnityEngine.InputSystem.Gamepad.current != null ? (key == "E" ? "Y / E" : "Y / G") : key;
            dodgeInstruction.text = success ? "Tetap jaga jarak." :
                $"Tekan <b>{control}</b> saat penanda di <color=#006AC8>zona biru</color>.";
            timingBar.Show(marker, success, missed, inside);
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
            image.color = new Color32(13, 32, 65, 226);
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

    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class DodgeTimingBar : MaskableGraphic
    {
        private float marker;
        private bool success, missed, inside;

        internal void Show(float position, bool hit, bool miss, bool inZone)
        {
            marker = position;
            success = hit;
            missed = miss;
            inside = inZone;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            float length = rectTransform.rect.width - 40;
            float left = -length * .5f;
            float zoneWidth = length * (DodgeTiming.End - DodgeTiming.Start);
            float zoneCenter = left + length * DodgeTiming.Start + zoneWidth * .5f;
            float x = left + length * marker;
            Color32 navy = new Color32(12, 34, 69, 255);
            Color32 accent = success ? new Color32(58, 225, 152, 255) :
                missed ? new Color32(255, 100, 76, 255) : new Color32(255, 210, 49, 255);
            RoundMesh.Round(mesh, 0, 0, length + 40, 58, 26, navy);
            RoundMesh.Round(mesh, 0, 0, length + 24, 42, 20, new Color32(49, 69, 98, 255));
            for (int i = 1; i < 20; i++)
                RoundMesh.Round(mesh, left + i * length / 20, 0, 3, i % 5 == 0 ? 25 : 12, 1, new Color32(133, 156, 180, 255));
            RoundMesh.Round(mesh, zoneCenter, 0, zoneWidth, 46, 7, new Color32(97, 225, 255, 255));
            RoundMesh.Round(mesh, zoneCenter, 0, zoneWidth - 8, 38, 4,
                inside ? new Color32(0, 168, 255, 255) : new Color32(0, 111, 242, 255));
            for (int i = -2; i <= 2; i++)
                RoundMesh.Round(mesh, zoneCenter + i * zoneWidth / 6, 0, 4, i == 0 ? 24 : 12, 2, new Color32(174, 240, 255, 255));
            RoundMesh.Round(mesh, x, 0, 26, 82, 12, navy);
            RoundMesh.Round(mesh, x, 0, 18, 74, 8, new Color32(255, 255, 255, 255));
            RoundMesh.Round(mesh, x, 0, 11, 66, 5, accent);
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
