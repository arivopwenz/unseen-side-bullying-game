using UnityEngine;
using UnityEngine.UI;

namespace BullyingGame.UI
{
    /// <summary>
    /// Single-draw-call procedural UI graphic rendering 4 crisp L-shaped corner brackets (┌ ┐ └ ┘)
    /// with a contrast outline. Lives in its own script file so Unity assigns a dedicated MonoScript GUID
    /// for clean Prefab and Scene serialization.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class UICornerBracketsGraphic : MaskableGraphic
    {
        [SerializeField] private float armLength = 20f;
        [SerializeField] private float thickness = 4.5f;
        [SerializeField] private float border = 1.8f;
        [SerializeField] private Vector2 offset = new Vector2(6f, 5f);
        [SerializeField] private Color fillColor = new Color32(255, 224, 130, 255);
        [SerializeField] private Color borderColor = new Color32(24, 37, 67, 225);

        public void Configure(float length, float stroke, float outline, Vector2 pad, Color fill, Color strokeBorder)
        {
            bool changed =
                !Mathf.Approximately(armLength, length) ||
                !Mathf.Approximately(thickness, stroke) ||
                !Mathf.Approximately(border, outline) ||
                (offset - pad).sqrMagnitude > 0.01f ||
                fillColor != fill ||
                borderColor != strokeBorder;

            if (!changed) return;

            armLength = length;
            thickness = stroke;
            border = outline;
            offset = pad;
            fillColor = fill;
            borderColor = strokeBorder;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = GetPixelAdjustedRect();
            float rxMin = Mathf.Min(r.xMin, r.xMax);
            float rxMax = Mathf.Max(r.xMin, r.xMax);
            float ryMin = Mathf.Min(r.yMin, r.yMax);
            float ryMax = Mathf.Max(r.yMin, r.yMax);
            float xMin = rxMin - offset.x;
            float xMax = rxMax + offset.x;
            float yMin = ryMin - offset.y;
            float yMax = ryMax + offset.y;

            float maxLenX = Mathf.Max(4f, (xMax - xMin) * 0.42f);
            float maxLenY = Mathf.Max(4f, (yMax - yMin) * 0.42f);
            float lenX = Mathf.Min(armLength, maxLenX);
            float lenY = Mathf.Min(armLength, maxLenY);
            float t = Mathf.Max(1.5f, thickness);
            float b = Mathf.Max(0f, border);

            if (b > 0.05f && borderColor.a > 0.01f)
            {
                AddAllFourCorners(vh, xMin - b, xMax + b, yMin - b, yMax + b, lenX + b * 2f, lenY + b * 2f, t + b * 2f, borderColor);
            }

            AddAllFourCorners(vh, xMin, xMax, yMin, yMax, lenX, lenY, t, fillColor);
        }

        private static void AddAllFourCorners(
            VertexHelper vh,
            float xMin, float xMax, float yMin, float yMax,
            float lenX, float lenY, float t, Color32 col)
        {
            // Top-Left (┌)
            AddQuad(vh, xMin, yMax - t, xMin + lenX, yMax, col);
            AddQuad(vh, xMin, yMax - lenY, xMin + t, yMax - t, col);

            // Top-Right (┐)
            AddQuad(vh, xMax - lenX, yMax - t, xMax, yMax, col);
            AddQuad(vh, xMax - t, yMax - lenY, xMax, yMax - t, col);

            // Bottom-Left (└)
            AddQuad(vh, xMin, yMin, xMin + lenX, yMin + t, col);
            AddQuad(vh, xMin, yMin + t, xMin + t, yMin + lenY, col);

            // Bottom-Right (┘)
            AddQuad(vh, xMax - lenX, yMin, xMax, yMin + t, col);
            AddQuad(vh, xMax - t, yMin + t, xMax, yMin + lenY, col);
        }

        private static void AddQuad(VertexHelper vh, float x0, float y0, float x1, float y1, Color32 col)
        {
            if (x1 <= x0 || y1 <= y0) return;
            int idx = vh.currentVertCount;
            vh.AddVert(new Vector3(x0, y0, 0f), col, Vector2.zero);
            vh.AddVert(new Vector3(x0, y1, 0f), col, Vector2.up);
            vh.AddVert(new Vector3(x1, y1, 0f), col, Vector2.one);
            vh.AddVert(new Vector3(x1, y0, 0f), col, Vector2.right);
            vh.AddTriangle(idx, idx + 1, idx + 2);
            vh.AddTriangle(idx + 2, idx + 3, idx);
        }
    }
}
