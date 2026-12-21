using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace EmberIsle.Editor
{
    public static class EmberIsleReleaseBuilder
    {
        private const string MainScenePath = "Assets/_Project/Scenes/EmberIsle_Main.unity";
        private const string DefaultDevDir = "../.local_scratch/builds/EmberIsle_Win64_Dev";
        private const string DefaultReleaseDir = "../.local_scratch/builds/EmberIsle_Win64_Release";

        [MenuItem("EmberIsle/Build Windows x64 (Development + Profiler)")]
        public static void BuildWindowsDevelopmentFromCli()
        {
            string outDir = Environment.GetEnvironmentVariable("EMBERISLE_BUILD_DIR");
            if (string.IsNullOrWhiteSpace(outDir)) outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", DefaultDevDir));
            BuildPlayer(outDir, "EmberIsle_Dev.exe", BuildOptions.Development | BuildOptions.ConnectWithProfiler);
        }

        [MenuItem("EmberIsle/Build Windows x64 (Clean Release Candidate)")]
        public static void BuildWindowsReleaseFromCli()
        {
            string outDir = Environment.GetEnvironmentVariable("EMBERISLE_BUILD_DIR");
            if (string.IsNullOrWhiteSpace(outDir)) outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", DefaultReleaseDir));
            BuildPlayer(outDir, "EmberIsle.exe", BuildOptions.None);
        }

        private static void BuildPlayer(string outDir, string exeName, BuildOptions options)
        {
            Directory.CreateDirectory(outDir);
            string locationPathName = Path.Combine(outDir, exeName);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(MainScenePath, true) };

            var buildOptions = new BuildPlayerOptions
            {
                scenes = new[] { MainScenePath },
                locationPathName = locationPathName,
                target = BuildTarget.StandaloneWindows64,
                options = options
            };

            BuildReport report = BuildPipeline.BuildPlayer(buildOptions);
            BuildSummary summary = report.summary;
            Debug.Log($"[EmberIsleReleaseBuilder] Build result={summary.result} | exe={locationPathName} | size={summary.totalSize / (1024f * 1024f):F1} MB | errors={summary.totalErrors} | warnings={summary.totalWarnings} | time={summary.totalTime.TotalSeconds:F1}s");

            if (Application.isBatchMode)
            {
                EditorApplication.Exit(summary.result == BuildResult.Succeeded ? 0 : 1);
            }
        }
    }
}
