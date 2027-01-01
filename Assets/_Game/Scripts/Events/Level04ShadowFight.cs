using System;
using System.Collections;
using BullyingGame.UI;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BullyingGame.Events
{
    // Old taunts fly at Memet before he can answer. The player knocks them away with the same keys as the classroom duel.
    internal sealed class Level04ShadowFight : MonoBehaviour
    {
        internal const int MaxMisses = 3;
        private const int OutburstPresses = 12;
        private const float FirstCueBonus = 1.6f;

        private sealed class Wave
        {
            internal string[] Keys, Taunts;
            internal float Seconds;
        }

        // One key, then two, then three. Each round asks for a clean answer to every entry.
        private static readonly Wave[] Waves =
        {
            new() { Seconds = 2.8f, Keys = new[] { "X", "B", "A" }, Taunts = new[] { "Cengeng!", "Gitu aja nangis!", "Dasar penakut!" } },
            new() { Seconds = 3.1f, Keys = new[] { "XA", "YB", "AY" }, Taunts = new[] { "Tukang ngadu!", "Nggak ada yang mau temenan!", "Sana, pulang!" } },
            new() { Seconds = 3.5f, Keys = new[] { "XAY", "YBX", "AXB", "BYA" }, Taunts = new[] { "Nggak ada yang mau dengar!", "Ketawain aja dia!", "Salah kamu sendiri!", "Diam kamu!" } }
        };
        private static readonly Vector2[] Starts = { new(-700, 210), new(700, 250), new(-660, 330), new(680, 130) };

        // A taunt on the same rounded card as the dialogue box.
        private sealed class Bubble
        {
            internal readonly RectTransform Root;
            private readonly WordResultTile tile;
            private readonly CanvasGroup group;
            private readonly TMP_Text label;

            internal Bubble(Transform parent, string name, Vector2 size, float points, TMP_FontAsset font)
            {
                Root = StoryOverlay.Rect(parent, name, Vector2.zero, size);
                tile = Root.gameObject.AddComponent<WordResultTile>();
                tile.raycastTarget = false;
                group = Root.gameObject.AddComponent<CanvasGroup>();
                label = Label(Root, "Kata", Vector2.zero, size - new Vector2(56, 28), points, font, Color.white);
                label.enableAutoSizing = true;
                label.fontSizeMin = 24;
                label.fontSizeMax = points;
                Look(WordResultTile.TileStyle.Dialogue, Color.white);
                Root.gameObject.SetActive(false);
            }

            internal void Show(string words)
            {
                label.text = words;
                group.alpha = 1f;
                Root.localScale = Vector3.one;
                Root.gameObject.SetActive(!string.IsNullOrEmpty(words));
            }

            internal void Look(WordResultTile.TileStyle style, Color ink)
            {
                tile.Style = style;
                tile.SetVerticesDirty();
                label.color = ink;
            }

            internal void Place(Vector2 position, float scale, float alpha, float tremble)
            {
                float time = Time.unscaledTime * 31f;
                Root.anchoredPosition = position + new Vector2(Mathf.Sin(time), Mathf.Cos(time * 1.3f)) * tremble;
                Root.localScale = Vector3.one * scale;
                group.alpha = alpha;
            }
        }

        private readonly DodgeCombo combo = new();
        private InputActionMap actions;
        private ActiveInputDeviceTracker devices;
        private DuelSound sound;
        private Canvas backdrop, canvas;
        private Image shade;
        private Bubble title;
        private RectTransform card;
        private TMP_Text heading, instruction;
        private readonly TMP_Text[] keys = new TMP_Text[3];
        private DodgeSequenceBar bar;
        private PushBar outburstBar;
        private KeyHint outburstHint;
        private float kick;
        private readonly Bubble[] taunts = new Bubble[4];
        private bool listening, explained, running;
        private float shake;

        /// <summary>How hard the close-up should shake, from 0 to 1.</summary>
        internal float Shake => Paused ? 0f : shake;
        private static bool Paused => Dialogue.DialogueReading.IsPaused;
        private bool UsesGamepad => Gamepad.current != null && (devices.Device == null || devices.Device is Gamepad);

        private void Awake()
        {
            sound = new DuelSound(gameObject);
            devices = new ActiveInputDeviceTracker();
            actions = new InputActionMap("Tangkis ejekan");
            string[] pad = { "buttonWest", "buttonSouth", "buttonNorth", "buttonEast" };
            for (int i = 0; i < pad.Length; i++)
            {
                char button = DodgeCombo.Buttons[i];
                var action = actions.AddAction(button.ToString(), InputActionType.Button);
                action.AddBinding("<Gamepad>/" + pad[i]);
                action.AddBinding("<Keyboard>/" + DodgeCombo.Keys[i]);
                action.performed += _ =>
                {
                    if (listening && !Paused) combo.Press(button);
                };
            }
            actions.Enable();
            Build();
        }

        private void OnDestroy()
        {
            actions?.Dispose();
            devices?.Dispose();
        }

        private void Update()
        {
            // The pause menu sits above this screen, so the fight steps aside instead of showing through it.
            backdrop.enabled = canvas.enabled = running && !Paused;
            if (!Paused) shake = Mathf.MoveTowards(shake, 0f, Time.unscaledDeltaTime * 2.2f);
        }

        /// <summary>Runs one round. <paramref name="missed"/> gets the number of taunts that got through.</summary>
        internal IEnumerator Defend(int round, Action<int> missed, Action<bool> finished)
        {
            var wave = Waves[Mathf.Clamp(round, 0, Waves.Length - 1)];
            Open(!explained ? "Ejekan lama muncul lagi di kepala Memet.\nTangkis sebelum sampai!" : "Ejekannya datang lagi!");
            yield return Fade(0f, .74f, .45f);
            yield return Wait(explained ? .7f : 2f);
            title.Show("");

            int misses = 0, blocked = 0, turn = 0;
            while (blocked < wave.Keys.Length && misses < MaxMisses)
            {
                // A missed taunt comes back later, so the combination to learn stays the same.
                combo.Begin(wave.Keys[blocked]);
                float seconds = wave.Seconds + (explained ? 0f : FirstCueBonus);
                explained = true;
                yield return Attack(taunts[0], wave.Taunts[blocked], Starts[turn++ % Starts.Length], seconds);
                if (combo.Result == DodgeResult.Success) blocked++;
                else missed(++misses);
                yield return Wait(.35f);
            }
            card.gameObject.SetActive(false);
            yield return Fade(.74f, 0f, .35f);
            Close();
            finished(misses < MaxMisses);
        }

        private IEnumerator Attack(Bubble taunt, string words, Vector2 from, float seconds)
        {
            taunt.Look(WordResultTile.TileStyle.Dialogue, Color.white);
            taunt.Show(words);
            card.gameObject.SetActive(true);
            sound.Play("Swing1", .5f);
            listening = true;
            float elapsed = 0f;
            Vector2 at = from;
            while (combo.Result == DodgeResult.Waiting)
            {
                if (!Paused) elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / seconds);
                at = Vector2.Lerp(from, new Vector2(0, 90), t * t);
                taunt.Place(at, Mathf.Lerp(.8f, 1.35f, t), 1f, 3f + 9f * t);
                ShowKeys(1f - t);
                if (t >= 1f) combo.Expire();
                else yield return null;
            }
            listening = false;
            bool blocked = combo.Result == DodgeResult.Success;
            ShowKeys(1f - Mathf.Clamp01(elapsed / seconds));
            sound.Play(blocked ? "Push" : "HitHeavy", blocked ? .8f : .6f);
            if (!blocked) shake = 1f;
            if (blocked) taunt.Look(WordResultTile.TileStyle.Continue, DodgeSequenceBar.Navy);
            else taunt.Look(WordResultTile.TileStyle.Dialogue, new Color32(255, 112, 100, 255));

            // A blocked taunt is thrown back where it came from. One that lands fills the screen.
            for (float time = 0f; time < .55f;)
            {
                yield return null;
                if (Paused) continue;
                time += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(time / .55f);
                if (blocked) taunt.Place(Vector2.LerpUnclamped(at, from * 1.25f, t * t), Mathf.Lerp(1.3f, .5f, t), 1f - t, 0f);
                else taunt.Place(Vector2.Lerp(at, new Vector2(0, 90), t * 3f), Mathf.Lerp(1.35f, 2f, t), 1f - t, 16f);
            }
            taunt.Show("");
        }

        /// <summary>Every press pushes the taunts further away until Memet can finally shout.</summary>
        internal IEnumerator BreakFree(Action finished)
        {
            Open("Dorong semua ejekan itu!");
            outburstBar.gameObject.SetActive(true);
            outburstHint.gameObject.SetActive(true);
            kick = 0f;
            outburstBar.Fill(0f);
            string[] words = { "Cengeng!", "Tukang ngadu!", "Ketawain aja dia!", "Nggak ada yang mau dengar!" };
            for (int i = 0; i < taunts.Length; i++)
            {
                taunts[i].Look(WordResultTile.TileStyle.Dialogue, Color.white);
                taunts[i].Show(words[i]);
            }
            StartCoroutine(Fade(0f, .6f, .4f));
            float pushed = 0f, shown = 0f;
            yield return null;
            while (pushed < OutburstPresses)
            {
                if (!Paused)
                {
                    // Slow tapping still gets there: the bar only slips back a little.
                    pushed = Mathf.Max(0f, pushed - Time.unscaledDeltaTime * .8f);
                    if (StoryInput.TalkPressed)
                    {
                        pushed += 1f;
                        kick = 1f;
                        shake = Mathf.Max(shake, .25f + .5f * pushed / OutburstPresses);
                        sound.Play("Tug", .55f);
                    }
                    // The hint keeps tapping by itself, like the one in the classroom duel, and jumps with every press.
                    kick = Mathf.MoveTowards(kick, 0f, Time.unscaledDeltaTime * 7f);
                    outburstHint.transform.localScale =
                        Vector3.one * (1f - .08f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 11f)) + .18f * kick);
                    shown = Mathf.MoveTowards(shown, pushed / OutburstPresses, Time.unscaledDeltaTime * 2.5f);
                    outburstBar.Fill(pushed / OutburstPresses);
                    for (int i = 0; i < taunts.Length; i++)
                        taunts[i].Place(new Vector2((i % 2 == 0 ? -1 : 1) * Mathf.Lerp(470, 760, shown), i < 2 ? 300 : 60),
                            Mathf.Lerp(1f, .6f, shown), 1f - shown * .8f, 5f);
                }
                yield return null;
            }
            sound.Play("Push", .9f);
            shake = 1f;
            Close();
            finished();
        }

        private void Open(string message)
        {
            running = true;
            title.Show(message);
            card.gameObject.SetActive(false);
            outburstBar.gameObject.SetActive(false);
            outburstHint.gameObject.SetActive(false);
            foreach (var taunt in taunts) taunt.Show("");
        }

        private void Close()
        {
            running = listening = backdrop.enabled = canvas.enabled = false;
            shade.color = Color.clear;
        }

        private IEnumerator Fade(float from, float to, float seconds)
        {
            for (float time = 0f; time < seconds;)
            {
                if (!Paused) time += Time.unscaledDeltaTime;
                shade.color = new Color(.02f, .025f, .07f, Mathf.Lerp(from, to, time / seconds));
                yield return null;
            }
        }

        private static IEnumerator Wait(float seconds)
        {
            while (seconds > 0f)
            {
                yield return null;
                if (!Paused) seconds -= Time.unscaledDeltaTime;
            }
        }

        private void ShowKeys(float timeLeft)
        {
            bool success = combo.Result == DodgeResult.Success, waiting = combo.Result == DodgeResult.Waiting;
            heading.text = waiting ? "Tangkis!" : success ? "Berhasil!" : combo.Result == DodgeResult.Late ? "Terlambat!" : "Tombol keliru!";
            heading.color = waiting ? DodgeSequenceBar.Navy : success ? new Color32(14, 112, 83, 255) : new Color32(185, 51, 38, 255);
            instruction.text = waiting ? combo.Sequence.Length == 1 ? "Tekan tombol ini." : "Tekan berurutan." :
                success ? "Ejekannya mental." : "Coba lagi, pelan-pelan.";
            for (int i = 0; i < keys.Length; i++)
            {
                bool visible = i < combo.Sequence.Length;
                keys[i].gameObject.SetActive(visible);
                if (!visible) continue;
                keys[i].text = (UsesGamepad ? DodgeCombo.Buttons : DodgeCombo.Keys)[DodgeCombo.Buttons.IndexOf(combo.Sequence[i])].ToString();
                keys[i].color = i == combo.Completed && waiting ? DodgeSequenceBar.Navy : Color.white;
                keys[i].rectTransform.anchoredPosition = new Vector2(DodgeSequenceBar.Center(i, combo.Sequence.Length), 27);
            }
            bar.Show(combo, timeLeft, UsesGamepad);
        }

        private void Build()
        {
            // The emotion meter sits at 450: the darkness goes behind it, the cards in front of its red edges.
            backdrop = Screen("Latar ejekan", 320);
            canvas = Screen("Tangkis ejekan", 455);
            var root = canvas.gameObject;

            var art = Level03PresentationAssets.Load();
            var cover = StoryOverlay.Rect(backdrop.transform, "Gelap", Vector2.zero, Vector2.zero);
            cover.anchorMin = Vector2.zero;
            cover.anchorMax = Vector2.one;
            shade = cover.gameObject.AddComponent<Image>();
            shade.raycastTarget = false;
            shade.color = Color.clear;

            for (int i = 0; i < taunts.Length; i++)
                taunts[i] = new Bubble(root.transform, "Ejekan " + (i + 1), new Vector2(460, 140), 50, art?.SpeakerFont);
            title = new Bubble(root.transform, "Judul", new Vector2(900, 130), 40, art?.ObjectiveFont);
            title.Root.anchoredPosition = new Vector2(0, -130);

            card = StoryOverlay.Rect(root.transform, "Tombol tangkis", new Vector2(0, -330), new Vector2(856, 238));
            var paper = card.gameObject.AddComponent<WordResultTile>();
            paper.Style = WordResultTile.TileStyle.Paper;
            paper.raycastTarget = false;
            bar = StoryOverlay.Rect(card, "Urutan dan waktu", Vector2.zero, card.sizeDelta).gameObject.AddComponent<DodgeSequenceBar>();
            bar.raycastTarget = false;
            for (int i = 0; i < keys.Length; i++)
                keys[i] = Label(card, "Tombol " + (i + 1), Vector2.zero, new Vector2(96, 90), 52, art?.SpeakerFont, Color.white);
            heading = Label(card, "Aksi", new Vector2(-194, 53), new Vector2(390, 58), 39, art?.SpeakerFont, DodgeSequenceBar.Navy);
            instruction = Label(card, "Kontrol", new Vector2(-194, -3), new Vector2(380, 52), 29, art?.ObjectiveFont, new Color32(35, 76, 133, 255));

            outburstBar = StoryOverlay.Rect(root.transform, "Tenaga", new Vector2(0, -428), new Vector2(460, 36)).gameObject.AddComponent<PushBar>();
            outburstBar.raycastTarget = false;
            outburstHint = KeyHint.Shout(root.transform, 120);
            ((RectTransform)outburstHint.transform).anchoredPosition = new Vector2(0, -305);
        }

        private Canvas Screen(string name, int order)
        {
            var root = new GameObject(name, typeof(Canvas), typeof(CanvasScaler));
            root.transform.SetParent(transform, false);
            var screen = root.GetComponent<Canvas>();
            screen.renderMode = RenderMode.ScreenSpaceOverlay;
            screen.sortingOrder = order;
            screen.enabled = false;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            return screen;
        }

        private static TMP_Text Label(Transform parent, string name, Vector2 position, Vector2 size, float points, TMP_FontAsset font, Color color)
        {
            var label = StoryOverlay.Text(parent, name, "", position, size, points);
            label.alignment = TextAlignmentOptions.Center;
            if (font) label.font = font;
            label.color = color;
            return label;
        }
    }
}
