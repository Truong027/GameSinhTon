using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using NUnit.Framework;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using EmberIsle.Core;
using EmberIsle.Gameplay;
using EmberIsle.UI;

namespace EmberIsle.Tests.PlayMode
{
    public sealed class EmberIsleStage4BenchmarkTests
    {
        private readonly List<string> _errorLogs = new List<string>();
        private readonly List<string> _shadowWarnings = new List<string>();

        private static string GetReportPath()
        {
            string env = Environment.GetEnvironmentVariable("EMBERISLE_PROFILER_REPORT");
            if (!string.IsNullOrWhiteSpace(env)) return env;
            return Path.Combine(Application.temporaryCachePath, "EmberIsle_ProfilerReport.txt");
        }

        [SetUp]
        public void Setup()
        {
            _errorLogs.Clear();
            _shadowWarnings.Clear();
            Application.logMessageReceived += OnLog;
        }

        [TearDown]
        public void TearDown()
        {
            Application.logMessageReceived -= OnLog;
        }

        private void OnLog(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            {
                _errorLogs.Add($"[{type}] {condition}\n{stackTrace}");
            }
            else if (type == LogType.Warning &&
                     (condition.Contains("shadow atlas") || condition.Contains("AdditionalLightsShadowCasterPass")))
            {
                _shadowWarnings.Add(condition);
            }
        }

        private static IEnumerator LoadAndStart()
        {
            SceneManager.LoadScene("EmberIsle_Main");
            yield return null;
            yield return null;
            GameSessionManager session = UnityEngine.Object.FindAnyObjectByType<GameSessionManager>();
            Assert.IsNotNull(session, "GameSessionManager missing.");
            session.ResumeGame();
            yield return new WaitForSeconds(0.15f);
        }

        private static ItemDataSO LoadItem(string id)
        {
            ItemDataSO[] all = Resources.FindObjectsOfTypeAll<ItemDataSO>();
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && all[i].itemId == id) return all[i];
            }
            return null;
        }

        private static IEnumerator SampleScenario(string name, StringBuilder report, int warmupFrames, int sampleFrames, Action perFrameAction = null)
        {
            for (int i = 0; i < warmupFrames; i++)
            {
                perFrameAction?.Invoke();
                yield return null;
            }

            using var mainRec = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread", sampleFrames);
            using var gcRec = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame", sampleFrames);
            using var drawRec = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count", sampleFrames);
            using var setPassRec = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count", sampleFrames);
            using var batchRec = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count", sampleFrames);
            using var triRec = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count", sampleFrames);
            using var memRec = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Total Used Memory", 4);
            using var gcMemRec = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Used Memory", 4);

            for (int i = 0; i < sampleFrames; i++)
            {
                perFrameAction?.Invoke();
                yield return null;
            }

            double avgMainMs = Avg(mainRec) / 1_000_000.0;
            double maxMainMs = Max(mainRec) / 1_000_000.0;
            double avgFps = avgMainMs > 0.001 ? 1000.0 / avgMainMs : 0.0;
            double avgGcB = Avg(gcRec);
            long maxGcB = Max(gcRec);
            double avgDraw = Avg(drawRec);
            double avgSetPass = Avg(setPassRec);
            double avgBatches = Avg(batchRec);
            double avgTris = Avg(triRec);
            double totalMemMb = memRec.Valid ? memRec.LastValue / (1024.0 * 1024.0) : 0.0;
            double gcMemMb = gcMemRec.Valid ? gcMemRec.LastValue / (1024.0 * 1024.0) : 0.0;

            report.AppendLine($"[{name}] MainThread={avgMainMs:F2}ms (max {maxMainMs:F2}ms, ~{avgFps:F1} FPS) | GC/Frame={avgGcB:F0} B (max {maxGcB} B) | DrawCalls={avgDraw:F0} | SetPass={avgSetPass:F0} | Batches={avgBatches:F0} | Tris={avgTris:F0} | TotalMem={totalMemMb:F1} MB | GCHeap={gcMemMb:F1} MB");
        }

        private static double Avg(ProfilerRecorder rec)
        {
            if (!rec.Valid || rec.Count == 0) return 0.0;
            double sum = 0.0;
            for (int i = 0; i < rec.Count; i++) sum += rec.GetSample(i).Value;
            return sum / rec.Count;
        }

        private static long Max(ProfilerRecorder rec)
        {
            if (!rec.Valid || rec.Count == 0) return 0;
            long best = long.MinValue;
            for (int i = 0; i < rec.Count; i++)
            {
                long v = rec.GetSample(i).Value;
                if (v > best) best = v;
            }
            return best == long.MinValue ? 0 : best;
        }

        [UnityTest]
        public IEnumerator Playtest_Stage4_ProfilerBenchmark_5Scenarios()
        {
            yield return LoadAndStart();

            GameSessionManager session = UnityEngine.Object.FindAnyObjectByType<GameSessionManager>();
            FirstPersonController fps = UnityEngine.Object.FindAnyObjectByType<FirstPersonController>();
            PlayerSurvivalController player = UnityEngine.Object.FindAnyObjectByType<PlayerSurvivalController>();
            DayNightController dn = UnityEngine.Object.FindAnyObjectByType<DayNightController>();
            CampfireStation campfire = UnityEngine.Object.FindAnyObjectByType<CampfireStation>();
            ImpactVfxManager vfx = UnityEngine.Object.FindAnyObjectByType<ImpactVfxManager>();
            CraftingInventoryPanel craftPanel = UnityEngine.Object.FindAnyObjectByType<CraftingInventoryPanel>();
            RadialWheelController radialCtrl = UnityEngine.Object.FindAnyObjectByType<RadialWheelController>();
            WorldBadgeEventChannelSO wbEv = Resources.FindObjectsOfTypeAll<WorldBadgeEventChannelSO>()[0];
            ItemPreviewStageController previewStage = UnityEngine.Object.FindAnyObjectByType<ItemPreviewStageController>();

            var sb = new StringBuilder(1024);
            sb.AppendLine($"EmberIsle Stage 4 Profiler Benchmark | {DateTime.Now:yyyy-MM-dd HH:mm:ss} | Device={SystemInfo.graphicsDeviceName} ({SystemInfo.graphicsDeviceType}) | Res={Screen.width}x{Screen.height}");

            // S1: Forest Traversal
            dn.RestoreTime(1, 0.42f);
            fps.TeleportTo(new Vector3(0f, IslandTopology.SampleHeight(0f, -35f) + 0.5f, -35f));
            yield return SampleScenario("S1_ForestTraversal", sb, 15, 60);

            // S2: Harvest & VFX Burst
            int burstTick = 0;
            yield return SampleScenario("S2_HarvestVfxBurst", sb, 10, 60, () =>
            {
                burstTick++;
                if (burstTick % 12 == 0 && vfx != null)
                {
                    vfx.PlayImpact(ImpactVfxKind.WoodChips, fps.transform.position + fps.transform.forward * 2.2f + Vector3.up * 1.1f, Vector3.up);
                }
            });

            // S3: Night Base Fire, CookingPot & 1P Torch
            ItemDataSO torch = LoadItem("Torch");
            if (torch != null)
            {
                player.Inventory.SetSlotDirect(0, torch, 1, torch.maxDurability);
                player.SelectHotbar(0);
            }
            dn.RestoreTime(1, 0.94f);
            Vector3 firePos = campfire != null ? campfire.transform.position : new Vector3(3.5f, 2f, -92f);
            fps.TeleportTo(firePos + new Vector3(-2.6f, 0.5f, -3.2f));
            fps.transform.LookAt(new Vector3(firePos.x, fps.transform.position.y, firePos.z));
            yield return SampleScenario("S3_NightBaseFireCooking", sb, 15, 60);

            // S4: Blood Moon Siege (4 active ShadowStalkers)
            dn.RestoreTime(3, 0.95f);
            var spawnedStalkers = new List<GameObject>(4);
            GameObject stalkerTemplate = null;
            NightCreatureAI[] allAi = Resources.FindObjectsOfTypeAll<NightCreatureAI>();
            for (int i = 0; i < allAi.Length; i++)
            {
                if (allAi[i] != null && allAi[i].gameObject.name.Contains("ShadowStalker") && !allAi[i].gameObject.scene.IsValid())
                {
                    stalkerTemplate = allAi[i].gameObject;
                    break;
                }
            }
            if (stalkerTemplate != null)
            {
                for (int s = 0; s < 4; s++)
                {
                    float ang = s * Mathf.PI * 0.5f;
                    Vector3 sp = fps.transform.position + new Vector3(Mathf.Cos(ang) * 9f, 1.5f, Mathf.Sin(ang) * 9f);
                    sp.y = IslandTopology.SampleHeight(sp.x, sp.z) + 0.2f;
                    spawnedStalkers.Add(UnityEngine.Object.Instantiate(stalkerTemplate, sp, Quaternion.identity));
                }
            }
            yield return SampleScenario("S4_BloodMoonSiege", sb, 15, 60);
            for (int i = 0; i < spawnedStalkers.Count; i++) { if (spawnedStalkers[i] != null) UnityEngine.Object.Destroy(spawnedStalkers[i]); }

            // S5: UI 3D Preview + Radial Wheel + 3-Slot Cooking Card
            if (campfire != null && campfire.TryGetWorldBadge(out WorldBadgeSnapshot fireSnap) && wbEv != null)
            {
                wbEv.Raise(fireSnap);
            }
            session.SetInventoryOpen(true);
            craftPanel.SetActiveTab(true);
            craftPanel.SetFilter(CraftingInventoryPanel.RecipeFilterTab.All);
            yield return SampleScenario("S5_Ui3DPreviewCraft", sb, 15, 60, () =>
            {
                previewStage?.RotateManual(1.6f);
            });
            session.SetInventoryOpen(false);
            radialCtrl?.SetRadialOpenForTest(true, RadialWheelRingMode.HotbarTools);
            yield return SampleScenario("S5b_RadialWheelOpen", sb, 10, 45);
            radialCtrl?.SetRadialOpenForTest(false, RadialWheelRingMode.HotbarTools);
            wbEv?.Raise(new WorldBadgeSnapshot { visible = false });

            string outPath = GetReportPath();
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPath)));
            File.WriteAllText(outPath, sb.ToString());
            Debug.Log("[Stage4Benchmark]\n" + sb.ToString());

            Assert.IsEmpty(_errorLogs, "Errors occurred during Stage 4 Profiler benchmark.");
            Assert.IsEmpty(_shadowWarnings, "Shadow warnings occurred during Stage 4 Profiler benchmark.");
        }

        [UnityTest]
        public IEnumerator Playtest_Stage4_Extended3DayBloodMoonSoakTest()
        {
            yield return LoadAndStart();

            GameSessionManager session = UnityEngine.Object.FindAnyObjectByType<GameSessionManager>();
            FirstPersonController fps = UnityEngine.Object.FindAnyObjectByType<FirstPersonController>();
            PlayerSurvivalController player = UnityEngine.Object.FindAnyObjectByType<PlayerSurvivalController>();
            DayNightController dn = UnityEngine.Object.FindAnyObjectByType<DayNightController>();
            WeatherController weather = UnityEngine.Object.FindAnyObjectByType<WeatherController>();
            CampfireStation campfire = UnityEngine.Object.FindAnyObjectByType<CampfireStation>();
            RadialWheelController radialCtrl = UnityEngine.Object.FindAnyObjectByType<RadialWheelController>();
            SaveLoadManager saveMgr = UnityEngine.Object.FindAnyObjectByType<SaveLoadManager>();
            Assert.IsNotNull(session);
            Assert.IsNotNull(player);
            Assert.IsNotNull(dn);
            Assert.IsNotNull(saveMgr);

            ItemDataSO feast = LoadItem("SovereignOceanFeast");
            ItemDataSO rawMeat = LoadItem("RawMeat");
            ItemDataSO torch = LoadItem("Torch");
            Assert.IsNotNull(feast);
            Assert.IsNotNull(rawMeat);
            Assert.IsNotNull(torch);

            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            long startGcBytes = GC.GetTotalMemory(true);

            // Simulate 3 full day-night cycles including Blood Moon night 3 & weather shifts
            WeatherState[] wxCycle = { WeatherState.Clear, WeatherState.Rainstorm, WeatherState.CoastalMist, WeatherState.Ashfall, WeatherState.Clear };
            for (int day = 1; day <= 3; day++)
            {
                if (weather != null) weather.SetWeatherImmediate(wxCycle[(day - 1) % wxCycle.Length]);

                // Dawn -> Noon -> Dusk -> Night
                float[] phases = { 0.25f, 0.50f, 0.74f, 0.94f };
                for (int p = 0; p < phases.Length; p++)
                {
                    dn.RestoreTime(day, phases[p]);
                    if (p == 0 && day == 1)
                    {
                        player.Inventory.SetSlotDirect(2, torch, 1, torch.maxDurability);
                        player.Inventory.SetSlotDirect(3, feast, 3, 0f);
                        player.SelectHotbar(2);
                        player.Vitals.ApplyConsumable(feast, out _);
                        campfire?.ForcePlaceGrillItemForTest(0, rawMeat, 2f);
                    }
                    if (p == 2)
                    {
                        radialCtrl?.SetRadialOpenForTest(true, RadialWheelRingMode.HotbarTools);
                        yield return null;
                        radialCtrl?.CycleRing();
                        yield return null;
                        radialCtrl?.SetRadialOpenForTest(false, RadialWheelRingMode.HotbarTools);
                    }
                    if (day == 3 && p == 3)
                    {
                        Assert.IsTrue(dn.IsBloodMoon, "Day 3 night must trigger Blood Moon.");
                    }
                    for (int f = 0; f < 10; f++) yield return null;
                }
            }

            // QuickSave & QuickLoad state consistency check
            Vector3 savedPos = fps.transform.position;
            int savedFeastCount = player.Inventory.CountOf(feast);
            Assert.IsTrue(saveMgr.SaveGame(), "SaveGame must succeed during soak test.");
            dn.RestoreTime(1, 0.28f);
            fps.TeleportTo(savedPos + new Vector3(4f, 0f, 4f));
            yield return null;
            Assert.IsTrue(saveMgr.LoadGame(), "LoadGame must succeed during soak test.");
            yield return null;
            Assert.AreEqual(3, dn.CurrentDay, "Day count must restore after soak LoadGame.");
            Assert.AreEqual(savedFeastCount, player.Inventory.CountOf(feast), "Inventory count must restore after soak QuickLoad.");

            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            long endGcBytes = GC.GetTotalMemory(true);
            double growthMb = (endGcBytes - startGcBytes) / (1024.0 * 1024.0);
            Debug.Log($"[Stage4SoakTest] 3-Day Blood Moon soak complete. GC heap delta: {growthMb:+0.00;-0.00} MB");

            Assert.Less(growthMb, 24.0, $"Unexpected managed memory growth over 3-day soak test: {growthMb:F2} MB");
            Assert.IsEmpty(_errorLogs, "Console errors logged during 3-day soak test.");
            Assert.IsEmpty(_shadowWarnings, "Shadow warnings logged during 3-day soak test.");
        }
    }
}
