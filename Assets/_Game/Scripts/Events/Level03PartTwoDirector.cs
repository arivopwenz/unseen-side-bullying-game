using System;
using System.Collections;
using BullyingGame.Camera;
using BullyingGame.Core;
using BullyingGame.Dialogue;
using BullyingGame.Interaction;
using BullyingGame.LevelOne;
using BullyingGame.NPC;
using BullyingGame.Player;
using BullyingGame.UI;
using BullyingGame.UI.Transitions;
using UnityEngine;
using UnityEngine.Playables;
using Point = BullyingGame.Interaction.Level03PartTwoPoint;

namespace BullyingGame.Events
{
    public sealed class Level03PartTwoDirector : MonoBehaviour
    {
        internal const string SceneName = "level03_Bagian02";

        [Header("Level01 UI dan input")]
        [SerializeField] private LevelOneView view;
        [SerializeField] private QuestKataUIController questKata;
        [SerializeField] private PlayerInputHandler aji;

        [Header("Titik interaksi")]
        [SerializeField] private Point raka, bima, radit, glassesPoint, fatimah;
        [SerializeField] private Point[] trees, trashBins;
        [SerializeField] private Transform[] binOpenings;
        [SerializeField] private GameObject glassesVisual;
        [SerializeField] private Level03SchoolFollower bimaFollower, raditFollower, fatimahFollower;

        [Header("Dialog dan cutscene")]
        [SerializeField] private WordCardData persuadeBima, persuadeRadit, persuadeFatimah;
        [SerializeField] private PlayableDirector rakaBackstory, chapterClosing;
        [SerializeField] private AudioClip recessBell;
        [SerializeField] private Transform rakaActor;
        [SerializeField] private Animator memet;
        [SerializeField] private Level03DialoguePresentation presentation;
        [SerializeField] private Level03BottleSearch bottleSearch;
        [SerializeField] private CircularPuzzleTransitionController cutsceneTransition;

        private enum Stage { MeetRaka, InviteBima, FindBottle, ReturnBottle, InviteRadit, SearchTrees, TakeGlasses, ReturnGlasses, InviteFatimah, ReturnToRaka, Finished }
        private Stage stage;
        private bool modal;
        private int treesChecked, binsChecked;
        private Transform conversationPartner;

        private void Start()
        {
            glassesVisual.SetActive(false);
            view.UseTutorialDialogue();
            view.EnableStoryQuestHud(aji.transform);
            SetStage(Stage.MeetRaka);
            if (recessBell != null) AudioSource.PlayClipAtPoint(recessBell, aji.transform.position, .6f);
        }

        private void LateUpdate()
        {
            if (modal && GameStateManager.Instance?.CurrentState == GameState.Dialogue && StoryInput.TalkPressed)
                view.AdvanceDialogue();
        }

        public bool CanUse(Point point)
        {
            if (modal || (point.transform.position - aji.transform.position).sqrMagnitude > 3.1f * 3.1f) return false;
            return stage switch
            {
                Stage.MeetRaka or Stage.ReturnToRaka => point == raka,
                Stage.InviteBima or Stage.ReturnBottle => point == bima,
                Stage.FindBottle => binsChecked < trashBins.Length && point == trashBins[binsChecked],
                Stage.InviteRadit or Stage.ReturnGlasses => point == radit,
                Stage.SearchTrees => point.Kind == Point.Role.Tree && point.TreeIndex == treesChecked,
                Stage.TakeGlasses => point == glassesPoint,
                Stage.InviteFatimah => point == fatimah,
                _ => false
            };
        }

        public void Use(Point point, GameObject interactor)
        {
            if (interactor != aji.gameObject || !CanUse(point)) return;
            switch (stage)
            {
                case Stage.MeetRaka:
                    conversationPartner = rakaActor;
                    Dialogue(new[]
                    {
                        "Aji: Rak. Semalam kamu bilang ada yang mau dibicarakan. Kamu datang sendirian?",
                        "Raka: Iya. Aku sengaja nunggu di sini. Kalau ngobrol di kelas, rasanya semua orang bakal dengar duluan sebelum aku sempat jelasin.",
                        "Aji: Aku masih kepikiran pesan di grup. Bima dan Radit sampai keluar. Kamu sebenarnya sudah tahu Memet bakal kirim foto itu?",
                        "Raka: Kiriman semalam aku baru lihat waktu sudah ramai. Tapi aku pernah ikut ketawa waktu dia mulai ganggu kalian. Aku tahu itu bikin dia merasa semua orang ada di pihaknya.",
                        "Aji: Kenapa kamu mau cerita sekarang?",
                        "Raka: Dulu aku sama Memet pulang main sampai sandal kami penuh debu. Dia yang paling sering ngajak anak baru gabung. Aku masih ingat rasanya punya teman seperti itu.",
                        "Raka: Sore itu kami mau pulang. Dua anak SMA berdiri di tengah gang.",
                        "Aji: Terus kalian gimana?",
                        "Raka: Kami geser ke kiri, mereka ikut ke kiri. Ke kanan juga begitu. Terus mereka mulai ngejek kami…"
                    }, () => PlayCutscene(rakaBackstory, AskRaka));
                    break;
                case Stage.InviteBima:
                    conversationPartner = bimaFollower.transform;
                    Dialogue(new[]
                    {
                        "Aji: Bim, boleh ngobrol sebentar? Aku habis bertemu Raka. Dia mau ikut cerita ke Bu Ratna soal apa yang terjadi di grup.",
                        "Bima: Aku udah minta Memet hapus fotoku. Dia malah bilang cuma bercanda. Tiap HP bunyi, aku takut ada yang kirim stiker wajahku.",
                        "Aji: Aku baca pesanmu, Bim. Semalam aku juga marah. Udah ngetik balasan, terus kuhapus lagi.",
                        "Bima: Aku juga sempat ngetik berkali-kali. Akhirnya aku keluar aja. Tadi ada yang ketawa pas aku lewat, rasanya kayak di grup lagi.",
                        "Bima: Kalau Memet tahu aku ikut lapor, gimana kalau dia nyari aku pas pulang? Aku sudah capek pura-pura semuanya biasa aja.",
                        "Aji: Kita bisa atur cara menemui Bu Ratna. Kamu tetap boleh menentukan bagian mana yang siap kamu ceritakan."
                    },
                        () => Persuade(persuadeBima, "Aji", () =>
                            Dialogue(new[]
                            {
                                "Bima: Kalau kita masuk bareng, aku mau coba. Tapi, Ji… boleh bantu aku cari botolku dulu?",
                                "Aji: Tadi kamu taruh di mana?",
                                "Bima: Di bangku ini. Pas aku mau minum, Memet ngambil botolku. Aku panggil, dia malah lari."
                            }, () => StartCoroutine(ShowBottleIncident()))));
                    break;
                case Stage.FindBottle:
                    SearchBin(point);
                    break;
                case Stage.ReturnBottle:
                    conversationPartner = bimaFollower.transform;
                    Dialogue(new[]
                    {
                        "Aji: Ketemu, Bim. Ada di tempat sampah belakang kantin. Ini botol yang tadi kamu cari?",
                        "Bima: Iya. Lihat stiker yang mulai lepas itu. Aku hafal. Makasih sudah mau balik ke sini, Ji.",
                        "Bima: Aku mau ikut. Kalau nanti aku mendadak diam, tungguin aku sebentar, ya?",
                        "Aji: Iya. Kita temui Radit dulu dan dengarkan dia juga."
                    }, () =>
                    {
                        SetModal(GameState.Cinematic);
                        bottleSearch.GiveBottle(() =>
                        {
                            bimaFollower.Follow(aji.transform, new Vector3(-1.35f, 0f, -1.7f));
                            SetStage(Stage.InviteRadit);
                        });
                    });
                    break;
                case Stage.InviteRadit:
                    conversationPartner = raditFollower.transform;
                    Dialogue(new[]
                    {
                        "Aji: Dit, aku sama Bima mau bicara ke Bu Ratna. Raka juga siap cerita. Kami mau dengar dulu apa yang kamu pikirkan.",
                        "Radit: Setelah aku keluar, aku malah makin takut. Aku nggak tahu siapa yang masih simpan fotoku. Rasanya mereka bisa ngeluarin itu kapan aja.",
                        "Radit: Aku mau itu berhenti. Tapi aku juga nggak mau fotoku ditunjukin ke orang-orang lagi, bahkan kalau maksudnya mau membela aku."
                    },
                        () => Persuade(persuadeRadit, "Aji", () =>
                            Dialogue(new[]
                            {
                                "Radit: Itu lebih masuk akal buatku. Aku mau coba bicara kalau ada yang menemani.",
                                "Radit: Bisa tolong cari kacamata cadanganku dulu? Sarungnya tadi kebuka. Aku baru sadar isinya kosong setelah lewat deretan pohon di taman belakang kantin.",
                                "Bima: Kita bisa mulai dari pohon yang paling dekat, Ji. Mungkin jatuh di antara akar."
                            },
                                () => ShowAction("Periksa satu per satu pohon di taman", Stage.SearchTrees))));
                    break;
                case Stage.SearchTrees:
                    CheckTree();
                    break;
                case Stage.TakeGlasses:
                    SetStage(Stage.ReturnGlasses);
                    break;
                case Stage.ReturnGlasses:
                    conversationPartner = raditFollower.transform;
                    Dialogue(new[]
                    {
                        "Aji: Ini kacamata cadanganmu, Dit. Tadi kelihatan dari akar pohon terakhir pas aku lihat lebih dekat.",
                        "Radit: Iya, itu dia. Kupikir sudah terinjak orang. Makasih sudah nyari sampai ke ujung taman.",
                        "Radit: Aku ikut kalian. Biar aku yang ngajak Fatimah. Aku juga pengin bilang langsung kenapa aku keluar dari grup."
                    }, () =>
                    {
                        raditFollower.Follow(aji.transform, new Vector3(1.35f, 0f, -1.7f));
                        SetStage(Stage.InviteFatimah);
                    });
                    break;
                case Stage.InviteFatimah:
                    conversationPartner = fatimahFollower.transform;
                    Persuade(persuadeFatimah, "Radit", () => Dialogue(new[]
                    {
                        "Fatimah: Aku ikut. Semalam aku bilang ke Aji aku mau bantu, dan aku masih mau menepatinya.",
                        "Radit: Semalam pas kamu tanya kabarku, aku cuma baca. Aku takut kamu mau bahas fotonya lagi.",
                        "Fatimah: Nggak apa-apa, Dit. Aku cuma pengin kamu tahu ada yang mau dengerin.",
                        "Radit: Kalau aku kesulitan cerita ke Bu Ratna, boleh bantu mulai dulu?",
                        "Fatimah: Boleh. Kita samperin Raka dulu, lalu kita masuk bareng-bareng."
                    }, () =>
                    {
                        fatimahFollower.Follow(aji.transform, new Vector3(0f, 0f, -3f));
                        SetStage(Stage.ReturnToRaka);
                    }));
                    break;
                case Stage.ReturnToRaka:
                    conversationPartner = rakaActor;
                    PlayCutscene(chapterClosing, () => Dialogue(new[]
                    {
                        "Raka: Kalian datang semua. Tadi aku sempat mau pergi dari sini. Aku mikir, nanti kalau ditanya Bu Ratna, ketahuan juga aku pernah ikut.",
                        "Aji: Kamu masih bisa cerita dari bagian yang kamu ingat. Kami datang untuk membicarakan apa yang terjadi dan minta bantuan.",
                        "Raka: Iya. Aku bakal bilang yang aku lakukan juga. Aku sudah cukup sering diam waktu lihat orang lain kena.",
                        "Aji: Yuk. Bu Ratna bisa dengar dari kita, satu per satu."
                    }, Finish));
                    break;
            }
        }

        private void AskRaka() => Dialogue(new[]
        {
            "Raka: Sepanjang jalan pulang, Memet nggak lepasin tanganku. Besoknya kami muter jauh biar nggak lewat gang itu.",
            "Aji: Terus waktu Memet mulai ngejek Bima di kelas?",
            "Raka: Aku ikut ketawa. Aku takut kalau aku bela Bima, gantian aku yang diejek.",
            "Raka: Padahal aku tahu rasanya pengin ada yang nemenin. Aku malah ninggalin Bima sendirian.",
            "Aji: Kali ini kita temani Bima, yuk. Kita tanya dulu dia mau cerita apa.",
            "Raka: Bisa bantu ajak Bima, Radit, dan Fatimah? Aku takut mereka nggak percaya kalau aku yang nyamperin sendiri.",
            "Aji: Aku temui mereka. Kita tanya apa yang mereka siap ceritakan, lalu kumpul lagi di depan perpus."
        }, () => SetStage(Stage.InviteBima));

        private IEnumerator ShowBottleIncident()
        {
            SetModal(GameState.Cinematic);
            yield return cutsceneTransition.Close();
            Transform opening = binOpenings[^1];
            memet.gameObject.SetActive(true);
            presentation.BeginSearch(memet.transform, opening, showActor: true);
            bottleSearch.BeginHiding(memet, opening);
            yield return cutsceneTransition.Reveal();
            yield return bottleSearch.HideBottle();
            yield return cutsceneTransition.Close();
            presentation.End();
            memet.gameObject.SetActive(false);
            Dialogue(new[]
            {
                "Bima: Pas balik, Memet bilang, “Botolmu udah kusimpan di tong sampah. Tebak sendiri yang mana.”",
                "Aji: Kamu sempat lihat dia lari ke mana?",
                "Bima: Ke arah perpus. Terus aku lihat dia nyeberang lapangan ke belakang kantin. Di tiap tempat itu ada tong biru.",
                "Aji: Aku mulai dari perpus, terus cek lapangan sama belakang kantin. Tunggu di bangku ini, ya."
            }, () => ShowAction("Cari botol yang disembunyikan Memet di salah satu dari tiga tong biru", Stage.FindBottle));
            yield return cutsceneTransition.Reveal();
        }

        private void SearchBin(Point point)
        {
            SetModal(GameState.Cinematic);
            bool last = binsChecked + 1 == trashBins.Length;
            Transform opening = binOpenings[binsChecked];
            presentation.BeginSearch(point.transform, opening);
            bottleSearch.Search(point.transform, opening, last, () =>
            {
                presentation.End();
                binsChecked++;
                SetStage(last ? Stage.ReturnBottle : Stage.FindBottle);
                view.ShowCompanionGuidance("Aji", last ? "Ini botol Bima. Aku bawa balik ke dia." :
                    binsChecked == 1 ? "Di sini kosong. Sekarang ke lapangan." : "Nggak ada juga. Tinggal tong di belakang kantin.");
            });
        }

        private void CheckTree()
        {
            treesChecked++;
            if (treesChecked == trees.Length)
            {
                SetStage(Stage.TakeGlasses);
                view.ShowCompanionGuidance("Aji", "Itu kacamata Radit, di dekat akar.");
                return;
            }
            RefreshHud();
            view.ShowCompanionGuidance("Aji", treesChecked == 1 ? "Di sini belum ada. Coba pohon berikutnya." : "Masih kosong. Periksa pohon terakhir.");
        }

        private void Dialogue(string[] lines, Action finished)
        {
            SetModal(GameState.Dialogue);
            presentation.Begin(conversationPartner);
            var pages = Array.ConvertAll(lines, line =>
            {
                int separator = line.IndexOf(':');
                return new DialogueLine { speakerName = line.Substring(0, separator), text = line.Substring(separator + 1).Trim() };
            });
            view.ShowDialogueLines(pages, line => presentation.Speak(line.speakerName), () =>
            {
                presentation.End();
                finished();
            });
        }

        private void Persuade(WordCardData data, string speaker, Action completed)
        {
            SetModal(GameState.Quest);
            view.ShowWordQuestIntro(data.Title, () =>
            {
                bool opened = questKata.OpenPuzzle(data, () =>
                    Dialogue(new[] { speaker + ": " + string.Join(" ", Array.ConvertAll(data.Answer, data.TextFor)) }, completed),
                    _ =>
                    {
                        SetStage(stage);
                        view.ShowCompanionGuidance(speaker, "Coba lagi. Mulai dengan mendengarkan, lalu tawarkan cara untuk membantu.");
                    }, showBackdrop: true);
                if (!opened) SetStage(stage);
            });
        }

        private void ShowAction(string objective, Stage next)
        {
            SetModal(GameState.Quest);
            view.ShowActionCardArtwork(objective, () => SetStage(next));
        }

        private void PlayCutscene(PlayableDirector director, Action finished)
        {
            BullyingGame.Audio.StoryMusic.SetTheme(director == rakaBackstory
                ? BullyingGame.Audio.StoryMusic.Theme.Home : BullyingGame.Audio.StoryMusic.Theme.Hope);
            if (director == null || !director.isActiveAndEnabled || director.playableAsset == null ||
                !(director.duration > .01) || double.IsInfinity(director.duration))
            {
                if (director == rakaBackstory)
                    Dialogue(new[]
                    {
                        "Raka: Mereka manggil kami cengeng. Waktu aku minta lewat, mereka ketawa lihat tanganku gemetar.",
                        "Raka: Aku ajak Memet gandengan. Kami pulang bareng begitu mereka minggir."
                    }, finished);
                else finished();
                return;
            }
            SetModal(GameState.Cinematic);
            StartCoroutine(TransitionCutscene(director, finished));
        }

        private IEnumerator TransitionCutscene(PlayableDirector director, Action finished)
        {
            yield return cutsceneTransition.Close();
            director.extrapolationMode = DirectorWrapMode.Hold;
            director.time = 0d;
            director.Play();
            yield return cutsceneTransition.Reveal();
            while (director && director.playableGraph.IsValid() && director.time < director.duration - .001)
                yield return null;
            yield return cutsceneTransition.Close();
            if (director) director.Stop();
            finished();
            // Cut to the conversation while covered. A blend from the flashback passes through the actors' heads.
            yield return null;
            var output = UnityEngine.Camera.main;
            if (output != null && output.TryGetComponent<Unity.Cinemachine.CinemachineBrain>(out var brain)) brain.ActiveBlend = null;
            yield return cutsceneTransition.Reveal();
        }

        private void SetStage(Stage next)
        {
            BullyingGame.Audio.StoryMusic.SetTheme(BullyingGame.Audio.StoryMusic.Theme.None);
            stage = next;
            modal = false;
            glassesVisual.SetActive(stage == Stage.TakeGlasses);
            GameStateManager.Instance?.SetState(GameState.Playing);
            aji.SetCursorLock(true);
            RefreshHud();
        }

        private void SetModal(GameState state)
        {
            modal = true;
            view.HideGuidanceToast();
            view.SetGameplayVisible(false);
            GameStateManager.Instance?.SetState(state);
            aji.SetCursorLock(state != GameState.Quest);
        }

        private void RefreshHud()
        {
            var (objective, destination) = stage switch
            {
                Stage.MeetRaka => ("Temui Raka di depan perpustakaan", raka.transform),
                Stage.InviteBima => ("Temui Bima di dekat bangku halaman", bima.transform),
                Stage.FindBottle => ($"Cari botol Bima • {BinLocation(binsChecked)} ({binsChecked + 1}/{trashBins.Length})", trashBins[binsChecked].transform),
                Stage.ReturnBottle => ("Kembalikan botol ke Bima", bima.transform),
                Stage.InviteRadit => ("Bicara dengan Radit", radit.transform),
                Stage.SearchTrees => ($"Periksa pohon di taman ({treesChecked}/{trees.Length})", trees[treesChecked].transform),
                Stage.TakeGlasses => ("Ambil kacamata di dekat akar", glassesPoint.transform),
                Stage.ReturnGlasses => ("Kembalikan kacamata ke Radit", radit.transform),
                Stage.InviteFatimah => ("Temani Radit mengajak Fatimah", fatimah.transform),
                Stage.ReturnToRaka => ("Kembali ke Raka bersama teman-teman", raka.transform),
                _ => (string.Empty, null)
            };
            view.SetGameplayVisible(!modal);
            view.ShowStoryObjective(objective, destination);
        }

        private static string BinLocation(int index) => index switch
        {
            0 => "Tong di perpus",
            1 => "Tong di lapangan",
            _ => "Tong di belakang kantin"
        };

        private void Finish()
        {
            stage = Stage.Finished;
            SetModal(GameState.Result);
            aji.SetCursorLock(false);
            Campaign.ChapterClosingTransition.PlaySummary(3, choice => Campaign.CampaignCheckpoint.AcceptChapterThree() && choice switch
            {
                ChapterChoice.Menu => ChapterSceneFlow.Load("01_MainMenu"),
                // Replay this half only. Chapter 4 stays unlocked.
                ChapterChoice.Replay => Campaign.CampaignCheckpoint.BeginChapter(3) &&
                    Campaign.CampaignCheckpoint.AcceptChapterThreePartOne() && ChapterSceneFlow.Load(SceneName),
                _ => ChapterSceneFlow.Load(Level04SchoolDirector.SceneName)
            }, part: 2);
        }
    }
}
