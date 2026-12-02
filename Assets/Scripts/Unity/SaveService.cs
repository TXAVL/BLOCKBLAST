using UnityEngine;

namespace BlockBlast.Unity
{
    public static class SaveService
    {
        private const string HighScoreKey = "BlockBlast_HighScore";
        private const string UnlockedLevelKey = "BlockBlast_UnlockedLevel";

        public static int LoadHighScore()
        {
            return Mathf.Max(0, PlayerPrefs.GetInt(HighScoreKey, 0));
        }

        public static void SaveHighScore(int score)
        {
            int current = LoadHighScore();
            if (score > current)
            {
                PlayerPrefs.SetInt(HighScoreKey, score);
                PlayerPrefs.Save();
            }
        }

        public static int LoadUnlockedLevel(int maxLevel)
        {
            int saved = PlayerPrefs.GetInt(UnlockedLevelKey, 1);
            return Mathf.Clamp(saved, 1, Mathf.Max(1, maxLevel));
        }

        public static void SaveUnlockedLevel(int level, int maxLevel)
        {
            int clamped = Mathf.Clamp(level, 1, Mathf.Max(1, maxLevel));
            int current = LoadUnlockedLevel(maxLevel);
            if (clamped > current)
            {
                PlayerPrefs.SetInt(UnlockedLevelKey, clamped);
                PlayerPrefs.Save();
            }
        }

        public static void ResetProgress()
        {
            PlayerPrefs.SetInt(HighScoreKey, 0);
            PlayerPrefs.SetInt(UnlockedLevelKey, 1);
            PlayerPrefs.Save();
        }
    }
}
