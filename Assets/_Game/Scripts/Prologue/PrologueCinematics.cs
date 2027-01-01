using System.Collections;
using BullyingGame.Core;
using UnityEngine;
using UnityEngine.Playables;

namespace BullyingGame.Prologue
{
    public sealed class PrologueCinematics : MonoBehaviour
    {
        public enum Sequence { None, MasukKelas, TanyaSikka }
        public static Sequence Pending { get; private set; }
        public const string InProgressFlag = "prologue.in-progress";

        [SerializeField] private PlayableDirector masukKelas;
        [SerializeField] private PlayableDirector tanyaSikka;
        [SerializeField] private PlayableDirector istirahat;
        [SerializeField] private PlayableDirector pulangBersama;

        [Header("Timeline Actors")]
        [SerializeField] private Animator[] cinematicActors;

        private void Awake()
        {
            if (cinematicActors == null) return;
            foreach (var actor in cinematicActors)
            {
                if (actor == null || actor.runtimeAnimatorController == null) continue;
                // Gameplay movement is disabled here, so Timeline actors need a
                // grounded idle state instead of the controller's falling state.
                foreach (var parameter in actor.parameters)
                {
                    if (parameter.name == "Grounded" && parameter.type == AnimatorControllerParameterType.Bool)
                        actor.SetBool(parameter.nameHash, true);
                    else if (parameter.name == "Speed" && parameter.type == AnimatorControllerParameterType.Float)
                        actor.SetFloat(parameter.nameHash, 0f);
                    else if (parameter.name == "Jump" && parameter.type == AnimatorControllerParameterType.Trigger)
                        actor.ResetTrigger(parameter.nameHash);
                }
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSequence() => Pending = Sequence.None;

        public static bool Load(Sequence sequence)
        {
            if (!ChapterSceneFlow.CanLoad("Cutscene perkenalan kelas")) return false;
            Pending = sequence;
            if (!ChapterSceneFlow.Load("Cutscene perkenalan kelas")) return false;
            Campaign.CampaignCheckpoint.SetProloguePart(sequence.ToString());
            return true;
        }

        private IEnumerator Start()
        {
            if (Pending == Sequence.None) yield break;
            GameStateManager.Instance?.SetState(GameState.Cinematic);
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;

            if (Pending == Sequence.MasukKelas)
            {
                yield return Play(masukKelas);
                if (ChapterSceneFlow.Load("Perkenalan")) Pending = Sequence.None;
                yield break;
            }

            if (tanyaSikka != null && tanyaSikka.playableAsset != null)
                yield return Play(tanyaSikka);
            yield return Play(istirahat);
            yield return Play(pulangBersama);
            if (ChapterSceneFlow.ContinueOrStart(ChapterSceneFlow.LevelOneSceneName))
            {
                var save = Save.SaveManager.Instance;
                if (save != null)
                {
                    save.SetStoryFlag(InProgressFlag, false);
                    save.SaveGame();
                }
                Campaign.CampaignCheckpoint.SetProloguePart("");
                Pending = Sequence.None;
            }
        }

        private static IEnumerator Play(PlayableDirector director)
        {
            if (director == null || director.playableAsset == null)
            {
                Debug.LogError("Timeline prologue belum terpasang.");
                yield break;
            }
            director.extrapolationMode = DirectorWrapMode.None;
            director.time = 0;
            director.Play();
            yield return null;
            while (director.state == PlayState.Playing) yield return null;
            director.Stop();
        }
    }
}
