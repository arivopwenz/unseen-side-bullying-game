using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using BullyingGame.Core;
using BullyingGame.UI;
using UnityEngine;

namespace BullyingGame.Dialogue
{
    internal static class DialogueReading
    {
        private const int MaxPageLength = 185;
        private const int MaxSentences = 3;
        private static readonly Regex SentenceEnd = new(
            @"(?<=[.!?])(?<!\b(?:Dr|dr|No|Rp|Jl|Sdr)\.)[""”’)]*\s+|(?:\r?\n){2,}");
        private static readonly Regex Word = new(@"[\p{L}\p{N}]+");

        internal static bool IsPaused => GameStateManager.Instance?.CurrentState == GameState.Paused;

        internal static float Seconds(string text) =>
            Mathf.Clamp(1.25f + Word.Matches(text ?? "").Count * .21f, 2.2f, 9f);

        // Only remove the input lock. Timed subtitles still need their full reading time.
        internal static float InteractiveDelay(string text, float minimum = 0f) =>
            PlayerAccessibility.InstantText ? 0f : Mathf.Max(minimum, Seconds(text));

        internal static IEnumerator Wait(float seconds)
        {
            while (seconds > 0f)
            {
                yield return null;
                if (!IsPaused) seconds -= Time.unscaledDeltaTime;
            }
        }

        internal static IEnumerator ReadPage(string text, Action<bool> display, Func<bool> advance,
            float minimum = 0f)
        {
            float delay = advance == null ? Mathf.Max(minimum, Seconds(text)) : InteractiveDelay(text, minimum);
            if (delay > 0f)
            {
                display(false);
                yield return Wait(delay);
            }
            if (advance == null) yield break;
            display(true);
            do { yield return null; } while (IsPaused || !advance());
        }

        internal static IEnumerator PlaySubtitle(string line, float duration, Action<string> display)
        {
            var entry = ParseNamed(line);
            string prefix = string.IsNullOrEmpty(entry.speakerName) ? "" : entry.speakerName + ": ";
            var pages = Pages(entry.text);
            float total = TotalSeconds(pages);
            foreach (string page in pages)
            {
                display(prefix + page);
                yield return Wait(Mathf.Max(duration, total) * Seconds(page) / total);
            }
        }

        internal static string[] Pages(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return new[] { "" };
            var pages = new List<string>();
            var parts = new List<string>();
            string page = "";
            int sentences = 0;
            // Match delimiters separately so punctuation and closing quotes stay with the sentence.
            int start = 0;
            foreach (Match delimiter in SentenceEnd.Matches(text))
            {
                Collect(text.Substring(start, delimiter.Index + delimiter.Length - start));
                start = delimiter.Index + delimiter.Length;
            }
            Collect(text.Substring(start));
            int pageLimit = MaxSentences;
            for (int i = 0; i < parts.Count; i++)
            {
                if (sentences == 0) pageLimit = parts.Count - i == 4 ? 2 : MaxSentences;
                AddSentence(parts[i]);
            }
            if (page.Length > 0) pages.Add(page);
            return pages.Count == 0 ? new[] { "" } : pages.ToArray();

            void Collect(string sentence)
            {
                sentence = sentence.Trim();
                if (sentence.Length > 0) parts.Add(sentence);
            }

            void AddSentence(string sentence)
            {
                if (sentence.Length == 0) return;
                while (sentence.Length > MaxPageLength)
                {
                    Flush();
                    int split = sentence.LastIndexOf(' ', MaxPageLength);
                    if (split < 1) break;
                    pages.Add(sentence.Substring(0, split));
                    sentence = sentence.Substring(split + 1).TrimStart();
                }
                if (page.Length > 0 && page.Length + 1 + sentence.Length > MaxPageLength)
                    Flush();
                page = page.Length == 0 ? sentence : page + " " + sentence;
                if (++sentences >= pageLimit) Flush();
            }

            void Flush()
            {
                if (page.Length > 0) pages.Add(page);
                page = "";
                sentences = 0;
            }
        }

        internal static DialogueLine[] Paginate(DialogueLine[] lines)
        {
            var result = new List<DialogueLine>();
            foreach (var line in lines)
            {
                if (line == null) continue;
                var pages = Pages(line.text);
                if (pages.Length == 1) { result.Add(line); continue; }
                for (int i = 0; i < pages.Length; i++)
                    result.Add(new DialogueLine
                    {
                        speakerName = line.speakerName,
                        text = pages[i],
                        voiceClip = i == 0 ? line.voiceClip : null,
                        ContinuesPreviousLine = i > 0
                    });
            }
            return result.ToArray();
        }

        internal static DialogueLine ParseNamed(string line)
        {
            line ??= "";
            int colon = line.IndexOf(':');
            return colon > 0 && colon <= 32
                ? new DialogueLine { speakerName = line[..colon], text = line[(colon + 1)..].TrimStart() }
                : new DialogueLine { text = line };
        }

        internal static float TotalSeconds(string[] pages)
        {
            float total = 0f;
            foreach (string page in pages) total += Seconds(page);
            return total;
        }

        internal static string TimedPage(string[] pages, float totalSeconds, float progress)
        {
            if (pages.Length == 1) return pages[0];
            float remaining = Mathf.Clamp01(progress) * totalSeconds;
            foreach (string page in pages)
            {
                remaining -= Seconds(page);
                if (remaining < 0f) return page;
            }
            return pages[^1];
        }
    }
}
