using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace BullyingGame.NPC
{
    public enum FaceMood { Netral, Senyum, Senang, Marah, Sedih, Takut, Kaget, Tidur, Panik, Khawatir, Mengejek, Kecewa, Lega, Tegas }

    /// <summary>
    /// Menghidupkan wajah karakter: berkedip sendiri, mulut mengikuti huruf dialognya, dan ekspresi mengikuti
    /// animasi yang sedang diputar atau isi kalimatnya. Animasi badan tidak disentuh.
    /// </summary>
    [DisallowMultipleComponent, RequireComponent(typeof(SkinnedMeshRenderer))]
    public sealed class FaceController : MonoBehaviour
    {
        private enum Shape
        {
            Kedip_L, Kedip_R, MataSenyum, MataLebar, AlisNaik, AlisMarah, AlisSedih, Senyum, Cemberut,
            MulutA, MulutO, MulutE, MulutTutup, MataBuka, Count
        }

        [Tooltip("Nama pembicara di dialog yang memakai wajah ini.")]
        [SerializeField] private string[] speakerNames = Array.Empty<string>();
        [Tooltip("Ekspresi saat tidak ada animasi atau dialog yang menentukan.")]
        [SerializeField] private FaceMood restingMood = FaceMood.Netral;
        [SerializeField, Range(0f, 1f)] private float strength = 1f;

        private const float LettersPerSecond = 14f;

        private static string speaker = "", line = "";
        private static float lineStart, linePace = LettersPerSecond;
        private static bool thinking;

        private readonly int[] index = new int[(int)Shape.Count];
        private readonly float[] target = new float[(int)Shape.Count];
        private readonly float[] value = new float[(int)Shape.Count];
        private readonly float[] applied = new float[(int)Shape.Count];
        private SkinnedMeshRenderer face;
        private Animator animator;
        private readonly List<(PlayableDirector director, AnimationTrack track)> tracks = new();
        private readonly List<PlayableDirector> scripted = new();
        private FaceMood? beat;
        private bool openEyes, openMouth, acted, slantedBrows;
        private float nextBlink, blinkStart = -1f, nextMoodCheck;
        private FaceMood mood, bodyMood;
        private FaceMood? forced;

        /// <summary>Dipanggil setiap kali sebuah baris dialog tampil. Baris yang sama tidak mengulang gerak mulut.</summary>
        public static void Speak(string name, string text, float seconds = 0f)
        {
            name ??= "";
            text ??= "";
            if (name == speaker && text == line) return;
            speaker = name;
            line = text;
            lineStart = Time.time;
            FaceScript.OnLine(text);
            // Kalimat batin: mulut tetap diam.
            thinking = name.IndexOf("batin", StringComparison.OrdinalIgnoreCase) >= 0 ||
                       name.IndexOf("dalam hati", StringComparison.OrdinalIgnoreCase) >= 0 ||
                       text.TrimStart().StartsWith("(", StringComparison.Ordinal);
            linePace = seconds > .5f ? Mathf.Clamp(text.Length / (seconds * .85f), 9f, 19f) : LettersPerSecond;
        }

        public static void Silence() { speaker = ""; line = ""; FaceScript.OnSilence(); }

        /// <summary>Memaksa satu ekspresi dari skrip atau event; ClearMood mengembalikannya ke otomatis.</summary>
        public void SetMood(FaceMood value) => forced = value;
        public void ClearMood() => forced = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { Silence(); FaceScript.Clear(); }

        private void Awake()
        {
            face = GetComponent<SkinnedMeshRenderer>();
            animator = GetComponentInParent<Animator>(true);
            var mesh = face.sharedMesh;
            // Kotak tampil bawaan FBX (terutama Ibu Kantin) tidak memuat kepala, sehingga tokoh bisa hilang saat disorot dekat.
            var box = face.localBounds;
            box.Expand(box.size.magnitude * .7f);
            face.localBounds = box;
            for (int i = 0; i < index.Length; i++)
            {
                index[i] = mesh ? mesh.GetBlendShapeIndex(((Shape)i).ToString()) : -1;
                applied[i] = float.NaN;
            }
            slantedBrows = mesh && mesh.name == "Memet";
            openEyes = index[(int)Shape.MataBuka] >= 0;
            openMouth = face.sharedMesh && index[(int)Shape.MulutTutup] >= 0 && face.GetBlendShapeWeight(index[(int)Shape.MulutTutup]) > 50f;
            nextBlink = UnityEngine.Random.Range(.4f, 4f);
        }

        private void OnEnable()
        {
            nextMoodCheck = 0f;
            beat = null;
            tracks.Clear();
            scripted.Clear();
            foreach (var director in FindObjectsByType<PlayableDirector>(FindObjectsInactive.Include))
            {
                if (director.playableAsset is not TimelineAsset timeline) continue;
                WatchTimeline(director);
                if (!animator) continue;
                foreach (var track in timeline.GetOutputTracks())
                    if (track is AnimationTrack animation && Bound(director.GetGenericBinding(track))) tracks.Add((director, animation));
            }
        }

        // The corridor director is created after the cast has been enabled.
        internal void WatchTimeline(PlayableDirector director)
        {
            if (director.gameObject.scene == gameObject.scene && director.playableAsset &&
                FaceScript.Knows(director.playableAsset.name) && !scripted.Contains(director))
                scripted.Add(director);
        }

        private bool Bound(UnityEngine.Object target) =>
            target && (target == animator || target == animator.gameObject);

        private void LateUpdate()
        {
            if (!face.isVisible) return;
            if (Time.time >= nextMoodCheck)
            {
                nextMoodCheck = Time.time + .1f;
                bodyMood = MoodOfBody();
                beat = MoodOfBeat();
            }
            bool mine = IsSpeaker();
            var directed = beat ?? FaceScript.OfLine(speakerNames);                    // naskah adegan mengalahkan tebakan
            acted = forced == null && directed != null;
            directed = forced ?? directed;
            mood = directed ?? (bodyMood == FaceMood.Netral && mine ? MoodOfLine(line) : bodyMood);
            if (directed == null && mood == FaceMood.Netral) mood = restingMood;

            Array.Clear(target, 0, target.Length);
            ApplyMood();
            if (mine && !thinking && mood != FaceMood.Tidur) ApplySpeech();

            float step = Time.deltaTime;
            for (int i = 0; i < target.Length; i++)
            {
                bool mouth = i >= (int)Shape.MulutA && i <= (int)Shape.MulutTutup;
                value[i] = Mathf.Lerp(value[i], target[i], 1f - Mathf.Exp(-step * (mouth ? 22f : 9f)));
            }
            float blink = Blink();
            float smileEyes = value[(int)Shape.MataSenyum];
            float left = Mathf.Max(value[(int)Shape.Kedip_L], blink) * (1f - smileEyes);
            float right = Mathf.Max(value[(int)Shape.Kedip_R], blink) * (1f - smileEyes);
            float talk = Mathf.Max(value[(int)Shape.MulutA], .7f * value[(int)Shape.MulutO], .5f * value[(int)Shape.MulutE]);

            for (int i = 0; i < target.Length; i++)
            {
                float w = value[i] * strength;
                switch ((Shape)i)
                {
                    case Shape.Kedip_L: w = left; break;
                    case Shape.Kedip_R: w = right; break;
                    case Shape.MataSenyum: w = smileEyes; break;
                    case Shape.MataLebar: w *= 1f - blink; break;
                    case Shape.MataBuka: w = Mathf.Clamp01(1f - Mathf.Max(left, right) - smileEyes); break;
                    case Shape.Senyum: w = Mathf.Min(w, 1.7f - (mine ? 1.1f : .8f) * talk); break;     // sudut bibir robek bila keduanya penuh
                    case Shape.Cemberut: w *= 1f - .7f * talk; break;
                    case Shape.MulutTutup: w = openMouth ? 1f - Mathf.Clamp01(talk) : value[i]; break;
                }
                Set(i, w * 100f);
            }
        }

        private void Set(int i, float weight)
        {
            if (index[i] < 0 || Mathf.Abs(applied[i] - weight) < .2f) return;
            applied[i] = weight;
            face.SetBlendShapeWeight(index[i], weight);
        }

        private float Blink()
        {
            if (blinkStart < 0f)
            {
                if ((nextBlink -= Time.deltaTime) > 0f) return 0f;
                blinkStart = Time.time;
            }
            float t = (Time.time - blinkStart) / .2f;                     // menutup cepat, membuka sedikit lebih lambat
            if (t >= 1f)
            {
                blinkStart = -1f;
                nextBlink = UnityEngine.Random.value < .15f ? .12f : mood is FaceMood.Panik or FaceMood.Takut
                    ? UnityEngine.Random.Range(.7f, 1.8f) : UnityEngine.Random.Range(2f, 5.5f);
                return 0f;
            }
            return t < .35f ? Mathf.SmoothStep(0f, 1f, t / .35f) : Mathf.SmoothStep(1f, 0f, (t - .5f) / .5f);
        }

        private void Want(Shape shape, float amount) => target[(int)shape] = amount;

        private void ApplyMood()
        {
            if (acted) { ApplyActedMood(); return; }
            switch (mood)
            {
                case FaceMood.Senyum: Want(Shape.Senyum, .7f); Want(Shape.AlisNaik, .15f); break;
                case FaceMood.Senang: Want(Shape.Senyum, 1f); Want(Shape.MataSenyum, 1f); Want(Shape.AlisNaik, .5f); Want(Shape.MulutA, .45f); break;
                case FaceMood.Marah: Want(Shape.AlisMarah, 1f); Want(Shape.Cemberut, .7f); Want(Shape.Kedip_L, .15f); Want(Shape.Kedip_R, .15f); break;
                case FaceMood.Sedih: Want(Shape.AlisSedih, 1f); Want(Shape.Cemberut, .8f); Want(Shape.Kedip_L, .3f); Want(Shape.Kedip_R, .3f); break;
                case FaceMood.Takut: Want(Shape.AlisSedih, .9f); Want(Shape.MataLebar, .6f); Want(Shape.MulutE, .25f); break;
                case FaceMood.Kaget: Want(Shape.MataLebar, 1f); Want(Shape.AlisNaik, 1f); Want(Shape.MulutO, .6f); break;
                case FaceMood.Tidur: Want(Shape.Kedip_L, 1f); Want(Shape.Kedip_R, 1f); break;
                default: ApplyActedMood(); break;
            }
        }

        // Pose untuk adegan bernaskah: sengaja melewati 100% supaya terbaca dari jarak kamera cutscene.
        private void ApplyActedMood()
        {
            switch (mood)
            {
                case FaceMood.Senyum: Want(Shape.Senyum, 1.6f); Want(Shape.AlisNaik, .4f); break;
                case FaceMood.Senang: Want(Shape.Senyum, 1.3f); Want(Shape.MataSenyum, 1f); Want(Shape.AlisNaik, .7f); Want(Shape.MulutA, .55f); break;
                case FaceMood.Marah: Want(Shape.AlisMarah, 1.6f); Want(Shape.Cemberut, 1.3f); Eyelids(.2f); break;
                case FaceMood.Sedih: Want(Shape.AlisSedih, 1.6f); Want(Shape.Cemberut, 1.5f); Eyelids(.35f); break;
                case FaceMood.Takut: Want(Shape.AlisSedih, 1.5f); Want(Shape.AlisNaik, .4f); Want(Shape.MataLebar, .9f); Want(Shape.Cemberut, .8f); Want(Shape.MulutE, .35f); break;
                case FaceMood.Kaget: Want(Shape.MataLebar, 1.4f); Want(Shape.AlisNaik, 1.5f); Want(Shape.MulutO, .9f); break;
                case FaceMood.Panik:
                    Want(Shape.AlisSedih, 1.7f); Want(Shape.AlisNaik, .6f); Want(Shape.MataLebar, 1.3f); Want(Shape.Cemberut, 1.1f); Want(Shape.MulutA, .25f);
                    Want(Shape.MulutE, .6f + .12f * Mathf.Sin(Time.time * 17f)); break;                    // bibir gemetar
                case FaceMood.Khawatir: Want(Shape.AlisSedih, 1.4f); Want(Shape.AlisNaik, .3f); Want(Shape.Cemberut, .9f); Want(Shape.MataLebar, .3f); break;
                case FaceMood.Mengejek: Want(Shape.Senyum, 1.6f); Want(Shape.AlisMarah, 1.1f); Eyelids(.35f); break;
                case FaceMood.Kecewa: Want(Shape.AlisSedih, 1.1f); Want(Shape.Cemberut, 1.6f); Eyelids(.5f); break;
                case FaceMood.Lega: Want(Shape.Senyum, 1.4f); Want(Shape.AlisSedih, .9f); Eyelids(.15f); break;
                case FaceMood.Tegas: Want(Shape.AlisNaik, .8f); Want(Shape.AlisMarah, .45f); Want(Shape.MataLebar, .4f); Want(Shape.Senyum, .5f); break;   // menasihati dengan ramah
                case FaceMood.Tidur: Eyelids(1f); break;
            }
            // Alis Memet di tekstur sudah menukik marah; tanpa ini ia tampak marah juga saat lega, sedih atau tersenyum.
            if (slantedBrows && mood is FaceMood.Senyum or FaceMood.Senang or FaceMood.Lega or FaceMood.Sedih or FaceMood.Khawatir or FaceMood.Takut or FaceMood.Panik or FaceMood.Kecewa)
            {
                Want(Shape.AlisSedih, Mathf.Clamp(target[(int)Shape.AlisSedih] + 1.1f, 1.9f, 2.4f));
                Want(Shape.AlisNaik, Mathf.Max(target[(int)Shape.AlisNaik], .7f));
            }
        }

        private void Eyelids(float amount) { Want(Shape.Kedip_L, amount); Want(Shape.Kedip_R, amount); }

        private void ApplySpeech()
        {
            int at = Mathf.FloorToInt((Time.time - lineStart) * linePace);
            if (at < 0 || at >= line.Length) return;
            float a = 0f, o = 0f, e = 0f;
            for (int i = at; i >= 0 && i > at - 2; i--)                   // huruf hidup terdekat menentukan bentuk mulut
            {
                char c = char.ToLowerInvariant(line[i]);
                if (c == 'a') a = .85f;
                else if (c == 'o' || c == 'u') o = .9f;
                else if (c == 'e' || c == 'i') e = .9f;
                else if (c == 'b' || c == 'p' || c == 'm' || c == '.' || c == ',' || c == '!' || c == '?') break;
                else { a = Mathf.Max(a, .12f); continue; }
                break;
            }
            float wide = acted ? 1.3f : 1f;                              // adegan Level 1: mulut harus terbaca dari kamera
            Want(Shape.MulutA, a * wide);
            Want(Shape.MulutO, o * wide);
            Want(Shape.MulutE, e * wide);
        }

        private bool IsSpeaker()
        {
            if (speaker.Length == 0) return false;
            int end = speaker.IndexOf('(');
            var name = (end < 0 ? speaker.AsSpan() : speaker.AsSpan(0, end)).Trim();
            foreach (string own in speakerNames)
                if (name.Equals(own.AsSpan(), StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        private FaceMood? MoodOfBeat()
        {
            foreach (var director in scripted)
                if (director && director.playableAsset && director.state == PlayState.Playing &&
                    FaceScript.OfTimeline(director.playableAsset.name, director.time, speakerNames, gameObject.scene.name) is { } found) return found;
            return null;
        }

        private FaceMood MoodOfBody()
        {
            foreach (var (director, track) in tracks)
            {
                if (!director || director.state != PlayState.Playing) continue;
                if (MoodOfTrack(track, director.time) is { } found) return found;     // Timeline mengalahkan controller, walau hasilnya netral
            }
            if (!animator || !animator.isActiveAndEnabled || !animator.runtimeAnimatorController) return FaceMood.Netral;
            var clips = animator.GetCurrentAnimatorClipInfo(0);
            float best = 0f;
            string name = "";
            foreach (var info in clips) if (info.clip && info.weight > best) { best = info.weight; name = info.clip.name; }
            return MoodOfClip(name);
        }

        private static FaceMood? MoodOfTrack(AnimationTrack track, double time)
        {
            foreach (var child in track.GetChildTracks())
                if (child is AnimationTrack layer && MoodOfTrack(layer, time) is { } over && over != FaceMood.Netral) return over;
            foreach (var clip in track.GetClips())
            {
                if (time < clip.start || time >= clip.end) continue;
                var found = MoodOfClip(clip.displayName);
                if (found == FaceMood.Netral && clip.animationClip) found = MoodOfClip(clip.animationClip.name);
                return found;
            }
            return null;
        }

        private static readonly (FaceMood mood, string[] words)[] ClipWords =
        {
            (FaceMood.Tidur, new[] { "sleep", "tidur" }),
            (FaceMood.Kaget, new[] { "surpris", "shock", "kaget", "hit reaction", "receive punch", "taking punch", "shoved", "stumble", "stunned", "step back", "terkejut", "tertegun", "terdorong", "jatuh" }),
            (FaceMood.Takut, new[] { "scared", "terrified", "fear", "cower", "takut", "nervous", "crawl" }),
            (FaceMood.Sedih, new[] { "sad", "cry", "sedih", "nangis", "disappoint", "injured", "defeat", "depress", "murung", "isak", "sesenggukan", "kecewa" }),
            (FaceMood.Marah, new[] { "angry", "anger", "argu", "yell", "punch", "fight", "push", "cross left", "cross right", "marah", "galak", "outburst",
                "frustrat", "menegur", "bully", "threat", "dismiss", "uppercut", "mendorong", "dorongan", "menghadang", "melarang", "memotong jalan", "menarik tangan", "meraih kacamata", "menjaga pintu", "di depan pintu", "menutup sisi", "menyuruh" }),
            (FaceMood.Senang, new[] { "laugh", "cheer", "victory", "tertawa", "danc" }),
            (FaceMood.Senyum, new[] { "happy", "greet", "wav", "clap", "thank", "senang" })
        };

        private static readonly (FaceMood mood, string[] words)[] LineWords =
        {
            (FaceMood.Senang, new[] { "haha", "hahaha", "hehe" }),
            (FaceMood.Kaget, new[] { "astaga", "hah?", "hah!", "?!", "ya ampun" }),
            (FaceMood.Marah, new[] { "awas!", "bodoh", "diam!", "minggir", "cengeng", "dasar lemah", "kurang ajar", "pecundang", "jangan ikut campur" }),
            (FaceMood.Sedih, new[] { "maaf", "sedih", "takut", "menangis", "sendirian", "sakit", "menyesal", "kecewa" }),
            (FaceMood.Senyum, new[] { "terima kasih", "makasih", "senang", "bagus", "hebat", "selamat", "ayo", "halo", "hai", "semangat" })
        };

        private static FaceMood MoodOfClip(string name) => Match(ClipWords, name);
        private static FaceMood MoodOfLine(string text) => Match(LineWords, text);

        private static FaceMood Match((FaceMood mood, string[] words)[] table, string text)
        {
            if (string.IsNullOrEmpty(text)) return FaceMood.Netral;
            foreach (var (result, words) in table)
                foreach (string word in words)
                    if (text.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0) return result;
            return FaceMood.Netral;
        }
    }
}
