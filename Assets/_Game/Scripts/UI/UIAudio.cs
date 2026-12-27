using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace BullyingGame.UI
{
    [DefaultExecutionOrder(-100)]
    [RequireComponent(typeof(AudioSource))]
    public sealed class UIAudio : MonoBehaviour
    {
        [Header("UI sounds")]
        [SerializeField] private AudioClip hoverClip;
        [SerializeField, Range(0f, 1f)] private float hoverVolume = .75f;
        [SerializeField] private AudioClip confirmClip;
        [SerializeField, Range(0f, 1f)] private float confirmVolume = .8f;

        private static UIAudio instance;
        private AudioSource source;
        private int confirmedFrame = -1;
        private bool hoverPending;
        private Selectable[] controls = new Selectable[32];
        private Selectable[] previous = new Selectable[32];
        private int previousCount;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Initialize()
        {
            if (instance != null) return;
            instance = Instantiate(Resources.Load<GameObject>("UIAudio")).GetComponent<UIAudio>();
            DontDestroyOnLoad(instance.gameObject);
            instance.source = instance.GetComponent<AudioSource>();
            // Menus stay audible while a paused cutscene is silent.
            instance.source.ignoreListenerPause = true;
            instance.UpdateBindings();
        }

        // Include pooled controls and newly built panels before EventSystem processes input.
        private void Update() => UpdateBindings();

        private void UpdateBindings()
        {
            int count = Selectable.allSelectableCount;
            if (controls.Length < count)
            {
                controls = new Selectable[count * 2];
                previous = new Selectable[controls.Length];
            }

            Selectable.AllSelectablesNoAlloc(controls);
            for (int i = 0; i < count; i++)
            {
                var control = controls[i];
                if (ReferenceEquals(control, previous[i])) continue;
                if (control is not (Button or Toggle or Slider)) continue;
                if (!control.TryGetComponent<MenuButtonAudio>(out _))
                    control.gameObject.AddComponent<MenuButtonAudio>();
            }

            if (count < previousCount)
            {
                System.Array.Clear(controls, count, previousCount - count);
                System.Array.Clear(previous, count, previousCount - count);
            }
            previousCount = count;
            (controls, previous) = (previous, controls);
        }

        public static void PointerEnter(PointerEventData eventData)
        {
            if (eventData is ExtendedPointerEventData { pointerType: UIPointerType.Touch }) return;
            Hover();
        }

        public static void Hover()
        {
            if (instance != null) instance.hoverPending = true;
        }

        public static void Confirm()
        {
            if (instance == null || instance.confirmedFrame == Time.frameCount) return;
            instance.confirmedFrame = Time.frameCount;
            instance.source.PlayOneShot(instance.confirmClip, instance.confirmVolume);
        }

        private void LateUpdate()
        {
            // A tap or submit can also move focus during the same frame.
            if (hoverPending && confirmedFrame != Time.frameCount)
                source.PlayOneShot(hoverClip, hoverVolume);
            hoverPending = false;
        }
    }
}
