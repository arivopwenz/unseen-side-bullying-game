using UnityEngine;
using UnityEngine.UI;

namespace BullyingGame.UI
{
    // One non-interactive graphic for the three reels. Redraw only during the camera insert.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class BettingResultGraphic : MaskableGraphic
    {
        private static readonly Color32 Gold = new(249, 195, 103, 255);
        private static readonly Color32 Ink = new(32, 23, 51, 255);
        private static readonly Color32 Rose = new(214, 49, 81, 255);
        private static readonly Color32 Cream = new(255, 240, 201, 255);
        private float elapsed;

        internal void Sample(float seconds)
        {
            elapsed = seconds;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            void Vertex(float x, float y, Color32 tint) => vh.AddVert(new Vector3(x,y), tint, Vector2.zero);
            void Quad(float x, float y, float w, float h, Color32 bottom, Color32 top)
            {
                int n = vh.currentVertCount;
                Vertex(x-w/2,y-h/2,bottom); Vertex(x-w/2,y+h/2,top);
                Vertex(x+w/2,y+h/2,top); Vertex(x+w/2,y-h/2,bottom);
                vh.AddTriangle(n,n+1,n+2); vh.AddTriangle(n,n+2,n+3);
            }
            void Medal(float x, float y, float w, float h, int sides, float inner, Color32 tint)
            {
                int n = vh.currentVertCount;
                Vertex(x,y,tint);
                for (int i=0;i<=sides;i++)
                {
                    float a = i*2*Mathf.PI/sides;
                    float r = i%2 == 0 ? 1 : inner;
                    Vertex(x+Mathf.Sin(a)*w*r, y+Mathf.Cos(a)*h*r, tint);
                    if (i>0) vh.AddTriangle(n,n+i,n+i+1);
                }
            }

            Quad(0,0,536,898,new Color32(17,17,33,255),new Color32(87,33,71,255));
            Quad(0,305,444,2,Gold,Gold);
            Medal(0,305,12,12,4,1,Gold);
            Quad(0,121,458,222,new Color32(159,91,44,255),Gold);
            Quad(0,121,446,210,Ink,Ink);
            for (int i=0;i<3;i++)
            {
                float x = (i-1)*145;
                Quad(x,121,136,182,new Color32(175,135,108,255),Cream);
                Quad(x,134,136,137,Cream,new Color32(255,249,231,255));
                float t = Mathf.Clamp01(elapsed / (.93f + .31f*i));
                float cycles = (4+i) * (1f-(1f-t)*(1f-t));
                int turn = Mathf.RoundToInt(cycles);
                float angle = (cycles-turn)*Mathf.PI;
                float squash = Mathf.Cos(angle);
                float y = 121 - Mathf.Sin(angle)*79;
                switch ((turn+2)%3)
                {
                    case 0:
                        Medal(x,y,47,54*squash,4,1,Rose);
                        Medal(x,y+8*squash,25,31*squash,4,1,new Color32(255,124,133,255));
                        break;
                    case 1:
                        Medal(x,y,51,54*squash,10,.52f,Ink);
                        Medal(x,y,38,40*squash,10,.52f,Gold);
                        break;
                    default:
                        Medal(x,y,43,45*squash,24,1,new Color32(34,101,108,255));
                        Medal(x,y,31,33*squash,24,1,new Color32(94,198,176,255));
                        Medal(x,y,18,21*squash,4,1,Cream);
                        break;
                }
            }
            float reveal = Mathf.SmoothStep(0,1,(elapsed-1.56f)/.19f);
            if (reveal > 0) Quad(0,-91,454*reveal,118,new Color32(143,28,59,255),Rose);
            Quad(0,-211,432,2,new Color32(112,82,106,255),new Color32(112,82,106,255));
        }
    }
}
