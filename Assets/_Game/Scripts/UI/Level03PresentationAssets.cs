using System.Collections;
using BullyingGame.LevelOne;
using BullyingGame.UI.Transitions;
using TMPro;
using UnityEngine;

namespace BullyingGame.UI
{
    public sealed class Level03PresentationAssets : ScriptableObject
    {
        [SerializeField] private TMP_FontAsset objectiveFont, speakerFont;
        [SerializeField] private Texture2D fatherPortrait, motherPortrait;
        [SerializeField] private Shader familyPortraitShader;
        [SerializeField] private Sprite interactIcon, gamepadInteractIcon, gamepadTalkIcon, wordCard, worldPanel;
        [SerializeField] private Sprite actionCard;
        [SerializeField] private GameOverUIController phoneFailure;
        internal GameOverUIController PhoneFailure => phoneFailure;
        [SerializeField] private Texture2D chapterTwoArtwork, chapterThreeArtwork, chapterFourArtwork;
        [SerializeField] private Sprite chapterLogo, objectiveBackground;

        internal Texture2D ChapterTwoArtwork => chapterTwoArtwork;
        internal Texture2D ChapterThreeArtwork => chapterThreeArtwork;
        internal Texture2D ChapterFourArtwork => chapterFourArtwork;
        internal Sprite ChapterLogo => chapterLogo;
        internal Sprite ObjectiveBackground => objectiveBackground;
        [SerializeField] private CircularPuzzleTransitionController circularTransition;

        internal TMP_FontAsset ObjectiveFont => objectiveFont;
        internal Sprite GamepadTalkIcon => gamepadTalkIcon;
        internal Sprite WordCard => wordCard;
        [Header("Petunjuk lanjut dan lewati")]
        [SerializeField] private Sprite nextIcon;
        [SerializeField] private Sprite skipIcon, skipButton, holdRing, holdRingFill;
        [SerializeField] private Sprite jumpIcon, spaceKey, gamepadJumpKey;
        [SerializeField] private Sprite pushIcon, exitIcon;
        internal Sprite PushIcon => pushIcon;
        internal Sprite ExitIcon => exitIcon;
        internal Sprite JumpIcon => jumpIcon;
        internal Sprite NextIcon => nextIcon;
        internal Sprite SkipIcon => skipIcon;
        internal Sprite SkipButton => skipButton;
        internal Sprite HoldRing => holdRing;
        internal Sprite HoldRingFill => holdRingFill;
        internal Sprite KeyIcon(string key) => key?.ToUpperInvariant() switch
        {
            "E" => interactIcon,
            "A" => gamepadTalkIcon,
            "X" => gamepadInteractIcon,
            "Y" => gamepadJumpKey,
            "SPACE" or "SPASI" => spaceKey,
            _ => null
        };
        internal Sprite ActionCard => actionCard;
        internal TMP_FontAsset SpeakerFont => speakerFont;

        [SerializeField] private Sprite ratnaPortrait, damarPortrait, fatimahPortrait, rakaPortrait, jayaPortrait, yuniPortrait;

        [SerializeField] private GameObject pauseMenu;
        internal GameObject PauseMenu => pauseMenu;

        internal Sprite Portrait(string speaker) => speaker switch
        {
            "Bu Ratna" => ratnaPortrait,
            "Pak Damar" => damarPortrait,
            "Fatimah" => fatimahPortrait,
            "Raka" => rakaPortrait,
            "Pak Jaya" => jayaPortrait,
            "Bu Yuni" => yuniPortrait,
            _ => null
        };

        internal static Level03PresentationAssets Load() => Resources.Load<Level03PresentationAssets>("Level03Presentation");

        internal static LevelOneView CreateView(Transform parent)
        {
            var assets = Load();
            var ui = new GameObject("Presentasi Level01");
            ui.transform.SetParent(parent, false);
            var view = ui.AddComponent<LevelOneView>();
            view.UseTutorialDialogue();
            if (assets != null)
                view.SetFamilyPortraits(assets.fatherPortrait, assets.motherPortrait, assets.familyPortraitShader, assets.speakerFont);
            view.UseTopStoryHud(assets?.objectiveFont, assets?.objectiveBackground);
            view.UseStoryWordCard(assets != null ? assets.wordCard : null);
            view.SetGameplayVisible(false);
            return view;
        }

        internal static void ConfigureScreenPrompt(LevelOneView view)
        {
            var assets = Load();
            view.ConfigureStoryScreenPrompt(assets?.interactIcon, assets?.gamepadInteractIcon, assets?.gamepadTalkIcon,
                assets?.objectiveFont);
        }

        internal static WorldStoryPrompt CreateWorldPrompt(Transform parent)
        {
            var assets = Load();
            return WorldStoryPrompt.Create(parent, assets?.objectiveFont, assets?.interactIcon,
                assets?.gamepadInteractIcon, assets?.gamepadTalkIcon, assets?.worldPanel);
        }

        internal static CircularPuzzleTransitionController CreateTransition(Transform parent)
        {
            var assets = Load();
            if (assets != null && assets.circularTransition != null)
                return Instantiate(assets.circularTransition, parent);
            var transition = new GameObject("Circular Puzzle Transition");
            transition.transform.SetParent(parent, false);
            return transition.AddComponent<CircularPuzzleTransitionController>();
        }

        internal static IEnumerator Monologue(LevelOneView view, string speaker, string line, float seconds,
            string recording = null)
        {
            var voice = recording == null ? null : Events.Level03Voice.Attach(view.gameObject);
            if (voice) seconds = Mathf.Max(seconds, voice.Play(recording) + .25f);
            view.ShowSubtitle(speaker, line, seconds);
            yield return new WaitForSeconds(seconds);
            view.HideGuidanceToast();
        }
    }
}
