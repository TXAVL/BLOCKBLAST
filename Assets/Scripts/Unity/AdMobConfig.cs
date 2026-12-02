namespace BlockBlast.Unity
{
    public static class AdMobConfig
    {
        // GIU TRUE khi game chua len CH Play / dang test tren may ca nhan
        // de tranh AdMob khoa tai khoan vi Invalid Traffic.
        // Khi sap phat hanh CH Play: dien ID that ben duoi, doi UseTestAds = false,
        // roi bam menu Unity: BlockBlast -> AdMob -> 2. Sync AdMob Define & Manifest App ID.
        public const bool UseTestAds = true;

        // Google Official Android Test IDs (luon an toan 100%)
        public const string TestAndroidAppId = "ca-app-pub-3940256099942544~3347511713";
        public const string TestBannerId = "ca-app-pub-3940256099942544/6300978111";
        public const string TestInterstitialId = "ca-app-pub-3940256099942544/1033173712";
        public const string TestRewardedId = "ca-app-pub-3940256099942544/5224354917";

        // Thay bang ID that tu tai khoan AdMob cua ban khi len CH Play
        public const string ProductionAndroidAppId = "ca-app-pub-XXXXXXXXXXXXXXXX~YYYYYYYYYY";
        public const string ProductionBannerId = "ca-app-pub-XXXXXXXXXXXXXXXX/1111111111";
        public const string ProductionInterstitialId = "ca-app-pub-XXXXXXXXXXXXXXXX/2222222222";
        public const string ProductionRewardedId = "ca-app-pub-XXXXXXXXXXXXXXXX/3333354917";

        // Tan suat hien Interstitial de giu trai nghiem muot
        public const int InterstitialEveryNRounds = 2;
        public const float InterstitialCooldownSeconds = 60f;

        public static string ActiveAndroidAppId => UseTestAds ? TestAndroidAppId : ProductionAndroidAppId;
        public static string ActiveBannerId => UseTestAds ? TestBannerId : ProductionBannerId;
        public static string ActiveInterstitialId => UseTestAds ? TestInterstitialId : ProductionInterstitialId;
        public static string ActiveRewardedId => UseTestAds ? TestRewardedId : ProductionRewardedId;
    }
}
