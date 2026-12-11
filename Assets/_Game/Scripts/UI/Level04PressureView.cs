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
        internal bool IsFull => shown >= 1f;

        private void Awake()
        {
            edgeTexture = CreateEdgeTexture();
            vignette.texture = edgeTexture;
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
            target = Mathf.Clamp01(amount);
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
            vignette.color = new Color(.64f, .018f, .045f, .84f * shown);
        }

        private void OnDestroy()
        {
            if (edgeTexture != null) Destroy(edgeTexture);
        }
    }
}
