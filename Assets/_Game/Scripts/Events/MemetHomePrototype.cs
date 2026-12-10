using System.Collections;
using BullyingGame.Core;
using BullyingGame.UI;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BullyingGame.Events
{
    internal sealed class MemetHomePrototype : MonoBehaviour
    {
        private const string PhoneScene = "level03_Hp";
        [SerializeField] private CharacterController memet;
        [SerializeField] private Animator animator, fatherAnimator, motherAnimator;
        [SerializeField] private Transform fatherStandingPoint;
        [SerializeField, Min(0f)] private float fatherDismissTime = 3.1f;
        private static readonly int MotherArguing = Animator.StringToHash("Sedang Menegur");
        private static readonly int FatherStanding = Animator.StringToHash("Berdiri");
        private const float FatherSitDuration = .42f;
        private Vector3 fatherSeatPosition;
        private bool fatherHasStartedSitting;
        private static readonly int FatherDismiss = Animator.StringToHash("Dismiss");
        [SerializeField] private Transform spawn, bagPoint, fatherPoint, motherPoint, phonePoint;
        [SerializeField] private GameObject carriedBag, placedBag;

        private enum Stage { Bag, Parents, Bedroom, Phone, Complete }
        private Stage stage;
        private bool spokeToFather, spokeToMother;
        private string[] dialogue;
        private int lineIndex, phonePage;
        private GameInputActions input;
        [SerializeField] private Transform gameplayCamera;
        private TMP_Text objective, prompt, speech, phone;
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
            input.Movement.Enable();
            memet.enabled = false;
            memet.transform.SetPositionAndRotation(spawn.position, spawn.rotation);
            memet.enabled = true;
            animator.applyRootMotion = false;
            var hud = new GameObject("HUD Rumah Memet", typeof(Canvas), typeof(CanvasScaler));
            hud.transform.SetParent(transform, false);
            var canvas = hud.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 320;
            var scaler = hud.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            objective = Panel(hud.transform, "Tujuan", new Vector2(.5f, 1), new Vector2(0, -60), new Vector2(730, 70), 30);
            prompt = Panel(hud.transform, "Aksi", new Vector2(.5f, 0), new Vector2(0, 70), new Vector2(620, 65), 26);
            speech = Panel(hud.transform, "Dialog rumah", new Vector2(.5f, 0), new Vector2(0, 120), new Vector2(1020, 145), 28);
            phone = Panel(hud.transform, "HP Memet", new Vector2(.5f, .5f), Vector2.zero, new Vector2(530, 520), 30);
            speech.transform.parent.gameObject.SetActive(false);
            phone.transform.parent.gameObject.SetActive(false);
            if (placedBag != null) placedBag.SetActive(false);
            if (carriedBag != null) carriedBag.SetActive(true);
        }

        private void Start()
        {
            var camera = UnityEngine.Camera.main;
            if (gameplayCamera == null && camera != null) gameplayCamera = camera.transform;
            SetState(GameState.Playing);
        }

        private void Update() => Tick(input.Movement.Interact.WasPressedThisFrame(), input.Movement.Move.ReadValue<Vector2>());

        private void Tick(bool interact, Vector2 movement)
        {
            if (dialogue != null)
            {
                Move(Vector2.zero);
                if (interact)
                {
                    if (++lineIndex < dialogue.Length) ShowLine();
                    else
                    {
                        dialogue = null;
                        if (motherAnimator != null) motherAnimator.SetBool(MotherArguing, false);
                        speech.transform.parent.gameObject.SetActive(false);
                        SetState(GameState.Playing);
                    }
                }
                return;
            }
            if (stage == Stage.Phone)
            {
                Move(Vector2.zero);
                if (interact) AdvancePhone();
                return;
            }
            if (stage == Stage.Complete)
            {
                Move(Vector2.zero);
                return;
            }

            Move(movement);
            Transform target = null;
            string action = "";
            switch (stage)
            {
                case Stage.Bag:
                    objective.text = "Taruh tas di ruang tengah.";
                    if (Near(bagPoint)) { target = bagPoint; action = "Taruh tas"; }
                    break;
                case Stage.Parents:
                    objective.text = spokeToFather ? "Bicara dengan Ibu." : spokeToMother
                        ? "Bicara dengan Ayah." : "Bicara dengan Ayah atau Ibu.";
                    if (!spokeToFather && Near(fatherPoint)) { target = fatherPoint; action = "Bicara dengan Ayah"; }
                    else if (!spokeToMother && Near(motherPoint)) { target = motherPoint; action = "Bicara dengan Ibu"; }
                    break;
                case Stage.Bedroom:
                    objective.text = "Masuk kamar Memet dan buka HP.";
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
            prompt.transform.parent.gameObject.SetActive(target != null);
            prompt.text = target != null ? "[" + InteractKey() + "] " + action : "";
            if (target == null || !interact) return;

            if (target == bagPoint)
            {
                if (carriedBag != null) carriedBag.SetActive(false);
                if (placedBag != null) placedBag.SetActive(true);
                stage = Stage.Parents;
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
                stage = Stage.Phone;
                SetState(GameState.Cinematic);
                objective.text = "Memet membuka HP.";
                prompt.transform.parent.gameObject.SetActive(false);
                if (ChapterSceneFlow.CanLoad(PhoneScene) && ChapterSceneFlow.Load(PhoneScene))
                {
                    stage = Stage.Complete;
                    return;
                }
                phone.transform.parent.gameObject.SetActive(true);
                ShowPhone("Grup kelas\n\nDraf Memet\nTadi di kelas aku mau bilang...\n\nMemet menghapus drafnya.");
            }
            if (stage == Stage.Parents && spokeToFather && spokeToMother) stage = Stage.Bedroom;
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
            dialogue = lines;
            lineIndex = 0;
            prompt.transform.parent.gameObject.SetActive(false);
            speech.transform.parent.gameObject.SetActive(true);
            SetState(GameState.Dialogue);
            ShowLine();
        }

        private Animator FindFatherAnimator()
        {
            foreach (var root in gameObject.scene.GetRootGameObjects())
                foreach (var actor in root.GetComponentsInChildren<Animator>())
                    if (actor.runtimeAnimatorController != null && actor.runtimeAnimatorController.name == "bapak_galak")
                        return actor;

            return null;
        }

        private void ShowLine()
        {
            string line = dialogue[lineIndex];
            if (motherAnimator != null && line.StartsWith("Ibu\n", System.StringComparison.Ordinal))
                motherAnimator.SetBool(MotherArguing, true);
            if (fatherAnimator != null && line.StartsWith("Ayah\n", System.StringComparison.Ordinal))
            {
                fatherAnimator.SetTrigger(FatherDismiss);
                if (!fatherHasStartedSitting && fatherStandingPoint != null)
                {
                    fatherHasStartedSitting = true;
                    StartCoroutine(SitAfterDismissal());
                }
            }

            speech.text = line + "\n\n[" + InteractKey() + "] Lanjut";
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

        private void ShowPhone(string line) => phone.text = line + "\n\n[" + InteractKey() + "] Lanjut";

        private void AdvancePhone()
        {
            switch (++phonePage)
            {
                case 1:
                    ShowPhone("Galeri\n\nFoto Bima dan foto Aji jatuh.\n\nMemet membuka hasil editnya.");
                    break;
                case 2:
                    ShowPhone("Grup kelas\n\nMemet mengirim dua gambar.\n\nSatu reaksi tertawa masuk.");
                    break;
                default:
                    phone.transform.parent.gameObject.SetActive(false);
                    objective.text = "Chapter 3 • Pembuka selesai";
                    stage = Stage.Complete;
                    SetState(GameState.Result);
                    break;
            }
        }

        private string InteractKey()
        {
            var action = input.Movement.Interact;
            var control = action.activeControl;
            return control != null ? control.shortDisplayName ?? control.displayName : action.GetBindingDisplayString(0);
        }

        private static TMP_Text Panel(Transform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, int font)
        {
            var rect = StoryOverlay.Rect(parent, name, position, size);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.gameObject.AddComponent<Image>().color = new Color(.055f, .07f, .095f, .94f);
            var label = StoryOverlay.Text(rect, "Teks", "", Vector2.zero, size - new Vector2(36, 18), font);
            label.alignment = TextAlignmentOptions.Center;
            return label;
        }

        private static void SetState(GameState state) => GameStateManager.Instance?.SetState(state);

        private void OnDestroy()
        {
            input?.Dispose();
        }
    }
}
