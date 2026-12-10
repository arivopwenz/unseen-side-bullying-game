using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BullyingGame.Events
{
    internal readonly struct Level03PhonePost
    {
        public readonly Sprite Photo;
        public readonly string Caption;

        public Level03PhonePost(Sprite photo, string caption)
        {
            Photo = photo;
            Caption = caption;
        }
    }

    internal static class Level03PhoneExchange
    {
        internal const string AjiScene = "level03_Hp_Aji";
        private static Level03PhonePost[] pending;
        internal static Level03PhonePost[] ReportPosts { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void Clear()
        {
            pending = null;
            ReportPosts = null;
        }

        internal static void Send(List<Level03PhonePost> posts) => ReportPosts = pending = posts.ToArray();

        internal static Level03PhonePost[] Receive()
        {
            var posts = pending;
            pending = null;
            return posts;
        }

        internal static IEnumerator Fade(CanvasGroup curtain, float target, float duration)
        {
            curtain.blocksRaycasts = true;
            float start = curtain.alpha;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                curtain.alpha = Mathf.SmoothStep(start, target, elapsed / duration);
                yield return null;
            }
            curtain.alpha = target;
            curtain.blocksRaycasts = target > 0f;
        }
    }
}
