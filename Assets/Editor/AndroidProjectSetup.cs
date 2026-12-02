#if UNITY_EDITOR
using System.IO;
using BlockBlast.Unity;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;

namespace BlockBlast.Editor
{
    [InitializeOnLoad]
    public static class AndroidProjectSetup
    {
        private const string MainSceneDir = "Assets/Scenes";
        private const string MainScenePath = "Assets/Scenes/Main.unity";
        private const string ApkOutputDir = "Builds/Android";
        private const string ApkOutputPath = "Builds/Android/BlockBlast.apk";
        private const string SetupDoneKey = "BlockBlast_AutoSetupDone_v1";

        static AndroidProjectSetup()
        {
            EditorApplication.delayCall += RunFirstOpenAutoSetup;
        }

        private static void RunFirstOpenAutoSetup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            if (SessionState.GetBool(SetupDoneKey, false) && File.Exists(MainScenePath))
            {
                return;
            }

            SessionState.SetBool(SetupDoneKey, true);
            ConfigureAndroidPlayerSettings();

            if (!File.Exists(MainScenePath))
            {
                CreateAndRegisterMainScene();
            }
            else
            {
                EnsureSceneInBuildSettings();
            }
        }

        [MenuItem("BlockBlast/1. Setup Scene & Android Settings", false, 1)]
        public static void SetupProjectMenu()
        {
            ConfigureAndroidPlayerSettings();
            CreateAndRegisterMainScene();
            Debug.Log("[BlockBlast] Scene and Android settings configured successfully.");
        }

        [MenuItem("BlockBlast/2. Build Android APK", false, 2)]
        public static void BuildAndroidApkMenu()
        {
            ConfigureAndroidPlayerSettings();
            if (!File.Exists(MainScenePath))
            {
                CreateAndRegisterMainScene();
            }
            else
            {
                EnsureSceneInBuildSettings();
            }

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                bool switched = EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
                if (!switched)
                {
                    Debug.LogError("[BlockBlast] Failed to switch build target to Android. Ensure Android Build Support module is installed in Unity Hub.");
                    return;
                }
            }

            if (!Directory.Exists(ApkOutputDir))
            {
                Directory.CreateDirectory(ApkOutputDir);
            }

            EditorUserBuildSettings.buildAppBundle = false;

            var options = new BuildPlayerOptions
            {
                scenes = new[] { MainScenePath },
                locationPathName = ApkOutputPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log("[BlockBlast] Android APK built successfully: " + Path.GetFullPath(ApkOutputPath));
                EditorUtility.RevealInFinder(ApkOutputPath);
            }
            else
            {
                Debug.LogError("[BlockBlast] Android APK build failed: " + report.summary.result);
            }
        }

        private static void ConfigureAndroidPlayerSettings()
        {
            PlayerSettings.companyName = "TXAStudio";
            PlayerSettings.productName = "BlockBlast";
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.Android.bundleVersionCode = 1;

            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.txastudio.blockblast");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.statusBarHidden = false;
        }

        private static void CreateAndRegisterMainScene()
        {
            if (!Directory.Exists(MainSceneDir))
            {
                Directory.CreateDirectory(MainSceneDir);
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Main Camera
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = BlockPalette.Background;
            camGo.AddComponent<AudioListener>();

            // EventSystem for Android Touch & Mouse
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<StandaloneInputModule>();

            // Game Bootstrapper
            var gameGo = new GameObject("BlockBlastGame");
            gameGo.AddComponent<BlockBlastGame>();

            EditorSceneManager.SaveScene(scene, MainScenePath);
            AssetDatabase.Refresh();
            EnsureSceneInBuildSettings();
        }

        private static void EnsureSceneInBuildSettings()
        {
            var scenes = new[] { new EditorBuildSettingsScene(MainScenePath, true) };
            EditorBuildSettings.scenes = scenes;
        }
    }
}
#endif
