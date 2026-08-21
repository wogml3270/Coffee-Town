using CoffeeTown.Runtime;
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Callbacks;
using UnityEditor.Build;
using UnityEngine;
using System.Diagnostics;

namespace CoffeeTown.Editor
{
    public static class ProjectBuilder
    {
        private const string SceneDirectory = "Assets/CoffeeTown/Scenes";
        private const string ScenePath = SceneDirectory + "/BaristaPrototype.unity";

        public static void BuildPrototype()
        {
            AudioAssetGenerator.GenerateAll();
            GenerateRuntimeAuthConfig();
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
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "com.coffeetown.game");
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.runInBackground = true;
            AssetDatabase.SaveAssets();
        }

        [PostProcessBuild(100)]
        public static void RegisterMacOAuthCallback(BuildTarget target, string pathToBuiltProject)
        {
            if (target != BuildTarget.StandaloneOSX) return;
            var plist = Path.Combine(pathToBuiltProject, "Contents", "Info.plist");
            RunPlistBuddy(plist, "Add :CFBundleURLTypes array");
            RunPlistBuddy(plist, "Add :CFBundleURLTypes:0 dict");
            RunPlistBuddy(plist, "Add :CFBundleURLTypes:0:CFBundleURLName string com.coffeetown.game.auth");
            RunPlistBuddy(plist, "Add :CFBundleURLTypes:0:CFBundleURLSchemes array");
            RunPlistBuddy(plist, "Add :CFBundleURLTypes:0:CFBundleURLSchemes:0 string coffeetown");
        }

        private static void RunPlistBuddy(string plist, string command)
        {
            using (var process = Process.Start(new ProcessStartInfo
            {
                FileName = "/usr/libexec/PlistBuddy",
                Arguments = $"-c \"{command}\" \"{plist}\"",
                UseShellExecute = false,
                CreateNoWindow = true
            }))
            {
                process?.WaitForExit();
                if (process == null || process.ExitCode != 0)
                {
                    throw new InvalidOperationException($"Failed to register OAuth callback: {command}");
                }
            }
        }

        private static void GenerateRuntimeAuthConfig()
        {
            var envPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "legacy-web", ".env"));
            if (!File.Exists(envPath)) return;

            var url = string.Empty;
            var key = string.Empty;
            foreach (var line in File.ReadAllLines(envPath))
            {
                var separator = line.IndexOf('=');
                if (separator <= 0) continue;
                var name = line.Substring(0, separator).Trim();
                var value = line.Substring(separator + 1).Trim().Trim('"');
                if (name == "VITE_SUPABASE_URL") url = value;
                if (name == "VITE_SUPABASE_ANON_KEY") key = value;
            }

            if (string.IsNullOrEmpty(url) || string.IsNullOrEmpty(key)) return;
            var resourceDirectory = Path.Combine(Application.dataPath, "CoffeeTown", "Resources");
            Directory.CreateDirectory(resourceDirectory);
            var json = JsonUtility.ToJson(new RuntimeAuthConfig { url = url, anonKey = key });
            File.WriteAllText(Path.Combine(resourceDirectory, "supabase-config.json"), json);
            AssetDatabase.Refresh();
        }

        [Serializable]
        private sealed class RuntimeAuthConfig
        {
            public string url;
            public string anonKey;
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
