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
        [SerializeField] private Vector2 mapMin = new Vector2(-93, -55);
        [SerializeField] private Vector2 mapMax = new Vector2(48, 33);

        private static readonly Color Gold = new Color32(255, 212, 91, 255);
        private static readonly Color Muted = new Color32(170, 185, 183, 255);
        private static readonly Color PanelColor = new Color32(22, 30, 32, 246);
        private readonly List<Object> runtimeAssets = new List<Object>();
        private PrologueFlow flow;
        private PrologueFlow.Territory[] territories;
        private Transform player, target;
        private Text lesson, prompt, badge, mapHint, mapBadge;
        private TMPro.TMP_Text objective;
        private Image mapPlayer;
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
        private Text[] buttonLabels;
        private Image[] pins;
        private float badgeUntil;
        private Font font;

        internal void Initialize(PrologueFlow owner, PrologueFlow.Territory[] rooms, Transform actor)
        {
            flow = owner;
            territories = rooms;
            player = actor;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Sprite circle = MakeSprite(Minimap.MakeCircleTexture(96));
            Sprite triangle = MakeSprite(Minimap.MakeTriangleTexture(64));
            RectTransform root = AddRect(canvas.transform, "Prologue HUD", new Vector2(.5f, .5f), Vector2.zero, Vector2.zero);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.sizeDelta = Vector2.zero;
            Vector2 topLeft = new Vector2(0, 1);
            // Same layout as the later chapters: goal on top, map on the right, controls on the left.
            Vector2 topRight = Vector2.one;
            Vector2 top = new Vector2(.5f, 1);

            BuildMinimap(root, circle);
            mapHint = AddText(root, "", topRight, new Vector2(-132, -260), new Vector2(230, 30), 20);
            lesson = AddText(root, "", topLeft, new Vector2(198, -115), new Vector2(340, 180), 27, TextAnchor.MiddleLeft);
            objective = AddObjective(root);
            prompt = AddText(root, "", new Vector2(.5f, 0), new Vector2(0, 88), new Vector2(630, 56), 27);
            badge = AddText(root, "", top, new Vector2(0, -118), new Vector2(520, 62), 25);
            badge.color = Gold;
            BuildMap(root, circle, triangle);
        }

        internal RectTransform InitializeMinimap(RectTransform parent, Transform actor)
        {
            player = actor;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return BuildMinimap(parent, MakeSprite(Minimap.MakeCircleTexture(192)));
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
            var paving = GameObject.Find("TanahPaving");
            if (paving != null)
            {
                schoolOffset = Flat(paving.transform.position) - new Vector2(-4.39f, -5.35f);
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
            mapHint.text = $"[{mapKey}]  GPS";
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
            Button first = null;
            for (int i = 0; i < territories.Length; i++)
            {
                bool visited = flow.IsVisited(i);
                if (visited) count++;
                bool selectable = flow.CanSelect(i);
                buttonLabels[i].text = territories[i].name + (visited ? "  •  Dikunjungi" :
                    selectable ? "  •  Pilih tujuan" : "  •  Terkunci");
                buttonLabels[i].color = selectable ? Color.white : Muted;
                buttons[i].interactable = selectable && !visited;
                if (first == null && buttons[i].interactable) first = buttons[i];
                pins[i].gameObject.SetActive(selectable);
                pins[i].color = visited ? new Color32(158, 226, 185, 255) : Gold;
            }
            mapBadge.text = $"Penjelajah Sekolah  {count}/{territories.Length}";
            (first != null ? first : closeButton).Select();
        }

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
            if (map != null && map.activeSelf)
            {
                mapPlayer.rectTransform.anchoredPosition = MapPosition(player.position);
                mapPlayer.rectTransform.localRotation = Quaternion.Euler(0, 0, -player.eulerAngles.y);
            }
        }

        private void BuildMap(Transform root, Sprite circle, Sprite triangle)
        {
            Vector2 center = Vector2.one * .5f;
            var overlay = AddImage(root, "Peta / GPS", center, Vector2.zero, Vector2.zero, new Color32(5, 10, 12, 198));
            overlay.rectTransform.anchorMin = Vector2.zero;
            overlay.rectTransform.anchorMax = Vector2.one;
            overlay.rectTransform.sizeDelta = Vector2.zero;
            overlay.raycastTarget = true;
            map = overlay.gameObject;
            var panel = AddImage(map.transform, "Panel", center, Vector2.zero, new Vector2(960, 515), PanelColor);
            AddText(panel.transform, "Peta Sekolah", new Vector2(0, 1), new Vector2(150, -50), new Vector2(244, 45), 34, TextAnchor.MiddleLeft);
            closeButton = AddButton(panel.transform, "Tutup", new Vector2(372, 201), new Vector2(154, 45), () => flow.CloseMap());
            var layout = AddImage(panel.transform, "Lokasi", center, new Vector2(-212, -32), new Vector2(440, 350),
                new Color32(41, 64, 59, 255));
            mapMin = schoolOffset + new Vector2(-83, -52);
            mapMax = schoolOffset + new Vector2(72, 48);
            var overview = AddRect(layout.transform, "School plan", center, MapPosition(new Vector3(schoolOffset.x, 0, schoolOffset.y)), Vector2.one * 1000);
            overview.localScale = new Vector3(370f / (mapMax.x - mapMin.x), 280f / (mapMax.y - mapMin.y), 1) / SchoolMapGraphic.Scale;
            overview.gameObject.AddComponent<SchoolMapGraphic>().raycastTarget = false;
            AddText(layout.transform, "N", new Vector2(.5f, 1), new Vector2(0, -17), new Vector2(30, 22), 18);
            buttons = new Button[territories.Length];
            buttonLabels = new Text[territories.Length];
            pins = new Image[territories.Length];
            for (int i = 0; i < territories.Length; i++)
            {
                int index = i;
                buttons[i] = AddButton(panel.transform, territories[i].name,
                    new Vector2(225, 117 - i * Mathf.Min(54, 315f / Mathf.Max(1, territories.Length - 1))),
                    new Vector2(395, Mathf.Min(46, 278f / Mathf.Max(1, territories.Length - 1))), () => flow.SelectTerritory(index));
                buttonLabels[i] = buttons[i].GetComponentInChildren<Text>();
                pins[i] = AddImage(layout.transform, territories[i].name, center, MapPosition(territories[i].arrival.position),
                    new Vector2(17, 17), Gold, circle);
                AddText(pins[i].transform, territories[i].name, center, new Vector2(0, -19), new Vector2(135, 24), 16);
            }
            mapBadge = AddText(panel.transform, "", center, new Vector2(225, -211), new Vector2(390, 33), 21);
            mapBadge.color = Gold;
            mapPlayer = AddImage(layout.transform, "Aji", center, Vector2.zero, new Vector2(24, 24), Color.white, triangle);
            map.SetActive(false);
        }


        private Vector2 MapPosition(Vector3 point) => new Vector2(
            Mathf.Lerp(-185, 185, Mathf.InverseLerp(mapMin.x, mapMax.x, point.x)),
            Mathf.Lerp(-140, 140, Mathf.InverseLerp(mapMin.y, mapMax.y, point.z)));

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

        private static RectTransform AddRect(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        private static Image AddImage(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, Color color, Sprite sprite = null)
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

        private Button AddButton(Transform parent, string label, Vector2 position, Vector2 size, UnityEngine.Events.UnityAction click)
        {
            var image = AddImage(parent, label, Vector2.one * .5f, position, size, new Color32(57, 78, 74, 255));
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.gameObject.AddComponent<BullyingGame.UI.UICornerSelectIndicator>();
            button.onClick.AddListener(click);
            AddText(button.transform, label, Vector2.one * .5f, Vector2.zero, size, 22);
            return button;
        }
    }
}
