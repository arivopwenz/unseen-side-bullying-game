using UnityEngine;
using UnityEngine.UI;

namespace BullyingGame.UI
{
    // Soft gold edges and two four-point stars, drawn together behind the banner.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class QuestBannerGlow : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            float x = rectTransform.rect.width * .5f;
            float y = rectTransform.rect.height * .5f;
            Color gold = new Color32(255, 202, 53, 255);
            Color clear = new Color(gold.r, gold.g, gold.b, 0);
            void Vertex(float px, float py, Color tint) =>
                mesh.AddVert(new Vector2(px, py), tint, Vector2.zero);

            for (int side = -1; side <= 1; side += 2)
            {
                // Fade the light out at both ends of the horizontal rules.
                for (int i = 0; i <= 16; ++i)
                {
                    float u = i / 8f - 1;
                    Color light = Color.Lerp(gold, clear, u * u);
                    int k = mesh.currentVertCount;
                    Vertex(x * u, side * (y + 32), clear);
                    Vertex(x * u, side * (y + 3), light);
                    Vertex(x * u, side * (y - 10), light);
                    Vertex(x * u, side * (y - 19), clear);
                    if (i == 0) continue;
                    for (int j = k; j < k + 3; ++j)
                    {
                        mesh.AddTriangle(j - 4, j, j + 1);
                        mesh.AddTriangle(j - 4, j + 1, j - 3);
                    }
                }

                float center = side * (x + 22);
                int star = mesh.currentVertCount;
                Vertex(center, 0, Color.white);
                for (int i = 0; i < 8; ++i)
                {
                    float angle = i * Mathf.PI / 4;
                    float radius = i % 2 == 0 ? 17 : 5;
                    Vertex(center + Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius * 1.4f, gold);
                    mesh.AddTriangle(star, star + i + 1, star + (i + 1) % 8 + 1);
                }
            }
        }
    }
}
