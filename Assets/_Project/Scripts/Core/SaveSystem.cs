using UnityEngine;

namespace StackReplica
{
    /// <summary>
    /// Best score and games played, stored in PlayerPrefs. Values are cached
    /// after Load() so reading them never touches disk.
    /// </summary>
    public static class SaveSystem
    {
        const string BestKey = "stack.best";
        const string PlayedKey = "stack.played";
        const string SoundKey = "stack.sound";
        const string BestLevelKey = "stack.bestLevel";

        public static int BestScore { get; private set; }
        public static int GamesPlayed { get; private set; }
        public static bool SoundEnabled { get; private set; } = true;
        public static int BestLevel { get; private set; } = 1;

        public static void Load()
        {
            BestScore = PlayerPrefs.GetInt(BestKey, 0);
            GamesPlayed = PlayerPrefs.GetInt(PlayedKey, 0);
            SoundEnabled = PlayerPrefs.GetInt(SoundKey, 1) != 0; // default on (1)
            BestLevel = Mathf.Max(1, PlayerPrefs.GetInt(BestLevelKey, 1));
        }

        /// <summary>Saves the sound on/off choice so it survives restarting the game.</summary>
        public static void SetSoundEnabled(bool enabled)
        {
            SoundEnabled = enabled;
            PlayerPrefs.SetInt(SoundKey, enabled ? 1 : 0);
            PlayerPrefs.Save();
        }

        /// <summary>Saves the highest level reached across runs.</summary>
        public static void SubmitLevel(int level)
        {
            if (level <= BestLevel) return;
            BestLevel = level;
            PlayerPrefs.SetInt(BestLevelKey, level);
            PlayerPrefs.Save();
        }

        /// <summary>Records a finished run. Returns true if it is a new best.</summary>
        public static bool SubmitScore(int score)
        {
            GamesPlayed++;
            PlayerPrefs.SetInt(PlayedKey, GamesPlayed);

            bool isNewBest = score > BestScore;
            if (isNewBest)
            {
                BestScore = score;
                PlayerPrefs.SetInt(BestKey, score);
            }

            PlayerPrefs.Save(); // write now: on Android the app can be killed without warning
            return isNewBest;
        }
    }
}
