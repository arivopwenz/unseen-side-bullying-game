using System;
using System.Collections;
using BullyingGame.Interaction;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BullyingGame.UI
{
    // Turns the last moment of a chapter into a printed photo that lands on the ending screen.
    internal sealed class ChapterSnapshot
    {
        internal static readonly Vector2 PhotoSize = new Vector2(992, 496);
        private readonly RectTransform screen, card;
        private readonly RawImage photo;
        private readonly CanvasGroup cardGroup;
        private readonly Image flash;
        private readonly SnapshotConfetti confetti;
        private readonly GameObject front;
        private readonly float side;
        private RenderTexture capture;
        internal bool Skipped { get; private set; }

        // front is the finished illustration. Without one the photo just fades at its destination.
        internal ChapterSnapshot(RectTransform screen, Transform parent, int chapter, Func<RectTransform, GameObject> buildFront)
        {
            this.screen = screen;
            side = chapter % 2 == 0 ? -1 : 1;
            capture = Capture();
            confetti = StoryOverlay.Rect(parent, "Kepingan puzzle", Vector2.zero, new Vector2(1920, 1080))
                .gameObject.AddComponent<SnapshotConfetti>();
            confetti.raycastTarget = false;
            confetti.Pattern = chapter;

            card = StoryOverlay.Rect(parent, "Foto chapter", Vector2.zero, Vector2.zero);
            cardGroup = card.gameObject.AddComponent<CanvasGroup>();
            cardGroup.blocksRaycasts = false;
            Panel("Bayangan", 9, -22, 1034, 538, new Color32(5, 20, 49, 155));
            Panel("Bingkai", 0, 0, 1034, 538, new Color32(13, 33, 69, 255));
            Panel("Tepi", 0, 0, 1020, 524, new Color32(255, 211, 74, 255));
            front = buildFront?.Invoke(card);
            photo = StoryOverlay.Rect(card, "Momen terakhir", Vector2.zero, PhotoSize).gameObject.AddComponent<RawImage>();
            photo.raycastTarget = false;
            if (capture)
            {
                photo.texture = capture;
                float height = capture.width / (PhotoSize.x / PhotoSize.y) / capture.height;
                photo.uvRect = new Rect(0, (1 - height) / 2, 1, height);
            }
            else if (front) photo.gameObject.SetActive(false);
            else photo.color = new Color32(255, 249, 224, 255);

            var white = StoryOverlay.Rect(screen, "Kilat kamera", Vector2.zero, Vector2.zero);
            white.anchorMin = Vector2.zero;
            white.anchorMax = Vector2.one;
            flash = white.gameObject.AddComponent<Image>();
            flash.raycastTarget = false;
            flash.color = Color.clear;
            cardGroup.alpha = 0;
        }

        private void Panel(string name, float x, float y, float w, float h, Color32 color)
        {
            var image = StoryOverlay.Rect(card, name, new Vector2(x, y), new Vector2(w, h)).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
        }

        // The camera renders without overlay menus, prompts, and subtitles.
        private static RenderTexture Capture()
        {
            var camera = UnityEngine.Camera.main;
            if (!camera || !camera.isActiveAndEnabled || Screen.width <= 0) return null;
            int width = Mathf.Min(1280, Screen.width);
            var target = new RenderTexture(width, Mathf.Max(1, width * Screen.height / Screen.width), 24);
            var previous = camera.targetTexture;
            camera.targetTexture = target;
            camera.Render();
            camera.targetTexture = previous;
            return target;
        }

        internal IEnumerator Play(Action covered, Vector2 rest, float restScale, float restTilt)
        {
            yield return Step(.09f, t => flash.color = new Color(1, 1, 1, .8f * t));
            covered();
            cardGroup.alpha = 1;
            WordPuzzleIntro.PlayCue("CardFan", .92f);
            Rect view = screen.rect;
            float full = Mathf.Max(view.width / PhotoSize.x, view.height / PhotoSize.y) * 1.03f;
            Place(Vector2.zero, full, 0);
            yield return Step(.2f, t => flash.color = new Color(1, 1, 1, .8f - .4f * t));

            var hold = new Vector2(0, 25);
            yield return Step(.62f, t =>
            {
                float ease = 1 - Mathf.Pow(1 - t, 3);
                flash.color = new Color(1, 1, 1, .4f * (1 - t));
                Place(Vector2.Lerp(Vector2.zero, hold, ease), Mathf.Lerp(full, 1.03f, ease) - .06f * Mathf.Sin(t * Mathf.PI),
                    -5 * side * ease);
                confetti.Sample(Mathf.Max(0, t - .55f) * .62f);
            });
            flash.color = Color.clear;
            yield return Step(.85f, t =>
            {
                Place(hold, 1.03f + .02f * t, -5 * side + 1.4f * side * t);
                confetti.Sample(.28f + t * .85f);
            });

            WordPuzzleIntro.PlayCue("CardFan", .8f);
            bool flipped = false;
            yield return Step(.68f, t =>
            {
                float ease = Mathf.SmoothStep(0, 1, t);
                Place(Vector2.Lerp(hold, rest, ease) + Vector2.up * (70 * Mathf.Sin(t * Mathf.PI)),
                    Mathf.Lerp(1.05f, restScale, ease), Mathf.Lerp(-3.6f * side, restTilt, ease));
                if (front)
                {
                    var scale = card.localScale;
                    scale.x *= Mathf.Max(.02f, Mathf.Abs(Mathf.Cos(ease * Mathf.PI)));
                    card.localScale = scale;
                    if (!flipped && ease >= .5f)
                    {
                        flipped = true;
                        photo.gameObject.SetActive(false);
                    }
                }
                else cardGroup.alpha = 1 - Mathf.InverseLerp(.72f, 1, t);
                confetti.Sample(1.13f + t * .68f);
            });
            confetti.gameObject.SetActive(false);
            Release();
        }

        private void Place(Vector2 position, float scale, float tilt)
        {
            card.anchoredPosition = position;
            card.localScale = Vector3.one * scale;
            card.localRotation = Quaternion.Euler(0, 0, tilt);
        }

        // A press finishes the animation instead of making a replaying player wait.
        internal IEnumerator Step(float seconds, Action<float> change)
        {
            for (float time = 0; time < seconds && !Skipped; time += Mathf.Min(Time.unscaledDeltaTime, .05f))
            {
                change(time / seconds);
                yield return null;
                Skipped = StoryInput.TalkPressed || Keyboard.current?.enterKey.wasPressedThisFrame == true ||
                    Mouse.current?.leftButton.wasPressedThisFrame == true;
            }
            change(1);
        }

        internal void Release()
        {
            if (!capture) return;
            if (photo) photo.texture = null;
            capture.Release();
            UnityEngine.Object.Destroy(capture);
            capture = null;
        }
    }

    // Puzzle pieces in the game palette. Each chapter throws them in its own direction.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class SnapshotConfetti : MaskableGraphic
    {
        private static readonly Color32[] Tints =
        {
            new Color32(255, 211, 74, 255), new Color32(102, 177, 232, 255),
            new Color32(255, 249, 232, 255), new Color32(243, 114, 57, 255)
        };
        internal int Pattern { private get; set; }
        private float time;

        internal void Sample(float seconds)
        {
            time = seconds;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (time <= 0) return;
            for (int i = 0; i < 46; i++)
            {
                float a = Mathf.Repeat(i * .618034f, 1), b = Mathf.Repeat(i * .754877f + .31f, 1);
                Vector2 from, speed;
                switch (Pattern % 4)
                {
                    case 1: // From behind the photo in every direction.
                        from = Vector2.zero;
                        speed = new Vector2(Mathf.Cos(a * 6.283f) * 1.5f, Mathf.Sin(a * 6.283f)) * Mathf.Lerp(700, 1350, b);
                        break;
                    case 2: // Two poppers from the lower corners.
                        float corner = i % 2 == 0 ? -1 : 1;
                        from = new Vector2(corner * 930, -520);
                        speed = new Vector2(-corner * Mathf.Lerp(180, 1050, a), Mathf.Lerp(900, 1750, b));
                        break;
                    case 3: // Rain across the top.
                        from = new Vector2(Mathf.Lerp(-950, 950, a), 570 + 260 * b);
                        speed = new Vector2(Mathf.Lerp(-90, 90, b), -260);
                        break;
                    default: // A fan rising from below.
                        from = new Vector2(Mathf.Lerp(-300, 300, a), -560);
                        speed = new Vector2(Mathf.Lerp(-950, 950, a), Mathf.Lerp(1050, 1800, b));
                        break;
                }
                Vector2 at = from + speed * time + Vector2.down * (720 * time * time);
                float fade = 1 - Mathf.InverseLerp(1.25f, 1.8f, time);
                Color32 tint = Tints[i % Tints.Length];
                tint.a = (byte)(255 * fade);
                Piece(mesh, at, Mathf.Lerp(13, 25, b), (a * 360 + time * Mathf.Lerp(-420, 420, b)) * Mathf.Deg2Rad, tint);
            }
        }

        private static void Piece(VertexHelper mesh, Vector2 at, float size, float angle, Color32 tint)
        {
            Vector2 x = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)), y = new Vector2(-x.y, x.x);
            void Quad(float cx, float cy, float w, float h)
            {
                int start = mesh.currentVertCount;
                Vector2 centre = at + x * cx + y * cy;
                mesh.AddVert(centre - x * w - y * h, tint, Vector2.zero);
                mesh.AddVert(centre - x * w + y * h, tint, Vector2.zero);
                mesh.AddVert(centre + x * w + y * h, tint, Vector2.zero);
                mesh.AddVert(centre + x * w - y * h, tint, Vector2.zero);
                mesh.AddTriangle(start, start + 1, start + 2);
                mesh.AddTriangle(start, start + 2, start + 3);
            }
            Quad(0, 0, size * .5f, size * .5f);
            Quad(0, size * .66f, size * .2f, size * .18f);
            Quad(size * .66f, 0, size * .18f, size * .2f);
        }
    }
}
