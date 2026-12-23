using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using BullyingGame.Audio;
using TMPro;
using Unity.Cinemachine;

namespace BullyingGame.UI
{
    public class StorySettings : MonoBehaviour
    {
        private const string ControlHelpResource = "ControlHelp";
        private const string SensitivityKey = "Story.Sensitivity";
        private const float BaseLookBoost = 1.12f;
        private static readonly float[] sensitivityOptions = { .5f, 1f, 1.5f, 2f, 2.5f };
        private static readonly Dictionary<TMP_Text,float> baseFonts = new Dictionary<TMP_Text,float>();
        private sealed class CameraGain
        {
            internal float Value;
        }
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<CinemachineInputAxisController.Reader, CameraGain> baseGains = new();

        private static int SensitivityIndex
        {
            get
            {
                float saved = PlayerPrefs.GetFloat(SensitivityKey, 1f);
                int best = 1;
                for (int i = 0; i < sensitivityOptions.Length; i++)
                    if (Mathf.Abs(sensitivityOptions[i] - saved) < Mathf.Abs(sensitivityOptions[best] - saved))
                        best = i;
                return best;
            }
        }

        internal static float LookMultiplier => BaseLookBoost * sensitivityOptions[SensitivityIndex];
        internal static bool InvertLookY => PlayerPrefs.GetInt("Story.InvertY", 0) == 1;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init() { SceneManager.sceneLoaded -= Loaded; SceneManager.sceneLoaded += Loaded; Apply(); }
        private static void Loaded(Scene scene, LoadSceneMode mode) { baseFonts.Clear(); Apply(); }
        public static void Apply()
        {

            float scale=PlayerPrefs.GetFloat("Story.TextScale",1);
            foreach(var t in UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            {
                if(t is not TextMeshProUGUI || t.GetComponentInParent<StoryOverlay>()!=null)continue;
                if(!baseFonts.ContainsKey(t))baseFonts[t]=t.fontSize;
                t.fontSize=baseFonts[t]*scale;
            }
            var sequence=UnityEngine.Object.FindAnyObjectByType<BullyingGame.Core.StoryChapterSequence>();
            if(sequence!=null&&sequence.ActiveQuest!=null)UnityEngine.Object.FindAnyObjectByType<QuestHUDUI>()?.RefreshQuest(sequence.ActiveQuest);
            float look = LookMultiplier;
            bool invertY = InvertLookY;
            foreach (var axis in UnityEngine.Object.FindObjectsByType<CinemachineInputAxisController>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                ConfigureChapterOrbit(axis);
                foreach (var control in axis.Controllers)
                {
                    if (control.Name != "Look Orbit X" && control.Name != "Look Orbit Y") continue;
                    float gain = baseGains.GetValue(control.Input, reader => new CameraGain { Value = reader.Gain }).Value;
                    control.Input.Gain = gain * look * (invertY && control.Name == "Look Orbit Y" ? -1 : 1);
                }
            }
        }

        private static void ConfigureChapterOrbit(CinemachineInputAxisController axis)
        {
            const string chapterFolderPrefix = "Assets/_Game/Scenes/Levels/Level_0";
            var path = axis.gameObject.scene.path;
            if (!path.StartsWith(chapterFolderPrefix, StringComparison.Ordinal) ||
                path.Length <= chapterFolderPrefix.Length + 1 ||
                path[chapterFolderPrefix.Length] is < '1' or > '4' ||
                path[chapterFolderPrefix.Length + 1] != '/' ||
                axis.ReadControlValueOverride != null) return;

            var horizontal = axis.Controllers.Find(controller => controller.Name == "Look Orbit X");
            var vertical = axis.Controllers.Find(controller => controller.Name == "Look Orbit Y");
            if (horizontal == null || vertical == null) return;

            float horizontalGain = Mathf.Abs(horizontal.Input.Gain);
            float verticalGain = Mathf.Abs(vertical.Input.Gain);
            if (horizontalGain <= 0f || verticalGain <= 0f) return;

            horizontal.Driver.AccelTime = vertical.Driver.AccelTime = .05f;
            horizontal.Driver.DecelTime = vertical.Driver.DecelTime = .07f;
            axis.ReadControlValueOverride = (action, hint, context, readDefault) =>
            {
                bool pitch = hint == IInputAxisOwner.AxisDescriptor.Hints.Y;
                var orbit = pitch ? vertical : horizontal;
                if (action.id != orbit.Input.InputAction?.action?.id ||
                    action.activeControl is not UnityEngine.InputSystem.Controls.Vector2Control control ||
                    control.device is not Mouse)
                    return readDefault(action, hint, context, null);

                // Read mouse displacement without the shared Look binding's multiplier.
                // Cinemachine integrates speed; mouse delta already measures movement per frame.
                var delta = control.ReadValue();
                float amount = pitch ? delta.y * .034f / verticalGain : delta.x * .045f / horizontalGain;
                if (Time.deltaTime <= 0f) return 0f;
                if (orbit.Input.CancelDeltaTime)
                    return axis.IgnoreTimeScale ? amount * Time.deltaTime / Time.unscaledDeltaTime : amount;
                float frameTime = axis.IgnoreTimeScale ? Time.unscaledDeltaTime : Time.deltaTime;
                return amount / frameTime;
            };
        }
        [Serializable]
        private class Adjustment
        {
            [SerializeField] private Slider slider;
            [SerializeField] private Button decrease, increase;
            [SerializeField] private TMP_Text valueText;

            internal void Bind(int initial, int maximum, int step, Func<int, string> format, Action<int> save)
            {
                slider.maxValue = maximum;
                slider.SetValueWithoutNotify(initial);
                valueText.text = format(initial);
                slider.onValueChanged.AddListener(value =>
                {
                    int index = Mathf.RoundToInt(value);
                    valueText.text = format(index);
                    save(index);
                });
                decrease.onClick.AddListener(() => slider.value -= step);
                increase.onClick.AddListener(() => slider.value += step);
            }

            internal void Focus() => slider.Select();
        }

        [Serializable]
        private class SwitchRow
        {
            [SerializeField] private Button button;
            [SerializeField] private RectTransform knob;
            [SerializeField] private TMP_Text valueText;

            internal void Bind(string key)
            {
                bool enabled = PlayerPrefs.GetInt(key, 0) == 1;
                void Draw()
                {
                    knob.anchoredPosition = new Vector2(enabled ? 46 : -46, 0);
                    button.image.color = enabled ? new Color32(255, 210, 75, 255) : new Color32(117, 150, 188, 255);
                    valueText.text = enabled ? "Ya" : "Tidak";
                }
                Draw();
                button.onClick.AddListener(() =>
                {
                    enabled = !enabled;
                    PlayerPrefs.SetInt(key, enabled ? 1 : 0);
                    SaveAndApply();
                    Draw();
                });
            }
        }

        [Header("Pengaturan")]
        [SerializeField] private Adjustment volume, graphics, textSize, sensitivity;
        [SerializeField] private SwitchRow invertY, instantText;
        [SerializeField] private Button tutorialButton, doneButton;
        private static readonly float[] textScales = { 1f, 1.15f, 1.3f };

        private static void SaveAndApply()
        {
            PlayerPrefs.Save();
            Apply();
        }

        public static void Show(Action onClose = null)
        {
            var prefab = Resources.Load<StoryOverlay>("CanvasPengaturan");
            if (prefab == null)
            {
                Debug.LogError("CanvasPengaturan tidak ditemukan.");
                onClose?.Invoke();
                return;
            }

            bool openingTutorial = false;
            var panel = StoryOverlay.ShowPrefab(prefab, () =>
            {
                PlayerPrefs.Save();
                if (!openingTutorial) onClose?.Invoke();
            });
            var settings = panel.GetComponent<StorySettings>();
            settings.Bind();
            settings.doneButton.onClick.AddListener(panel.Dismiss);
            settings.tutorialButton.onClick.AddListener(() =>
            {
                openingTutorial = true;
                Help(() => Show(onClose));
                openingTutorial = false;
            });
        }

        private void Bind()
        {
            graphics.Bind((int)Core.StoryGraphics.Current, (int)Core.StoryGraphics.Mode.Maksimal, 1,
                i => ((Core.StoryGraphics.Mode)i).ToString(),
                i => Core.StoryGraphics.Select((Core.StoryGraphics.Mode)i));

            volume.Bind(Mathf.RoundToInt(MasterVolume.Value * 100), 100, 5,
                v => $"{v}%", v => MasterVolume.Set(v / 100f));

            float scale = PlayerPrefs.GetFloat("Story.TextScale", 1f);
            textSize.Bind(scale < 1.075f ? 0 : scale < 1.225f ? 1 : 2, textScales.Length - 1, 1,
                i => $"{Mathf.RoundToInt(textScales[i] * 100)}%", i =>
                {
                    PlayerPrefs.SetFloat("Story.TextScale", textScales[i]);
                    SaveAndApply();
                });
            var culture = System.Globalization.CultureInfo.GetCultureInfo("id-ID");
            sensitivity.Bind(SensitivityIndex, sensitivityOptions.Length - 1, 1,
                i => sensitivityOptions[i].ToString("0.#", culture) + "x", i =>
                {
                    PlayerPrefs.SetFloat(SensitivityKey, sensitivityOptions[i]);
                    SaveAndApply();
                });
            invertY.Bind("Story.InvertY");
            instantText.Bind("Story.InstantText");
            volume.Focus();
        }

        public static void Help(Action onClose = null)
        {
            var prefab = Resources.Load<GameObject>(ControlHelpResource);
            if (prefab == null || !prefab.TryGetComponent<StoryOverlay>(out var overlayPrefab))
            {
                Debug.LogError("Prefab Bantuan Kontrol tidak ditemukan.");
                return;
            }

            var previousSelection = EventSystem.current?.currentSelectedGameObject;
            var view = StoryOverlay.ShowPrefab(overlayPrefab, onClose ?? (() =>
            {
                if (previousSelection != null && previousSelection.activeInHierarchy)
                    EventSystem.current?.SetSelectedGameObject(previousSelection);
            }));
            var tutorial = view.GetComponent<ControlTutorialController>();
            tutorial.ReferenceClosed += view.Dismiss;
            tutorial.OpenReferenceTutorial();
        }
    }
}
