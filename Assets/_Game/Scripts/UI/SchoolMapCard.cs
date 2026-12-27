using System;
using BullyingGame.Prologue;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BullyingGame.UI
{
    // The corner minimap, enlarged: same plan, rim, route and markers, on the shared paper card.
    // The left side holds the plan. The right column is free for whoever opens the map.
    internal sealed class SchoolMapCard
    {
        internal const float Column = 520, Width = 430;
        // Middle of the drawn school plan, and how much larger it is than on the minimap.
        private static readonly Vector2 PlanCentre = new Vector2(-5.5f, -2);
        private const float Zoom = 1.2f;
        private static readonly Vector2 Centre = Vector2.one * .5f;
        private static readonly Color Navy = new Color32(20, 36, 55, 255);

        internal readonly RectTransform Card;
        internal readonly TMP_FontAsset Title, Small;
        private readonly RectTransform layout;
        private readonly MapMarkers markers;
        private readonly Sprite circle;

        internal SchoolMapCard(RectTransform parent, Sprite circle, Vector3[] corners)
        {
            this.circle = circle;
            var view = DialogCard.Frame(parent, new Vector2(1580, 860));
            view.Ribbon("Peta sekolah");
            Card = (RectTransform)view.transform;
            var assets = Level03PresentationAssets.Load();
            Title = assets ? assets.SpeakerFont : null;
            Small = assets ? assets.ObjectiveFont : null;

            var frame = PrologueHud.AddImage(Card, "Bingkai", Centre, new Vector2(-236, -22), new Vector2(996, 666), Navy);
            PrologueHud.AddImage(frame.transform, "Rim", Centre, Vector2.zero, new Vector2(984, 654), new Color32(254, 227, 157, 255));
            layout = PrologueHud.AddImage(frame.transform, "Lokasi", Centre, Vector2.zero, new Vector2(972, 642),
                new Color32(91, 148, 131, 255)).rectTransform;
            layout.gameObject.AddComponent<RectMask2D>();
            var plan = PrologueHud.AddRect(layout, "School plan", Centre, Spot(Vector2.zero), Vector2.one * 1000);
            plan.localScale = Vector3.one * Zoom;
            plan.gameObject.AddComponent<SchoolMapGraphic>().raycastTarget = false;
            var north = PrologueHud.AddImage(frame.transform, "North", new Vector2(.5f, 1), new Vector2(0, -4), Vector2.one * 46, Navy, circle);
            DialogCard.Label(north.rectTransform, "N", "N", Title, 26).color = Color.white;
            markers = PrologueHud.AddRect(layout, "Route and markers", Centre, Vector2.zero, Vector2.one * 202)
                .gameObject.AddComponent<MapMarkers>();
            markers.raycastTarget = false;
            markers.transform.localScale = Vector3.one * Zoom;
            markers.whole = true;
            markers.corners = corners;
        }

        private static Vector2 Spot(Vector2 plan) => (plan - PlanCentre) * SchoolMapGraphic.Scale * Zoom;

        /// <summary>A numbered dot with a name tag at a point of the school plan.</summary>
        internal Image Pin(string number, string name, Vector2 plan)
        {
            var dot = Dot(layout, number, Spot(plan));
            Tag(dot.transform.parent, name, new Vector2(0, -40));
            markers.transform.SetAsLastSibling();
            return dot;
        }

        internal void Place(string name, Vector2 plan)
        {
            Tag(layout, name, Spot(plan));
            markers.transform.SetAsLastSibling();
        }

        // A paper tag keeps the name readable over walls and lawns.
        private void Tag(Transform parent, string name, Vector2 position)
        {
            var tag = PrologueHud.AddImage(parent, "Nama", Centre, position, Vector2.zero, new Color32(255, 250, 232, 255));
            var text = DialogCard.Label(tag.rectTransform, "Teks", name, Small, 21);
            Put(text, Vector2.zero, 170, TextAlignmentOptions.Center);
            tag.rectTransform.sizeDelta = new Vector2(text.GetPreferredValues(name, 400, 0).x + 14, 28);
        }

        internal Image Dot(RectTransform parent, string number, Vector2 position)
        {
            var ring = PrologueHud.AddImage(parent, "Nomor " + number, Centre, position, Vector2.one * 44, Navy, circle);
            var dot = PrologueHud.AddImage(ring.transform, "Warna", Centre, Vector2.zero, Vector2.one * 36, Color.white, circle);
            Put(DialogCard.Label(dot.rectTransform, "Angka", number, Title, 24), Vector2.zero, 34, TextAlignmentOptions.Center);
            return dot;
        }

        internal static void Put(TMP_Text label, Vector2 position, float width, TextAlignmentOptions side)
        {
            label.rectTransform.anchoredPosition = position;
            label.rectTransform.sizeDelta = new Vector2(width, 44);
            label.alignment = side;
        }

        internal Button CloseButton(Action clicked)
        {
            var button = DialogCard.Tile(Card, "Tutup", true, new Vector2(Column, -306), new Vector2(Width, 84), clicked);
            Put(DialogCard.Label((RectTransform)button.transform, "Label", "Tutup", Title, 34), new Vector2(0, 4),
                Width - 60, TextAlignmentOptions.Center);
            return button;
        }

        /// <summary>One line of the legend, drawn with the real map symbol.</summary>
        internal void Legend(MapMarkers.Symbol symbol, string meaning, float y)
        {
            var icon = PrologueHud.AddRect(Card, "Simbol", Centre, new Vector2(Column - Width / 2 + 38, y), Vector2.one * 48)
                .gameObject.AddComponent<MapMarkers>();
            icon.raycastTarget = false;
            icon.only = symbol;
            Put(DialogCard.Label(Card, "Keterangan", meaning, Small, 26), new Vector2(Column + 38, y), Width - 90, TextAlignmentOptions.Left);
        }

        /// <summary>Positions are relative to the school plan, except the route corners, which stay in world space.</summary>
        internal void Track(Vector2 origin, Vector2 schoolOffset, float yaw, Vector2? goal, int routeCount,
            Vector2? enemy = null, Vector2 enemyFacing = default)
        {
            markers.rectTransform.anchoredPosition = Spot(origin - schoolOffset);
            markers.origin = origin;
            markers.yaw = yaw;
            markers.goal = goal;
            markers.count = routeCount;
            markers.enemy = enemy;
            markers.enemyFacing = enemyFacing;
            markers.SetVerticesDirty();
        }
    }
}
