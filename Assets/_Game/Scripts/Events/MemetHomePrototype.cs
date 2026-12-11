using System.Collections;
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
        [SerializeField] private GameObject carriedBag, placedBag;

        private enum Stage { Bag, PlacingBag, Parents, Bedroom, Phone, Complete }
        private Stage stage;
        private bool spokeToFather, spokeToMother;
        private bool talking;
        private LevelOneView view;
        private WorldStoryPrompt worldPrompt;
        private Vector3 bagSurface;
        private ActiveInputDeviceTracker device;
        private GameInputActions input;
        [SerializeField] private Transform gameplayCamera;
        private const float WalkSpeed = 2.1f;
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
            view = Level03PresentationAssets.CreateView(transform);
            Level03PresentationAssets.ConfigureScreenPrompt(view);
            view.SetGameplayVisible(true);
            if (carriedBag == null)
                carriedBag = memet.transform.Find("Bag")?.gameObject;
            if (placedBag != null && placedBag != carriedBag) placedBag.SetActive(false);
            if (carriedBag != null) carriedBag.SetActive(true);
        }

        private void OnEnable()
        {
            if (input != null) input.Movement.Enable();
        }

        private void OnDisable()
        {
            if (input != null) input.Movement.Disable();
            if (worldPrompt != null) worldPrompt.Hide();
            if (view != null) view.SetStoryScreenPrompt(null, null);
        }

        private void Start()
        {
            var camera = UnityEngine.Camera.main;
            if (gameplayCamera == null && camera != null) gameplayCamera = camera.transform;
            FindBedSurface(out bagSurface);
            worldPrompt = Level03PresentationAssets.CreateWorldPrompt(transform);
            device = new ActiveInputDeviceTracker();
            SetState(GameState.Playing);
        }

        private void Update() => Tick(input.Movement.Interact.WasPressedThisFrame(), input.Movement.Move.ReadValue<Vector2>());

        private void Tick(bool interact, Vector2 movement)
        {
            if (talking)
            {
                worldPrompt.Hide();
                Move(Vector2.zero);
                if (interact) view.AdvanceDialogue();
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
                    view.SetTopStoryObjective("Taruh tas di atas kasur.");
                    if (Near(bagPoint)) { target = bagPoint; action = "Taruh tas"; }
                    break;
                case Stage.Parents:
                    view.SetTopStoryObjective(spokeToFather ? "Bicara dengan Ibu." : spokeToMother
                        ? "Bicara dengan Ayah." : "Bicara dengan Ayah atau Ibu.");
                    if (!spokeToFather && Near(fatherPoint)) { target = fatherPoint; action = "Bicara dengan Ayah"; }
                    else if (!spokeToMother && Near(motherPoint)) { target = motherPoint; action = "Bicara dengan Ibu"; }
                    break;
                case Stage.Bedroom:
                    view.SetTopStoryObjective("Masuk kamar Memet dan buka HP.");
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
            if (target == null || !interact) return;

            if (target == bagPoint)
            {
                StartCoroutine(PlaceBag());
            }
            else if (target == fatherPoint)
            {
                spokeToFather = true;
                BeginDialogue(target, "Memet\nYah, tadi aku ribut di sekolah.", "Ayah\nNanti dulu, Met.",
                    "Memet\nIya, Yah.");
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
            if (placedBag != null && placedBag != carriedBag)
            {
                if (carriedBag != null) carriedBag.SetActive(false);
                placedBag.SetActive(true);
            }
            else if (carriedBag != null)
            {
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
            stage = Stage.Phone;
            view.SetStoryScreenPrompt(null, null);
            SetState(GameState.Cinematic);
            worldPrompt.Hide();
            view.SetGameplayVisible(false);
            Move(Vector2.zero);
            var wipe = Level03PresentationAssets.CreateTransition(transform);
            yield return wipe.Close();

            var shot = new GameObject("CM — Memet membuka HP");
            shot.transform.SetParent(transform, false);
            Transform actor = memet.transform;
            Transform headBone = animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Head) : null;
            Vector3 focus = headBone != null ? headBone.position + Vector3.up * .04f : actor.position + Vector3.up * 1.02f;
            Vector3 offset = PhoneShotOffset(actor, focus);
            shot.transform.SetPositionAndRotation(focus + offset, Quaternion.LookRotation(-offset));
            var virtualCamera = shot.AddComponent<CinemachineCamera>();
            virtualCamera.Priority = 200;
            var lens = virtualCamera.Lens;
            lens.FieldOfView = 47f;
            lens.NearClipPlane = .04f;
            virtualCamera.Lens = lens;
            yield return wipe.Reveal();
            yield return Level03PresentationAssets.Monologue(view, "Memet",
                "Tadi semua lihat aku. Hmm… aku masih punya foto-foto itu.", 3.4f);
            if (ChapterSceneFlow.Load(PhoneScene))
            {
                stage = Stage.Complete;
                yield break;
            }
            Destroy(shot);
            Destroy(wipe.gameObject);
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


        private bool Near(Transform target)
        {
            Vector3 delta = target.position - memet.transform.position;
            delta.y = 0f;
            return delta.sqrMagnitude <= 1.15f * 1.15f;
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
            animator.SetFloat(LocomotionSpeed, Mathf.Min(speed, WalkSpeed), .11f, dt);
        }

        private void BeginDialogue(Transform marker, params string[] lines)
        {
            memet.transform.rotation = marker.rotation;
            talking = true;
            worldPrompt.Hide();
            SetState(GameState.Dialogue);
            var dialogue = System.Array.ConvertAll(lines, line =>
            {
                int split = line.IndexOf('\n');
                return new DialogueLine { speakerName = line[..split], text = line[(split + 1)..] };
            });
            view.ShowDialogueLines(dialogue, AnimateSpeaker, () =>
            {
                talking = false;
                animator.SetBool(MemetSpeaking, false);
                if (motherAnimator != null) motherAnimator.SetBool(MotherArguing, false);
                SetState(GameState.Playing);
                view.SetGameplayVisible(true);
            });
        }

        private void UpdateInteractionPrompt(Transform target, string action)
        {
            string key = InteractKey();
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
            if (!fatherHasStartedSitting && fatherStandingPoint != null)
            {
                fatherHasStartedSitting = true;
                StartCoroutine(SitAfterDismissal());
            }
        }

        private IEnumerator SitAfterDismissal()
        {
            yield return new WaitForSeconds(fatherDismissTime);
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
