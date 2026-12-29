using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BullyingGame.Core
{
    /// <summary>
    /// First picture of the game: light streams in, circles, becomes the AW logo and fades out.
    /// The shaders draw everything from the time given to <see cref="Show"/>, so any moment can be previewed.
    /// </summary>
    public sealed class BootLogo : MonoBehaviour
    {
        public const float Length = 6.3f;
        private const float Flash = 3.72f, FadeStart = 5.35f, FadeLength = .8f;
        private const float SettleStart = 2.3f, Sweep = .55f, SettleLength = .78f, FirstAngle = .62f;
        private const float SpinSpeed = 4.6f, SpinGain = 1.9f, OrbitRadius = 1.24f, Tilt = 1.12f;
        private const float SkipFade = .3f;

        [SerializeField] private TextAsset points;
        [SerializeField] private MeshFilter particles;
        [SerializeField] private AudioSource sound;

        private static readonly int Beat = Shader.PropertyToID("_LogoBeat"), Land = Shader.PropertyToID("_LogoLand"),
            Spin = Shader.PropertyToID("_LogoSpin"), Dim = Shader.PropertyToID("_LogoDim");
        [NonSerialized] private Mesh mesh;

        public IEnumerator Play()
        {
            Prepare();
            Show(0);
            // Let the first slow frames of the game pass before the motion starts.
            yield return null;
            yield return null;
            if (sound) sound.Play();
            float volume = sound ? sound.volume : 0, time = 0, light = 1;
            while (time < Length && light > 0)
            {
                time = Advance(time);
                if (light < 1 || (time > .4f && time < FadeStart && Skipped()))
                {
                    light = Mathf.Max(0, light - Time.unscaledDeltaTime / SkipFade);
                    if (sound) sound.volume = volume * light;
                }
                Show(time, light);
                yield return null;
            }
        }

        // The impact must land on its sound, also when the first seconds of the game run slowly.
        private float Advance(float time)
        {
            float step = Mathf.Min(Time.unscaledDeltaTime, .05f);
            if (!sound || !sound.isPlaying || sound.timeSamples == 0) return time + step;
            float heard = sound.timeSamples / (float)sound.clip.frequency;
            float lag = heard - time - step;
            return Mathf.Abs(lag) > .12f ? Mathf.Max(time, heard) : time + Mathf.Max(0, step + lag * .2f);
        }

        public void Show(float time, float light = 1)
        {
            Shader.SetGlobalVector(Beat, new Vector4(time, Flash, FadeStart, FadeLength));
            Shader.SetGlobalVector(Land, new Vector4(SettleStart, Sweep, SettleLength, FirstAngle));
            Shader.SetGlobalVector(Spin, new Vector4(SpinSpeed, SpinGain, OrbitRadius, Tilt));
            Shader.SetGlobalFloat(Dim, light);
        }

        public void Prepare()
        {
            if (mesh || !points || !particles) return;
            var data = points.bytes;
            int count = BitConverter.ToInt32(data, 0);
            var target = new Vector3[count * 4];
            var corner = new Vector4[count * 4];
            var path = new Vector4[count * 4];
            var index = new int[count * 6];
            var random = new System.Random(11);
            for (int i = 0; i < count; i++)
            {
                int at = 4 + i * 9;
                var goal = new Vector3(BitConverter.ToSingle(data, at), BitConverter.ToSingle(data, at + 4));
                float angle = Mathf.Atan2(goal.y, goal.x);
                float settle = SettleStart + Mathf.Repeat((FirstAngle - angle) / (2 * Mathf.PI), 1) * Sweep;
                // The orbit angle that makes this particle stop exactly on its own point.
                float last = angle - Turned(settle) - Speed(settle) * SettleLength * .5f;
                int stream = random.Next(3);
                float seed = (float)random.NextDouble(), other = (float)random.NextDouble();
                // Each stream pours through one gate, so the turning ring fills up behind it.
                float gate = stream * 2 * Mathf.PI / 3 + .9f + (other - .5f) * .16f;
                float turn = Mathf.Repeat(gate - last - Turned(.42f), 2 * Mathf.PI) + Turned(.42f);
                float arrive = (Mathf.Sqrt(SpinSpeed * SpinSpeed + 2 * SpinGain * turn) - SpinSpeed) / SpinGain;
                for (int k = 0; k < 4; k++)
                {
                    target[i * 4 + k] = goal;
                    corner[i * 4 + k] = new Vector4(k is 1 or 2 ? 1 : -1, k > 1 ? 1 : -1, seed, other);
                    path[i * 4 + k] = new Vector4(arrive, settle, stream, last);
                }
                int v = i * 4, n = i * 6;
                index[n] = v; index[n + 1] = v + 2; index[n + 2] = v + 1;
                index[n + 3] = v; index[n + 4] = v + 3; index[n + 5] = v + 2;
            }
            mesh = new Mesh { name = "Partikel logo", hideFlags = HideFlags.DontSave };
            if (target.Length > 65535) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.vertices = target;
            mesh.SetUVs(0, corner);
            mesh.SetUVs(1, path);
            mesh.triangles = index;
            // The shader moves the particles far away from their targets.
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 60);
            particles.sharedMesh = mesh;
        }

        private static float Turned(float time) => SpinSpeed * time + .5f * SpinGain * time * time;
        private static float Speed(float time) => SpinSpeed + SpinGain * time;

        private static bool Skipped() =>
            Keyboard.current is { } keys && keys.anyKey.wasPressedThisFrame ||
            Mouse.current is { } mouse && mouse.leftButton.wasPressedThisFrame ||
            Touchscreen.current is { } touch && touch.primaryTouch.press.wasPressedThisFrame ||
            Gamepad.current is { } pad && (pad.buttonSouth.wasPressedThisFrame || pad.startButton.wasPressedThisFrame);

        private void OnDestroy()
        {
            if (!mesh) return;
            if (Application.isPlaying) Destroy(mesh); else DestroyImmediate(mesh);
        }
    }
}
