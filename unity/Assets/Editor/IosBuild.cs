#if UNITY_IOS
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;
using UnityEngine;

namespace TarlaKafe.EditorTools
{
    /// <summary>
    /// Writes the Xcode project to Build/iOS. A Mac then runs "pod install" and archives it
    /// (.github/workflows/unity-ios.yml). Options: -tkVersionCode N sets the build number;
    /// -tkRealAds 1 uses the real ad units (store release).
    /// </summary>
    public static class IosBuild
    {
        private const string BundleId = "com.cynora.cozyfarm";
        private const string Version = "0.8.0";
        private const string AdMobAppId = "ca-app-pub-4674211063760769~9086550190";
        private const string TrackingText = "This lets the game show you ads that are more relevant to you.";
        private const string IconPath = "Assets/Art/app_icon.png";
        private const string Output = "Build/iOS";

        public static void CiBuild()
        {
            TarlaKafeSceneSetup.CreateMainScene();

            PlayerSettings.companyName = "Cynora";
            PlayerSettings.productName = "Farm Cafe";
            PlayerSettings.bundleVersion = Version;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, BundleId);
            PlayerSettings.iOS.buildNumber = Option("-tkVersionCode") ?? "1";
            PlayerSettings.iOS.targetOSVersionString = "15.0";
            // Portrait only; without full screen an iPad build must support every orientation.
            PlayerSettings.iOS.requiresFullScreen = true;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetScriptingDefineSymbols(NamedBuildTarget.iOS,
                Option("-tkRealAds") == "1" ? "GOOGLE_MOBILE_ADS;TK_REAL_ADS" : "GOOGLE_MOBILE_ADS");

            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (icon == null) throw new InvalidOperationException("App icon is missing: " + IconPath);
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);

            SetAdMobSettings();
            AssetDatabase.SaveAssets();

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Select(s => s.path).ToArray(),
                locationPathName = Output,
                target = BuildTarget.iOS
            });
            if (report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        [PostProcessBuild(100)]
        private static void AddPlistKeys(BuildTarget target, string path)
        {
            if (target != BuildTarget.iOS) return;
            var file = Path.Combine(path, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(file);
            // Only standard system encryption, so no export compliance question on each upload.
            plist.root.SetBoolean("ITSAppUsesNonExemptEncryption", false);
            // The share sheet offers "Save Image".
            plist.root.SetString("NSPhotoLibraryAddUsageDescription", "Saves the picture of your cafe to your photos.");
            plist.WriteToFile(file);
        }

        private static string Option(string argument)
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, argument);
            return i >= 0 && i + 1 < args.Length && args[i + 1].Length > 0 ? args[i + 1] : null;
        }

        private static void SetAdMobSettings()
        {
            var type = AppDomain.CurrentDomain.GetAssemblies()
                .Select(a => a.GetType("GoogleMobileAds.Editor.GoogleMobileAdsSettings"))
                .FirstOrDefault(t => t != null);
            if (type == null) throw new InvalidOperationException("Google Mobile Ads package is missing.");

            const string path = "Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset";
            var settings = AssetDatabase.LoadAssetAtPath<ScriptableObject>(path);
            if (settings == null) throw new InvalidOperationException("AdMob settings asset is missing: " + path);

            var serialized = new SerializedObject(settings);
            foreach (var (name, value) in new[] { ("adMobIOSAppId", AdMobAppId), ("userTrackingUsageDescription", TrackingText) })
            {
                var field = serialized.FindProperty(name);
                if (field == null) throw new InvalidOperationException("AdMob settings layout changed: " + name);
                field.stringValue = value;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);
        }
    }
}
#endif
