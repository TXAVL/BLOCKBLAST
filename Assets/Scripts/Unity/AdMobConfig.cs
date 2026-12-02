using System;
using UnityEngine;

namespace BlockBlast.Unity
{
    [Serializable]
    public sealed class AdMobSettingsData
    {
        public bool useTestAds = true;
        public string productionAndroidAppId = "ca-app-pub-XXXXXXXXXXXXXXXX~YYYYYYYYYY";
        public string productionBannerId = "ca-app-pub-XXXXXXXXXXXXXXXX/1111111111";
        public string productionInterstitialId = "ca-app-pub-XXXXXXXXXXXXXXXX/2222222222";
        public string productionRewardedId = "ca-app-pub-XXXXXXXXXXXXXXXX/3333333333";
        public int interstitialEveryNRounds = 2;
        public float interstitialCooldownSeconds = 60f;
    }

    public static class AdMobConfig
    {
        public const string ResourcesPath = "AdMobSettings";

        // Google Official Android Test IDs (an toan 100% truoc khi len CH Play)
        public const string TestAndroidAppId = "ca-app-pub-3940256099942544~3347511713";
        public const string TestBannerId = "ca-app-pub-3940256099942544/6300978111";
        public const string TestInterstitialId = "ca-app-pub-3940256099942544/1033173712";
        public const string TestRewardedId = "ca-app-pub-3940256099942544/5224354917";

        private static AdMobSettingsData _cached;

        public static AdMobSettingsData Current
        {
            get
            {
                if (_cached == null)
                {
                    Reload();
                }

                return _cached;
            }
        }

        public static void Reload()
        {
            TextAsset asset = Resources.Load<TextAsset>(ResourcesPath);
            if (asset != null && !string.IsNullOrWhiteSpace(asset.text))
            {
                try
                {
                    _cached = JsonUtility.FromJson<AdMobSettingsData>(asset.text);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("[AdMob] Failed to parse AdMobSettings.json: " + ex.Message);
                    _cached = new AdMobSettingsData();
                }
            }
            else
            {
                _cached = new AdMobSettingsData();
            }
        }

        public static bool UseTestAds => Current.useTestAds;
        public static int InterstitialEveryNRounds => Mathf.Max(1, Current.interstitialEveryNRounds);
        public static float InterstitialCooldownSeconds => Mathf.Max(0f, Current.interstitialCooldownSeconds);

        public static string ActiveAndroidAppId => UseTestAds ? TestAndroidAppId : Current.productionAndroidAppId;
        public static string ActiveBannerId => UseTestAds ? TestBannerId : Current.productionBannerId;
        public static string ActiveInterstitialId => UseTestAds ? TestInterstitialId : Current.productionInterstitialId;
        public static string ActiveRewardedId => UseTestAds ? TestRewardedId : Current.productionRewardedId;
    }
}
