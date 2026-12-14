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
        private static readonly Dictionary<TMP_Text,float> baseFonts = new Dictionary<TMP_Text,float>();
        private static readonly Dictionary<CinemachineInputAxisController,float[]> baseGains = new Dictionary<CinemachineInputAxisController,float[]>();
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
            var removedCameras = new List<CinemachineInputAxisController>();
            foreach (var camera in baseGains.Keys)
                if (camera == null) removedCameras.Add(camera);
            foreach (var camera in removedCameras)
                baseGains.Remove(camera);

            float sensitivity = PlayerPrefs.GetFloat("Story.Sensitivity", 1f);
            bool invertY = PlayerPrefs.GetInt("Story.InvertY", 0) == 1;
            foreach (var axis in FindObjectsByType<CinemachineInputAxisController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!baseGains.TryGetValue(axis, out var gains))
                {
                    gains = new float[axis.Controllers.Count];
                    for (int i = 0; i < gains.Length; i++)
                        gains[i] = axis.Controllers[i].Input.Gain;
                    baseGains.Add(axis, gains);
                    ConfigureChapterOrbit(axis);
                }

                for (int i = 0; i < axis.Controllers.Count && i < gains.Length; i++)
                    axis.Controllers[i].Input.Gain = gains[i] * sensitivity * (i == 1 && invertY ? -1f : 1f);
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
        public static void Show(Action onClose=null)
        {
            bool switchingToHelp = false;
            var panel = StoryOverlay.Show("Pengaturan", "", new[] { "Bantuan kontrol", "Selesai" }, index =>
            {
                if (index == 0)
                {
                    switchingToHelp = true;
                    Help(() => Show(onClose));
                    switchingToHelp = false;
                }
                else StoryOverlay.Current?.Dismiss();
            }, () =>
            {
                PlayerPrefs.Save();
                if (!switchingToHelp) onClose?.Invoke();
            });
            panel.Body.gameObject.SetActive(false);
            Action refresh=()=>{PlayerPrefs.Save();Apply();};
            var volume = CreateVolumeSlider(panel.Content);
            var text=StoryOverlay.Button(panel.Content,"",new Vector2(0,-150),new Vector2(990,70),null);
            Action textLabel=()=>text.GetComponentInChildren<TMP_Text>().text="Ukuran teks: "+Mathf.RoundToInt(PlayerPrefs.GetFloat("Story.TextScale",1)*100)+"%";
            text.onClick.AddListener(()=>{float s=PlayerPrefs.GetFloat("Story.TextScale",1);PlayerPrefs.SetFloat("Story.TextScale",s<1.05f?1.15f:s<1.2f?1.3f:1);refresh();textLabel();});textLabel();
            var sensitivity=StoryOverlay.Button(panel.Content,"",new Vector2(0,-240),new Vector2(990,70),null);
            Action sensitivityLabel=()=>sensitivity.GetComponentInChildren<TMP_Text>().text="Sensitivitas kamera: "+PlayerPrefs.GetFloat("Story.Sensitivity",1).ToString("0.0")+"x";
            sensitivity.onClick.AddListener(()=>{float s=PlayerPrefs.GetFloat("Story.Sensitivity",1);PlayerPrefs.SetFloat("Story.Sensitivity",s<.75f?1:s<1.25f?1.5f:.5f);refresh();sensitivityLabel();});sensitivityLabel();
            var invert=StoryOverlay.Button(panel.Content,"",new Vector2(0,-330),new Vector2(990,70),null);
            Action invertLabel=()=>invert.GetComponentInChildren<TMP_Text>().text="Balik sumbu vertikal: "+(PlayerPrefs.GetInt("Story.InvertY",0)==1?"Ya":"Tidak");
            invert.onClick.AddListener(()=>{PlayerPrefs.SetInt("Story.InvertY",1-PlayerPrefs.GetInt("Story.InvertY",0));refresh();invertLabel();});invertLabel();
            var instant=StoryOverlay.Button(panel.Content,"",new Vector2(0,-420),new Vector2(990,70),null);
            Action instantLabel=()=>instant.GetComponentInChildren<TMP_Text>().text="Teks langsung lengkap: "+(PlayerPrefs.GetInt("Story.InstantText",0)==1?"Ya":"Tidak");
            instant.onClick.AddListener(()=>{PlayerPrefs.SetInt("Story.InstantText",1-PlayerPrefs.GetInt("Story.InstantText",0));refresh();instantLabel();});instantLabel();
            foreach(var r in panel.Content.GetComponentsInChildren<RectTransform>()) if(r.parent==panel.Content){r.anchorMin=r.anchorMax=new Vector2(.5f,1);}
            EventSystem.current?.SetSelectedGameObject(volume.gameObject);
        }

        private static Slider CreateVolumeSlider(RectTransform parent)
        {
            var row = StoryOverlay.Rect(parent, "Volume Utama", new Vector2(0, -60), new Vector2(990, 70));
            var background = row.gameObject.AddComponent<Image>();
            background.color = new Color(.10f, .25f, .28f);
            background.raycastTarget = false;

            var label = StoryOverlay.Text(row, "Label", "Volume Utama", new Vector2(-333, 0), new Vector2(250, 42), 22);
            label.alignment = TextAlignmentOptions.MidlineLeft;
            var percentage = StoryOverlay.Text(row, "Persentase", "", new Vector2(411, 0), new Vector2(90, 42), 22);
            percentage.alignment = TextAlignmentOptions.Center;

            var slider = DefaultControls.CreateSlider(new DefaultControls.Resources()).GetComponent<Slider>();
            slider.name = "Slider Volume Utama";
            var rect = (RectTransform)slider.transform;
            rect.SetParent(row, false);
            rect.anchoredPosition = new Vector2(60, 0);
            rect.sizeDelta = new Vector2(540, 42);
            slider.gameObject.AddComponent<UICornerSelectIndicator>();
            slider.transform.Find("Background").GetComponent<Image>().color = new Color(.035f, .07f, .09f);
            slider.fillRect.GetComponent<Image>().color = new Color(.32f, .67f, .59f);
            var colors = slider.colors;
            colors.highlightedColor = colors.selectedColor = new Color(.55f, .9f, .8f);
            slider.colors = colors;
            slider.maxValue = 100;
            slider.wholeNumbers = true;
            slider.SetValueWithoutNotify(Mathf.RoundToInt(MasterVolume.Value * 100));
            percentage.text = $"{slider.value:0}%";
            slider.onValueChanged.AddListener(value =>
            {
                MasterVolume.Set(value / 100);
                percentage.text = $"{value:0}%";
            });
            return slider;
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
