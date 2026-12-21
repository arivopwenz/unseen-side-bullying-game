using UnityEngine;
using UnityEngine.UI;

namespace BullyingGame.UI
{
    // A single canvas mesh. Extend the scenery beyond the composition on wide and tall displays.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class EpilogueSunset : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            float w = rectTransform.rect.width * .5f;
            float h = rectTransform.rect.height * .5f;
            var sky = new Color32(54, 47, 113, 255);
            var violet = new Color32(139, 87, 157, 255);
            var rose = new Color32(239, 125, 145, 255);
            var peach = new Color32(255, 196, 125, 255);
            var hills = new Color32(117, 65, 116, 255);
            var ink = new Color32(47, 36, 80, 255);
            var night = new Color32(24, 23, 55, 255);
            var light = new Color32(255, 233, 164, 255);

            void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color32 top, Color32 bottom)
            {
                int i = mesh.currentVertCount;
                mesh.AddVert(a, top, Vector2.zero);
                mesh.AddVert(b, top, Vector2.zero);
                mesh.AddVert(c, bottom, Vector2.zero);
                mesh.AddVert(d, bottom, Vector2.zero);
                mesh.AddTriangle(i, i + 1, i + 2);
                mesh.AddTriangle(i, i + 2, i + 3);
            }
            void Band(float upper, float lower, Color32 top, Color32 bottom) =>
                Quad(new(-w, upper), new(w, upper), new(w, lower), new(-w, lower), top, bottom);
            void Box(float x, float y, float width, float height, Color32 color) =>
                Quad(new(x,y), new(x+width,y), new(x+width,y-height), new(x,y-height), color, color);
            void Oval(float x, float y, float rx, float ry, Color32 color, int count = 24)
            {
                int first = mesh.currentVertCount;
                for (int j = 0; j < count; j++)
                {
                    float angle = j * Mathf.PI * 2 / count;
                    mesh.AddVert(new Vector2(x + Mathf.Cos(angle) * rx, y + Mathf.Sin(angle) * ry), color, Vector2.zero);
                    if (j > 1) mesh.AddTriangle(first, first + j, first + j - 1);
                }
            }
            void Spark(float x, float y, float r)
            {
                Quad(new(x,y+r),new(x+r*.2f,y),new(x,y-r),new(x-r*.2f,y),light,light);
                Quad(new(x-r*.7f,y),new(x,y+r*.15f),new(x+r*.7f,y),new(x,y-r*.15f),light,light);
            }

            Band(h, 535, sky, sky);
            Band(535, 300, sky, violet);
            Band(300, 92, violet, rose);
            Band(92, -126, rose, peach);
            Band(-126, -h, peach, peach);
            var random = new System.Random(25);
            for (int i = 0; i < 105; i++)
            {
                float x = (float)random.NextDouble() * 2 * w - w;
                float y = (float)random.NextDouble() * h;
                float r = 1 + i % 3;
                Oval(x, y, r, r, new Color32(255, 244, 198, (byte)(80 + i % 5 * 29)), 8);
            }
            Spark(-834, 378, 22); Spark(-210, 424, 15); Spark(31, 329, 26);
            Spark(872, 342, 19); Spark(-889, 144, 12); Spark(0, 90, 13);
            for (int i = 7; i > 0; i--)
                Oval(-71, -88, 92 + 32*i, 92 + 32*i, new Color32(255, 215, 106, 19), 64);
            Oval(-71, -88, 92, 92, new Color32(255, 241, 175, 255), 64);
            for (int i = 0; i < 16; i++)
            {
                float x = random.Next(-1150, 1150), y = random.Next(-80, 285);
                float width = random.Next(80, 260);
                Oval(x, y, width, 4 + i % 7, new Color32(255, 202, 163, 68));
                Oval(x+40, y-14, width*.53f, 3, new Color32(255, 195, 155, 75));
            }

            // Roofs and classroom windows along the two edges of the schoolyard.
            for (float x = -w; x < w + 120; x += 103)
                Oval(x, -191, 156, random.Next(65, 100), hills);
            void School(float x, float y, int rooms)
            {
                float width = rooms * 60 + 24;
                Box(x, y, width, 220, ink);
                Quad(new(x+34,y+50), new(x+width-34,y+50), new(x+width+18,y), new(x-18,y), ink, ink);
                for (int i = 0; i < rooms; i++)
                {
                    var pane = i % 3 == 0 ? hills : new Color32(241, 148, 121, 255);
                    Box(x+20+60*i, y-19, 16, 31, pane);
                    Box(x+40+60*i, y-19, 16, 31, pane);
                }
            }
            School(-1080, -86, 8);
            School(686, -52, 7);
            for (float x = -w; x <= w + 100; x += 54)
            {
                float radius = random.Next(42, 80);
                Oval(x, -197, radius, radius, ink);
            }
            for (int i = 0; i < 2; i++)
            {
                float sign = i == 0 ? -1 : 1;
                float x = sign * 970;
                Box(x-19, 36, 38, 231, ink);
                for (int j = 0; j < 12; j++)
                    Oval(x+random.Next(-95,96), random.Next(-25,101), 66, 58, ink);
            }
            Band(-182, -360, ink, night);
            Band(-360, -h, night, night);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                Spark(sign*787, -287, 13);
                Spark(sign*699, -343, 6);
                Spark(sign*485, -425, 9);
            }
        }
    }
}
