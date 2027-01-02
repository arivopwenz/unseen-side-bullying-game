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
using UnityEngine.AI;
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
        [Tooltip("Pose diam Radit setelah kacamatanya kembali.")]
        [SerializeField] private AnimationClip raditCalmIdle;
        [Tooltip("Arah berdiri di sekeliling Raka saat berkumpul: Aji, Bima, Radit, Fatimah (derajat, 180 = selatan).")]
        [SerializeField] private Vector4 gatherAngles = new Vector4(188f, 222f, 256f, 290f);

        private enum Stage { MeetRaka, InviteBima, FindBottle, ReturnBottle, InviteRadit, SearchTrees, TakeGlasses, ReturnGlasses, InviteFatimah, ReturnToRaka, Finished }
        private static readonly Vector3 BimaPlace = new Vector3(-1.35f, 0f, -1.7f),
            RaditPlace = new Vector3(1.35f, 0f, -1.7f), FatimahPlace = new Vector3(0f, 0f, -3f);
        private Stage stage;
        private bool modal;
        private int treesChecked, binsChecked;
        private Transform conversationPartner;
        private LibraryGlassesGrip glassesGrip;
        private Level03Voice voice;

        private void Start()
        {
            voice = Level03Voice.Attach(gameObject);
            // Radit wears his glasses again only after Aji finds and returns them.
            glassesGrip = gameObject.AddComponent<LibraryGlassesGrip>();
            glassesGrip.Bind(aji.transform, raditFollower.transform, glassesVisual.transform, null, Vector3.zero);
            glassesVisual.SetActive(false);
            view.UseTutorialDialogue();
            view.EnableStoryQuestHud(aji.transform);
            if (Restore()) return;
            SetStage(Stage.MeetRaka);
            if (recessBell != null) AudioSource.PlayClipAtPoint(recessBell, aji.transform.position, .6f);
        }

        // Rebuild what the finished stages left behind: where Aji stands, who follows him, and who holds what.
        private bool Restore()
        {
            var saved = Campaign.CampaignCheckpoint.ChapterThreePartTwo();
            if (saved == null || !Enum.TryParse(saved.stepId.Substring(Campaign.CampaignCheckpoint.ChapterThreePartTwoPrefix.Length),
                    out Stage reached) || reached <= Stage.MeetRaka || reached >= Stage.Finished) return false;

            binsChecked = reached > Stage.FindBottle ? trashBins.Length
                : reached == Stage.FindBottle ? Mathf.Clamp(saved.step, 0, trashBins.Length - 1) : 0;
            treesChecked = reached > Stage.SearchTrees ? trees.Length
                : reached == Stage.SearchTrees ? Mathf.Clamp(saved.step, 0, trees.Length - 1) : 0;

            if (saved.hasPosition && NavMesh.SamplePosition(saved.position, out var spot, 2f, NavMesh.AllAreas))
            {
                var body = aji.GetComponent<CharacterController>();
                body.enabled = false;
                aji.transform.position = spot.position + Vector3.up * .05f;
                body.enabled = true;
                Physics.SyncTransforms();
            }

            if (reached >= Stage.ReturnBottle) bottleSearch.Restore(withBima: reached > Stage.ReturnBottle);
            if (reached == Stage.ReturnGlasses) glassesGrip.RestoreCarry();
            else if (reached > Stage.ReturnGlasses)
            {
                glassesGrip.RestoreReceived();
                LiftRaditsHead();
            }
            if (reached >= Stage.InviteRadit) Rejoin(bimaFollower, BimaPlace);
            if (reached >= Stage.InviteFatimah) Rejoin(raditFollower, RaditPlace);
            if (reached >= Stage.ReturnToRaka) Rejoin(fatimahFollower, FatimahPlace);
            SetStage(reached);
            return true;
        }

        private void Rejoin(Level03SchoolFollower friend, Vector3 place)
        {
            friend.StandAt(aji.transform.position + aji.transform.rotation * place, aji.transform.position);
            friend.Follow(aji.transform, place);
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
                    }, () => PlayCutscene(rakaBackstory, AskRaka), 1);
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
                        () => Persuade(persuadeBima, "Aji", 23, () =>
                            Dialogue(new[]
                            {
                                "Bima: Kalau kita masuk bareng, aku mau coba. Tapi, Ji… boleh bantu aku cari botolku dulu?",
                                "Aji: Tadi kamu taruh di mana?",
                                "Bima: Di bangku ini. Pas aku mau minum, Memet ngambil botolku. Aku panggil, dia malah lari."
                            }, () => StartCoroutine(ShowBottleIncident()), 24)), 17);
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
                            bimaFollower.Follow(aji.transform, BimaPlace);
                            SetStage(Stage.InviteRadit);
                        });
                    }, 31);
                    break;
                case Stage.InviteRadit:
                    conversationPartner = raditFollower.transform;
                    Dialogue(new[]
                    {
                        "Aji: Dit, aku sama Bima mau bicara ke Bu Ratna. Raka juga siap cerita. Kami mau dengar dulu apa yang kamu pikirkan.",
                        "Radit: Setelah aku keluar, aku malah makin takut. Aku nggak tahu siapa yang masih simpan fotoku. Rasanya mereka bisa ngeluarin itu kapan aja.",
                        "Radit: Aku mau itu berhenti. Tapi aku juga nggak mau fotoku ditunjukin ke orang-orang lagi, bahkan kalau maksudnya mau membela aku."
                    },
                        () => Persuade(persuadeRadit, "Aji", 38, () =>
                            Dialogue(new[]
                            {
                                "Radit: Itu lebih masuk akal buatku. Aku mau coba bicara kalau ada yang menemani.",
                                "Radit: Tapi bisa tolong cari kacamataku dulu? Tadi jatuh waktu aku lewat pohon-pohon di taman ini. Tanpa kacamata, semuanya kelihatan buram.",
                                "Bima: Kita mulai dari pohon yang paling dekat, Ji. Mungkin jatuh di antara akarnya."
                            },
                                () => ShowAction("Cari kacamata Radit di bawah tiga pohon taman", Stage.SearchTrees), 39)), 35);
                    break;
                case Stage.SearchTrees:
                    StartCoroutine(CheckTree(point));
                    break;
                case Stage.TakeGlasses:
                    StartCoroutine(TakeGlasses(point));
                    break;
                case Stage.ReturnGlasses:
                    conversationPartner = raditFollower.transform;
                    Dialogue(new[]
                    {
                        "Aji: Ini kacamatamu, Dit. Jatuhnya di dekat akar pohon terakhir.",
                        "Radit: Iya, itu punyaku! Kupikir sudah terinjak orang. Makasih sudah nyari sampai ke ujung taman."
                    }, () => StartCoroutine(ReturnGlasses()), 42);
                    break;
                case Stage.InviteFatimah:
                    conversationPartner = fatimahFollower.transform;
                    Persuade(persuadeFatimah, "Aji", 46, () => Dialogue(new[]
                    {
                        "Fatimah: Aku ikut, Ji. Semalam aku bilang mau bantu, dan aku masih mau menepatinya.",
                        "Aji: Makasih, Fat. Radit juga ikut. Semalam dia cuma baca pesanmu karena belum siap cerita.",
                        "Fatimah: Nggak apa-apa. Aku cuma pengin Radit tahu ada yang mau dengerin.",
                        "Aji: Kalau nanti Bima atau Radit kesulitan cerita ke Bu Ratna, boleh bantu mulai dulu?",
                        "Fatimah: Boleh. Kita samperin Raka dulu, lalu kita masuk bareng-bareng."
                    }, () =>
                    {
                        fatimahFollower.Follow(aji.transform, FatimahPlace);
                        SetStage(Stage.ReturnToRaka);
                    }, 47));
                    break;
                case Stage.ReturnToRaka:
                    conversationPartner = rakaActor;
                    PlayCutscene(chapterClosing, () => StartCoroutine(GatherAtRaka()));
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
        }, () => SetStage(Stage.InviteBima), 10);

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
            }, () => ShowAction("Cari botol yang disembunyikan Memet di salah satu dari tiga tong biru", Stage.FindBottle), 27);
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

        // Aji steps up to the trunk himself, so the search always happens at the tree and not beside it.
        private IEnumerator WalkTo(Vector3 spot, float distance)
        {
            var body = aji.GetComponent<CharacterController>();
            var animator = aji.GetComponent<PlayerMovement>().MovementAnimator;
            int speed = Animator.StringToHash("Speed");
            const float pace = 1.6f;                     // ground speed of his walk clip
            float step = body.stepOffset;
            body.stepOffset = Mathf.Max(step, .5f);      // the flower bed has a .44 m kerb
            for (float time = 0f; time < 3f; time += Time.deltaTime)
            {
                Vector3 way = Vector3.ProjectOnPlane(spot - aji.transform.position, Vector3.up);
                if (way.magnitude <= distance) break;
                aji.transform.rotation = Quaternion.RotateTowards(aji.transform.rotation, Quaternion.LookRotation(way), 420f * Time.deltaTime);
                body.Move(Vector3.ClampMagnitude(way, pace * Time.deltaTime) + Vector3.down * (3f * Time.deltaTime));
                if (animator) animator.SetFloat(speed, 1f, .08f, Time.deltaTime);
                if (body.isGrounded) BullyingGame.NPC.SchoolFootPlant.Track(animator,
                    Vector3.ProjectOnPlane(body.velocity, Vector3.up).magnitude);
                yield return null;
            }
            for (float time = 0f; time < .18f && animator; time += Time.deltaTime)
            {
                animator.SetFloat(speed, 0f, .05f, Time.deltaTime);
                yield return null;
            }
            if (animator) animator.SetFloat(speed, 0f);
            body.stepOffset = step;
        }

        private IEnumerator TakeGlasses(Point point)
        {
            SetModal(GameState.Cinematic);
            Transform prop = glassesVisual.transform;
            presentation.WatchGround(aji.transform, prop.position);
            yield return WalkTo(prop.position, .6f);
            bottleSearch.Stoop(1f);
            yield return new WaitForSeconds(.4f);
            yield return glassesGrip.PickUp();
            bottleSearch.Stoop(0f);
            yield return new WaitForSeconds(.7f);
            presentation.End();
            SetStage(Stage.ReturnGlasses);
            view.ShowCompanionGuidance("Aji", "Ketemu! Aku kembalikan ke Radit.");
        }

        private IEnumerator ReturnGlasses()
        {
            SetModal(GameState.Cinematic);
            presentation.Begin(raditFollower.transform);
            presentation.HoldShot();
            yield return glassesGrip.HandOver(1.15f, makeRoom: true);
            yield return new WaitForSeconds(.35f);
            presentation.End();
            LiftRaditsHead();
            Dialogue(new[]
            {
                "Radit: Nah, sekarang kelihatan jelas lagi. Aku ikut kalian.",
                "Radit: Kita ajak Fatimah juga, ya. Semalam dia sempat nanya kabarku."
            }, () =>
            {
                raditFollower.Follow(aji.transform, RaditPlace);
                SetStage(Stage.InviteFatimah);
            }, 44);
        }

        // He looked down only while he could not see. The cut to the next dialogue hides the change of idle.
        private void LiftRaditsHead()
        {
            var animator = raditFollower.GetComponentInChildren<Animator>();
            if (raditCalmIdle == null || animator == null || animator.runtimeAnimatorController == null) return;
            var calm = new AnimatorOverrideController(animator.runtimeAnimatorController);
            calm["Idle"] = raditCalmIdle;
            animator.runtimeAnimatorController = calm;
        }

        // Everyone stands around Raka, so he answers the friends he hurt and not only Aji.
        private IEnumerator GatherAtRaka()
        {
            SetModal(GameState.Cinematic);
            yield return cutsceneTransition.Close();
            Vector3 center = rakaActor.position;
            Vector3 Around(float angle, float radius) => center + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * radius;
            var body = aji.GetComponent<CharacterController>();
            body.enabled = false;
            aji.transform.position = Around(gatherAngles.x, 1.55f) + Vector3.up * .05f;
            aji.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(center - aji.transform.position, Vector3.up));
            body.enabled = true;
            bimaFollower.StandAt(Around(gatherAngles.y, 1.8f), center);
            raditFollower.StandAt(Around(gatherAngles.z, 1.8f), center);
            fatimahFollower.StandAt(Around(gatherAngles.w, 1.8f), center);
            Physics.SyncTransforms();
            Dialogue(new[]
            {
                "Raka: Kalian beneran datang semua… Jujur, tadi aku sempat mau pergi. Aku takut kalian nggak mau ketemu aku.",
                "Raka: Bim, Dit, maafin aku. Aku ikut ketawa waktu kalian diejek, padahal aku tahu itu salah.",
                "Bima: Waktu itu aku sedih banget, Rak. Tapi makasih sudah mau ngaku.",
                "Radit: Aku masih butuh waktu. Tapi aku lega kamu nggak diam lagi.",
                "Fatimah: Yang penting sekarang kita ceritakan yang sebenarnya, bareng-bareng.",
                "Raka: Iya. Aku bakal cerita semuanya ke Bu Ratna, termasuk kesalahanku sendiri.",
                "Aji: Yuk, kita temui Bu Ratna. Nggak ada yang harus cerita sendirian."
            }, Finish, 52);
            presentation.Gathered = true;
            yield return null;
            yield return cutsceneTransition.Reveal();
        }

        private IEnumerator CheckTree(Point point)
        {
            SetModal(GameState.Cinematic);
            presentation.WatchGround(aji.transform, point.transform.position);
            yield return WalkTo(point.transform.position, .55f);
            yield return bottleSearch.Inspect(point.transform);
            presentation.End();
            treesChecked++;
            if (treesChecked == trees.Length)
            {
                SetStage(Stage.TakeGlasses);
                view.ShowCompanionGuidance("Aji", "Itu kacamata Radit, di dekat akar!");
                yield break;
            }
            SetStage(Stage.SearchTrees);
            view.ShowCompanionGuidance("Aji", treesChecked == 1 ? "Di sini belum ada. Coba pohon berikutnya." : "Masih kosong. Periksa pohon terakhir.");
        }

        // These heads are large: anyone closer than this has their hair in the other's face. The camera cut hides the step.
        private void KeepTalkingDistance()
        {
            const float distance = 1.2f;
            Vector3 away = Vector3.ProjectOnPlane(aji.transform.position - conversationPartner.position, Vector3.up);
            if (away.magnitude >= distance || away.sqrMagnitude < .0001f) return;
            aji.GetComponent<CharacterController>().Move(away.normalized * (distance - away.magnitude));
        }

        // Recordings are numbered in story order: Resources/Voice/Level03PartTwo/NN-Speaker.
        private void Dialogue(string[] lines, Action finished, int firstRecording = 0)
        {
            SetModal(GameState.Dialogue);
            KeepTalkingDistance();
            presentation.Begin(conversationPartner);
            var pages = Array.ConvertAll(lines, line =>
            {
                int separator = line.IndexOf(':');
                return new DialogueLine { speakerName = line.Substring(0, separator), text = line.Substring(separator + 1).Trim() };
            });
            int recording = firstRecording;
            view.ShowDialogueLines(pages, line =>
            {
                presentation.Speak(line.speakerName);
                if (firstRecording > 0) voice.Play($"Level03PartTwo/{recording++:00}-{line.speakerName}");
            }, () =>
            {
                voice.Stop();
                presentation.End();
                finished();
            });
        }

        private void Persuade(WordCardData data, string speaker, int recording, Action completed)
        {
            SetModal(GameState.Quest);
            view.ShowWordQuestIntro(data.Title, () =>
            {
                bool opened = questKata.OpenPuzzle(data, () =>
                    Dialogue(new[] { speaker + ": " + string.Join(" ", Array.ConvertAll(data.Answer, data.TextFor)) }, completed, recording),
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
            glassesVisual.SetActive(stage >= Stage.TakeGlasses);
            GameStateManager.Instance?.SetState(GameState.Playing);
            aji.SetCursorLock(true);
            RefreshHud();
            if (stage > Stage.MeetRaka)
                Campaign.CampaignCheckpoint.SaveChapterThreePartTwo(stage.ToString(),
                    stage == Stage.FindBottle ? binsChecked : stage == Stage.SearchTrees ? treesChecked : 0,
                    aji.transform.position);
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
                Stage.SearchTrees => ($"Cari kacamata Radit • Pohon {treesChecked + 1} ({treesChecked + 1}/{trees.Length})", trees[treesChecked].transform),
                Stage.TakeGlasses => ("Ambil kacamata Radit di dekat akar", glassesPoint.transform),
                Stage.ReturnGlasses => ("Kembalikan kacamata ke Radit", radit.transform),
                Stage.InviteFatimah => ("Ajak Fatimah ikut", fatimah.transform),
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
            // Saved before the summary, so closing the game there keeps the progress. The button retries a failed save.
            bool saved = Campaign.CampaignCheckpoint.AcceptChapterThree();
            Campaign.ChapterClosingTransition.PlaySummary(3, choice =>
            {
                if (!saved && !Campaign.CampaignCheckpoint.AcceptChapterThree()) return false;
                saved = true;
                return choice switch
                {
                    ChapterChoice.Menu => ChapterSceneFlow.Load("01_MainMenu"),
                    // Replay this half only. Chapter 4 stays unlocked.
                    ChapterChoice.Replay => Campaign.CampaignCheckpoint.BeginChapter(3) &&
                        Campaign.CampaignCheckpoint.AcceptChapterThreePartOne() && ChapterSceneFlow.Load(SceneName),
                    _ => ChapterSceneFlow.ContinueOrStart(Level04SchoolDirector.SceneName)
                };
            }, part: 2);
        }
    }
}
