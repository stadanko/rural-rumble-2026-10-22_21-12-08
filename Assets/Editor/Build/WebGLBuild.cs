using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace RuralRumble.EditorBuild
{
    /// <summary>
    /// Builds the game for the browser (itch.io HTML5 upload): the enabled Build Settings scenes
    /// into Builds/WebGL, then zips that folder to Builds/RuralRumble-WebGL.zip (index.html at the zip root).
    /// itch.io does not send Content-Encoding headers, so the build uses Gzip with the decompression fallback.
    /// Menu: Rural Rumble > Build WebGL (itch.io). CLI: unity build --target WebGL --execute-method
    /// RuralRumble.EditorBuild.WebGLBuild.Build (with the Editor closed), or call Build() from a running Editor.
    /// </summary>
    public static class WebGLBuild
    {
        public const string OutputDir = "Builds/WebGL";
        public const string ZipPath = "Builds/RuralRumble-WebGL.zip";

        [MenuItem("Rural Rumble/Build WebGL (itch.io)")]
        public static void Build()
        {
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.defaultWebScreenWidth = 1280;
            PlayerSettings.defaultWebScreenHeight = 720;
            PlayerSettings.runInBackground = true;

            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = OutputDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None,
            });

            var summary = report.summary;
            Debug.Log($"[WebGLBuild] {summary.result}: {summary.totalErrors} errors, {summary.totalWarnings} warnings, " +
                      $"{summary.totalSize / (1024f * 1024f):0.0} MB, {summary.totalTime.TotalSeconds:0}s, scenes: {string.Join(", ", scenes)}");
            if (summary.result != BuildResult.Succeeded)
            {
                if (Application.isBatchMode) EditorApplication.Exit(1);
                return;
            }

            if (File.Exists(ZipPath)) File.Delete(ZipPath);
            ZipFile.CreateFromDirectory(OutputDir, ZipPath, System.IO.Compression.CompressionLevel.Optimal, false);
            Debug.Log($"[WebGLBuild] Zipped {OutputDir} -> {ZipPath} ({new FileInfo(ZipPath).Length / (1024f * 1024f):0.0} MB)");
        }
    }
}
