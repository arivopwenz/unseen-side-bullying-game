using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace BullyingGame.Cutscenes
{
    [TrackClipType(typeof(BimaHandoffClip))]
    public sealed class BimaHandoffTrack : TrackAsset
    {
        public override void GatherProperties(PlayableDirector director, IPropertyCollector driver)
        {
            base.GatherProperties(director, driver);
            foreach (var clip in GetClips())
                if (clip.asset is BimaHandoffClip handoff)
                    handoff.RegisterProps(director, driver);
        }
    }
}
