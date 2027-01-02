using System;
using System.Collections;
using BullyingGame.Core;
using BullyingGame.LevelOne;
using UnityEngine;
using UnityEngine.AI;

namespace BullyingGame.Events
{
    public sealed class Level04CorridorWalk : MonoBehaviour
    {
        [SerializeField] private LevelOneView view;
        [SerializeField] private NavMeshAgent raka;
        [SerializeField] private Animator rakaAnimator;
        [SerializeField] private Transform memet, meetingPoint, officeDoor, escortStart;
        private static readonly int Speed = Animator.StringToHash("Speed");
        private float farthestWalked, bestRemaining, routeDistance;
        private float nextProgressCheck;
        private AudioSource voice;
        private bool atDoor, talking;
        private const int InnerVoiceLine = 8, DoorLine = 11;
        // Length of lines 8 to 10. At the player's own pace, this is when they must start to end near the door.
        private const float InnerVoiceSeconds = 24f;
        private float walkSeconds;
        private bool NearOffice => atDoor || (farthestWalked > 3f &&
            (routeDistance - farthestWalked) * walkSeconds < InnerVoiceSeconds * farthestWalked);

        private void Awake()
        {
            voice = gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.spatialBlend = 0f;
        }

        private void OnDisable()
        {
            if (voice != null) voice.Stop();
        }

        public Transform Raka => raka.transform;

        internal void StageForEscort()
        {
            StopRaka();
            raka.enabled = false;
            if (escortStart != null)
                raka.transform.SetPositionAndRotation(escortStart.position, escortStart.rotation);
        }

        private bool StartRoute(Transform target)
        {
            if (!raka.enabled || !raka.isOnNavMesh)
            {
                if (!NavMesh.SamplePosition(Raka.position, out var ground, 2f, raka.areaMask)) return false;
                raka.enabled = false;
                Raka.position = ground.position;
                raka.enabled = true;
                if (!raka.isOnNavMesh) return false;
            }
            var route = new NavMeshPath();
            if (!raka.CalculatePath(target.position, route) || route.status != NavMeshPathStatus.PathComplete)
                return false;
            raka.isStopped = false;
            return raka.SetPath(route);
        }

        public IEnumerator ApproachMemet()
        {
            if (!StartRoute(meetingPoint)) yield break;
            float waitUntil = Time.unscaledTime + 8f;
            while (Time.unscaledTime < waitUntil &&
                (raka.pathPending || Vector3.Distance(raka.transform.position, meetingPoint.position) > .48f))
            {
                AnimateRaka(raka.velocity.magnitude);
                yield return null;
            }
            StopRaka();
        }

        public void Begin(Action arrived) => StartCoroutine(Escort(arrived));

        private IEnumerator Escort(Action arrived)
        {
            var path = new NavMeshPath();
            routeDistance = RemainingDistance(path);
            bestRemaining = routeDistance;
            float originalSpeed = raka.speed;
            // The 110 m walk has about 68 seconds of voiced conversation, including pauses.
            float pace = Mathf.Min(originalSpeed, 1.55f);
            raka.speed = pace;
            bool guiding = StartRoute(officeDoor);
            view.ShowStoryObjective(guiding ? "Ikuti Raka ke ruang BK" : "Pergi ke pintu ruang BK",
                guiding ? Raka : officeDoor);
            atDoor = false;
            talking = true;
            var conversation = StartCoroutine(WalkConversation());
            while (!atDoor)
            {
                bool playing = GameStateManager.Instance?.CurrentState == GameState.Playing;
                if (playing)
                {
                    walkSeconds += Time.deltaTime;
                    atDoor = Vector3.Distance(memet.position, officeDoor.position) < 1.8f;
                    if (Time.time >= nextProgressCheck)
                    {
                        nextProgressCheck = Time.time + .45f;
                        bestRemaining = Mathf.Min(bestRemaining, RemainingDistance(path));
                        farthestWalked = routeDistance - bestRemaining;
                    }
                }
                if (guiding && raka.isOnNavMesh)
                {
                    // Use the next corner, since the two paths can have different lengths near pillars.
                    Vector3 offset = Vector3.ProjectOnPlane(memet.position - Raka.position, Vector3.up);
                    Vector3 heading = Vector3.ProjectOnPlane(raka.steeringTarget - Raka.position, Vector3.up);
                    float lead = Vector3.Dot(offset, heading.normalized);
                    float desired = lead > .5f ? pace + Mathf.Min(lead * .5f, 3f)
                        : pace * (1f - Mathf.InverseLerp(2.15f, 4.5f, offset.magnitude));
                    raka.speed = Mathf.MoveTowards(raka.speed, desired, Time.deltaTime * 2.4f);
                }
                UpdateWalkAnimation();
                yield return null;
            }
            // Memet can sprint past Raka. Let Raka finish his route during the door prompt.
            if (guiding) raka.speed = Mathf.Max(originalSpeed, 4f);
            if (talking) view.ShowStoryObjective("Berhenti sebentar di depan pintu ruang BK", officeDoor);
            yield return conversation;
            yield return Line(DoorLine, "Memet", "Kalau aku masuk, mereka bakal tanya soal foto itu. Rak... tungguin aku, ya.", 3.6f);
            view.HideGuidanceToast();
            string lastPrompt = null;
            while (true)
            {
                UpdateWalkAnimation();
                if (GameStateManager.Instance?.CurrentState == GameState.Playing)
                {
                    bool near = Vector3.Distance(memet.position, officeDoor.position) < 1.8f;
                    string prompt = near ? $"[{StoryInput.InteractKey}] Ketuk pintu ruang BK" : "Kembali ke pintu ruang BK";
                    if (prompt != lastPrompt)
                    {
                        lastPrompt = prompt;
                        view.ShowStoryObjective(prompt, officeDoor);
                    }
                    else if (near && StoryInput.InteractPressed) break;
                }
                yield return null;
            }
            StopRaka();
            raka.speed = originalSpeed;
            arrived();
        }

        private float RemainingDistance(NavMeshPath path)
        {
            if (!NavMesh.CalculatePath(memet.position, officeDoor.position, NavMesh.AllAreas, path) ||
                path.status != NavMeshPathStatus.PathComplete)
                return Vector3.Distance(memet.position, officeDoor.position);
            float distance = 0f;
            var corners = path.corners;
            for (int i = 1; i < corners.Length; i++) distance += Vector3.Distance(corners[i - 1], corners[i]);
            return distance;
        }

        private IEnumerator WalkConversation()
        {
            yield return new WaitUntil(() => atDoor || farthestWalked > 1.2f);
            yield return Line(1, "Memet", "Rak, aku dipanggil kenapa? Bukannya sekarang masih istirahat?", 3.5f);
            yield return Line(2, "Raka", "Kayaknya soal piket. Bu Ratna mau tanya siapa yang terakhir keluar kelas.", 4.4f);
            yield return Line(3, "Memet", "Dulu di taman kantin kamu pernah bilang mau pinjam bola lima menit. Kita malah main sampai lampunya dinyalain.", 5.8f);
            yield return Line(4, "Raka", "Waktu sandalku putus, anak-anak lain sudah pulang. Kamu balik nyari aku dan nunggu sampai aku dijemput.", 5.8f);
            yield return Line(5, "Memet", "Aku ingat kamu duduk di pinggir taman. Kamu pura-pura sibuk ngiket tali sandal supaya aku nggak lihat kamu nangis.", 6.2f);
            yield return Line(6, "Raka", "Kamu duduk di sebelahku sampai aku siap cerita. Hari ini aku juga pengin kamu dengar dulu, Met.", 5.3f);
            yield return Line(7, "Memet", "Dengar apa? Kalau cuma soal piket, kenapa kamu dari tadi jalan duluan?", 4.4f);
            yield return new WaitUntil(() => NearOffice || farthestWalked >= routeDistance * .45f);
            yield return Line(8, "Memet", "Dia belum sekali pun lihat mataku. Waktu kami kecil, aku selalu tahu kalau dia lagi nyimpen sesuatu.", 5.7f);
            yield return Line(9, "Memet", "Apa mereka lihat foto yang kukirim? Semalam bunyi notifikasinya bikin aku pengin lihat lagi. Sekarang aku malah takut HP-ku bunyi.", 6.3f);
            yield return Line(10, "Memet", "Aku pengin tanya apa dia masih ada di pihakku. Tapi tadi aku lihat dia sendiri susah ngomong.", 5.2f);
            talking = false;
        }

        private IEnumerator Line(int number, string speaker, string text, float duration)
        {
            // A hurried player misses the rest of the small talk, never what Memet is thinking.
            if (number < InnerVoiceLine && NearOffice) yield break;
            voice.Stop();
            voice.clip = Resources.Load<AudioClip>($"Voice/Level04Corridor/{number:00}-{speaker}");
            if (voice.clip != null)
            {
                duration = voice.clip.length + .25f;
                voice.volume = speaker == "Raka" ? .68f : 1f;
                voice.Play();
            }
            view.ShowCompanionGuidance(speaker, text, duration + .15f);
            float elapsed = 0f;
            bool paused = false;
            while (elapsed < duration)
            {
                if (atDoor) UpdateWalkAnimation();
                bool shouldPause = GameStateManager.Instance?.CurrentState != GameState.Playing;
                if (paused != shouldPause)
                {
                    paused = shouldPause;
                    if (paused) voice.Pause();
                    else voice.UnPause();
                }
                if (!paused) elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
            voice.Stop();
        }

        private void UpdateWalkAnimation()
        {
            if (!raka.isOnNavMesh) return;
            raka.isStopped = GameStateManager.Instance?.CurrentState != GameState.Playing;
            AnimateRaka(raka.isStopped ? 0f : raka.velocity.magnitude);
        }

        private void AnimateRaka(float speed)
        {
            if (speed <= .05f)
                rakaAnimator.SetFloat(Speed, 0f);
            else
                rakaAnimator.SetFloat(Speed, speed, .14f, Time.deltaTime);
            BullyingGame.NPC.SchoolFootPlant.Track(rakaAnimator, speed);
        }

        private void StopRaka()
        {
            if (raka.isOnNavMesh)
            {
                raka.isStopped = true;
                raka.ResetPath();
            }
            AnimateRaka(0f);
        }
    }
}
