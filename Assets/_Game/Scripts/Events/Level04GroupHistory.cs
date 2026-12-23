using System;
using BullyingGame.LevelOne;
using UnityEngine;

namespace BullyingGame.Events
{
    // A chapter-select start has no live exchange. Reuse the original photos and answers.
    internal sealed class Level04GroupHistory : ScriptableObject
    {
        [SerializeField] private Sprite[] photos;
        [SerializeField] private WordCardData[] captions;

        internal static Level03PhonePost[] Read()
        {
            if (Level03PhoneExchange.ReportPosts is { Length: 3 } live) return live;
            var history = Resources.Load<Level04GroupHistory>("Level04GroupHistory");
            var posts = new Level03PhonePost[3];
            if (!history) return posts;
            for (int i = 0; i < posts.Length; i++)
            {
                var caption = history.captions[i];
                posts[i] = new Level03PhonePost(history.photos[i],
                    string.Join(" ", Array.ConvertAll(caption.Answer, caption.TextFor)));
            }
            return posts;
        }
    }
}
