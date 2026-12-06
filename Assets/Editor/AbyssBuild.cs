using System.IO;
using UnityEditor;
using UnityEngine;

namespace Abyss.Editor
{
    /// <summary>Builds the authored entry scene as a macOS standalone player.</summary>
    public static class AbyssBuild
    {
        const string ScenePath = "Assets/_Project/Scenes/AbyssRun.unity";
        [MenuItem("Abyss/Build macOS Game")]
        public static void BuildMac()
        {
            if (!File.Exists(ScenePath))
                throw new FileNotFoundException("The run scene is required for the build.", ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            PlayerSettings.companyName = "Gouravpreet Singh Sandhu";
            PlayerSettings.productName = "In the Abyss";
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.runInBackground = true;
            var output = Path.GetFullPath("Builds/Mac/In the Abyss.app");
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = output,
                target = BuildTarget.StandaloneOSX,
                options = BuildOptions.None
            });
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                throw new System.Exception("macOS build failed: " + report.summary.result + " (" + report.summary.totalErrors + " errors)");
            Debug.Log($"In the Abyss build complete: {output} ({report.summary.totalSize / 1024 / 1024} MB)");
        }
    }
}
