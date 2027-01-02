using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BullyingGame.EditorTools
{
    // A single baked mesh per sign. Coordinates face the street (-Z).
    internal sealed class PapanGerbang
    {
        readonly BangunanSekolahPembuat mesh = new();
        static readonly Color Ink = new Color32(16, 34, 61, 255);
        static readonly Color Blue = new Color32(27, 66, 111, 255);
        static readonly Color Teal = new Color32(25, 77, 92, 255);
        static readonly Color Gold = new Color32(245, 186, 72, 255);
        static readonly Color Rim = new Color32(255, 220, 133, 255);
        static readonly Color Bronze = new Color32(148, 82, 27, 255);
        static readonly Color Ivory = new Color32(255, 249, 220, 255);

        static Vector3 At(Vector2 p, float depth) => new(p.x, p.y, -depth);

        static Vector2[] Points(params float[] xy)
        {
            var result = new Vector2[xy.Length / 2];
            for (int i = 0; i < result.Length; i++) result[i] = new Vector2(xy[2*i], xy[2*i+1]);
            return result;
        }

        static Vector2[] Round(float w, float h, float r)
        {
            var ring = new List<Vector2>();
            for (int corner = 0; corner < 4; corner++)
            {
                var center = new Vector2((corner == 0 || corner == 3 ? 1 : -1) * (w/2 - r),
                    (corner < 2 ? 1 : -1) * (h/2 - r));
                for (int i = 0; i <= 5; i++)
                {
                    float a = (corner + i / 5f) * Mathf.PI / 2;
                    ring.Add(center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r);
                }
            }
            return ring.ToArray();
        }

        void Panel(Vector2 center, float w, float h, float radius, float depth, float bevel, Color face, Color side)
        {
            var outer = Round(w, h, radius);
            var inner = Round(w - bevel*2, h - bevel*2, radius - bevel);
            for (int i = 0; i < inner.Length; i++)
            {
                int j = (i + 1) % inner.Length;
                Vector3 a = At(center+outer[i], depth-bevel), b = At(center+outer[j], depth-bevel);
                Vector3 c = At(center+inner[j], depth), d = At(center+inner[i], depth);
                var n = Vector3.Cross(b-a, Vector3.back).normalized;
                mesh.Bidang(a,b,c,d,Vector3.back-n,face);
                mesh.Bidang(a,b,At(center+outer[j],0),At(center+outer[i],0),-n,side);
                mesh.Bidang(d,c,At(center,depth),At(center,depth),Vector3.back,face);
            }
        }

        // Scan bands between vertices, pairing crossings to leave the counters of A, O, etc. open.
        void Relief(Vector2 center, float scale, float depth, float height, Color face, Color edge, params Vector2[][] loops)
        {
            var lines = new List<(Vector2 a, Vector2 b)>();
            foreach (var loop in loops)
                for (int j=0; j<loop.Length; j++)
                    lines.Add((loop[j],loop[(j+1)%loop.Length]));
            var levels = lines.Select(l=>l.a.y).Distinct().OrderBy(y=>y).ToArray();
            float X((Vector2 a, Vector2 b) l, float y) =>
                l.a.x + (l.b.x-l.a.x)*(y-l.a.y)/(l.b.y-l.a.y);
            Vector3 P(float x,float y) => At(center + new Vector2(x,y)*scale,depth);
            for (int i=1; i<levels.Length; i++)
            {
                float lo=levels[i-1], hi=levels[i], mid=(lo+hi)*.5f;
                var spans=lines.Where(l=>(l.a.y>mid)!=(l.b.y>mid)).OrderBy(l=>X(l,mid)).ToArray();
                for (int j=0; j+1<spans.Length; j+=2)
                {
                    var left=spans[j]; var right=spans[j+1];
                    mesh.Bidang(P(X(left,lo),lo), P(X(right,lo),lo), P(X(right,hi),hi),
                        P(X(left,hi),hi), Vector3.back, face);
                }
            }
            foreach (var line in lines)
            {
                var a = center + line.a*scale;
                var b = center + line.b*scale;
                var normal = Vector3.Cross((Vector3)(b-a),Vector3.forward).normalized;
                // Outlines may wind either way, including internal openings.
                var test = (line.a+line.b)*.5f + (Vector2)normal*.0001f;
                if ((lines.Count(l=>(l.a.y>test.y)!=(l.b.y>test.y) && X(l,test.y)>test.x)&1)!=0)
                    normal = -normal;
                mesh.Bidang(At(a,depth),At(b,depth),At(b,depth-height),At(a,depth-height),normal,edge);
            }
        }

        // School block capitals on a ten-unit cap grid.
        static Vector2[][] Letter(char c)
        {
            var bowl = Points(0,0, 0,10, 6,10, 8,8, 8,2, 6,0);
            var hole = Points(2,2, 2,8, 5.2f,8, 6,7.2f, 6,2.8f, 5.2f,2);
            var counter = Points(2,5.3f, 2,8, 5.3f,8, 6,7.3f, 6,6, 5.3f,5.3f);
            switch (c)
            {
                case 'A': return new[]{Points(0,0,3.1f,10,5.9f,10,9,0,6.8f,0,6.2f,2.1f,2.8f,2.1f,2.2f,0),Points(3.35f,4,4.5f,8,5.65f,4)};
                case 'D': return new[]{bowl,hole};
                case 'E': return new[]{Points(0,0,0,10,7,10,7,8,2,8,2,6,6.3f,6,6.3f,4,2,4,2,2,7,2,7,0)};
                case 'G': return new[]{Points(0,2,0,8,2,10,6.3f,10,8,8.3f,8,7,6,7,6,7.4f,5.4f,8,2.8f,8,2,7.2f,2,2.8f,2.8f,2,5.4f,2,6,2.6f,6,4,4.2f,4,4.2f,5.8f,8,5.8f,8,1.7f,6.3f,0,2,0)};
                case 'H': return new[]{Points(0,0,0,10,2,10,2,6,6,6,6,10,8,10,8,0,6,0,6,4,2,4,2,0)};
                case 'I': return new[]{Points(0,0,0,10,2.2f,10,2.2f,0)};
                case 'K': return new[]{Points(0,0,0,10,2,10,2,5.8f,5.6f,10,8.3f,10,4.4f,5.6f,8.5f,0,5.9f,0,3,4.1f,2,3,2,0)};
                case 'L': return new[]{Points(0,0,0,10,2,10,2,2,6.8f,2,6.8f,0)};
                case 'M': return new[]{Points(0,0,0,10,2.1f,10,5,4.9f,7.9f,10,10,10,10,0,8,0,8,6.3f,5.4f,2,4.6f,2,2,6.3f,2,0)};
                case 'N': return new[]{Points(0,0,0,10,2,10,6.3f,3.8f,6.3f,10,8.3f,10,8.3f,0,6.3f,0,2,6.2f,2,0)};
                case 'O': return new[]{Points(0,2,0,8,2,10,6,10,8,8,8,2,6,0,2,0),Points(2,2.8f,2,7.2f,2.8f,8,5.2f,8,6,7.2f,6,2.8f,5.2f,2,2.8f,2)};
                case 'P': return new[]{Points(0,0,0,10,6.3f,10,8,8.3f,8,5,6.3f,3.3f,2,3.3f,2,0),counter};
                case 'R': return new[]{Points(0,0,0,10,6.3f,10,8,8.3f,8,5,6.4f,3.3f,6,3.3f,8.3f,0,5.8f,0,3.6f,3.3f,2,3.3f,2,0),counter};
                case 'S': return new[]{Points(0,1.7f,0,3,2,3,2,2.5f,2.5f,2,5.5f,2,6,2.5f,6,3.5f,5.5f,4,1.7f,4.3f,0,6,0,8.3f,1.7f,10,6.3f,10,8,8.3f,8,7,6,7,6,7.5f,5.5f,8,2.5f,8,2,7.5f,2,6.5f,2.5f,6,6.3f,5.7f,8,4,8,1.7f,6.3f,0,1.7f,0)};
                case 'T': return new[]{Points(0,8,0,10,8,10,8,8,5,8,5,0,3,0,3,8)};
                default: throw new ArgumentException(c.ToString());
            }
        }

        void Title(string title, Vector2 center, float width)
        {
            const float gap = 1.45f;
            var letters = title.Select(c => c==' ' ? null : Letter(c)).ToArray();
            float Width(Vector2[][] g) => g == null ? 3.8f : g[0].Max(v=>v.x);
            float units = letters.Sum(Width) + (letters.Length-1)*gap;
            float scale = width/units;
            Vector2 pen = center - new Vector2(width*.5f,5*scale);
            foreach (var letter in letters)
            {
                if (letter != null)
                {
                    Relief(pen+new Vector2(.018f,-.035f),scale,.318f,.025f,Ink,Ink,letter);
                    Relief(pen,scale,.392f,.095f,Ivory,Gold,letter);
                }
                pen.x += (Width(letter)+gap)*scale;
            }
        }

        void Star(Vector2 center, float size, float depth)
        {
            Relief(center,size,depth,.04f,Rim,Bronze,Points(0,1,.26f,.26f,1,0,.26f,-.26f,0,-1,-.26f,-.26f,-1,0,-.26f,.26f));
        }

        void Seal(Vector2 center, int emblem)
        {
            float radius = emblem==0 ? .4f : .49f;
            Panel(center,2*radius,2*radius,radius-.001f,.39f,.032f,Gold,Bronze);
            radius -= .055f;
            Panel(center,2*radius,2*radius,radius-.001f,.41f,.018f,Ink,Blue);
            void Icon(Color color, params float[] xy) => Relief(center,.01f,.455f,.046f,color,Bronze,Points(xy));
            if (emblem==0)
            {
                // Open book and morning star.
                foreach (int d in new[]{-1,1})
                {
                    Icon(Ivory,d*2,-17,d*2,5,d*10,9,d*22,10,d*22,-12,d*11,-13);
                    Icon(Gold,d*2,-22,d*2,-19,d*11,-15,d*24,-14,d*24,4,d*27,4,d*27,-17,d*12,-18);
                }
                Star(center+Vector2.up*.175f,.094f,.46f);
            }
            else if (emblem==1)
            {
                // Trophy, handles and base.
                Icon(Gold,-18,23,18,23,15,1,8,-8,3,-10,3,-18,12,-21,12,-25,-12,-25,-12,-21,-3,-18,-3,-10,-8,-8,-15,1);
                foreach (int d in new[]{-1,1})
                    Icon(Rim,d*20,18,d*29,18,d*27,6,d*17,-3,d*17,3,d*23,9,d*24,14,d*20,14);
                Star(center+Vector2.up*.085f,.093f,.48f);
            }
            else
            {
                // Pinned bulletin.
                Icon(Ivory,-20,20,-7,20,-7,14,7,14,7,20,20,20,20,-12,9,-23,-20,-23);
                Icon(Gold,-4,17,-4,21,-8,24,-8,29,8,29,8,24,4,21,4,17);
                for (int j=0; j<3; j++)
                    Panel(center+new Vector2(j==2?-.05f:0,.075f-j*.087f),j==2?.16f:.26f,.035f,.012f,.47f,.005f,Blue,Ink);
            }
        }

        const string Folder = "Assets/_Game/Art/Environment/BangunanSekolah/";
        static readonly string[] Titles = { "SELAMAT DATANG", "GALERI PRESTASI", "MADING SEKOLAH" };

        [UnityEditor.MenuItem("Unseen Side/Bangunan Sekolah/6 Perbarui papan gerbang")]
        public static void Rebuild()
        {
            foreach (string title in Titles)
            {
                var path = Folder + "Papan " + title + ".asset";
                var mesh = UnityEditor.AssetDatabase.LoadAssetAtPath<Mesh>(path);
                var fresh = new PapanGerbang().Make(title);
                if (!mesh)
                    UnityEditor.AssetDatabase.CreateAsset(fresh, path);
                else
                {
                    UnityEditor.EditorUtility.CopySerialized(fresh, mesh);
                    UnityEngine.Object.DestroyImmediate(fresh);
                    BangunanSekolahAuthoring.MuatUlang(mesh);
                    UnityEditor.EditorUtility.SetDirty(mesh);
                    UnityEditor.AssetDatabase.SaveAssetIfDirty(mesh);
                }
            }
        }

        Mesh Make(string title)
        {
            bool center = title == "SELAMAT DATANG";
            float w=center?6.96f:10.35f, h=center?1.48f:1.45f;
            // Dark mounting block, stepped brass edge and recessed enamel.
            Panel(Vector2.down*.045f,w+.08f,h+.06f,.23f,.17f,.045f,Ink,Ink);
            Panel(Vector2.zero,w,h,.21f,.232f,.036f,Gold,Bronze);
            Panel(Vector2.zero,w-.13f,h-.13f,.165f,.261f,.022f,Ink,Bronze);
            Panel(Vector2.zero,w-.26f,h-.26f,.13f,.28f,.011f,Rim,Gold);
            Panel(Vector2.zero,w-.31f,h-.31f,.115f,.30f,.014f,center?Blue:Teal,Ink);
            if (center)
            {
                Title(title,Vector2.down*.075f,5.32f);
                foreach (int d in new[]{-1,1})
                {
                    Star(new Vector2(3*d,-.07f),.155f,.36f);
                    Relief(new Vector2(0,.456f),1,.34f,.042f,Gold,Bronze,
                        Points(d*.33f,0,d*1.94f,0,d*2.02f,.05f,d*.33f,.05f));
                }
                Seal(Vector2.up*.625f,0);
            }
            else
            {
                Title(title,Vector2.right*.32f,7.31f);
                Seal(new Vector2(-4.27f,0),title=="GALERI PRESTASI"?1:2);
                Panel(new Vector2(-3.58f,0),.038f,.74f,.016f,.335f,.008f,Gold,Bronze);
                Star(new Vector2(4.52f,0),.173f,.36f);
            }
            return mesh.Jadi(title,null,Vector3.zero);
        }
    }
}
