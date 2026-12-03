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
            PrepareProject();
            if (BuildApk(ApkOutputPath))
            {
                EditorUtility.RevealInFinder(ApkOutputPath);
            }
        }

        // Entry point for GitHub Actions (game-ci passes these command line arguments).
        // Exits with a non-zero code on failure so the workflow cannot pass without an APK.
        public static void BuildFromCI()
        {
            PrepareProject();

            if (int.TryParse(GetArgument("-androidVersionCode"), out int versionCode) && versionCode > 0)
            {
                PlayerSettings.Android.bundleVersionCode = versionCode;
            }

            ApplyKeystoreFromArguments();

            string output = GetArgument("-customBuildPath");
            bool succeeded = BuildApk(string.IsNullOrEmpty(output) ? ApkOutputPath : output);
            EditorApplication.Exit(succeeded ? 0 : 1);
        }

        private static void PrepareProject()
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
        }

        private static bool BuildApk(string outputPath)
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                bool switched = EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
                if (!switched)
                {
                    Debug.LogError("[BlockBlast] Failed to switch build target to Android. Ensure Android Build Support module is installed in Unity Hub.");
                    return false;
                }
            }

            string outputDir = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(outputDir))
            {
                Directory.CreateDirectory(outputDir);
            }

            EditorUserBuildSettings.buildAppBundle = false;

            var options = new BuildPlayerOptions
            {
                scenes = new[] { MainScenePath },
                locationPathName = outputPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log("[BlockBlast] Android APK built successfully: " + Path.GetFullPath(outputPath));
                return true;
            }

            Debug.LogError("[BlockBlast] Android APK build failed: " + report.summary.result);
            return false;
        }

        // Without a keystore argument Unity signs with a debug key.
        private static void ApplyKeystoreFromArguments()
        {
            string keystore = GetArgument("-androidKeystoreName");
            if (string.IsNullOrEmpty(keystore))
            {
                return;
            }

            Debug.Log("[BlockBlast] Signing with the custom release keystore.");
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = Path.GetFullPath(keystore);
            PlayerSettings.Android.keystorePass = GetArgument("-androidKeystorePass");
            PlayerSettings.Android.keyaliasName = GetArgument("-androidKeyaliasName");
            PlayerSettings.Android.keyaliasPass = GetArgument("-androidKeyaliasPass");
        }

        private static string GetArgument(string name)
        {
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == name)
                {
                    return args[i + 1];
                }
            }

            return string.Empty;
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
