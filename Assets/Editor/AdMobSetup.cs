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
        private const string ManifestPath = "Assets/Plugins/Android/BlockBlastPermissions.androidlib/AndroidManifest.xml";
        private const string OfficialReleasesUrl = "https://github.com/googleads/googleads-mobile-unity/releases/latest";

        static AdMobSetup()
        {
            EditorApplication.delayCall += SyncAdMobDefineSilently;
        }

        [MenuItem("BlockBlast/AdMob/1. Download Official Google Mobile Ads SDK", false, 20)]
        public static void OpenAdMobDownload()
        {
            Application.OpenURL(OfficialReleasesUrl);
        }

        [MenuItem("BlockBlast/AdMob/2. Sync AdMob Define & Manifest App ID", false, 21)]
        public static void SyncAllMenu()
        {
            bool sdkPresent = IsGoogleMobileAdsInstalled();
            ApplyDefine(sdkPresent);
            SyncManifestAppId();

            Debug.Log(
                "[BlockBlast AdMob] SDK Detected: " + sdkPresent +
                " | Mode: " + (AdMobConfig.UseTestAds ? "TEST ADS (Safe pre-Play Store)" : "PRODUCTION") +
                " | App ID: " + AdMobConfig.ActiveAndroidAppId);
        }

        private static void SyncAdMobDefineSilently()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            bool sdkPresent = IsGoogleMobileAdsInstalled();
            ApplyDefine(sdkPresent);
        }

        private static bool IsGoogleMobileAdsInstalled()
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

        private static void SyncManifestAppId()
        {
            if (!File.Exists(ManifestPath))
            {
                Debug.LogWarning("[BlockBlast AdMob] Manifest not found at " + ManifestPath);
                return;
            }

            string content = File.ReadAllText(ManifestPath);
            string activeAppId = AdMobConfig.ActiveAndroidAppId;

            string pattern = "(android:name=\"com\\.google\\.android\\.gms\\.ads\\.APPLICATION_ID\"\\s+android:value=\")([^\"]*)(\")";
            if (Regex.IsMatch(content, pattern))
            {
                string updated = Regex.Replace(content, pattern, "$1" + activeAppId + "$3");
                if (updated != content)
                {
                    File.WriteAllText(ManifestPath, updated);
                    AssetDatabase.Refresh();
                }
            }
        }
    }
}
#endif
