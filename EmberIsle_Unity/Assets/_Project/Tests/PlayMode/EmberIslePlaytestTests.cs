using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using EmberIsle.Core;
using EmberIsle.Gameplay;

namespace EmberIsle.Tests.PlayMode
{
    public sealed class EmberIslePlaytestTests
    {
        private static string GetScreenshotDir()
        {
            string envDir = System.Environment.GetEnvironmentVariable("EMBERISLE_PLAYTEST_DIR");
            if (!string.IsNullOrWhiteSpace(envDir)) return envDir;
            return Path.Combine(Application.temporaryCachePath, "EmberIsle_PlaytestShots");
        }

        private readonly List<string> _errorLogs = new List<string>();
        private readonly List<string> _shadowWarnings = new List<string>();

        [SetUp]
        public void Setup()
        {
            _errorLogs.Clear();
            _shadowWarnings.Clear();
            Application.logMessageReceived += OnLogReceived;
        }

        [TearDown]
        public void TearDown()
        {
            Application.logMessageReceived -= OnLogReceived;
        }

        private void OnLogReceived(string condition, string stackTrace, LogType type)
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

        private static IEnumerator LoadSceneAndStartSession()
        {
            SceneManager.LoadScene("EmberIsle_Main");
            yield return null;
            yield return null;

            GameSessionManager session = Object.FindAnyObjectByType<GameSessionManager>();
            Assert.IsNotNull(session, "GameSessionManager must exist in EmberIsle_Main.");
            session.ResumeGame();
            yield return new WaitForSeconds(0.15f);
        }

        private static bool TryRaycastTerrain(MeshCollider terrainCol, float x, float z, out RaycastHit hit)
        {
            if (terrainCol != null && terrainCol.Raycast(new Ray(new Vector3(x, 150f, z), Vector3.down), out hit, 300f))
            {
                return true;
            }
            hit = default;
            return false;
        }

        private static float GetLowestRendererMinY(GameObject go)
        {
            Renderer[] rends = go.GetComponentsInChildren<Renderer>();
            float minY = float.PositiveInfinity;
            for (int i = 0; i < rends.Length; i++)
            {
                if (rends[i] == null || rends[i] is ParticleSystemRenderer) continue;
                if (rends[i].bounds.min.y < minY) minY = rends[i].bounds.min.y;
            }
            return minY;
        }

        private static void CaptureCameraPng(Camera cam, string fileName)
        {
            if (cam == null || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
            string outDir = GetScreenshotDir();
            Directory.CreateDirectory(outDir);
            string outPath = Path.Combine(outDir, fileName);

            int width = 1280;
            int height = 720;
            RenderTexture rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            RenderTexture prevTarget = cam.targetTexture;
            RenderTexture prevActive = RenderTexture.active;
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGB24, false);

            try
            {
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply();
                File.WriteAllBytes(outPath, tex.EncodeToPNG());
            }
            finally
            {
                cam.targetTexture = prevTarget;
                RenderTexture.active = prevActive;
                Object.Destroy(tex);
                rt.Release();
                Object.Destroy(rt);
            }
        }

        [UnityTest]
        public IEnumerator Playtest_PlayerStandsStablyOnBeach_AndSwimsWithoutLaunching()
        {
            yield return LoadSceneAndStartSession();

            FirstPersonController fps = Object.FindAnyObjectByType<FirstPersonController>();
            Assert.IsNotNull(fps, "FirstPersonController missing.");

            float minBeachY = float.PositiveInfinity;
            float maxBeachY = float.NegativeInfinity;
            float elapsed = 0f;
            while (elapsed < 1.5f)
            {
                float y = fps.transform.position.y;
                if (y < minBeachY) minBeachY = y;
                if (y > maxBeachY) maxBeachY = y;
                elapsed += Time.deltaTime;
                yield return null;
            }

            Assert.GreaterOrEqual(minBeachY, 1.0f, $"Player sank below Castaway Cove beach (minY={minBeachY:F3}).");
            Assert.LessOrEqual(maxBeachY, 3.0f, $"Player bounced/launched into the sky on beach spawn (maxY={maxBeachY:F3}).");
            Assert.IsFalse(fps.IsSwimming, "Player should not be swimming at Castaway Cove beach spawn.");

            Camera cam = Camera.main;
            if (cam != null)
            {
                cam.transform.LookAt(new Vector3(3.5f, 1.8f, -92f));
                CaptureCameraPng(cam, "playtest_beach_spawn.png");
            }

            // Teleport to south coastal ocean water and confirm stable buoyancy without sky-launch
            fps.TeleportTo(new Vector3(0f, -1.2f, -155f));
            yield return null;

            float minSwimY = float.PositiveInfinity;
            float maxSwimY = float.NegativeInfinity;
            elapsed = 0f;
            while (elapsed < 1.5f)
            {
                float y = fps.transform.position.y;
                if (y < minSwimY) minSwimY = y;
                if (y > maxSwimY) maxSwimY = y;
                elapsed += Time.deltaTime;
                yield return null;
            }

            Assert.IsTrue(fps.IsSwimming, "Player should detect swimming in coastal ocean.");
            Assert.GreaterOrEqual(minSwimY, -2.5f, $"Player sank beneath seafloor while swimming (minSwimY={minSwimY:F3}).");
            Assert.LessOrEqual(maxSwimY, 0.4f, $"Player launched upward out of ocean water (maxSwimY={maxSwimY:F3}).");
            Assert.IsEmpty(_errorLogs, "Console errors logged during beach/swim playtest.");
            Assert.IsEmpty(_shadowWarnings, "Shadow atlas warnings logged during beach/swim playtest.");
        }

        [UnityTest]
        public IEnumerator Playtest_AllWorldNodesItemsCratesAndCreatures_AreGroundedOnTerrain()
        {
            yield return LoadSceneAndStartSession();
            yield return new WaitForSeconds(0.5f);

            GameObject terrainGo = GameObject.Find("EmberIsle_Terrain");
            Assert.IsNotNull(terrainGo, "EmberIsle_Terrain missing.");
            MeshCollider terrainCol = terrainGo.GetComponent<MeshCollider>();
            Assert.IsNotNull(terrainCol, "EmberIsle_Terrain MeshCollider missing.");

            // Verify 6-region terrain elevation sanity (never -600m)
            Assert.IsTrue(TryRaycastTerrain(terrainCol, 0f, -95f, out RaycastHit coveHit));
            Assert.That(coveHit.point.y, Is.InRange(1.0f, 3.0f), $"Castaway Cove height out of range: {coveHit.point.y}");
            Assert.IsTrue(TryRaycastTerrain(terrainCol, -5f, -10f, out RaycastHit pinesHit));
            Assert.GreaterOrEqual(pinesHit.point.y, 2.0f, $"Whispering Pines height too low: {pinesHit.point.y}");
            Assert.IsTrue(TryRaycastTerrain(terrainCol, 92f, 82f, out RaycastHit cliffsHit));
            Assert.GreaterOrEqual(cliffsHit.point.y, 11.0f, $"Signal Cliffs plateau height too low: {cliffsHit.point.y}");
            Assert.IsTrue(TryRaycastTerrain(terrainCol, -88f, 92f, out RaycastHit calderaHit));
            Assert.GreaterOrEqual(calderaHit.point.y, 6.0f, $"Ashen Caldera height too low: {calderaHit.point.y}");
            Assert.IsTrue(TryRaycastTerrain(terrainCol, -102f, -8f, out RaycastHit lagoonHit));
            Assert.Less(lagoonHit.point.y, 0f, $"Emerald Lagoon basin should be underwater: {lagoonHit.point.y}");

            // Grounding audit: all ResourceNodes
            ResourceNode[] nodes = Object.FindObjectsByType<ResourceNode>();
            Assert.GreaterOrEqual(nodes.Length, 100, "Expected populated resource nodes across the island.");
            foreach (ResourceNode node in nodes)
            {
                Vector3 pos = node.transform.position;
                Assert.IsTrue(TryRaycastTerrain(terrainCol, pos.x, pos.z, out RaycastHit hit), $"No terrain under node {node.name} at {pos}");
                float dy = Mathf.Abs(pos.y - hit.point.y);
                Assert.LessOrEqual(dy, 0.18f, $"ResourceNode {node.name} pivot floats/sinks excessively (dy={dy:F3}) at {pos}");

                float visMinY = GetLowestRendererMinY(node.gameObject);
                Assert.LessOrEqual(visMinY - hit.point.y, 0.08f, $"ResourceNode {node.name} mesh base hovers above terrain (gap={visMinY - hit.point.y:F3}) at {pos}");
            }

            // Grounding audit: WorldItemPickups
            WorldItemPickup[] pickups = Object.FindObjectsByType<WorldItemPickup>();
            Assert.GreaterOrEqual(pickups.Length, 5, "Expected beach/cliff world pickups.");
            foreach (WorldItemPickup pickup in pickups)
            {
                Vector3 pos = pickup.transform.position;
                Assert.IsTrue(TryRaycastTerrain(terrainCol, pos.x, pos.z, out RaycastHit hit), $"No terrain under pickup {pickup.name}");
                float visMinY = GetLowestRendererMinY(pickup.gameObject);
                float gap = visMinY - hit.point.y;
                Assert.LessOrEqual(gap, 0.14f, $"WorldItemPickup {pickup.name} floats above ground (gap={gap:F3}) at {pos}");
                Assert.GreaterOrEqual(gap, -0.25f, $"WorldItemPickup {pickup.name} fell through terrain (gap={gap:F3}) at {pos}");
            }

            // Grounding audit: LootCrates
            LootCrateInteractable[] crates = Object.FindObjectsByType<LootCrateInteractable>();
            Assert.GreaterOrEqual(crates.Length, 5);
            foreach (LootCrateInteractable crate in crates)
            {
                Vector3 pos = crate.transform.position;
                Assert.IsTrue(TryRaycastTerrain(terrainCol, pos.x, pos.z, out RaycastHit hit), $"No terrain under crate {crate.name}");
                float visMinY = GetLowestRendererMinY(crate.gameObject);
                Assert.LessOrEqual(visMinY - hit.point.y, 0.10f, $"LootCrate {crate.name} hovers (gap={visMinY - hit.point.y:F3})");
            }

            // Grounding audit: AncientBraziers
            AncientBrazierInteractable[] braziers = Object.FindObjectsByType<AncientBrazierInteractable>();
            Assert.GreaterOrEqual(braziers.Length, 4);
            foreach (AncientBrazierInteractable brazier in braziers)
            {
                Vector3 pos = brazier.transform.position;
                Assert.IsTrue(TryRaycastTerrain(terrainCol, pos.x, pos.z, out RaycastHit hit), $"No terrain under brazier {brazier.name}");
                float visMinY = GetLowestRendererMinY(brazier.gameObject);
                Assert.LessOrEqual(visMinY - hit.point.y, 0.05f, $"AncientBrazier {brazier.name} hovers above terrain.");
            }

            // Grounding audit: Journal/Conduit Relics
            JournalRelicInteractable[] relics = Object.FindObjectsByType<JournalRelicInteractable>();
            Assert.GreaterOrEqual(relics.Length, 4);
            foreach (JournalRelicInteractable relic in relics)
            {
                Vector3 pos = relic.transform.position;
                Assert.IsTrue(TryRaycastTerrain(terrainCol, pos.x, pos.z, out RaycastHit hit), $"No terrain under relic {relic.name}");
                float visMinY = GetLowestRendererMinY(relic.gameObject);
                Assert.LessOrEqual(visMinY - hit.point.y, 0.14f, $"JournalRelic {relic.name} hovers (gap={visMinY - hit.point.y:F3})");
            }

            // Grounding audit: Wild Boars
            NightCreatureAI[] creatures = Object.FindObjectsByType<NightCreatureAI>();
            Assert.GreaterOrEqual(creatures.Length, 10);
            foreach (NightCreatureAI creature in creatures)
            {
                Vector3 pos = creature.transform.position;
                Assert.IsTrue(TryRaycastTerrain(terrainCol, pos.x, pos.z, out RaycastHit hit), $"No terrain under creature {creature.name}");
                Assert.LessOrEqual(Mathf.Abs(pos.y - hit.point.y), 0.38f, $"Creature {creature.name} is ungrounded (pos.y={pos.y:F2}, terrain={hit.point.y:F2})");
            }

            // Capture Whispering Pines Watchtower & grounded forest view
            Camera cam = Camera.main;
            FirstPersonController fps = Object.FindAnyObjectByType<FirstPersonController>();
            if (cam != null && fps != null)
            {
                fps.TeleportTo(new Vector3(-18f, 4f, -26f));
                yield return null;
                cam.transform.LookAt(new Vector3(-10f, 3.8f, -15f));
                CaptureCameraPng(cam, "playtest_nodes_grounding.png");
            }

            Assert.IsEmpty(_errorLogs, "Console errors logged during grounding playtest.");
            Assert.IsEmpty(_shadowWarnings, "Shadow atlas warnings logged during grounding playtest.");
        }

        [UnityTest]
        public IEnumerator Playtest_CoreSurvivalLoop_SaveLoad_AndZeroConsoleErrors()
        {
            yield return LoadSceneAndStartSession();

            PlayerSurvivalController player = Object.FindAnyObjectByType<PlayerSurvivalController>();
            FirstPersonController fps = Object.FindAnyObjectByType<FirstPersonController>();
            WorldExplorationManager exploration = Object.FindAnyObjectByType<WorldExplorationManager>();
            SaveLoadManager saveLoad = Object.FindAnyObjectByType<SaveLoadManager>();

            Assert.IsNotNull(player);
            Assert.IsNotNull(fps);
            Assert.IsNotNull(exploration);
            Assert.IsNotNull(saveLoad);

            // 1. Starter kit check
            Assert.IsNotNull(player.ActiveHeldItem, "Player should start holding a starter tool (StoneAxe).");

            // 2. Drink from FreshwaterSpring
            player.Vitals.AddThirst(-35f);
            float loweredThirst = player.Vitals.Thirst;
            FreshwaterSpringInteractable spring = Object.FindAnyObjectByType<FreshwaterSpringInteractable>();
            Assert.IsNotNull(spring);
            spring.Interact(player);
            Assert.Greater(player.Vitals.Thirst, loweredThirst, "FreshwaterSpring should replenish Thirst.");

            // 3. Open LootCrate
            LootCrateInteractable crate = Object.FindAnyObjectByType<LootCrateInteractable>();
            Assert.IsNotNull(crate);
            Assert.IsTrue(crate.CanInteract(player));
            crate.Interact(player);
            Assert.IsFalse(crate.CanInteract(player), "Opened crate should become looted.");

            // 4. Harvest ResourceNode without errors
            ResourceNode node = Object.FindAnyObjectByType<ResourceNode>();
            Assert.IsNotNull(node);
            node.ApplyDamage(120f, node.transform.position, Vector3.up, player.ActiveHeldItem);
            yield return null;

            // 5. Region discovery on Signal Cliffs + Save/Load roundtrip
            fps.TeleportTo(new Vector3(96f, 20f, 78f));
            yield return new WaitForSeconds(0.35f);
            Assert.AreEqual(RegionId.SignalCliffs, exploration.CurrentRegion, "Region tracker should detect Signal Cliffs.");
            Assert.GreaterOrEqual(exploration.DiscoveredCount, 2, "DiscoveredCount should increment after visiting Signal Cliffs.");

            Assert.IsTrue(saveLoad.SaveGame(), "SaveGame() should succeed.");
            fps.TeleportTo(new Vector3(0f, 2f, -95f));
            yield return null;
            Assert.IsTrue(saveLoad.LoadGame(), "LoadGame() should succeed.");
            yield return new WaitForSeconds(0.15f);

            Assert.Greater(player.transform.position.y, 10.0f, "Loaded player should return stably to Signal Cliffs plateau.");
            Assert.IsEmpty(_errorLogs, "Console errors logged during core loop & save/load playtest.");
            Assert.IsEmpty(_shadowWarnings, "Shadow atlas warnings logged during core loop & save/load playtest.");
        }
    }
}
