using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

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

        private static void ConfigurePlayerSettings()
        {
            PlayerSettings.companyName = "EmberIsleStudio";
            PlayerSettings.productName = "EmberIsle";
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
            PlayerSettings.SetGraphicsAPIs(
                BuildTarget.StandaloneWindows64,
                new[] { GraphicsDeviceType.Direct3D11, GraphicsDeviceType.Direct3D12 });
            AssetDatabase.SaveAssets();
        }

        private static void CleanStaleOutput(string outDir)
        {
            if (!Directory.Exists(outDir)) return;

            string[] staleDirs = { "EmberIsle_Data", "EmberIsle_Dev_Data", "D3D12", "MonoBleedingEdge" };
            foreach (string d in staleDirs)
            {
                string full = Path.Combine(outDir, d);
                if (Directory.Exists(full)) Directory.Delete(full, true);
            }

            string[] staleFiles = { "EmberIsle.exe", "EmberIsle_Dev.exe", "UnityPlayer.dll", "UnityCrashHandler64.exe" };
            foreach (string f in staleFiles)
            {
                string full = Path.Combine(outDir, f);
                if (File.Exists(full)) File.Delete(full);
            }
        }

        private static void BuildPlayer(string outDir, string exeName, BuildOptions options)
        {
            ConfigurePlayerSettings();
            CleanStaleOutput(outDir);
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
            bool ok = summary.result == BuildResult.Succeeded && File.Exists(locationPathName);
            Debug.Log($"[EmberIsleReleaseBuilder] Build result={summary.result} | exists={File.Exists(locationPathName)} | exe={locationPathName} | size={summary.totalSize / (1024f * 1024f):F1} MB | errors={summary.totalErrors} | warnings={summary.totalWarnings} | time={summary.totalTime.TotalSeconds:F1}s");

            if (Application.isBatchMode)
            {
                EditorApplication.Exit(ok ? 0 : 1);
            }
        }
    }
}
