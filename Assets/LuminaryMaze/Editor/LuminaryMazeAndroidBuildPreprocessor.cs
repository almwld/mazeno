#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace LuminaryMaze.EditorTools
{
    // Runs automatically for Android builds, including Unity Build Automation.
    // This prevents cloud builds from exporting a player before the generated
    // Main scene has been created and registered in Build Settings.
    public sealed class LuminaryMazeAndroidBuildPreprocessor : IPreprocessBuildWithReport
    {
        const string ScenePath = "Assets/LuminaryMaze/Scenes/Main.unity";

        public int callbackOrder => -10000;

        public void OnPreprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.Android)
                return;

            bool sceneReady = File.Exists(ScenePath) &&
                File.ReadAllText(ScenePath).Contains("ResultsScreen");

            if (!sceneReady)
            {
                LuminaryMazeProjectBootstrap.CloudBuildPreExport();
            }
            else
            {
                EditorBuildSettings.scenes = new[]
                {
                    new EditorBuildSettingsScene(ScenePath, true)
                };
                AssetDatabase.SaveAssets();
            }

            if (!File.Exists(ScenePath))
                throw new BuildFailedException(
                    "Luminary Maze Android build stopped: generated Main scene is missing.");

            bool registered = false;
            foreach (var scene in EditorBuildSettings.scenes)
            {
                if (scene.enabled && scene.path == ScenePath)
                {
                    registered = true;
                    break;
                }
            }

            if (!registered)
                throw new BuildFailedException(
                    "Luminary Maze Android build stopped: Main scene is not enabled in Build Settings.");

            Debug.Log(
                "Luminary Maze Android pre-build verified startup scene: " + ScenePath);
        }
    }
}
#endif
