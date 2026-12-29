using System.Collections.Generic;
using BullyingGame.Core;
using BullyingGame.UI;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.AI;

namespace BullyingGame.Prologue
{
    public sealed class PrologueHud : MonoBehaviour
    {
        [SerializeField] private Canvas canvas;
        [Tooltip("Slot teman yang belum dikenal.")]
        [SerializeField] private Sprite emptyFriend;

        private static readonly Color Gold = new Color32(255, 212, 91, 255);
        private static readonly Color PanelColor = new Color32(22, 30, 32, 246);
        private readonly List<Object> runtimeAssets = new List<Object>();
        private PrologueFlow flow;
        private FriendRoster friends;
        private RectTransform friendArea;
        private PrologueFlow.Territory[] territories;
        private Transform player, target;
        private Text lesson, prompt, badge;
        private TMPro.TMP_Text objective, mapHint, mapBadge;
        private SchoolMapCard mapCard;
        private SchoolMapView levelMap;
        private Transform pursuer;
        private RectTransform plan;
        private Image arrow;
        private const float ArrowPeriod = 7f, ArrowDuration = 2f, ArrowFade = .2f;
        private float arrowStart = -1f;
        private float arrivalRadius = 1.5f;
        private Transform targetIdentity;
        private Vector3[] routeCorners;
        private int routeCount;
        private MapMarkers markers;
        private Vector2 schoolOffset;
        private NavMeshPath path;
        private float nextRouteUpdate;
        private GameObject map;
        private Button[] buttons;
        private Button closeButton;
        private string walk, jump, sprint, interact;
        private TMPro.TMP_Text[] mapStates;
        private Image[] pins, marks;
        private float badgeUntil;
        private Font font;

        internal void Initialize(PrologueFlow owner, PrologueFlow.Territory[] rooms, Transform actor)
        {
            flow = owner;
            territories = rooms;
            player = actor;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Sprite circle = MakeSprite(Minimap.MakeCircleTexture(96));
            RectTransform root = AddRect(canvas.transform, "Prologue HUD", new Vector2(.5f, .5f), Vector2.zero, Vector2.zero);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.sizeDelta = Vector2.zero;
            Vector2 topLeft = new Vector2(0, 1);
            // Same layout as the later chapters: goal on top, map on the right, controls on the left.
            Vector2 top = new Vector2(.5f, 1);

            BuildMinimap(root, circle);
            mapHint = AddMapHint(root);
            lesson = AddText(root, "", topLeft, new Vector2(198, -115), new Vector2(340, 180), 27, TextAnchor.MiddleLeft);
            objective = AddObjective(root);
            prompt = AddText(root, "", new Vector2(.5f, 0), new Vector2(0, 88), new Vector2(630, 56), 27);
            badge = AddText(root, "", top, new Vector2(0, -118), new Vector2(520, 62), 25);
            badge.color = Gold;
            // Built before the map so the enlarged map covers the friend list.
            friendArea = AddRect(root, "Area Teman", Vector2.zero, Vector2.zero, Vector2.zero);
            friendArea.anchorMax = Vector2.one;
            BuildMap(root, circle);
        }

        internal RectTransform InitializeMinimap(RectTransform parent, Transform actor)
        {
            player = actor;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var circle = MakeSprite(Minimap.MakeCircleTexture(192));
            var minimap = BuildMinimap(parent, circle);
            if (plan != null)
            {
                levelMap = gameObject.AddComponent<SchoolMapView>();
                levelMap.Initialize(this, AddMapHint(parent), circle);
            }
            return minimap;
        }

        /// <summary>The goal text that the enlarged map repeats next to the plan.</summary>
        internal void SetMapObjective(System.Func<string> text)
        {
            if (levelMap) levelMap.Objective = text;
        }

        internal Transform Player => player;
        internal Transform Target => target;
        internal Transform Pursuer => pursuer;
        internal Vector2 PursuerFacing => markers.enemyFacing;
        internal Vector2 SchoolOffset => schoolOffset;
        internal Vector3[] RouteCorners => routeCorners;
        internal int RouteCount => routeCount;
        internal static string MapHint(string key) => $"[{key}]  Perbesar peta";

        private static TMPro.TMP_Text AddMapHint(RectTransform root)
        {
            var hint = StoryOverlay.Text(root, "Petunjuk peta", "", new Vector2(-132, -260), new Vector2(256, 32), 22);
            hint.rectTransform.anchorMin = hint.rectTransform.anchorMax = Vector2.one;
            hint.alignment = TMPro.TextAlignmentOptions.Center;
            hint.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            hint.enableAutoSizing = true;
            hint.fontSizeMin = 16;
            hint.fontSizeMax = 22;
            hint.raycastTarget = false;
            var font = Level03PresentationAssets.Load()?.ObjectiveFont;
            if (font) hint.font = font;
            return hint;
        }

        internal void SetMinimapTarget(Transform destination, Transform identity = null)
        {
            // Level 01 moves a shared navigation anchor between different objectives.
            if (!identity) identity = destination;
            if (target != destination || targetIdentity != identity)
            {
                nextRouteUpdate = 0;
                arrowStart = -1f;
            }
            target = destination;
            targetIdentity = identity;
        }

        internal void SetMinimapActor(Transform actor)
        {
            player = actor;
            nextRouteUpdate = 0;
            arrowStart = -1f;
        }

        private static Vector2 Flat(Vector3 v) => new Vector2(v.x, v.z);

        private static TMPro.TMP_Text AddObjective(RectTransform root)
        {
            var assets = Level03PresentationAssets.Load();
            var bar = StoryOverlay.Rect(root, "Tujuan Quest", new Vector2(0, -44), new Vector2(870, 60));
            bar.anchorMin = bar.anchorMax = new Vector2(.5f, 1);
            var image = bar.gameObject.AddComponent<Image>();
            image.sprite = assets?.ObjectiveBackground;
            image.raycastTarget = false;
            if (!image.sprite) image.color = PanelColor;
            var text = StoryOverlay.Text(bar, "Tujuan", "", Vector2.zero, new Vector2(820, 54), 30);
            if (assets?.ObjectiveFont) text.font = assets.ObjectiveFont;
            text.alignment = TMPro.TextAlignmentOptions.Center;
            text.enableAutoSizing = true;
            text.fontSizeMin = 22;
            text.fontSizeMax = 30;
            bar.gameObject.SetActive(false);
            return text;
        }

        private RectTransform BuildMinimap(RectTransform root, Sprite circle)
        {
            var center = Vector2.one * .5f;
            var mini = AddImage(root, "Minimap", Vector2.one,
                new Vector2(-132, -132), Vector2.one * 218, new Color32(20,36,55,255), circle);
            AddImage(mini.transform, "Rim", center, Vector2.zero, Vector2.one * 208, new Color32(254,227,157,255), circle);
            var area = AddImage(mini.transform, "Area", center, Vector2.zero, Vector2.one * 202,
                new Color32(91,148,131,255), circle);
            area.gameObject.AddComponent<Mask>();
            // The paving has a different size in some scenes, so the school itself is the reference.
            var school = GameObject.Find("AreaSekolah");
            var paving = school != null ? null : GameObject.Find("TanahPaving");
            if (school != null || paving != null)
            {
                schoolOffset = school != null ? Flat(school.transform.position) - new Vector2(-5.6f, -2.6f)
                    : Flat(paving.transform.position) - new Vector2(-4.39f, -5.35f);
                plan = AddRect(area.transform, "School plan", center, Vector2.zero, Vector2.one * 1000);
                plan.gameObject.AddComponent<SchoolMapGraphic>().raycastTarget = false;
            }
            markers = AddRect(area.transform, "Route and markers", center, Vector2.zero, Vector2.one * 202)
                .gameObject.AddComponent<MapMarkers>();
            markers.raycastTarget = false;
            var north = AddImage(mini.transform, "North", new Vector2(.5f,1),
                new Vector2(0,-7), Vector2.one*28, new Color32(20,36,55,255), circle);
            AddText(north.transform, "N", center, Vector2.zero, Vector2.one*26, 17);
            InitializeDirection(root, player);
            return mini.rectTransform;
        }

        internal void InitializeDirection(RectTransform root, Transform actor, float radius = 1.5f)
        {
            SetMinimapActor(actor);
            arrivalRadius = radius;
            routeCorners = markers != null ? markers.corners : new Vector3[48];
            arrow = AddImage(root, "Foot direction", Vector2.one * .5f, Vector2.zero, Vector2.one * 72,
                Color.white, MakeSprite(FootArrow.CreateTexture()));
            arrow.gameObject.SetActive(false);
        }

        internal void SetPursuer(Transform actor, bool showFacing = false)
        {
            pursuer = actor;
            if (!markers) return;
            Vector2 facing = showFacing && actor ? Flat(actor.forward).normalized : Vector2.zero;
            if (markers.enemyFacing == facing) return;
            markers.enemyFacing = facing;
            markers.SetVerticesDirty();
        }

        private void UpdateRoute(Vector3 from, Vector3 to)
        {
            nextRouteUpdate = Time.unscaledTime + .3f;
            path ??= new NavMeshPath();
            routeCount = 0;
            if (NavMesh.SamplePosition(from, out var start, 2, NavMesh.AllAreas) &&
                NavMesh.SamplePosition(to, out var end, 3, NavMesh.AllAreas) &&
                NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, path) &&
                path.status == NavMeshPathStatus.PathComplete)
                routeCount = path.GetCornersNonAlloc(routeCorners);
            if (markers != null) markers.count = routeCount;
        }

        private bool ArrowDue()
        {
            if (!arrow) return false;
            var state = GameStateManager.Instance;
            if (!player || !target || Time.timeScale <= 0 || (map && map.activeSelf) ||
                (state && state.CurrentState != GameState.Playing) ||
                (LoadingScreenController.Instance && LoadingScreenController.Instance.IsLoading) ||
                BullyingGame.Campaign.ChapterClosingTransition.IsOpening)
            {
                arrow.gameObject.SetActive(false);
                return false;
            }
            if (arrowStart < 0f) arrowStart = Time.time;
            float elapsed = (Time.time - arrowStart) % ArrowPeriod;
            if (elapsed >= ArrowDuration || Flat(target.position - player.position).sqrMagnitude <= arrivalRadius * arrivalRadius)
            {
                arrow.gameObject.SetActive(false);
                return false;
            }
            float fade = Mathf.Min(elapsed, ArrowDuration - elapsed) / ArrowFade;
            arrow.canvasRenderer.SetAlpha(Mathf.SmoothStep(0f, 1f, fade));
            return true;
        }

        private void PositionArrow(Vector2 heading)
        {
            if (heading.sqrMagnitude < .01f)
            {
                arrow.gameObject.SetActive(false);
                return;
            }
            var cam = UnityEngine.Camera.main;
            bool visible = cam != null;
            if (visible)
            {
                var screen = cam.WorldToScreenPoint(player.position + Vector3.up * .12f);
                visible = screen.z > 0;
                var parent = (RectTransform)arrow.transform.parent;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screen, null, out var feet);
                Vector2 forward = Flat(cam.transform.forward).normalized;
                if (forward.sqrMagnitude < .01f) forward = Flat(cam.transform.up).normalized;
                float angle = Vector2.SignedAngle(forward, heading);
                Vector2 radial = Quaternion.Euler(0, 0, angle) * Vector3.up;
                // Keep the rear arc visible when the camera crops the player's shoes.
                feet.y = Mathf.Max(feet.y, parent.rect.yMin + 84);
                arrow.rectTransform.anchoredPosition = feet + Vector2.Scale(radial, new Vector2(108,48));
                arrow.rectTransform.localRotation = Quaternion.Euler(0, 0, angle);
            }
            arrow.gameObject.SetActive(visible);
        }

        internal void SetTutorial(bool moved, bool jumped, bool sprinted, bool hide)
        {
            lesson.gameObject.SetActive(!hide);
            lesson.text = "Tutorial\n" + Control(walk, moved) + "\n" + Control(jump, jumped) +
                "\n" + Control(sprint, sprinted) + "\n" + interact;
        }

        internal void SetBindings(string moveKey, string jumpKey, string sprintKey, string interaction, string mapKey)
        {
            walk = $"[{moveKey}]  Jalan";
            jump = $"[{jumpKey}]  Lompat";
            sprint = $"[{sprintKey}]  Lari";
            interact = interaction + (StoryInput.InteractKey == StoryInput.TalkKey ? "Interaksi" : $"Objek   [{StoryInput.TalkKey}] Bicara");
            mapHint.text = MapHint(mapKey);
        }

        private static string Control(string label, bool done) => done ? "<color=#aedab6>" + label + "</color>" : label;

        internal void SetMapAvailable(bool available) => mapHint.gameObject.SetActive(available);
        internal void SetRoute(NavMeshPath route)
        {
            markers.count = routeCount = route == null ? 0 : route.GetCornersNonAlloc(routeCorners);
            markers.SetVerticesDirty();
        }

        internal void SetObjective(string text, Transform destination, bool gps)
        {
            objective.text = text;
            objective.transform.parent.gameObject.SetActive(!string.IsNullOrEmpty(text));
            SetMinimapTarget(destination);
            SetRoute(null);
            if (destination == null) lesson.gameObject.SetActive(false);
        }

        internal void SetPrompt(string text) => prompt.text = text;

        internal void InitializeFriends(int count) => friends = FriendRoster.Create(friendArea, emptyFriend, count);
        internal void ShowFriends(bool visible) { if (friends) friends.SetVisible(visible); }
        internal void RevealFriend(Sprite portrait) { if (friends) friends.Reveal(portrait); }

        internal void ShowBadge(string room, int count, int total)
        {
            badge.text = $"Badge Penjelajah Sekolah  {count}/{total}\n{room}";
            badgeUntil = Time.unscaledTime + 4.5f;
        }

        internal void ShowMap(bool visible)
        {
            map.SetActive(visible);
            if (!visible) return;
            int count = 0;
            Button first = null, last = null;
            for (int i = 0; i < territories.Length; i++)
            {
                bool visited = flow.IsVisited(i);
                bool selectable = flow.CanSelect(i) && !visited;
                if (visited) count++;
                bool open = selectable || flow.CanExplore(i);
                mapStates[i].text = visited ? "Dikunjungi" : selectable ? "Pilih tujuan" : open ? "Belum dikunjungi" : "Terkunci";
                pins[i].color = marks[i].color = visited ? Visited : open ? Gold : Locked;
                var colors = ColorBlock.defaultColorBlock;
                colors.disabledColor = visited ? Visited : open ? Color.white : Locked;
                buttons[i].colors = colors;
                buttons[i].interactable = selectable;
                if (!selectable) continue;
                if (first == null) first = buttons[i];
                Link(buttons[i], last, closeButton);
                if (last != null) Link(last, last.navigation.selectOnUp, buttons[i]);
                last = buttons[i];
            }
            Link(closeButton, last, null);
            mapBadge.text = $"Penjelajah Sekolah {count}/{territories.Length}";
            (first != null ? first : closeButton).Select();
        }

        private static void Link(Button button, Selectable up, Selectable down) =>
            button.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = up, selectOnDown = down };

        private void LateUpdate()
        {
            bool showArrow = ArrowDue();
            if (!showArrow && arrow) GroundMarker.SyncGuide(arrow.transform);
            if (!player || (!markers && !showArrow)) return;
            if (badge != null) badge.gameObject.SetActive(Time.unscaledTime < badgeUntil);
            Vector2 origin = Flat(player.position);
            if (plan != null) plan.anchoredPosition = (schoolOffset - origin) * SchoolMapGraphic.Scale;
            float yaw = player.eulerAngles.y * Mathf.Deg2Rad;
            Vector2? enemy = pursuer != null ? Flat(pursuer.position) - origin : null;
            Vector2? goal = target != null ? Flat(target.position) - origin : null;
            bool changed = false;
            if (markers)
            {
                changed = markers.origin != origin || markers.yaw != yaw || markers.enemy != enemy || markers.goal != goal;
                markers.origin = origin;
                markers.yaw = yaw;
                markers.enemy = enemy;
                markers.goal = goal;
            }
            Vector2 heading = Vector2.zero;
            if (target != null)
            {
                if (flow == null && Time.unscaledTime >= nextRouteUpdate)
                {
                    UpdateRoute(player.position, target.position);
                    changed = true;
                }
                heading = goal.Value;
                // Indoor routes have short turns at doorways that the school map can skip.
                float cornerRadiusSquared = markers ? 1.44f : .09f;
                for (int i = 1; showArrow && i < routeCount; i++)
                {
                    Vector2 delta = Flat(routeCorners[i]) - origin;
                    if (delta.sqrMagnitude <= cornerRadiusSquared) continue;
                    heading = delta;
                    break;
                }
            }
            if (showArrow)
            {
                PositionArrow(heading);
                GroundMarker.SyncGuide(arrow.transform);
            }
            if (changed && markers) markers.SetVerticesDirty();
            if (map != null && map.activeSelf) mapCard.Track(origin, schoolOffset, yaw, goal, routeCount);
        }

        private static readonly Color Visited = new Color32(158, 226, 185, 255);
        private static readonly Color Locked = new Color32(205, 212, 220, 255);

        // The list numbers match the dots on the plan.
        private void BuildMap(RectTransform root, Sprite circle)
        {
            var overlay = DialogCard.Backdrop(root, "Peta / GPS");
            map = overlay.gameObject;
            mapCard = new SchoolMapCard(overlay, circle, routeCorners);
            const float column = SchoolMapCard.Column, width = SchoolMapCard.Width;
            mapBadge = DialogCard.Label(mapCard.Card, "Penjelajah", "", mapCard.Title, 30);
            SchoolMapCard.Put(mapBadge, new Vector2(column, 288), width, TMPro.TextAlignmentOptions.Center);
            buttons = new Button[territories.Length];
            mapStates = new TMPro.TMP_Text[territories.Length];
            pins = new Image[territories.Length];
            marks = new Image[territories.Length];
            for (int i = 0; i < territories.Length; i++)
            {
                int index = i;
                string number = (i + 1).ToString(), room = territories[i].name;
                buttons[i] = DialogCard.Tile(mapCard.Card, room, false, new Vector2(column, 216 - i * 84), new Vector2(width, 72),
                    () => flow.SelectTerritory(index));
                var tile = (RectTransform)buttons[i].transform;
                marks[i] = mapCard.Dot(tile, number, new Vector2(-width / 2 + 46, 4));
                SchoolMapCard.Put(DialogCard.Label(tile, "Nama", room, mapCard.Title, 26), new Vector2(-56, 4), 156, TMPro.TextAlignmentOptions.Left);
                mapStates[i] = DialogCard.Label(tile, "Status", "", mapCard.Small, 23);
                SchoolMapCard.Put(mapStates[i], new Vector2(106, 4), 172, TMPro.TextAlignmentOptions.Right);
                pins[i] = mapCard.Pin(number, room, Flat(territories[i].arrival.position) - schoolOffset);
            }
            closeButton = mapCard.CloseButton(() => flow.CloseMap());
            map.SetActive(false);
        }

        private Sprite MakeSprite(Texture2D texture)
        {
            var sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), Vector2.one * .5f);
            runtimeAssets.Add(sprite);
            runtimeAssets.Add(texture);
            return sprite;
        }

        private void OnDisable()
        {
            if (!arrow) return;
            arrow.gameObject.SetActive(false);
            GroundMarker.SyncGuide(arrow.transform);
        }

        private void OnDestroy()
        {
            foreach (var asset in runtimeAssets) Destroy(asset);
        }

        internal static RectTransform AddRect(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        internal static Image AddImage(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, Color color, Sprite sprite = null)
        {
            var image = AddRect(parent, name, anchor, position, size).gameObject.AddComponent<Image>();
            image.color = color;
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }

        private Text AddText(Transform parent, string value, Vector2 anchor, Vector2 position, Vector2 size, int fontSize,
            TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            var text = AddRect(parent, string.IsNullOrEmpty(value) ? "Label" : value, anchor, position, size).gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = fontSize;
            text.text = value;
            text.alignment = alignment;
            text.color = Color.white;
            text.raycastTarget = false;
            var shadow = text.gameObject.AddComponent<Shadow>();
            shadow.effectDistance = new Vector2(1.5f, -1.5f);
            return text;
        }
    }
}
