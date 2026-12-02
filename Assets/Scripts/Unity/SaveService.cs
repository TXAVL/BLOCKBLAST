using BlockBlast.Core;
using UnityEngine;

namespace BlockBlast.Unity
{
    public static class SaveService
    {
        private const string HighScoreKey = "BlockBlast_HighScore";
        private const string UnlockedLevelKey = "BlockBlast_UnlockedLevel";
        private const string CoinsKey = "BlockBlast_Coins";
        private const string RerollKey = "BlockBlast_Item_Reroll";
        private const string BombKey = "BlockBlast_Item_Bomb";
        private const string LaserKey = "BlockBlast_Item_Laser";
        private const string StarterGrantedKey = "BlockBlast_StarterGranted_v1";

        public const int StarterCoins = 100;
        public const int StarterItemCount = 1;

        public const int RerollPrice = 80;
        public const int BombPrice = 150;
        public const int LaserPrice = 200;
        public const int WatchAdCoinsReward = 150;

        public static void EnsureStarterInventory()
        {
            if (PlayerPrefs.GetInt(StarterGrantedKey, 0) == 1)
            {
                return;
            }

            PlayerPrefs.SetInt(StarterGrantedKey, 1);
            PlayerPrefs.SetInt(CoinsKey, StarterCoins);
            PlayerPrefs.SetInt(RerollKey, StarterItemCount);
            PlayerPrefs.SetInt(BombKey, StarterItemCount);
            PlayerPrefs.SetInt(LaserKey, StarterItemCount);
            PlayerPrefs.Save();
        }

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

        public static int GetCoins()
        {
            EnsureStarterInventory();
            return Mathf.Max(0, PlayerPrefs.GetInt(CoinsKey, StarterCoins));
        }

        public static void AddCoins(int amount)
        {
            if (amount <= 0) return;
            int updated = GetCoins() + amount;
            PlayerPrefs.SetInt(CoinsKey, updated);
            PlayerPrefs.Save();
        }

        public static bool TrySpendCoins(int amount)
        {
            int current = GetCoins();
            if (amount <= 0 || current < amount)
            {
                return false;
            }

            PlayerPrefs.SetInt(CoinsKey, current - amount);
            PlayerPrefs.Save();
            return true;
        }

        public static int GetPowerUpCount(PowerUpType type)
        {
            EnsureStarterInventory();
            return Mathf.Max(0, PlayerPrefs.GetInt(GetItemKey(type), 0));
        }

        public static void AddPowerUp(PowerUpType type, int amount = 1)
        {
            if (amount <= 0) return;
            string key = GetItemKey(type);
            PlayerPrefs.SetInt(key, GetPowerUpCount(type) + amount);
            PlayerPrefs.Save();
        }

        public static bool TryConsumePowerUp(PowerUpType type)
        {
            int count = GetPowerUpCount(type);
            if (count <= 0)
            {
                return false;
            }

            PlayerPrefs.SetInt(GetItemKey(type), count - 1);
            PlayerPrefs.Save();
            return true;
        }

        public static int GetPowerUpPrice(PowerUpType type)
        {
            switch (type)
            {
                case PowerUpType.Reroll: return RerollPrice;
                case PowerUpType.Bomb: return BombPrice;
                case PowerUpType.Laser: return LaserPrice;
                default: return 100;
            }
        }

        public static void ResetProgress()
        {
            PlayerPrefs.SetInt(HighScoreKey, 0);
            PlayerPrefs.SetInt(UnlockedLevelKey, 1);
            PlayerPrefs.SetInt(CoinsKey, StarterCoins);
            PlayerPrefs.SetInt(RerollKey, StarterItemCount);
            PlayerPrefs.SetInt(BombKey, StarterItemCount);
            PlayerPrefs.SetInt(LaserKey, StarterItemCount);
            PlayerPrefs.Save();
        }

        private static string GetItemKey(PowerUpType type)
        {
            switch (type)
            {
                case PowerUpType.Reroll: return RerollKey;
                case PowerUpType.Bomb: return BombKey;
                case PowerUpType.Laser: return LaserKey;
                default: return RerollKey;
            }
        }
    }
}
