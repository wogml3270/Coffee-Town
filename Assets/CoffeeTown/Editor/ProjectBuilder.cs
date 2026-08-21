using CoffeeTown.Runtime;
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CoffeeTown.Editor
{
    public static class ProjectBuilder
    {
        private const string SceneDirectory = "Assets/CoffeeTown/Scenes";
        private const string ScenePath = SceneDirectory + "/BaristaPrototype.unity";

        public static void BuildPrototype()
        {
            if (!AssetDatabase.IsValidFolder(SceneDirectory))
            {
                AssetDatabase.CreateFolder("Assets/CoffeeTown", "Scenes");
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var bootstrap = new GameObject("Coffee Town");
            bootstrap.AddComponent<CafePrototypeBootstrap>();
            EditorSceneManager.SaveScene(scene, ScenePath);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };

            PlayerSettings.productName = "Coffee Town";
            PlayerSettings.companyName = "Coffee Town Studio";
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.runInBackground = true;
            AssetDatabase.SaveAssets();
        }

        public static void BuildMacPlayer()
        {
            BuildPrototype();
            const string buildDirectory = "/private/tmp/CoffeeTownBuild";
            Directory.CreateDirectory(buildDirectory);

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = buildDirectory + "/Coffee Town.app",
                target = BuildTarget.StandaloneOSX,
                options = BuildOptions.Development
            };

            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            {
                throw new InvalidOperationException($"Mac build failed: {report.summary.result}");
            }
        }
    }
}
