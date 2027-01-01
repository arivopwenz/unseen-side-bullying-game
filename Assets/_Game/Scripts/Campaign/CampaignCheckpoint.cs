using System;
using System.IO;
using System.Linq;
using UnityEngine;
using BullyingGame.LevelOne;

namespace BullyingGame.Campaign
{
    [Serializable]
    public class CampaignChapterProgress
    {
        public int chapter;
        public int step, question, failures;
        public string stepId = "";
        public int librarySitesMask;
        public int glassesSite = -1;
        public bool hasPosition, actionPresented;
        public Vector3 position;
        public string[] selectedOrder = Array.Empty<string>();
        public string[] orderBank = Array.Empty<string>();
        public LevelOneSaveData wordProgress = new LevelOneSaveData();
    }

    [Serializable]
    public class CampaignProgress
    {
        public int schemaVersion = 1;
        public string campaignId = "UNSEEN_SIDE";
        public int activeChapter = 1, unlockedChapter = 1;
        public bool complete;
        // The next chapter was unlocked, but its playable opening has not been entered yet.
        public bool libraryOpeningPending;
        // Last Prologue part reached. Empty means there is nothing to resume.
        public string prologuePart = "";
        public string exhibitChoice = "UNSET", reportChoice = "UNSET";
        public string[] completedStepIds = Array.Empty<string>();
        public string[] journal = Array.Empty<string>();
        public CampaignChapterProgress[] chapters = Array.Empty<CampaignChapterProgress>();
    }

    public static class CampaignCheckpoint
    {
        public static string LastError { get; private set; }
        static bool blocked;
        public static string PathName
        {
            get
            {
#if UNITY_EDITOR
                var fixture = UnityEditor.SessionState.GetString("CampaignPRD.TestSave", "");
                if (!string.IsNullOrEmpty(fixture)) return fixture;
#endif
                return Path.Combine(Application.persistentDataPath, "unseen-campaign-final-v1.json");
            }
        }
        public static bool Valid(CampaignProgress data) => data != null && data.schemaVersion == 1 &&
            data.campaignId == "UNSEEN_SIDE" && data.activeChapter >= 1 && data.activeChapter <= 5 &&
            data.unlockedChapter >= data.activeChapter && data.unlockedChapter <= 5 &&
            data.chapters != null && data.chapters.All(p => p != null && p.chapter >= 2 && p.chapter <= 5 &&
                p.step >= 0 && p.wordProgress != null && p.selectedOrder != null && p.orderBank != null) &&
            data.chapters.Select(p => p.chapter).Distinct().Count() == data.chapters.Length &&
            data.completedStepIds != null && data.journal != null;

        public static CampaignProgress Load()
        {
            LastError = null;
            blocked = false;
            bool found = false;
            foreach (string path in new[] { PathName, PathName + ".bak" })
            {
                if (!File.Exists(path)) continue;
                found = true;
                try
                {
                    var data = JsonUtility.FromJson<CampaignProgress>(File.ReadAllText(path));
                    if (Valid(data)) { LastError = null; return data; }
                }
                catch (Exception e) when (e is IOException || e is ArgumentException || e is UnauthorizedAccessException)
                { LastError = e.Message; }
            }
            if (found)
            {
                blocked = true;
                LastError = "Checkpoint kampanye gagal dibaca. Pulihkan backup atau mulai cerita baru.";
            }
            return new CampaignProgress();
        }

        public static CampaignChapterProgress Chapter(CampaignProgress data, int chapter)
        {
            var result = data.chapters.FirstOrDefault(p => p.chapter == chapter);
            if (result != null) return result;
            result = new CampaignChapterProgress { chapter = chapter };
            data.chapters = data.chapters.Concat(new[] { result }).ToArray();
            return result;
        }

        public static bool Write(CampaignProgress data, bool reset = false)
        {
            if (!reset && blocked) return false;
            try
            {
                if (!Valid(data)) throw new ArgumentException("State kampanye tidak valid.");
                Directory.CreateDirectory(Path.GetDirectoryName(PathName));
                string temporary = PathName + ".tmp";
                File.WriteAllText(temporary, JsonUtility.ToJson(data, true));
                if (!Valid(JsonUtility.FromJson<CampaignProgress>(File.ReadAllText(temporary))))
                    throw new IOException("Verifikasi checkpoint gagal.");
                if (File.Exists(PathName)) File.Replace(temporary, PathName, PathName + ".bak");
                else File.Move(temporary, PathName);
                LastError = null;
                blocked = false;
                return true;
            }
            catch (Exception e) when (e is IOException || e is ArgumentException || e is UnauthorizedAccessException)
            { LastError = e.Message; return false; }
        }

        public static bool Reset() => Write(new CampaignProgress(), true);
        public static void AddJournal(CampaignProgress data, string text)
        {
            if (!string.IsNullOrWhiteSpace(text) && !data.journal.Contains(text))
                data.journal = data.journal.Concat(new[] { text }).ToArray();
        }
        const string ChapterTwoReport = "Radit • Aji melapor kepada Bu Ratna tentang kacamata Radit dan paksaan mengerjakan tugas.";

        internal const string ChapterThreePartOne = "L03/part1";
        internal const string ChapterFourReported = "L04/reported";
        internal const string ChapterFourOffice = "L04/office";
        internal const string ChapterFourConversation = "L04/conversation";

        // The active story can move back on replay. Unlocks must never move back with it.
        internal static void BeginChapter(CampaignProgress data, int chapter)
        {
            data.activeChapter = chapter;
            data.unlockedChapter = Mathf.Max(chapter, data.unlockedChapter);
            data.libraryOpeningPending = false;
            data.chapters = data.chapters.Where(p => p.chapter != chapter).ToArray();
            string prefix = $"L{chapter:00}";
            data.completedStepIds = data.completedStepIds.Where(id => id == null ||
                (!id.StartsWith(prefix + "/", StringComparison.Ordinal) &&
                 !id.StartsWith(prefix + "-", StringComparison.Ordinal))).ToArray();
            if (chapter == 2)
                data.journal = data.journal.Where(entry => entry != ChapterTwoReport).ToArray();
            if (chapter == 5)
            {
                data.complete = false;
                data.exhibitChoice = "UNSET";
            }
        }

        internal static bool BeginChapter(int chapter)
        {
            var data = Load();
            if (LastError != null) return false;
            BeginChapter(data, chapter);
            return Write(data);
        }

        internal static bool SetProloguePart(string part)
        {
            var data = Load();
            if (LastError != null) return false;
            if ((data.prologuePart ?? "") == part) return true;
            data.prologuePart = part;
            if (Write(data)) return true;
            Debug.LogWarning(LastError);
            return false;
        }

        internal static bool ReportedInChapterFour()
        {
            var data = Load();
            return LastError == null && data.activeChapter == 4 && data.completedStepIds.Contains(ChapterFourReported);
        }

        internal static void MarkRoomEntry(string marker)
        {
            var data = Load();
            if (LastError != null || data.activeChapter != 4 || data.completedStepIds.Contains(marker)) return;
            data.completedStepIds = data.completedStepIds.Append(marker).ToArray();
            if (!Write(data)) Debug.LogWarning(LastError);
        }

        internal static bool AcceptChapterThreePartOne()
        {
            var data = Load();
            if (LastError != null) return false;
            if (data.activeChapter > 3) return true;
            data.activeChapter = 3;
            data.unlockedChapter = Mathf.Max(3, data.unlockedChapter);
            data.completedStepIds = data.completedStepIds.Union(new[] { ChapterThreePartOne }).ToArray();
            return Write(data);
        }

        internal static bool AcceptChapterFour()
        {
            var data = Load();
            if (LastError != null) return false;
            BeginChapter(data, 5);
            return Write(data);
        }

        internal static bool CompleteStory(string reflection)
        {
            var data = Load();
            if (LastError != null) return false;
            data.activeChapter = data.unlockedChapter = 5;
            data.complete = true;
            AddJournal(data, reflection);
            return Write(data);
        }

        internal static bool AcceptChapterThree()
        {
            var data = Load();
            if (LastError != null) return false;
            BeginChapter(data, 4);
            return Write(data);
        }

        internal static bool AcceptChapterTwo()
        {
            var data = Load();
            if (LastError != null) return false;
            BeginChapter(data, 3);
            data.completedStepIds = data.completedStepIds.Union(new[] { "L02/report" }).ToArray();
            AddJournal(data, ChapterTwoReport);
            return Write(data);
        }

        public static bool AcceptChapterOne()
        {
            var data = Load();
            if (LastError != null) return false;
            BeginChapter(data, 2);
            data.libraryOpeningPending = true;
            if (!data.completedStepIds.Contains("L01/report"))
                data.completedStepIds = data.completedStepIds.Concat(new[] { "L01/report" }).ToArray();
            AddJournal(data, "Bima • Observasi Aji: barang diambil di kantin. Botol dan bekal sudah dikembalikan.");
            return Write(data);
        }
    }
}
