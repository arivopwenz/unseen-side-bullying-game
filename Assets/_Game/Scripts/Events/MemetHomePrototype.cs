using System.Collections;
using BullyingGame.Audio;
using BullyingGame.Camera;
using BullyingGame.Core;
using BullyingGame.UI;
using BullyingGame.Dialogue;
using BullyingGame.LevelOne;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BullyingGame.Events
{
    internal sealed class MemetHomePrototype : MonoBehaviour
    {
        private const string PhoneScene = "level03_Hp";
        [SerializeField] private CharacterController memet;
        [SerializeField] private Animator animator, fatherAnimator, motherAnimator;
        [SerializeField] private Transform fatherStandingPoint;
        [SerializeField, Min(0f)] private float fatherDismissTime = 3.1f;
        private static readonly int MemetSpeaking = Animator.StringToHash("MemetSpeaking");
        private static readonly int MotherArguing = Animator.StringToHash("Sedang Menegur");
        private static readonly int FatherStanding = Animator.StringToHash("Berdiri");
        private const float FatherSitDuration = .42f;
        private Vector3 fatherSeatPosition;
        private bool fatherHasStartedSitting;
        private static readonly int FatherDismiss = Animator.StringToHash("Dismiss");
        [SerializeField] private Transform spawn, bagPoint, fatherPoint, motherPoint, phonePoint;
        [SerializeField] private GameObject wornBag, carriedBag, placedBag;

        private enum Stage { Bag, PlacingBag, Parents, Bedroom, Phone, Complete }
        private Stage stage;
        private MemetHomeOpening opening;
        private AudioSource parentVoice;
        private CinemachineBrain brain;
        private CinemachineInputAxisController lockedOrbit;
        private Level03DialoguePresentation familyCamera;
        private MemetFatherPhone fatherPhone;
        private bool fatherDismissed, sawFatherPhone;
        private Coroutine fatherPhoneRoutine;
        private float fatherDismissedAt;
        private int phoneCameraOverride = -1;
        private CinemachineCamera phoneInsert;
        private bool spokeToFather, spokeToMother;
        private bool talking;
        private LevelOneView view;
        private WorldStoryPrompt worldPrompt;
        private Vector3 bagSurface;
        private Transform bagTorso;
        private Pose bagOffset;
        private Quaternion easedTorsoRotation;
        private ActiveInputDeviceTracker device;
        private GameInputActions input;
        [SerializeField] private Transform gameplayCamera;
        private const float WalkSpeed = 2.1f;
        private const float InteractionRadius = 1.15f;
        private Transform parentGuide;
        private static readonly int LocomotionSpeed = Animator.StringToHash("Speed");

        private void Awake()
        {
            if (fatherAnimator == null) fatherAnimator = FindFatherAnimator();
            if (fatherAnimator != null && fatherStandingPoint != null)
            {
                fatherSeatPosition = fatherAnimator.transform.position;
                fatherAnimator.transform.position = fatherStandingPoint.position;
                fatherAnimator.SetBool(FatherStanding, true);
            }

            input = new GameInputActions();
            memet.enabled = false;
            memet.transform.SetPositionAndRotation(spawn.position, spawn.rotation);
            memet.enabled = true;
            animator.applyRootMotion = false;
            if (!memet.TryGetComponent<PlayerFootstepAudio>(out var footsteps))
                footsteps = memet.gameObject.AddComponent<PlayerFootstepAudio>();
            footsteps.UseWalkingAnimator(animator);
            view = Level03PresentationAssets.CreateView(transform);
            view.EnableQuestDirection(memet.transform, InteractionRadius);
            Level03PresentationAssets.ConfigureScreenPrompt(view);
            view.SetGameplayVisible(true);
            if (carriedBag == null)
                carriedBag = memet.transform.Find("Bag")?.gameObject;
            if (placedBag != null && placedBag != carriedBag) placedBag.SetActive(false);
            if (wornBag != null) wornBag.SetActive(true);
            if (carriedBag != null) carriedBag.SetActive(wornBag == null);
        }

        private void OnEnable()
        {
            if (input != null) input.Movement.Enable();
        }

        private void OnDisable()
        {
            if (parentVoice) parentVoice.Stop();
            if (opening != null) FinishOpening();
            if (familyCamera != null) familyCamera.End();
            CloseFatherPhoneInsert();
            UnlockOrbit();
            if (input != null) input.Movement.Disable();
            if (worldPrompt != null) worldPrompt.Hide();
            if (view != null) view.SetStoryScreenPrompt(null, null);
        }

        private void Start()
        {
            parentVoice = gameObject.AddComponent<AudioSource>();
            parentVoice.playOnAwake = false;
            parentVoice.spatialBlend = 0f;
            AttachCarriedBag();
            var camera = UnityEngine.Camera.main;
            if (gameplayCamera == null && camera != null) gameplayCamera = camera.transform;
            FindBedSurface(out bagSurface);
            worldPrompt = Level03PresentationAssets.CreateWorldPrompt(transform);
            device = new ActiveInputDeviceTracker();
            brain = camera != null ? camera.GetComponent<CinemachineBrain>() : null;
            if (fatherAnimator && motherAnimator)
            {
                fatherPhone = MemetFatherPhone.Create(fatherAnimator);
                var shot = CreateCamera("CM - Dialog keluarga", 49f);
                shot.gameObject.SetActive(false);
                familyCamera = gameObject.AddComponent<Level03DialoguePresentation>();
                familyCamera.ConfigureHome(shot, animator, motherAnimator, fatherAnimator);
            }
            if (brain && brain.isActiveAndEnabled && motherAnimator && fatherAnimator)
            {
                view.SetGameplayVisible(false);
                SetState(GameState.Cinematic);
                StoryMusic.SetTheme(StoryMusic.Theme.Threat);
                opening = new MemetHomeOpening(brain, transform, memet.transform,
                    motherAnimator.transform, fatherAnimator.transform, OnOpeningSpeakerChanged);
                return;
            }
            SetState(GameState.Playing);
        }

        private void PlayParentVoice(string speaker, int number)
        {
            parentVoice.Stop();
            if (speaker == null) return;
            parentVoice.clip = Resources.Load<AudioClip>($"Voice/MemetHome/{number:00}-{speaker}");
            if (parentVoice.clip) parentVoice.Play();
        }

        private void OnOpeningSpeakerChanged(string speaker, int number)
        {
            PlayParentVoice(speaker, number);
            if (motherAnimator) motherAnimator.SetBool(MotherArguing, speaker == "Ibu");
        }

        private void FinishOpening()
        {
            OnOpeningSpeakerChanged(null, 0);
            opening.Close();
            opening = null;
            StoryMusic.SetTheme(StoryMusic.Theme.Home);
            if (view != null) view.SetGameplayVisible(true);
            if (isActiveAndEnabled) SetState(GameState.Playing);
        }

        private void Update()
        {
            if (Time.timeScale == 0f) return;
            if (opening != null)
            {
                if (Campaign.ChapterClosingTransition.IsOpening ||
                    (LoadingScreenController.Instance && LoadingScreenController.Instance.IsLoading)) return;
                if (!opening.Advance(Time.deltaTime)) FinishOpening();
                return;
            }
            Tick(input.Movement.Interact.WasPressedThisFrame(), input.Movement.Move.ReadValue<Vector2>());
        }

        private void AttachCarriedBag()
        {
            if (carriedBag == null || !animator.isHuman) return;
            if (!animator.hasTransformHierarchy)
                AnimatorUtility.DeoptimizeTransformHierarchy(animator.gameObject);
            animator.Update(0f);

            bagTorso = animator.GetBoneTransform(HumanBodyBones.UpperChest) ??
                animator.GetBoneTransform(HumanBodyBones.Chest) ?? animator.GetBoneTransform(HumanBodyBones.Spine);
            if (bagTorso == null) return;

            Transform bag = carriedBag.transform;
            bagOffset = new Pose(bagTorso.InverseTransformPoint(bag.position),
                Quaternion.Inverse(bagTorso.rotation) * bag.rotation);
            easedTorsoRotation = Quaternion.Inverse(memet.transform.rotation) * bagTorso.rotation;
        }

        private void LateUpdate()
        {
            if (phoneInsert && fatherPhone && brain) FrameFatherPhone();
            if (stage == Stage.Bag && bagTorso != null && carriedBag.activeInHierarchy)
                FollowBagTorso(Time.deltaTime);
        }

        private void FollowBagTorso(float deltaTime)
        {
            var actorRotation = memet.transform.rotation;
            var torsoRotation = Quaternion.Inverse(actorRotation) * bagTorso.rotation;
            easedTorsoRotation = Quaternion.Slerp(easedTorsoRotation, torsoRotation, 1f - Mathf.Exp(-17f * deltaTime));
            // Track the contact point immediately and limit the rotation lag on the body of the bag.
            var sway = Quaternion.RotateTowards(torsoRotation, easedTorsoRotation, 4f);
            carriedBag.transform.SetPositionAndRotation(bagTorso.TransformPoint(bagOffset.position),
                actorRotation * sway * bagOffset.rotation);
        }

        private void Tick(bool interact, Vector2 movement)
        {
            if (talking)
            {
                worldPrompt.Hide();
                Move(Vector2.zero);
                if (StoryInput.TalkPressed && (fatherPhoneRoutine == null || PlayerAccessibility.InstantText))
                    view.AdvanceDialogue();
                return;
            }
            if (stage == Stage.Complete || stage == Stage.Phone || stage == Stage.PlacingBag || Campaign.ChapterClosingTransition.IsOpening)
            {
                worldPrompt.Hide();
                Move(Vector2.zero);
                return;
            }

            Move(movement);
            Transform target = null;
            string action = "";
            switch (stage)
            {
                case Stage.Bag:
                    view.ShowStoryObjective("Taruh tas di atas kasur.", bagPoint);
                    if (Near(bagPoint)) { target = bagPoint; action = "Taruh tas"; }
                    break;
                case Stage.Parents:
                    view.ShowStoryObjective(spokeToFather ? "Bicara dengan Ibu." : spokeToMother
                        ? "Bicara dengan Ayah." : "Bicara dengan Ayah atau Ibu.", ParentDestination());
                    if (!spokeToFather && Near(fatherPoint)) { target = fatherPoint; action = "Bicara dengan Ayah"; }
                    else if (!spokeToMother && Near(motherPoint)) { target = motherPoint; action = "Bicara dengan Ibu"; }
                    break;
                case Stage.Bedroom:
                    view.ShowStoryObjective("Masuk kamar Memet dan buka HP.", phonePoint);
                    if (Near(phonePoint)) { target = phonePoint; action = "Buka HP"; }
                    break;
            }
            if (target == null && spokeToFather && Near(fatherPoint))
            {
                target = fatherPoint;
                action = "Bicara dengan Ayah";
            }
            if (target == null && spokeToMother && Near(motherPoint))
            {
                target = motherPoint;
                action = "Bicara dengan Ibu";
            }
            UpdateInteractionPrompt(target, action);
            if (target == null) return;
            if (IsParent(target) ? !StoryInput.TalkPressed : !interact) return;

            if (target == bagPoint)
            {
                StartCoroutine(PlaceBag());
            }
            else if (target == fatherPoint)
            {
                spokeToFather = true;
                BeginDialogue(target, "Memet\nYah, aku boleh cerita? Tadi di sekolah ada ribut.",
                    "Ayah\nSebentar, Met. Ayah baru kalah lagi. Kepala Ayah lagi penuh.",
                    "Memet\nOh… iya, Yah. Nanti aja.");
            }
            else if (target == motherPoint)
            {
                spokeToMother = true;
                BeginDialogue(target, "Ibu\nTasmu sudah ditaruh? Seragamnya nanti langsung ganti.",
                    "Memet\nIya, Bu. Tapi tadi di sekolah—", "Ibu\nIbu baru minta satu hal. Jangan sampai harus diulang.");
            }
            else
            {
                StartCoroutine(OpenPhoneCutscene());
            }
            if (stage == Stage.Parents && spokeToFather && spokeToMother) stage = Stage.Bedroom;
        }

        private IEnumerator PlaceBag()
        {
            stage = Stage.PlacingBag;
            worldPrompt.Hide();
            Move(Vector2.zero);
            // Only the rigid prop can leave the skeleton and settle on the bed.
            if (wornBag != null) wornBag.SetActive(false);
            if (placedBag != null && placedBag != carriedBag)
            {
                if (carriedBag != null) carriedBag.SetActive(false);
                placedBag.SetActive(true);
            }
            else if (carriedBag != null)
            {
                if (bagTorso != null && wornBag != null) FollowBagTorso(0f);
                carriedBag.SetActive(true);
                var bag = carriedBag.transform;
                Vector3 start = bag.position;
                Quaternion startRotation = bag.rotation;
                bag.SetParent(transform, true);
                Vector3 surface = bagSurface;
                Quaternion upright = Quaternion.Euler(0f, bagPoint.eulerAngles.y, 0f);
                bag.rotation = upright;
                var baseMesh = bag.Find("Bag base");
                var renderer = baseMesh != null ? baseMesh.GetComponentInChildren<Renderer>() : bag.GetComponentInChildren<Renderer>();
                Vector3 settle = renderer != null
                    ? surface + bag.position - new Vector3(renderer.bounds.center.x, renderer.bounds.min.y, renderer.bounds.center.z)
                    : surface;
                bag.rotation = startRotation;
                const float duration = .64f;
                for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
                {
                    float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);
                    bag.SetPositionAndRotation(Vector3.Lerp(start, settle, t) + Vector3.up * (.17f * Mathf.Sin(t * Mathf.PI)),
                        Quaternion.Slerp(startRotation, upright, t));
                    yield return null;
                }
                bag.SetPositionAndRotation(settle, upright);
            }
            stage = Stage.Parents;
        }

        private void FindBedSurface(out Vector3 surface)
        {
            surface = bagPoint.position + bagPoint.forward * .45f + Vector3.up * .48f;
            MeshFilter mattress = null;
            float bestDistance = float.PositiveInfinity;
            foreach (var root in gameObject.scene.GetRootGameObjects())
            foreach (var bed in root.GetComponentsInChildren<Transform>())
            {
                if (!bed.name.StartsWith("bed (", System.StringComparison.OrdinalIgnoreCase)) continue;
                var mesh = bed.GetComponentInChildren<MeshFilter>();
                var bedRenderer = mesh != null ? mesh.GetComponent<Renderer>() : null;
                if (bedRenderer == null) continue;
                Bounds bounds = bedRenderer.bounds;
                Vector3 distance = bounds.ClosestPoint(bagPoint.position) - bagPoint.position;
                distance.y = 0f;
                if (distance.sqrMagnitude >= bestDistance) continue;
                bestDistance = distance.sqrMagnitude;
                surface = bounds.center;
                surface.y = bounds.min.y + bounds.size.y * .48f;
                mattress = mesh;
            }
            if (mattress == null || mattress.sharedMesh == null) return;
            // An inactive or missing scene collider should not affect contact with the rendered mattress.
            var contact = mattress.GetComponent<MeshCollider>();
            bool temporary = contact == null || !contact.enabled || contact.sharedMesh != mattress.sharedMesh;
            if (temporary)
            {
                contact = mattress.gameObject.AddComponent<MeshCollider>();
                contact.sharedMesh = mattress.sharedMesh;
            }
            Physics.SyncTransforms();
            if (contact.Raycast(new Ray(surface + Vector3.up * 2f, Vector3.down), out var hit, 4f))
                surface.y = hit.point.y + .001f;
            if (temporary)
            {
                contact.enabled = false;
                Destroy(contact);
            }
        }

        private IEnumerator OpenPhoneCutscene()
        {
            StoryMusic.SetTheme(StoryMusic.Theme.Trouble);
            stage = Stage.Phone;
            view.SetStoryScreenPrompt(null, null);
            SetState(GameState.Cinematic);
            worldPrompt.Hide();
            view.SetGameplayVisible(false);
            Move(Vector2.zero);
            var wipe = Level03PresentationAssets.CreateTransition(transform);
            wipe.SetRevealDuration(1.15f);
            yield return wipe.Close();

            var shot = CreateCamera("CM — Memet membuka HP", 47f);
            Transform actor = memet.transform;
            Transform headBone = animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Head) : null;
            Vector3 focus = headBone != null ? headBone.position + Vector3.up * .04f : actor.position + Vector3.up * 1.02f;
            Vector3 offset = PhoneShotOffset(actor, focus);
            shot.transform.SetPositionAndRotation(focus + offset, Quaternion.LookRotation(-offset));
            float coveredAt = Time.realtimeSinceStartup;
            do { yield return null; }
            while (Time.realtimeSinceStartup - coveredAt < 3.5f &&
                (Time.realtimeSinceStartup - coveredAt < 1.25f ||
                 (brain && (brain.ActiveVirtualCamera != shot || brain.IsBlending))));
            yield return wipe.Reveal();
            yield return Level03PresentationAssets.Monologue(view, "Memet",
                "Tadi semua lihat aku. Hmm… aku masih punya foto-foto itu.", 3.4f, "MemetHome/12-Memet");
            if (ChapterSceneFlow.Load(PhoneScene))
            {
                stage = Stage.Complete;
                yield break;
            }
            Destroy(shot.gameObject);
            Destroy(wipe.gameObject);
            StoryMusic.SetTheme(StoryMusic.Theme.Home);
            view.SetGameplayVisible(true);
            stage = Stage.Bedroom;
            SetState(GameState.Playing);
        }

        private static Vector3 PhoneShotOffset(Transform actor, Vector3 focus)
        {
            Vector3 front = actor.forward * 1.05f + Vector3.up * .10f;
            Vector3 side = actor.right * .48f;
            Vector3 best = front;
            float bestDistance = 0f;
            foreach (Vector3 candidate in new[] { front + side, front - side, side * 2f, -side * 2f })
            {
                Vector3 direction = candidate.normalized;
                float clearDistance = candidate.magnitude;
                foreach (var hit in Physics.SphereCastAll(focus, .13f, direction, clearDistance,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    if (!hit.transform.IsChildOf(actor))
                        clearDistance = Mathf.Min(clearDistance, Mathf.Max(.10f, hit.distance - .11f));
                }
                if (clearDistance <= bestDistance) continue;
                bestDistance = clearDistance;
                best = direction * clearDistance;
            }
            return best;
        }


        private Transform ParentDestination()
        {
            if (spokeToFather) return motherPoint;
            if (spokeToMother) return fatherPoint;
            // Avoid repeatedly restarting the arrow when Memet is between both parents.
            float father = HorizontalDistanceSquared(fatherPoint);
            float mother = HorizontalDistanceSquared(motherPoint);
            if (!parentGuide || Mathf.Abs(father - mother) > 2f)
                parentGuide = father < mother ? fatherPoint : motherPoint;
            return parentGuide;
        }

        private bool Near(Transform target) =>
            HorizontalDistanceSquared(target) <= InteractionRadius * InteractionRadius;

        private float HorizontalDistanceSquared(Transform target)
        {
            Vector3 delta = target.position - memet.transform.position;
            delta.y = 0f;
            return delta.sqrMagnitude;
        }

        private void Move(Vector2 inputAxis)
        {
            Vector2 axis = Vector2.ClampMagnitude(inputAxis, 1f);
            Vector3 motion = new Vector3(axis.x, 0f, axis.y);
            if (gameplayCamera != null)
            {
                Vector3 forward = Vector3.ProjectOnPlane(gameplayCamera.forward, Vector3.up).normalized;
                Vector3 right = Vector3.Cross(Vector3.up, forward);
                motion = right * axis.x + forward * axis.y;
            }
            float dt = Time.deltaTime;
            Vector3 start = memet.transform.position;
            memet.Move((motion * WalkSpeed + Vector3.down * 3f) * dt);
            if (motion.sqrMagnitude > .01f)
                memet.transform.rotation = Quaternion.Slerp(memet.transform.rotation, Quaternion.LookRotation(motion), 1f - Mathf.Exp(-22f * dt));
            Vector3 displacement = memet.transform.position - start;
            displacement.y = 0f;
            float speed = dt > 0f ? displacement.magnitude / dt : 0f;
            // The home blend tree already reaches its full walk at Speed 0.3.
            // Slow the stride and its foot contacts together for partial stick input.
            animator.speed = speed > .28f && !talking && stage != Stage.PlacingBag
                ? Mathf.Lerp(.55f, 1f, Mathf.InverseLerp(.28f, WalkSpeed, speed)) : 1f;
            animator.SetFloat(LocomotionSpeed, Mathf.Min(speed, WalkSpeed), .11f, dt);
            if (memet.isGrounded && !talking && stage != Stage.PlacingBag)
                BullyingGame.NPC.SchoolFootPlant.Track(animator, speed);
        }

        private void BeginDialogue(Transform marker, params string[] lines)
        {
            memet.transform.rotation = marker.rotation;
            talking = true;
            worldPrompt.Hide();
            view.SetGameplayVisible(false);
            SetState(GameState.Dialogue);
            Animator guest = marker == fatherPoint ? fatherAnimator : motherAnimator;
            LockOrbit();
            if (guest) familyCamera?.Begin(memet.transform, guest.transform);
            fatherDismissed = false;
            var dialogue = System.Array.ConvertAll(lines, line =>
            {
                int split = line.IndexOf('\n');
                return new DialogueLine { speakerName = line[..split], text = line[(split + 1)..] };
            });
            // Clips 01–05 belong to the opening. Each conversation can start independently.
            // Memet's own lines follow the parents' lines.
            int nextVoice = marker == fatherPoint ? 6 : 7;
            int nextMemetVoice = marker == fatherPoint ? 9 : 11;
            view.ShowDialogueLines(dialogue, line =>
            {
                if (fatherPhoneRoutine != null) CloseFatherPhoneInsert();
                if (line.speakerName == "Ayah" || line.speakerName == "Ibu")
                    PlayParentVoice(line.speakerName, nextVoice++);
                else PlayParentVoice(line.speakerName, nextMemetVoice++);
                familyCamera?.Speak(line.speakerName);
                AnimateSpeaker(line);
            }, () =>
            {
                if (parentVoice) parentVoice.Stop();
                talking = false;
                familyCamera?.End();
                UnlockOrbit();
                animator.SetBool(MemetSpeaking, false);
                if (motherAnimator != null) motherAnimator.SetBool(MotherArguing, false);
                if (fatherDismissed && !fatherHasStartedSitting && fatherStandingPoint)
                {
                    fatherHasStartedSitting = true;
                    StartCoroutine(SitAfterDismissal());
                }
                SetState(GameState.Playing);
                view.SetGameplayVisible(true);
            });
            if (guest == fatherAnimator && fatherPhone && brain && !sawFatherPhone)
            {
                sawFatherPhone = true;
                fatherPhoneRoutine = StartCoroutine(ShowFatherPhone());
            }
        }

        private CinemachineCamera CreateCamera(string name, float fieldOfView)
        {
            var rig = new GameObject(name);
            rig.transform.SetParent(transform, false);
            var shot = rig.AddComponent<CinemachineCamera>();
            shot.Priority = 200;
            var lens = shot.Lens;
            lens.FieldOfView = fieldOfView;
            lens.NearClipPlane = .035f;
            shot.Lens = lens;
            return shot;
        }

        private float insertTime;

        private IEnumerator ShowFatherPhone()
        {
            fatherPhone.BeginInsert();
            yield return new WaitForSeconds(.75f);
            if (talking && fatherPhone && brain)
            {
                phoneInsert = CreateCamera("CM - Layar HP Ayah", 38f);
                phoneInsert.Priority = -100;
                fatherPhone.EnterCloseup();
                insertTime = 0f;
                while (talking && fatherPhone && brain && insertTime < 3.55f)
                {
                    fatherPhone.Sample(insertTime);
                    yield return null;
                    insertTime += Time.deltaTime;
                }
            }
            CloseFatherPhoneInsert(completed: true);
        }

        private void FrameFatherPhone()
        {
            // Sample after the arm IK, not a frame behind the standing animation.
            var screen = fatherPhone.transform;
            float t = Mathf.SmoothStep(0, 1, insertTime / 3.55f);
            var aim = screen.position - screen.up * .029f;
            var eye = screen.position - screen.forward * Mathf.Lerp(.218f, .196f, t)
                + screen.right * Mathf.Lerp(.023f, .006f, t) - screen.up * .011f;
            phoneInsert.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(aim - eye, screen.up));
            var lens = phoneInsert.Lens;
            lens.NearClipPlane = .125f;
            lens.FieldOfView = 77f;
            phoneInsert.Lens = lens;
            phoneCameraOverride = brain.SetCameraOverride(phoneCameraOverride, 100,
                null, phoneInsert, 1f, Time.unscaledDeltaTime);
        }

        private void CloseFatherPhoneInsert(bool completed = false)
        {
            if (fatherPhoneRoutine == null) return;
            if (!completed) StopCoroutine(fatherPhoneRoutine);
            if (fatherPhone) fatherPhone.EndInsert();
            fatherPhoneRoutine = null;
            if (brain && phoneCameraOverride >= 0) brain.ReleaseCameraOverride(phoneCameraOverride);
            phoneCameraOverride = -1;
            if (phoneInsert) Destroy(phoneInsert.gameObject);
            phoneInsert = null;
        }

        private void LockOrbit()
        {
            var orbit = GetComponentInChildren<CinemachineInputAxisController>();
            if (orbit && orbit.enabled)
            {
                lockedOrbit = orbit;
                orbit.enabled = false;
            }
        }

        private void UnlockOrbit()
        {
            if (lockedOrbit) lockedOrbit.enabled = true;
            lockedOrbit = null;
        }

        private void UpdateInteractionPrompt(Transform target, string action)
        {
            string key = IsParent(target) ? StoryInput.TalkKey : InteractKey();
            bool openingPhone = target != null && target == phonePoint;
            view.SetStoryScreenPrompt(key, openingPhone ? action : null);
            if (stage == Stage.Bag)
            {
                if ((memet.transform.position - bagSurface).sqrMagnitude <= 2.65f * 2.65f)
                    worldPrompt.Show(bagSurface + Vector3.up * .48f, key, "Taruh tas", target == bagPoint);
                else worldPrompt.Hide();
                return;
            }
            if (target == null || openingPhone)
            {
                worldPrompt.Hide();
                return;
            }

            Animator actor = target == fatherPoint ? fatherAnimator : motherAnimator;
            var head = actor != null && actor.isHuman ? actor.GetBoneTransform(HumanBodyBones.Head) : null;
            Vector3 position = head != null
                ? head.position + Vector3.up * .71f
                : (actor != null ? actor.transform.position : target.position) + Vector3.up * 1.60f;
            worldPrompt.Show(position, key, action, true);
        }

        private Animator FindFatherAnimator()
        {
            foreach (var root in gameObject.scene.GetRootGameObjects())
                foreach (var actor in root.GetComponentsInChildren<Animator>())
                    if (actor.runtimeAnimatorController != null && actor.runtimeAnimatorController.name == "bapak_galak")
                        return actor;

            return null;
        }

        private void AnimateSpeaker(DialogueLine line)
        {
            animator.SetBool(MemetSpeaking, line.speakerName == "Memet");
            if (motherAnimator != null) motherAnimator.SetBool(MotherArguing, line.speakerName == "Ibu");
            if (fatherAnimator == null || line.speakerName != "Ayah") return;
            fatherAnimator.SetTrigger(FatherDismiss);
            if (fatherPhone) fatherPhone.Dismiss();
            fatherDismissed = true;
            fatherDismissedAt = Time.time;
        }

        private IEnumerator SitAfterDismissal()
        {
            float remaining = fatherDismissTime - (Time.time - fatherDismissedAt);
            if (remaining > 0f) yield return new WaitForSeconds(remaining);
            Vector3 standing = fatherAnimator.transform.position;
            fatherAnimator.SetBool(FatherStanding, false);
            for (float elapsed = 0f; elapsed < FatherSitDuration; elapsed += Time.deltaTime)
            {
                float weight = Mathf.SmoothStep(0f, 1f, elapsed / FatherSitDuration);
                fatherAnimator.transform.position = Vector3.Lerp(standing, fatherSeatPosition, weight);
                yield return null;
            }
            fatherAnimator.transform.position = fatherSeatPosition;
        }

        private bool IsParent(Transform target) => target != null && (target == fatherPoint || target == motherPoint);

        private string InteractKey()
        {
            return InputPromptResolver.Label(input.Movement.Interact, device?.Device);
        }

        private static void SetState(GameState state) => GameStateManager.Instance?.SetState(state);

        private void OnDestroy()
        {
            input?.Dispose();
            device?.Dispose();
        }
    }
}
