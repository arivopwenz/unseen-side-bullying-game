using System;
using System.IO;
using UnityEngine;
using BullyingGame.Quest;

namespace BullyingGame.LevelOne
{
    [Serializable]
    public class LevelOneSaveData
    {
        public int version = 1;
        public int step;
        public bool bottleFound, lunchFound, bottleTaken, lunchTaken, returned, permission, sikka;
        public string[] inspected = new string[0];
        public string[] journal = new string[0];
        public QuestProgressRecord[] quests;
        public Vector3 position;
        public bool hasPosition;
        public bool actionCardShown, wordCardShown, hasBimaPosition;
        public bool recessSeen;
        public bool bimaPackedLunch;
        public int corridorInterviews;
        public bool waitingForInterviews, gardenRoute;
        public bool comfortShown, chaseIntroShown, safeZoneReached;
        public bool hasCheckpointPosition;
        public Vector3 checkpointPosition;
        public Vector3 bimaPosition;
        public bool hasLibraryCheckpoint;
        public int libraryWaypoint, libraryInspectedMask, libraryGlassesIndex;
        // One-based hiding slot. Zero means the library hasn't been set up in this save.
        public int libraryHideSlot, librarySuspicion, libraryStops, libraryReply;
        public bool libraryOpeningSeen, librarySeatIntroPending;
        public bool librarySearchStarted, libraryEncounterSeen, libraryPermission, libraryHolding, libraryDone;
        public int libraryReturnWaypoint;
        public bool libraryStudyFinished, libraryClassArrived, libraryChapterComplete;
        public bool libraryMemetEndAnchored, hasLibraryMemetAnchor;
        public Vector3 libraryMemetAnchorPosition;
        public Vector3? libraryMemetAnchor => hasLibraryMemetAnchor ? libraryMemetAnchorPosition : (Vector3?)null;
        public Quaternion libraryRaditRotation, libraryMemetRotation;
        public Vector3 libraryMemetPosition;
        public string[] wordSlots = new string[0];
        public string[] wordOrder = new string[0];
        public int[] puzzleFailures = new int[3];
        public string[] externalCompleted = new string[0];
        public string pendingCutscene = "";
    }
    public static class LevelOneCheckpoint
    {
        // Separate schema: never overwrite the user's older five-chapter campaign save.
        public static bool UseDayTwo { get; set; }
        public static string PathName => DefaultPath(UseDayTwo);
        static string DefaultPath(bool dayTwo) => System.IO.Path.Combine(Application.persistentDataPath,
            dayTwo ? "unseen-level01-day-two.json" : "unseen-level01-cards-v1.json");
        public static string OverridePath { get; set; }
        static string ResolvePath(bool dayTwo, bool libraryTrial = false)
        {
#if UNITY_EDITOR
            string test = UnityEditor.SessionState.GetString("LevelOnePRD.TestSave", "");
            // Keep both chapters independent during an end-to-end Play Mode test too.
            if (!string.IsNullOrEmpty(test)) return libraryTrial ? test + ".library.json" : test;
#endif
            if (!string.IsNullOrEmpty(OverridePath)) return OverridePath;
            return libraryTrial ? System.IO.Path.Combine(Application.persistentDataPath, "unseen-level02-trial1.json") : DefaultPath(dayTwo);
        }
        public static bool IsValid(LevelOneSaveData data, int count) => IsValid(data, count, UseDayTwo);
        static bool IsValid(LevelOneSaveData data, int count, bool dayTwo) =>
            data != null && data.version == (dayTwo ? 4 : 1) &&
            data.step >= 0 && data.step <= count && data.journal != null && data.inspected != null &&
            data.puzzleFailures != null && data.puzzleFailures.Length == 3 &&
            (!data.returned || (data.bottleTaken && (dayTwo || data.lunchTaken)));
        public static LevelOneSaveData Load(int count) => Load(count, UseDayTwo);
        public static LevelOneSaveData LoadLibraryTrial(int count)
        {
            var path = ResolvePath(true, true);
            if (File.Exists(path) || File.Exists(path + ".bak")) return Load(count, true, true);
            var legacy = Load(count, true);
            return legacy.hasLibraryCheckpoint ? legacy : NewLibraryProgress();
        }
        static LevelOneSaveData Load(int count, bool dayTwo, bool libraryTrial = false)
        {
            string primary = ResolvePath(dayTwo, libraryTrial);
            foreach (string path in new[] { primary, primary + ".bak" })
            {
                try
                {
                    if (!File.Exists(path)) continue;
                    var data = JsonUtility.FromJson<LevelOneSaveData>(File.ReadAllText(path));
                    if (IsValid(data, count, dayTwo)) return data;
                }
                catch (Exception e) { Debug.LogWarning("Level01 checkpoint: " + e.Message); }
            }
            return NewProgress(dayTwo);
        }
        public static LevelOneSaveData NewProgress() => NewProgress(UseDayTwo);
        static LevelOneSaveData NewProgress(bool dayTwo) => new LevelOneSaveData { version = dayTwo ? 4 : 1 };
        internal static LevelOneSaveData NewLibraryProgress() => NewProgress(true);
        public static bool HasDayTwoProgress => Load(int.MaxValue, true).step > 0;
        internal static bool CanResumeDayTwo()
        {
            var progress = Load(int.MaxValue, true);
            return progress.step > 0 || progress.recessSeen || progress.bimaPackedLunch;
        }
        public static bool ResetDayTwo() => Write(NewProgress(true), true);
        public static bool Write(LevelOneSaveData data) => Write(data, UseDayTwo);
        public static bool WriteLibraryTrial(LevelOneSaveData data) => Write(data, true, true);
        static bool Write(LevelOneSaveData data, bool dayTwo, bool libraryTrial = false)
        {
            string path = ResolvePath(dayTwo, libraryTrial);
            try
            {
                Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
                string json = JsonUtility.ToJson(data, true);
                File.WriteAllText(path + ".tmp", json);
                if (!IsValid(JsonUtility.FromJson<LevelOneSaveData>(File.ReadAllText(path + ".tmp")), int.MaxValue, dayTwo)) return false;
                if (File.Exists(path)) File.Replace(path + ".tmp", path, path + ".bak");
                else File.Move(path + ".tmp", path);
                return true;
            }
            catch (Exception e) { Debug.LogWarning("Level01 save failed: " + e.Message); return false; }
        }
    }
}
