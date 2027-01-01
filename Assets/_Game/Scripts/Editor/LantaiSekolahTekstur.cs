using System.IO;
using UnityEditor;
using UnityEngine;

namespace BullyingGame.EditorTools
{
    // One seamless 2.56 m sample. Chips are cut stone, not holes: the polished face stays nearly flat.
    internal static class LantaiSekolahTekstur
    {
        const int N = 1024;
        static int Pixel(int x, int y) => (y & (N - 1)) * N + (x & (N - 1));

        static float Noise(float x, float y, int cells)
        {
            float u = x * cells + 23.7f, v = y * cells + 9.1f;
            float a = Mathf.Lerp(Mathf.PerlinNoise(u, v), Mathf.PerlinNoise(u - cells, v), x);
            float b = Mathf.Lerp(Mathf.PerlinNoise(u, v - cells), Mathf.PerlinNoise(u - cells, v - cells), x);
            return Mathf.Lerp(a, b, y) - .5f;
        }

        internal static void Generate(string folder)
        {
            var random = new System.Random(7139);
            float Next() => (float)random.NextDouble();
            var color = new Color32[N * N];
            var mask = new Color32[N * N];
            var normal = new Color32[N * N];
            var height = new float[N * N];
            for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float u = x / (float)N, v = y / (float)N;
                int i = Pixel(x, y);
                float grain = Next() - .5f, cloud = Noise(u, v, 5), vein = Noise(u, v, 19), grit = Noise(u, v, 89);
                float s = .921f + cloud * .088f + vein * .046f + grit * .05f + grain * .043f;
                color[i] = new Color(s, s - .009f, s - .021f - .025f * vein);
                height[i] = grit * .42f + grain * .044f + vein;
                mask[i] = new Color(.99f, .39f + .19f * cloud + .14f * grit + grain * .06f, .5f);
            }

            Color[] chips = { new Color32(164,163,156,255), new Color32(201,177,151,255),
                new Color32(184,196,200,255), new Color32(254,252,246,255), Color.white,
                new Color32(222,207,184,255), new Color32(132,139,148,255) };
            for (int k = 0; k < 10500; k++)
            {
                int x = random.Next(N), y = random.Next(N);
                float a = Next() * 6.283185f, co = Mathf.Cos(a), si = Mathf.Sin(a);
                float w = .65f + 4.9f * Mathf.Pow(Next(), 3f), h = w * (.38f + .6f * Next());
                float slope = Next() - .5f, shine = .43f + Next() * .13f;
                var chip = chips[random.Next(chips.Length)];
                int limit = Mathf.CeilToInt(w * 1.5f);
                for (int j = -limit; j <= limit; j++)
                for (int i = -limit; i <= limit; i++)
                {
                    float u = (i * co + j * si) / w, v = (j * co - i * si) / h;
                    float edge = Mathf.Max(Mathf.Abs(u + v * slope * .4f), Mathf.Abs(v));
                    edge = Mathf.Max(edge, Mathf.Max(Mathf.Abs(u + v) * .7f, Mathf.Abs(u - v + slope) * .62f));
                    float mix = Mathf.Clamp01((1 - edge) * h + .35f);
                    if (mix <= 0) continue;
                    int q = Pixel(x + i, y + j);
                    color[q] = Color.Lerp(color[q], chip, mix * .62f);
                    mask[q] = Color.Lerp(mask[q], new Color(.98f, shine, .5f), mix);
                    height[q] -= mix * .08f;
                }
            }
            for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float dx = height[Pixel(x - 1, y)] - height[Pixel(x + 1, y)];
                float dy = height[Pixel(x, y - 1)] - height[Pixel(x, y + 1)];
                var n = new Vector3(dx, dy, 1).normalized;
                normal[Pixel(x, y)] = new Color(.5f + .5f * n.x, .5f + .5f * n.y, .5f + .5f * n.z);
            }
            Save("Warna", color);
            Save("Masker", mask);
            Save("Normal", normal);

            void Save(string suffix, Color32[] pixels)
            {
                string path = folder + "Teraso_" + suffix + ".png";
                var texture = new Texture2D(N, N, TextureFormat.RGB24, false, true);
                try
                {
                    texture.SetPixels32(pixels);
                    File.WriteAllBytes(path, texture.EncodeToPNG());
                }
                finally { Object.DestroyImmediate(texture); }
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = suffix == "Normal" ? TextureImporterType.NormalMap : TextureImporterType.Default;
                importer.sRGBTexture = suffix == "Warna";
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.mipmapEnabled = true;
                importer.anisoLevel = 8;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }
        }
    }
}
