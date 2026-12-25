#if UNITY_ANDROID
using System;
using System.IO;
using System.Linq;
using TarlaKafe.UI;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace TarlaKafe.EditorTools
{
    /// <summary>
    /// Android settings and builds. Batch mode, with -buildTarget Android:
    ///   -executeMethod TarlaKafe.EditorTools.AndroidBuild.Configure   (once, then quit)
    ///   -executeMethod TarlaKafe.EditorTools.AndroidBuild.Apk
    /// Environment: TK_ANDROID_SDK, TK_ANDROID_NDK, TK_JDK point to the tools.
    /// Build options come from the command line (CI, where environment variables do not reach the
    /// build container) or from the environment (local):
    ///   -tkVersionCode N / TK_VERSION_CODE; -tkEmulator 1 / TK_EMULATOR adds x86-64;
    ///   -tkAab 1 / TK_AAB builds an app bundle.
    /// Signing: -androidKeystoreName, -androidKeystorePass, -androidKeyaliasName, -androidKeyaliasPass
    /// or TK_KEYSTORE, TK_KEYSTORE_PASS, TK_KEY_ALIAS, TK_KEY_PASS (never store the passwords in the
    /// project). Without a keystore an APK is debug-signed and an app bundle is refused.
    /// </summary>
    public static class AndroidBuild
    {
        private const string PackageName = "com.cynora.cozyfarm";
        private const string Version = "0.8.0";
        private const int VersionCode = 9;
        // Google's public sample app id; replace with the real AdMob app id before release.
        private const string AdMobAppId = "ca-app-pub-3940256099942544~3347511713";
        private const string IconPath = "Assets/Art/app_icon.png";

        public static void Configure()
        {
            UseTools();
            TarlaKafeSceneSetup.CreateMainScene();

            PlayerSettings.companyName = "Cynora";
            PlayerSettings.productName = "Cozy Farm";
            PlayerSettings.bundleVersion = Version;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, PackageName);
            int code = int.TryParse(Option("-tkVersionCode", "TK_VERSION_CODE"), out var envCode) && envCode > 0
                ? envCode
                : VersionCode;
            PlayerSettings.Android.bundleVersionCode = code;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25;
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.SetScriptingDefineSymbols(NamedBuildTarget.Android, "GOOGLE_MOBILE_ADS");
            MakeIcon();
            SetAdMobAppId();
            AssetDatabase.SaveAssets();
            Debug.Log("Cozy Farm: Android configured.");
        }

        public static void CiBuild()
        {
            Configure();
            Apk();
        }

        public static void Apk()
        {
            UseTools();
            bool bundle = Option("-tkAab", "TK_AAB") == "1";
            var architectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
            if (Option("-tkEmulator", "TK_EMULATOR") == "1") architectures |= AndroidArchitecture.X86_64;
            PlayerSettings.Android.targetArchitectures = architectures;
            EditorUserBuildSettings.buildAppBundle = bundle;

            var keystore = Option("-androidKeystoreName", "TK_KEYSTORE");
            PlayerSettings.Android.useCustomKeystore = !string.IsNullOrEmpty(keystore);
            if (PlayerSettings.Android.useCustomKeystore)
            {
                PlayerSettings.Android.keystoreName = Path.GetFullPath(keystore);
                PlayerSettings.Android.keystorePass = Option("-androidKeystorePass", "TK_KEYSTORE_PASS");
                PlayerSettings.Android.keyaliasName = Option("-androidKeyaliasName", "TK_KEY_ALIAS");
                PlayerSettings.Android.keyaliasPass = Option("-androidKeyaliasPass", "TK_KEY_PASS");
            }
            else if (bundle)
            {
                Debug.LogError("Cozy Farm: an app bundle for Play needs a release keystore.");
                EditorApplication.Exit(1);
                return;
            }

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Select(s => s.path).ToArray(),
                locationPathName = bundle ? "Build/Android/TarlaKafe.aab" : "Build/Android/TarlaKafe.apk",
                target = BuildTarget.Android
            });
            if (report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        private static string Option(string argument, string variable)
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, argument);
            return i >= 0 && i + 1 < args.Length && args[i + 1].Length > 0
                ? args[i + 1]
                : Environment.GetEnvironmentVariable(variable);
        }

        private static void UseTools()
        {
            Set("TK_ANDROID_SDK", path => AndroidExternalToolsSettings.sdkRootPath = path);
            Set("TK_ANDROID_NDK", path => AndroidExternalToolsSettings.ndkRootPath = path);
            Set("TK_JDK", path => AndroidExternalToolsSettings.jdkRootPath = path);
        }

        private static void Set(string variable, Action<string> apply)
        {
            var value = Environment.GetEnvironmentVariable(variable);
            if (!string.IsNullOrEmpty(value)) apply(value);
        }

        /// <summary>App icon: the cafe house from the in-game icon set on a warm background.</summary>
        private static void MakeIcon()
        {
            const int size = 512;
            var house = IconFactory.Get("home").texture;
            var icon = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (size - 1f), v = y / (size - 1f);
                    var color = Color.Lerp(new Color(0.45f, 0.72f, 0.25f), new Color(0.62f, 0.86f, 0.98f), Mathf.SmoothStep(0f, 1f, v * 1.6f - 0.3f));
                    float hu = (u - 0.5f) / 0.72f + 0.5f, hv = (v - 0.5f) / 0.72f + 0.5f;
                    if (hu > 0f && hu < 1f && hv > 0f && hv < 1f)
                    {
                        var over = house.GetPixelBilinear(hu, hv);
                        color = Color.Lerp(color, new Color(over.r, over.g, over.b), over.a);
                    }
                    icon.SetPixel(x, y, color);
                }
            }
            File.WriteAllBytes(IconPath, icon.EncodeToPNG());
            AssetDatabase.ImportAsset(IconPath);
            var asset = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { asset }, IconKind.Any);
        }

        /// <summary>The ads SDK crashes at start-up without an app id in the manifest.</summary>
        private static void SetAdMobAppId()
        {
            var type = AppDomain.CurrentDomain.GetAssemblies()
                .Select(a => a.GetType("GoogleMobileAds.Editor.GoogleMobileAdsSettings"))
                .FirstOrDefault(t => t != null);
            if (type == null) throw new InvalidOperationException("Google Mobile Ads package is missing.");

            const string folder = "Assets/GoogleMobileAds/Resources";
            const string path = folder + "/GoogleMobileAdsSettings.asset";
            Directory.CreateDirectory(folder);
            AssetDatabase.Refresh();
            var settings = AssetDatabase.LoadAssetAtPath<ScriptableObject>(path);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance(type);
                AssetDatabase.CreateAsset(settings, path);
            }
            var serialized = new SerializedObject(settings);
            var field = serialized.FindProperty("adMobAndroidAppId");
            if (field == null) throw new InvalidOperationException("AdMob settings layout changed: adMobAndroidAppId not found.");
            field.stringValue = AdMobAppId;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);
        }
    }
}
#endif
