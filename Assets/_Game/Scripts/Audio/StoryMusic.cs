using BullyingGame.Core;
using BullyingGame.LevelOne;
using BullyingGame.UI;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;

namespace BullyingGame.Audio
{
    // One pair of sources for the chapter and its additive cutscenes.
    [RequireComponent(typeof(AudioSource))]
    internal sealed class StoryMusic : MonoBehaviour
    {
        internal enum Theme { None, Calm, Recess, Mischief, Trouble, Threat, Home, Hope, School, Sunlight, Fight, Joy }
        [Header("Cutscenes")]
        [SerializeField] private AudioClip recess, mischief, trouble, threat, home, hope;
        [Header("Gameplay")]
        [SerializeField] private AudioClip chase, quiz, school, sunlight, fight;

        // The threat recording fades in from near silence for its first seconds.
        private const float ThreatIntro = 9f;

        private static StoryMusic current;
        private AudioSource lead, tail;
        private AudioClip calm;
        private PlayableDirector director;
        private LevelOneDirector search;
        private GameObject quizPanel;
        private QuestKataUIController puzzle;
        private NPC.AmbushDialogueDriver ambush;
        private Theme sceneTheme, background;
        private bool paused;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            current = null;
            SceneManager.sceneLoaded -= Connect;
            SceneManager.sceneLoaded += Connect;
        }

        private static void Connect(Scene scene, LoadSceneMode mode)
        {
            // The car sequence has its own continuous recording across two scenes.
            if (scene.name is "00_Bootstrap" or "01_MainMenu" or "Prologue" or "Prologue Keluar Mobil") return;
            if (!current || mode == LoadSceneMode.Single)
            {
                var prefab = Resources.Load<StoryMusic>("StoryMusic");
                if (!prefab) return;
                current = Instantiate(prefab);
                SceneManager.MoveGameObjectToScene(current.gameObject, scene);
                current.sceneTheme = GameplayTheme(scene.name);
            }

            foreach (var root in scene.GetRootGameObjects())
            foreach (var timeline in root.GetComponentsInChildren<PlayableDirector>(true))
            {
                if (!timeline.playableAsset || timeline.duration <= .01) continue;
                timeline.played += current.Begin;
                timeline.stopped += current.End;
                if (timeline.isActiveAndEnabled && timeline.state == PlayState.Playing) current.Begin(timeline);
            }
        }

        // A temporary cue can end while the player is still exploring the same scene.
        private static Theme GameplayTheme(string scene) => scene switch
        {
            "Tutorial" or "Level01" => Theme.School,
            "Perkenalan" or "level03_Bagian02" => Theme.Sunlight,
            "Level02_bagian1" => Theme.Calm,
            "Level02_bagian2" or "level03_Hp_Aji" => Theme.Threat,
            "level03_Hp" => Theme.Trouble,
            "Level03 MemetHouse" or "Level04" or "Level04_PanggilanBK" or "Level04_RuangBK" => Theme.Home,
            Campaign.EpilogueScene.SceneName => Theme.Joy,
            _ => Theme.None
        };

        private void Awake()
        {
            lead = GetComponent<AudioSource>();
            calm = lead.clip;
            lead.clip = null;
            lead.volume = 0f;
            tail = gameObject.AddComponent<AudioSource>();
            tail.playOnAwake = false;
            tail.loop = true;
            tail.volume = 0f;
        }

        internal static void SetTheme(Theme theme) { if (current) current.background = theme; }
        internal static void FollowSearch(LevelOneDirector owner) { if (current) current.search = owner; }
        internal static void FollowAmbush(NPC.AmbushDialogueDriver owner) { if (current) current.ambush = owner; }
        internal static void FollowQuiz(GameObject panel, QuestKataUIController owner = null)
        {
            if (!current) return;
            current.quizPanel = panel;
            current.puzzle = owner;
        }

        private void Begin(PlayableDirector timeline) => director = timeline;
        private void End(PlayableDirector timeline) { if (director == timeline) director = null; }

        // Change the score at the dialogue/action boundaries, including after a seek.
        internal static Theme Cue(string scene, string timeline, double time) => timeline switch
        {
            "MasukKelas" => time < 20.92 ? Theme.Calm : Theme.Mischief,
            "MasukKelas_Level01" => time < 30 ? Theme.Calm : Theme.Trouble,
            "Istirahat" when scene == "Cutscene perkenalan kelas" => time switch
            {
                < 15.65 => Theme.Recess, < 26.2 => Theme.Trouble, < 40.2 => Theme.Threat, _ => Theme.Hope
            },
            "Istirahat" => Theme.Recess,
            "Pulang Bersama" => time < 25 ? Theme.Home : Theme.Hope,
            "Canteen" => time < 15.6 ? Theme.Calm : time < 26 ? Theme.Trouble : Theme.Threat,
            "Cutscene BotolTimeline" => time < 13.30 ? Theme.Hope : Theme.Mischief,
            "Intro Bu Guru beri tugas" => time < 25.82 ? Theme.Calm : time < 40 ? Theme.Trouble : Theme.Threat,
            "Cutscene Level02 Istirahat 2" => time < 21.8 ? Theme.Recess : time < 40 ? Theme.Trouble : Theme.Threat,
            "Perpustakaan Membaca" => time < 9.38 ? Theme.Calm : time < 25 ? Theme.Home : Theme.Threat,
            "Aji vs Memet" => time < 24.9 ? Theme.Threat : Theme.Fight,
            "Memet Sampai" or "CS_L02-Q06-warning" => Theme.Threat,
            "Memet Pulang ke Rumah" => time < 14 ? Theme.Trouble : time < 63 ? Theme.Home : Theme.Hope,
            "Ruang BK" or "Ruang BK - Ending" => time < 20 ? Theme.Threat : Theme.Home,
            "Ruang BK - Satu Bangku" => time switch
            {
                < 44 => Theme.Home, < 53.24 => Theme.Threat, < 68.88 => Theme.Home, _ => Theme.Hope
            },
            "Pratinjau Ingatan" => time < 32 ? Theme.Threat : Theme.Home,
            "Level03_02_RakaBercerita" => time < 17.66 ? Theme.Threat : Theme.Home,
            "CS_L04-Q06" or "CS_L04-Q07" or "TL04_Memet_Masuk_BK" => Theme.Home,
            // One bright song carries the whole epilogue and the farewell page.
            Campaign.EpilogueScene.SceneName => Theme.Joy,
            "Level03_02_Penutup" => Theme.Hope,
            "Opening03" or "Opening04" or "TL_Level03_Opening" or "TL_Level04_Opening" => Theme.Home,
            "Opening01" or "Opening02" or "TL_ChapterOpening" or "TL_Level01_Opening" or
                "TL_Level02_Opening" or "TL_Level01_Notebook" or "Intro Kelas - Tugas Perpustakaan" or "coba" => Theme.Calm,
            _ => Theme.None
        };

        private (AudioClip clip, float gain) Score(Theme theme) => theme switch
        {
            Theme.Calm => (calm, .18f),
            Theme.Recess => (recess, .15f),
            Theme.Mischief => (mischief, .105f),
            Theme.Trouble => (trouble, .16f),
            Theme.Threat => (threat, .62f),
            Theme.Home => (home, .30f),
            Theme.Hope => (hope, .29f),
            Theme.Fight => (fight ? fight : threat, .32f),
            Theme.School => (school ? school : calm, .15f),
            Theme.Sunlight => (sunlight ? sunlight : calm, .15f),
            Theme.Joy => (sunlight ? sunlight : calm, .3f),
            _ => (null, 0f)
        };

        private (AudioClip clip, float gain) SelectMusic()
        {
            if (quizPanel && quizPanel.activeInHierarchy && (!puzzle || (puzzle.isActiveAndEnabled &&
                puzzle.State is QuestKataState.Opening or QuestKataState.Active or QuestKataState.Validating)))
                return (quiz, .14f);

            if (director && director.isActiveAndEnabled && director.playableAsset)
            {
                string timeline = director.playableAsset.name;
                bool held = timeline.StartsWith("CS_L0", System.StringComparison.Ordinal) ||
                    timeline == Campaign.EpilogueScene.SceneName;
                if (held || (director.state == PlayState.Playing && director.time < director.duration - .001))
                {
                    var cue = Cue(director.gameObject.scene.name, timeline, director.time);
                    if (cue != Theme.None)
                    {
                        var (track, volume) = Score(cue);
                        if (!held) volume *= Mathf.Clamp01((float)(director.duration - director.time));
                        return (track, volume);
                    }
                }
            }

            if (ambush && ambush.isActiveAndEnabled && ambush.IsPlaying) return Score(Theme.Threat);
            if (search && search.isActiveAndEnabled)
            {
                var clip = search.SearchTrack(chase);
                if (clip) return (clip, search.IsModal || StoryOverlay.Current != null ? .085f : .20f);
            }
            if (background == Theme.None && GameStateManager.Instance?.CurrentState == GameState.Cinematic)
            {
                if (gameObject.scene.name == "level03_Bagian02") return Score(Theme.Calm);
                if (gameObject.scene.name == "Level02_bagian1") return Score(Theme.Threat);
            }
            if (background != Theme.None) return Score(background);
            var (music, gain) = Score(sceneTheme);
            if (GameStateManager.Instance?.CurrentState == GameState.Dialogue) gain *= .6f;
            return (music, gain);
        }

        private void LateUpdate()
        {
            bool suspend = Time.timeScale == 0f || GameStateManager.Instance?.CurrentState == GameState.Paused ||
                (LoadingScreenController.Instance && LoadingScreenController.Instance.IsLoading);
            if (suspend != paused)
            {
                if (suspend) { lead.Pause(); tail.Pause(); }
                else { lead.UnPause(); tail.UnPause(); }
                paused = suspend;
            }
            if (paused) return;

            var (clip, gain) = SelectMusic();
            if (clip != lead.clip)
            {
                (lead, tail) = (tail, lead);
                if (lead.clip != clip)
                {
                    lead.Stop();
                    lead.clip = clip;
                    lead.volume = 0f;
                    if (clip) lead.Play();
                }
            }
            if (lead.clip && lead.clip == threat && lead.time < ThreatIntro) lead.time = ThreatIntro;
            float dt = Time.unscaledDeltaTime;
            lead.volume = Mathf.MoveTowards(lead.volume, gain, dt * .35f);
            if (!tail.clip) return;
            tail.volume = Mathf.MoveTowards(tail.volume, 0f, dt * .43f);
            if (tail.volume <= 0f)
            {
                tail.Stop();
                tail.clip = null;
            }
        }

        private void OnDestroy()
        {
            if (current == this) current = null;
        }
    }
}
