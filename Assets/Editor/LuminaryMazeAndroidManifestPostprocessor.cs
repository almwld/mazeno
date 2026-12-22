#if UNITY_EDITOR
using System.IO;
using System.Linq;
using System.Xml.Linq;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEngine;

namespace LuminaryMaze.EditorTools
{
    // Unity 6000.6 calls this after generating the Android Gradle project
    // and before Gradle builds/signs the APK.
    public sealed class LuminaryMazeAndroidManifestPostprocessor : IPostGenerateGradleAndroidProject
    {
        const string ActivityName = "com.unity3d.player.UnityPlayerActivity";
        static readonly XNamespace Android =
            "http://schemas.android.com/apk/res/android";

        public int callbackOrder => 10000;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !Directory.Exists(path))
                throw new BuildFailedException(
                    "Luminary Maze Android manifest post-processing received an invalid Gradle path.");

            // Unity's callback path is the unityLibrary Gradle module. Search that
            // module and its generated project parent so the actual launcher manifest
            // is handled regardless of whether Unity placed the Activity in launcher
            // or unityLibrary.
            string searchRoot = Directory.GetParent(path)?.FullName ?? path;
            var manifests = Directory.GetFiles(
                searchRoot, "AndroidManifest.xml", SearchOption.AllDirectories);

            int updated = 0;
            foreach (string manifestPath in manifests)
            {
                XDocument document;
                try
                {
                    document = XDocument.Load(manifestPath, LoadOptions.PreserveWhitespace);
                }
                catch
                {
                    continue;
                }

                var activity = document
                    .Descendants(Android + "activity")
                    .FirstOrDefault(element =>
                        (string)element.Attribute(Android + "name") == ActivityName);

                if (activity == null)
                    continue;

                activity.SetAttributeValue(Android + "enabled", "true");
                activity.SetAttributeValue(Android + "exported", "true");
                activity.SetAttributeValue(Android + "hardwareAccelerated", "true");

                bool hasLauncherFilter = activity.Elements(Android + "intent-filter")
                    .Any(filter =>
                        filter.Elements(Android + "action")
                            .Any(action => (string)action.Attribute(Android + "name") ==
                                "android.intent.action.MAIN") &&
                        filter.Elements(Android + "category")
                            .Any(category => (string)category.Attribute(Android + "name") ==
                                "android.intent.category.LAUNCHER"));

                if (!hasLauncherFilter)
                {
                    activity.Add(
                        new XElement(Android + "intent-filter",
                            new XElement(Android + "action",
                                new XAttribute(Android + "name", "android.intent.action.MAIN")),
                            new XElement(Android + "category",
                                new XAttribute(Android + "name", "android.intent.category.LAUNCHER"))));
                }

                document.Save(manifestPath, SaveOptions.DisableFormatting);
                updated++;
                Debug.Log("Luminary Maze: enforced enabled/exported/hardwareAccelerated and MAIN/LAUNCHER in " +
                    manifestPath);
            }

            if (updated == 0)
                throw new BuildFailedException(
                    "Luminary Maze Android build stopped: UnityPlayerActivity was not found in the generated Gradle manifests.");

            Debug.Log("Luminary Maze: final Gradle manifest enforcement completed for " +
                updated + " UnityPlayerActivity manifest(s).");
        }
    }
}
#endif
