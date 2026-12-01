using UnityEngine;
using UnityEngine.UI;

namespace BullyingGame.UI.Transitions
{
    /// <summary>
    /// Procedural 2D UI MaskableGraphic that renders an annular sector (ring arc segment)
    /// or a full solid disk in local RectTransform space without external sprites or textures.
    /// Mesh is only regenerated when geometry parameters change, never per-frame during transforms.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(CanvasRenderer))]
    public class SegmentedRingGraphic : MaskableGraphic
    {
        [Header("Geometry (Reference 1920x1080 UI Units)")]
        [SerializeField, Min(1f)] private float outerRadius = 200f;
        [SerializeField, Min(1f)] private float thickness = 28f;
        [SerializeField] private float startAngleDeg = 0f;
        [SerializeField, Range(0.5f, 360f)] private float sweepAngleDeg = 90f;
        [SerializeField, Range(1f, 8f)] private float angleStepDeg = 2f;
        [SerializeField] private bool isSolidDisk = false;
        [SerializeField] private bool roundedCaps = true;

        [Header("Runtime Animation Alpha Multiplier")]
        [SerializeField, Range(0f, 1f)] private float alphaMultiplier = 1f;

        public float OuterRadius
        {
            get => outerRadius;
            set { outerRadius = Mathf.Max(1f, value); SetVerticesDirty(); }
        }

        public float Thickness
        {
            get => thickness;
            set { thickness = Mathf.Clamp(value, 0.5f, outerRadius); SetVerticesDirty(); }
        }

        public float StartAngleDeg
        {
            get => startAngleDeg;
            set { startAngleDeg = value; SetVerticesDirty(); }
        }

        public float SweepAngleDeg
        {
            get => sweepAngleDeg;
            set { sweepAngleDeg = Mathf.Clamp(value, 0.5f, 360f); SetVerticesDirty(); }
        }

        public bool IsSolidDisk
        {
            get => isSolidDisk;
            set { isSolidDisk = value; SetVerticesDirty(); }
        }

        public float AlphaMultiplier
        {
            get => alphaMultiplier;
            set
            {
                float clamped = Mathf.Clamp01(value);
                if (!Mathf.Approximately(alphaMultiplier, clamped))
                {
                    alphaMultiplier = clamped;
                    SetVerticesDirty();
                }
            }
        }

        public float MidAngleRad => (startAngleDeg + sweepAngleDeg * 0.5f) * Mathf.Deg2Rad;

        public void ConfigureSegment(float outer, float thick, float startDeg, float sweepDeg, Color segmentColor, bool solidDisk = false, bool roundCaps = true)
        {
            outerRadius = Mathf.Max(1f, outer);
            thickness = Mathf.Clamp(thick, 0.5f, outerRadius);
            startAngleDeg = startDeg;
            sweepAngleDeg = Mathf.Clamp(sweepDeg, 0.5f, 360f);
            color = segmentColor;
            isSolidDisk = solidDisk;
            roundedCaps = roundCaps;
            raycastTarget = false;
            SetAllDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();

            float effOuter = Mathf.Max(1f, outerRadius);
            float effInner = isSolidDisk ? 0f : Mathf.Clamp(effOuter - thickness, 0f, effOuter - 0.5f);
            float effSweep = isSolidDisk ? 360f : Mathf.Clamp(sweepAngleDeg, 0.5f, 360f);
            float step = Mathf.Clamp(angleStepDeg, 1f, 8f);
            int steps = Mathf.Max(2, Mathf.CeilToInt(effSweep / step));

            Color32 vertColor = color;
            vertColor.a = (byte)Mathf.RoundToInt(color.a * Mathf.Clamp01(alphaMultiplier) * 255f);

            if (vertColor.a == 0)
            {
                return;
            }

            if (effInner <= 0.05f)
            {
                // Triangle fan from center (0, 0)
                UIVertex centerVert = UIVertex.simpleVert;
                centerVert.position = Vector3.zero;
                centerVert.color = vertColor;
                vh.AddVert(centerVert);

                for (int i = 0; i <= steps; i++)
                {
                    float t = (float)i / steps;
                    float rad = (startAngleDeg + effSweep * t) * Mathf.Deg2Rad;
                    UIVertex v = UIVertex.simpleVert;
                    v.position = new Vector3(Mathf.Cos(rad) * effOuter, Mathf.Sin(rad) * effOuter, 0f);
                    v.color = vertColor;
                    vh.AddVert(v);

                    if (i > 0)
                    {
                        vh.AddTriangle(0, i, i + 1);
                    }
                }
                return;
            }

            // Annular sector strip: pairs of (inner, outer) vertices
            int baseIndex = 0;
            for (int i = 0; i <= steps; i++)
            {
                float t = (float)i / steps;
                float rad = (startAngleDeg + effSweep * t) * Mathf.Deg2Rad;
                float cos = Mathf.Cos(rad);
                float sin = Mathf.Sin(rad);

                UIVertex vInner = UIVertex.simpleVert;
                vInner.position = new Vector3(cos * effInner, sin * effInner, 0f);
                vInner.color = vertColor;
                vh.AddVert(vInner);

                UIVertex vOuter = UIVertex.simpleVert;
                vOuter.position = new Vector3(cos * effOuter, sin * effOuter, 0f);
                vOuter.color = vertColor;
                vh.AddVert(vOuter);

                if (i > 0)
                {
                    int prevInner = baseIndex + (i - 1) * 2;
                    int prevOuter = prevInner + 1;
                    int currInner = baseIndex + i * 2;
                    int currOuter = currInner + 1;

                    vh.AddTriangle(prevInner, prevOuter, currOuter);
                    vh.AddTriangle(prevInner, currOuter, currInner);
                }
            }

            // Optional clean semicircular end-caps so flat 2D segments have smooth rounded ends
            if (roundedCaps && effSweep < 358f && (effOuter - effInner) >= 4f)
            {
                float capRadius = (effOuter - effInner) * 0.5f;
                float midRadius = (effOuter + effInner) * 0.5f;
                AddEndCap(vh, startAngleDeg * Mathf.Deg2Rad, midRadius, capRadius, true, vertColor);
                AddEndCap(vh, (startAngleDeg + effSweep) * Mathf.Deg2Rad, midRadius, capRadius, false, vertColor);
            }
        }

        private static void AddEndCap(VertexHelper vh, float edgeAngleRad, float midRadius, float capRadius, bool isStartCap, Color32 vertColor)
        {
            const int capSteps = 8;
            Vector2 capCenter = new Vector2(Mathf.Cos(edgeAngleRad) * midRadius, Mathf.Sin(edgeAngleRad) * midRadius);
            int centerIdx = vh.currentVertCount;

            UIVertex cVert = UIVertex.simpleVert;
            cVert.position = new Vector3(capCenter.x, capCenter.y, 0f);
            cVert.color = vertColor;
            vh.AddVert(cVert);

            // Start cap points backward (-PI..0 relative to radial outward vector); end cap points forward (0..+PI)
            float baseAngle = edgeAngleRad + (isStartCap ? Mathf.PI : 0f);
            for (int i = 0; i <= capSteps; i++)
            {
                float t = (float)i / capSteps;
                float a = baseAngle + (t - 0.5f) * Mathf.PI;
                UIVertex v = UIVertex.simpleVert;
                v.position = new Vector3(capCenter.x + Mathf.Cos(a) * capRadius, capCenter.y + Mathf.Sin(a) * capRadius, 0f);
                v.color = vertColor;
                vh.AddVert(v);

                if (i > 0)
                {
                    vh.AddTriangle(centerIdx, centerIdx + i, centerIdx + i + 1);
                }
            }
        }

#if UNITY_EDITOR
        protected override void OnValidate()
        {
            base.OnValidate();
            outerRadius = Mathf.Max(1f, outerRadius);
            thickness = Mathf.Clamp(thickness, 0.5f, outerRadius);
            sweepAngleDeg = Mathf.Clamp(sweepAngleDeg, 0.5f, 360f);
            angleStepDeg = Mathf.Clamp(angleStepDeg, 1f, 8f);
            SetVerticesDirty();
        }
#endif
    }
}
