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

        public Transform Raka => raka.transform;
        public Transform Door => officeDoor;

        internal void StageForEscort()
        {
            StopRaka();
            if (escortStart != null)
                raka.transform.SetPositionAndRotation(escortStart.position, escortStart.rotation);
        }

        public IEnumerator ApproachMemet()
        {
            if (!raka.enabled) raka.enabled = true;
            if (!raka.isOnNavMesh && NavMesh.SamplePosition(raka.transform.position, out var ground, 2f, NavMesh.AllAreas))
                raka.Warp(ground.position);
            if (!raka.isOnNavMesh) yield break;
            raka.isStopped = false;
            raka.SetDestination(meetingPoint.position);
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
            float pace = raka.speed;
            if (raka.isOnNavMesh) raka.SetDestination(officeDoor.position);
            var conversation = StartCoroutine(WalkConversation());
            bool atDoor = false;
            while (!atDoor)
            {
                bool playing = GameStateManager.Instance?.CurrentState == GameState.Playing;
                if (playing)
                {
                    atDoor = Vector3.Distance(memet.position, officeDoor.position) < 1.8f;
                    if (Time.time >= nextProgressCheck)
                    {
                        nextProgressCheck = Time.time + .45f;
                        bestRemaining = Mathf.Min(bestRemaining, RemainingDistance(path));
                        farthestWalked = routeDistance - bestRemaining;
                    }
                }
                if (raka.isOnNavMesh)
                {
                    float gap = Vector3.Distance(raka.transform.position, memet.position);
                    float desired = pace * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.15f, 5.2f, gap)));
                    raka.speed = Mathf.MoveTowards(raka.speed, desired, Time.deltaTime * 2.4f);
                    raka.isStopped = !playing || atDoor;
                }
                AnimateRaka(raka.isOnNavMesh && !raka.isStopped ? raka.velocity.magnitude : 0f);
                yield return null;
            }
            StopRaka();
            yield return conversation;
            yield return new WaitUntil(() => Vector3.Distance(memet.position, officeDoor.position) < 1.8f &&
                GameStateManager.Instance?.CurrentState == GameState.Playing);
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
            yield return new WaitUntil(() => farthestWalked > 1.2f || Vector3.Distance(memet.position, officeDoor.position) < 2f);
            yield return Line("Memet", "Rak, aku dipanggil kenapa? Bukannya sekarang masih istirahat?", 3.5f);
            yield return Line("Raka", "Kayaknya soal piket. Bu Guru mau tanya siapa yang terakhir keluar kelas.", 4.4f);
            yield return Line("Memet", "Dulu di taman kantin kamu pernah bilang mau pinjam bola lima menit. Kita malah main sampai lampunya dinyalain.", 5.8f);
            yield return Line("Raka", "Waktu sandalku putus, anak-anak lain sudah pulang. Kamu balik nyari aku dan nunggu sampai aku dijemput.", 5.8f);
            yield return Line("Memet", "Aku ingat kamu duduk di pinggir taman. Kamu pura-pura sibuk ngiket tali sandal supaya aku nggak lihat kamu nangis.", 6.2f);
            yield return Line("Raka", "Kamu duduk di sebelahku sampai aku siap cerita. Hari ini aku juga pengin kamu dengar dulu, Met.", 5.3f);
            yield return Line("Memet", "Dengar apa? Kalau cuma soal piket, kenapa kamu dari tadi jalan duluan?", 4.4f);
            yield return new WaitUntil(() => farthestWalked >= routeDistance * .45f || Vector3.Distance(memet.position, officeDoor.position) < 2f);
            yield return Line("Memet", "Dia belum sekali pun lihat mataku. Waktu kami kecil, aku selalu tahu kalau dia lagi nyimpen sesuatu.", 5.7f);
            yield return Line("Memet", "Apa mereka lihat foto yang kukirim? Semalam bunyi notifikasinya bikin aku pengin lihat lagi. Sekarang aku malah takut HP-ku bunyi.", 6.3f);
            yield return Line("Memet", "Aku pengin tanya apa dia masih ada di pihakku. Tapi tadi aku lihat dia sendiri susah ngomong.", 5.2f);
        }

        private IEnumerator Line(string speaker, string text, float duration)
        {
            view.ShowCompanionGuidance(speaker, text, duration + .15f);
            float elapsed = 0f;
            while (elapsed < duration)
            {
                if (GameStateManager.Instance?.CurrentState == GameState.Playing) elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        private void AnimateRaka(float speed)
        {
            if (speed <= .05f)
                rakaAnimator.SetFloat(Speed, 0f);
            else
                rakaAnimator.SetFloat(Speed, speed, .14f, Time.deltaTime);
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
