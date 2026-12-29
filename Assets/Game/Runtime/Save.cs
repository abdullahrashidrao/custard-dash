using System;
using UnityEngine;

namespace WobbleRun
{
    [Serializable]
    public class SaveData
    {
        public int version = 1;
        public int cherries;
        public int bestScore;
        public int bestMetres;                  // old single best, from before levels (kept so old saves still read)
        public int[] levelBestScore;            // one best for each level: Easy, Medium, Hard
        public int[] levelBestMetres;
        public int dailyDate;
        public int dailyBest;
        public int unlockedMask = 1; // chicken is free
        public int chosen;
        public int difficulty; // 0 Easy (the start for new players), 1 Medium, 2 Hard
        public bool music = true;
        public bool sounds = true;
        public bool buzz = true;
        public bool lessMotion;
        public bool tutorialDone;
        public int statsDate;
        public int runsToday;
        public int longestRun;
        public int[] missionSlots = { 0, 1, 2 }; // mission numbers now open
        public int nextMission = 3;
        public int missionsDone;
        public long xp; // all score ever, for the chef level
        public int stickerMask; // one bit for each sticker in the book

        public bool IsUnlocked(int id) => (unlockedMask & (1 << id)) != 0;
    }

    /// <summary>Saves on the phone only (PlayerPrefs), with one backup copy. A damaged save starts fresh.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // filled again in GameRoot.Awake
    public static class Save
    {
        const string Key = "wobble_save";
        const string BackupKey = "wobble_save_backup";
        public static SaveData data = new SaveData();

        public static void Load()
        {
            data = TryParse(PlayerPrefs.GetString(Key, "")) ?? TryParse(PlayerPrefs.GetString(BackupKey, "")) ?? new SaveData();
            if (data.unlockedMask == 0) data.unlockedMask = 1;
            if (data.cherries < 0) data.cherries = 0;
            if (data.chosen < 0 || data.chosen > 4 || !data.IsUnlocked(data.chosen)) data.chosen = 0;
            if (data.missionSlots == null || data.missionSlots.Length != 3) { data.missionSlots = new[] { 0, 1, 2 }; data.nextMission = 3; }
            if (data.nextMission < 3) data.nextMission = 3;
            if (data.xp < 0) data.xp = 0;
            if (data.levelBestScore == null || data.levelBestScore.Length != 3 || data.levelBestMetres == null || data.levelBestMetres.Length != 3)
            {
                // Saves from before levels: that best was played on Medium.
                data.levelBestScore = new int[3];
                data.levelBestMetres = new int[3];
                data.levelBestScore[1] = data.bestScore;
                data.levelBestMetres[1] = data.bestMetres;
            }
            if (data.difficulty < 0 || data.difficulty > 2) data.difficulty = 0;
        }

        public static SaveData TryParse(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            try
            {
                var d = JsonUtility.FromJson<SaveData>(json);
                return d != null && d.version >= 1 ? d : null;
            }
            catch { return null; }
        }

        public static void Write()
        {
            string old = PlayerPrefs.GetString(Key, "");
            if (TryParse(old) != null) PlayerPrefs.SetString(BackupKey, old);
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }

        /// <summary>Spends cherries. Never goes below zero.</summary>
        public static bool Spend(int amount)
        {
            if (amount < 0 || data.cherries < amount) return false;
            data.cherries -= amount;
            return true;
        }

        public static int Today()
        {
            var d = DateTime.UtcNow;
            return d.Year * 10000 + d.Month * 100 + d.Day;
        }
    }
}
