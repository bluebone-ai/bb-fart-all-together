using UnityEngine;

namespace FartTogether
{
    public static class LocalGame
    {
        public const int LevelCount = 10;
        public static int Level { get; set; } = 1;
        public static int Crew { get; set; } = 1;
        public static bool Robots { get; set; }

        public static int Coins => PlayerPrefs.GetInt("Coins", 250);
        public static event System.Action CoinsChanged;

        public static void AddCoins(int amount)
        {
            PlayerPrefs.SetInt("Coins", Mathf.Max(0, Coins + amount));
            PlayerPrefs.Save();
            CoinsChanged?.Invoke();
        }

        public static bool TrySpend(int amount)
        {
            if (Coins < amount)
                return false;
            AddCoins(-amount);
            return true;
        }

        public static string PlayerName
        {
            get => PlayerPrefs.GetString("PlayerName", "Player");
            set { PlayerPrefs.SetString("PlayerName", string.IsNullOrWhiteSpace(value) ? "Player" : value.Trim()); PlayerPrefs.Save(); }
        }

        public static int AvatarIndex
        {
            get => PlayerPrefs.GetInt("AvatarIndex", 0);
            set { PlayerPrefs.SetInt("AvatarIndex", value); PlayerPrefs.Save(); }
        }
        public static int Unlocked => PlayerPrefs.GetInt("Unlocked", 1);
        public static int Stars(int level) => PlayerPrefs.GetInt("Stars" + level, 0);

        public static void Complete(int stars, int coins)
        {
            PlayerPrefs.SetInt("Stars" + Level, Mathf.Max(Stars(Level), stars));
            PlayerPrefs.SetInt("Unlocked", Mathf.Max(Unlocked, Mathf.Min(LevelCount, Level + 1)));
            PlayerPrefs.Save();
            AddCoins(coins);
        }
    }
}
