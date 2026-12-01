using UnityEngine;

namespace ApexMoto
{
    /// <summary>
    /// Handles persistent player progression via PlayerPrefs: coins, unlocked bikes,
    /// per-bike upgrade tiers, best stunt/delivery scores, and tilt control toggle.
    /// </summary>
    public static class SaveManager
    {
        private const string KeyCoins = "ApexMoto_Coins";
        private const string KeySelectedBike = "ApexMoto_SelectedBike";
        private const string KeyBestStunt = "ApexMoto_BestStuntScore";
        private const string KeyBestDelivery = "ApexMoto_BestDelivery";
        private const string KeyTiltControl = "ApexMoto_TiltEnabled";
        private const string KeyBikeUnlockPrefix = "ApexMoto_BikeUnlock_";
        private const string KeyBikeUpgradePrefix = "ApexMoto_BikeUpgrade_";

        public static int GetCoins() => PlayerPrefs.GetInt(KeyCoins, 500);

        public static void SetCoins(int amount)
        {
            PlayerPrefs.SetInt(KeyCoins, Mathf.Max(0, amount));
            PlayerPrefs.Save();
        }

        public static void AddCoins(int delta) => SetCoins(GetCoins() + delta);

        public static bool SpendCoins(int cost)
        {
            int current = GetCoins();
            if (current < cost) return false;
            SetCoins(current - cost);
            return true;
        }

        public static int GetSelectedBike() => PlayerPrefs.GetInt(KeySelectedBike, 0);

        public static void SetSelectedBike(int index)
        {
            PlayerPrefs.SetInt(KeySelectedBike, Mathf.Clamp(index, 0, 2));
            PlayerPrefs.Save();
        }

        public static bool IsBikeUnlocked(int bikeIndex)
        {
            if (bikeIndex == 0) return true; // Starter bike always unlocked
            return PlayerPrefs.GetInt(KeyBikeUnlockPrefix + bikeIndex, 0) == 1;
        }

        public static void UnlockBike(int bikeIndex)
        {
            PlayerPrefs.SetInt(KeyBikeUnlockPrefix + bikeIndex, 1);
            PlayerPrefs.Save();
        }

        public static int GetUpgradeLevel(int bikeIndex) => PlayerPrefs.GetInt(KeyBikeUpgradePrefix + bikeIndex, 0);

        public static void IncrementUpgradeLevel(int bikeIndex)
        {
            int next = Mathf.Min(5, GetUpgradeLevel(bikeIndex) + 1);
            PlayerPrefs.SetInt(KeyBikeUpgradePrefix + bikeIndex, next);
            PlayerPrefs.Save();
        }

        public static int GetBestStuntScore() => PlayerPrefs.GetInt(KeyBestStunt, 0);

        public static void TryUpdateBestStuntScore(int score)
        {
            if (score > GetBestStuntScore())
            {
                PlayerPrefs.SetInt(KeyBestStunt, score);
                PlayerPrefs.Save();
            }
        }

        public static int GetBestDeliveries() => PlayerPrefs.GetInt(KeyBestDelivery, 0);

        public static void TryUpdateBestDeliveries(int count)
        {
            if (count > GetBestDeliveries())
            {
                PlayerPrefs.SetInt(KeyBestDelivery, count);
                PlayerPrefs.Save();
            }
        }

        public static bool IsTiltEnabled() => PlayerPrefs.GetInt(KeyTiltControl, 0) == 1;

        public static void SetTiltEnabled(bool enabled)
        {
            PlayerPrefs.SetInt(KeyTiltControl, enabled ? 1 : 0);
            PlayerPrefs.Save();
        }
    }
}