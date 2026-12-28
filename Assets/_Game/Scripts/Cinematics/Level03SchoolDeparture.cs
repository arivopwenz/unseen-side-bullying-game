using System.Collections;
using BullyingGame.Campaign;
using BullyingGame.Core;
using BullyingGame.UI;
using UnityEngine;
using UnityEngine.Playables;

namespace BullyingGame.Cinematics
{
    [RequireComponent(typeof(PlayableDirector)), DisallowMultipleComponent]
    public sealed class Level03SchoolDeparture : MonoBehaviour
    {
        private IEnumerator Start()
        {
            var director = GetComponent<PlayableDirector>();
            bool available = director.playableAsset && director.duration > 0 && !double.IsInfinity(director.duration);
            if (available)
            {
                TimelineCast.PrepareStandalone(director);
                director.timeUpdateMode = DirectorUpdateMode.GameTime;
                director.extrapolationMode = DirectorWrapMode.Hold;
                director.time = 0;
                director.Evaluate();
            }
            while (ChapterClosingTransition.IsOpening || (LoadingScreenController.Instance &&
                   LoadingScreenController.Instance.IsLoading)) yield return null;

            if (available)
            {
                GameStateManager.Instance?.SetState(GameState.Cinematic);
                director.Play();
                // Hold the final pose until the loading cover takes over. A pause is not completion.
                while (director && director.playableGraph.IsValid() && director.time < director.duration - .001)
                    yield return null;
            }
            else Debug.LogWarning("Timeline Memet dan Raka tidak tersedia. Melanjutkan ke rumah Memet.", this);

            ChapterSceneFlow.Load(ChapterSceneFlow.MemetHouse);
        }
    }
}
