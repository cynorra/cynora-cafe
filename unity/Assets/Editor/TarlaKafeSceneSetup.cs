#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TarlaKafe.EditorTools
{
    /// <summary>
    /// Creates the (intentionally empty) main scene and registers it for builds.
    /// The game itself is assembled at runtime by GameBootstrap.
    /// Batch mode: -executeMethod TarlaKafe.EditorTools.TarlaKafeSceneSetup.CreateMainScene
    /// </summary>
    public static class TarlaKafeSceneSetup
    {
        private const string ScenePath = "Assets/Scenes/MainGame.unity";

        [MenuItem("Tarla & Kafe/Create Main Scene")]
        public static void CreateMainScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            System.IO.Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            EnsureShadersIncluded("Standard", "Legacy Shaders/Diffuse", "Unlit/Color");
            AssetDatabase.SaveAssets();
            Debug.Log("Tarla & Kafe: " + ScenePath + " is ready. Press Play.");
        }

        private static void EnsureShadersIncluded(params string[] names)
        {
            var asset = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>("ProjectSettings/GraphicsSettings.asset");
            var so = new SerializedObject(asset);
            var list = so.FindProperty("m_AlwaysIncludedShaders");
            foreach (var name in names)
            {
                var shader = Shader.Find(name);
                if (shader == null) continue;
                bool found = false;
                for (int i = 0; i < list.arraySize; i++)
                    if (list.GetArrayElementAtIndex(i).objectReferenceValue == shader) { found = true; break; }
                if (found) continue;
                list.InsertArrayElementAtIndex(list.arraySize);
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = shader;
            }
            // Materials are created at runtime, so the build cannot tell that instancing is used: keep the variants.
            so.FindProperty("m_InstancingStripping").intValue = 2;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Windows build used to look at the layout when Android support is not installed.</summary>
        public static void BuildWindowsPreview()
        {
            CreateMainScene();
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "Build/Preview/TarlaKafe.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development
            });
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                EditorApplication.Exit(1);
        }
    }
}
#endif
