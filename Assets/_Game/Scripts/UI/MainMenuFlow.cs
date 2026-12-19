using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using BullyingGame.Core;
using BullyingGame.Save;
using BullyingGame.LevelOne;
using BullyingGame.Campaign;
using BullyingGame.Audio;
using UnityEngine.EventSystems;

namespace BullyingGame.UI
{
    [DefaultExecutionOrder(-120)]
    public class MainMenuFlow : MonoBehaviour
    {
        [Header("Menu")]
        [SerializeField] private Button newGameButton;
        [SerializeField] private Button continueButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private Slider volumeSlider;
        [SerializeField] private TMP_Text statusText;
        [Header("Chapter Scenes")]
        [SerializeField] private NarrativeChapterData[] chapters;
        private bool loading;
        private void Awake() => BootstrapLauncher.EnsurePersistentSystems();
        private void Start()
        {
            Time.timeScale = 1;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            GameStateManager.Instance.SetState(GameState.MainMenu);
            if (newGameButton != null) newGameButton.onClick.AddListener(NewGame);
            if (continueButton != null)
            {
                continueButton.onClick.AddListener(ContinueGame);
                continueButton.interactable = CanContinue;
            }
            if (settingsButton != null) settingsButton.onClick.AddListener(ToggleSettings);
            if (quitButton != null) quitButton.onClick.AddListener(Quit);
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (volumeSlider != null)
            {
                volumeSlider.SetValueWithoutNotify(MasterVolume.Value);
                volumeSlider.onValueChanged.AddListener(MasterVolume.Set);
            }
            if (statusText != null) statusText.text = SaveManager.Instance.LastError ?? (SaveManager.Instance.CurrentData.campaignCompleted
                ? "Cerita selesai. Dukungan dan pemantauan sekolah berlanjut."
                : "Aji • 5 chapter • 15 misi\nWASD bergerak • Mouse kamera • E interaksi • J jurnal • M peta • Esc jeda");
            if (newGameButton != null)
                EventSystem.current?.SetSelectedGameObject(newGameButton.gameObject);
        }
        public void NewGame()
        {
            if (loading) return;
            StoryOverlay.Show("Mulai cerita baru?", "Progres cerita saat ini akan diganti. Pengaturan kamera, audio dan teks tetap dipertahankan.", new[]{"Batal", "Mulai baru"}, index =>
            {
                StoryOverlay.Current?.Dismiss();
                if(index != 1) return;
                if (!SaveManager.Instance.TryResetProgress())
                {
                    if (statusText != null) statusText.text = SaveManager.Instance.LastError;
                    return;
                }
                if (LevelOneCheckpoint.ResetDayTwo() && CampaignCheckpoint.Reset()) StartCoroutine(LoadLevel(startPrologue: true));
                else if (statusText != null) statusText.text = "Progres Level 01 gagal direset. Coba lagi.";
            });
        }
        private bool CanContinue => SaveManager.Instance.HasSave || LevelOneCheckpoint.HasDayTwoProgress ||
            CampaignCheckpoint.Load().unlockedChapter > 1;

        public void ContinueGame()
        {
            if (loading || !CanContinue) return;
            if (SaveManager.Instance.HasSave) SaveManager.Instance.LoadGame();
            StartCoroutine(LoadLevel());
        }
        private IEnumerator LoadLevel(bool startPrologue = false)
        {
            loading = true;
            if (newGameButton != null) newGameButton.interactable = false;
            if (continueButton != null) continueButton.interactable = false;
            if (statusText != null) statusText.text = "Memuat cerita...";
            GameStateManager.Instance.SetState(GameState.Loading);
            var save = SaveManager.Instance;
            int index = Mathf.Clamp(save.CurrentData.currentChapter - 1, 0, chapters.Length - 1);
            bool opening = startPrologue || save.HasStoryFlag(Prologue.PrologueCinematics.InProgressFlag);
            string scene = opening ? "Tutorial" : chapters[index].SceneName;
            var finalCampaign = CampaignCheckpoint.Load();
            if (!opening && finalCampaign.unlockedChapter > 1)
                scene = finalCampaign.activeChapter == 3 &&
                    System.Array.IndexOf(finalCampaign.completedStepIds, CampaignCheckpoint.ChapterThreePartOne) >= 0
                    ? Events.Level03PartTwoDirector.SceneName : "Level" + finalCampaign.activeChapter.ToString("00");
            if (startPrologue && ChapterSceneFlow.CanLoad(scene))
            {
                save.SetStoryFlag(Prologue.PrologueCinematics.InProgressFlag);
                save.SaveGame();
            }
            if (ChapterSceneFlow.CanLoad(scene) && ChapterSceneFlow.Load(scene)) yield break;
            else
            {
                loading = false;
                GameStateManager.Instance.SetState(GameState.MainMenu);
                if (newGameButton != null) newGameButton.interactable = true;
                if (continueButton != null) continueButton.interactable = CanContinue;
                if (statusText != null) statusText.text = "Scene chapter belum tersedia.";
            }
        }
        public void ToggleSettings()
        {
            StorySettings.Show(() =>
            {
                if (settingsButton != null && settingsButton.isActiveAndEnabled)
                    EventSystem.current?.SetSelectedGameObject(settingsButton.gameObject);
            });
        }
        public void ShowHelp() => StorySettings.Help();
        private void OnDisable() => PlayerPrefs.Save();
        public void Quit() => Application.Quit();
    }
}
