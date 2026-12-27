using UnityEngine;
using UnityEngine.UI;

namespace BullyingGame.UI
{
    // The plan moves as one cached UI mesh. Only the small route and marker layer changes.
    [RequireComponent(typeof(CanvasRenderer))]
    internal abstract class MapGraphic : MaskableGraphic
    {
        protected static readonly Color32 Ink = new(20, 36, 55, 255);
        protected static readonly Color32 Gold = new(255, 199, 49, 255);
        protected VertexHelper mesh;

        protected void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color32 tint)
        {
            int i = mesh.currentVertCount;
            mesh.AddVert(a, tint, Vector2.zero);
            mesh.AddVert(b, tint, Vector2.zero);
            mesh.AddVert(c, tint, Vector2.zero);
            mesh.AddVert(d, tint, Vector2.zero);
            mesh.AddTriangle(i, i + 1, i + 2);
            mesh.AddTriangle(i, i + 2, i + 3);
        }

        protected void Stroke(Vector2 a, Vector2 b, float width, Color32 tint)
        {
            Vector2 side = Vector2.Perpendicular((b - a).normalized) * (width * .5f);
            Quad(a + side, b + side, b - side, a - side, tint);
        }

        protected void Disc(Vector2 center, float radius, Color32 tint)
        {
            const int segments = 20;
            int start = mesh.currentVertCount;
            mesh.AddVert(center, tint, Vector2.zero);
            for (int i = 0; i < segments; i++)
            {
                float angle = i * (-2 * Mathf.PI / segments);
                mesh.AddVert(center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius, tint, Vector2.zero);
                mesh.AddTriangle(start, start + 1 + i, start + 1 + (i + 1) % segments);
            }
        }
    }

    internal sealed class SchoolMapGraphic : MapGraphic
    {
        internal const float Scale = 5.4f;
        static readonly Color32 Wall = new(60, 81, 106, 255);
        static readonly Color32 Room = new(187, 208, 221, 255);
        static readonly Color32 Walk = new(248, 240, 216, 255);
        static readonly Color32 Lawn = new(88, 163, 132, 255);

        // X/Z measurements of the school prefab in Level01, including door openings.
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            mesh = vh;
            mesh.Clear();
            Box(-78, -47, 67, 43, new Color32(213, 207, 181, 255));
            Line(-78,43,67,43);
            Line(-78,-47,-78,43);
            Line(67,-47,67,43);
            Line(-78,-47,-12,-47);
            Line(1,-47,67,-47);
            Box(-49, 17, 37, 24, Walk);
            Line(-49,17,-9,17);
            Line(-2,17,37,17);
            foreach (float x in new[] { -31.2f, -17.5f, 3.3f, 17f })
                Box(x-5.75f,11.8f,x+5.75f,15.2f,Lawn);
            Box(43.7f, -5, 50, 36, Walk);
            Box(37.2f, -41, 44, -11.5f, Walk);
            Box(-74, -8, -53, 19, Walk);
            Box(-74, -38, -59, -20, Room);
            Frame(-74, -38, -59, -20);
            Box(-27, -35.7f, 15, -25, Walk);
            foreach (float z in new[] { -35.1f, -25.7f })
            {
                Line(-26.7f,z,-9.6f,z);
                Line(-1.8f,z,15.2f,z);
            }
            Box(-49, 23.5f, 36.7f, 37.6f, Room);
            Line(-49,37.6f,36.7f,37.6f);
            foreach (float x in new[] { -49f, -27.3f, -5.5f, 16.2f, 36.7f })
                Line(x,23.5f,x,37.6f);
            Line(-49,23.5f,-31,23.5f);
            Line(-28,23.5f,-10.5f,23.5f);
            Line(-7.5f,23.5f,11,23.5f);
            Line(14,23.5f,32,23.5f);
            Line(35,23.5f,36.7f,23.5f);
            EastRoom(49.5f,-5.3f,7.6f,-1.4f);
            EastRoom(49.5f,7.6f,22.3f,11.2f);
            EastRoom(49.5f,22.3f,36.1f,26.1f);
            EastRoom(43.4f,-40.9f,-12,-25.5f);
            Box(-73.3f,-7.5f,-56.9f,18.1f,Room);
            Line(-73.3f,-7.5f,-73.3f,18.1f);
            Line(-73.3f,-7.5f,-53,-7.5f);
            Line(-73.3f,18.1f,-53,18.1f);
            Line(-56.9f,-7.5f,-56.9f,-1);
            Line(-56.9f,12.3f,-56.9f,18.1f);
            Box(-28.4f,-14.5f,17,10.5f,Lawn);
            Frame(-27,-13,15.6f,9,true);
            Line(-5.7f,-13,-5.7f,9,true);
            Disc(new Vector2(-5.7f,-2)*Scale, 4*Scale, Walk);
            Disc(new Vector2(-5.7f,-2)*Scale, 3.6f*Scale, Lawn);
            Box(-48.8f,-17.8f,-40.8f,6.2f,Lawn);
            Box(28.9f,-16.4f,37.3f,6.6f,Lawn);
            foreach (var p in new[] {new Vector2(-44,-10),new Vector2(-44,10),new Vector2(-43.6f,-30),
                new Vector2(33,2.7f),new Vector2(33,-12.4f),new Vector2(27.7f,-27.3f)})
            {
                Disc(p*Scale, 3.1f*Scale, new Color32(49,117,99,255));
                Disc((p+Vector2.up*.5f)*Scale, 2.4f*Scale, new Color32(122,190,135,255));
            }
            mesh = null;
        }

        void EastRoom(float x, float low, float high, float door)
        {
            Box(x,low,62.1f,high,Room);
            Line(x,low,62.1f,low);
            Line(x,high,62.1f,high);
            Line(62.1f,low,62.1f,high);
            Line(x,low,x,door-1.5f);
            Line(x,door+1.5f,x,high);
        }

        void Box(float x, float y, float right, float top, Color32 tint) =>
            Quad(new Vector2(x,y)*Scale, new Vector2(x,top)*Scale,
                new Vector2(right,top)*Scale, new Vector2(right,y)*Scale, tint);

        void Frame(float x, float y, float right, float top, bool field = false)
        {
            Line(x,y,x,top,field);
            Line(x,top,right,top,field);
            Line(right,top,right,y,field);
            Line(right,y,x,y,field);
        }

        void Line(float x, float y, float right, float top, bool field = false)
        {
            Vector2 a = new Vector2(x,y)*Scale;
            Vector2 b = new Vector2(right,top)*Scale;
            float width = field ? 2 : 5;
            Vector2 cap = (b-a).normalized * (width*.5f);
            Stroke(a-cap, b+cap, width, field ? Walk : Wall);
        }
    }

    internal sealed class MapMarkers : MapGraphic
    {
        internal Vector3[] corners = new Vector3[48];
        // The enlarged map shows true positions instead of keeping pins inside the round minimap.
        internal bool whole;
        // A legend shows a single symbol in its centre.
        internal enum Symbol { All, Player, Goal, Pursuer }
        internal Symbol only;
        internal int count;
        internal Vector2 origin;
        internal Vector2? goal, enemy;
        internal Vector2 enemyFacing;
        internal float yaw;

        Vector2 Pin(Vector2 offset)
        {
            if (whole) return offset * SchoolMapGraphic.Scale;
            Vector2 direction = offset.sqrMagnitude < .001f ? Vector2.up : offset.normalized;
            return direction * Mathf.Clamp(offset.magnitude * SchoolMapGraphic.Scale, 34, direction.y > .96f ? 70 : 81);
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            mesh = vh;
            mesh.Clear();
            if (only == Symbol.Goal || only == Symbol.Pursuer)
            {
                if (only == Symbol.Goal) GoalMark(Vector2.zero);
                else PursuerMark(Vector2.zero);
                mesh = null;
                return;
            }
            if (goal.HasValue)
            {
                Route(7, Ink);
                Route(3.5f, Gold);
                GoalMark(Pin(goal.Value));
            }
            if (enemy.HasValue)
            {
                var pin = Pin(enemy.Value);
                if (!whole && goal.HasValue && (pin - Pin(goal.Value)).sqrMagnitude < 30*30)
                    pin = pin.normalized * (Pin(goal.Value).magnitude > 53 ? 30 : 72);
                if (enemyFacing != Vector2.zero)
                {
                    var side = Vector2.Perpendicular(enemyFacing);
                    var tip = pin + enemyFacing * 25;
                    Quad(tip, pin + enemyFacing * 10 + side * 9, pin, pin + enemyFacing * 10 - side * 9, Ink);
                    Quad(tip - enemyFacing * 3, pin + enemyFacing * 11 + side * 6,
                        pin + enemyFacing * 6, pin + enemyFacing * 11 - side * 6, Gold);
                }
                PursuerMark(pin);
            }
            Vector2 up = new Vector2(Mathf.Sin(yaw), Mathf.Cos(yaw));
            Vector2 left = Vector2.Perpendicular(up);
            Dart(16, Ink);
            Dart(12, Color.white);
            Dart(9, new Color32(0,158,219,255));
            mesh = null;
            void Dart(float r, Color32 tint) =>
                Quad(up*r, (-left*.78f - up*.83f)*r, -up*.5f*r, (left*.78f - up*.83f)*r, tint);
        }

        void GoalMark(Vector2 pin)
        {
            Diamond(pin, 17, Ink);
            Diamond(pin, 13.5f, Gold);
            Stroke(pin + Vector2.up*7, pin - Vector2.up*2, 3.6f, Ink);
            Disc(pin - Vector2.up*6, 2, Ink);
        }

        void PursuerMark(Vector2 pin)
        {
            Disc(pin, 14, Ink);
            Disc(pin, 11.5f, new Color32(221,48,65,255));
            // Angry eyes distinguish the pursuer even without colour.
            Stroke(pin + new Vector2(-8,4), pin + new Vector2(-1,0), 3.5f, Color.white);
            Stroke(pin + new Vector2(8,4), pin + new Vector2(1,0), 3.5f, Color.white);
        }

        void Diamond(Vector2 p, float r, Color32 tint) =>
            Quad(p + Vector2.up*r, p + Vector2.right*r, p - Vector2.up*r, p - Vector2.right*r, tint);

        void Route(float width, Color32 tint)
        {
            Vector2 previous = Vector2.zero;
            for (int i = 1; i <= count; i++)
            {
                Vector2 point = i == count ? goal.Value : new Vector2(corners[i].x, corners[i].z) - origin;
                point *= SchoolMapGraphic.Scale;
                Stroke(previous, point, width, tint);
                if (!whole && point.sqrMagnitude > 110 * 110) break;
                previous = point;
            }
        }
    }

    internal static class FootArrow
    {
        // Bake both chevrons and the soft falloff once when building the HUD.
        internal static Texture2D CreateTexture()
        {
            const int size = 144;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Foot guidance",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Abs(x + .5f - size * .5f) * .5f;
                float dy = (y + .5f - size * .5f) * .5f;
                Color lead = Chevron(dx, dy - 23f, 25f);
                Color tail = Chevron(dx, dy + 5f, 29f);
                pixels[y * size + x] = lead.a > tail.a ? lead : tail;
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private static Color Chevron(float x, float y, float width)
        {
            float t = Mathf.Clamp01(x / width);
            float strength = 1f - t * t;
            float distance = Mathf.Abs(y + .87f * x) - 5.8f * (1f - t);
            float core = Mathf.Clamp01(.5f - distance * .65f);
            float falloff = Mathf.Max(0f, distance) / 7f;
            float glow = Mathf.Exp(-falloff * falloff);
            return new Color(1f, .53f + .18f * core * strength, .065f + .17f * core * strength,
                strength * (.62f * core + .34f * glow));
        }
    }
}
