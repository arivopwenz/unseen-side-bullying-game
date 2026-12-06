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
        [SerializeField] private Animator rakaAnimator, nando, sahrul, vivi, laura;
        [SerializeField] private Transform memet, meetingPoint, classDoor, officeDoor;
        private static readonly int Speed = Animator.StringToHash("Speed");
        private static readonly int Talking = Animator.StringToHash("Base Layer.Talking");
        private static readonly int Shock = Animator.StringToHash("Base Layer.Shock");
        private float farthestWalked, bestRemaining, routeDistance;
        private float nextProgressCheck;
        private bool reacted;

        public Transform Raka => raka.transform;
        public Transform Door => officeDoor;
        public Transform ClassDoor => classDoor;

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
            nando.CrossFadeInFixedTime(Talking, .18f);
            sahrul.CrossFadeInFixedTime(Talking, .18f, 0, .7f);
            var path = new NavMeshPath();
            routeDistance = RemainingDistance(path);
            bestRemaining = routeDistance;
            if (raka.isOnNavMesh) raka.SetDestination(classDoor.position);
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
                    ReactAtClass();
                }
                if (raka.isOnNavMesh)
                {
                    bool waitForMemet = Vector3.Distance(raka.transform.position, memet.position) > 4.1f;
                    raka.isStopped = !playing || waitForMemet || atDoor;
                    AnimateRaka(raka.isStopped ? 0f : raka.velocity.magnitude);
                }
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

        private void ReactAtClass()
        {
            if (reacted || Vector3.Distance(memet.position, classDoor.position) > 3.1f) return;
            reacted = true;
            if (raka.isOnNavMesh) raka.SetDestination(officeDoor.position);
            view.ShowStoryObjective("Ikuti Raka ke ruang BK", officeDoor);
            foreach (var actor in new[] { vivi, laura })
                actor.CrossFadeInFixedTime(Shock, .14f, 0, 0f);
        }

        private IEnumerator WalkConversation()
        {
            yield return new WaitUntil(() => farthestWalked > 1.2f || Vector3.Distance(memet.position, officeDoor.position) < 2f);
            yield return Line("Memet", "Rak, aku dipanggil kenapa? Bukannya sekarang masih istirahat?", 3.5f);
            yield return Line("Raka", "Kayaknya soal piket. Bu Guru mau tanya siapa yang terakhir keluar kelas.", 3.8f);
            yield return Line("Memet", "Dulu kamu juga bilang cuma mau pinjam bola. Ujung-ujungnya kita main sampai sore.", 4.1f);
            yield return Line("Raka", "Aku ingat. Kamu balik cari sandalku yang putus, padahal yang lain sudah pulang.", 4.5f);
            yield return new WaitUntil(() => farthestWalked >= routeDistance * .45f || Vector3.Distance(memet.position, officeDoor.position) < 2f);
            yield return Line("Memet", "Kenapa rasanya dia bohong? Biasanya Raka berani lihat mataku.", 3.8f);
            yield return Line("Memet", "Apa mereka lihat foto yang kukirim? Di grup aku bisa pura-pura bercanda. Di sini aku harus ngomong apa?", 5.2f);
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

        private void AnimateRaka(float speed) => rakaAnimator.SetFloat(Speed, speed, .14f, Time.deltaTime);

        private void StopRaka()
        {
            if (raka.isOnNavMesh) raka.isStopped = true;
            AnimateRaka(0f);
        }
    }
}
