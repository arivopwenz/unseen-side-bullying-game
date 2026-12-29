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
                : "Aji • 5 chapter • 15 misi\nWASD bergerak • Mouse kamera • E interaksi • M peta • Esc jeda");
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
            var finalCampaign = CampaignCheckpoint.Load();
            bool opening = startPrologue || (finalCampaign.activeChapter == 1 &&
                !LevelOneCheckpoint.CanResumeDayTwo() && save.HasStoryFlag(Prologue.PrologueCinematics.InProgressFlag));
            string scene = startPrologue ? "Prologue" : "Tutorial";
            if (startPrologue && ChapterSceneFlow.CanLoad(scene))
            {
                save.SetStoryFlag(Prologue.PrologueCinematics.InProgressFlag);
                save.SaveGame();
            }
            if (opening ? ChapterSceneFlow.Load(scene) : ChapterSceneFlow.ContinueChapter(finalCampaign)) yield break;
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
        public void Quit()
        {
            if (loading) return;
            StoryOverlay.Show("Keluar dari game?", "Kamu yakin ingin keluar? Progres yang sudah tersimpan tetap aman.", new[]{"Batal", "Keluar"}, index =>
            {
                StoryOverlay.Current?.Dismiss();
                if (index == 1) CloseGame();
            }, () =>
            {
                if (quitButton != null && quitButton.isActiveAndEnabled)
                    EventSystem.current?.SetSelectedGameObject(quitButton.gameObject);
            });
        }
        private static void CloseGame()
        {
            PlayerPrefs.Save();
#if UNITY_EDITOR
            // Application.Quit does nothing in the editor, so stop Play Mode instead.
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
