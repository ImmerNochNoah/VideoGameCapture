using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace VGC.EditorTools
{
    /// <summary>
    /// Headless player builds, for building release files on your own machine:
    ///   Unity -batchmode -projectPath . -executeMethod VGC.EditorTools.PlayerBuild.Windows -buildOutput C:\Builds\VGC -quit
    ///   Unity -batchmode -projectPath . -executeMethod VGC.EditorTools.PlayerBuild.Linux -buildOutput ~/Builds/VGC -quit
    /// </summary>
    public static class PlayerBuild
    {
        const string ExeName = "VideoGameCapture";

        public static void Windows() => Build(BuildTarget.StandaloneWindows64, ExeName + ".exe");

        public static void Linux() => Build(BuildTarget.StandaloneLinux64, ExeName + ".x86_64");

        static void Build(BuildTarget target, string fileName)
        {
            string output = ArgValue("-buildOutput");
            if (string.IsNullOrEmpty(output))
                throw new ArgumentException("Pass -buildOutput <folder>.");

            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = Path.Combine(Path.GetFullPath(output), fileName),
                target = target,
                options = BuildOptions.None,
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"[VGC] Build {target}: {report.summary.result}, {report.summary.totalErrors} errors, " +
                      $"{report.summary.totalSize / (1024 * 1024)} MB, {report.summary.totalTime.TotalSeconds:F0} s");
            if (report.summary.result != BuildResult.Succeeded)
                EditorApplication.Exit(1);
        }

        static string ArgValue(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }
    }
}
