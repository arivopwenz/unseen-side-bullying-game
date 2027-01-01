using System;
using System.Collections;
using BullyingGame.LevelOne;
using UnityEngine;
using UnityEngine.UI;

namespace BullyingGame.Events
{
    public sealed class Level03BottleSearch : MonoBehaviour
    {
        [SerializeField] private Transform aji, bima, bottle;
        [SerializeField] private Animator ajiAnimator, bimaAnimator;
        [SerializeField] private Transform ajiGrip, bimaGrip;
        [SerializeField] private CanvasGroup timer;
        [SerializeField] private Image timerFill;
        [Header("Botol di genggaman: tegak, di depan telapak, setinggi pangkal jari")]
        [SerializeField] private Vector3 carriedEuler = new Vector3(-90f, 0f, 0f);
        [SerializeField] private float gripReach = .95f, gripDepth = .075f;
        private Arm ajiRight, ajiLeft, bimaRight;
        private Transform spine, head;
        private float stoop, stoopTarget, scan;
        private Transform rim;
        private Vector3 bottleCenter;
        private Quaternion bottleRotation;
        private Vector3 reachTarget;
        private float searchWeight, handoffWeight, elapsed, revealWeight;
        private bool carrying, returned;
        private Transform hidingActor, hidingSpine, hidingHead, hidingHand, hidingRim;
        private Arm hidingArm;
        private float hidingTime;
        private Vector3 releasePosition;

        internal void BeginHiding(Animator actor, Transform opening)
        {
            hidingActor = actor.transform;
            hidingRim = opening;
            hidingTime = 0f;
            // Memet's imported rig hides the bones until it is deoptimized.
            if (!actor.hasTransformHierarchy) AnimatorUtility.DeoptimizeTransformHierarchy(actor.gameObject);
            actor.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            actor.Update(0f);
            hidingArm = new Arm(actor, false);
            hidingSpine = actor.GetBoneTransform(HumanBodyBones.Spine);
            hidingHead = actor.GetBoneTransform(HumanBodyBones.Head);
            hidingHand = actor.GetBoneTransform(HumanBodyBones.RightHand);
            bottle.gameObject.SetActive(true);
            PoseHiding();
        }

        internal IEnumerator HideBottle()
        {
            while (hidingTime < 3.6f)
            {
                yield return null;
                hidingTime += Time.unscaledDeltaTime;
            }
            hidingActor = null;
            bottle.gameObject.SetActive(false);
        }

        private void PoseHiding()
        {
            // Check over the shoulder, lean over the opening, release, then withdraw.
            float reach = Mathf.SmoothStep(0f, 1f, (hidingTime - .65f) / 1.35f);
            float withdraw = Mathf.SmoothStep(0f, 1f, (hidingTime - 2.32f) / .95f);
            float lean = reach * (1f - withdraw);
            hidingHead.rotation = Quaternion.AngleAxis(48f * (1f - reach), Vector3.up) *
                Quaternion.AngleAxis(20f * lean, hidingActor.right) * hidingHead.rotation;
            hidingSpine.rotation = Quaternion.AngleAxis(19f * lean, hidingActor.right) * hidingSpine.rotation;
            var start = hidingArm.Shoulder + hidingActor.forward * .31f + hidingActor.right * .1f - Vector3.up * .23f;
            var above = hidingRim.position + Vector3.up * .19f;
            hidingArm.Reach(hidingActor, Vector3.Lerp(start, above, reach), 1f - withdraw);
            if (hidingTime < 2.18f)
            {
                PositionBottle(hidingHand, hidingActor);
                releasePosition = bottle.position + bottle.TransformVector(bottleCenter);
                return;
            }
            float fall = hidingTime - 2.18f;
            var center = Vector3.Lerp(releasePosition, above, fall / .17f);
            bottle.position = center - bottle.TransformVector(bottleCenter) - Vector3.up * (4.9f * fall * fall);
            if (fall >= .32f) bottle.gameObject.SetActive(false);
        }

        private void Awake()
        {
            ajiRight = new Arm(ajiAnimator, false);
            ajiLeft = new Arm(ajiAnimator, true);
            bimaRight = new Arm(bimaAnimator, false);
            if (ajiAnimator.isHuman)
            {
                spine = ajiAnimator.GetBoneTransform(HumanBodyBones.Spine);
                head = ajiAnimator.GetBoneTransform(HumanBodyBones.Head);
            }
            if (bottle.TryGetComponent(out MeshFilter mesh) && mesh.sharedMesh != null)
                bottleCenter = mesh.sharedMesh.bounds.center;
            bottleRotation = bottle.rotation;
            PlaceGripInPalm(ajiAnimator, ajiGrip);
            PlaceGripInPalm(bimaAnimator, bimaGrip);
            timer.gameObject.SetActive(false);
            bottle.gameObject.SetActive(false);
        }

        private static void PlaceGripInPalm(Animator animator, Transform grip)
        {
            if (!animator.isHuman) return;
            var middle = animator.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
            if (middle != null) grip.position = Vector3.Lerp(grip.parent.position, middle.position, .73f);
        }

        internal void Search(Transform spot, Transform opening, bool found, Action done)
            => StartCoroutine(SearchBin(spot, opening, found, done));

        internal void GiveBottle(Action done) => StartCoroutine(PassBottle(done));

        /// <summary>Put the bottle back where it was when the game was saved: with Aji, or already with Bima.</summary>
        internal void Restore(bool withBima)
        {
            if (withBima)
            {
                Transfer();
                return;
            }
            carrying = true;
            Attach(ajiGrip);
        }

        /// <summary>Bend over something on the ground. Eased in LateUpdate, 0 stands up again.</summary>
        internal void Stoop(float amount) => stoopTarget = amount;

        private void ShowTimer(string label)
        {
            var text = timer.GetComponentInChildren<TMPro.TMP_Text>(true);
            if (text != null) text.text = label;
            timerFill.fillAmount = 0f;
            timer.gameObject.SetActive(true);
        }

        /// <summary>Bend down and look from side to side among the roots.</summary>
        internal IEnumerator Inspect(Transform spot)
        {
            Face(aji, spot.position);
            stoopTarget = .62f;
            ShowTimer("Mencari di antara akar pohon…");
            const float duration = 2.1f;
            for (float time = 0f; time < duration; time += Time.deltaTime)
            {
                timerFill.fillAmount = time / duration;
                scan = Mathf.Sin(time / duration * Mathf.PI * 2f) * 34f * Mathf.SmoothStep(0f, 1f, time / .3f);
                yield return null;
            }
            timerFill.fillAmount = 1f;
            stoopTarget = 0f;
            scan = 0f;
            yield return new WaitForSeconds(.3f);
            timer.gameObject.SetActive(false);
        }

        private IEnumerator SearchBin(Transform spot, Transform opening, bool found, Action done)
        {
            rim = opening;
            var motor = aji.GetComponent<CharacterController>();
            double moveStarted = Time.realtimeSinceStartupAsDouble;
            Vector3 approach = spot.position + Vector3.ProjectOnPlane(opening.position - spot.position, Vector3.up).normalized * .30f;
            while (Time.realtimeSinceStartupAsDouble - moveStarted < .65)
            {
                Face(aji, rim.position);
                Vector3 step = Vector3.ProjectOnPlane(approach - aji.position, Vector3.up);
                if (step.sqrMagnitude < .0064f) break;
                if (motor != null && motor.enabled) motor.Move(Vector3.ClampMagnitude(step, Time.unscaledDeltaTime * 5f));
                yield return null;
            }
            ShowTimer("Memeriksa tempat sampah…");
            const float duration = 2.85f;
            double started = Time.realtimeSinceStartupAsDouble;
            while ((elapsed = (float)(Time.realtimeSinceStartupAsDouble - started)) < duration)
            {
                float t = elapsed / duration;
                timerFill.fillAmount = t;
                searchWeight = Mathf.SmoothStep(0f, 1f, elapsed / .38f) * Mathf.SmoothStep(0f, 1f, (duration - elapsed) / .45f);
                yield return null;
            }
            timerFill.fillAmount = 1f;
            searchWeight = 0f;
            rim = null;
            yield return new WaitForSecondsRealtime(.16f);
            timer.gameObject.SetActive(false);
            if (found)
            {
                carrying = true;
                revealWeight = 1f;
                Attach(ajiGrip);
                yield return new WaitForSecondsRealtime(.55f);
                revealWeight = 0f;
            }
            done();
        }

        private IEnumerator PassBottle(Action done)
        {
            Face(aji, bima.position);
            Face(bima, aji.position);
            reachTarget = (ajiRight.Shoulder + bimaRight.Shoulder) * .5f - Vector3.up * .27f;
            double started = Time.realtimeSinceStartupAsDouble;
            while (Time.realtimeSinceStartupAsDouble - started < .82)
            {
                float t = (float)((Time.realtimeSinceStartupAsDouble - started) / .82);
                handoffWeight = Mathf.Sin(t * Mathf.PI);
                if (t >= .52f && !returned) Transfer();
                yield return null;
            }
            if (!returned) Transfer();
            handoffWeight = 0f;
            done();
        }

        private void Transfer()
        {
            returned = true;
            carrying = false;
            Attach(bimaGrip);
        }

        private void Attach(Transform grip)
        {
            bottle.SetParent(grip, true);
            PositionBottle(grip, grip == ajiGrip ? aji : bima);
            bottle.gameObject.SetActive(true);
        }

        // Turn the palm to the side of the bottle and close the fingers around it, as in Chapter 1.
        private void HoldBottle(Arm arm, Transform actor, float weight)
        {
            LevelOneBottleGrab.PoseCarryWrist(arm.Hand, actor.forward, -actor.right, weight);
            bottle.rotation = actor.rotation * Quaternion.Euler(carriedEuler);
            Vector3 center = arm.Hand.position + arm.Hand.up * (arm.PalmLength * gripReach) + arm.Hand.forward * gripDepth;
            bottle.position = center - bottle.TransformVector(bottleCenter);
        }

        private void PositionBottle(Transform grip, Transform actor)
        {
            bottle.rotation = actor.rotation * bottleRotation;
            bottle.position = grip.position - bottle.TransformVector(bottleCenter) - Vector3.up * .035f;
        }

        private void LateUpdate()
        {
            if (hidingActor != null)
            {
                PoseHiding();
                return;
            }
            stoop = Mathf.MoveTowards(stoop, stoopTarget, Time.deltaTime * 2.4f);
            if (stoop > 0f && spine != null)
            {
                float bend = Mathf.SmoothStep(0f, 1f, stoop);
                spine.rotation = Quaternion.AngleAxis(58f * bend, aji.right) * spine.rotation;
                // The head keeps looking at the ground ahead instead of the belt.
                if (head != null)
                    head.rotation = Quaternion.AngleAxis(scan * bend, Vector3.up) * Quaternion.AngleAxis(-18f * bend, aji.right) * head.rotation;
            }
            if (rim != null && searchWeight > 0f)
            {
                if (spine != null) spine.rotation = Quaternion.AngleAxis(35f * searchWeight, aji.right) * spine.rotation;
                float sweep = Mathf.Sin(elapsed * 8.4f) * .11f;
                float depth = Mathf.Sin(elapsed * 9.8f + .4f) * .06f;
                ajiLeft.Reach(aji, rim.position - aji.right * .16f + Vector3.up * .06f - aji.forward * .09f, searchWeight, true);
                ajiRight.Reach(aji, rim.position + aji.right * sweep + Vector3.up * depth, searchWeight);
                return;
            }
            if (carrying || handoffWeight > 0f)
            {
                var hold = ajiRight.Shoulder + aji.forward * (.32f + .10f * revealWeight) + aji.right * .15f -
                    Vector3.up * (.24f - .12f * revealWeight);
                ajiRight.Reach(aji, Vector3.Lerp(hold, reachTarget, handoffWeight), carrying ? .92f : handoffWeight);
                if (carrying) HoldBottle(ajiRight, aji, 1f);
            }
            if (returned || handoffWeight > 0f)
            {
                var hold = bimaRight.Shoulder + bima.forward * .22f + bima.right * .12f - Vector3.up * .36f;
                bimaRight.Reach(bima, Vector3.Lerp(hold, reachTarget, handoffWeight), returned ? .83f : handoffWeight);
                if (returned) HoldBottle(bimaRight, bima, 1f);
            }
        }

        private static void Face(Transform actor, Vector3 target)
        {
            Vector3 direction = Vector3.ProjectOnPlane(target - actor.position, Vector3.up);
            if (direction.sqrMagnitude > .001f) actor.rotation = Quaternion.LookRotation(direction);
        }

        private sealed class Arm
        {
            private readonly Transform upper, lower, hand;
            public Transform Hand => hand;
            public float PalmLength => hand.childCount > 0 ? Vector3.Distance(hand.position, hand.GetChild(0).position) : .1f;
            public Vector3 Shoulder => upper != null ? upper.position : Vector3.zero;

            public Arm(Animator animator, bool left)
            {
                if (animator == null || !animator.isHuman) return;
                upper = animator.GetBoneTransform(left ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm);
                lower = animator.GetBoneTransform(left ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);
                hand = animator.GetBoneTransform(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
            }

            public void Reach(Transform actor, Vector3 target, float amount, bool left = false)
            {
                if (upper == null || lower == null || hand == null) return;
                LevelOneBottleGrab.ReachArm(upper, lower, hand, left ? -actor.right : actor.right,
                    Vector3.Lerp(hand.position, target, amount));
            }
        }
    }
}
