using System;
using UnityEngine;

namespace BullyingGame.LevelOne
{
    [Serializable]
    public class WordCardPhrase
    {
        public string id;
        public string text;
    }

    [Serializable]
    public class WordCardSlotGroup
    {
        public string correctId;
        public string label;
        public string[] optionIds;
    }

    [CreateAssetMenu(menuName = "Game/Level One/Word Card")]
    public class WordCardData : ScriptableObject
    {
        [Header("Intent and ordered phrase IDs")]
        [SerializeField] private string puzzleId, title;
        [SerializeField, TextArea] private string context, hint, feedback, response;
        [SerializeField] private WordCardPhrase[] phrases;
        [SerializeField] private string[] answer;

        [Header("QuestKata 3x3 Settings (Optional — backward compatible)")]
        [SerializeField, Min(5f)] private float timeLimitSeconds = 75f;
        [SerializeField, Min(1)] private int maxAttempts = 3;
        [Tooltip("Setelah berapa kali salah contoh jawaban mulai muncul? Isi 0 untuk mematikannya.")]
        [SerializeField, Min(0)] private int showExampleAfter = 1;
        [SerializeField] private WordCardSlotGroup[] slotGroups;

        public string Id => puzzleId;
        public string Title => title;
        public string Context => context;
        public string Hint => hint;
        public string Feedback => feedback;
        public string Response => response;
        public WordCardPhrase[] Phrases => phrases;
        public string[] Answer => answer;
        public float TimeLimitSeconds => timeLimitSeconds > 0f ? timeLimitSeconds : 75f;
        public int MaxAttempts => maxAttempts > 0 ? maxAttempts : 3;
        public bool ShowExample(int mistakes) => showExampleAfter > 0 && mistakes >= showExampleAfter;
        public string Correction(int index, int mistakes)
        {
            if (ShowExample(mistakes)) return $"Kotak {index + 1} bisa diisi “{TextFor(answer[index])}”";
            return $"Cek lagi kotak {index + 1}. {hint}";
        }
        public WordCardSlotGroup[] SlotGroups => slotGroups;
        public bool IsCorrect(System.Collections.Generic.IList<string> ids)
        {
            if (ids == null || answer == null || ids.Count != answer.Length) return false;
            for (int i = 0; i < answer.Length; i++) if (ids[i] != answer[i]) return false;
            return true;
        }
        public string TextFor(string id) => Array.Find(phrases, p => p.id == id)?.text ?? "";
    }
}
