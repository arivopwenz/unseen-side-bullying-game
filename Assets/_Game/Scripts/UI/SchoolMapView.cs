using System;
using BullyingGame.Campaign;
using BullyingGame.Cinematics;
using BullyingGame.Core;
using BullyingGame.Prologue;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BullyingGame.UI
{
    /// <summary>Opens the enlarged map in every level that shows the corner minimap. The game is paused meanwhile.</summary>
    internal sealed class SchoolMapView : MonoBehaviour
    {
        // Room centres in the coordinates of SchoolMapGraphic. Rooms without a clear use stay unnamed.
        private static readonly (string name, Vector2 at)[] Places =
        {
            ("Kelas VIII C", new Vector2(-16.4f, 34)), ("Kelas VIII B", new Vector2(5.3f, 34)),
            ("Kelas VIII A", new Vector2(26.5f, 34)), ("Kantin", new Vector2(-65, 5.3f)),
            ("Toilet", new Vector2(-66.5f, -29)), ("Ruang BK", new Vector2(55.8f, 15)),
            ("Ruang Guru", new Vector2(55.8f, 1.2f)), ("Perpustakaan", new Vector2(54.5f, -34)),
            ("Lapangan", new Vector2(-5.7f, -9)), ("Gerbang", new Vector2(-5.5f, -43))
        };

        internal Func<string> Objective;
        private PrologueHud hud;
        private Sprite circle;
        private TMP_Text hint;
        private InputAction toggle;
        private ActiveInputDeviceTracker devices;
        private StoryOverlay overlay;
        private SchoolMapCard card;
        private bool held;
        private float previousTime;
        private int closedFrame;
        private CursorLockMode previousLock;
        private bool previousCursor;

        internal static InputAction CreateAction()
        {
            var action = new InputAction("School map", InputActionType.Button);
            action.AddBinding("<Keyboard>/m");
            action.AddBinding("<Gamepad>/dpad/up");
            return action;
        }

        internal void Initialize(PrologueHud owner, TMP_Text label, Sprite disc)
        {
            hud = owner;
            hint = label;
            circle = disc;
            toggle = CreateAction();
            toggle.Enable();
            devices = new ActiveInputDeviceTracker();
            devices.Changed += RefreshHint;
            RefreshHint();
        }

        private void RefreshHint() => hint.text = PrologueHud.MapHint(InputPromptResolver.Label(toggle, devices.Device));

        private void Update()
        {
            if (overlay == null && held)
            {
                // Wait a frame, so the button that closed the map does not also start a conversation.
                if (Time.frameCount > closedFrame) Release();
                return;
            }
            if (toggle == null || !toggle.WasPressedThisFrame()) return;
            if (overlay != null) overlay.Dismiss();
            else if (CanOpen()) Open();
        }

        private bool CanOpen()
        {
            var state = GameStateManager.Instance;
            return hud.Player && Time.timeScale > 0 && state && state.CurrentState == GameState.Playing &&
                StoryOverlay.Current == null && StoryOverlay.DismissedFrame != Time.frameCount &&
                CutsceneControls.Active == null && !ChapterClosingTransition.IsOpening &&
                !(LoadingScreenController.Instance && LoadingScreenController.Instance.IsLoading) &&
                !(FindAnyObjectByType<GameOverUIController>() is { IsShowing: true });
        }

        private void Open()
        {
            held = true;
            previousTime = Time.timeScale;
            previousLock = Cursor.lockState;
            previousCursor = Cursor.visible;
            Time.timeScale = 0;
            GameStateManager.Instance.SetState(GameState.Paused);
            overlay = StoryOverlay.Open(() => { overlay = null; card = null; closedFrame = Time.frameCount; });
            card = new SchoolMapCard((RectTransform)overlay.transform, circle, hud.RouteCorners);
            foreach (var place in Places) card.Place(place.name, place.at);

            const float left = SchoolMapCard.Column;
            var heading = DialogCard.Label(card.Card, "Judul tujuan", "Tujuan sekarang", card.Title, 30);
            SchoolMapCard.Put(heading, new Vector2(left, 262), SchoolMapCard.Width, TextAlignmentOptions.Center);
            string goal = Objective?.Invoke();
            var text = DialogCard.Label(card.Card, "Tujuan", string.IsNullOrWhiteSpace(goal) ? "Jelajahi sekolah." : goal, card.Small, 30);
            text.textWrappingMode = TextWrappingModes.Normal;
            text.rectTransform.anchoredPosition = new Vector2(left, 148);
            text.rectTransform.sizeDelta = new Vector2(SchoolMapCard.Width - 20, 170);
            text.alignment = TextAlignmentOptions.Top;

            float y = 8;
            card.Legend(MapMarkers.Symbol.Player, "Posisimu", y);
            if (hud.Target) card.Legend(MapMarkers.Symbol.Goal, "Tujuan", y -= 64);
            if (hud.Pursuer) card.Legend(MapMarkers.Symbol.Pursuer, "Hindari orang ini", y - 64);
            var close = card.CloseButton(() => overlay?.Dismiss());
            close.navigation = new Navigation { mode = Navigation.Mode.None };
            DialogCard.Focus(card.Card, close);
            Track();
        }

        private void LateUpdate()
        {
            if (card != null) Track();
        }

        private void Track()
        {
            if (!hud.Player) return;
            Vector2 origin = Flat(hud.Player.position);
            card.Track(origin, hud.SchoolOffset, hud.Player.eulerAngles.y * Mathf.Deg2Rad,
                hud.Target ? Flat(hud.Target.position) - origin : null, hud.RouteCount,
                hud.Pursuer ? Flat(hud.Pursuer.position) - origin : null, hud.PursuerFacing);
        }

        private static Vector2 Flat(Vector3 v) => new Vector2(v.x, v.z);

        private void Release()
        {
            held = false;
            Time.timeScale = previousTime;
            var state = GameStateManager.Instance;
            if (state && state.CurrentState == GameState.Paused) state.SetState(GameState.Playing);
            Cursor.lockState = previousLock;
            Cursor.visible = previousCursor;
        }

        private void OnDisable()
        {
            if (overlay != null) overlay.Dismiss();
            if (held) Release();
        }

        private void OnDestroy()
        {
            toggle?.Dispose();
            devices?.Dispose();
        }
    }
}
