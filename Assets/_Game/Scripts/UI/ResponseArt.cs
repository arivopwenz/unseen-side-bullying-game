using UnityEngine;
using UnityEngine.UI;

namespace BullyingGame.UI
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ResponseArt : MaskableGraphic
    {
        internal enum Shape { Answer, Arrow, Clock, Countdown, Heading, Hint, Card }
        [SerializeField] private Shape shape;
        private float fraction = 1f;

        internal void SetCountdown(float value)
        {
            if (fraction == value) return;
            fraction = value;
            SetVerticesDirty();
        }

        internal static void DrawCard(RectTransform card, Color tint)
        {
            var art = card.gameObject.AddComponent<ResponseArt>();
            art.shape = Shape.Card;
            art.raycastTarget = false;
            art.color = tint;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Color32 ink = new Color32(13, 35, 72, 255);
            Color32 blue = new Color32(57, 112, 176, 255);
            Color32 sky = new Color32(147, 205, 249, 255);
            Color32 gold = new Color32(255, 211, 67, 255);
            Color32 amber = new Color32(229, 152, 28, 255);
            Color32 cream = new Color32(255, 249, 232, 255);
            Color32 shadow = new Color32(4, 17, 43, 95);
            float w = rectTransform.rect.width, h = rectTransform.rect.height;
            void Box(float x, float y, float width, float height, float r, Color32 tint)
                => RoundMesh.Round(mesh, x, y, width, height, r, tint);
            void Disc(float x, float y, float r, Color32 tint) => Box(x, y, 2*r, 2*r, r, tint);
            void Triangle(Vector2 a, Vector2 b, Vector2 c, Color32 tint)
            {
                int i = mesh.currentVertCount;
                mesh.AddVert(a, tint, Vector2.zero);
                mesh.AddVert(b, tint, Vector2.zero);
                mesh.AddVert(c, tint, Vector2.zero);
                mesh.AddTriangle(i, i + 1, i + 2);
            }
            void Star(float x, float y, float r)
            {
                var center = new Vector2(x, y);
                for (int i = 0; i < 4; i++)
                {
                    var a = (i % 2 == 0 ? Vector2.right : Vector2.up) * (i < 2 ? r : -r);
                    var b = Vector2.Perpendicular(a);
                    var inner = center + (a + b) * .26f;
                    Triangle(center, center + a, inner, gold);
                    Triangle(center, inner, center + b, gold);
                }
            }

            switch (shape)
            {
                case Shape.Answer:
                    Box(0,-12,w+6,h+5,39,shadow);
                    Box(0,-5,w,h+10,37,ink);
                    Box(0,-5,w-13,h-3,31,blue);
                    Box(0,1,w-13,h-15,30,sky);
                    Box(0,5,w-13,h-21,29,color);
                    break;
                case Shape.Arrow:
                    Disc(0,-2,45,ink);
                    Disc(0,-2,39,amber);
                    Disc(0,3,37,gold);
                    Disc(-21,23,4,cream);
                    Box(0,-6,13,32,6,ink);
                    Triangle(new Vector2(-23,3),new Vector2(0,26),new Vector2(23,3),ink);
                    break;
                case Shape.Clock:
                    Disc(0,-6,120,shadow);
                    Disc(0,0,119,ink);
                    Disc(0,0,112,blue);
                    Disc(0,0,98,ink);
                    break;
                case Shape.Countdown:
                    const int segments = 120;
                    for (int i = 0; i < segments && i < fraction * segments; i++)
                    {
                        float a = i * (Mathf.PI * 2 / segments);
                        float b = Mathf.Min((i+1f)/segments, fraction) * Mathf.PI * 2;
                        var u = new Vector2(-Mathf.Sin(a),Mathf.Cos(a));
                        var v = new Vector2(-Mathf.Sin(b),Mathf.Cos(b));
                        Triangle(u*101,u*112,v*112,color);
                        Triangle(u*101,v*112,v*101,color);
                    }
                    break;
                case Shape.Heading:
                    Box(0,-5,w,h,40,ink);
                    Box(0,1,w-10,h-8,36,blue);
                    Box(0,-2,w-10,h-14,33,ink);
                    Star(-w/2-17,3,19);
                    Star(w/2+17,3,19);
                    Disc(-w/2-42,-12,5,cream);
                    Disc(w/2+42,-12,5,cream);
                    break;
                case Shape.Hint:
                    Box(0,0,w,h,h/2,ink);
                    Disc(-w/2+23,0,5,gold);
                    Disc(w/2-23,0,5,gold);
                    break;
                case Shape.Card:
                    Box(0,-9,w+6,h+8,47,shadow);
                    Box(0,0,w,h,45,ink);
                    Box(0,0,w-27,h-27,32,color);
                    Box(0,0,w-48,h-48,23,blue);
                    Box(0,0,w-66,h-66,16,ink);
                    Star(-157,145,23);
                    Star(150,47,16);
                    Star(153,-204,24);
                    Star(-144,-215,14);
                    // Two overlapping speech balloons.
                    Box(-36,114,200,138,42,blue);
                    Triangle(new Vector2(-100,72),new Vector2(-115,11),new Vector2(-40,72),blue);
                    Box(-36,124,200,138,42,cream);
                    Triangle(new Vector2(-100,82),new Vector2(-115,21),new Vector2(-40,82),cream);
                    Box(-36,158,126,12,6,blue);
                    Box(-64,131,70,12,6,blue);
                    Box(48,66,182,126,40,ink);
                    Box(48,65,162,109,33,amber);
                    Triangle(new Vector2(42,26),new Vector2(107,-23),new Vector2(95,33),amber);
                    Box(48,74,162,109,33,gold);
                    Triangle(new Vector2(42,36),new Vector2(107,-13),new Vector2(95,43),gold);
                    for (int i = -1; i <= 1; i++) Disc(48+i*36,75,11,ink);
                    break;
            }
        }
    }
}
