using System.Collections;
using BullyingGame.Core;
using BullyingGame.Dialogue;
using BullyingGame.Interaction;
using BullyingGame.LevelOne;
using BullyingGame.Player;
using BullyingGame.Prologue;
using BullyingGame.UI;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.InputSystem;
using UnityEngine.Playables;

namespace BullyingGame.Events
{
    internal enum DodgeResult { Waiting, Late, WrongKey, Success }

    internal sealed class DodgeCombo
    {
        // The keyboard mirrors the four face buttons, leaving WASD free.
        internal const string Buttons = "XAYB";
        internal const string Keys = "JKIL";
        private static readonly string[] Pairs = { "XA", "YB" };
        private static readonly string[] Triples = { "XAY", "YBX", "AXB", "BYA" };
        private int pairIndex, tripleIndex;
        internal string Sequence { get; private set; }
        internal int Completed { get; private set; }
        internal DodgeResult Result { get; private set; }

        internal void Begin(bool finalPhase) =>
            Begin(finalPhase ? Triples[tripleIndex++ % Triples.Length] : Pairs[pairIndex++ % Pairs.Length]);

        internal void Begin(string sequence)
        {
            Sequence = sequence;
            Completed = 0;
            Result = DodgeResult.Waiting;
        }

        internal void Press(char button)
        {
            if (Result != DodgeResult.Waiting) return;
            if (button != Sequence[Completed]) Result = DodgeResult.WrongKey;
            else if (++Completed == Sequence.Length) Result = DodgeResult.Success;
        }

        internal void Expire()
        {
            if (Result == DodgeResult.Waiting) Result = DodgeResult.Late;
        }
    }

    internal sealed class ClassroomDuel : MonoBehaviour
    {
        private const float RoundDuration = 60f;
        [SerializeField, Min(5f)] private float responseDuration = 15f;
        private const float DodgeDuration = .62f;
        private const float DodgeDistance = 1.02f;
        private const float PushDuration = 1.16f;
        private const float PushContact = .47f;
        private const float PunchRecovery = .46f;
        private const float WalkAcceleration = 3.8f;
        private const float WalkDeceleration = 5.2f;
        private const float FrustrationTime = 20f;
        private const float FrustrationDuration = 1.2f;
        private const float FatimahTime = 10f;
        private const float FatimahSpeed = 3.5f;
        private const float PunchClipLength = 2.4f;
        private const float KnockdownDuration = 2.15f;
        private const float KnockdownFloor = .75f;
        private const float EscapeDuration = 7f;
        // The first punches come slowly, so there is time to find the keys.
        private const float FirstCue = 5.2f, CueQuickening = .9f;
        private const float GrabApproachDuration = .55f;
        // Feet far enough apart that only the hands meet.
        private const float PalmDistance = .97f;
        private const float ClashContactTime = .36f;
        private const float ClashReleaseDuration = .94f;
        private const int EscapePresses = 12;
        private const float HitDuration = .38f;
        // Measured from the end of the push: Memet touches the floor, then sits still.
        private const float FallContact = .27f, FallSettle = 1f, FallLift = .13f;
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
        [SerializeField] private Transform reportStart, buRatna;
        [SerializeField] private SwingDoor classroomDoor, officeDoor;
        [SerializeField] private Transform classroomExit, officeEntrance;
        [SerializeField] private CinemachineOrbitalFollow schoolCamera;
        [SerializeField] private string endingScene = ChapterSceneFlow.LevelThreeOpening;
        [SerializeField] private CinemachineCamera duelCamera;
        [SerializeField] private PrologueDialogueCanvas dialogue;
        [SerializeField] private AnimationClip rakaMove;
        [SerializeField] private Animator fatimah;
        [SerializeField] private Transform fatimahEntry, fatimahStop;
        [SerializeField] private RuntimeAnimatorController fatimahWalk;
        [SerializeField] private AnimationClip fatimahRun, fatimahPanic;
        [Header("Animator khusus duel")]
        [SerializeField] private RuntimeAnimatorController ajiDuelController, memetDuelController;
        [SerializeField, Range(1f, 2f)] private float reactionAssist = 1f;
        [Header("Ikon tombol QTE")]
        [SerializeField] private Sprite spaceIcon, gamepadAIcon;
        [SerializeField] private Sprite heartIcon;
        [SerializeField] private GameOverUIController actionFailure;
        [SerializeField, Min(1)] private int maxLives = 4;
        [SerializeField, Min(.1f)] private float ajiWalkSpeed = 1.42f;

        private enum Phase { Intro, Approach, Cue, Recovery, Push, Grab, GrabRelease, Response, Frustration, Ending, Report, Reporting, Complete, GameOver }
        private Phase phase;
        private GameInputActions input;
        private readonly InputActionMap dodgeActions = new InputActionMap("CH2 Dodge");
        private readonly DodgeCombo combo = new DodgeCombo();
        private ActiveInputDeviceTracker devices;
        private bool UsesGamepad => Gamepad.current != null && (devices.Device == null || devices.Device is Gamepad);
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
        private bool pushCompleted, retryFallback, defeatedInGrab;
        private const float CueFeedback = .32f;
        private bool cueResolved;
        private float remaining = RoundDuration, beat, dodge, stagger, response;
        private Vector2 mouseChoice;
        private Vector3 dodgeDirection, walkVelocity;
        private int pattern, streak, selected, beatsLeft, cueIndex;
        private bool calledRaka, askedRaka, exitPrompt, bufferedAdvance, paused, fatimahArrived;
        private PauseMenuUI pauseMenu;
        private int lives, escapePresses, cues;
        private bool frustrationPlayed, punchThrown;
        private float punchTime;
        private NPC.Level03SchoolFollower fatimahFollower;
        private LevelOneView reportView;
        private PlayerMovement reportMovement;
        private PlayerInputHandler reportInput;
        private Transform reportTarget;
        private RuntimeAnimatorController walkController;
        [SerializeField] private UnityEngine.UI.Text advanceHint;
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
        private float ajiStride, memetStride;
        private DuelSound sound;

        private void Awake()
        {
            sound = new DuelSound(gameObject);
            pauseMenu = FindFirstObjectByType<PauseMenuUI>();
            input = new GameInputActions();
            input.Movement.Enable();
            input.QTE.Enable();
            devices = new ActiveInputDeviceTracker();
            BindDodge(0, "buttonWest");
            BindDodge(1, "buttonSouth");
            BindDodge(2, "buttonNorth");
            BindDodge(3, "buttonEast");
            dodgeActions.Enable();
            dialogue.SetVisible(false);
            view = new ClassroomDuelView(transform, maxLives, heartIcon);
            lives = maxLives;
            if (ajiAnimator.isHuman)
                ajiChest = ajiAnimator.GetBoneTransform(HumanBodyBones.Chest) ?? ajiAnimator.GetBoneTransform(HumanBodyBones.Spine);
            ajiPalms = new PalmPushPose(ajiAnimator.transform);
            // Memet's model hides its bones to run lighter; only this fight needs them.
            if (!memet.hasTransformHierarchy) AnimatorUtility.DeoptimizeTransformHierarchy(memet.gameObject);
            memetPalms = new PalmPushPose(memet.transform);
            shots = new ClassroomDuelShots(duelCamera, aji.transform, memet.transform,
                raka != null ? raka.transform : memet.transform, fatimah != null ? fatimah.transform : null, ajiStart.forward, reportStart, buRatna);
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void BindDodge(int index, string gamepadControl)
        {
            char button = DodgeCombo.Buttons[index];
            var action = dodgeActions.AddAction(button.ToString(), InputActionType.Button);
            action.AddBinding("<Gamepad>/" + gamepadControl);
            action.AddBinding("<Keyboard>/" + DodgeCombo.Keys[index]);
            action.performed += _ =>
            {
                // Read presses in event order, including fast taps between rendered frames.
                if (phase == Phase.Cue && !paused && Time.timeScale > 0f && !(pauseMenu && pauseMenu.IsPaused))
                    combo.Press(button);
            };
        }

        private IEnumerator Start()
        {
            // Stage the actors and shoulder camera before the loading wipe uncovers the classroom.
            bool introPlayed = LibraryStoryScenes.ConsumeClassroomIntro(gameObject.scene);
            PlaceAji(ajiStart);
            memet.transform.SetPositionAndRotation(memetStart.position, memetStart.rotation);
            ajiAnimator.SetFloat(Speed, 0f);
            ajiAnimator.SetBool(Grounded, true);
            memet.applyRootMotion = false;
            memet.runtimeAnimatorController = memetDuelController;
            if (introPlayed) SetMemetPose("Bouncing Fight Idle");
            shots.Update(ClassroomDuelShots.Shot.Duel, 0f);
            while (LoadingScreenController.Instance != null && LoadingScreenController.Instance.IsLoading)
                yield return null;
            SetState(GameState.Cinematic);
            if (!introPlayed && LibraryStoryScenes.TryStartDuelIntro(gameObject.scene)) yield break;
            BullyingGame.Audio.StoryMusic.SetTheme(introPlayed
                ? BullyingGame.Audio.StoryMusic.Theme.Fight : BullyingGame.Audio.StoryMusic.Theme.Threat);
            yield return null;
            if (!introPlayed)
            {
                yield return Say("Aji", "Met, tugasmu tanggung jawabmu. Radit juga punya tugas sendiri.");
                yield return Say("Memet", "Apa-apaan, Ji? Kamu mau cari ribut?");
                yield return Say("Aji", "Aku cuma mau Radit bisa ngerjain tugasnya sendiri.");
            }
            var assets = Level03PresentationAssets.Load();
            if (assets != null && assets.ActionCard != null)
            {
                var intro = new WordPuzzleIntro(transform, assets.ActionCard, assets.SpeakerFont, assets.ObjectiveFont,
                    "Hindari pukulan Memet.\nTekan kombinasi tombol sebelum waktu habis.\n<color=#FFD34A>Ikuti huruf yang muncul di layar. Urutannya selalu berubah.</color>\nSaat Fatimah datang, dekati pintu.", actionCard: true);
                try { yield return intro.Play(); }
                finally { intro.Dispose(); }
            }
            ajiAnimator.applyRootMotion = false;
            walkController = ajiAnimator.runtimeAnimatorController;
            ajiAnimator.runtimeAnimatorController = ajiDuelController;
            StopAji();
            shot = ClassroomDuelShots.Shot.Duel;
            SetMemetPose("Bouncing Fight Idle");
            view.Show(true);
            BullyingGame.Audio.StoryMusic.SetTheme(BullyingGame.Audio.StoryMusic.Theme.Fight);
            // Keep the round clock and hit detection idle until the player can see the arena.
            view.Status(remaining, "Bersiap untuk menghindar", "", false);
            for (int count = 2; count > 0; count--)
            {
                view.Countdown(count);
                yield return new WaitForSeconds(1f);
            }
            view.Countdown(0);
            bufferedAdvance = false;
            BeginApproach(.35f);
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
                    sound.Pause(paused);
                    ajiAnimator.speed = memet.speed = paused ? 0f : 1f;
                }
                if (paused) return;
            }
            if (chestOffsetApplied && ajiChest != null)
            {
                ajiChest.localRotation = ajiChestRest;
                chestOffsetApplied = false;
            }
            if (phase == Phase.GameOver)
            {
                if (retryFallback && input.Movement.Interact.WasPressedThisFrame()) RetryDuel();
                return;
            }
            if (phase == Phase.Complete) return;
            if (phase == Phase.Report)
            {
                UpdateReport();
                return;
            }
            if (phase == Phase.Intro || phase == Phase.Frustration || phase == Phase.Ending || phase == Phase.Reporting)
            {
                if (StoryInput.TalkPressed) bufferedAdvance = true;
                return;
            }

            if (pauseMenu == null && input.Movement.Pause.WasPressedThisFrame())
            {
                paused = !paused;
                sound.Pause(paused);
                ajiAnimator.speed = memet.speed = paused ? 0f : 1f;
                SetState(paused ? GameState.Paused : phase == Phase.Response ? GameState.Quest :
                    phase == Phase.Grab || phase == Phase.GrabRelease ? GameState.QTE : GameState.Playing);
                if (paused) view.Status(remaining, "Dijeda", $"[{InputPromptResolver.Label(input.Movement.Pause, devices.Device)}] Lanjut", false);
            }
            if (paused) return;

            float dt = Time.deltaTime;
            ajiPoseTime = Mathf.Max(0f, ajiPoseTime - dt);
            if (phase == Phase.Response)
            {
                UpdateResponse(Time.unscaledDeltaTime);
                return;
            }

            // The last struggle has no round clock, only its own ring.
            if (phase == Phase.Grab || phase == Phase.GrabRelease)
            {
                hitTime = Mathf.Max(0f, hitTime - dt);
                feedbackTime -= dt;
                if (phase == Phase.Grab) UpdateGrab(dt);
                else UpdateGrabRelease(dt);
                return;
            }

            remaining = Mathf.Max(0f, remaining - dt);
            if (!frustrationPlayed && remaining <= FrustrationTime)
            {
                remaining = FrustrationTime;
                if (phase != Phase.Push && phase != Phase.Cue && ajiPoseTime <= 0f)
                {
                    StartCoroutine(PlayFrustration());
                    return;
                }
            }
            hitTime = Mathf.Max(0f, hitTime - dt);
            feedbackTime -= dt;
            if (remaining <= FatimahTime && !fatimahArrived && fatimah != null)
            {
                // Hold the clock until the current exchange ends, so nobody is mid-swing when she runs in.
                remaining = FatimahTime;
                if ((phase == Phase.Approach || phase == Phase.Recovery) && beatsLeft == 0 &&
                    stagger <= 0f && dodge <= 0f && ajiPoseTime <= 0f)
                {
                    StartCoroutine(BringFatimahIn());
                    return;
                }
            }
            if (remaining <= 0f && phase != Phase.Cue && stagger <= 0f)
            {
                StartCoroutine(FinalStruggle());
                return;
            }
            if (phase == Phase.Push)
            {
                UpdatePush(dt);
                view.Status(remaining, "Ambil jarak dari Memet.", "Memet mundur.", false);
                return;
            }
            MoveAji(dt);

            bool interact = input.Movement.Interact.WasPressedThisFrame();
            if (remaining <= 10f)
            {
                exitPrompt = phase != Phase.Cue && stagger <= 0f && HorizontalDistance(aji.transform.position, safeSpot.position) <= 1.1f;
                if (exitPrompt && interact)
                {
                    StartCoroutine(FinalStruggle());
                    return;
                }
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
            if (phase == Phase.Ending) return;
            view.TrackExit(remaining <= FrustrationTime ? safeSpot.position : (Vector3?)null,
                HorizontalDistance(aji.transform.position, safeSpot.position));
            string goal = remaining <= 10f ? "Temui Fatimah dekat pintu." :
                remaining <= FrustrationTime ? "Bertahan sambil mendekati pintu." : "Jaga jarak dari Memet.";
            bool push = !exitPrompt && CanPush();
            string action = exitPrompt || push || phase == Phase.Cue ? "" :
                feedbackTime > 0f ? feedback : "Gerak untuk jaga jarak";
            view.Status(remaining, goal, action, false);
            if (exitPrompt) view.ShowExit();
            else if (push) view.ShowPush();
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
            if (phase == Phase.Cue && !cueResolved)
            {
                if (beat - dt <= CueFeedback) combo.Expire();
                if (combo.Result != DodgeResult.Waiting)
                {
                    cueResolved = true;
                    sound.Play(dodgeSide > 0 ? "Swing1" : "Swing2", .8f);
                    // Bring the punch to contact in sync with the last key and the dodge animation.
                    if (beat > CueFeedback + dt)
                    {
                        float left = Mathf.Min(1f, beat / punchTime);
                        if (!punchThrown) ThrowPunch();
                        memet.SetFloat(PunchSpeed, PunchClipLength * .5f * left / CueFeedback);
                        beat = CueFeedback;
                    }
                    if (combo.Result == DodgeResult.Success)
                    {
                        dodge = DodgeDuration;
                        dodgeDirection = actor.right * dodgeSide;
                        sound.Step(.6f, 1.12f);
                        SetAjiPose(dodgeSide > 0 ? "Dodge Cross Right" : "Dodge Cross Left", DodgeDuration);
                    }
                }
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
            if (dodge <= 0f && sound.Walked(ref ajiStride, Flat(actor.position - before).magnitude, .62f)) sound.Step(.42f);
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
                        if (sound.Walked(ref memetStride, motion.magnitude, .66f)) sound.Step(.34f, .86f);
                        SetMemetPose("Walk");
                    }
                    return;
                }
                memetApproachSpeed = 0f;
                SetMemetPose("Bouncing Fight Idle");
                if (beat <= 0f)
                {
                    beatsLeft = remaining > 50f ? 1 : remaining > 20f ? (pattern % 2 == 0 ? 1 : 2) :
                        (pattern % 3 == 2 ? 3 : 2);
                    cueIndex = 0;
                    BeginCue();
                }
                return;
            }
            if (phase == Phase.Cue)
            {
                if (beat <= 0f)
                {
                    ResolveBeat();
                    if (phase == Phase.Ending) return;
                    view.HideDodgePrompt();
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
                else
                {
                    if (!punchThrown && beat <= punchTime) ThrowPunch();
                    ShowDodgePrompt();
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
            combo.Begin(remaining <= FrustrationTime);
            cueResolved = false;
            dodgeSide = (pattern + cueIndex) % 2 == 0 ? 1 : -1;
            float seconds = combo.Sequence.Length == 3 ? 2.6f : remaining > 50f ? 2.4f : 2f;
            punchTime = seconds * reactionAssist + CueFeedback;
            // Extra time is spent before the swing, so the punch itself never turns into slow motion.
            cueDuration = Mathf.Max(seconds, FirstCue - CueQuickening * cues++) * reactionAssist + CueFeedback;
            beat = cueDuration;
            punchThrown = false;
            shot = ClassroomDuelShots.Shot.Dodge;
            ShowDodgePrompt();
            if (beat <= punchTime) ThrowPunch();
            else SetMemetPose("Bouncing Fight Idle");
        }

        private void ThrowPunch()
        {
            punchThrown = true;
            memet.SetFloat(PunchSpeed, PunchClipLength * .5f / punchTime);
            SetMemetPose(dodgeSide > 0 ? "Cross Right" : "Cross Left", true);
        }

        private void ResolveBeat()
        {
            combo.Expire();
            if (combo.Result == DodgeResult.Success)
            {
                consecutiveHits = 0;
                streak = Mathf.Min(streak + 1, 2);
                Feedback(streak == 2 ? "Dua hindaran bersih!" : "Hindaran bersih.");
            }
            else
            {
                consecutiveHits++;
                string reason = combo.Result == DodgeResult.WrongKey ? "Kombinasi keliru!" : "Waktu habis!";
                TakeHit(reason + " Aji terkena pukulan.", consecutiveHits >= 2);
            }
        }

        private void TakeHit(string message, bool heavy = false, bool deferEnding = false)
        {
            streak = 0;
            dodge = 0f;
            lives--;
            defeatedInGrab = lives == 0 && phase == Phase.GrabRelease;
            hitTime = HitDuration;
            hitDirection = Flat(aji.transform.position - memet.transform.position).normalized;
            stagger = heavy ? .93f : .68f;
            SetAjiPose(heavy ? "Receive Punch To The Face" : "Hit Reaction", stagger);
            if (phase == Phase.GrabRelease) sound.Play("Push", .9f);
            else sound.Play(heavy || lives == 0 ? "HitHeavy" : "Hit", 1f);
            shots.Impact();
            view.SetLives(lives);
            Feedback(message);
            if (lives == 0 && !deferEnding) Finish();
        }

        // Fatimah is at the door. Memet grabs Aji one last time, and pushing free ends the fight.
        private IEnumerator FinalStruggle()
        {
            phase = Phase.Ending;
            hitTime = 0f;
            memetRecoveryTime = 0f;
            StopAji();
            SetMemetPose("Bouncing Fight Idle");
            view.HideDodgePrompt();
            view.TrackExit(null, 0f);
            view.Impact(null, 0f);
            view.Show(false);
            SetState(GameState.Cinematic);
            if (fatimahArrived) yield return Say("Fatimah", "Ayo, Ji! Kita cari Bu Ratna.");
            StageStruggle();
            yield return Say("Memet", "Mau ke mana, Ji? Urusan kita belum selesai!");
            BeginGrab();
        }

        // The cut to Memet hides the step to the open floor beside the door.
        private void StageStruggle()
        {
            PlaceAji(ajiEnding);
            memet.transform.SetPositionAndRotation(memetEnding.position, memetEnding.rotation);
            shots.Align(memetEnding.position - ajiEnding.position);
            shots.Cut();
        }

        private void BeginGrab()
        {
            phase = Phase.Grab;
            shot = ClassroomDuelShots.Shot.Grab;
            SetFace(aji, NPC.FaceMood.Panik);
            SetFace(memet, NPC.FaceMood.Marah);
            grabOrigin = memet.transform.position;
            Vector3 toAji = Flat(aji.transform.position - grabOrigin);
            grabTarget = grabOrigin + toAji.normalized * Mathf.Max(0f, toAji.magnitude - PalmDistance);
            escapeTime = 0f;
            escapePresses = 0;
            dodge = 0f;
            StopAji();
            SetMemetPose("Walk");
            view.Show(true);
            SetState(GameState.QTE);
            view.Status(-1f, "Dorong Memet supaya lepas!", "", false);
            ShowEscapePrompt(0f);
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
                sound.Play("Grab", 1f);
                SetAjiPose("Push Contest", EscapeDuration * reactionAssist);
                SetMemetPose("Push Contest");
            }
            if (escapeTime >= GrabApproachDuration)
            {
                float effort = Mathf.Sin((escapeTime - GrabApproachDuration) * 8f);
                ajiAnimator.SetFloat(PushEffort, .47f + effort * .08f);
                memet.SetFloat(PushEffort, .47f - effort * .08f);
                if (timer < 1f && input.QTE.Tap.WasPressedThisFrame())
                {
                    escapePresses++;
                    sound.Play("Tug", .75f, escapePresses % 2 == 0 ? .94f : 1.06f);
                }
            }

            view.Status(-1f, "Dorong Memet supaya lepas!", "", false);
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
                    sound.Play("Push", .9f);
                    SetMemetPose("Fall", true);
                    SetFace(memet, NPC.FaceMood.Kaget);
                }
                else TakeHit("Aji terdorong mundur dan kehilangan satu nyawa.", deferEnding: true);
            }
            float span = ClashReleaseDuration - ClashContactTime;
            float start = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((previous - ClashContactTime) / span));
            float end = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((releaseTime - ClashContactTime) / span));
            Vector3 step = releaseDirection * (releaseDistance * (end - start));
            if (escapeWon) memet.transform.position += step;
            else aji.Move(step);

            view.Status(-1f, escapeWon ? "Aji lepas!" : "Belum lepas!", escapeWon ? "" : feedback, false);
            if (releaseTime < (escapeWon ? ClashReleaseDuration : ClashReleaseDuration + .9f)) return;
            if (lives == 0 || escapeWon) { Finish(); return; }
            // Still held: try again from the same spot.
            SetMemetPose("Bouncing Fight Idle");
            StageStruggle();
            BeginGrab();
        }

        private void ShowDodgePrompt()
        {
            float timeLeft = Mathf.Clamp01((beat - CueFeedback) / (cueDuration - CueFeedback));
            view.DodgePrompt(combo, timeLeft, UsesGamepad);
        }

        private void ShowEscapePrompt(float elapsed)
        {
            view.EscapePrompt(UsesGamepad ? "A" : "Spasi", escapePresses, EscapePresses, elapsed,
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
            // Stop at arm's length: closer than this and their heads meet before their hands do.
            float gap = HorizontalDistance(pushStart, aji.transform.position) - PalmDistance;
            pushAjiMotion = away * Mathf.Clamp(gap / PushContact, -1.6f, 3.2f);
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
            if (previous < PushContact && pushTime >= PushContact)
            {
                sound.Play("Push", .8f);
                SetMemetPose("Step Back", true);
            }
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
            response = responseDuration * reactionAssist;
            mouseChoice = Vector2.zero;
            StopAji();
            SetMemetPose("Bouncing Fight Idle");
            SetState(GameState.Quest);
            view.Status(remaining, "Minta bantuan Raka.", UsesGamepad ? "Gerakkan stik • [A] Pilih" : "Geser mouse atau tekan arah • [E] Pilih", false);
            view.SetChoices(new[] { "Rak, tolong bantu. Met, kita berhenti dulu.", "Aku perlu menjauh dulu.", "Kamu yang mulai, Met." });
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
            view.Highlight(selected, response / (responseDuration * reactionAssist));
            bool confirm = StoryInput.TalkPressed;
            if (!confirm && response > 0f) return;
            calledRaka = confirm && selected == 0;
            view.SetChoices(null);
            BeginApproach(calledRaka ? 2.1f : .7f);
            if (calledRaka) StartCoroutine(MoveRakaIn(.6f, .45f));
            Feedback(calledRaka ? "Raka siap membantu." : "Jaga ruang untuk mundur.");
            SetState(GameState.Playing);
        }

        // Either Aji is down, or he has pushed free and Memet is on the floor.
        private void Finish()
        {
            phase = Phase.Ending;
            shot = lives == 0 ? ClassroomDuelShots.Shot.Knockdown : ClassroomDuelShots.Shot.Fallen;
            view.HideDodgePrompt();
            view.EscapePrompt(null, 0, 0, 0f);
            view.TrackExit(null, 0f);
            if (lives > 0)
            {
                view.Impact(null, 0f);
                view.Show(false);
                BullyingGame.Audio.StoryMusic.SetTheme(BullyingGame.Audio.StoryMusic.Theme.Threat);
            }
            else
            {
                SetMemetPose("Bouncing Fight Idle");
                view.HideBattlePrompts();
            }
            SetState(GameState.Cinematic);
            StartCoroutine(EndScene());
        }

        private bool RetryDuel() => LibraryStoryScenes.LoadDuel(gameObject.scene.name, true);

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
                SetAjiPose("Stunned", KnockdownDuration);
                yield return new WaitForSeconds(KnockdownFloor);
                sound.Play("Fall", 1f);
                yield return new WaitForSeconds(KnockdownDuration - HitDuration - KnockdownFloor);
                phase = Phase.GameOver;
                BullyingGame.Audio.StoryMusic.SetTheme(BullyingGame.Audio.StoryMusic.Theme.None);
                SetState(GameState.GameOver);
                view.Show(false);
                if (UnityEngine.EventSystems.EventSystem.current == null)
                {
                    var events = new GameObject("Duel EventSystem", typeof(UnityEngine.EventSystems.EventSystem),
                        typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
                    events.transform.SetParent(transform, false);
                }
                string hint = defeatedInGrab
                    ? "Saat Memet mencengkeram Aji, tekan A atau Spasi berulang kali untuk melepaskan diri."
                    : "Tekan kombinasi tombol sebelum waktu habis.";
                retryFallback = !actionFailure || !actionFailure.TryShow(QuestFailureType.Action,
                    QuestFailureReason.AttemptsExhausted, RetryDuel, hint);
                if (retryFallback)
                {
                    view.Show(true);
                    view.Status(remaining, "Aksi gagal", $"[{StoryInput.InteractKey}] Coba lagi", false);
                }
                yield break;
            }
            hitTime = 0f;
            StopAji();
            // Out of the fight stance, so he talks with his arms down.
            ajiAnimator.runtimeAnimatorController = walkController;
            ajiAnimator.SetBool(Grounded, true);
            ajiAnimator.SetFloat(Speed, 0f);
            SetFace(aji, NPC.FaceMood.Khawatir);
            SetFace(raka, NPC.FaceMood.Khawatir);
            SetFace(fatimah, NPC.FaceMood.Khawatir);
            // The clip is already running; the thump lands with it.
            Vector3 floor = memet.transform.position;
            for (float t = 0f; t < FallContact; t += Time.deltaTime)
            {
                // Sitting, the body reaches lower than the feet did.
                memet.transform.position = floor + Vector3.up * (FallLift * Mathf.Clamp01(t / FallContact));
                yield return null;
            }
            memet.transform.position = floor + Vector3.up * FallLift;
            sound.Play("Fall", .8f);
            yield return new WaitForSeconds(FallSettle);

            // Raka stays with Memet, as he does in the next chapter. Aji and Fatimah go for help.
            Vector3 beside = rakaEnding.position;
            raka.transform.position = beside + Flat(beside - memet.transform.position).normalized * 1.3f;
            yield return MoveRakaTo(beside, .8f);
            raka.transform.rotation = Quaternion.LookRotation(Flat(memet.transform.position - beside));
            yield return Say("Raka", calledRaka ? "Udah, Met. Cukup! Biar aku temani kamu di sini." : "Cukup, Met! Kamu nggak apa-apa?");
            SetFace(memet, NPC.FaceMood.Marah);
            yield return Say("Memet", "Nggak usah ikut campur, Rak. Aku nggak apa-apa.");
            yield return Say("Aji", "Aku nggak mau berantem, Met. Aku cuma mau lepas.");
            yield return Say("Fatimah", "Ji, ayo! Kita harus lapor ke Bu Ratna sekarang.");
            yield return Say("Aji", "Ayo, Fat. Bu Ratna harus tahu.");

            BringFatimahAlong();

            BeginReportWalk();
            var from = aji.transform.rotation;
            var towardDoor = Quaternion.LookRotation(Flat(classroomExit.position - aji.transform.position));
            for (float t = 0f; t < .42f && phase == Phase.Report; t += Time.deltaTime)
            {
                if (input.Movement.Move.ReadValue<Vector2>().sqrMagnitude > .01f) yield break;
                aji.transform.rotation = Quaternion.Slerp(from, towardDoor, Mathf.SmoothStep(0f, 1f, t / .4f));
                yield return null;
            }
        }

        private void BeginReportWalk()
        {
            buRatna.gameObject.SetActive(true);
            reportMovement = aji.GetComponent<PlayerMovement>();
            reportInput = aji.GetComponent<PlayerInputHandler>();
            reportMovement.enabled = reportInput.enabled = true;
            var heading = Flat(classroomExit.position - aji.transform.position);
            schoolCamera.HorizontalAxis.Value = Mathf.Atan2(heading.x, heading.z) * Mathf.Rad2Deg;
            schoolCamera.VerticalAxis.Value = schoolCamera.VerticalAxis.Center;
            schoolCamera.GetComponent<CinemachineCamera>().PreviousStateIsValid = false;
            duelCamera.enabled = false;
            reportView = gameObject.AddComponent<LevelOneView>();
            reportView.EnableStoryQuestHud(aji.transform, Level03PresentationAssets.Load()?.ObjectiveBackground);
            Level03PresentationAssets.ConfigureScreenPrompt(reportView);
            phase = Phase.Report;
            SetState(GameState.Playing);
            reportView.SetGameplayVisible(true);
            GuideReport(classroomExit, "Bergegas keluar kelas bersama Fatimah.");
        }

        private void GuideReport(Transform target, string objective)
        {
            if (reportTarget == target) return;
            reportTarget = target;
            reportView.ShowStoryObjective(objective, target);
        }

        // Markers sit on the approach side of each doorway, on the walkable surface.
        // Use the closed doorway centre so swinging the door never advances the quest.
        private static bool CrossedDoor(Vector3 position, SwingDoor door, Transform approach, bool crossed)
        {
            var centre = door.DoorwayPosition;
            var delta = Flat(position - centre);
            if (delta.sqrMagnitude > 3f * 3f) return crossed;
            door.Open();
            var distance = Vector3.Dot(delta, Flat(centre - approach.position).normalized);
            return crossed ? distance > -.35f : distance > .35f;
        }

        private void UpdateReport()
        {
            if (Time.timeScale <= 0f) return;
            var position = aji.transform.position;
            bool outsideClass = CrossedDoor(position, classroomDoor, classroomExit, reportTarget != classroomExit);
            bool inOffice = CrossedDoor(position, officeDoor, officeEntrance, reportTarget == buRatna);
            if (inOffice) GuideReport(buRatna, "Dekati Bu Ratna dan laporkan kejadian tadi.");
            else if (outsideClass) GuideReport(officeEntrance, "Bergegas ke ruang guru bersama Fatimah.");
            else GuideReport(classroomExit, "Bergegas keluar kelas bersama Fatimah.");

            Vector3 toTeacher = Flat(buRatna.position - position);
            if (inOffice && toTeacher.sqrMagnitude > .001f)
                buRatna.rotation = Quaternion.RotateTowards(buRatna.rotation, Quaternion.LookRotation(-toTeacher), 200f * Time.deltaTime);
            bool near = inOffice && toTeacher.sqrMagnitude <= 1.85f * 1.85f &&
                (!Physics.Linecast(position + Vector3.up * 1.3f, buRatna.position + Vector3.up * 1.3f,
                    out var hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                    hit.transform.IsChildOf(buRatna));
            reportView.SetStoryScreenPrompt(UsesGamepad ? "A" : "E", near ? "Lapor ke Bu Ratna" : null);
            if (near && StoryInput.TalkPressed)
                StartCoroutine(ReportToTeacher());
        }

        private IEnumerator ReportToTeacher()
        {
            phase = Phase.Reporting;
            reportInput.enabled = reportMovement.enabled = false;
            SetState(GameState.Cinematic);
            reportView.SetGameplayVisible(false);
            ajiAnimator.SetFloat(Speed, 0f);
            shot = ClassroomDuelShots.Shot.Report;
            shots.Cut();
            // Cut to the conversation; a blend would sweep the camera across their heads.
            var brain = CinemachineBrain.GetActiveBrain(0);
            var blend = brain ? brain.DefaultBlend : default;
            if (brain) brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0f);
            duelCamera.enabled = true;
            BullyingGame.Audio.StoryMusic.SetTheme(BullyingGame.Audio.StoryMusic.Theme.Home);
            PlaceAjiBeforeTeacher();
            PlaceFatimahAsWitness();
            SetFace(buRatna, NPC.FaceMood.Khawatir);
            var heading = Flat(buRatna.position - aji.transform.position);
            if (heading.sqrMagnitude < .001f) heading = reportStart.forward;
            var from = aji.transform.rotation;
            var teacherFrom = buRatna.rotation;
            for (float t = 0; t < .4f; t += Time.deltaTime)
            {
                float turn = Mathf.SmoothStep(0, 1, t / .4f);
                aji.transform.rotation = Quaternion.Slerp(from, Quaternion.LookRotation(heading), turn);
                buRatna.rotation = Quaternion.Slerp(teacherFrom, Quaternion.LookRotation(-heading), turn);
                yield return null;
            }
            aji.transform.rotation = Quaternion.LookRotation(heading);
            buRatna.rotation = Quaternion.LookRotation(-heading);
            if (brain) brain.DefaultBlend = blend;
            yield return Say("Aji", "Bu, tadi Memet mengambil kacamata Radit dan memaksa Radit mengerjakan tugasnya.");
            yield return Say("Aji", "Kacamatanya sudah saya kembalikan. Tapi Memet marah, lalu kami bertengkar di kelas.");
            yield return Say("Fatimah", "Saya lihat sendiri, Bu. Memet memegangi Aji. Aji mendorong supaya lepas, terus Memet jatuh.");
            yield return Say("Bu Ratna", "Terima kasih kalian langsung cerita. Kalian berdua aman? Memet bagaimana?");
            yield return Say("Aji", "Kami aman, Bu. Memet ditemani Raka di kelas. Saya khawatir dia mengganggu Radit lagi.");
            SetFace(buRatna, NPC.FaceMood.Tegas);
            SetFace(aji, NPC.FaceMood.Lega);
            SetFace(fatimah, NPC.FaceMood.Lega);
            yield return Say("Bu Ratna", "Ibu akan lihat keadaan Memet dulu, lalu bicara dengan dia dan Radit secara terpisah. Ibu juga akan mendampingi kalian saat pulang.");
            yield return Say("Bu Ratna", "Kalau temanmu diancam, jangan membalas. Ajak dia ke tempat aman dan segera panggil guru.");

            phase = Phase.Complete;
            SetState(GameState.Result);
            bool saved = Campaign.CampaignCheckpoint.AcceptChapterTwo();
            Campaign.ChapterClosingTransition.PlaySummary(2, choice =>
            {
                if (!saved && !Campaign.CampaignCheckpoint.AcceptChapterTwo()) return false;
                saved = true;
                return choice switch
                {
                    ChapterChoice.Menu => ChapterSceneFlow.Load("01_MainMenu"),
                    ChapterChoice.Replay => LibraryStoryScenes.PlayFromBeginning(),
                    _ => ChapterSceneFlow.ContinueOrStart(endingScene)
                };
            });
        }

        private IEnumerator PlayFrustration()
        {
            frustrationPlayed = true;
            phase = Phase.Frustration;
            dodge = stagger = hitTime = 0f;
            memetRecoveryTime = 0f;
            StopAji();
            view.HideDodgePrompt();
            view.TrackExit(null, 0f);
            view.Show(false);
            SetState(GameState.Cinematic);
            SetMemetPose("Frustration Swing", true);
            sound.Play("Swing2", .7f, .9f);
            yield return Say("Memet", "Udah, Ji! Kenapa semua jadi nyalahin aku?!", FrustrationDuration);

            view.Show(true);
            BeginApproach(.45f);
            SetState(GameState.Playing);
        }

        private IEnumerator Say(string speaker, string line, float minimumDuration = 0f)
        {
            bufferedAdvance = false;
            if (phase == Phase.Reporting)
            {
                // The first line shows where everyone stands; after that the camera faces whoever speaks.
                var next = !reportOpened ? ClassroomDuelShots.Shot.Report :
                    speaker == "Bu Ratna" ? ClassroomDuelShots.Shot.Teacher : ClassroomDuelShots.Shot.Witnesses;
                if (next != shot) shots.Cut();
                shot = next;
                reportOpened = true;
            }
            else shot = speaker switch
            {
                "Aji" => ClassroomDuelShots.Shot.Aji,
                "Memet" => memetPose == "Fall" ? ClassroomDuelShots.Shot.Fallen : ClassroomDuelShots.Shot.Memet,
                "Fatimah" => ClassroomDuelShots.Shot.Fatimah,
                _ => memetPose == "Fall" ? ClassroomDuelShots.Shot.Beside : ClassroomDuelShots.Shot.Raka
            };
            foreach (string page in DialogueReading.Pages(line))
                yield return DialogueReading.ReadPage(page, ready =>
                {
                    bufferedAdvance = false;
                    dialogue.ShowLine(speaker, page);
                    dialogue.ShowNextHint(ready);
                }, () => bufferedAdvance, minimumDuration);
            dialogue.SetVisible(false);
        }

        // Fatimah hears the fight from the corridor, bursts through the door and shouts for Aji.
        private IEnumerator BringFatimahIn()
        {
            fatimahArrived = true;
            phase = Phase.Frustration;
            hitTime = 0f;
            memetRecoveryTime = 0f;
            StopAji();
            SetMemetPose("Bouncing Fight Idle");
            view.HideDodgePrompt();
            view.TrackExit(null, 0f);
            view.Show(false);
            SetState(GameState.Cinematic);

            var actor = fatimah.transform;
            Vector3 start = fatimahEntry.position, end = FatimahStop(start), run = Flat(end - start);
            Vector3 door = classroomDoor.DoorwayPosition;
            door.y = end.y;
            actor.SetPositionAndRotation(start, Quaternion.LookRotation(run));
            fatimah.applyRootMotion = false;
            fatimah.gameObject.SetActive(true);
            var face = fatimah.GetComponentInChildren<NPC.FaceController>(true);
            if (face) face.SetMood(NPC.FaceMood.Kaget);
            var moves = PlayFatimah();

            shot = ClassroomDuelShots.Shot.FatimahEntry;
            shots.FrameEntry(door, FatimahEye(end, run.normalized));
            shots.Cut();
            classroomDoor.Open();

            float distance = run.magnitude, travelled = 0f, stride = 0f, speed = FatimahSpeed;
            bool shouted = false;
            while (travelled < distance)
            {
                // Brake over the last half metre instead of stopping dead.
                speed = Mathf.Lerp(1.1f, FatimahSpeed, Mathf.Clamp01((distance - travelled) / .55f));
                float step = Mathf.Min(speed * Time.deltaTime, distance - travelled);
                travelled += step;
                Vector3 position = start + run.normalized * travelled;
                // The classroom floor sits one step above the corridor.
                float inside = Vector3.Dot(position - door, run.normalized);
                position.y = Mathf.Lerp(start.y, end.y, Mathf.SmoothStep(0f, 1f, (inside + .75f) / .5f));
                actor.position = position;
                if (sound.Walked(ref stride, step, .95f)) sound.Step(Mathf.Lerp(.5f, 1f, travelled / distance), 1.08f);
                if (!shouted && inside > -.2f)
                {
                    shouted = true;
                    ShoutFatimah();
                }
                shots.PushEntry(Mathf.SmoothStep(0f, 1f, inside / 1.6f));
                yield return null;
            }
            if (!shouted) ShoutFatimah();

            var from = actor.rotation;
            var toAji = Flat(aji.transform.position - actor.position);
            var facing = toAji.sqrMagnitude > .02f ? Quaternion.LookRotation(toAji) : from;
            // Stay readable from the camera even when Aji is far to one side.
            facing = Quaternion.RotateTowards(from, facing, 32f);
            if (moves.IsValid()) moves.GetInput(1).Play();
            bufferedAdvance = false;
            for (float t = 0f; t < .4f || (sound.Speaking && !bufferedAdvance); t += Time.deltaTime)
            {
                float blend = Mathf.SmoothStep(0f, 1f, t / .3f);
                actor.rotation = Quaternion.Slerp(from, facing, blend);
                if (moves.IsValid())
                {
                    moves.SetInputWeight(0, 1f - blend);
                    moves.SetInputWeight(1, blend);
                }
                shots.PushEntry(1f);
                yield return null;
            }
            sound.StopVoice();
            dialogue.SetVisible(false);
            if (face) face.SetMood(NPC.FaceMood.Takut);

            view.Show(true);
            shots.Cut();
            BeginApproach(.9f);
            Feedback("Fatimah menunggu di pintu!");
            SetState(GameState.Playing);
        }

        private void ShoutFatimah()
        {
            float seconds = sound.Speak("Voice/Level02Duel/01-Fatimah");
            dialogue.ShowLine("Fatimah", "AJI! Sini, cepat! Lewat pintu ini!", seconds);
            dialogue.ShowNextHint(false);
        }

        // Leave room when Aji or Memet already stands near the door.
        private Vector3 FatimahStop(Vector3 start)
        {
            Vector3 end = fatimahStop.position, back = Flat(start - end).normalized;
            for (int i = 0; i < 6 && (HorizontalDistance(end, aji.transform.position) < .95f ||
                HorizontalDistance(end, memet.transform.position) < .95f); i++)
                end += back * .15f;
            return end;
        }

        // Use the side of the doorway that Aji and Memet are not blocking.
        private Vector3 FatimahEye(Vector3 stop, Vector3 inward)
        {
            Vector3 right = Vector3.Cross(Vector3.up, inward);
            Vector3 best = stop;
            float clearance = -1f;
            foreach (float side in new[] { -.95f, .15f, -2.1f })
            {
                Vector3 eye = stop + inward * 2.75f + right * side + Vector3.up * 1.5f;
                float room = Mathf.Min(SightDistance(aji.transform.position, eye, stop), SightDistance(memet.transform.position, eye, stop));
                if (room <= clearance + .15f) continue;
                clearance = room;
                best = eye;
            }
            return best;
        }

        private static float SightDistance(Vector3 point, Vector3 eye, Vector3 target)
        {
            Vector3 line = Flat(target - eye), offset = Flat(point - eye);
            float along = Mathf.Clamp01(Vector3.Dot(offset, line) / line.sqrMagnitude);
            return (offset - line * along).magnitude;
        }

        private AnimationMixerPlayable PlayFatimah()
        {
            if (fatimahRun == null || fatimahPanic == null) return default;
            fatimahGraph = PlayableGraph.Create("Fatimah runs into the classroom");
            var mixer = AnimationMixerPlayable.Create(fatimahGraph, 2);
            var run = AnimationClipPlayable.Create(fatimahGraph, fatimahRun);
            var panic = AnimationClipPlayable.Create(fatimahGraph, fatimahPanic);
            // Held until she stops, so both hands fly up with the shout.
            panic.SetTime(1.5f);
            panic.SetSpeed(.85f);
            panic.Pause();
            fatimahGraph.Connect(run, 0, mixer, 0);
            fatimahGraph.Connect(panic, 0, mixer, 1);
            mixer.SetInputWeight(0, 1f);
            AnimationPlayableOutput.Create(fatimahGraph, "Fatimah", fatimah).SetSourcePlayable(mixer);
            fatimahGraph.Play();
            return mixer;
        }

        private void BringFatimahAlong()
        {
            if (!fatimahArrived || fatimah == null) return;
            if (fatimahGraph.IsValid()) fatimahGraph.Destroy();
            if (fatimahWalk) fatimah.runtimeAnimatorController = fatimahWalk;
            var agent = fatimah.GetComponent<UnityEngine.AI.NavMeshAgent>();
            if (!agent) agent = fatimah.gameObject.AddComponent<UnityEngine.AI.NavMeshAgent>();
            agent.radius = .3f;
            agent.speed = 6.2f;
            agent.acceleration = 15f;
            agent.angularSpeed = 420f;
            agent.stoppingDistance = .5f;
            fatimahFollower = fatimah.gameObject.AddComponent<NPC.Level03SchoolFollower>();
            fatimahFollower.Follow(aji.transform, new Vector3(.75f, 0f, -1.15f));
        }

        // She saw it happen, so she stands with Aji while he tells Bu Ratna.
        // The player may start the report from behind the desk. During the cut, stand Aji on the open side.
        private void PlaceAjiBeforeTeacher()
        {
            Vector3 wanted = buRatna.position + Flat(reportStart.position - buRatna.position).normalized * 1.55f;
            if (!UnityEngine.AI.NavMesh.SamplePosition(wanted, out var floor, 1f, UnityEngine.AI.NavMesh.AllAreas)) return;
            aji.enabled = false;
            aji.transform.position = new Vector3(floor.position.x, aji.transform.position.y, floor.position.z);
            aji.enabled = true;
        }

        private void PlaceFatimahAsWitness()
        {
            if (!fatimahFollower) return;
            fatimahFollower.enabled = false;
            fatimah.GetComponent<UnityEngine.AI.NavMeshAgent>().enabled = false;
            fatimah.SetFloat(Speed, 0f);
            Vector3 toTeacher = Flat(buRatna.position - aji.transform.position).normalized;
            Vector3 side = Vector3.Cross(Vector3.up, toTeacher);
            // Away from the camera, so nobody hides anybody.
            if (Vector3.Dot(side, shots.ReportSide) > 0f) side = -side;
            // Take the first place beside Aji that is open floor, not the inside of a desk.
            Vector3 spot = aji.transform.position + side * .85f, start = fatimah.transform.position;
            float nearest = float.MaxValue;
            foreach (var offset in new[] { side * .85f + toTeacher * .1f, side * .8f - toTeacher * .4f,
                side * .6f - toTeacher * .75f, -toTeacher * 1f, -side * .8f - toTeacher * .5f })
            {
                Vector3 wanted = aji.transform.position + offset;
                if (!UnityEngine.AI.NavMesh.SamplePosition(wanted, out var floor, 1f, UnityEngine.AI.NavMesh.AllAreas) ||
                    HorizontalDistance(floor.position, aji.transform.position) < .7f) continue;
                float miss = HorizontalDistance(floor.position, wanted);
                if (miss >= nearest - .1f) continue;
                nearest = miss;
                spot = floor.position;
            }
            if (nearest == float.MaxValue) spot = start;
            spot.y = buRatna.position.y;
            fatimah.transform.SetPositionAndRotation(spot, Quaternion.LookRotation(Flat(buRatna.position - spot)));
        }

        private bool reportOpened;

        private static void SetFace(Component actor, NPC.FaceMood mood)
        {
            if (!actor) return;
            // Aji carries a second, hidden model with a face of its own.
            foreach (var face in actor.GetComponentsInChildren<NPC.FaceController>(true)) face.SetMood(mood);
        }

        private IEnumerator MoveRakaIn(float duration, float distance)
        {
            if (raka == null) yield break;
            Vector3 start = raka.transform.position;
            Vector3 direction = Flat(Vector3.Lerp(aji.transform.position, memet.transform.position, .5f) - start);
            if (direction.sqrMagnitude < .1f) yield break;
            yield return MoveRakaTo(start + direction.normalized * Mathf.Min(distance, direction.magnitude * .45f), duration);
        }

        private IEnumerator MoveRakaTo(Vector3 end, float duration)
        {
            Vector3 start = raka.transform.position;
            raka.transform.rotation = Quaternion.LookRotation(Flat(end - start));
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
            if (paused || phase == Phase.Report) return;
            float impact = hitTime / HitDuration;
            if (impact > 0f && lives > 0 && ajiChest != null)
            {
                ajiChestRest = ajiChest.localRotation;
                Vector3 axis = Vector3.Cross(Vector3.up, hitDirection);
                float jolt = (8f + 13f * Mathf.Sin((1f - impact) * 23f)) * impact;
                ajiChest.rotation = Quaternion.AngleAxis(jolt, axis) * ajiChest.rotation;
                chestOffsetApplied = true;
            }
            PushPalms();
            view.Impact(impact > 0f ? aji.transform.position + Vector3.up * .95f : (Vector3?)null, impact);
            shots.Update(shot, Time.unscaledDeltaTime);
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

        private PalmPushPose ajiPalms, memetPalms;
        private float palmShift;

        // Palm against palm while they struggle. The hands part once somebody has been pushed away.
        private void PushPalms()
        {
            bool holding = phase == Phase.Grab && escapeTime >= GrabApproachDuration - .12f ||
                phase == Phase.GrabRelease && releaseTime < ClashContactTime ||
                phase == Phase.Push && pushTime > .1f && pushTime < PushContact;
            float dt = Time.deltaTime;
            // The one who pushed follows through with straight arms; the other lets go at once.
            bool ajiPushed = phase != Phase.GrabRelease || escapeWon;
            ajiPalms.Weight = Mathf.MoveTowards(ajiPalms.Weight, holding ? 1f : 0f, dt / (holding ? .16f : ajiPushed ? .5f : .12f));
            memetPalms.Weight = Mathf.MoveTowards(memetPalms.Weight, holding ? 1f : 0f, dt / (holding ? .16f : ajiPushed ? .12f : .5f));
            if (ajiPalms.Weight <= 0f && memetPalms.Weight <= 0f) { palmShift = 0f; return; }

            float goal = phase == Phase.Push ? .1f : phase == Phase.GrabRelease ? (escapeWon ? .1f : -.1f)
                : Mathf.Lerp(-.05f, .06f, escapePresses / (float)EscapePresses) + Mathf.Sin(escapeTime * 8f) * .018f;
            palmShift = Mathf.Lerp(palmShift, goal, 1f - Mathf.Exp(-12f * dt));
            Vector3 from = aji.transform.position, to = memet.transform.position;
            Vector3 forward = Flat(to - from).normalized;
            Vector3 meeting = Vector3.Lerp(from, to, .5f) + forward * palmShift;
            meeting.y = Mathf.Lerp(from.y, to.y, .5f) + .98f;
            // Whoever is winning leans in and the other tips back, so the heads never close in on each other.
            float lean = palmShift * 90f;
            ajiPalms.Apply(meeting, forward, 3f + lean);
            memetPalms.Apply(meeting, -forward, 3f - lean);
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
            devices?.Dispose();
            dodgeActions.Dispose();
            input?.QTE.Disable();
            input?.Movement.Disable();
            input?.Dispose();
            if (rakaGraph.IsValid()) rakaGraph.Destroy();
            if (fatimahGraph.IsValid()) fatimahGraph.Destroy();
        }
    }
}
