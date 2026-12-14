using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BullyingGame.UI
{
    public sealed class Level04PressureView : MonoBehaviour
    {
        [SerializeField] private Image emotionFill;
        [SerializeField] private RawImage vignette;
        [SerializeField] private TMP_Text cue;
        private Texture2D edgeTexture;
        private float target, shown;
        private RectTransform fillRect;
        private Vector3 restScale;
        private Vector2 restPosition;
        private Color restColor;
        private float responseStarted;
        private bool responseActive;
        internal bool IsFull => shown >= 1f;

        private void Awake()
        {
            edgeTexture = CreateEdgeTexture();
            vignette.texture = edgeTexture;
            fillRect = emotionFill.rectTransform;
            restScale = fillRect.localScale;
            restPosition = fillRect.anchoredPosition;
            restColor = emotionFill.color;
            SetPressure(0f, "");
            Render();
        }

        internal static Texture2D CreateEdgeTexture()
        {
            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float nx = x / (size - 1f) * 2f - 1f;
                    float ny = y / (size - 1f) * 2f - 1f;
                    float radial = Mathf.Sqrt(nx * nx + ny * ny);
                    float edge = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.53f, 1.22f, radial));
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(edge * 255f));
                }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        internal void SetPressure(float amount, string message)
        {
            float next = Mathf.Clamp01(amount);
            if (next > target)
            {
                responseStarted = Time.unscaledTime;
                responseActive = true;
            }
            target = next;
            cue.text = message;
        }

        private void Update()
        {
            shown = Mathf.MoveTowards(shown, target, Time.unscaledDeltaTime * .95f);
            Render();
        }

        private void Render()
        {
            emotionFill.fillAmount = shown;
            float elapsed = Time.unscaledTime - responseStarted;
            float bump = responseActive && elapsed < .53f
                ? Mathf.Sin(Mathf.Clamp01(elapsed / .53f) * Mathf.PI)
                : 0f;
            float tension = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.74f, 1f, shown));
            float tremor = tension * Mathf.Sin(Time.unscaledTime * 24f);
            fillRect.localScale = Vector3.Scale(restScale, new Vector3(1f, 1f + .22f * bump, 1f));
            fillRect.anchoredPosition = restPosition + new Vector2(1.8f * tremor, .9f * bump);
            Color gold = Color.Lerp(restColor * new Color(.84f, .83f, .77f, 1f), Color.white, bump);
            emotionFill.color = Color.Lerp(gold, new Color(1f, .22f, .20f), tension);
            vignette.color = new Color(.64f, .018f, .045f, .69f * shown);
        }

        private void OnDestroy()
        {
            if (edgeTexture != null) Destroy(edgeTexture);
        }
    }
}
