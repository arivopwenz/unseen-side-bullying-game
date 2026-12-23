using System.Collections;
using UnityEngine;
using Unity.Cinemachine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace BullyingGame.LevelOne
{
    public partial class LevelOneDayTwoFlow
    {
        [SerializeField] AudioClip librarySearchMusic;
        [SerializeField] Transform[] libraryPatrolRoute;
        [SerializeField] AnimationClip libraryQuestionGesture;
        CinemachineCamera shelfCamera;
        LibraryPatrol patrol;
        LibraryGlassesGrip.Arm searchArm;
        int hidingSlot, suspicion, stops, lastReply;
        bool inspecting;
        float hold, hintUntil;
        string hint;
        internal bool Patrolling => patrol != null;
        internal AudioClip LibraryMusic => librarySearchMusic;
        internal int Suspicion => suspicion;
        internal int CheckedShelves => inspectedLibrarySites;
        internal int SuggestedShelf => System.Array.IndexOf(searchPoints, LibraryTarget);
        internal float SearchFraction => hold / 2f;
        internal bool GuardAlert => patrol != null && patrol.Alert;
        internal float Detection => patrol?.Awareness ?? 0;
        internal string SearchHint => GuardAlert ? patrol.Following ? "Memet mengikuti Aji" : "Berlindung di balik rak!"
            : Time.time < hintUntil ? hint : "Berjalan pelan di dekat rak";

        void SetupLibrarySearch(LevelOneSaveData progress)
        {
            if (foundGlassesIndex < 0 || foundGlassesIndex >= searchPoints.Length ||
                (inspectedLibrarySites & (1 << foundGlassesIndex)) == 0)
                foundGlassesIndex = -1;
            suspicion = Mathf.Clamp(progress.librarySuspicion, 0, 99);
            stops = Mathf.Max(0, progress.libraryStops);
            lastReply = progress.libraryReply;
            hidingSlot = progress.libraryHideSlot;
            // Older checkpoints have an inspection mask but no assigned hiding place.
            // Preserve their original pickup if the encounter already started.
            if (hidingSlot < 1 || hidingSlot > searchPoints.Length ||
                (foundGlassesIndex < 0 && (inspectedLibrarySites & (1 << (hidingSlot - 1))) != 0))
            {
                if (foundGlassesIndex >= 0) hidingSlot = 2;
                else
                {
                    int candidates = 0;
                    for (int i = 0; i < searchPoints.Length; i++)
                        if ((inspectedLibrarySites & (1 << i)) == 0 && Random.Range(0, ++candidates) == 0)
                            hidingSlot = i + 1;
                }
            }
            if (hidingSlot == 0)
            {
                inspectedLibrarySites = 0;
                hidingSlot = Random.Range(1, 5);
            }
            if (libraryShelfGlasses)
            {
                Vector3 shelf = searchPoints[hidingSlot - 1].position;
                libraryShelfGlasses.position = new Vector3(shelf.x, libraryShelfGlasses.position.y, shelf.z - .86f);
                libraryShelfGlasses.gameObject.SetActive(foundGlassesIndex >= 0 || holdingGlasses || permissionGranted);
            }
        }

        void StartLibraryPatrol()
        {
            bool authored = libraryPatrolRoute?.Length >= 2;
            Vector3[] route = new Vector3[authored ? libraryPatrolRoute.Length : searchPoints.Length];
            for (int i = 0; i < route.Length; i++)
                route[i] = authored && libraryPatrolRoute[i]
                    ? libraryPatrolRoute[i].position : (searchPoints[i % searchPoints.Length] ?? NearestShelf()).position;
            patrol = new LibraryPatrol(libraryMemet, director.Player.transform, route, LibraryNavMesh);
            searchArm = LibraryGlassesGrip.Arm.Find(director.Player.transform);
            LibraryTarget = NearestShelf();
            if (director.Progress.libraryHideSlot != hidingSlot && !director.Progress.librarySeatIntroPending)
                director.Save();
        }

        Transform NearestShelf()
        {
            Transform best = null;
            float bestDistance = float.PositiveInfinity;
            Vector3 from = director.Player.transform.position;
            foreach (var point in searchPoints)
            {
                if (!point) continue;
                float d = (from - point.position).sqrMagnitude;
                if (d >= bestDistance) continue;
                best = point;
                bestDistance = d;
            }
            return best;
        }

        bool InSearchRange()
        {
            if (!LibraryTarget) return false;
            var delta = director.Player.transform.position - LibraryTarget.position;
            return delta.sqrMagnitude <= 1.4f * 1.4f && delta.z > -.56f;
        }

        void TickLibrarySearch()
        {
            if (director.IsModal || Time.timeScale == 0)
            {
                CancelInspection();
                return;
            }
            var player = director.Player.transform;
            LibraryTarget = NearestShelf();
            if (inspecting && (!director.HoldingInteract || !InSearchRange())) CancelInspection();
            if (patrol.Tick(Time.deltaTime, suspicion, inspecting))
            {
                CancelInspection();
                director.OpenLibraryModal();
                StartCoroutine(StoppedByMemet());
                return;
            }
            if (!inspecting) return;
            if (hold == 0) FrameShelf(LibraryTarget);
            var towards = LibraryTarget.position - Vector3.forward * .86f - player.position;
            towards.y = 0;
            if (towards.sqrMagnitude > .001f)
                player.rotation = Quaternion.RotateTowards(player.rotation, Quaternion.LookRotation(towards), Time.deltaTime * 300f);
            hold += Time.deltaTime;
            if (hold < 2f) return;
            hold = 0;
            inspecting = false;
            int site = System.Array.IndexOf(searchPoints, LibraryTarget);
            inspectedLibrarySites |= 1 << site;
            searchPoints[site] = null;
            if (site + 1 != hidingSlot)
            {
                HideShelfCamera();
                hint = site switch
                {
                    0 => "Cuma ada buku cerita di sini.",
                    1 => "Rak ini berisi kamus.",
                    2 => "Ini tumpukan majalah.",
                    _ => "Di sini cuma ada buku pelajaran."
                };
                hintUntil = Time.time + 3f;
                LibraryTarget = NearestShelf();
                director.Save();
                return;
            }
            foundGlassesIndex = site;
            glassesLocation = LibraryTarget;
            glasses.SetActive(true);
            patrol.Stop();
            patrol = null;
            director.OpenLibraryModal();
            director.Save();
            if (libraryEncounterPoint == null) { StartCoroutine(BeginLibraryEncounter()); return; }
            awaitingLibraryEncounter = true;
            LibraryTarget = libraryEncounterPoint;
            director.LibraryView.ShowLines(new[] {
                "Aji: Itu kacamata Radit!",
                "Memet: Apa sih, Ji? Ikut campur mulu!",
                "Aji: Aku harus bicara sama Memet. Radit butuh kacamatanya."
            }, director.CloseLibraryModal);
        }

        void CancelInspection()
        {
            if (!inspecting) return;
            inspecting = false;
            hold = 0;
            HideShelfCamera();
        }

        // Aim along the narrow aisle instead of letting the orbit camera pull into Aji's head.
        void FrameShelf(Transform site)
        {
            if (!site) return;
            if (!shelfCamera)
            {
                var rig = new GameObject("Perpustakaan - periksa rak");
                rig.transform.SetParent(transform, false);
                shelfCamera = rig.AddComponent<CinemachineCamera>();
                var lens = shelfCamera.Lens;
                lens.FieldOfView = 52f;
                shelfCamera.Lens = lens;
            }
            Vector3 shelf = site.position;
            Vector3 aji = director.Player.transform.position;
            float side = aji.x > shelf.x ? -1f : 1f;
            var focus = Vector3.Lerp(aji, shelf, .5f) + Vector3.up * 1.34f - Vector3.forward * .32f;
            var eye = shelf + new Vector3(side * 2.15f, 1.83f, 1.45f);
            shelfCamera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(focus - eye));
            shelfCamera.PreviousStateIsValid = false;
            shelfCamera.Priority = 35;
        }

        void HideShelfCamera()
        {
            if (shelfCamera) shelfCamera.Priority = -1000;
        }

        void ReachForShelf()
        {
            if (!inspecting || !searchArm.Valid || !LibraryTarget) return;
            var player = director.Player.transform;
            float reach = Mathf.SmoothStep(0, 1, Mathf.Min(hold, 2f - hold) * 3f);
            var point = searchArm.Upper.position + player.forward * .38f +
                Vector3.up * (.08f + Mathf.Sin(hold * 4.5f) * .1f);
            searchArm.Reach(player, Vector3.Lerp(searchArm.Hand.position, point, reach));
        }

        IEnumerator StoppedByMemet()
        {
            var player = director.Player.transform;
            patrol.Approach();
            float settled = 0;
            for (float t = 0; t < 2.6f; t += Time.deltaTime)
            {
                Vector3 to = Vector3.ProjectOnPlane(libraryMemet.position - player.position, Vector3.up);
                if (to.sqrMagnitude > .001f)
                    player.rotation = Quaternion.RotateTowards(player.rotation, Quaternion.LookRotation(to), 270f * Time.deltaTime);
                if (patrol.FacePlayer(Time.deltaTime)) settled += Time.deltaTime;
                if (settled > .42f) break;
                yield return null;
            }
            patrol.Idle();
            BeginShot(libraryMemet);
            if (libraryQuestionGesture) StartCoroutine(QuestionGesture());
            yield return new WaitForSeconds(.38f);
            AskAboutSearch();
        }

        IEnumerator QuestionGesture()
        {
            var animator = libraryMemet.GetComponent<Animator>();
            var graph = PlayableGraph.Create("Memet - bertanya");
            try
            {
                var output = AnimationPlayableOutput.Create(graph, "Pertanyaan", animator);
                var idle = AnimatorControllerPlayable.Create(graph, animator.runtimeAnimatorController);
                idle.SetBool("Grounded", true);
                var talk = AnimationClipPlayable.Create(graph, libraryQuestionGesture);
                var mix = AnimationMixerPlayable.Create(graph, 2);
                graph.Connect(idle, 0, mix, 0);
                graph.Connect(talk, 0, mix, 1);
                output.SetSourcePlayable(mix);
                graph.Play();
                float duration = libraryQuestionGesture.length;
                while (director.IsModal && talk.GetTime() < duration)
                {
                    float t = (float)talk.GetTime();
                    float weight = Mathf.SmoothStep(0, 1, Mathf.Min(t, duration - t) / .25f);
                    mix.SetInputWeight(0, 1 - weight);
                    mix.SetInputWeight(1, weight);
                    yield return null;
                }
            }
            finally
            {
                if (graph.IsValid()) graph.Destroy();
            }
        }

        void AskAboutSearch()
        {
            // Index zero is the calm, consistent reply before shuffling.
            string question;
            string[] answers;
            int topic;
            int? passingReply = 2;
            if (stops == 0)
            {
                passingReply = 1;
                topic = 1;
                question = "Ji, dari tadi kamu mondar-mandir. Cari apa?";
                answers = new[] { "Aku cari bahan tugas, Met.", "Aku cuma lewat.", "Kamu ngapain di sini?", "Aku mengawasi kamu." };
            }
            else if (lastReply == 1)
            {
                topic = 2;
                question = "Katanya cari bahan tugas. Kok masih di sini?";
                answers = new[] { "Aku masih cek beberapa rak.", "Aku nggak cari buku.", "Aku tadi cuma lewat.", "Urus saja tugasmu!" };
            }
            else if (lastReply == 3)
            {
                passingReply = null;
                topic = 2;
                question = "Katanya cuma lewat. Kenapa balik lagi?";
                answers = new[] { "Sebenarnya aku mau bantu Radit.", "Aku salah jalan lagi.", "Siapa yang balik?", "Kamu ikuti aku, ya?" };
            }
            else if (lastReply == 2)
            {
                topic = 1;
                question = "Kamu sama Radit lagi ngapain, Ji?";
                answers = new[] { "Kami lagi cari bahan tugas.", "Aku nggak kenal dia.", "Aku cuma lewat.", "Kami mau mengadukanmu!" };
            }
            else
            {
                topic = 2;
                question = "Kamu dari tadi lihat ke rak itu. Ada apa?";
                answers = new[] { "Aku mau bantu Radit belajar.", "Aku nggak lihat apa-apa.", "Aku cuma lewat.", "Minggir dulu, Met!" };
            }
            int[] order = { 0, 1, 2, 3 };
            for (int i = 3; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (order[i], order[j]) = (order[j], order[i]);
            }
            var cards = new string[4];
            for (int i = 0; i < 4; i++) cards[i] = answers[order[i]];
            director.LibraryView.ShowDirectionalChoices("Memet: " + question, cards, -1, librarySearchReplySeconds, librarySearchReplySeconds,
                (choice, _) =>
                {
                    int reply = choice < 0 ? -1 : order[choice];
                    int change = reply switch { 0 => -25, 1 => 25, 2 => 35, _ => 50 };
                    int before = suspicion;
                    suspicion = Mathf.Clamp(suspicion + change, 0, 100);
                    lastReply = reply == 0 ? topic : reply == passingReply ? 3 : 0;
                    stops++;
                    string line = reply switch
                    {
                        0 => "Memet: Oh, ya sudah. Lanjut saja.",
                        1 => "Memet: Masa? Dari tadi kamu di sini.",
                        2 => "Memet: Jawabanmu aneh, Ji.",
                        -1 => "Memet: Kok diam? Kamu sembunyikan sesuatu?",
                        _ => "Memet: Kenapa jadi marah? Aku awasi kamu."
                    };
                    bool caught = suspicion >= 100;
                    if (caught)
                    {
                        line = "Memet: Kamu cari kacamata Radit, kan? Aku tahu! Kembali ke meja dulu, Ji.";
                    }
                    else director.Save();
                    director.LibraryView.ShowLines(new[] { line }, () =>
                    {
                        if (caught)
                        {
                            EndShot();
                            suspicion = stops = lastReply = 0;
                            librarySeating?.ReturnToSearchStart(director.Player.transform);
                            patrol.Reset();
                            director.Save();
                        }
                        else patrol.Resume(suspicion > 60);
                        hint = caught ? "Coba lagi. Rak yang dicek tetap ditandai." :
                            suspicion > before ? $"Kecurigaan naik menjadi {suspicion}%" : "Memet percaya. Lanjutkan pencarian.";
                        hintUntil = Time.time + 3.5f;
                        director.CloseLibraryModal();
                    });
                });
        }
    }
}
