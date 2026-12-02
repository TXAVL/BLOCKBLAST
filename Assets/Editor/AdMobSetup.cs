#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using BlockBlast.Unity;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace BlockBlast.Editor
{
    [InitializeOnLoad]
    public static class AdMobSetup
    {
        private const string AdMobDefine = "ADMOB_SDK_INSTALLED";
        public const string SettingsFilePath = "Assets/Resources/AdMobSettings.json";
        private const string ManifestPath = "Assets/Plugins/Android/BlockBlastPermissions.androidlib/AndroidManifest.xml";
        private const string OfficialReleasesUrl = "https://github.com/googleads/googleads-mobile-unity/releases/latest";

        static AdMobSetup()
        {
            EditorApplication.delayCall += SyncAdMobDefineSilently;
        }

        [MenuItem("BlockBlast/AdMob/1. Configure AdMob IDs", false, 19)]
        public static void OpenSettingsWindow()
        {
            AdMobSettingsWindow.ShowWindow();
        }

        [MenuItem("BlockBlast/AdMob/2. Download Official Google Mobile Ads SDK", false, 20)]
        public static void OpenAdMobDownload()
        {
            Application.OpenURL(OfficialReleasesUrl);
        }

        [MenuItem("BlockBlast/AdMob/3. Sync AdMob Define & Manifest App ID", false, 21)]
        public static void SyncAllMenu()
        {
            AdMobSettingsData data = LoadSettingsFile();
            bool sdkPresent = IsGoogleMobileAdsInstalled();
            ApplyDefine(sdkPresent);

            string activeAppId = data.useTestAds ? AdMobConfig.TestAndroidAppId : data.productionAndroidAppId;
            SyncManifestAppId(activeAppId);

            Debug.Log(
                "[BlockBlast AdMob] SDK Detected: " + sdkPresent +
                " | Mode: " + (data.useTestAds ? "TEST ADS (Safe pre-Play Store)" : "PRODUCTION") +
                " | App ID: " + activeAppId);
        }

        public static AdMobSettingsData LoadSettingsFile()
        {
            if (File.Exists(SettingsFilePath))
            {
                try
                {
                    return JsonUtility.FromJson<AdMobSettingsData>(File.ReadAllText(SettingsFilePath)) ?? new AdMobSettingsData();
                }
                catch (Exception)
                {
                }
            }

            return new AdMobSettingsData();
        }

        public static void SaveSettingsAndSync(AdMobSettingsData data)
        {
            string dir = Path.GetDirectoryName(SettingsFilePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            string json = JsonUtility.ToJson(data, true);
            File.WriteAllText(SettingsFilePath, json);

            string activeAppId = data.useTestAds ? AdMobConfig.TestAndroidAppId : data.productionAndroidAppId;
            SyncManifestAppId(activeAppId);
            ApplyDefine(IsGoogleMobileAdsInstalled());
            AssetDatabase.Refresh();
            AdMobConfig.Reload();

            Debug.Log("[BlockBlast AdMob] Saved AdMobSettings.json & synced AndroidManifest App ID: " + activeAppId);
        }

        private static void SyncAdMobDefineSilently()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            ApplyDefine(IsGoogleMobileAdsInstalled());
        }

        public static bool IsGoogleMobileAdsInstalled()
        {
            return AppDomain.CurrentDomain.GetAssemblies()
                .Any(a => a.GetName().Name.StartsWith("GoogleMobileAds", StringComparison.OrdinalIgnoreCase));
        }

        private static void ApplyDefine(bool enable)
        {
            NamedBuildTarget[] targets = { NamedBuildTarget.Android, NamedBuildTarget.Standalone };
            for (int i = 0; i < targets.Length; i++)
            {
                string raw = PlayerSettings.GetScriptingDefineSymbols(targets[i]);
                var symbols = raw.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries).ToList();
                bool hasDefine = symbols.Contains(AdMobDefine);

                if (enable && !hasDefine)
                {
                    symbols.Add(AdMobDefine);
                    PlayerSettings.SetScriptingDefineSymbols(targets[i], string.Join(";", symbols));
                }
                else if (!enable && hasDefine)
                {
                    symbols.RemoveAll(s => s == AdMobDefine);
                    PlayerSettings.SetScriptingDefineSymbols(targets[i], string.Join(";", symbols));
                }
            }
        }

        private static void SyncManifestAppId(string activeAppId)
        {
            if (!File.Exists(ManifestPath))
            {
                Debug.LogWarning("[BlockBlast AdMob] Manifest not found at " + ManifestPath);
                return;
            }

            string content = File.ReadAllText(ManifestPath);
            string pattern = "(android:name=\"com\\.google\\.android\\.gms\\.ads\\.APPLICATION_ID\"\\s+android:value=\")([^\"]*)(\")";
            if (Regex.IsMatch(content, pattern))
            {
                string updated = Regex.Replace(content, pattern, "$1" + activeAppId + "$3");
                if (updated != content)
                {
                    File.WriteAllText(ManifestPath, updated);
                }
            }
        }
    }

    public sealed class AdMobSettingsWindow : EditorWindow
    {
        private AdMobSettingsData _data;

        public static void ShowWindow()
        {
            var win = GetWindow<AdMobSettingsWindow>("BlockBlast AdMob IDs");
            win.minSize = new Vector2(460f, 360f);
            win._data = AdMobSetup.LoadSettingsFile();
            win.Show();
        }

        private void OnEnable()
        {
            _data = AdMobSetup.LoadSettingsFile();
        }

        private void OnGUI()
        {
            if (_data == null) _data = AdMobSetup.LoadSettingsFile();

            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("Google AdMob Configuration", EditorStyles.boldLabel);

            bool sdkInstalled = AdMobSetup.IsGoogleMobileAdsInstalled();
            EditorGUILayout.HelpBox(
                sdkInstalled
                    ? "Google Mobile Ads SDK: INSTALLED (ADMOB_SDK_INSTALLED active)"
                    : "Google Mobile Ads SDK: NOT IMPORTED YET (Mock mode active). Use menu '2. Download Official Google Mobile Ads SDK' to import.",
                sdkInstalled ? MessageType.Info : MessageType.Warning);

            EditorGUILayout.Space(6);
            _data.useTestAds = EditorGUILayout.ToggleLeft("Use Official Google Test Ads (Keep ON before CH Play launch!)", _data.useTestAds);

            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("Production Android AdMob IDs", EditorStyles.boldLabel);
            _data.productionAndroidAppId = EditorGUILayout.TextField("Android App ID", _data.productionAndroidAppId);
            _data.productionBannerId = EditorGUILayout.TextField("Banner Unit ID", _data.productionBannerId);
            _data.productionInterstitialId = EditorGUILayout.TextField("Interstitial Unit ID", _data.productionInterstitialId);
            _data.productionRewardedId = EditorGUILayout.TextField("Rewarded Unit ID", _data.productionRewardedId);

            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("Interstitial Pacing", EditorStyles.boldLabel);
            _data.interstitialEveryNRounds = EditorGUILayout.IntSlider("Show Every N Rounds", _data.interstitialEveryNRounds, 1, 5);
            _data.interstitialCooldownSeconds = EditorGUILayout.Slider("Cooldown (seconds)", _data.interstitialCooldownSeconds, 15f, 180f);

            EditorGUILayout.Space(14);
            if (GUILayout.Button("Save & Sync AndroidManifest", GUILayout.Height(36)))
            {
                AdMobSetup.SaveSettingsAndSync(_data);
                ShowNotification(new GUIContent("Saved & Synced!"));
            }
        }
    }
}
#endif
