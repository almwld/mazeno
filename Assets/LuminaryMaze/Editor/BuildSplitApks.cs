#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace LuminaryMaze.EditorTools
{
    public static class BuildSplitApks
    {
        [MenuItem("Luminary Maze/Build Android/Split APKs (ARM64 + ARMv7)")]
        public static void BuildPerArchitecture()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
                {
                    Debug.LogError("Could not switch the active build target to Android.");
                    return;
                }
            }

            string outputRoot = EditorUtility.SaveFolderPanel(
                "Choose split APK output folder", Path.GetFullPath("Builds/Android"), "");
            if (string.IsNullOrEmpty(outputRoot)) return;

            string[] scenes = EditorBuildSettings.scenes
                .Where(scene => scene.enabled && !string.IsNullOrEmpty(scene.path))
                .Select(scene => scene.path)
                .ToArray();
            if (scenes.Length == 0)
            {
                Debug.LogError("No enabled scenes were found. Assemble the Luminary Maze scene before building.");
                return;
            }

            AndroidArchitecture originalArchitectures = PlayerSettings.Android.targetArchitectures;
            var results = new System.Collections.Generic.List<string>();
            bool allSucceeded = true;
            try
            {
                BuildOne(outputRoot, scenes, AndroidArchitecture.ARM64, "arm64-v8a", results, ref allSucceeded);
                BuildOne(outputRoot, scenes, AndroidArchitecture.ARMv7, "armeabi-v7a", results, ref allSucceeded);
            }
            finally
            {
                PlayerSettings.Android.targetArchitectures = originalArchitectures;
                AssetDatabase.SaveAssets();
            }

            string summary = string.Join("\n", results);
            if (allSucceeded)
            {
                Debug.Log("Luminary Maze split APK build completed:\n" + summary);
                EditorUtility.DisplayDialog("Split APK build complete", summary, "OK");
            }
            else
            {
                Debug.LogError("One or more split APK builds failed:\n" + summary);
                EditorUtility.DisplayDialog("Split APK build failed", summary, "OK");
            }
        }

        // Non-interactive entry point used by GitHub Actions.
        public static void BuildForCI()
        {
            const string scenePath = "Assets/LuminaryMaze/Scenes/Main.unity";
            if (!File.Exists(scenePath) || !File.ReadAllText(scenePath).Contains("ResultsScreen"))
                LuminaryMazeProjectBootstrap.ImportAndAssemble();

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android &&
                !EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
                throw new BuildFailedException("Could not switch the active build target to Android.");

            string[] scenes = EditorBuildSettings.scenes
                .Where(scene => scene.enabled && !string.IsNullOrEmpty(scene.path))
                .Select(scene => scene.path)
                .ToArray();
            if (scenes.Length == 0)
                throw new BuildFailedException("No enabled scenes are configured for Android.");

            string outputRoot = Path.GetFullPath("Builds/Android");
            Directory.CreateDirectory(outputRoot);
            AndroidArchitecture originalArchitectures = PlayerSettings.Android.targetArchitectures;
            var results = new System.Collections.Generic.List<string>();
            bool allSucceeded = true;

            try
            {
                BuildOne(outputRoot, scenes, AndroidArchitecture.ARM64, "arm64-v8a", results, ref allSucceeded);
                BuildOne(outputRoot, scenes, AndroidArchitecture.ARMv7, "armeabi-v7a", results, ref allSucceeded);
            }
            finally
            {
                PlayerSettings.Android.targetArchitectures = originalArchitectures;
                AssetDatabase.SaveAssets();
            }

            string summary = string.Join("\\n", results);
            Debug.Log("Luminary Maze CI split APK results:\\n" + summary);
            if (!allSucceeded)
                throw new BuildFailedException("One or more Android ABI builds failed:\\n" + summary);
        }

        static void BuildOne(string outputRoot, string[] scenes, AndroidArchitecture architecture,
            string abi, System.Collections.Generic.List<string> results, ref bool allSucceeded)
        {
            string fileName = "LuminaryMaze-" + abi + ".apk";
            string outputPath = Path.Combine(outputRoot, fileName);
            PlayerSettings.Android.targetArchitectures = architecture;

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = outputPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            Debug.Log("Building Luminary Maze for " + abi + "...");
            BuildReport report = BuildPipeline.BuildPlayer(options);
            bool succeeded = report.summary.result == BuildResult.Succeeded;
            allSucceeded &= succeeded;

            string detail = succeeded
                ? fileName + " — " + (report.summary.totalSize / (1024f * 1024f)).ToString("0.0") + " MB"
                : fileName + " — " + report.summary.result + " (" + report.summary.totalErrors + " errors)";
            results.Add(detail);
            Debug.Log((succeeded ? "Built: " : "Failed: ") + detail);
        }
    }
}
#endif