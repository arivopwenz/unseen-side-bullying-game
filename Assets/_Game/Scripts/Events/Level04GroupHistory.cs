using System;
using BullyingGame.LevelOne;
using UnityEngine;

namespace BullyingGame.Events
{
    // Keep the evidence for a BK session even if the player replays the phone chapter.
    internal sealed class Level04GroupHistory : ScriptableObject
    {
        [SerializeField] private Sprite[] photos;
        [SerializeField] private Sprite[] photoChoices;
        [SerializeField] private WordCardData[] captions;

        internal static Level03PhonePost[] Read()
        {
            var data = Campaign.CampaignCheckpoint.Load();
            var names = data.officePhotoNames;
            if (names == null || names.Length != 3)
            {
                if (Level03PhoneExchange.ReportPosts is { Length: 3 } live) return live;
                names = data.reportPhotoNames;
            }
            var history = Resources.Load<Level04GroupHistory>("Level04GroupHistory");
            var posts = new Level03PhonePost[3];
            if (!history) return posts;
            for (int i = 0; i < posts.Length; i++)
            {
                var caption = history.captions[i];
                var chosen = names != null && names.Length == posts.Length && history.photoChoices != null
                    ? Array.Find(history.photoChoices, photo => photo && photo.name == names[i])
                    : null;
                posts[i] = new Level03PhonePost(chosen ? chosen : history.photos[i],
                    string.Join(" ", Array.ConvertAll(caption.Answer, caption.TextFor)));
            }
            return posts;
        }
    }
}
