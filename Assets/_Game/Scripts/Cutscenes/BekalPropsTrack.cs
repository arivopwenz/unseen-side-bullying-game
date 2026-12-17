using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using Unity.Cinemachine;

namespace BullyingGame.LevelOne
{
    [TrackClipType(typeof(BekalPropsClip))]
    [TrackBindingType(typeof(BekalCutsceneProps))]
    public sealed class BekalPropsTrack : TrackAsset
    {
        public override Playable CreateTrackMixer(PlayableGraph graph, GameObject owner, int inputCount) =>
            ScriptPlayable<Mixer>.Create(graph, inputCount);

        public override void GatherProperties(PlayableDirector director, IPropertyCollector driver)
        {
            base.GatherProperties(director, driver);
            if (!(director.GetGenericBinding(this) is BekalCutsceneProps props) || !props.IsConfigured) return;
            driver.AddFromName(props.BimaLunchBox, "m_Enabled");
            driver.AddFromName(props.BimaBottle, "m_Enabled");
            driver.AddFromName(props.MemetLunchBox, "m_Enabled");
            driver.AddFromName(props.RakaBottle, "m_Enabled");
            foreach (var item in new[] { props.BimaLunchBox, props.BimaBottle, props.MemetLunchBox, props.RakaBottle })
                driver.AddFromComponent(item.gameObject, item.transform);
        }

        private sealed class Mixer : PlayableBehaviour
        {
            BekalCutsceneProps pending;
            double time;

            public override void OnPlayableCreate(Playable playable) =>
                CinemachineCore.CameraUpdatedEvent.AddListener(AfterAnimation);

            public override void OnPlayableDestroy(Playable playable) =>
                CinemachineCore.CameraUpdatedEvent.RemoveListener(AfterAnimation);

            // Apply after humanoid tracks have written the final shoulder positions.
            void AfterAnimation(CinemachineBrain brain)
            {
                if (!pending || brain.gameObject.scene != pending.gameObject.scene) return;
                pending.Pose(time);
                pending = null;
            }

            public override void ProcessFrame(Playable playable, FrameData info, object playerData)
            {
                pending = playerData as BekalCutsceneProps;
                time = playable.GetTime();
                if (pending) pending.Evaluate(time);
            }
        }
    }
}
