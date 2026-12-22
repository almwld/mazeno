#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace LuminaryMaze.EditorTools
{
    /// <summary>
    /// Makes the generated title/menu scene an explicit, validated Android build input.
    /// Unity Cloud Build and local BuildPipeline builds both execute this callback.
    /// </summary>
    public sealed class StartupSceneBuildGuard : IPreprocessBuildWithReport
    {
        const string ScenePath = "Assets/LuminaryMaze/Scenes/Main.unity";

        public int callbackOrder => -1000;

        public void OnPreprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.Android)
                return;

            if (!HasRequiredStartupUi())
            {
                Debug.LogWarning(
                    "Luminary Maze Android build: Main scene is missing the title/start/results UI. Reassembling it before export.");
                LuminaryMazeProjectBootstrap.ImportAndAssemble();
            }

            if (!HasRequiredStartupUi())
                throw new BuildFailedException(
                    "Luminary Maze startup scene is incomplete. Expected TitleScreen, StartButton and ResultsScreen in " + ScenePath);

            // Do not trust a stale or empty EditorBuildSettings list: ship the actual
            // generated entry scene, and only that scene, in this Android player.
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };
            AssetDatabase.SaveAssets();

            bool registered = EditorBuildSettings.scenes.Any(
                scene => scene.enabled && scene.path == ScenePath);
            if (!registered)
                throw new BuildFailedException(
                    "Luminary Maze Main scene was not enabled in Android Build Settings.");

            Debug.Log(
                "Luminary Maze Android build guard: verified the title screen and registered " +
                ScenePath + " as the enabled startup scene.");
        }

        static bool HasRequiredStartupUi()
        {
            if (!File.Exists(ScenePath))
                return false;

            string scene = File.ReadAllText(ScenePath);
            return scene.Contains("TitleScreen") &&
                   scene.Contains("StartButton") &&
                   scene.Contains("ResultsScreen");
        }
    }
}
#endif
