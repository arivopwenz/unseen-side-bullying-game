using System.Collections;
using BullyingGame.Core;
using BullyingGame.Dialogue;
using BullyingGame.Prologue;
using BullyingGame.UI;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.InputSystem;
using UnityEngine.Playables;

namespace BullyingGame.Events
{
    internal sealed class ClassroomDuel : MonoBehaviour
    {
        private const float RoundDuration = 60f;
        private const float ResponseDuration = 7f;
        private const float DodgeDuration = .62f;
        private const float DodgeDistance = 1.02f;
        private const float PushDuration = 1.16f;
        private const float PushContact = .47f;
        private const float PunchRecovery = .46f;
        private const float WalkAcceleration = 3.8f;
        private const float WalkDeceleration = 5.2f;
        private const float FrustrationTime = 20f;
        private const float FrustrationDuration = 1.2f;
        private const float PunchClipLength = 2.4f;
        private const float KnockdownDuration = 2.15f;
        private const float EscapeDuration = 4.5f;
        private const float GrabApproachDuration = .42f;
        private const float ClashContactTime = .36f;
        private const float ClashReleaseDuration = .94f;
        private const int EscapePresses = 12;
        private const float HitDuration = .38f;
        private static readonly int Speed = Animator.StringToHash("Speed");
        private static readonly int Grounded = Animator.StringToHash("Grounded");
        private static readonly int MoveX = Animator.StringToHash("Move X");
        private static readonly int MoveZ = Animator.StringToHash("Move Z");
        private static readonly int PushEffort = Animator.StringToHash("Push Effort");

        [SerializeField] private CharacterController aji;
        [SerializeField] private Animator ajiAnimator, memet, raka;
        [SerializeField] private Transform ajiStart, memetStart, safeSpot;
        [Header("Penutup Chapter 2")]
        [SerializeField] private Transform ajiEnding, memetEnding, rakaEnding;
        [SerializeField] private string endingScene = "01_MainMenu";
        [SerializeField] private CinemachineCamera duelCamera;
        [SerializeField] private PrologueDialogueCanvas dialogue;
        [SerializeField] private AnimationClip rakaMove;
        [SerializeField] private Animator fatimah;
        [SerializeField] private Transform fatimahEntry, fatimahStop;
        [SerializeField] private AnimationClip fatimahWalk;
        [Header("Animator khusus duel")]
        [SerializeField] private RuntimeAnimatorController ajiDuelController, memetDuelController;
        [SerializeField, Range(1f, 2f)] private float reactionAssist = 1f;
        [Header("Ikon tombol QTE")]
        [SerializeField] private Sprite spaceIcon, eIcon, gIcon, gamepadAIcon;
        [SerializeField, Min(1)] private int maxLives = 4;
        [SerializeField, Min(.1f)] private float ajiWalkSpeed = 1.42f;

        private enum Phase { Intro, Approach, Cue, Recovery, Push, Grab, GrabRelease, Response, Frustration, Ending, Complete, GameOver }
        private Phase phase;
        private GameInputActions input;
        private InputAction dodgeG;
        private InputDevice lastControlDevice;
        private int dodgeKeyIndex;
        private bool UsesGamepad => lastControlDevice is Gamepad || Keyboard.current == null && Gamepad.current != null;
        private ClassroomDuelView view;
        private PlayableGraph rakaGraph, fatimahGraph;
        private static readonly int PunchSpeed = Animator.StringToHash("PunchSpeed");
        private string ajiPose, memetPose;
        private float ajiPoseTime, memetRecoveryTime;
        private ClassroomDuelShots shots;
        private ClassroomDuelShots.Shot shot;
        private float cueDuration, pushTime;
        private int consecutiveHits;
        private Vector3 pushStart, pushEnd, pushAjiMotion;
        private int dodgeSide;
        private bool cueAccepted, pushCompleted;
        private float remaining = RoundDuration, beat, dodge, stagger, response;
        private Vector2 mouseChoice;
        private Vector3 dodgeDirection, walkVelocity;
        private int pattern, streak, selected, beatsLeft, cueIndex;
        private bool calledRaka, askedRaka, exitPrompt, safeEnding, bufferedAdvance, paused, fatimahArrived;
        private PauseMenuUI pauseMenu;
        private float fatimahShotTime;
        private int lives, escapePresses;
        private bool grabAttempted, frustrationPlayed, endingLoadFailed;
        private float memetApproachSpeed;
        private float escapeTime, hitTime, releaseTime, releaseDistance;
        private bool escapeWon;
        private Vector3 releaseDirection;
        private Vector3 hitDirection, grabOrigin, grabTarget;
        private Transform ajiChest;
        private Quaternion ajiChestRest;
        private bool chestOffsetApplied;
        private string feedback;
        private float feedbackTime;

        private void Awake()
        {
            pauseMenu = FindFirstObjectByType<PauseMenuUI>();
            input = new GameInputActions();
            input.Movement.Enable();
            dodgeG = new InputAction("Duel dodge G", InputActionType.Button, "<Keyboard>/g");
            dodgeG.Enable();
            view = new ClassroomDuelView(transform, maxLives);
            lives = maxLives;
            if (ajiAnimator.isHuman)
                ajiChest = ajiAnimator.GetBoneTransform(HumanBodyBones.Chest) ?? ajiAnimator.GetBoneTransform(HumanBodyBones.Spine);
            shots = new ClassroomDuelShots(duelCamera, aji.transform, memet.transform,
                raka != null ? raka.transform : memet.transform, fatimah != null ? fatimah.transform : null, ajiStart.forward);
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private IEnumerator Start()
        {
            while (LoadingScreenController.Instance != null && LoadingScreenController.Instance.IsLoading)
                yield return null;
            SetState(GameState.Cinematic);
            PlaceAji(ajiStart);
            memet.transform.SetPositionAndRotation(memetStart.position, memetStart.rotation);
            ajiAnimator.SetFloat(Speed, 0f);
            ajiAnimator.SetBool(Grounded, true);
            memet.applyRootMotion = false;
            memet.runtimeAnimatorController = memetDuelController;
            yield return null;
            yield return Say("Aji", "Met, tugasmu tanggung jawabmu. Radit juga punya tugas sendiri.");
            yield return Say("Memet", "Apa-apaan, Ji? Kamu mau cari ribut?");
            yield return Say("Aji", "Aku cuma mau Radit bisa ngerjain tugasnya sendiri.");
            ajiAnimator.applyRootMotion = false;
            ajiAnimator.runtimeAnimatorController = ajiDuelController;
            StopAji();
            view.Show(true);
            BeginApproach(.8f);
            SetState(GameState.Playing);
        }

        private void Update()
        {
            if (pauseMenu != null && pauseMenu.isActiveAndEnabled)
            {
                bool menuPaused = pauseMenu.IsPaused;
                if (paused != menuPaused)
                {
                    paused = menuPaused;
                    ajiAnimator.speed = memet.speed = paused ? 0f : 1f;
                }
                if (paused) return;
            }
            lastControlDevice = dodgeG.activeControl?.device ?? input.Movement.Jump.activeControl?.device ??
                input.Movement.Interact.activeControl?.device ?? input.Movement.Move.activeControl?.device ?? lastControlDevice;
            if (chestOffsetApplied && ajiChest != null)
            {
                ajiChest.localRotation = ajiChestRest;
                chestOffsetApplied = false;
            }
            if (phase == Phase.GameOver)
            {
                if (input.Movement.Interact.WasPressedThisFrame()) ChapterSceneFlow.Load(gameObject.scene.name);
                return;
            }
            if (phase == Phase.Complete)
            {
                if (endingLoadFailed && input.Movement.Interact.WasPressedThisFrame()) LoadEndingScene();
                return;
            }
            if (phase == Phase.Intro || phase == Phase.Frustration || phase == Phase.Ending)
            {
                if (input.Movement.Interact.WasPressedThisFrame()) bufferedAdvance = true;
                return;
            }

            if (pauseMenu == null && input.Movement.Pause.WasPressedThisFrame())
            {
                paused = !paused;
                ajiAnimator.speed = memet.speed = paused ? 0f : 1f;
                SetState(paused ? GameState.Paused : phase == Phase.Response ? GameState.Quest :
                    phase == Phase.Grab || phase == Phase.GrabRelease ? GameState.QTE : GameState.Playing);
                if (paused) view.Status(remaining, "Dijeda", "[Esc] Lanjut", false);
            }
            if (paused) return;

            float dt = Time.deltaTime;
            ajiPoseTime = Mathf.Max(0f, ajiPoseTime - dt);
            if (phase == Phase.Response)
            {
                UpdateResponse(Time.unscaledDeltaTime);
                return;
            }

            remaining = Mathf.Max(0f, remaining - dt);
            if (!frustrationPlayed && remaining <= FrustrationTime)
            {
                remaining = FrustrationTime;
                if (phase != Phase.Push)
                {
                    StartCoroutine(PlayFrustration());
                    return;
                }
            }
            if (remaining <= 0f) { Finish(false); return; }
            hitTime = Mathf.Max(0f, hitTime - dt);
            feedbackTime -= dt;
            fatimahShotTime = Mathf.Max(0f, fatimahShotTime - dt);
            if (remaining <= 10f && !fatimahArrived && fatimah != null)
                StartCoroutine(BringFatimahIn());
            if (phase == Phase.Grab)
            {
                UpdateGrab(dt);
                return;
            }
            if (phase == Phase.Push)
            {
                UpdatePush(dt);
                view.Status(remaining, "Ambil jarak dari Memet.", "Memet mundur.", false);
                return;
            }
            if (phase == Phase.GrabRelease)
            {
                UpdateGrabRelease(dt);
                return;
            }
            MoveAji(dt);

            bool interact = input.Movement.Interact.WasPressedThisFrame();
            if (remaining <= 10f)
            {
                exitPrompt = HorizontalDistance(aji.transform.position, safeSpot.position) <= 1.1f;
                if (exitPrompt && interact) { Finish(true); return; }
            }
            if (!askedRaka && (remaining <= 25f || (remaining <= 38f && pushCompleted)) &&
                phase != Phase.Cue && beatsLeft == 0 && dodge <= 0f && ajiPoseTime <= 0f)
            {
                BeginResponse();
                return;
            }
            if (interact && CanPush())
            {
                BeginPush();
                return;
            }

            UpdateMemet(dt);
            view.TrackExit(remaining <= FrustrationTime ? safeSpot.position : (Vector3?)null,
                HorizontalDistance(aji.transform.position, safeSpot.position));
            string goal = remaining <= 10f ? "Temui Fatimah dekat pintu." :
                remaining <= FrustrationTime ? "Bertahan sambil mendekati pintu." : "Jaga jarak dari Memet.";
            string action = exitPrompt ? "[E] Keluar" :
                phase == Phase.Cue ? "Baca aba-aba Memet." :
                CanPush() ? "[E] Dorong ringan • Dua hindaran bersih" :
                feedbackTime > 0f ? feedback : "Gerak untuk jaga jarak";
            view.Status(remaining, goal, action, exitPrompt || phase == Phase.Cue);
        }

        private void MoveAji(float dt)
        {
            if (dt <= 0f) return;
            var actor = aji.transform;
            Vector3 aim = Flat(memet.transform.position - actor.position);
            if (aim.sqrMagnitude > .01f)
                actor.rotation = Quaternion.Slerp(actor.rotation, Quaternion.LookRotation(aim), 1f - Mathf.Exp(-9f * dt));
            Vector2 axis = Vector2.ClampMagnitude(input.Movement.Move.ReadValue<Vector2>(), 1f);
            Vector3 forward = shots.MovementForward;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            Vector3 move = right * axis.x + forward * axis.y;
            stagger = Mathf.Max(0f, stagger - dt);
            if (phase == Phase.Cue && !cueAccepted && stagger <= 0f &&
                DodgePressed())
            {
                cueAccepted = true;
                dodge = DodgeDuration;
                dodgeDirection = actor.right * dodgeSide;
                SetAjiPose(dodgeSide > 0 ? "Dodge Cross Right" : "Dodge Cross Left", DodgeDuration);
            }

            Vector3 displacement = Vector3.zero;
            if (dodge > 0f)
            {
                float from = (DodgeDuration - dodge) / DodgeDuration;
                float to = Mathf.Clamp01(from + dt / DodgeDuration);
                displacement = dodgeDirection * (DodgeDistance *
                    (Mathf.SmoothStep(0f, 1f, to) - Mathf.SmoothStep(0f, 1f, from)));
            }
            else if (phase != Phase.Cue && stagger <= 0f && ajiPoseTime <= 0f)
            {
                Vector3 target = move * ajiWalkSpeed;
                float rate = target.sqrMagnitude > walkVelocity.sqrMagnitude ? WalkAcceleration : WalkDeceleration;
                walkVelocity = Vector3.MoveTowards(walkVelocity, target, rate * dt);
                displacement = walkVelocity * dt;
            }
            else walkVelocity = Vector3.zero;

            Vector3 proposed = actor.position + displacement;
            // Keep the exchange inside the classroom and leave space at the doorway.
            proposed.x = Mathf.Clamp(proposed.x, Mathf.Min(ajiStart.position.x, memetStart.position.x) - 2.5f,
                Mathf.Max(safeSpot.position.x, ajiStart.position.x) + .7f);
            proposed.z = Mathf.Clamp(proposed.z, Mathf.Min(safeSpot.position.z, ajiStart.position.z) - 2.4f,
                Mathf.Max(safeSpot.position.z, ajiStart.position.z) + 2.4f);
            Vector3 before = actor.position;
            aji.Move(proposed - before + Vector3.down * (dt * 3f));
            UpdateAjiLocomotion(actor.InverseTransformDirection(Flat(actor.position - before)) / dt);
            // Keep the active dodge window available for the encounter this frame.
            if (phase != Phase.Cue) dodge = Mathf.Max(0f, dodge - dt);
        }

        private void UpdateMemet(float dt)
        {
            beat -= dt;
            var actor = memet.transform;
            Vector3 direction = Flat(aji.transform.position - actor.position);
            float distance = direction.magnitude;
            if (distance > .05f)
                actor.rotation = Quaternion.RotateTowards(actor.rotation, Quaternion.LookRotation(direction), dt * 460f);

            if (phase == Phase.Approach)
            {
                if (distance > 1.48f)
                {
                    float pace = remaining > 50f ? 1.26f : remaining > FrustrationTime ? 1.48f : 1.66f;
                    float distanceToStop = distance - 1.45f;
                    float targetSpeed = Mathf.Min(pace, Mathf.Sqrt(8f * distanceToStop));
                    memetApproachSpeed = Mathf.MoveTowards(memetApproachSpeed, targetSpeed, 4.5f * dt);
                    Vector3 motion = direction.normalized * Mathf.Min(memetApproachSpeed * dt, distanceToStop);
                    // Keep Memet on the authored classroom floor and avoid passing through furniture.
                    if (Physics.Linecast(actor.position + Vector3.up * .55f,
                        actor.position + Vector3.up * .55f + motion, out _, Physics.DefaultRaycastLayers,
                        QueryTriggerInteraction.Ignore))
                    {
                        memetApproachSpeed = 0f;
                        SetMemetPose("Bouncing Fight Idle");
                    }
                    else
                    {
                        actor.position += motion;
                        SetMemetPose("Walk");
                    }
                    return;
                }
                memetApproachSpeed = 0f;
                SetMemetPose("Bouncing Fight Idle");
                if (beat <= 0f)
                {
                    if (!grabAttempted && remaining <= 19f && remaining > 7f && TryBeginGrab(direction))
                        return;
                    beatsLeft = remaining > 50f ? 1 : remaining > 20f ? (pattern % 2 == 0 ? 1 : 2) :
                        (pattern % 3 == 2 ? 3 : 2);
                    cueIndex = 0;
                    BeginCue();
                }
                return;
            }
            if (phase == Phase.Cue)
            {
                ShowDodgePrompt(beat / cueDuration);
                if (beat <= 0f)
                {
                    ResolveBeat(distance);
                    if (phase == Phase.Ending) return;
                    view.DodgePrompt(null, 0f, false);
                    phase = Phase.Recovery;
                    shot = ClassroomDuelShots.Shot.Duel;
                    memet.SetFloat(PunchSpeed, PunchClipLength * .5f / PunchRecovery);
                    memetRecoveryTime = PunchRecovery;
                    if (--beatsLeft > 0)
                        beat = PunchRecovery;
                    else
                    {
                        beat = remaining > 50f ? 1.5f : remaining > 20f ? 1.05f : .66f;
                        pattern++;
                    }
                }
                dodge = Mathf.Max(0f, dodge - dt);
                return;
            }
            if (memetRecoveryTime > 0f && (memetRecoveryTime -= dt) <= 0f)
                SetMemetPose("Bouncing Fight Idle");
            if (beat <= 0f && beatsLeft > 0)
            {
                cueIndex++;
                BeginCue();
                return;
            }
            if (beat <= 0f) BeginApproach(remaining > 50f ? .65f : remaining > 20f ? .45f : .25f);
        }

        private void BeginApproach(float duration)
        {
            phase = Phase.Approach;
            shot = ClassroomDuelShots.Shot.Duel;
            beat = duration;
            cueIndex = 0;
            beatsLeft = 0;
            consecutiveHits = 0;
            SetMemetPose("Bouncing Fight Idle");
        }

        private void BeginCue()
        {
            phase = Phase.Cue;
            cueAccepted = false;
            dodgeSide = (pattern + cueIndex) % 2 == 0 ? 1 : -1;
            float seconds = remaining > 50f ? 1.7f : remaining > 20f ? 1.42f : 1.2f;
            cueDuration = (cueIndex == 0 ? seconds : seconds - .16f) * reactionAssist;
            beat = cueDuration;
            shot = ClassroomDuelShots.Shot.Dodge;
            dodgeKeyIndex = (pattern + cueIndex) % 2;
            ShowDodgePrompt(1f);
            string state = dodgeSide > 0 ? "Cross Right" : "Cross Left";
            memet.SetFloat(PunchSpeed, PunchClipLength * .5f / beat);
            SetMemetPose(state, true);
        }

        private void ResolveBeat(float distance)
        {
            if (cueAccepted)
            {
                consecutiveHits = 0;
                streak = Mathf.Min(streak + 1, 2);
                Feedback(streak == 2 ? "Dua hindaran bersih!" : "Hindaran bersih.");
            }
            else if (distance <= 1.65f)
            {
                if (!Physics.Linecast(memet.transform.position + Vector3.up * .7f,
                    aji.transform.position + Vector3.up * .7f, out var obstacle,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                    obstacle.transform.IsChildOf(aji.transform) || obstacle.transform.IsChildOf(memet.transform))
                {
                    consecutiveHits++;
                    TakeHit("Aji terkena pukulan.", consecutiveHits >= 2);
                }
                else
                {
                    consecutiveHits = 0;
                    Feedback("Aji terlindung.");
                }
            }
            else
            {
                consecutiveHits = 0;
                Feedback("Aji menjaga jarak.");
            }
        }

        private void TakeHit(string message, bool heavy = false, bool deferEnding = false)
        {
            streak = 0;
            lives--;
            hitTime = HitDuration;
            hitDirection = Flat(aji.transform.position - memet.transform.position).normalized;
            stagger = heavy ? .93f : .68f;
            if (lives > 0) SetAjiPose(heavy ? "Receive Punch To The Face" : "Hit Reaction", stagger);
            shots.Impact();
            view.SetLives(lives);
            Feedback(message);
            if (lives == 0 && !deferEnding) Finish(false);
        }

        private bool TryBeginGrab(Vector3 direction)
        {
            if (direction.sqrMagnitude < .06f || stagger > 0f || ajiPoseTime > 0f) return false;

            Vector3 close = direction.normalized * Mathf.Max(0f, direction.magnitude - .76f);
            Vector3 chest = memet.transform.position + Vector3.up * .68f;
            foreach (var obstacle in Physics.SphereCastAll(chest, .18f, direction.normalized,
                         close.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (!obstacle.transform.IsChildOf(memet.transform) && !obstacle.transform.IsChildOf(aji.transform))
                    return false;
            }

            grabAttempted = true;
            phase = Phase.Grab;
            shot = ClassroomDuelShots.Shot.Grab;
            grabOrigin = memet.transform.position;
            grabTarget = grabOrigin + close;
            escapeTime = 0f;
            escapePresses = 0;
            dodge = 0f;
            StopAji();
            SetMemetPose("Walk");
            view.TrackExit(null, 0f);
            SetState(GameState.QTE);
            view.Status(remaining, "Lepaskan pegangan Memet", "Tekan berulang sebelum jarum mencapai batas.", true);
            ShowEscapePrompt(0f);
            return true;
        }

        private void UpdateGrab(float dt)
        {
            float previous = escapeTime;
            escapeTime += dt;
            float approach = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(escapeTime / GrabApproachDuration));
            memet.transform.position = Vector3.Lerp(grabOrigin, grabTarget, approach);
            float timer = Mathf.Clamp01((escapeTime - GrabApproachDuration) / (EscapeDuration * reactionAssist));
            if (previous < GrabApproachDuration && escapeTime >= GrabApproachDuration)
            {
                SetAjiPose("Push Contest", EscapeDuration * reactionAssist);
                SetMemetPose("Push Contest");
            }
            if (escapeTime >= GrabApproachDuration)
            {
                float effort = Mathf.Sin((escapeTime - GrabApproachDuration) * 8f);
                ajiAnimator.SetFloat(PushEffort, .47f + effort * .08f);
                memet.SetFloat(PushEffort, .47f - effort * .08f);
                if (timer < 1f && input.Movement.Jump.WasPressedThisFrame()) escapePresses++;
            }

            view.Status(remaining, "Dorong balik Memet", "Tekan berulang sebelum kursor selesai berputar.", true);
            ShowEscapePrompt(timer);
            if (escapePresses < EscapePresses && timer < 1f) return;

            view.EscapePrompt(null, 0, 0, 0f);
            escapeWon = escapePresses >= EscapePresses;
            releaseTime = 0f;
            Vector3 towardAji = Flat(aji.transform.position - memet.transform.position).normalized;
            releaseDirection = escapeWon ? -towardAji : towardAji;
            releaseDistance = escapeWon ? ClearMemetPushDistance(memet.transform.position, releaseDirection, 1.02f) : .94f;
            if (escapeWon) SetAjiPose("Push", PushDuration);
            else SetMemetPose("Push", true);
            phase = Phase.GrabRelease;
        }

        private void UpdateGrabRelease(float dt)
        {
            float previous = releaseTime;
            releaseTime += dt;
            if (previous < ClashContactTime && releaseTime >= ClashContactTime)
            {
                if (escapeWon)
                {
                    SetMemetPose("Step Back", true);
                    Feedback("Aji berhasil mendorong Memet dan lepas.");
                }
                else TakeHit("Aji terdorong mundur dan kehilangan satu nyawa.", deferEnding: true);
            }
            float span = ClashReleaseDuration - ClashContactTime;
            float start = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((previous - ClashContactTime) / span));
            float end = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((releaseTime - ClashContactTime) / span));
            Vector3 step = releaseDirection * (releaseDistance * (end - start));
            if (escapeWon) memet.transform.position += step;
            else aji.Move(step);

            view.Status(remaining, "Ambil jarak.", feedback, false);
            if (releaseTime < ClashReleaseDuration) return;
            if (lives == 0) { Finish(false); return; }
            SetMemetPose("Bouncing Fight Idle");
            phase = Phase.Recovery;
            shot = ClassroomDuelShots.Shot.Duel;
            beat = 1.15f;
            SetState(GameState.Playing);
        }

        private string InteractKey()
        {
            var action = input.Movement.Interact;
            var device = action.activeControl?.device ?? input.Movement.Move.activeControl?.device ??
                input.Movement.Jump.activeControl?.device;
            foreach (var control in action.controls)
                if (device != null && control.device == device) return control.shortDisplayName ?? control.displayName;
            return action.GetBindingDisplayString(0);
        }

        private bool DodgePressed()
        {
            var action = UsesGamepad ? input.Movement.Jump :
                dodgeKeyIndex == 0 ? input.Movement.Interact : dodgeG;
            return action.WasPressedThisFrame();
        }

        private void ShowDodgePrompt(float time)
        {
            string key = UsesGamepad ? "A" : dodgeKeyIndex == 0 ? "E" : "G";
            Sprite icon = UsesGamepad ? gamepadAIcon : dodgeKeyIndex == 0 ? eIcon : gIcon;
            view.DodgePrompt(cueAccepted ? "✓" : key, time, cueAccepted, icon);
        }

        private void ShowEscapePrompt(float elapsed)
        {
            view.EscapePrompt(UsesGamepad ? "A" : "SPASI", escapePresses, EscapePresses, elapsed,
                UsesGamepad ? gamepadAIcon : spaceIcon);
        }

        private bool CanPush() => streak >= 2 && phase == Phase.Recovery && beatsLeft == 0 &&
            HorizontalDistance(aji.transform.position, memet.transform.position) <= 2.45f;

        private void BeginPush()
        {
            phase = Phase.Push;
            shot = ClassroomDuelShots.Shot.Push;
            streak = 0;
            dodge = 0f;
            pushTime = 0f;
            pushStart = memet.transform.position;
            Vector3 away = Flat(pushStart - aji.transform.position).normalized;
            pushEnd = pushStart + away * ClearMemetPushDistance(pushStart, away, .78f);
            pushAjiMotion = away * .82f;
            SetAjiPose("Push", PushDuration);
        }

        private float ClearMemetPushDistance(Vector3 origin, Vector3 direction, float distance)
        {
            foreach (var obstacle in Physics.SphereCastAll(origin + Vector3.up * .65f, .24f,
                         direction, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (!obstacle.transform.IsChildOf(memet.transform) && !obstacle.transform.IsChildOf(aji.transform))
                    distance = Mathf.Min(distance, Mathf.Max(0f, obstacle.distance - .04f));
            }
            return distance;
        }

        private void UpdatePush(float dt)
        {
            float previous = pushTime;
            pushTime += dt;
            if (previous < PushContact && pushTime >= PushContact) SetMemetPose("Step Back", true);
            float fraction = Mathf.Clamp01((pushTime - PushContact) / (PushDuration - PushContact));
            memet.transform.position = Vector3.Lerp(pushStart, pushEnd, Mathf.SmoothStep(0f, 1f, fraction));
            if (previous < PushContact) aji.Move(pushAjiMotion * Mathf.Min(dt, PushContact - previous));
            if (fraction < 1f) return;
            pushCompleted = true;
            phase = Phase.Recovery;
            shot = ClassroomDuelShots.Shot.Duel;
            beat = 1.2f;
            SetMemetPose("Bouncing Fight Idle");
            Feedback("Jarak terbuka.");
        }

        private void Feedback(string message)
        {
            feedback = message;
            feedbackTime = 1.25f;
        }

        private void BeginResponse()
        {
            phase = Phase.Response;
            shot = ClassroomDuelShots.Shot.Raka;
            askedRaka = true;
            selected = 1;
            response = ResponseDuration * reactionAssist;
            mouseChoice = Vector2.zero;
            StopAji();
            SetMemetPose("Bouncing Fight Idle");
            SetState(GameState.Quest);
            view.Status(remaining, "Pilih respons Aji.", "Geser mouse atau tekan arah • [E] Konfirmasi", false);
            view.SetChoices(new[] { "Rak, bantu hentikan. Met, soal bukunya aku salah.", "Aku perlu menjauh dulu.", "Kamu yang mulai, Met." });
            view.Highlight(selected, 1f);
        }

        private void UpdateResponse(float dt)
        {
            response -= dt;
            Vector2 axis = input.Movement.Move.ReadValue<Vector2>();
            mouseChoice += input.Movement.Look.ReadValue<Vector2>();
            if (axis.x < -.45f || mouseChoice.x < -18f) selected = 0;
            if (axis.x > .45f || mouseChoice.x > 18f) selected = 2;
            if (Mathf.Abs(axis.y) > .45f || Mathf.Abs(mouseChoice.y) > 18f) selected = 1;
            if (mouseChoice.sqrMagnitude > 18f * 18f) mouseChoice = Vector2.zero;
            view.Highlight(selected, response / (ResponseDuration * reactionAssist));
            bool confirm = input.Movement.Interact.WasPressedThisFrame();
            if (!confirm && response > 0f) return;
            calledRaka = confirm && selected == 0;
            view.SetChoices(null);
            BeginApproach(calledRaka ? 2.1f : .7f);
            if (calledRaka) StartCoroutine(MoveRakaIn(.6f, .45f));
            Feedback(calledRaka ? "Raka siap membantu." : "Jaga ruang untuk mundur.");
            SetState(GameState.Playing);
        }

        private void Finish(bool reachedExit)
        {
            if (phase == Phase.Grab) memet.transform.position = grabOrigin;
            phase = Phase.Ending;
            shot = lives == 0 ? ClassroomDuelShots.Shot.Knockdown : ClassroomDuelShots.Shot.Ending;
            view.DodgePrompt(null, 0f, false);
            view.EscapePrompt(null, 0, 0, 0f);
            if (lives > 0) view.Impact(null, 0f);
            safeEnding = reachedExit || (calledRaka && lives > 0);
            if (lives == 0) SetAjiPose("Stunned", KnockdownDuration);
            else StopAji();
            SetMemetPose("Bouncing Fight Idle");
            view.TrackExit(null, 0f);
            if (lives > 0) view.Show(false);
            SetState(GameState.Cinematic);
            StartCoroutine(EndScene());
        }

        private IEnumerator EndScene()
        {
            if (lives == 0)
            {
                for (float time = 0f; time < HitDuration; time += Time.deltaTime)
                {
                    hitTime = Mathf.Max(0f, HitDuration - time);
                    yield return null;
                }
                hitTime = 0f;
                view.Impact(null, 0f);
                yield return new WaitForSeconds(KnockdownDuration - HitDuration);
                phase = Phase.GameOver;
                SetState(GameState.GameOver);
                view.Status(remaining, "Game Over", "Nyawa Aji habis • [" + InteractKey() + "] Coba lagi", false);
                yield break;
            }
            yield return MoveRakaIn(1f, .9f);
            if (fatimahArrived)
                yield return Say("Fatimah", "Ji, lewat sini. Kita cari bantuan.");
            yield return Say("Raka", safeEnding ? "Udah, kita berhenti dulu. Aji, aku bantu." : "Cukup! Mundur dulu, kalian berdua.");
            if (safeEnding) yield return Say("Aji", "Aku nggak mau kita ribut terus, Met. Kita berhenti dulu.");
            yield return Say("Memet", safeEnding ? "Aku masih kesal. Aku mau sendiri dulu." : "Nanti kita omongin lagi.");
            yield return Say("Raka", "Ji, pulang nanti bareng aku dan Radit, ya.");
            PlaceAji(ajiEnding);
            SetMemetPose("Intro Idle");
            memet.transform.SetPositionAndRotation(memetEnding.position, memetEnding.rotation);
            raka.transform.SetPositionAndRotation(rakaEnding.position, rakaEnding.rotation);

            phase = Phase.Complete;
            SetState(GameState.Result);
            shot = ClassroomDuelShots.Shot.Ending;
            shots.Cut();
            view.Show(true);
            view.Status(0f, "Chapter 2 selesai", safeEnding ?
                "Aji berhasil membuka jarak dan pertengkaran berhenti." : "Raka menghentikan pertengkaran.", false);
            yield return new WaitForSecondsRealtime(3f);
            LoadEndingScene();
        }

        private void LoadEndingScene()
        {
            endingLoadFailed = false;
            Campaign.ChapterClosingTransition.Play("Chapter 02 selesai",
                () => ChapterSceneFlow.Load(endingScene), () =>
                {
                    endingLoadFailed = true;
                    view.Status(0f, "Chapter 2 selesai", "Pindah scene gagal • [" + InteractKey() + "] Coba lagi", false);
                });
        }

        private IEnumerator PlayFrustration()
        {
            frustrationPlayed = true;
            phase = Phase.Frustration;
            dodge = stagger = hitTime = 0f;
            memetRecoveryTime = 0f;
            StopAji();
            view.DodgePrompt(null, 0f, false);
            view.TrackExit(null, 0f);
            view.Show(false);
            SetState(GameState.Cinematic);
            SetMemetPose("Frustration Swing", true);
            yield return Say("Memet", "Udah, Ji! Kenapa semua jadi nyalahin aku?!", FrustrationDuration);

            view.Show(true);
            BeginApproach(.45f);
            SetState(GameState.Playing);
        }

        private IEnumerator Say(string speaker, string line, float minimumDuration = 0f)
        {
            bufferedAdvance = false;
            shot = speaker == "Aji" ? ClassroomDuelShots.Shot.Aji :
                speaker == "Memet" ? ClassroomDuelShots.Shot.Memet : speaker == "Fatimah" ?
                ClassroomDuelShots.Shot.Fatimah : ClassroomDuelShots.Shot.Raka;
            foreach (string page in DialogueReading.Pages(line))
                yield return DialogueReading.ReadPage(page, ready =>
                {
                    bufferedAdvance = false;
                    dialogue.ShowLine(speaker, page + (ready ? "\n\n[E] Lanjut" : ""));
                }, () => bufferedAdvance, minimumDuration);
            dialogue.SetVisible(false);
        }

        private IEnumerator BringFatimahIn()
        {
            fatimahArrived = true;
            var actor = fatimah.transform;
            Vector3 start = fatimahEntry.position;
            Vector3 end = fatimahStop.position;
            actor.SetPositionAndRotation(start, Quaternion.LookRotation(Flat(end - start)));
            fatimah.gameObject.SetActive(true);
            if (fatimahWalk != null)
            {
                fatimah.applyRootMotion = false;
                fatimahGraph = PlayableGraph.Create("Fatimah enters classroom");
                var output = AnimationPlayableOutput.Create(fatimahGraph, "Fatimah", fatimah);
                output.SetSourcePlayable(AnimationClipPlayable.Create(fatimahGraph, fatimahWalk));
                fatimahGraph.Play();
            }

            const float duration = 1.28f;
            for (float time = 0; time < duration; time += paused ? 0f : Time.deltaTime)
            {
                actor.position = Vector3.Lerp(start, end, Mathf.SmoothStep(0f, 1f, time / duration));
                yield return null;
            }
            actor.position = end;
            var facing = Flat(aji.transform.position - end);
            if (facing.sqrMagnitude > .02f) actor.rotation = Quaternion.LookRotation(facing);
            if (fatimahGraph.IsValid()) fatimahGraph.Destroy();
            fatimahShotTime = 1.2f;
            Feedback("Fatimah: Ji, lewat sini!");
        }

        private IEnumerator MoveRakaIn(float duration, float distance)
        {
            if (raka == null) yield break;
            Vector3 start = raka.transform.position;
            Vector3 direction = Flat(Vector3.Lerp(aji.transform.position, memet.transform.position, .5f) - start);
            if (direction.sqrMagnitude < .1f) yield break;
            raka.transform.rotation = Quaternion.LookRotation(direction);
            Vector3 end = start + direction.normalized * Mathf.Min(distance, direction.magnitude * .45f);
            if (rakaMove != null)
            {
                raka.applyRootMotion = false;
                rakaGraph = PlayableGraph.Create("Raka walks in");
                var output = AnimationPlayableOutput.Create(rakaGraph, "Raka", raka);
                output.SetSourcePlayable(AnimationClipPlayable.Create(rakaGraph, rakaMove));
                rakaGraph.Play();
            }
            for (float time = 0f; time < duration; time += Time.deltaTime)
            {
                raka.transform.position = Vector3.Lerp(start, end, Mathf.SmoothStep(0f, 1f, time / duration));
                yield return null;
            }
            raka.transform.position = end;
            if (rakaGraph.IsValid()) rakaGraph.Destroy();
        }

        private void LateUpdate()
        {
            if (paused) return;
            float impact = hitTime / HitDuration;
            if (impact > 0f && lives > 0 && ajiChest != null)
            {
                ajiChestRest = ajiChest.localRotation;
                Vector3 axis = Vector3.Cross(Vector3.up, hitDirection);
                float jolt = (8f + 13f * Mathf.Sin((1f - impact) * 23f)) * impact;
                ajiChest.rotation = Quaternion.AngleAxis(jolt, axis) * ajiChest.rotation;
                chestOffsetApplied = true;
            }
            view.Impact(impact > 0f ? aji.transform.position + Vector3.up * .95f : (Vector3?)null, impact);
            var activeShot = fatimahShotTime > 0f && phase == Phase.Recovery ?
                ClassroomDuelShots.Shot.Fatimah : shot;
            shots.Update(activeShot, Time.unscaledDeltaTime);
        }

        private void PlaceAji(Transform marker)
        {
            aji.enabled = false;
            aji.transform.SetPositionAndRotation(marker.position, marker.rotation);
            aji.enabled = true;
        }

        private void UpdateAjiLocomotion(Vector3 movement)
        {
            if (ajiPoseTime > 0f) return;
            Vector2 direction = Vector2.ClampMagnitude(new Vector2(movement.x, movement.z) / ajiWalkSpeed, 1f);
            ajiAnimator.SetFloat(MoveX, direction.x, .11f, Time.deltaTime);
            ajiAnimator.SetFloat(MoveZ, direction.y, .11f, Time.deltaTime);
            SetAjiPose("Locomotion");
        }

        private void StopAji()
        {
            walkVelocity = Vector3.zero;
            ajiAnimator.SetFloat(MoveX, 0f);
            ajiAnimator.SetFloat(MoveZ, 0f);
            SetAjiPose("Locomotion");
        }

        private void SetAjiPose(string state, float duration = 0f)
        {
            if (ajiPose == state && duration == 0f) return;
            if (duration > 0f)
            {
                walkVelocity = Vector3.zero;
                ajiAnimator.SetFloat(MoveX, 0f);
                ajiAnimator.SetFloat(MoveZ, 0f);
            }
            ajiPose = state;
            ajiPoseTime = duration;
            float blendTime = state == "Locomotion" ? .18f : .09f;
            ajiAnimator.CrossFadeInFixedTime(state, blendTime, 0, 0f);
        }

        private void SetMemetPose(string state, bool restart = false, float offset = 0f)
        {
            if (memetPose == state && !restart) return;
            memetPose = state;
            float blendTime = state == "Walk" || state == "Bouncing Fight Idle" ? .19f : .10f;
            memet.CrossFadeInFixedTime(state, blendTime, 0, offset);
        }

        private static Vector3 Flat(Vector3 v) => Vector3.ProjectOnPlane(v, Vector3.up);
        private static float HorizontalDistance(Vector3 a, Vector3 b) => Flat(a - b).magnitude;
        private static void SetState(GameState state) => GameStateManager.Instance?.SetState(state);

        private void OnDestroy()
        {
            dodgeG?.Dispose();
            input?.Dispose();
            if (rakaGraph.IsValid()) rakaGraph.Destroy();
            if (fatimahGraph.IsValid()) fatimahGraph.Destroy();
        }
    }
}
