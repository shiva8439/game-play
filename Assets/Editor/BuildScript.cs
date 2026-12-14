using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SlotMachine.EditorTools
{
    /// <summary>
    /// Editor-only helper that builds the game for WebGL from the command line
    /// (or via the "Slot Machine/Build WebGL" menu item).
    ///
    /// Command line usage:
    ///   Unity.exe -batchmode -quit -projectPath &lt;project&gt;
    ///     -buildTarget WebGL -executeMethod SlotMachine.EditorTools.BuildScript.BuildWebGL
    /// </summary>
    public static class BuildScript
    {
        private const string ScenePath = "Assets/Scenes/Main.unity";

        [MenuItem("Slot Machine/Build WebGL")]
        public static void BuildWebGL()
        {
            // Resolve the project root from Application.dataPath (…/Assets).
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string outputPath = Path.Combine(projectRoot, "Build", "WebGL");

            // Disable compression so the build runs on any static host
            // (GitHub Pages, python http.server, etc.) without needing
            // Content-Encoding headers for .gz files.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = outputPath,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new System.Exception($"WebGL build failed: {report.summary.result}");
            }

            UnityEngine.Debug.Log($"WebGL build succeeded → {outputPath}");
        }
    }
}
