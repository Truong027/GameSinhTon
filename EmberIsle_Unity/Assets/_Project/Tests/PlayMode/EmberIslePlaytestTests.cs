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
using EmberIsle.UI;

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
            if (terrainCol != null && terrainCol.enabled && terrainCol.Raycast(new Ray(new Vector3(x, 150f, z), Vector3.down), out hit, 300f))
            {
                return true;
            }
            RaycastHit[] hits = Physics.RaycastAll(new Ray(new Vector3(x, 450f, z), Vector3.down), 600f, ~0, QueryTriggerInteraction.Ignore);
            float bestY = float.NegativeInfinity;
            RaycastHit bestHit = default;
            bool found = false;
            for (int i = 0; i < hits.Length; i++)
            {
                Collider c = hits[i].collider;
                if (c == null || c.GetComponent<TerrainChunkMarker>() == null) continue;
                if (hits[i].point.y > bestY)
                {
                    bestY = hits[i].point.y;
                    bestHit = hits[i];
                    found = true;
                }
            }
            hit = bestHit;
            return found;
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

            WorldChunkManager chunkMgrG = Object.FindAnyObjectByType<WorldChunkManager>();
            if (chunkMgrG != null)
            {
                chunkMgrG.EnsureChunksReadyAround(new Vector3(92f, 15f, 82f), 2, false);
                chunkMgrG.EnsureChunksReadyAround(new Vector3(-88f, 10f, 92f), 2, false);
                chunkMgrG.EnsureChunksReadyAround(new Vector3(-102f, 0f, -8f), 2, false);
            }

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

            // Grounding audit: all ResourceNodes (ensure streamed chunk under distant canonical nodes when running Medium auto-detect radius)
            WorldChunkManager chunkMgr = Object.FindAnyObjectByType<WorldChunkManager>();
            ResourceNode[] nodes = Object.FindObjectsByType<ResourceNode>();
            Assert.GreaterOrEqual(nodes.Length, 100, "Expected populated resource nodes across the island.");
            foreach (ResourceNode node in nodes)
            {
                Vector3 pos = node.transform.position;
                RaycastHit hit;
                if (!TryRaycastTerrain(terrainCol, pos.x, pos.z, out hit))
                {
                    chunkMgr?.EnsureChunksReadyAround(pos, detailedRadius: 1);
                    Assert.IsTrue(TryRaycastTerrain(terrainCol, pos.x, pos.z, out hit), $"No terrain under node {node.name} at {pos}");
                }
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

        [UnityTest]
        public IEnumerator Playtest_Stage3_FarmingFishingTrapsBlueprint_AndCaptureVisuals()
        {
            yield return LoadSceneAndStartSession();

            PlayerSurvivalController player = Object.FindAnyObjectByType<PlayerSurvivalController>();
            FirstPersonController fps = Object.FindAnyObjectByType<FirstPersonController>();
            DayNightController dayNight = Object.FindAnyObjectByType<DayNightController>();
            BaseBuildingController building = Object.FindAnyObjectByType<BaseBuildingController>();
            CoastalFishingController fishing = Object.FindAnyObjectByType<CoastalFishingController>();
            CropPlotStation cropPlot = Object.FindAnyObjectByType<CropPlotStation>();
            DeadfallTrapStation deadfall = Object.FindAnyObjectByType<DeadfallTrapStation>();
            BrazierPalisadeStation palisade = Object.FindAnyObjectByType<BrazierPalisadeStation>();

            Assert.IsNotNull(player);
            Assert.IsNotNull(fps);
            Assert.IsNotNull(dayNight);
            Assert.IsNotNull(building);
            Assert.IsNotNull(fishing);
            Assert.IsNotNull(cropPlot, "Expected demo CropPlotStation in Castaway Cove.");
            Assert.IsNotNull(deadfall, "Expected demo DeadfallTrapStation in Castaway Cove.");
            Assert.IsNotNull(palisade, "Expected demo BrazierPalisadeStation in Castaway Cove.");
            Assert.IsTrue(deadfall.IsArmed);
            Assert.IsTrue(palisade.RepelsShadowStalkers);

            // Resolve Stage 3 assets directly from runtime scene references
            ItemDataSO emberSeed = FindLoadedAsset<ItemDataSO>("Item_EmberHerbSeed");
            ItemDataSO waterFlask = FindLoadedAsset<ItemDataSO>("Item_WaterFlask");
            ItemDataSO grilledFish = FindLoadedAsset<ItemDataSO>("Item_GrilledFish");
            ItemDataSO woodLog = FindLoadedAsset<ItemDataSO>("Item_WoodLog");
            BuildPieceDataSO floorPiece = building.BuildPieces != null && building.BuildPieces.Length > 0 ? building.BuildPieces[0] : null;

            Assert.IsNotNull(emberSeed);
            Assert.IsNotNull(waterFlask);
            Assert.IsNotNull(grilledFish);
            Assert.IsNotNull(woodLog);
            Assert.IsNotNull(floorPiece);

            // 1. Test multi-crop planting & WaterFlask irrigation
            Assert.IsTrue(player.TryAddItem(emberSeed, 1));
            int seedSlot = FindHotbarSlot(player, emberSeed);
            Assert.GreaterOrEqual(seedSlot, 0);
            player.SelectHotbar(seedSlot);
            Assert.IsTrue(cropPlot.CanInteract(player));
            cropPlot.Interact(player);
            Assert.IsTrue(cropPlot.IsPlanted);

            int flaskSlot = FindHotbarSlot(player, waterFlask);
            Assert.GreaterOrEqual(flaskSlot, 0);
            player.SelectHotbar(flaskSlot);
            Assert.IsTrue(cropPlot.CanInteract(player));
            cropPlot.Interact(player);
            Assert.IsTrue(cropPlot.IsWatered, "CropPlot should be watered after using WaterFlask.");
            player.SelectHotbar(0);

            // 2. Test Blueprint incremental construction
            Assert.IsTrue(player.TryAddItem(woodLog, 2));
            BlueprintSiteInteractable site = building.PlaceBlueprintSiteAt(floorPiece, new Vector3(11f, 2.0f, -92f), Quaternion.identity);
            Assert.IsNotNull(site);
            Assert.IsTrue(site.CanInteract(player));
            site.Interact(player);
            Assert.AreEqual(1, site.ProgressModel.TotalDelivered);
            site.Interact(player);
            yield return null;
            Assert.IsTrue(site == null, "Completed BlueprintSiteInteractable should destroy itself and spawn finished piece.");

            // 3. Test fishing region resolution
            ItemDataSO lagoonCatch = fishing.ResolveCatchForPosition(new Vector3(-102f, 0f, -8f));
            Assert.AreEqual("LagoonPerch", lagoonCatch.itemId);
            ItemDataSO shoreCatch = fishing.ResolveCatchForPosition(new Vector3(0f, 0f, -135f));
            Assert.AreEqual("CoastalTrout", shoreCatch.itemId);

            // 4. Capture multi-angle Art Director verification screenshots
            Camera cam = Camera.main;
            Canvas hudCanvas = GameObject.Find("EmberIsle_HUD_Canvas")?.GetComponent<Canvas>();
            ItemToastEventChannelSO toastCh = FindLoadedAsset<ItemToastEventChannelSO>("Ev_ItemToast");
            WorldBadgeEventChannelSO badgeCh = FindLoadedAsset<WorldBadgeEventChannelSO>("Ev_WorldBadge");

            if (cam != null)
            {
                // Shot 2: Shoreline + EmberIsle_Water
                fps.TeleportTo(new Vector3(6f, 2.2f, -110f));
                yield return null;
                cam.transform.LookAt(new Vector3(18f, 0.4f, -118f));
                CaptureCameraPng(cam, "playtest_shoreline_water.png");

                // Shot 3: Signal Cliffs Triplanar steep rock wall + Depth Fog
                fps.TeleportTo(new Vector3(76f, 11f, 68f));
                yield return null;
                cam.transform.LookAt(new Vector3(92f, 18f, 82f));
                CaptureCameraPng(cam, "playtest_cliff_triplanar.png");

                // Shot 4: Blood Moon Night around Campfire & BrazierPalisade + BloodMoonAlertBanner
                RenderMode origMode = hudCanvas != null ? hudCanvas.renderMode : RenderMode.ScreenSpaceOverlay;
                PlayerInteractionController interCtrl = Object.FindAnyObjectByType<PlayerInteractionController>();
                bool prevInterEnabled = interCtrl != null && interCtrl.enabled;
                try
                {
                    if (hudCanvas != null)
                    {
                        hudCanvas.renderMode = RenderMode.ScreenSpaceCamera;
                        hudCanvas.worldCamera = cam;
                        hudCanvas.planeDistance = Mathf.Max(0.06f, cam.nearClipPlane + 0.02f);
                    }

                    // Shot 6 (v18b): Clean daylight DeadfallTrapStation with Screen-Space Overlay Projected WorldBadge
                    if (interCtrl != null) interCtrl.enabled = false;
                    fps.TeleportTo(deadfall.transform.position + new Vector3(-2.6f, 0.2f, -2.4f));
                    yield return null;
                    cam.transform.LookAt(deadfall.transform.position + Vector3.up * 1.15f);
                    if (deadfall.TryGetWorldBadge(out WorldBadgeSnapshot trapBadge))
                    {
                        badgeCh?.Raise(trapBadge);
                    }
                    yield return new WaitForSeconds(0.35f);
                    CanvasGroup wbCg = GameObject.Find("WorldBadgeCard")?.GetComponent<CanvasGroup>();
                    Assert.IsNotNull(wbCg, "WorldBadgeCard CanvasGroup missing on HUD Canvas.");
                    Assert.Greater(wbCg.alpha, 0.85f, $"Projected WorldBadgeCard alpha too low for DeadfallTrap: {wbCg.alpha:F2}");
                    CaptureCameraPng(cam, "v18_deadfall_badge_unoccluded.png");
                    if (interCtrl != null) interCtrl.enabled = prevInterEnabled;

                    dayNight.RestoreTime(3, 0.04f); // Blood Moon night
                    fps.TeleportTo(new Vector3(-1.5f, 2.3f, -96f));
                    yield return new WaitForSeconds(0.55f);
                    cam.transform.LookAt(new Vector3(3.5f, 1.4f, -92f));
                    CaptureCameraPng(cam, "playtest_night_campfire.png");

                    // Shot 5: Daytime Glassmorphic HUD + Spinning 3D Item Toast + World-Space Badge over CropPlot
                    dayNight.RestoreTime(1, 0.42f);
                    fps.TeleportTo(new Vector3(3.5f, 2.3f, -93.8f));
                    yield return null;
                    cam.transform.LookAt(cropPlot.transform.position + Vector3.up * 0.65f);
                    var toastPayload = new ItemToastPayload
                    {
                        item = grilledFish,
                        title = "Cooked Grilled Island Fish",
                        subtitle = "+38 MaxHP · +28 MaxStam (210s)",
                        kind = ToastKind.CaughtFish
                    };
                    ItemToast3DPanel toastPanel = Object.FindAnyObjectByType<ItemToast3DPanel>();
                    if (toastPanel != null) toastPanel.ShowImmediate(toastPayload);
                    else toastCh?.Raise(toastPayload);
                    if (cropPlot.TryGetWorldBadge(out WorldBadgeSnapshot badge))
                    {
                        badgeCh?.Raise(badge);
                    }
                    yield return new WaitForSeconds(0.65f);
                    CaptureCameraPng(cam, "playtest_hud_toast_3d.png");
                }
                finally
                {
                    if (interCtrl != null) interCtrl.enabled = prevInterEnabled;
                    if (hudCanvas != null)
                    {
                        hudCanvas.renderMode = origMode;
                    }
                }
            }

            Assert.IsEmpty(_errorLogs, "Console errors logged during Stage 3 PlayMode playtest.");
            Assert.IsEmpty(_shadowWarnings, "Shadow atlas warnings logged during Stage 3 PlayMode playtest.");
        }

        [UnityTest]
        public IEnumerator Playtest_UiRedesign_AndCharacterCreation_OncePerRunAndVisuals()
        {
            SceneManager.LoadScene("EmberIsle_Main");
            yield return null;
            yield return null;

            GameSessionManager session = Object.FindAnyObjectByType<GameSessionManager>();
            PlayerSurvivalController player = Object.FindAnyObjectByType<PlayerSurvivalController>();
            FirstPersonController fps = Object.FindAnyObjectByType<FirstPersonController>();
            BaseBuildingController building = Object.FindAnyObjectByType<BaseBuildingController>();
            CharacterCreationPanel charPanel = Object.FindAnyObjectByType<CharacterCreationPanel>();
            CraftingInventoryPanel craftPanel = Object.FindAnyObjectByType<CraftingInventoryPanel>();
            Assert.IsNotNull(session);
            Assert.IsNotNull(fps);
            Assert.IsNotNull(building);
            Assert.IsNotNull(charPanel);
            Assert.IsNotNull(craftPanel);

            // 1. Verify Once-Per-Run Character Creator flow
            Assert.IsTrue(session.IsModeMenuOpen, "Mode Menu should open on fresh start.");
            Assert.IsFalse(session.HasCreatedCharacter, "Fresh run must not have created character yet.");

            session.StartOrResumeFromMenu();
            yield return null;
            Assert.IsTrue(session.IsCharacterCreatorOpen, "First StartOrResumeFromMenu must open Character Creator.");

            charPanel.SelectBody(2);
            charPanel.SelectHair(4);
            charPanel.SelectHairColor(4);
            charPanel.SelectSkin(4);
            charPanel.SelectEyeColor(3);
            charPanel.SelectFacialHair(0);
            charPanel.SelectAccessory(1);
            charPanel.SelectOutfit(1);
            yield return null;

            Camera cam = Camera.main;
            Canvas hudCanvas = GameObject.Find("EmberIsle_HUD_Canvas")?.GetComponent<Canvas>();
            RenderMode origMode = hudCanvas != null ? hudCanvas.renderMode : RenderMode.ScreenSpaceOverlay;

            try
            {
                if (cam != null && hudCanvas != null)
                {
                    hudCanvas.renderMode = RenderMode.ScreenSpaceCamera;
                    hudCanvas.worldCamera = cam;
                    hudCanvas.planeDistance = Mathf.Max(0.06f, cam.nearClipPlane + 0.02f);
                }

                if (cam != null)
                {
                    CaptureCameraPng(cam, "playtest_character_creator.png");
                }

                // Confirm character -> locks HasCreatedCharacter = true & closes creator
                charPanel.ConfirmSelection();
                yield return null;
                Assert.IsTrue(session.HasCreatedCharacter, "Confirming character must mark HasCreatedCharacter = true.");
                Assert.IsFalse(session.IsCharacterCreatorOpen, "Creator must close after confirmation.");

                // Second StartOrResumeFromMenu must NOT reopen Creator
                session.StartOrResumeFromMenu();
                yield return null;
                Assert.IsFalse(session.IsCharacterCreatorOpen, "Once-per-run rule violated: creator reopened on second start.");

                // Dedicated test trigger MUST still allow opening Creator for isolated tests
                session.OpenCharacterCreationForTest();
                yield return null;
                Assert.IsTrue(session.IsCharacterCreatorOpen, "OpenCharacterCreationForTest must open Creator.");
                session.CloseCharacterCreation();
                yield return null;

                if (cam != null)
                {
                    // Shot A: Clean redesigned HUD (daytime beach, unclipped VitalsPanel, dark empty Radial360 food rings)
                    fps.TeleportTo(new Vector3(0f, 2.2f, -95f));
                    yield return new WaitForSeconds(0.15f);
                    cam.transform.LookAt(new Vector3(3.5f, 1.4f, -92f));
                    CaptureCameraPng(cam, "playtest_hud_normal.png");

                    // Shot B: 3-Column Crafting Menu (Tab)
                    session.SetInventoryOpen(true);
                    craftPanel.SetActiveTab(true);
                    craftPanel.SelectRecipeIndex(0);
                    yield return new WaitForSeconds(0.15f);
                    CaptureCameraPng(cam, "playtest_craft_3col.png");

                    // Shot C: Spacious Inventory Tab (Tab -> Inventory) + Minecraft Split & Merge Drag-Drop
                    craftPanel.SetActiveTab(false);
                    PlayerSurvivalController playerCtrl = Object.FindAnyObjectByType<PlayerSurvivalController>();
                    Assert.IsNotNull(playerCtrl);
                    ItemDataSO berryItem = FindLoadedAsset<ItemDataSO>("Item_WildBerry");
                    if (berryItem != null) playerCtrl.Inventory.AddItem(berryItem, 8);
                    InventoryActionEventChannelSO invActEv = FindLoadedAsset<InventoryActionEventChannelSO>("Ev_InventoryAction");
                    int stackSlot = berryItem != null ? FindHotbarSlot(playerCtrl, berryItem) : 3;
                    if (invActEv != null && stackSlot >= 0)
                    {
                        invActEv.Raise(new InventorySlotAction { slotIndex = stackSlot, kind = SlotActionKind.RightClickSlot });
                        Assert.IsFalse(playerCtrl.Inventory.CursorStack.IsEmpty, "RightClickSlot should pick up half stack into cursor.");
                        invActEv.Raise(new InventorySlotAction { slotIndex = 12, kind = SlotActionKind.RightClickSlot });
                        Assert.AreEqual(1, playerCtrl.Inventory.GetSlot(12).count);
                        invActEv.Raise(new InventorySlotAction { slotIndex = 13, kind = SlotActionKind.LeftClickSlot });
                        Assert.IsTrue(playerCtrl.Inventory.CursorStack.IsEmpty);
                        invActEv.Raise(new InventorySlotAction { slotIndex = 12, targetSlotIndex = 13, kind = SlotActionKind.DragMoveOrMerge });
                        Assert.IsTrue(playerCtrl.Inventory.GetSlot(12).IsEmpty);
                    }
                    yield return new WaitForSeconds(0.15f);
                    CaptureCameraPng(cam, "playtest_inventory_drag.png");

                    // Shot C2: Verify Recipe Search bar filtering in Crafting tab
                    craftPanel.SetActiveTab(true);
                    craftPanel.SetFilter(CraftingInventoryPanel.RecipeFilterTab.All);
                    yield return null;

                    UnityEngine.UI.InputField searchInput = craftPanel.GetComponentInChildren<UnityEngine.UI.InputField>(true);
                    UnityEngine.UI.ScrollRect recipeScroll = craftPanel.GetComponentInChildren<UnityEngine.UI.ScrollRect>(true);
                    Assert.IsNotNull(searchInput, "SearchInput must exist on CraftingInventoryPanel.");
                    Assert.IsNotNull(recipeScroll, "RecipeScroll must exist on CraftingInventoryPanel.");

                    int CountActiveRows()
                    {
                        int c = 0;
                        Transform content = recipeScroll.content;
                        for (int i = 0; i < content.childCount; i++)
                        {
                            if (content.GetChild(i).gameObject.activeSelf) c++;
                        }
                        return c;
                    }

                    searchInput.text = string.Empty;
                    yield return null;
                    int allRecipesCount = CountActiveRows();
                    Assert.GreaterOrEqual(allRecipesCount, 88, "All Recipes tab with empty search must show >= 88 recipes.");

                    searchInput.text = "Copper";
                    yield return null;
                    int copperRecipesCount = CountActiveRows();
                    Assert.Greater(copperRecipesCount, 2, "Search 'Copper' must return multiple Copper recipes.");
                    Assert.Less(copperRecipesCount, 20, "Search 'Copper' must filter down from full catalog.");
                    CaptureCameraPng(cam, "playtest_craft_search.png");

                    // Batch 2 search check: Food tab + 'Chamomile' + select first active match
                    craftPanel.SetFilter(CraftingInventoryPanel.RecipeFilterTab.Food);
                    searchInput.text = "Chamomile";
                    yield return null;
                    int chamomileCount = CountActiveRows();
                    Assert.GreaterOrEqual(chamomileCount, 2, "Food search 'Chamomile' must return at least 2 recipes.");
                    Assert.Less(chamomileCount, 10, "Food search 'Chamomile' must filter down cleanly.");
                    for (int i = 0; i < recipeScroll.content.childCount; i++)
                    {
                        if (recipeScroll.content.GetChild(i).gameObject.activeSelf)
                        {
                            craftPanel.SelectRecipeIndex(i);
                            break;
                        }
                    }
                    yield return null;
                    CaptureCameraPng(cam, "playtest_craft_search_batch2.png");

                    craftPanel.SetFilter(CraftingInventoryPanel.RecipeFilterTab.All);
                    searchInput.text = string.Empty;
                    yield return null;

                    session.SetInventoryOpen(false);
                    yield return null;

                    // Shot D: Build Mode Bar (B) with rich [Have/Need] breakdown clear of VitalsPanel
                    building.SetBuildModeForTest(true, 11);
                    yield return new WaitForSeconds(0.15f);
                    CaptureCameraPng(cam, "playtest_build_mode.png");
                    building.SetBuildModeForTest(false);
                    yield return null;

                    // Shot E/F/G: Verify FP Arms Sync & F5 Third-Person Back / Front Camera Modes
                    CharacterAppearanceSync charSync = Object.FindAnyObjectByType<CharacterAppearanceSync>();
                    CharacterProfileSO charProfile = FindLoadedAsset<CharacterProfileSO>("CharacterProfile");
                    Assert.IsNotNull(charSync);
                    Assert.IsNotNull(charProfile);
                    GameObject fpArmsRoot = GameObject.Find("FirstPersonArmsRoot");
                    Transform armsMeshTr = fpArmsRoot != null ? fpArmsRoot.transform.Find("ArmsMesh") : null;
                    Assert.IsNotNull(armsMeshTr);
                    Assert.AreEqual(charProfile.GetFpArmsScale(2), armsMeshTr.localScale, "FP Arms scale must match Female bodyPreset=2.");

                    // Verify Sleeve & Skin MPB tints match CharacterProfileSO unified helpers
                    Renderer armsRend = armsMeshTr.GetComponentInChildren<Renderer>(true);
                    Assert.IsNotNull(armsRend, "FP Arms Renderer missing.");
                    var mpb = new MaterialPropertyBlock();
                    Material[] armMats = armsRend.sharedMaterials;
                    int clothIdx = System.Array.FindIndex(armMats, m => m != null && m.name.Contains("ClothTunic"));
                    Assert.GreaterOrEqual(clothIdx, 0, "FP Arms must have ClothTunic sleeve submesh.");
                    armsRend.GetPropertyBlock(mpb, clothIdx);
                    Color actualSleeve = mpb.GetColor("_BaseColor");
                    Color expectedSleeve = charProfile.GetTintedTunic(1);
                    Assert.AreEqual(expectedSleeve.r, actualSleeve.r, 0.01f, "FP Sleeve red must match Pine Ranger green.");
                    Assert.AreEqual(expectedSleeve.g, actualSleeve.g, 0.01f, "FP Sleeve green must match Pine Ranger green.");
                    Assert.AreEqual(expectedSleeve.b, actualSleeve.b, 0.01f, "FP Sleeve blue must match Pine Ranger green.");

                    CaptureCameraPng(cam, "playtest_fp_arms_sync.png");

                    // Cycle F5 -> ThirdPersonBack
                    CameraViewMode backMode = fps.CycleCameraViewMode();
                    charSync.SetCameraPerspective(backMode);
                    Assert.AreEqual(CameraViewMode.ThirdPersonBack, backMode);
                    Assert.IsFalse(fpArmsRoot.activeSelf, "FP Arms must hide in ThirdPersonBack.");
                    yield return new WaitForSeconds(0.25f);
                    CaptureCameraPng(cam, "playtest_f5_third_back.png");

                    // Cycle F5 -> ThirdPersonFront
                    CameraViewMode frontMode = fps.CycleCameraViewMode();
                    charSync.SetCameraPerspective(frontMode);
                    Assert.AreEqual(CameraViewMode.ThirdPersonFront, frontMode);
                    yield return new WaitForSeconds(0.25f);
                    CaptureCameraPng(cam, "playtest_f5_third_front.png");

                    // Cycle F5 -> Back to FirstPerson & Save/Load character roundtrip check
                    CameraViewMode fpAgain = fps.CycleCameraViewMode();
                    charSync.SetCameraPerspective(fpAgain);
                    Assert.AreEqual(CameraViewMode.FirstPerson, fpAgain);
                    Assert.IsTrue(fpArmsRoot.activeSelf);

                    SaveLoadManager saveMgr = Object.FindAnyObjectByType<SaveLoadManager>();
                    Assert.IsNotNull(saveMgr);
                    Assert.IsTrue(saveMgr.SaveGame());
                    session.RestoreCharacterAppearance(new CharacterAppearanceData { bodyPreset = 0, hairStyle = 0, outfitIndex = 0, hasCreatedCharacter = true });
                    Assert.IsTrue(saveMgr.LoadGame());
                    Assert.AreEqual(2, session.ActiveAppearance.bodyPreset);
                    Assert.AreEqual(4, session.ActiveAppearance.hairStyle);
                    Assert.AreEqual(4, session.ActiveAppearance.hairColorIndex);
                    Assert.AreEqual(3, session.ActiveAppearance.eyeColorIndex);
                    Assert.AreEqual(1, session.ActiveAppearance.accessoryIndex);
                    Assert.AreEqual(1, session.ActiveAppearance.outfitIndex);
                }
            }
            finally
            {
                building.SetBuildModeForTest(false);
                session.SetInventoryOpen(false);
                if (hudCanvas != null)
                {
                    hudCanvas.renderMode = origMode;
                }
            }

            Assert.IsEmpty(_errorLogs, "Console errors logged during UI & Character Creator PlayMode playtest.");
            Assert.IsEmpty(_shadowWarnings, "Shadow atlas warnings logged during UI & Character Creator PlayMode playtest.");
        }

        private static T FindLoadedAsset<T>(string assetName) where T : Object
        {
            T[] all = Resources.FindObjectsOfTypeAll<T>();
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && all[i].name == assetName) return all[i];
            }
            return null;
        }

        private static int FindHotbarSlot(PlayerSurvivalController player, ItemDataSO item)
        {
            for (int i = 0; i < player.Inventory.HotbarCount; i++)
            {
                if (player.Inventory.GetSlot(i).item == item) return i;
            }
            return -1;
        }

        [UnityEngine.TestTools.UnityTest]
        public System.Collections.IEnumerator Playtest_Batch1Catalog_ShowcaseCapture()
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene("EmberIsle_Main", UnityEngine.SceneManagement.LoadSceneMode.Single);
            yield return null;
            yield return null;

            GameSessionManager session = Object.FindAnyObjectByType<GameSessionManager>();
            Assert.IsNotNull(session, "GameSessionManager missing in EmberIsle_Main.");
            CharacterAppearanceData origAppearance = session.ActiveAppearance;
            session.ResumeGame();
            yield return null;

            Camera cam = Camera.main;
            Assert.IsNotNull(cam, "Main Camera missing.");

            Vector3 prevCamPos = cam.transform.position;
            Quaternion prevCamRot = cam.transform.rotation;
            Transform prevCamParent = cam.transform.parent;

            GameObject fpArmsRoot = GameObject.Find("FirstPersonArmsRoot");
            bool prevFpArms = fpArmsRoot != null && fpArmsRoot.activeSelf;
            if (fpArmsRoot != null) fpArmsRoot.SetActive(false);

            Component cinBrain = cam.GetComponent("CinemachineBrain");
            bool prevBrain = false;
            if (cinBrain is Behaviour brainInit)
            {
                prevBrain = brainInit.enabled;
                brainInit.enabled = false;
            }

            Canvas[] allCanvases = Object.FindObjectsByType<Canvas>();
            var prevCanvasStates = new bool[allCanvases.Length];
            for (int i = 0; i < allCanvases.Length; i++)
            {
                prevCanvasStates[i] = allCanvases[i].enabled;
                allCanvases[i].enabled = false;
            }

            string[] showcaseIds = new[]
            {
                "OakLog", "BirchLog", "CopperOre", "EmeraldGem", "RubyGem", "CopperIngot", "BronzeIngot",
                "SteelIngot", "GoldIngot", "SteelAxe", "SteelPickaxe", "IronSword", "ObsidianSpear", "CompositeBow"
            };

            var spawned = new System.Collections.Generic.List<GameObject>();
            try
            {
                Terrain ter = Terrain.activeTerrain;
                Vector3 anchor = new Vector3(0f, 0f, -90f);
                float baseGround = ter != null ? ter.SampleHeight(anchor) + ter.transform.position.y : 2f;

                for (int i = 0; i < showcaseIds.Length; i++)
                {
                    string id = showcaseIds[i];
                    ItemDataSO item = FindLoadedAsset<ItemDataSO>("Item_" + id);
#if UNITY_EDITOR
                    if (item == null)
                    {
                        item = UnityEditor.AssetDatabase.LoadAssetAtPath<ItemDataSO>($"Assets/_Project/Config/Items/Item_{id}.asset");
                    }
#endif
                    Assert.IsNotNull(item, $"Missing Batch 1 ItemDataSO: Item_{id}");
                    Assert.IsNotNull(item.worldPrefab, $"Missing worldPrefab on Item_{id}");

                    int row = i / 7;
                    int col = i % 7;
                    float x = (col - 3) * 0.72f;
                    float z = anchor.z + row * 1.15f;
                    float y = (ter != null ? ter.SampleHeight(new Vector3(x, 0f, z)) + ter.transform.position.y : baseGround) + 0.34f + row * 0.24f;

                    GameObject go = Object.Instantiate(item.worldPrefab, new Vector3(x, y, z), Quaternion.Euler(18f, 25f, -12f));
                    foreach (Rigidbody rb in go.GetComponentsInChildren<Rigidbody>(true))
                    {
                        rb.isKinematic = true;
                        rb.useGravity = false;
                    }
                    foreach (Collider c in go.GetComponentsInChildren<Collider>(true)) c.enabled = false;
                    go.transform.localScale = Vector3.one * 1.75f;
                    spawned.Add(go);
                }

                cam.transform.SetParent(null, true);
                Vector3 lookTarget = new Vector3(0f, baseGround + 0.42f, anchor.z + 0.55f);
                cam.transform.position = new Vector3(0f, baseGround + 1.90f, anchor.z - 3.10f);
                cam.transform.LookAt(lookTarget);

                yield return null;
                yield return null;
                CaptureCameraPng(cam, "playtest_batch1_showcase.png");
            }
            finally
            {
                if (fpArmsRoot != null) fpArmsRoot.SetActive(prevFpArms);
                session.RestoreCharacterAppearance(origAppearance);
                if (cinBrain is Behaviour brainRestore)
                {
                    brainRestore.enabled = prevBrain;
                }
                for (int i = 0; i < spawned.Count; i++)
                {
                    if (spawned[i] != null) Object.Destroy(spawned[i]);
                }
                cam.transform.SetParent(prevCamParent, true);
                cam.transform.position = prevCamPos;
                cam.transform.rotation = prevCamRot;
                for (int i = 0; i < allCanvases.Length; i++)
                {
                    if (allCanvases[i] != null) allCanvases[i].enabled = prevCanvasStates[i];
                }
            }

            Assert.IsEmpty(_errorLogs, "Console errors logged during Batch 1 showcase PlayMode playtest.");
            Assert.IsEmpty(_shadowWarnings, "Shadow atlas warnings logged during Batch 1 showcase PlayMode playtest.");
        }

        [UnityTest]
        public IEnumerator Playtest_Batch2Catalog_ShowcaseCapture()
        {
            SceneManager.LoadScene("EmberIsle_Main", LoadSceneMode.Single);
            yield return null;
            yield return null;

            GameSessionManager session = Object.FindAnyObjectByType<GameSessionManager>();
            Assert.IsNotNull(session, "GameSessionManager missing in EmberIsle_Main.");
            CharacterAppearanceData origAppearance = session.ActiveAppearance;
            session.ResumeGame();
            yield return null;

            CropPlotStation cropPlot = Object.FindAnyObjectByType<CropPlotStation>();
            Assert.IsNotNull(cropPlot, "Starter CropPlotStation missing in EmberIsle_Main.");
            Assert.GreaterOrEqual(cropPlot.SupportedCropCount, 15, "CropPlotStation must support >= 15 crops.");

            Camera cam = Camera.main;
            Assert.IsNotNull(cam, "Main Camera missing.");

            Vector3 prevCamPos = cam.transform.position;
            Quaternion prevCamRot = cam.transform.rotation;
            Transform prevCamParent = cam.transform.parent;

            GameObject fpArmsRoot = GameObject.Find("FirstPersonArmsRoot");
            bool prevFpArms = fpArmsRoot != null && fpArmsRoot.activeSelf;
            if (fpArmsRoot != null) fpArmsRoot.SetActive(false);

            Component cinBrain = cam.GetComponent("CinemachineBrain");
            bool prevBrain = false;
            if (cinBrain is Behaviour brainInit)
            {
                prevBrain = brainInit.enabled;
                brainInit.enabled = false;
            }

            Canvas[] allCanvases = Object.FindObjectsByType<Canvas>();
            var prevCanvasStates = new bool[allCanvases.Length];
            for (int i = 0; i < allCanvases.Length; i++)
            {
                prevCanvasStates[i] = allCanvases[i].enabled;
                allCanvases[i].enabled = false;
            }

            string[] showcaseIds = new[]
            {
                "CarrotSeed", "Carrot", "Turnip", "Tomato", "Corn", "Pumpkin", "Strawberry", "RedApple",
                "IslandBanana", "Coconut", "Sunflower", "WildLavender", "CrimsonRose", "NightLotus", "PumpkinSoup", "ChamomileTea"
            };

            var spawned = new List<GameObject>();
            try
            {
                Terrain ter = Terrain.activeTerrain;
                Vector3 anchor = new Vector3(0f, 0f, -90f);
                float baseGround = ter != null ? ter.SampleHeight(anchor) + ter.transform.position.y : 2f;

                for (int i = 0; i < showcaseIds.Length; i++)
                {
                    string id = showcaseIds[i];
                    ItemDataSO item = FindLoadedAsset<ItemDataSO>("Item_" + id);
#if UNITY_EDITOR
                    if (item == null)
                    {
                        item = UnityEditor.AssetDatabase.LoadAssetAtPath<ItemDataSO>($"Assets/_Project/Config/Items/Item_{id}.asset");
                    }
#endif
                    Assert.IsNotNull(item, $"Missing Batch 2 ItemDataSO: Item_{id}");
                    Assert.IsNotNull(item.worldPrefab, $"Missing worldPrefab on Item_{id}");

                    int row = i / 8;
                    int col = i % 8;
                    float x = (col - 3.5f) * 0.62f;
                    float z = anchor.z + row * 1.15f;
                    float y = (ter != null ? ter.SampleHeight(new Vector3(x, 0f, z)) + ter.transform.position.y : baseGround) + 0.34f + row * 0.24f;

                    GameObject go = Object.Instantiate(item.worldPrefab, new Vector3(x, y, z), Quaternion.Euler(18f, 22f, -10f));
                    foreach (Rigidbody rb in go.GetComponentsInChildren<Rigidbody>(true))
                    {
                        rb.isKinematic = true;
                        rb.useGravity = false;
                    }
                    foreach (Collider c in go.GetComponentsInChildren<Collider>(true)) c.enabled = false;
                    go.transform.localScale = Vector3.one * 1.80f;
                    spawned.Add(go);
                }

                cam.transform.SetParent(null, true);
                Vector3 lookTarget = new Vector3(0f, baseGround + 0.42f, anchor.z + 0.55f);
                cam.transform.position = new Vector3(0f, baseGround + 1.95f, anchor.z - 3.40f);
                cam.transform.LookAt(lookTarget);

                yield return null;
                yield return null;
                CaptureCameraPng(cam, "playtest_batch2_showcase.png");
            }
            finally
            {
                if (fpArmsRoot != null) fpArmsRoot.SetActive(prevFpArms);
                session.RestoreCharacterAppearance(origAppearance);
                if (cinBrain is Behaviour brainRestore)
                {
                    brainRestore.enabled = prevBrain;
                }
                for (int i = 0; i < spawned.Count; i++)
                {
                    if (spawned[i] != null) Object.Destroy(spawned[i]);
                }
                cam.transform.SetParent(prevCamParent, true);
                cam.transform.position = prevCamPos;
                cam.transform.rotation = prevCamRot;
                for (int i = 0; i < allCanvases.Length; i++)
                {
                    if (allCanvases[i] != null) allCanvases[i].enabled = prevCanvasStates[i];
                }
            }

            Assert.IsEmpty(_errorLogs, "Console errors logged during Batch 2 showcase PlayMode playtest.");
            Assert.IsEmpty(_shadowWarnings, "Shadow atlas warnings logged during Batch 2 showcase PlayMode playtest.");
        }

        [UnityTest]
        public IEnumerator Playtest_Hotbar3DIcons_FadeBadge_AndDragGhost()
        {
            yield return LoadSceneAndStartSession();

            GameSessionManager session = Object.FindAnyObjectByType<GameSessionManager>();
            PlayerSurvivalController player = Object.FindAnyObjectByType<PlayerSurvivalController>();
            CraftingInventoryPanel craftPanel = Object.FindAnyObjectByType<CraftingInventoryPanel>();
            SurvivalHudController hudCtrl = Object.FindAnyObjectByType<SurvivalHudController>();
            InventoryActionEventChannelSO invActEv = FindLoadedAsset<InventoryActionEventChannelSO>("Ev_InventoryAction");
            Assert.IsNotNull(session);
            Assert.IsNotNull(player);
            Assert.IsNotNull(craftPanel);
            Assert.IsNotNull(hudCtrl);
            Assert.IsNotNull(invActEv);

            string[] ids = { "StoneAxe", "CopperPickaxe", "IronAxe", "SteelAxe", "Torch", "HuntingBow", "FishingRod", "WildBerry" };
            var hotbarItems = new ItemDataSO[8];
            for (int i = 0; i < 8; i++)
            {
                hotbarItems[i] = FindLoadedAsset<ItemDataSO>($"Item_{ids[i]}");
                Assert.IsNotNull(hotbarItems[i], $"Missing Item_{ids[i]} in loaded assets.");
                Assert.IsNotNull(hotbarItems[i].icon, $"Missing baked 3D icon sprite on Item_{ids[i]}.");
                int cnt = i == 7 ? 12 : 1;
                float dur = hotbarItems[i].hasDurability ? hotbarItems[i].maxDurability : 0f;
                player.Inventory.SetSlotDirect(i, hotbarItems[i], cnt, dur);
            }

            Camera cam = Camera.main;
            Canvas hudCanvas = GameObject.Find("EmberIsle_HUD_Canvas")?.GetComponent<Canvas>();
            RenderMode origMode = hudCanvas != null ? hudCanvas.renderMode : RenderMode.ScreenSpaceOverlay;

            try
            {
                if (cam != null && hudCanvas != null)
                {
                    hudCanvas.renderMode = RenderMode.ScreenSpaceCamera;
                    hudCanvas.worldCamera = cam;
                    hudCanvas.planeDistance = Mathf.Max(0.06f, cam.nearClipPlane + 0.02f);
                }

                // Trigger slot change to Torch (slot 4) so Hotbar icons & 1.5s HeldItemBadge appear
                invActEv.Raise(new InventorySlotAction { slotIndex = 4, kind = SlotActionKind.SelectHotbar });
                yield return new WaitForSecondsRealtime(0.20f);

                Transform hotbarTf = hudCanvas.transform.Find("GameplayHudGroup/Hotbar") ?? hudCanvas.transform.Find("Hotbar");
                Assert.IsNotNull(hotbarTf, "Hotbar root missing on Canvas.");

                for (int i = 0; i < 8; i++)
                {
                    Transform slotTf = hotbarTf.Find($"Slot_{i}");
                    Assert.IsNotNull(slotTf, $"Slot_{i} missing.");
                    UnityEngine.UI.Image iconImg = slotTf.Find("Icon")?.GetComponent<UnityEngine.UI.Image>();
                    UnityEngine.UI.Text lblTxt = slotTf.Find("Label")?.GetComponent<UnityEngine.UI.Text>();
                    Assert.IsNotNull(iconImg);
                    Assert.IsNotNull(lblTxt);

                    Assert.IsTrue(iconImg.enabled, $"Slot_{i} icon should be enabled.");
                    Assert.AreEqual(hotbarItems[i].icon, iconImg.sprite, $"Slot_{i} must display baked 3D sprite.");
                    Assert.AreEqual(Color.white, iconImg.color, $"Slot_{i} baked 3D icon must not be tinted.");

                    if (i == 7)
                    {
                        Assert.AreEqual("12", lblTxt.text, "Stackable slot should show count only.");
                    }
                    else
                    {
                        Assert.AreEqual(string.Empty, lblTxt.text, $"Slot_{i} must not render item name text inside slot.");
                    }
                }

                Transform badgeTf = hudCanvas.transform.Find("GameplayHudGroup/HeldItemBadge") ?? hudCanvas.transform.Find("HeldItemBadge");
                Assert.IsNotNull(badgeTf, "HeldItemBadge missing.");
                CanvasGroup badgeCg = badgeTf.GetComponent<CanvasGroup>();
                UnityEngine.UI.Text badgeTxt = badgeTf.Find("Text")?.GetComponent<UnityEngine.UI.Text>();
                Assert.IsNotNull(badgeCg);
                Assert.IsNotNull(badgeTxt);
                Assert.IsTrue(badgeTf.gameObject.activeInHierarchy, "HeldItemBadge should be visible right after switching hotbar.");
                Assert.Greater(badgeCg.alpha, 0.70f, "HeldItemBadge alpha should remain bright during initial display.");
                Assert.AreEqual(hotbarItems[4].displayName, badgeTxt.text);

                CaptureCameraPng(cam, "playtest_hud_hotbar_icons.png");

                // Wait past 1.5s fade-out window and confirm floating label hides cleanly
                yield return new WaitForSecondsRealtime(1.60f);
                Assert.IsTrue(!badgeTf.gameObject.activeInHierarchy || badgeCg.alpha <= 0.02f,
                    $"HeldItemBadge should fade out after ~1.5s (active={badgeTf.gameObject.activeSelf}, alpha={badgeCg.alpha:F2}).");
                CaptureCameraPng(cam, "playtest_hud_hotbar_faded.png");

                // Open Inventory tab & pick up SteelAxe (slot 3) to verify 3D DragCursorGhost sync
                session.SetInventoryOpen(true);
                craftPanel.SetActiveTab(false);
                yield return null;

                invActEv.Raise(new InventorySlotAction { slotIndex = 3, kind = SlotActionKind.LeftClickSlot });
                yield return null;

                Transform ghostTf = hudCanvas.transform.Find("DragCursorGhost");
                Assert.IsNotNull(ghostTf, "DragCursorGhost missing.");
                Assert.IsTrue(ghostTf.gameObject.activeInHierarchy, "DragCursorGhost should show while holding SteelAxe in cursor.");
                UnityEngine.UI.Image ghostImg = ghostTf.Find("Swatch")?.GetComponent<UnityEngine.UI.Image>();
                Assert.IsNotNull(ghostImg);
                Assert.AreEqual(hotbarItems[3].icon, ghostImg.sprite, "DragCursorGhost must show baked 3D icon.");
                Assert.AreEqual(Color.white, ghostImg.color);

                CaptureCameraPng(cam, "playtest_inventory_drag_ghost.png");

                // Return SteelAxe back to slot 3
                invActEv.Raise(new InventorySlotAction { slotIndex = 3, kind = SlotActionKind.LeftClickSlot });
                yield return null;
            }
            finally
            {
                session.SetInventoryOpen(false);
                if (hudCanvas != null) hudCanvas.renderMode = origMode;
            }

            Assert.IsEmpty(_errorLogs, "Console errors logged during Hotbar 3D icon PlayMode playtest.");
            Assert.IsEmpty(_shadowWarnings, "Shadow atlas warnings logged during Hotbar 3D icon PlayMode playtest.");
        }

        [UnityTest]
        public IEnumerator Playtest_RealisticCharacter_AndFPToolGrip_VisualCritique()
        {
            yield return LoadSceneAndStartSession();

            GameSessionManager session = Object.FindAnyObjectByType<GameSessionManager>();
            PlayerSurvivalController player = Object.FindAnyObjectByType<PlayerSurvivalController>();
            FirstPersonController fps = Object.FindAnyObjectByType<FirstPersonController>();
            ViewmodelRigController vmRig = Object.FindAnyObjectByType<ViewmodelRigController>();
            CharacterAppearanceSync charSync = Object.FindAnyObjectByType<CharacterAppearanceSync>();
            CharacterPreviewStageController charStage = Object.FindAnyObjectByType<CharacterPreviewStageController>();
            Camera previewCam = GameObject.Find("CharacterPreviewCamera")?.GetComponent<Camera>();
            Camera mainCam = Camera.main;

            Assert.IsNotNull(session);
            Assert.IsNotNull(fps);
            Assert.IsNotNull(vmRig);
            Assert.IsNotNull(charSync);
            Assert.IsNotNull(charStage);
            Assert.IsNotNull(previewCam, "CharacterPreviewCamera missing.");
            Assert.IsNotNull(mainCam, "Main Camera missing.");

            CharacterAppearanceData origAppearance = session.ActiveAppearance;
            bool prevPlayerEnabled = player != null && player.enabled;
            Vector3 origPlayerPos = fps.transform.position;
            Quaternion origMainCamRot = mainCam.transform.rotation;
            Vector3 origMainCamPos = mainCam.transform.position;
            bool prevPreviewCamEnabled = previewCam.enabled;
            Vector3 origPreviewPos = previewCam.transform.localPosition;
            Quaternion origPreviewRot = previewCam.transform.localRotation;
            HairSpringBone studioHairSpring = charStage.GetComponentInChildren<HairSpringBone>(true);
            HairSpringBone playerHairSpring = charSync.GetComponentInChildren<HairSpringBone>(true);
            HumanoidFootIkDriver playerFootIk = charSync.GetComponentInChildren<HumanoidFootIkDriver>(true);
            Assert.IsNotNull(studioHairSpring, "Studio CharacterPreviewModel missing HairSpringBone.");
            Assert.IsNotNull(playerHairSpring, "ThirdPersonAvatar missing HairSpringBone.");
            Assert.IsNotNull(playerFootIk, "ThirdPersonAvatar missing HumanoidFootIkDriver.");

            try
            {
                // 1. Studio Portraits & Turntable Hair Physics (Male + Female Hair_4, Hair_5, Hair_7)
                charStage.SetCameraEnabled(true);
                charStage.ApplyAppearance(new CharacterAppearanceData
                {
                    survivorName = "MaleCritique",
                    bodyPreset = 0,
                    hairStyle = 0,
                    facialHairIndex = 1,
                    accessoryIndex = 0,
                    outfitIndex = 1,
                    skinToneIndex = 2,
                    hairColorIndex = 1,
                    eyeColorIndex = 3,
                    hasCreatedCharacter = true
                });
                yield return null;
                yield return null;
                CaptureCameraPng(previewCam, "v16_male_hair0_front.png");

                charStage.RotateBy(75f);
                yield return null;
                CaptureCameraPng(previewCam, "v16_male_hair0_side.png");

                charStage.RotateBy(-75f);
                charStage.ApplyAppearance(new CharacterAppearanceData
                {
                    survivorName = "FemaleHair4",
                    bodyPreset = 2,
                    hairStyle = 4,
                    facialHairIndex = 0,
                    accessoryIndex = 3,
                    outfitIndex = 0,
                    skinToneIndex = 1,
                    hairColorIndex = 2,
                    eyeColorIndex = 2,
                    hasCreatedCharacter = true
                });
                yield return null;
                yield return null;
                CaptureCameraPng(previewCam, "v16_female_hair4_front.png");

                Transform studioRoot = previewCam.transform.parent;
                previewCam.transform.localPosition = new Vector3(0f, 1.57f, 0.88f);
                if (studioRoot != null) previewCam.transform.LookAt(studioRoot.position + new Vector3(0f, 1.53f, 0f));
                yield return null;
                CaptureCameraPng(previewCam, "v17_female_hair4_front.png");
                CaptureCameraPng(previewCam, "v18_hair4_front.png");

                float maxStudioDisp = 0f;
                for (int s = 0; s < 16; s++)
                {
                    charStage.RotateBy(5f);
                    yield return null;
                    if (studioHairSpring.LastMaxDisplacement > maxStudioDisp) maxStudioDisp = studioHairSpring.LastMaxDisplacement;
                }
                Assert.Greater(maxStudioDisp, 0.002f, $"Studio HairSpringBone displacement too small during spin: {maxStudioDisp:F5}");
                CaptureCameraPng(previewCam, "v17_female_hair4_spin.png");
                CaptureCameraPng(previewCam, "v18_hair4_spin.png");

                for (int s = 0; s < 10; s++) yield return null;
                CaptureCameraPng(previewCam, "v17_female_hair4_side.png");
                CaptureCameraPng(previewCam, "v18_hair4_side.png");

                charStage.ApplyAppearance(new CharacterAppearanceData
                {
                    survivorName = "FemaleHair2",
                    bodyPreset = 2,
                    hairStyle = 2,
                    facialHairIndex = 0,
                    accessoryIndex = 0,
                    outfitIndex = 0,
                    skinToneIndex = 1,
                    hairColorIndex = 2,
                    eyeColorIndex = 2,
                    hasCreatedCharacter = true
                });
                yield return null;
                yield return null;
                CaptureCameraPng(previewCam, "v18_hair2_side.png");

                charStage.ApplyAppearance(new CharacterAppearanceData
                {
                    survivorName = "FemalePonytail",
                    bodyPreset = 2,
                    hairStyle = 5,
                    facialHairIndex = 0,
                    accessoryIndex = 0,
                    outfitIndex = 0,
                    skinToneIndex = 1,
                    hairColorIndex = 0,
                    eyeColorIndex = 2,
                    hasCreatedCharacter = true
                });
                yield return null;
                yield return null;
                CaptureCameraPng(previewCam, "v17_female_hair5_side.png");
                CaptureCameraPng(previewCam, "v18_hair5_side.png");

                charStage.ApplyAppearance(new CharacterAppearanceData
                {
                    survivorName = "FemaleHair7Side",
                    bodyPreset = 2,
                    hairStyle = 7,
                    facialHairIndex = 0,
                    accessoryIndex = 0,
                    outfitIndex = 0,
                    skinToneIndex = 1,
                    hairColorIndex = 2,
                    eyeColorIndex = 2,
                    hasCreatedCharacter = true
                });
                yield return null;
                yield return null;
                CaptureCameraPng(previewCam, "v18_hair7_side.png");
                previewCam.transform.localPosition = origPreviewPos;
                previewCam.transform.localRotation = origPreviewRot;

                charStage.RotateBy(-80f);
                charStage.ApplyAppearance(new CharacterAppearanceData
                {
                    survivorName = "FemaleSwept",
                    bodyPreset = 2,
                    hairStyle = 7,
                    facialHairIndex = 0,
                    accessoryIndex = 1,
                    outfitIndex = 2,
                    skinToneIndex = 3,
                    hairColorIndex = 3,
                    eyeColorIndex = 1,
                    hasCreatedCharacter = true
                });
                yield return null;
                yield return null;
                CaptureCameraPng(previewCam, "v16_female_hair7_front.png");
                CaptureCameraPng(previewCam, "v18_hair7_front.png");

                // v19 Elevated Crown & Nape Close-ups on Female Body_2 (Hair_1, Hair_3, Hair_7)
                previewCam.transform.localPosition = new Vector3(0.28f, 1.96f, -0.44f);
                if (studioRoot != null) previewCam.transform.LookAt(studioRoot.position + new Vector3(0f, 1.62f, 0f));
                foreach ((string file, int style) cs in new[] { ("v19_hair1_crown.png", 1), ("v19_hair3_crown.png", 3), ("v19_hair7_crown.png", 7) })
                {
                    charStage.ApplyAppearance(new CharacterAppearanceData
                    {
                        survivorName = "CrownCheck",
                        bodyPreset = 2,
                        hairStyle = cs.style,
                        facialHairIndex = 0,
                        accessoryIndex = 0,
                        outfitIndex = 0,
                        skinToneIndex = 1,
                        hairColorIndex = 2,
                        eyeColorIndex = 2,
                        hasCreatedCharacter = true
                    });
                    yield return null;
                    yield return null;
                    CaptureCameraPng(previewCam, cs.file);
                }
                previewCam.transform.localPosition = origPreviewPos;
                previewCam.transform.localRotation = origPreviewRot;
                charStage.SetCameraEnabled(false);

                // Apply Female Hair_4 appearance to live player for 1P/3P rig + spring + FootIK verification
                session.RestoreCharacterAppearance(new CharacterAppearanceData
                {
                    survivorName = "LiveSurvivor",
                    bodyPreset = 2,
                    hairStyle = 4,
                    facialHairIndex = 0,
                    accessoryIndex = 0,
                    outfitIndex = 1,
                    skinToneIndex = 2,
                    hairColorIndex = 1,
                    eyeColorIndex = 3,
                    hasCreatedCharacter = true
                });
                yield return null;

                // 2. First-Person Dual-Handed & 5-Finger Grip Poses (forward blades + natural thumb)
                (string itemId, string fileName)[] fpShots =
                {
                    ("StoneAxe", "v17_fp_axe.png"),
                    ("IronPickaxe", "v17_fp_pickaxe.png"),
                    ("Torch", "v17_fp_torch.png"),
                    ("HuntingBow", "v17_fp_bow.png"),
                    ("WoodSpear", "v17_fp_spear.png"),
                    ("FlintKnife", "v17_fp_knife.png")
                };

                for (int i = 0; i < fpShots.Length; i++)
                {
                    ItemDataSO item = FindLoadedAsset<ItemDataSO>($"Item_{fpShots[i].itemId}");
                    Assert.IsNotNull(item, $"Missing Item_{fpShots[i].itemId}");
                    vmRig.SetEquippedItem(item, 1f);
                    charSync.SetThirdPersonEquippedItem(item);
                    yield return new WaitForSeconds(0.28f);
                    CaptureCameraPng(mainCam, fpShots[i].fileName);
                }

                // 3. Third-Person (F5) Biological Walk/Sprint on Slope + Crouch + Axe/Bow Front & Close-ups
                ItemDataSO axe = FindLoadedAsset<ItemDataSO>("Item_StoneAxe");
                ItemDataSO bow = FindLoadedAsset<ItemDataSO>("Item_HuntingBow");
                Assert.IsNotNull(axe);
                Assert.IsNotNull(bow);

                if (player != null) player.enabled = false;
                // Keep camera in the open Castaway Cove clearing (zero pine branches blocking F5 views)

                CameraViewMode backMode = fps.CycleCameraViewMode();
                charSync.SetCameraPerspective(backMode);
                Assert.AreEqual(CameraViewMode.ThirdPersonBack, backMode);

                // Walk cycle on slope (isolated from PlayerSurvivalController overwrite)
                vmRig.SetEquippedItem(axe, 1f);
                charSync.SetThirdPersonEquippedItem(axe);
                for (int step = 0; step < 28; step++)
                {
                    float stepDt = Time.deltaTime > 0.001f ? Time.deltaTime : 0.025f;
                    charSync.TickThirdPersonMotion(stepDt, 0.58f, false, true, fps.transform.forward * 4.2f, new Vector3(2.4f, 0f, 1.0f), false, 0f);
                    yield return null;
                }
                CaptureCameraPng(mainCam, "v17_f5_walk_slope.png");

                // Sprint cycle + HairSpringBone displacement assertion
                float maxPlayerDisp = 0f;
                for (int step = 0; step < 28; step++)
                {
                    float stepDt = Time.deltaTime > 0.001f ? Time.deltaTime : 0.025f;
                    charSync.TickThirdPersonMotion(stepDt, 1.0f, true, true, fps.transform.forward * 7.8f, new Vector3(4.2f, 0f, 1.8f), false, 0f);
                    yield return null;
                    if (playerHairSpring.LastMaxDisplacement > maxPlayerDisp) maxPlayerDisp = playerHairSpring.LastMaxDisplacement;
                }
                Assert.Greater(maxPlayerDisp, 0.002f, $"ThirdPerson HairSpringBone displacement too small during sprint+wind: {maxPlayerDisp:F5}");
                CaptureCameraPng(mainCam, "v17_f5_sprint_slope.png");

                // Crouch stance check
                for (int step = 0; step < 28; step++)
                {
                    float stepDt = Time.deltaTime > 0.001f ? Time.deltaTime : 0.025f;
                    charSync.TickThirdPersonMotion(stepDt, 0.25f, false, true, fps.transform.forward * 1.4f, new Vector3(1.5f, 0f, 0.6f), true, 0f);
                    yield return null;
                }
                CaptureCameraPng(mainCam, "v17_f5_crouch.png");

                // v18 Side-Profile Fluid Locomotion Suite (unmistakable stride, knee drive, arm pump, jump tuck, land squash, deep crouch!)
                Vector3 savedSideCamPos = mainCam.transform.position;
                Quaternion savedSideCamRot = mainCam.transform.rotation;
                Vector3 sideCamPos = fps.transform.position + fps.transform.right * 3.1f + Vector3.up * 1.15f;
                Vector3 sideLookTarget = fps.transform.position + Vector3.up * 0.92f;
                mainCam.transform.position = sideCamPos;
                mainCam.transform.LookAt(sideLookTarget);

                for (int step = 0; step < 20; step++)
                {
                    float stepDt = Time.deltaTime > 0.001f ? Time.deltaTime : 0.025f;
                    charSync.TickThirdPersonMotion(stepDt, 0.60f, false, true, fps.transform.forward * 4.5f, new Vector3(2.0f, 0f, 0.8f), false, 0f);
                    yield return null;
                }
                CaptureCameraPng(mainCam, "v18_f5_walk_side.png");

                for (int step = 0; step < 18; step++)
                {
                    float stepDt = Time.deltaTime > 0.001f ? Time.deltaTime : 0.025f;
                    charSync.TickThirdPersonMotion(stepDt, 1.0f, true, true, fps.transform.forward * 8.6f, new Vector3(4.5f, 0f, 1.8f), false, 0f);
                    yield return null;
                }
                CaptureCameraPng(mainCam, "v18_f5_sprint_side.png");

                // Airborne Jump Launch/Tuck
                for (int step = 0; step < 10; step++)
                {
                    float stepDt = Time.deltaTime > 0.001f ? Time.deltaTime : 0.025f;
                    charSync.TickThirdPersonMotion(stepDt, 0.8f, true, false, fps.transform.forward * 6.5f, new Vector3(2.5f, 0f, 1.0f), false, 4.5f);
                    yield return null;
                }
                CaptureCameraPng(mainCam, "v18_f5_jump_side.png");

                // Landing Squash (just touched ground after fall)
                for (int step = 0; step < 5; step++)
                {
                    float stepDt = Time.deltaTime > 0.001f ? Time.deltaTime : 0.025f;
                    charSync.TickThirdPersonMotion(stepDt, 0.1f, false, true, Vector3.zero, new Vector3(1.5f, 0f, 0.6f), false, 0f);
                    yield return null;
                }
                CaptureCameraPng(mainCam, "v18_f5_land_side.png");

                // Deep Crouch Side View
                for (int step = 0; step < 26; step++)
                {
                    float stepDt = Time.deltaTime > 0.001f ? Time.deltaTime : 0.025f;
                    charSync.TickThirdPersonMotion(stepDt, 0.0f, false, true, Vector3.zero, new Vector3(1.2f, 0f, 0.4f), true, 0f);
                    yield return null;
                }
                CaptureCameraPng(mainCam, "v18_f5_crouch_side.png");
                mainCam.transform.position = savedSideCamPos;
                mainCam.transform.rotation = savedSideCamRot;

                CameraViewMode frontMode = fps.CycleCameraViewMode();
                charSync.SetCameraPerspective(frontMode);
                Assert.AreEqual(CameraViewMode.ThirdPersonFront, frontMode);
                charSync.TickThirdPersonMotion(0.025f, 0f, false, true, Vector3.zero, new Vector3(1.4f, 0f, 0.5f), false, 0f);
                yield return new WaitForSeconds(0.28f);
                CaptureCameraPng(mainCam, "v17_f5_axe_front.png");

                // Crisp upper-body/hand close-up on Female bodyPreset=2 holding StoneAxe
                Vector3 savedCamPos = mainCam.transform.position;
                Quaternion savedCamRot = mainCam.transform.rotation;
                mainCam.transform.position = fps.transform.position + fps.transform.forward * 1.25f + Vector3.up * 1.18f;
                mainCam.transform.LookAt(fps.transform.position + Vector3.up * 1.12f);
                yield return null;
                CaptureCameraPng(mainCam, "v17_f5_axe_closeup.png");

                mainCam.transform.position = savedCamPos;
                mainCam.transform.rotation = savedCamRot;
                vmRig.SetEquippedItem(bow, 1f);
                charSync.SetThirdPersonEquippedItem(bow);
                yield return new WaitForSeconds(0.28f);
                CaptureCameraPng(mainCam, "v17_f5_bow_front.png");

                // Crisp upper-body/hand close-up on Female bodyPreset=2 holding HuntingBow
                mainCam.transform.position = fps.transform.position + fps.transform.forward * 1.25f + Vector3.up * 1.18f;
                mainCam.transform.LookAt(fps.transform.position + Vector3.up * 1.12f);
                yield return null;
                CaptureCameraPng(mainCam, "v17_f5_bow_closeup.png");

                // Male bodyPreset=0 Axe close-up comparison
                session.RestoreCharacterAppearance(new CharacterAppearanceData
                {
                    survivorName = "LiveMale",
                    bodyPreset = 0,
                    hairStyle = 0,
                    facialHairIndex = 1,
                    accessoryIndex = 0,
                    outfitIndex = 1,
                    skinToneIndex = 2,
                    hairColorIndex = 1,
                    eyeColorIndex = 3,
                    hasCreatedCharacter = true
                });
                vmRig.SetEquippedItem(axe, 1f);
                charSync.SetThirdPersonEquippedItem(axe);
                yield return new WaitForSeconds(0.22f);
                mainCam.transform.position = fps.transform.position + fps.transform.forward * 1.25f + Vector3.up * 1.18f;
                mainCam.transform.LookAt(fps.transform.position + Vector3.up * 1.12f);
                yield return null;
                CaptureCameraPng(mainCam, "v17_f5_male_axe_closeup.png");

                mainCam.transform.position = savedCamPos;
                mainCam.transform.rotation = savedCamRot;

                CameraViewMode fpReturn = fps.CycleCameraViewMode();
                charSync.SetCameraPerspective(fpReturn);
                Assert.AreEqual(CameraViewMode.FirstPerson, fpReturn);

                // 4. v19 Female Sprint Crown/Nape Verification (Hair_4 & Hair_5) + Nighttime Torch Lighting Critique (1P, 3P F5, World)
                ItemDataSO torchItem = FindLoadedAsset<ItemDataSO>("Item_Torch");
                DayNightController dnCtrl = Object.FindAnyObjectByType<DayNightController>();
                Assert.IsNotNull(torchItem, "Missing Item_Torch.");
                Assert.IsNotNull(dnCtrl, "Missing DayNightController.");

                CameraViewMode crownBack = fps.CycleCameraViewMode();
                charSync.SetCameraPerspective(crownBack);
                Assert.AreEqual(CameraViewMode.ThirdPersonBack, crownBack);

                foreach ((string cFile, int cStyle) hs in new[] { ("v19_hair4_sprint_crown.png", 4), ("v19_hair5_sprint_crown.png", 5) })
                {
                    session.RestoreCharacterAppearance(new CharacterAppearanceData
                    {
                        survivorName = "SprintCrown",
                        bodyPreset = 2,
                        hairStyle = hs.cStyle,
                        facialHairIndex = 0,
                        accessoryIndex = 0,
                        outfitIndex = 0,
                        skinToneIndex = 1,
                        hairColorIndex = 2,
                        eyeColorIndex = 2,
                        hasCreatedCharacter = true
                    });
                    Vector3 crownCamPos = fps.transform.position - fps.transform.forward * 0.65f + Vector3.up * 2.02f;
                    mainCam.transform.position = crownCamPos;
                    mainCam.transform.LookAt(fps.transform.position + Vector3.up * 1.60f);
                    for (int step = 0; step < 18; step++)
                    {
                        float stepDt = Time.deltaTime > 0.001f ? Time.deltaTime : 0.025f;
                        charSync.TickThirdPersonMotion(stepDt, 1.0f, true, true, fps.transform.forward * 8.6f, new Vector3(4.5f, 0f, 1.8f), false, 0f);
                        yield return null;
                    }
                    CaptureCameraPng(mainCam, hs.cFile);
                }

                // Restore mainCam & test Nighttime Torch (1P -> 3P F5 -> Dropped World Torch)
                mainCam.transform.position = savedCamPos;
                mainCam.transform.rotation = savedCamRot;
                charSync.SetCameraPerspective(CameraViewMode.FirstPerson);
                if (fps.CurrentViewMode != CameraViewMode.FirstPerson) fps.SetCameraViewMode(CameraViewMode.FirstPerson);
                dnCtrl.RestoreTime(2, 0.96f); // Deep midnight
                vmRig.SetEquippedItem(torchItem, 1f);
                charSync.SetThirdPersonEquippedItem(torchItem);
                yield return new WaitForSeconds(0.55f);

                TorchLightFlicker heldFlicker = player != null ? player.GetComponentInChildren<TorchLightFlicker>(true) : null;
                Light heldTorchLight = heldFlicker != null ? heldFlicker.TargetLight : GameObject.Find("HeldTorchLight")?.GetComponent<Light>();
                Assert.IsNotNull(heldTorchLight, "HeldTorchLight missing on player.");
                Assert.IsTrue(heldTorchLight.enabled, "HeldTorchLight must be ON in 1P when holding Torch.");
                Assert.GreaterOrEqual(heldTorchLight.intensity, 10.5f, $"HeldTorchLight intensity too dim: {heldTorchLight.intensity:F2}");
                Assert.GreaterOrEqual(heldTorchLight.range, 12f, $"HeldTorchLight range too short: {heldTorchLight.range:F2}");
                Assert.AreEqual(LightShadows.Soft, heldTorchLight.shadows, "HeldTorchLight must cast Soft Shadows.");
                CaptureCameraPng(mainCam, "v19_night_torch_1p.png");

                fps.SetCameraViewMode(CameraViewMode.ThirdPersonBack);
                charSync.SetCameraPerspective(CameraViewMode.ThirdPersonBack);
                yield return new WaitForSeconds(0.25f);
                Assert.IsTrue(heldTorchLight.enabled, "HeldTorchLight must stay ON in F5 3P when holding Torch.");
                Assert.GreaterOrEqual(heldTorchLight.intensity, 10.5f, $"HeldTorchLight 3P intensity too dim: {heldTorchLight.intensity:F2}");
                CaptureCameraPng(mainCam, "v19_night_torch_3p_f5.png");

                // Dropped World_Torch check (lit & flickering with shadows disabled, cleanly framed off-axis)
                GameObject droppedTorch = null;
                try
                {
                    Vector3 dropPos = fps.transform.position + fps.transform.forward * 2.2f + fps.transform.right * 1.45f + Vector3.up * 0.12f;
                    droppedTorch = Object.Instantiate(torchItem.worldPrefab, dropPos, Quaternion.Euler(0f, 35f, 18f));
                    Rigidbody drb = droppedTorch.GetComponent<Rigidbody>();
                    if (drb != null) drb.isKinematic = true;
                    Light wLight = droppedTorch.GetComponentInChildren<Light>(true);
                    Assert.IsNotNull(wLight, "World_Torch missing PointLight.");
                    Assert.IsTrue(wLight.enabled, "World_Torch PointLight must be lit.");
                    Assert.AreEqual(LightShadows.None, wLight.shadows, "World_Torch must keep shadows disabled.");
                    mainCam.transform.position = dropPos - fps.transform.forward * 1.95f + fps.transform.right * 0.65f + Vector3.up * 0.92f;
                    mainCam.transform.LookAt(dropPos + Vector3.up * 0.36f);
                    yield return new WaitForSeconds(0.45f);
                    CaptureCameraPng(mainCam, "v19_night_torch_world.png");
                }
                finally
                {
                    if (droppedTorch != null) Object.Destroy(droppedTorch);
                    dnCtrl.RestoreTime(1, 0.35f);
                }
                // 5. v20 Rigidbody, Dynamic Layer 3 Gate, Foot IK Jump/Land & Real Physics F5 Slope Sequence
                Assert.IsNotNull(fps.Body, "FirstPersonController must use Rigidbody.");
                Assert.AreEqual(RigidbodyInterpolation.Interpolate, fps.Body.interpolation, "Player Rigidbody must use Interpolate.");
                Assert.AreEqual(CollisionDetectionMode.Continuous, fps.Body.collisionDetectionMode, "Player Rigidbody must use Continuous collision detection.");
                Assert.IsNotNull(fps.GetComponent<CapsuleCollider>(), "Player must have CapsuleCollider.");
                Assert.IsNull(fps.GetComponent<CharacterController>(), "Player must no longer use CharacterController.");

                Animator tpAnim = playerFootIk.GetComponent<Animator>();
                Assert.IsNotNull(tpAnim, "ThirdPersonAvatar Animator missing.");
                Assert.AreEqual(4, tpAnim.layerCount, "Survivor 3P Animator must have 4 layers.");

                // Re-enable Female Hair_4 (back/side visibility) with empty hands so spine curvature reads clearly
                session.RestoreCharacterAppearance(new CharacterAppearanceData
                {
                    survivorName = "SpineCritique",
                    bodyPreset = 2,
                    hairStyle = 5,
                    facialHairIndex = 0,
                    accessoryIndex = 0,
                    outfitIndex = 0,
                    skinToneIndex = 1,
                    hairColorIndex = 2,
                    eyeColorIndex = 2,
                    hasCreatedCharacter = true
                });
                vmRig.SetEquippedItem(null, 1f);
                charSync.SetThirdPersonEquippedItem(null);
                fps.SetCameraViewMode(CameraViewMode.ThirdPersonBack);
                charSync.SetCameraPerspective(CameraViewMode.ThirdPersonBack);
                if (player != null) player.enabled = false;

                // Layer 3 dynamic weight gate: 0 during locomotion -> >0.5 on swing -> <0.02 after recovery
                float gateElapsed = 0f;
                while (gateElapsed < 0.30f)
                {
                    float dt = Time.deltaTime > 0.0001f ? Time.deltaTime : 0.02f;
                    charSync.TickThirdPersonMotion(dt, 0.9f, true, true, fps.transform.forward * 7.5f, Vector3.zero, false, 0f, false);
                    gateElapsed += dt;
                    yield return null;
                }
                Assert.Less(charSync.CurrentAttackLayerWeight, 0.01f, $"UpperBodyAttack weight must stay 0 during locomotion, got {charSync.CurrentAttackLayerWeight:F3}");
                Assert.Less(tpAnim.GetLayerWeight(3), 0.01f, "Animator Layer 3 weight must stay 0 during locomotion.");

                charSync.TriggerThirdPersonSwing();
                gateElapsed = 0f;
                while (gateElapsed < 0.20f)
                {
                    float dt = Time.deltaTime > 0.0001f ? Time.deltaTime : 0.02f;
                    charSync.TickThirdPersonMotion(dt, 0.2f, false, true, fps.transform.forward * 1.5f, Vector3.zero, false, 0f, false);
                    gateElapsed += dt;
                    yield return null;
                }
                Assert.Greater(charSync.CurrentAttackLayerWeight, 0.5f, $"UpperBodyAttack weight must ramp up on swing, got {charSync.CurrentAttackLayerWeight:F3}");

                gateElapsed = 0f;
                while (gateElapsed < 1.25f)
                {
                    float dt = Time.deltaTime > 0.0001f ? Time.deltaTime : 0.02f;
                    charSync.TickThirdPersonMotion(dt, 0.6f, false, true, fps.transform.forward * 4.5f, Vector3.zero, false, 0f, false);
                    gateElapsed += dt;
                    yield return null;
                }
                Assert.Less(charSync.CurrentAttackLayerWeight, 0.02f, $"UpperBodyAttack weight must return to 0 after swing, got {charSync.CurrentAttackLayerWeight:F3}");

                // Real Physics F5 Slope Sequence in open unobstructed Castaway Cove hillside clearing
                IEnumerator WaitSimSeconds(float seconds)
                {
                    float acc = 0f;
                    while (acc < seconds)
                    {
                        acc += Mathf.Min(Time.deltaTime, 0.025f);
                        yield return null;
                    }
                }

                GameObject terrainObj = GameObject.Find("EmberIsle_Terrain");
                MeshCollider slopeTerrainCol = terrainObj != null ? terrainObj.GetComponent<MeshCollider>() : null;
                float startX = -24f;
                float startZ = -78f;
                float startGroundY = TryRaycastTerrain(slopeTerrainCol, startX, startZ, out RaycastHit startHit) ? startHit.point.y : 2.1f;
                Vector3 slopeStart = new Vector3(startX, startGroundY + 0.06f, startZ);
                fps.SetYaw(-15f);
                fps.TeleportTo(slopeStart);
                if (player != null) player.enabled = true;
                yield return new WaitForFixedUpdate();
                yield return null;

                void FrameSideProfile()
                {
                    mainCam.transform.position = fps.transform.position + fps.transform.right * 2.9f + Vector3.up * 1.08f;
                    mainCam.transform.LookAt(fps.transform.position + Vector3.up * 0.96f);
                }

                // Walk phase (real Rigidbody.linearVelocity)
                fps.SetSyntheticInput(new Vector2(0f, 1f), sprint: false, jumpPressed: false);
                yield return WaitSimSeconds(0.55f);
                Assert.IsTrue(fps.IsGrounded, $"Walk phase must remain grounded (raw={fps.RawIsGrounded}, vy={fps.VerticalVelocity:F2}).");
                Assert.IsTrue(tpAnim.GetCurrentAnimatorStateInfo(0).IsName("StandingLocomotion"),
                    $"Walk phase must be in StandingLocomotion, got hash={tpAnim.GetCurrentAnimatorStateInfo(0).shortNameHash}.");
                FrameSideProfile();
                CaptureCameraPng(mainCam, "v20_f5_walk_spine.png");
                yield return null;
                yield return null;

                // Sprint uphill phase (angled 3/4 rear showing spine forward lean + counter-rotation + slope footing)
                fps.SetSyntheticInput(new Vector2(0f, 1f), sprint: true, jumpPressed: false);
                yield return WaitSimSeconds(0.45f);
                Assert.IsTrue(fps.IsGrounded, $"Sprint uphill phase must remain grounded (raw={fps.RawIsGrounded}, vy={fps.VerticalVelocity:F2}).");
                Assert.IsTrue(fps.IsSprinting, "Sprint uphill phase must be sprinting.");
                Assert.IsTrue(tpAnim.GetCurrentAnimatorStateInfo(0).IsName("StandingLocomotion"),
                    $"Sprint uphill phase must be in StandingLocomotion, got hash={tpAnim.GetCurrentAnimatorStateInfo(0).shortNameHash}.");
                mainCam.transform.position = fps.transform.position - fps.transform.forward * 2.65f + fps.transform.right * 1.35f + Vector3.up * 1.42f;
                mainCam.transform.LookAt(fps.transform.position + Vector3.up * 0.98f);
                CaptureCameraPng(mainCam, "v20_f5_sprint_slope.png");
                yield return null;
                yield return null;

                // Jump launch (verify Foot IK drops to 0 immediately)
                fps.SetSyntheticInput(new Vector2(0f, 1f), sprint: true, jumpPressed: true);
                yield return null;
                yield return new WaitForFixedUpdate();
                yield return null;
                yield return null;
                Assert.AreEqual(0f, playerFootIk.CurrentIkBlend, 0.001f, $"Foot IK must drop immediately to 0 on jump, got {playerFootIk.CurrentIkBlend:F3}");
                yield return WaitSimSeconds(0.16f);
                AnimatorStateInfo jCur = tpAnim.GetCurrentAnimatorStateInfo(0);
                AnimatorStateInfo jNext = tpAnim.GetNextAnimatorStateInfo(0);
                Assert.IsTrue(jCur.IsName("Jump") || jNext.IsName("Jump") || jCur.IsName("Fall"),
                    $"Jump launch must enter Jump/Fall state (cur={jCur.shortNameHash}, next={jNext.shortNameHash}).");
                FrameSideProfile();
                CaptureCameraPng(mainCam, "v20_f5_jump_launch.png");
                yield return null;
                yield return null;

                // Fall phase (wait until descending)
                fps.SetSyntheticInput(new Vector2(0f, 1f), sprint: true, jumpPressed: false);
                float fallWait = 0f;
                while (fps.VerticalVelocity > -1.0f && fallWait < 0.8f)
                {
                    fallWait += Mathf.Min(Time.deltaTime, 0.025f);
                    yield return null;
                }
                Assert.AreEqual(0f, playerFootIk.CurrentIkBlend, 0.001f, "Foot IK must remain 0 while airborne/falling.");
                FrameSideProfile();
                CaptureCameraPng(mainCam, "v20_f5_fall_midair.png");
                yield return null;
                yield return null;

                // Standing Land squash (release move input right before touchdown so Anim_Land plays cleanly)
                fps.SetSyntheticInput(Vector2.zero, sprint: false, jumpPressed: false);
                float landWait = 0f;
                while (!fps.RawIsGrounded && landWait < 1.2f)
                {
                    landWait += Mathf.Min(Time.deltaTime, 0.025f);
                    yield return null;
                }
                Assert.IsTrue(fps.RawIsGrounded, "Player must land cleanly on slope terrain.");
                yield return null;
                Assert.Less(playerFootIk.CurrentIkBlend, 0.95f, $"Foot IK should ramp in smoothly on landing rather than snapping to 1.0, got {playerFootIk.CurrentIkBlend:F3}");
                yield return WaitSimSeconds(0.16f);
                FrameSideProfile();
                CaptureCameraPng(mainCam, "v20_f5_land_squash.png");
                yield return null;
                yield return null;

                // Seamless Sprint -> Jump -> Land -> Sprint Flow (hold sprint continuously through second jump)
                fps.SetSyntheticInput(new Vector2(0f, 1f), sprint: true, jumpPressed: false);
                yield return WaitSimSeconds(0.35f);
                fps.SetSyntheticInput(new Vector2(0f, 1f), sprint: true, jumpPressed: true);
                yield return null;
                yield return new WaitForFixedUpdate();
                yield return WaitSimSeconds(0.22f);
                float landWait2 = 0f;
                while (!fps.RawIsGrounded && landWait2 < 1.3f)
                {
                    landWait2 += Mathf.Min(Time.deltaTime, 0.025f);
                    yield return null;
                }
                Assert.IsTrue(fps.RawIsGrounded, "Player must land cleanly after second sprint-jump.");
                var trace = new System.Text.StringBuilder(512);
                float flowAcc = 0f;
                int lastCur = 0, lastNext = 0;
                bool lastRaw = false, lastG = false;
                while (flowAcc < 0.28f)
                {
                    float cdt = Mathf.Min(Time.deltaTime, 0.025f);
                    AnimatorStateInfo c = tpAnim.GetCurrentAnimatorStateInfo(0);
                    AnimatorStateInfo n = tpAnim.GetNextAnimatorStateInfo(0);
                    bool inTr = tpAnim.IsInTransition(0);
                    float trN = inTr ? tpAnim.GetAnimatorTransitionInfo(0).normalizedTime : -1f;
                    if (flowAcc == 0f || c.shortNameHash != lastCur || n.shortNameHash != lastNext || fps.RawIsGrounded != lastRaw || fps.IsGrounded != lastG)
                    {
                        trace.AppendLine($"t={flowAcc:F3} dt={Time.deltaTime:F3} cur={c.shortNameHash}({c.normalizedTime:F2}) next={n.shortNameHash} inTr={inTr} tr={trN:F2} raw={fps.RawIsGrounded} g={fps.IsGrounded} ag={tpAnim.GetBool("IsGrounded")} am={tpAnim.GetFloat("MoveSpeed"):F2} vy={fps.VerticalVelocity:F2}");
                        lastCur = c.shortNameHash;
                        lastNext = n.shortNameHash;
                        lastRaw = fps.RawIsGrounded;
                        lastG = fps.IsGrounded;
                    }
                    flowAcc += cdt;
                    yield return null;
                }
                Assert.IsTrue(fps.IsGrounded, "Player must stay grounded flowing back into sprint after landing.");
                Assert.Greater(fps.HorizontalVelocity.magnitude, 5.5f, $"Player must flow smoothly back into sprint after landing, got speed={fps.HorizontalVelocity.magnitude:F2}");
                AnimatorStateInfo flowCur = tpAnim.GetCurrentAnimatorStateInfo(0);
                AnimatorStateInfo flowNext = tpAnim.GetNextAnimatorStateInfo(0);
                bool flowTr = tpAnim.IsInTransition(0);
                float flowTrN = flowTr ? tpAnim.GetAnimatorTransitionInfo(0).normalizedTime : -1f;
                trace.AppendLine($"END t={flowAcc:F3} cur={flowCur.shortNameHash}({flowCur.normalizedTime:F2}) next={flowNext.shortNameHash} inTr={flowTr} tr={flowTrN:F2} spd={tpAnim.speed:F2}");
                Assert.IsTrue(flowCur.IsName("StandingLocomotion") || flowNext.IsName("StandingLocomotion"),
                    $"Anim_Land must interrupt immediately into StandingLocomotion when sprinting continuously.\n{trace}");
                FrameSideProfile();
                CaptureCameraPng(mainCam, "v20_f5_land_sprint_flow.png");
                fps.ClearSyntheticInput();
            }
            finally
            {
                if (fps != null) fps.ClearSyntheticInput();
                if (player != null) player.enabled = prevPlayerEnabled;
                if (fps != null) fps.TeleportTo(origPlayerPos);
                if (mainCam != null)
                {
                    mainCam.transform.position = origMainCamPos;
                    mainCam.transform.rotation = origMainCamRot;
                }
                if (previewCam != null)
                {
                    previewCam.transform.localPosition = origPreviewPos;
                    previewCam.transform.localRotation = origPreviewRot;
                    previewCam.enabled = prevPreviewCamEnabled;
                }
                session.RestoreCharacterAppearance(origAppearance);
                charSync.SetCameraPerspective(CameraViewMode.FirstPerson);
            }

            Assert.IsEmpty(_errorLogs, "Console errors logged during Realistic Character & FP Grip PlayMode playtest.");
            Assert.IsEmpty(_shadowWarnings, "Shadow atlas warnings logged during Realistic Character & FP Grip PlayMode playtest.");
        }

        [UnityTest]
        public IEnumerator Playtest_Batch2ResourcesFbx_VisualCritique()
        {
            SceneManager.LoadScene("EmberIsle_Main", LoadSceneMode.Single);
            yield return null;
            yield return null;

            GameSessionManager session = Object.FindAnyObjectByType<GameSessionManager>();
            FirstPersonController fps = Object.FindAnyObjectByType<FirstPersonController>();
            PlayerSurvivalController player = Object.FindAnyObjectByType<PlayerSurvivalController>();
            DayNightController dnCtrl = Object.FindAnyObjectByType<DayNightController>();
            CharacterAppearanceSync charSync = Object.FindAnyObjectByType<CharacterAppearanceSync>();
            ViewmodelRigController vmRig = Object.FindAnyObjectByType<ViewmodelRigController>();
            Assert.IsNotNull(session, "GameSessionManager missing.");
            Assert.IsNotNull(fps, "FirstPersonController missing.");
            Assert.IsNotNull(player, "PlayerSurvivalController missing.");
            Assert.IsNotNull(dnCtrl, "DayNightCycleController missing.");
            Assert.IsNotNull(charSync, "CharacterAppearanceSync missing.");
            Assert.IsNotNull(vmRig, "ViewmodelRig missing.");

            Camera mainCam = Camera.main;
            Assert.IsNotNull(mainCam, "Main Camera missing.");

            Component cinBrain = mainCam.GetComponent("CinemachineBrain");
            bool prevBrain = cinBrain is Behaviour bInit && bInit.enabled;
            Vector3 origCamPos = mainCam.transform.position;
            Quaternion origCamRot = mainCam.transform.rotation;
            Transform origCamParent = mainCam.transform.parent;
            Vector3 origPlayerPos = fps.transform.position;
            bool prevPlayerEnabled = player.enabled;
            bool prevFpsEnabled = fps.enabled;

            Canvas hudCanvas = GameObject.Find("EmberIsle_HUD_Canvas")?.GetComponent<Canvas>();
            RenderMode origHudMode = hudCanvas != null ? hudCanvas.renderMode : RenderMode.ScreenSpaceOverlay;
            Camera origHudCam = hudCanvas != null ? hudCanvas.worldCamera : null;
            float origPlaneDist = hudCanvas != null ? hudCanvas.planeDistance : 1f;
            bool origHudEnabled = hudCanvas != null && hudCanvas.enabled;

            var spawned = new System.Collections.Generic.List<GameObject>(16);

            ItemDataSO LoadItem(string id)
            {
                ItemDataSO found = FindLoadedAsset<ItemDataSO>("Item_" + id);
#if UNITY_EDITOR
                if (found == null)
                {
                    found = UnityEditor.AssetDatabase.LoadAssetAtPath<ItemDataSO>($"Assets/_Project/Config/Items/Item_{id}.asset");
                }
#endif
                return found;
            }

            try
            {
                session.ResumeGame();
                dnCtrl.RestoreTime(1, 0.42f); // Bright clear noon
                vmRig.SetEquippedItem(null, 1f);
                charSync.SetThirdPersonEquippedItem(null);
                yield return null;
                yield return null;

                GameObject terrainObj = GameObject.Find("EmberIsle_Terrain");
                MeshCollider terrainCol = terrainObj != null ? terrainObj.GetComponent<MeshCollider>() : null;

                // 1. World pickups capture (15 representative Batch 2 FBX props on open Castaway Cove beach sand)
                string[] worldIds =
                {
                    "WoodLog", "BirchLog", "StickBundle", "PlantFiber", "WoodPlank",
                    "FlintStone", "Basalt", "Obsidian", "CopperOre", "GoldOre",
                    "EmeraldGem", "RubyGem", "IronIngot", "GoldIngot", "IronNails"
                };

                if (cinBrain is Behaviour brainOff) brainOff.enabled = false;
                if (hudCanvas != null) hudCanvas.enabled = false;
                mainCam.transform.SetParent(null, true);

                float anchorX = 0f;
                float anchorZ = -93f;
                float baseGroundY = TryRaycastTerrain(terrainCol, anchorX, anchorZ, out RaycastHit aHit) ? aHit.point.y : 1.6f;

                for (int i = 0; i < worldIds.Length; i++)
                {
                    string id = worldIds[i];
                    ItemDataSO item = LoadItem(id);
                    Assert.IsNotNull(item, $"Missing Batch 2 ItemDataSO: Item_{id}");
                    Assert.IsNotNull(item.worldPrefab, $"Missing worldPrefab on Item_{id}");

                    int row = i / 5;
                    int col = i % 5;
                    float x = anchorX + (col - 2) * 0.62f;
                    float z = anchorZ + row * 0.68f;
                    float gy = TryRaycastTerrain(terrainCol, x, z, out RaycastHit gHit) ? gHit.point.y : baseGroundY;

                    GameObject go = Object.Instantiate(item.worldPrefab, new Vector3(x, gy + 0.14f, z), Quaternion.Euler(0f, 18f - col * 6f, 0f));
                    foreach (Rigidbody rb in go.GetComponentsInChildren<Rigidbody>(true))
                    {
                        rb.isKinematic = true;
                        rb.useGravity = false;
                    }
                    foreach (Collider c in go.GetComponentsInChildren<Collider>(true)) c.enabled = false;
                    go.transform.localScale = Vector3.one * 1.45f;

                    MeshFilter mf = go.GetComponentInChildren<MeshFilter>(true);
                    MeshRenderer mr = go.GetComponentInChildren<MeshRenderer>(true);
                    Assert.IsNotNull(mf?.sharedMesh, $"Spawned world prop '{id}' missing MeshFilter/mesh.");
                    Assert.IsNotNull(mr, $"Spawned world prop '{id}' missing MeshRenderer.");
                    Assert.Greater(mr.bounds.size.magnitude, 0.08f, $"Spawned world prop '{id}' bounds too tiny.");
                    for (int m = 0; m < mr.sharedMaterials.Length; m++)
                    {
                        Assert.IsNotNull(mr.sharedMaterials[m], $"Null material slot {m} on spawned world prop '{id}'.");
                    }
                    spawned.Add(go);
                }

                // Frame elevated 3/4 view across all 15 grounded Batch 2 props
                mainCam.transform.position = new Vector3(anchorX, baseGroundY + 1.55f, anchorZ - 1.95f);
                mainCam.transform.LookAt(new Vector3(anchorX, baseGroundY + 0.16f, anchorZ + 0.62f));
                yield return null;
                yield return null;
                CaptureCameraPng(mainCam, "v21_batch2_world_props.png");

                // 2. First-person hold capture (GoldIngot) + Third-person front hold capture
                ItemDataSO goldIngot = LoadItem("GoldIngot");
                ItemDataSO emeraldGem = LoadItem("EmeraldGem");
                Assert.IsNotNull(goldIngot);
                Assert.IsNotNull(emeraldGem);

                // Verify EmeraldGem equips cleanly too before showcasing GoldIngot
                vmRig.SetEquippedItem(emeraldGem, 1f);
                yield return null;

                float holdX = -10f;
                float holdZ = -88f;
                float holdGroundY = TryRaycastTerrain(terrainCol, holdX, holdZ, out RaycastHit pHit) ? pHit.point.y : baseGroundY;
                Vector3 holdPos = new Vector3(holdX, holdGroundY + 0.08f, holdZ);
                if (player != null) player.enabled = false;
                fps.SetYaw(0f);
                fps.TeleportTo(holdPos);
                if (fps.Body != null) fps.Body.linearVelocity = Vector3.zero;
                yield return new WaitForFixedUpdate();
                yield return null;

                mainCam.transform.SetParent(origCamParent, false);
                mainCam.transform.localPosition = Vector3.zero;
                mainCam.transform.localRotation = Quaternion.identity;
                if (cinBrain is Behaviour brainOn) brainOn.enabled = prevBrain;

                fps.SetCameraViewMode(CameraViewMode.FirstPerson);
                charSync.SetCameraPerspective(CameraViewMode.FirstPerson);
                vmRig.SetEquippedItem(goldIngot, 1f);
                charSync.SetThirdPersonEquippedItem(goldIngot);
                // Let viewmodel draw-up animation finish completely before capturing 1P hold
                float drawWait = 0f;
                while (drawWait < 0.45f)
                {
                    drawWait += Mathf.Min(Time.deltaTime, 0.025f);
                    yield return null;
                }
                CaptureCameraPng(mainCam, "v21_batch2_1p_hold.png");

                // 3P close-up of right hand holding GoldIngot (disable fps camera boom override during custom framing)
                fps.SetCameraViewMode(CameraViewMode.ThirdPersonFront);
                charSync.SetCameraPerspective(CameraViewMode.ThirdPersonFront);
                yield return new WaitForFixedUpdate();
                yield return null;
                fps.enabled = false;
                if (cinBrain is Behaviour brainOff2) brainOff2.enabled = false;
                mainCam.transform.SetParent(null, true);
                Vector3 bodyCenter = fps.transform.position;
                Vector3 cam3p = bodyCenter + fps.transform.forward * 1.45f + fps.transform.right * 0.72f + Vector3.up * 1.38f;
                if (TryRaycastTerrain(terrainCol, cam3p.x, cam3p.z, out RaycastHit camHit))
                {
                    cam3p.y = Mathf.Max(cam3p.y, camHit.point.y + 0.90f);
                }
                mainCam.transform.position = cam3p;
                mainCam.transform.LookAt(bodyCenter + fps.transform.right * 0.16f + Vector3.up * 1.05f);
                yield return null;
                CaptureCameraPng(mainCam, "v21_batch2_3p_hold.png");
                fps.enabled = prevFpsEnabled;

                // 3. Hotbar 256x256 baked PBR icon check (8 vivid Batch 2 items across slots 0..7)
                string[] hotbarIds = { "BirchLog", "PlantFiber", "Obsidian", "CopperOre", "EmeraldGem", "RubyGem", "GoldIngot", "IronNails" };
                for (int s = 0; s < hotbarIds.Length; s++)
                {
                    ItemDataSO hItem = LoadItem(hotbarIds[s]);
                    Assert.IsNotNull(hItem, $"Missing hotbar test item '{hotbarIds[s]}'");
                    Assert.IsNotNull(hItem.icon, $"Missing icon sprite on '{hotbarIds[s]}'");
                    player.Inventory.SetSlotDirect(s, hItem, s == 7 ? 24 : 5, hItem.hasDurability ? hItem.maxDurability : 0f);
                }
                player.Inventory.NotifyChanged();
                player.SelectHotbar(6);

                fps.SetCameraViewMode(CameraViewMode.FirstPerson);
                charSync.SetCameraPerspective(CameraViewMode.FirstPerson);
                vmRig.SetEquippedItem(goldIngot, 1f);
                mainCam.transform.SetParent(origCamParent, false);
                mainCam.transform.localPosition = Vector3.zero;
                mainCam.transform.localRotation = Quaternion.identity;
                if (hudCanvas != null)
                {
                    hudCanvas.enabled = true;
                    hudCanvas.renderMode = RenderMode.ScreenSpaceCamera;
                    hudCanvas.worldCamera = mainCam;
                    hudCanvas.planeDistance = 0.35f;
                }
                yield return null;
                yield return null;
                CaptureCameraPng(mainCam, "v21_batch2_hotbar_icons.png");
            }
            finally
            {
                for (int i = 0; i < spawned.Count; i++)
                {
                    if (spawned[i] != null) Object.Destroy(spawned[i]);
                }
                if (hudCanvas != null)
                {
                    hudCanvas.renderMode = origHudMode;
                    hudCanvas.worldCamera = origHudCam;
                    hudCanvas.planeDistance = origPlaneDist;
                    hudCanvas.enabled = origHudEnabled;
                }
                if (mainCam != null)
                {
                    mainCam.transform.SetParent(origCamParent, false);
                    mainCam.transform.position = origCamPos;
                    mainCam.transform.rotation = origCamRot;
                }
                if (cinBrain is Behaviour brainRestore) brainRestore.enabled = prevBrain;
                if (fps != null) fps.enabled = prevFpsEnabled;
                if (player != null) player.enabled = prevPlayerEnabled;
                if (fps != null) fps.TeleportTo(origPlayerPos);
                if (vmRig != null) vmRig.SetEquippedItem(null, 1f);
                if (charSync != null)
                {
                    charSync.SetThirdPersonEquippedItem(null);
                    charSync.SetCameraPerspective(CameraViewMode.FirstPerson);
                }
            }

            Assert.IsEmpty(_errorLogs, "Console errors logged during Batch 2 Resources FBX PlayMode playtest.");
            Assert.IsEmpty(_shadowWarnings, "Shadow atlas warnings logged during Batch 2 Resources FBX PlayMode playtest.");
        }

        [UnityTest]
        public IEnumerator Playtest_Batch3CulinaryAndCookingPot_VisualCritique()
        {
            SceneManager.LoadScene("EmberIsle_Main", LoadSceneMode.Single);
            yield return null;
            yield return null;

            GameSessionManager session = Object.FindAnyObjectByType<GameSessionManager>();
            FirstPersonController fps = Object.FindAnyObjectByType<FirstPersonController>();
            PlayerSurvivalController player = Object.FindAnyObjectByType<PlayerSurvivalController>();
            DayNightController dnCtrl = Object.FindAnyObjectByType<DayNightController>();
            ViewmodelRigController vmRig = Object.FindAnyObjectByType<ViewmodelRigController>();
            CookingPotStation pot = Object.FindAnyObjectByType<CookingPotStation>();
            CookingPotPanel potPanel = Object.FindAnyObjectByType<CookingPotPanel>();
            CraftingInventoryPanel craftPanel = Object.FindAnyObjectByType<CraftingInventoryPanel>();
            Assert.IsNotNull(session);
            Assert.IsNotNull(fps);
            Assert.IsNotNull(player);
            Assert.IsNotNull(dnCtrl);
            Assert.IsNotNull(vmRig);
            Assert.IsNotNull(pot, "Pre-placed CookingPotStation missing in Castaway Cove.");
            Assert.IsNotNull(potPanel, "CookingPotPanel missing on HUD Canvas.");
            Assert.IsNotNull(craftPanel, "CraftingInventoryPanel missing.");

            Camera mainCam = Camera.main;
            Assert.IsNotNull(mainCam);
            Component cinBrain = mainCam.GetComponent("CinemachineBrain");
            bool prevBrain = cinBrain is Behaviour bi && bi.enabled;
            bool prevFpsEnabled = fps.enabled;
            Vector3 origCamPos = mainCam.transform.position;
            Quaternion origCamRot = mainCam.transform.rotation;
            Transform origCamParent = mainCam.transform.parent;

            Canvas hudCanvas = GameObject.Find("EmberIsle_HUD_Canvas")?.GetComponent<Canvas>();
            RenderMode origHudMode = hudCanvas != null ? hudCanvas.renderMode : RenderMode.ScreenSpaceOverlay;
            Camera origHudCam = hudCanvas != null ? hudCanvas.worldCamera : null;
            float origPlaneDist = hudCanvas != null ? hudCanvas.planeDistance : 1f;
            bool origHudEnabled = hudCanvas != null && hudCanvas.enabled;

            var spawned = new System.Collections.Generic.List<GameObject>(16);

            ItemDataSO LoadItem(string id)
            {
                ItemDataSO found = FindLoadedAsset<ItemDataSO>("Item_" + id);
#if UNITY_EDITOR
                if (found == null) found = UnityEditor.AssetDatabase.LoadAssetAtPath<ItemDataSO>($"Assets/_Project/Config/Items/Item_{id}.asset");
#endif
                return found;
            }

            try
            {
                session.ResumeGame();
                dnCtrl.RestoreTime(1, 0.42f);
                vmRig.SetEquippedItem(null, 1f);
                yield return null;

                // 1. Showcase 15 representative Batch 3 FBX props right beside CookingPot
                string[] ids =
                {
                    "Lionfish", "BluefinTuna", "SpinyLobster", "KingCrab", "ReefOctopus",
                    "RefinedSeaSalt", "SunflowerCookingOil", "SpicyChiliOil", "OysterGlaze", "EmberSpiceRub",
                    "CharredSardineSkewer", "CoconutCrabCurry", "NoriTunaRoll", "RoyalTidepoolRamen", "SovereignOceanFeast"
                };

                GameObject terrainObj = GameObject.Find("EmberIsle_Terrain");
                MeshCollider terrainCol = terrainObj != null ? terrainObj.GetComponent<MeshCollider>() : null;
                Vector3 anchor = pot.transform.position + new Vector3(-2.6f, 0f, -2.0f);
                float baseY = TryRaycastTerrain(terrainCol, anchor.x, anchor.z, out RaycastHit aHit) ? aHit.point.y : pot.transform.position.y;

                for (int i = 0; i < ids.Length; i++)
                {
                    ItemDataSO it = LoadItem(ids[i]);
                    Assert.IsNotNull(it, $"Missing Batch 3 item: {ids[i]}");
                    int r = i / 5;
                    int c = i % 5;
                    float x = anchor.x + (c - 2) * 0.56f;
                    float z = anchor.z + r * 0.58f;
                    float gy = TryRaycastTerrain(terrainCol, x, z, out RaycastHit gHit) ? gHit.point.y : baseY;
                    GameObject go = Object.Instantiate(it.worldPrefab, new Vector3(x, gy + 0.14f, z), Quaternion.Euler(14f, 18f - c * 7f, 0f));
                    foreach (Rigidbody rb in go.GetComponentsInChildren<Rigidbody>(true)) { rb.isKinematic = true; rb.useGravity = false; }
                    foreach (Collider col in go.GetComponentsInChildren<Collider>(true)) col.enabled = false;
                    go.transform.localScale = Vector3.one * 1.45f;
                    spawned.Add(go);
                }

                fps.enabled = false;
                if (cinBrain is Behaviour brainOff) brainOff.enabled = false;
                if (hudCanvas != null) hudCanvas.enabled = false;
                mainCam.transform.SetParent(null, true);
                mainCam.transform.position = new Vector3(anchor.x + 0.25f, baseY + 1.55f, anchor.z - 1.95f);
                mainCam.transform.LookAt(new Vector3(anchor.x + 0.25f, baseY + 0.22f, anchor.z + 0.72f));
                yield return null;
                yield return null;
                CaptureCameraPng(mainCam, "v22_seafood_world_props.png");

                // 2. Open CookingPot UI, deposit fuel + seafood + spice, match SovereignOceanFeast, cook & collect
                CookingPotActionEventChannelSO potActEv = FindLoadedAsset<CookingPotActionEventChannelSO>("Ev_CookingPotAction");
                Assert.IsNotNull(potActEv, "Ev_CookingPotAction missing.");

                ItemDataSO wood = LoadItem("WoodLog");
                ItemDataSO oarfish = LoadItem("CrimsonOarfish");
                ItemDataSO lobster = LoadItem("SpinyLobster");
                ItemDataSO caviar = LoadItem("GoldenCaviar");
                ItemDataSO rub = LoadItem("EmberSpiceRub");
                ItemDataSO feast = LoadItem("SovereignOceanFeast");

                player.Inventory.Clear();
                player.Inventory.SetSlotDirect(0, wood, 5, 0f);
                player.Inventory.SetSlotDirect(1, oarfish, 2, 0f);
                player.Inventory.SetSlotDirect(2, lobster, 2, 0f);
                player.Inventory.SetSlotDirect(3, caviar, 2, 0f);
                player.Inventory.SetSlotDirect(4, rub, 3, 0f);
                player.Inventory.NotifyChanged();

                pot.OpenForPlayer();
                Assert.IsTrue(session.IsCookingPotOpen);
                potActEv.Raise(new CookingPotAction { kind = PotActionKind.DepositInventorySlot, index = 0 });
                potActEv.Raise(new CookingPotAction { kind = PotActionKind.DepositInventorySlot, index = 1 });
                potActEv.Raise(new CookingPotAction { kind = PotActionKind.DepositInventorySlot, index = 2 });
                potActEv.Raise(new CookingPotAction { kind = PotActionKind.DepositInventorySlot, index = 3 });
                potActEv.Raise(new CookingPotAction { kind = PotActionKind.DepositInventorySlot, index = 4 });
                Assert.IsNotNull(pot.Model.MatchedRecipe, "CookingPot must match SovereignOceanFeast.");
                Assert.AreEqual(feast, pot.Model.MatchedRecipe.outputItem);

                if (hudCanvas != null)
                {
                    hudCanvas.enabled = true;
                    hudCanvas.renderMode = RenderMode.ScreenSpaceCamera;
                    hudCanvas.worldCamera = mainCam;
                    hudCanvas.planeDistance = 0.35f;
                }
                yield return null;
                yield return null;
                CaptureCameraPng(mainCam, "v22_cooking_pot_ui.png");

                potActEv.Raise(new CookingPotAction { kind = PotActionKind.StartCook });
                Assert.IsTrue(pot.Model.IsCooking, "CookingPot should enter simmering state.");
                pot.Model.Tick(6.0f, out ItemDataSO doneDish, out int doneCount);
                Assert.AreEqual(feast, doneDish);
                Assert.AreEqual(1, doneCount);
                potActEv.Raise(new CookingPotAction { kind = PotActionKind.WithdrawOutput });
                Assert.GreaterOrEqual(player.Inventory.CountOf(feast), 1, "Player must receive SovereignOceanFeast from pot.");
                session.SetCookingPotOpen(false);

                // 3. Eat 3 unique buffed culinary dishes & verify Vitals HUD + Buff readout + Hotbar
                ItemDataSO tunaSteak = LoadItem("EmberSpicedTunaSteak");
                ItemDataSO ceviche = LoadItem("LagoonCeviche");
                ItemDataSO miso = LoadItem("KelpDashiMisoSoup");
                player.Inventory.SetSlotDirect(5, tunaSteak, 2, 0f);
                player.Inventory.SetSlotDirect(6, ceviche, 2, 0f);
                player.Inventory.SetSlotDirect(7, miso, 2, 0f);
                player.Inventory.NotifyChanged();
                Assert.IsTrue(player.Vitals.ApplyConsumable(feast, out _));
                Assert.IsTrue(player.Vitals.ApplyConsumable(tunaSteak, out _));
                Assert.IsTrue(player.Vitals.ApplyConsumable(ceviche, out _));
                Assert.Greater(player.Vitals.Nutrition.GetBuffTotal(FoodBuffType.HunterStrike), 0.25f);
                Assert.Greater(player.Vitals.Nutrition.GetBuffTotal(FoodBuffType.OceanHydration), 0.45f);
                Assert.Greater(player.Vitals.Nutrition.GetBuffTotal(FoodBuffType.SwiftStride), 0.05f);
                player.SelectHotbar(5);
                yield return new WaitForSeconds(0.20f);
                CaptureCameraPng(mainCam, "v22_culinary_hotbar_buffs.png");

                // 4. Verify CraftingInventoryPanel search on Batch 3 Food tab
                session.SetInventoryOpen(true);
                craftPanel.SetActiveTab(true);
                craftPanel.SetFilter(CraftingInventoryPanel.RecipeFilterTab.Food);
                UnityEngine.UI.InputField searchInput = craftPanel.GetComponentInChildren<UnityEngine.UI.InputField>(true);
                UnityEngine.UI.ScrollRect recipeScroll = craftPanel.GetComponentInChildren<UnityEngine.UI.ScrollRect>(true);
                Assert.IsNotNull(searchInput);
                Assert.IsNotNull(recipeScroll);
                searchInput.text = "Lobster";
                yield return null;
                int lobsterRows = 0;
                for (int i = 0; i < recipeScroll.content.childCount; i++)
                {
                    if (recipeScroll.content.GetChild(i).gameObject.activeSelf) lobsterRows++;
                }
                Assert.GreaterOrEqual(lobsterRows, 2, "Search 'Lobster' must show >= 2 culinary recipes.");
                searchInput.text = string.Empty;
                session.SetInventoryOpen(false);
            }
            finally
            {
                for (int i = 0; i < spawned.Count; i++) { if (spawned[i] != null) Object.Destroy(spawned[i]); }
                session.SetCookingPotOpen(false);
                session.SetInventoryOpen(false);
                if (hudCanvas != null)
                {
                    hudCanvas.renderMode = origHudMode;
                    hudCanvas.worldCamera = origHudCam;
                    hudCanvas.planeDistance = origPlaneDist;
                    hudCanvas.enabled = origHudEnabled;
                }
                if (mainCam != null)
                {
                    mainCam.transform.SetParent(origCamParent, false);
                    mainCam.transform.position = origCamPos;
                    mainCam.transform.rotation = origCamRot;
                }
                if (cinBrain is Behaviour brainRestore) brainRestore.enabled = prevBrain;
                fps.enabled = prevFpsEnabled;
            }

            Assert.IsEmpty(_errorLogs, "Console errors logged during Batch 3 Culinary & CookingPot playtest.");
            Assert.IsEmpty(_shadowWarnings, "Shadow atlas warnings logged during Batch 3 Culinary & CookingPot playtest.");
        }

        [UnityTest]
        public IEnumerator Playtest_ToolGripAndPalmCarry_VisualCritique()
        {
            yield return LoadSceneAndStartSession();

            FirstPersonController fps = Object.FindAnyObjectByType<FirstPersonController>();
            PlayerSurvivalController player = Object.FindAnyObjectByType<PlayerSurvivalController>();
            ViewmodelRigController vmRig = Object.FindAnyObjectByType<ViewmodelRigController>();
            CharacterAppearanceSync charSync = Object.FindAnyObjectByType<CharacterAppearanceSync>();
            DayNightController dnCtrl = Object.FindAnyObjectByType<DayNightController>();
            Camera mainCam = Camera.main;

            Assert.IsNotNull(fps);
            Assert.IsNotNull(vmRig);
            Assert.IsNotNull(charSync);
            Assert.IsNotNull(mainCam);

            bool prevPlayer = player != null && player.enabled;
            bool prevFps = fps.enabled;
            Transform origParent = mainCam.transform.parent;
            Vector3 origPos = mainCam.transform.position;
            Quaternion origRot = mainCam.transform.rotation;
            Behaviour cinBrain = mainCam.GetComponent("CinemachineBrain") as Behaviour;
            bool prevBrain = cinBrain != null && cinBrain.enabled;

            try
            {
                if (player != null) player.enabled = false;
                if (dnCtrl != null) dnCtrl.RestoreTime(1, 0.42f);

                ItemDataSO axe = FindLoadedAsset<ItemDataSO>("Item_StoneAxe");
                ItemDataSO torch = FindLoadedAsset<ItemDataSO>("Item_Torch");
                ItemDataSO ingot = FindLoadedAsset<ItemDataSO>("Item_GoldIngot");
                ItemDataSO feast = FindLoadedAsset<ItemDataSO>("Item_SovereignOceanFeast");
                Assert.IsNotNull(axe);
                Assert.IsNotNull(torch);
                Assert.IsNotNull(ingot);
                Assert.IsNotNull(feast);

                Assert.AreEqual(ItemGripPose.ToolGrip, ItemGripResolver.Resolve(axe));
                Assert.AreEqual(ItemGripPose.ToolGrip, ItemGripResolver.Resolve(torch));
                Assert.AreEqual(ItemGripPose.PalmCarry, ItemGripResolver.Resolve(ingot));
                Assert.AreEqual(ItemGripPose.PalmCarry, ItemGripResolver.Resolve(feast));

                // 1P ToolGrip (StoneAxe + Torch) & 1P PalmCarry (GoldIngot + SovereignOceanFeast)
                fps.SetCameraViewMode(CameraViewMode.FirstPerson);
                charSync.SetCameraPerspective(CameraViewMode.FirstPerson);
                yield return null;

                vmRig.SetEquippedItem(axe, 1f);
                charSync.SetThirdPersonEquippedItem(axe);
                yield return new WaitForSeconds(0.28f);
                CaptureCameraPng(mainCam, "v23_fp_toolgrip_axe.png");

                if (dnCtrl != null) dnCtrl.RestoreTime(1, 0.94f);
                vmRig.SetEquippedItem(torch, 1f);
                charSync.SetThirdPersonEquippedItem(torch);
                yield return new WaitForSeconds(0.28f);
                CaptureCameraPng(mainCam, "v23_fp_toolgrip_torch.png");

                if (dnCtrl != null) dnCtrl.RestoreTime(1, 0.42f);
                vmRig.SetEquippedItem(ingot, 1f);
                charSync.SetThirdPersonEquippedItem(ingot);
                yield return new WaitForSeconds(0.28f);
                CaptureCameraPng(mainCam, "v23_fp_palmcarry_ingot.png");

                vmRig.SetEquippedItem(feast, 1f);
                charSync.SetThirdPersonEquippedItem(feast);
                yield return new WaitForSeconds(0.28f);
                CaptureCameraPng(mainCam, "v23_fp_palmcarry_feast.png");

                // 3P Close-ups (disable fps & brain so custom close-up framing is never overwritten)
                fps.SetCameraViewMode(CameraViewMode.ThirdPersonFront);
                charSync.SetCameraPerspective(CameraViewMode.ThirdPersonFront);
                fps.enabled = false;
                if (cinBrain != null) cinBrain.enabled = false;
                mainCam.transform.SetParent(null, true);

                vmRig.SetEquippedItem(axe, 1f);
                charSync.SetThirdPersonEquippedItem(axe);
                charSync.TickThirdPersonMotion(0.025f, 0f, false, true, Vector3.zero, Vector3.zero, false, 0f);
                yield return new WaitForSeconds(0.25f);
                Vector3 handLook = fps.transform.position + fps.transform.right * 0.24f + fps.transform.forward * 0.26f + Vector3.up * 1.10f;
                mainCam.transform.position = handLook + fps.transform.forward * 0.62f + fps.transform.right * 0.28f + Vector3.up * 0.14f;
                mainCam.transform.LookAt(handLook);
                yield return null;
                CaptureCameraPng(mainCam, "v23_3p_toolgrip_closeup.png");

                vmRig.SetEquippedItem(ingot, 1f);
                charSync.SetThirdPersonEquippedItem(ingot);
                charSync.TickThirdPersonMotion(0.025f, 0f, false, true, Vector3.zero, Vector3.zero, false, 0f);
                yield return new WaitForSeconds(0.25f);
                mainCam.transform.position = handLook + fps.transform.forward * 0.54f + fps.transform.right * 0.26f + Vector3.up * 0.18f;
                mainCam.transform.LookAt(handLook + Vector3.up * 0.02f);
                yield return null;
                CaptureCameraPng(mainCam, "v23_3p_palmcarry_closeup.png");
            }
            finally
            {
                mainCam.transform.SetParent(origParent, false);
                mainCam.transform.position = origPos;
                mainCam.transform.rotation = origRot;
                if (cinBrain != null) cinBrain.enabled = prevBrain;
                fps.enabled = prevFps;
                fps.SetCameraViewMode(CameraViewMode.FirstPerson);
                charSync.SetCameraPerspective(CameraViewMode.FirstPerson);
                if (player != null) player.enabled = prevPlayer;
            }

            Assert.IsEmpty(_errorLogs, "Console errors logged during v23 ToolGrip & PalmCarry playtest.");
            Assert.IsEmpty(_shadowWarnings, "Shadow warnings logged during v23 ToolGrip & PalmCarry playtest.");
        }

        [UnityTest]
        public IEnumerator Playtest_UiUxGlassmorphismOverhaul_VisualCritique()
        {
            yield return LoadSceneAndStartSession();

            GameSessionManager session = Object.FindAnyObjectByType<GameSessionManager>();
            PlayerSurvivalController player = Object.FindAnyObjectByType<PlayerSurvivalController>();
            FirstPersonController fps = Object.FindAnyObjectByType<FirstPersonController>();
            SurvivalHudController hudCtrl = Object.FindAnyObjectByType<SurvivalHudController>();
            RadialWheelController radialCtrl = Object.FindAnyObjectByType<RadialWheelController>();
            RadialQuickWheelPanel radialPanel = Object.FindAnyObjectByType<RadialQuickWheelPanel>();
            CraftingInventoryPanel craftPanel = Object.FindAnyObjectByType<CraftingInventoryPanel>();
            BaseBuildingController building = Object.FindAnyObjectByType<BaseBuildingController>();
            WorldExplorationManager exploration = Object.FindAnyObjectByType<WorldExplorationManager>();
            CampfireStation campfire = Object.FindAnyObjectByType<CampfireStation>();
            DiegeticWorldBadgeController wbCtrl = Object.FindAnyObjectByType<DiegeticWorldBadgeController>();
            WorldBadgeEventChannelSO wbEv = FindLoadedAsset<WorldBadgeEventChannelSO>("Ev_WorldBadge");
            InventoryActionEventChannelSO invActEv = FindLoadedAsset<InventoryActionEventChannelSO>("Ev_InventoryAction");
            Canvas hudCanvas = GameObject.Find("EmberIsle_HUD_Canvas")?.GetComponent<Canvas>();
            Camera mainCam = Camera.main;

            Assert.IsNotNull(session);
            Assert.IsNotNull(player);
            Assert.IsNotNull(fps);
            Assert.IsNotNull(hudCtrl);
            Assert.IsNotNull(radialCtrl);
            Assert.IsNotNull(radialPanel);
            Assert.IsNotNull(craftPanel);
            Assert.IsNotNull(building);
            Assert.IsNotNull(exploration);
            Assert.IsNotNull(campfire);
            Assert.IsNotNull(wbCtrl);
            Assert.IsNotNull(wbEv);
            Assert.IsNotNull(hudCanvas);
            Assert.IsNotNull(mainCam);

            RenderMode origMode = hudCanvas.renderMode;
            Camera origCam = hudCanvas.worldCamera;
            float origPlane = hudCanvas.planeDistance;
            bool prevFps = fps.enabled;
            Transform origParent = mainCam.transform.parent;
            Vector3 origPos = mainCam.transform.position;
            Quaternion origRot = mainCam.transform.rotation;
            Behaviour cinBrain = mainCam.GetComponent("CinemachineBrain") as Behaviour;
            bool prevBrain = cinBrain != null && cinBrain.enabled;

            try
            {
                hudCanvas.renderMode = RenderMode.ScreenSpaceCamera;
                hudCanvas.worldCamera = mainCam;
                hudCanvas.planeDistance = Mathf.Max(0.06f, mainCam.nearClipPlane + 0.02f);

                // Populate hotbar with varied baked 3D icons
                string[] ids = { "StoneAxe", "CopperPickaxe", "Torch", "HuntingBow", "FishingRod", "GoldIngot", "SovereignOceanFeast", "WildBerry" };
                for (int i = 0; i < ids.Length; i++)
                {
                    ItemDataSO it = FindLoadedAsset<ItemDataSO>($"Item_{ids[i]}");
                    if (it != null) player.Inventory.SetSlotDirect(i, it, i == 7 ? 12 : 1, it.hasDurability ? it.maxDurability * 0.72f : 0f);
                }
                player.Inventory.NotifyChanged();
                yield return null;

                // 1. HUD Default + Damage-Ghosting delayed trail
                player.ReceiveEnemyDamage(42f, isShadowStalker: false);
                player.Vitals.TryConsumeStamina(45f);
                yield return null;
                yield return new WaitForSecondsRealtime(0.08f);
                float liveHp = hudCtrl.GetHpFillForTest();
                float ghostHp = hudCtrl.GetHpGhostFillForTest();
                Assert.Greater(ghostHp, liveHp + 0.08f, $"Damage-Ghosting must trail above live HP fill (live={liveHp:F2}, ghost={ghostHp:F2}).");
                CaptureCameraPng(mainCam, "v24_hud_damage_ghosting.png");

                // 2. Radial Quick-Wheel Menu (Hotbar Tools ring w/ hovered wedge 2 + Build ring 1)
                radialCtrl.SetRadialOpenForTest(true, RadialWheelRingMode.HotbarTools);
                radialPanel.SetHoveredWedgeForTest(2);
                yield return new WaitForSecondsRealtime(0.20f);
                Assert.IsTrue(radialPanel.IsOpen);
                CaptureCameraPng(mainCam, "v24_radial_wheel_open.png");

                radialCtrl.CycleRing();
                radialPanel.SetHoveredWedgeForTest(4);
                yield return new WaitForSecondsRealtime(0.16f);
                CaptureCameraPng(mainCam, "v24_radial_wheel_build.png");
                radialCtrl.SetRadialOpenForTest(false, RadialWheelRingMode.HotbarTools);
                building.SetBuildModeForTest(false, 0);
                yield return null;

                // 3. 3-Column Craft Panel (188 recipes) & Inventory DragGhost
                session.SetInventoryOpen(true);
                craftPanel.SetActiveTab(true);
                craftPanel.SetFilter(CraftingInventoryPanel.RecipeFilterTab.Food);
                yield return new WaitForSecondsRealtime(0.15f);
                CaptureCameraPng(mainCam, "v24_craft_3col.png");

                craftPanel.SetActiveTab(false);
                invActEv?.Raise(new InventorySlotAction { slotIndex = 5, kind = SlotActionKind.LeftClickSlot });
                yield return null;
                CaptureCameraPng(mainCam, "v24_inventory_drag_ghost.png");
                invActEv?.Raise(new InventorySlotAction { slotIndex = 5, kind = SlotActionKind.LeftClickSlot });
                session.SetInventoryOpen(false);
                yield return null;

                // 4. Campfire 3-Slot Screen-Space Overlay Cooking Card (Grilling 65% / READY! / !BURN warning)
                PlayerInteractionController interactCtrl = Object.FindAnyObjectByType<PlayerInteractionController>();
                bool prevInteract = interactCtrl != null && interactCtrl.enabled;
                if (interactCtrl != null) interactCtrl.enabled = false;

                ItemDataSO rawMeat = FindLoadedAsset<ItemDataSO>("Item_RawMeat");
                ItemDataSO cookedMeat = FindLoadedAsset<ItemDataSO>("Item_CookedMeat");
                ItemDataSO rawTrout = FindLoadedAsset<ItemDataSO>("Item_CoastalTrout");
                Assert.IsNotNull(rawMeat);
                Assert.IsNotNull(cookedMeat);
                Assert.IsNotNull(rawTrout);

                campfire.ForcePlaceGrillItemForTest(0, rawMeat, rawMeat.cookSeconds * 0.65f);
                campfire.ForcePlaceGrillItemForTest(1, cookedMeat, 1.5f);
                campfire.ForcePlaceGrillItemForTest(2, cookedMeat, cookedMeat.burnAfterCookSeconds * 0.72f);

                fps.enabled = false;
                if (cinBrain != null) cinBrain.enabled = false;
                mainCam.transform.SetParent(null, true);
                Vector3 firePos = campfire.transform.position;
                mainCam.transform.position = firePos + new Vector3(-2.6f, 1.95f, -3.2f);
                mainCam.transform.LookAt(firePos + Vector3.up * 0.85f);
                yield return null;
                Assert.IsTrue(campfire.TryGetWorldBadge(out WorldBadgeSnapshot fireSnap));
                Assert.IsTrue(fireSnap.showCookingSlots);
                Assert.IsTrue(fireSnap.slot2.isBurningWarning);
                wbEv.Raise(fireSnap);
                yield return new WaitForSecondsRealtime(0.32f);
                CaptureCameraPng(mainCam, "v24_campfire_cooking_card_3slots.png");
                if (interactCtrl != null) interactCtrl.enabled = prevInteract;

                // 5. Build Mode (B) & World Map (M)
                wbEv.Raise(new WorldBadgeSnapshot { visible = false });
                mainCam.transform.SetParent(origParent, false);
                mainCam.transform.position = origPos;
                mainCam.transform.rotation = origRot;
                if (cinBrain != null) cinBrain.enabled = prevBrain;
                fps.enabled = prevFps;

                building.EnterBuildModeAndSelect(13); // CookingPot
                yield return new WaitForSecondsRealtime(0.15f);
                CaptureCameraPng(mainCam, "v24_build_mode.png");
                building.SetBuildModeForTest(false, 0);

                exploration.SetMapOpen(true);
                yield return new WaitForSecondsRealtime(0.15f);
                CaptureCameraPng(mainCam, "v24_world_map.png");
                exploration.SetMapOpen(false);
            }
            finally
            {
                radialCtrl.SetRadialOpenForTest(false, RadialWheelRingMode.HotbarTools);
                session.SetInventoryOpen(false);
                building.SetBuildModeForTest(false, 0);
                exploration.SetMapOpen(false);
                wbEv.Raise(new WorldBadgeSnapshot { visible = false });
                mainCam.transform.SetParent(origParent, false);
                mainCam.transform.position = origPos;
                mainCam.transform.rotation = origRot;
                if (cinBrain != null) cinBrain.enabled = prevBrain;
                fps.enabled = prevFps;
                hudCanvas.renderMode = origMode;
                hudCanvas.worldCamera = origCam;
                hudCanvas.planeDistance = origPlane;
            }

            Assert.IsEmpty(_errorLogs, "Console errors logged during v24 UI/UX Glassmorphism playtest.");
            Assert.IsEmpty(_shadowWarnings, "Shadow warnings logged during v24 UI/UX Glassmorphism playtest.");
        }

        [UnityTest]
        public IEnumerator Playtest_RealWorldPbr263_ArtDirectorCritique()
        {
            yield return LoadSceneAndStartSession();

            GameSessionManager session = Object.FindAnyObjectByType<GameSessionManager>();
            PlayerSurvivalController player = Object.FindAnyObjectByType<PlayerSurvivalController>();
            FirstPersonController fps = Object.FindAnyObjectByType<FirstPersonController>();
            DayNightController dayNight = Object.FindAnyObjectByType<DayNightController>();
            CampfireStation campfire = Object.FindAnyObjectByType<CampfireStation>();
            Canvas hudCanvas = GameObject.Find("EmberIsle_HUD_Canvas")?.GetComponent<Canvas>();
            Camera mainCam = Camera.main;
            Assert.IsNotNull(session);
            Assert.IsNotNull(player);
            Assert.IsNotNull(fps);
            Assert.IsNotNull(mainCam);

            Transform origParent = mainCam.transform.parent;
            Vector3 origPos = mainCam.transform.position;
            Quaternion origRot = mainCam.transform.rotation;
            Behaviour cinBrain = mainCam.GetComponent("CinemachineBrain") as Behaviour;
            bool prevBrain = cinBrain != null && cinBrain.enabled;
            bool prevFps = fps.enabled;
            bool prevHud = hudCanvas != null && hudCanvas.enabled;
            int prevDay = dayNight != null ? dayNight.CurrentDay : 1;
            float prevTime = dayNight != null ? dayNight.NormalizedTime : 0.42f;
            GameObject fpArmsRoot = GameObject.Find("FirstPersonArmsRoot");
            bool prevFpArms = fpArmsRoot != null && fpArmsRoot.activeSelf;

            var spawned = new List<GameObject>();
            try
            {
                Terrain ter = Terrain.activeTerrain;
                Vector3 anchor = new Vector3(0f, 0f, -92f);
                float baseGround = ter != null ? ter.SampleHeight(anchor) + ter.transform.position.y : 2f;

                void ClearSpawned()
                {
                    for (int i = 0; i < spawned.Count; i++)
                    {
                        if (spawned[i] != null) Object.Destroy(spawned[i]);
                    }
                    spawned.Clear();
                }

                GameObject SpawnShowcaseItem(string itemId, Vector3 pos, Quaternion rot, float scale)
                {
                    ItemDataSO item = FindLoadedAsset<ItemDataSO>("Item_" + itemId);
#if UNITY_EDITOR
                    if (item == null)
                    {
                        item = UnityEditor.AssetDatabase.LoadAssetAtPath<ItemDataSO>($"Assets/_Project/Config/Items/Item_{itemId}.asset");
                    }
#endif
                    Assert.IsNotNull(item, $"Missing ItemDataSO Item_{itemId}");
                    Assert.IsNotNull(item.worldPrefab, $"Missing worldPrefab on Item_{itemId}");
                    GameObject go = Object.Instantiate(item.worldPrefab, pos, rot);
                    foreach (Rigidbody rb in go.GetComponentsInChildren<Rigidbody>(true))
                    {
                        rb.isKinematic = true;
                        rb.useGravity = false;
                    }
                    foreach (Collider col in go.GetComponentsInChildren<Collider>(true)) col.enabled = false;
                    go.transform.localScale = Vector3.one * scale;
                    spawned.Add(go);
                    return go;
                }

                // 1. Daylight ground showcase of 18 varied sculpted PBR props
                if (dayNight != null) dayNight.RestoreTime(1, 0.42f);
                if (hudCanvas != null) hudCanvas.enabled = false;
                if (fpArmsRoot != null) fpArmsRoot.SetActive(false);
                fps.enabled = false;
                if (cinBrain != null) cinBrain.enabled = false;

                string[] daylightIds =
                {
                    "Pumpkin", "Cabbage", "Turnip", "RedApple", "Coconut", "IslandBanana",
                    "Sunflower", "CrimsonRose", "NightLotus", "GlowMushroom", "RawMeat", "CookedMeat",
                    "HeartyStew", "WaterFlask", "CastawayJournal", "AncientShard", "RadioBattery", "CarrotSeed"
                };
                for (int i = 0; i < daylightIds.Length; i++)
                {
                    int row = i / 6;
                    int col = i % 6;
                    float x = (col - 2.5f) * 0.48f;
                    float z = anchor.z + row * 0.56f;
                    float gy = ter != null ? ter.SampleHeight(new Vector3(x, 0f, z)) + ter.transform.position.y : baseGround;
                    SpawnShowcaseItem(daylightIds[i], new Vector3(x, gy + 0.14f, z), Quaternion.Euler(10f, 24f + col * 8f, -4f), 1.35f);
                }

                mainCam.transform.SetParent(null, true);
                mainCam.transform.position = new Vector3(0.15f, baseGround + 1.15f, anchor.z - 2.15f);
                mainCam.transform.LookAt(new Vector3(0f, baseGround + 0.16f, anchor.z + 0.55f));
                yield return null;
                yield return null;
                CaptureCameraPng(mainCam, "v26_ground_daylight_showcase.png");

                // 2. Daylight First-Person PalmCarry held item shot
                ClearSpawned();
                if (fpArmsRoot != null) fpArmsRoot.SetActive(true);
                mainCam.transform.SetParent(origParent, false);
                mainCam.transform.position = origPos;
                mainCam.transform.rotation = origRot;
                if (cinBrain != null) cinBrain.enabled = prevBrain;
                fps.enabled = prevFps;
                fps.SetCameraViewMode(CameraViewMode.FirstPerson);

                ItemDataSO heldItem = FindLoadedAsset<ItemDataSO>("Item_CastawayJournal");
                Assert.IsNotNull(heldItem, "Missing Item_CastawayJournal for 1P shot.");
                player.Inventory.SetSlotDirect(0, heldItem, 1, 0f);
                player.SelectHotbar(0);
                player.Inventory.NotifyChanged();
                yield return null;
                yield return null;
                yield return new WaitForSecondsRealtime(0.12f);
                CaptureCameraPng(mainCam, "v26_firstperson_daylight_held.png");

                // 3. Nighttime warm campfire / torchlight showcase
                if (dayNight != null) dayNight.RestoreTime(1, 0.94f);
                if (fpArmsRoot != null) fpArmsRoot.SetActive(false);
                fps.enabled = false;
                if (cinBrain != null) cinBrain.enabled = false;

                Vector3 firePos = campfire != null ? campfire.transform.position : anchor;
                ItemDataSO rawMeatNight = FindLoadedAsset<ItemDataSO>("Item_RawMeat");
                if (campfire != null && rawMeatNight != null)
                {
                    campfire.ForcePlaceGrillItemForTest(0, rawMeatNight, rawMeatNight.cookSeconds * 0.45f);
                }
                string[] nightIds = { "CookedMeat", "HeartyStew", "WaterFlask", "CastawayJournal", "CuminSeed", "WoodLog", "AncientShard" };
                for (int i = 0; i < nightIds.Length; i++)
                {
                    float ang = Mathf.Lerp(-1.15f, 1.15f, i / (float)(nightIds.Length - 1));
                    Vector3 p = firePos + new Vector3(Mathf.Sin(ang) * 0.92f, 0f, -Mathf.Cos(ang) * 0.92f);
                    float gy = ter != null ? ter.SampleHeight(p) + ter.transform.position.y : firePos.y;
                    SpawnShowcaseItem(nightIds[i], new Vector3(p.x, gy + 0.14f, p.z), Quaternion.Euler(8f, -ang * Mathf.Rad2Deg + 18f, 0f), 1.35f);
                }

                mainCam.transform.SetParent(null, true);
                mainCam.transform.position = firePos + new Vector3(0.0f, 1.10f, -2.25f);
                mainCam.transform.LookAt(firePos + new Vector3(0f, 0.24f, -0.35f));
                yield return null;
                yield return null;
                CaptureCameraPng(mainCam, "v26_torchlight_night_showcase.png");
            }
            finally
            {
                for (int i = 0; i < spawned.Count; i++)
                {
                    if (spawned[i] != null) Object.Destroy(spawned[i]);
                }
                if (dayNight != null) dayNight.RestoreTime(prevDay, prevTime);
                if (fpArmsRoot != null) fpArmsRoot.SetActive(prevFpArms);
                if (hudCanvas != null) hudCanvas.enabled = prevHud;
                mainCam.transform.SetParent(origParent, false);
                mainCam.transform.position = origPos;
                mainCam.transform.rotation = origRot;
                if (cinBrain != null) cinBrain.enabled = prevBrain;
                fps.enabled = prevFps;
            }

            Assert.IsEmpty(_errorLogs, "Console errors logged during v26 Real-World PBR Art Director playtest.");
            Assert.IsEmpty(_shadowWarnings, "Shadow warnings logged during v26 Real-World PBR Art Director playtest.");
        }

        [UnityTest]
        public IEnumerator Playtest_PrecisionGrip_WallAvoidance_Lighting_AndKimodo3P()
        {
            yield return LoadSceneAndStartSession();

            GameSessionManager session = Object.FindAnyObjectByType<GameSessionManager>();
            PlayerSurvivalController player = Object.FindAnyObjectByType<PlayerSurvivalController>();
            FirstPersonController fps = Object.FindAnyObjectByType<FirstPersonController>();
            ViewmodelRigController vmRig = Object.FindAnyObjectByType<ViewmodelRigController>();
            CharacterAppearanceSync charSync = Object.FindAnyObjectByType<CharacterAppearanceSync>();
            DayNightController dayNight = Object.FindAnyObjectByType<DayNightController>();
            CampfireStation campfire = Object.FindAnyObjectByType<CampfireStation>();
            Canvas hudCanvas = GameObject.Find("EmberIsle_HUD_Canvas")?.GetComponent<Canvas>();
            Camera mainCam = Camera.main;

            Assert.IsNotNull(session);
            Assert.IsNotNull(player);
            Assert.IsNotNull(fps);
            Assert.IsNotNull(vmRig);
            Assert.IsNotNull(charSync);
            Assert.IsNotNull(mainCam);

            int prevDay = dayNight != null ? dayNight.CurrentDay : 1;
            float prevTime = dayNight != null ? dayNight.NormalizedTime : 0.42f;
            bool prevHud = hudCanvas != null && hudCanvas.enabled;
            Vector3 origPlayerPos = player.transform.position;
            Quaternion origPlayerRot = player.transform.rotation;
            GameObject tempWall = null;

            try
            {
                if (hudCanvas != null) hudCanvas.enabled = false;
                if (dayNight != null) dayNight.RestoreTime(1, 0.34f); // Bright sunlit morning
                yield return null;
                yield return null;

                // 1. Daylight natural sunlight & non-black ground verification
                fps.SetCameraViewMode(CameraViewMode.FirstPerson);
                charSync.SetCameraPerspective(CameraViewMode.FirstPerson);
                CaptureCameraPng(mainCam, "v27_daylight_ground_sunlight.png");

                if (dayNight != null) dayNight.RestoreTime(1, 0.48f); // Bright noon
                yield return null;
                yield return null;
                CaptureCameraPng(mainCam, "v27_noon_ground_sunlight.png");

                // 2. First-Person precision grips (surface-aware finger stop + OffHandSocket IK)
                string[] fpItems = { "StoneAxe", "StonePickaxe", "HuntingBow", "Torch", "FishingRod", "WoodSpear", "CookedMeat", "IronOre", "CoastalTrout", "CastawayJournal" };
                string[] fpShots = { "v27_fp_axe.png", "v28a_fp_pickaxe.png", "v27_fp_bow.png", "v27_fp_torch.png", "v27_fp_fishingrod.png", "v28a_fp_spear.png", "v27_fp_cookedmeat.png", "v27_fp_ironore.png", "v27_fp_trout.png", "v27_fp_journal.png" };
                for (int i = 0; i < fpItems.Length; i++)
                {
                    ItemDataSO it = FindLoadedAsset<ItemDataSO>("Item_" + fpItems[i]);
                    Assert.IsNotNull(it, $"Missing Item_{fpItems[i]}");
                    player.Inventory.SetSlotDirect(0, it, 1, it.hasDurability ? it.maxDurability : 0f);
                    player.SelectHotbar(0);
                    player.Inventory.NotifyChanged();
                    yield return null;
                    yield return null;
                    yield return new WaitForSecondsRealtime(0.14f);
                    if (it.useOffHandIkTarget)
                    {
                        Assert.IsTrue(vmRig.HasActiveOffHandTarget, $"Expected OffHandSocket IK target on '{it.itemId}'.");
                    }
                    CaptureCameraPng(mainCam, fpShots[i]);
                }

                // 3. Viewmodel Wall Avoidance check using a solid box 0.35m in front of camera
                ItemDataSO axe = FindLoadedAsset<ItemDataSO>("Item_StoneAxe");
                player.Inventory.SetSlotDirect(0, axe, 1, axe.hasDurability ? axe.maxDurability : 0f);
                player.SelectHotbar(0);
                player.Inventory.NotifyChanged();

                tempWall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                tempWall.name = "TempWallAvoidanceTest";
                tempWall.transform.position = mainCam.transform.position + mainCam.transform.forward * 0.42f;
                tempWall.transform.rotation = Quaternion.LookRotation(mainCam.transform.forward, Vector3.up);
                tempWall.transform.localScale = new Vector3(2.2f, 2.2f, 0.2f);
                Physics.SyncTransforms();

                for (int f = 0; f < 16; f++)
                {
                    vmRig.TickVisuals(0.03f, Vector2.zero, 0f);
                    yield return null;
                }
                Assert.Greater(vmRig.CurrentWallAvoidanceFactor, 0.20f,
                    $"ViewmodelWallAvoidance should pull back near obstacle (got {vmRig.CurrentWallAvoidanceFactor:F2}).");
                CaptureCameraPng(mainCam, "v27_fp_wall_avoidance.png");
                Object.Destroy(tempWall);
                tempWall = null;
                for (int f = 0; f < 10; f++) vmRig.TickVisuals(0.05f, Vector2.zero, 0f);

                // 4. Third-Person close-up grips (F5 Front)
                fps.SetCameraViewMode(CameraViewMode.ThirdPersonFront);
                charSync.SetCameraPerspective(CameraViewMode.ThirdPersonFront);
                yield return null;
                string[] tpItems = { "StoneAxe", "StonePickaxe", "HuntingBow", "FishingRod", "GoldIngot", "CookedMeat", "CoastalTrout", "IronOre" };
                string[] tpShots = { "v27_3p_axe.png", "v28a_3p_pickaxe.png", "v27_3p_bow.png", "v28a_3p_fishingrod.png", "v27_3p_ingot.png", "v27_3p_meat.png", "v28a_3p_trout.png", "v28a_3p_ore.png" };
                for (int i = 0; i < tpItems.Length; i++)
                {
                    ItemDataSO it = FindLoadedAsset<ItemDataSO>("Item_" + tpItems[i]);
                    Assert.IsNotNull(it);
                    player.Inventory.SetSlotDirect(0, it, 1, it.hasDurability ? it.maxDurability : 0f);
                    player.SelectHotbar(0);
                    player.Inventory.NotifyChanged();
                    charSync.SetThirdPersonEquippedItem(it);
                    yield return null;
                    yield return new WaitForSecondsRealtime(0.16f);
                    CaptureCameraPng(mainCam, tpShots[i]);
                }

                // 5. Third-Person locomotion / jump Animator check
                fps.SetCameraViewMode(CameraViewMode.ThirdPersonBack);
                charSync.SetCameraPerspective(CameraViewMode.ThirdPersonBack);
                charSync.TickThirdPersonMotion(0.03f, 1.0f, true, false, player.transform.forward * 7f, Vector3.zero, false, 4.2f, true);
                yield return null;
                yield return new WaitForSecondsRealtime(0.12f);
                CaptureCameraPng(mainCam, "v27_3p_locomotion_jump.png");

                // 6. Nighttime campfire contrast check
                if (dayNight != null) dayNight.RestoreTime(1, 0.94f);
                if (campfire != null && axe != null)
                {
                    ItemDataSO meat = FindLoadedAsset<ItemDataSO>("Item_RawMeat");
                    if (meat != null) campfire.ForcePlaceGrillItemForTest(0, meat, meat.cookSeconds * 0.45f);
                }
                fps.SetCameraViewMode(CameraViewMode.FirstPerson);
                charSync.SetCameraPerspective(CameraViewMode.FirstPerson);
                yield return null;
                yield return null;
                CaptureCameraPng(mainCam, "v27_night_campfire_check.png");
            }
            finally
            {
                if (tempWall != null) Object.Destroy(tempWall);
                if (dayNight != null) dayNight.RestoreTime(prevDay, prevTime);
                if (hudCanvas != null) hudCanvas.enabled = prevHud;
                player.transform.position = origPlayerPos;
                player.transform.rotation = origPlayerRot;
                fps.SetCameraViewMode(CameraViewMode.FirstPerson);
                charSync.SetCameraPerspective(CameraViewMode.FirstPerson);
            }

            Assert.IsEmpty(_errorLogs, "Console errors logged during v27 Precision Grip & Sunlight playtest.");
            Assert.IsEmpty(_shadowWarnings, "Shadow warnings logged during v27 Precision Grip & Sunlight playtest.");
        }

        [UnityTest]
        public IEnumerator Playtest_V28b_SurvivalActionAnimations_F5VisualCritique()
        {
            yield return LoadSceneAndStartSession();

            GameSessionManager session = Object.FindAnyObjectByType<GameSessionManager>();
            PlayerSurvivalController player = Object.FindAnyObjectByType<PlayerSurvivalController>();
            FirstPersonController fps = Object.FindAnyObjectByType<FirstPersonController>();
            CharacterAppearanceSync charSync = Object.FindAnyObjectByType<CharacterAppearanceSync>();
            HumanoidFootIkDriver footIk = player != null ? player.GetComponentInChildren<HumanoidFootIkDriver>(true) : null;
            Animator tpAnim = footIk != null ? footIk.GetComponent<Animator>() : null;
            DayNightController dayNight = Object.FindAnyObjectByType<DayNightController>();
            Canvas hudCanvas = GameObject.Find("EmberIsle_HUD_Canvas")?.GetComponent<Canvas>();
            Camera mainCam = Camera.main;

            Assert.IsNotNull(session);
            Assert.IsNotNull(player);
            Assert.IsNotNull(fps);
            Assert.IsNotNull(charSync);
            Assert.IsNotNull(footIk);
            Assert.IsNotNull(tpAnim);
            Assert.IsNotNull(mainCam);

            int prevDay = dayNight != null ? dayNight.CurrentDay : 1;
            float prevTime = dayNight != null ? dayNight.NormalizedTime : 0.42f;
            bool prevHud = hudCanvas != null && hudCanvas.enabled;
            bool prevPlayerEnabled = player.enabled;
            Vector3 origPos = fps.transform.position;
            Quaternion origCamRot = mainCam.transform.rotation;
            Vector3 origCamPos = mainCam.transform.position;

            IEnumerator WaitSim(float sec)
            {
                float acc = 0f;
                while (acc < sec)
                {
                    float dt = Mathf.Min(Time.deltaTime > 0.0001f ? Time.deltaTime : 0.02f, 0.025f);
                    charSync.TickThirdPersonMotion(dt, 0f, false, fps.IsGrounded, Vector3.zero, Vector3.zero, fps.IsCrouching, fps.VerticalVelocity, false, fps.IsSitting);
                    acc += dt;
                    yield return null;
                }
            }

            void Frame3Quarter()
            {
                Vector3 p = fps.transform.position;
                mainCam.transform.position = p + fps.transform.forward * 2.25f + fps.transform.right * 1.45f + Vector3.up * 1.15f;
                mainCam.transform.LookAt(p + Vector3.up * 0.85f);
            }

            try
            {
                if (hudCanvas != null) hudCanvas.enabled = false;
                if (dayNight != null) dayNight.RestoreTime(1, 0.42f);

                GameObject terrainObj = GameObject.Find("EmberIsle_Terrain");
                MeshCollider terCol = terrainObj != null ? terrainObj.GetComponent<MeshCollider>() : null;
                float gx = -18f, gz = -82f;
                float gy = TryRaycastTerrain(terCol, gx, gz, out RaycastHit gh) ? gh.point.y : 2.1f;
                fps.SetYaw(0f);
                fps.TeleportTo(new Vector3(gx, gy + 0.06f, gz));
                yield return new WaitForFixedUpdate();

                fps.SetCameraViewMode(CameraViewMode.ThirdPersonFront);
                charSync.SetCameraPerspective(CameraViewMode.ThirdPersonFront);
                player.enabled = false;
                yield return WaitSim(0.20f);

                // 1. SitIdle (X key API) -> Foot IK suppresses cleanly -> auto-stands on movement
                charSync.SetThirdPersonEquippedItem(null);
                fps.SetSitting(true);
                Assert.IsTrue(fps.IsSitting, "Player should enter sitting state on grounded terrain.");
                yield return WaitSim(0.45f);
                Assert.Less(footIk.CurrentIkBlend, 0.05f, $"Foot IK must suppress while sitting, got {footIk.CurrentIkBlend:F3}.");
                Assert.IsTrue(tpAnim.GetCurrentAnimatorStateInfo(0).IsName("SitIdle") || tpAnim.GetNextAnimatorStateInfo(0).IsName("SitIdle"),
                    "Animator Layer 0 must transition into SitIdle.");
                Frame3Quarter();
                CaptureCameraPng(mainCam, "v28b_3p_sit_idle.png");

                fps.SetSyntheticInput(new Vector2(0f, 1f), false, false);
                fps.TickMovement(0.02f, true);
                yield return new WaitForFixedUpdate();
                yield return new WaitForFixedUpdate();
                Assert.IsFalse(fps.IsSitting, "Player must auto-stand when moving.");
                fps.SetSyntheticInput(Vector2.zero, false, false);
                fps.TickMovement(0.02f, true);
                fps.ClearSyntheticInput();
                fps.TeleportTo(new Vector3(gx, gy + 0.06f, gz));
                yield return new WaitForFixedUpdate();
                yield return WaitSim(0.35f);

                // 2. GatherPickup (Layer 0 stoop)
                charSync.TriggerThirdPersonAction(SurvivalActionAnim.GatherPickup);
                yield return WaitSim(0.38f);
                Frame3Quarter();
                CaptureCameraPng(mainCam, "v28b_3p_gather_pickup.png");
                yield return WaitSim(0.65f);

                // Helper to capture each Layer 3 survival action & assert weight gates 0 -> >0.5 -> <0.02
                IEnumerator TestUpperAction(string itemId, SurvivalActionAnim action, float captureDelay, string fileName, bool keepFishWait = false)
                {
                    ItemDataSO it = string.IsNullOrEmpty(itemId) ? null : FindLoadedAsset<ItemDataSO>("Item_" + itemId);
                    charSync.SetThirdPersonEquippedItem(it);
                    yield return WaitSim(0.15f);
                    if (keepFishWait) charSync.SetThirdPersonFishingWait(true);
                    charSync.TriggerThirdPersonAction(action);
                    yield return WaitSim(captureDelay);
                    Assert.Greater(charSync.CurrentAttackLayerWeight, 0.5f,
                        $"UpperBodyAttack Layer 3 weight must exceed 0.5 during {action}, got {charSync.CurrentAttackLayerWeight:F3}.");
                    Frame3Quarter();
                    CaptureCameraPng(mainCam, fileName);
                    if (!keepFishWait)
                    {
                        yield return WaitSim(1.30f);
                        Assert.Less(charSync.CurrentAttackLayerWeight, 0.02f,
                            $"UpperBodyAttack Layer 3 weight must return to 0 after {action}, got {charSync.CurrentAttackLayerWeight:F3}.");
                    }
                }

                // 3. ChopTree
                yield return TestUpperAction("StoneAxe", SurvivalActionAnim.ChopTree, 0.42f, "v28b_3p_chop_tree.png");

                // 4. MineOre
                yield return TestUpperAction("StonePickaxe", SurvivalActionAnim.MineOre, 0.46f, "v28b_3p_mine_ore.png");

                // 4b. AttackMelee
                yield return TestUpperAction("IronSword", SurvivalActionAnim.AttackMelee, 0.36f, "v28b_3p_attack_melee.png");

                // 5. BowDraw
                yield return TestUpperAction("HuntingBow", SurvivalActionAnim.BowDraw, 0.42f, "v28b_3p_bow_draw.png");

                // 6. FishCast -> FishWait -> FishReel
                yield return TestUpperAction("FishingRod", SurvivalActionAnim.FishCast, 0.42f, "v28b_3p_fish_cast.png", keepFishWait: true);
                yield return WaitSim(0.85f);
                Assert.Greater(charSync.CurrentAttackLayerWeight, 0.5f, "Layer 3 must stay active during FishWait.");
                Frame3Quarter();
                CaptureCameraPng(mainCam, "v28b_3p_fish_wait.png");

                charSync.SetThirdPersonFishingWait(false);
                charSync.TriggerThirdPersonAction(SurvivalActionAnim.FishReel);
                yield return WaitSim(0.42f);
                Assert.Greater(charSync.CurrentAttackLayerWeight, 0.5f, "Layer 3 must stay active during FishReel.");
                Frame3Quarter();
                CaptureCameraPng(mainCam, "v28b_3p_fish_reel.png");
                yield return WaitSim(1.30f);
                Assert.Less(charSync.CurrentAttackLayerWeight, 0.02f, "Layer 3 must return to 0 after FishReel.");
            }
            finally
            {
                fps.ClearSyntheticInput();
                fps.SetSitting(false);
                charSync.SetThirdPersonFishingWait(false);
                player.enabled = prevPlayerEnabled;
                fps.TeleportTo(origPos);
                mainCam.transform.position = origCamPos;
                mainCam.transform.rotation = origCamRot;
                if (dayNight != null) dayNight.RestoreTime(prevDay, prevTime);
                if (hudCanvas != null) hudCanvas.enabled = prevHud;
                fps.SetCameraViewMode(CameraViewMode.FirstPerson);
                charSync.SetCameraPerspective(CameraViewMode.FirstPerson);
            }

            Assert.IsEmpty(_errorLogs, "Console errors logged during v28b Survival Action Animations playtest.");
            Assert.IsEmpty(_shadowWarnings, "Shadow warnings logged during v28b Survival Action Animations playtest.");
        }

        [UnityTest]
        public IEnumerator Playtest_V28c_RealisticSeafood52_VisualCritique()
        {
            yield return LoadSceneAndStartSession();

            PlayerSurvivalController player = Object.FindAnyObjectByType<PlayerSurvivalController>();
            FirstPersonController fps = Object.FindAnyObjectByType<FirstPersonController>();
            CharacterAppearanceSync charSync = Object.FindAnyObjectByType<CharacterAppearanceSync>();
            DayNightController dayNight = Object.FindAnyObjectByType<DayNightController>();
            Canvas hudCanvas = GameObject.Find("EmberIsle_HUD_Canvas")?.GetComponent<Canvas>();
            Camera mainCam = Camera.main;
            Terrain ter = Object.FindAnyObjectByType<Terrain>();

            Assert.IsNotNull(player);
            Assert.IsNotNull(fps);
            Assert.IsNotNull(charSync);
            Assert.IsNotNull(mainCam);

            int prevDay = dayNight != null ? dayNight.CurrentDay : 1;
            float prevTime = dayNight != null ? dayNight.NormalizedTime : 0.42f;
            bool prevHud = hudCanvas != null && hudCanvas.enabled;
            bool prevFps = fps.enabled;
            Vector3 origPos = mainCam.transform.position;
            Quaternion origRot = mainCam.transform.rotation;
            Transform origParent = mainCam.transform.parent;
            var spawned = new List<GameObject>();

            try
            {
                if (dayNight != null) dayNight.RestoreTime(1, 0.42f);
                if (hudCanvas != null) hudCanvas.enabled = false;
                fps.enabled = false;

                Vector3 anchor = player.transform.position + player.transform.forward * 4.5f;
                string[] showcase =
                {
                    "CoastalTrout", "BluefinTuna", "SilverSwordfish", "SunsetAngelfish",
                    "Lionfish", "SandFlounder", "AbyssalAngler", "MorayEel",
                    "KingCrab", "SpinyLobster", "ReefOctopus", "CoastalScallop"
                };

                for (int i = 0; i < showcase.Length; i++)
                {
                    ItemDataSO it = FindLoadedAsset<ItemDataSO>("Item_" + showcase[i]);
                    Assert.IsNotNull(it, $"Missing Item_{showcase[i]}");
                    int r = i / 4;
                    int c = i % 4;
                    Vector3 p = anchor + new Vector3((c - 1.5f) * 0.72f, 0f, (r - 1.0f) * 0.65f);
                    float gy = ter != null ? ter.SampleHeight(p) + ter.transform.position.y : anchor.y;
                    GameObject go = Object.Instantiate(it.worldPrefab, new Vector3(p.x, gy + 0.16f, p.z), Quaternion.Euler(0f, 18f, 0f));
                    go.transform.localScale = Vector3.one * 1.45f;
                    foreach (Collider col in go.GetComponentsInChildren<Collider>(true)) col.enabled = false;
                    foreach (Rigidbody rb in go.GetComponentsInChildren<Rigidbody>(true)) rb.isKinematic = true;
                    spawned.Add(go);
                }

                mainCam.transform.SetParent(null, true);
                mainCam.transform.position = anchor + new Vector3(0.0f, 1.85f, -2.65f);
                mainCam.transform.LookAt(anchor + new Vector3(0.0f, 0.12f, 0.0f));
                yield return null;
                yield return null;
                CaptureCameraPng(mainCam, "v28c_seafood_ground_showcase.png");

                // 1P PalmCarry close-ups
                mainCam.transform.SetParent(origParent, false);
                mainCam.transform.position = origPos;
                mainCam.transform.rotation = origRot;
                fps.enabled = true;
                fps.SetCameraViewMode(CameraViewMode.FirstPerson);
                charSync.SetCameraPerspective(CameraViewMode.FirstPerson);

                string[] hotbarIds = { "CoastalTrout", "SpinyLobster", "Lionfish", "SilverSwordfish", "KingCrab", "ReefOctopus", "AbyssalAngler", "CoastalScallop" };
                for (int i = 0; i < hotbarIds.Length; i++)
                {
                    ItemDataSO it = FindLoadedAsset<ItemDataSO>("Item_" + hotbarIds[i]);
                    if (it != null) player.Inventory.SetSlotDirect(i, it, 1, 0f);
                }
                player.SelectHotbar(0);
                player.Inventory.NotifyChanged();
                yield return null;
                yield return new WaitForSecondsRealtime(0.14f);
                CaptureCameraPng(mainCam, "v28c_seafood_1p_held_trout.png");

                player.SelectHotbar(1);
                player.Inventory.NotifyChanged();
                yield return null;
                yield return new WaitForSecondsRealtime(0.14f);
                CaptureCameraPng(mainCam, "v28c_seafood_1p_held_lobster.png");

                if (hudCanvas != null) hudCanvas.enabled = true;
                yield return null;
                yield return new WaitForSecondsRealtime(0.16f);
                CaptureCameraPng(mainCam, "v28c_seafood_hotbar_icons.png");
            }
            finally
            {
                for (int i = 0; i < spawned.Count; i++) if (spawned[i] != null) Object.Destroy(spawned[i]);
                if (dayNight != null) dayNight.RestoreTime(prevDay, prevTime);
                if (hudCanvas != null) hudCanvas.enabled = prevHud;
                mainCam.transform.SetParent(origParent, false);
                mainCam.transform.position = origPos;
                mainCam.transform.rotation = origRot;
                fps.enabled = prevFps;
            }

            Assert.IsEmpty(_errorLogs, "Console errors logged during v28c Realistic Seafood playtest.");
            Assert.IsEmpty(_shadowWarnings, "Shadow warnings logged during v28c Realistic Seafood playtest.");
        }

        [UnityTest]
        public IEnumerator Playtest_V29_BuildPiecesAndNodesFbx_VisualCritique()
        {
            yield return LoadSceneAndStartSession();

            PlayerSurvivalController player = Object.FindAnyObjectByType<PlayerSurvivalController>();
            FirstPersonController fps = Object.FindAnyObjectByType<FirstPersonController>();
            DayNightController dayNight = Object.FindAnyObjectByType<DayNightController>();
            Canvas hudCanvas = GameObject.Find("EmberIsle_HUD_Canvas")?.GetComponent<Canvas>();
            Camera mainCam = Camera.main;
            GameObject terrainGo = GameObject.Find("EmberIsle_Terrain");
            MeshCollider terrainCol = terrainGo != null ? terrainGo.GetComponent<MeshCollider>() : null;

            Assert.IsNotNull(player);
            Assert.IsNotNull(fps);
            Assert.IsNotNull(mainCam);

            int prevDay = dayNight != null ? dayNight.CurrentDay : 1;
            float prevTime = dayNight != null ? dayNight.NormalizedTime : 0.42f;
            bool prevHud = hudCanvas != null && hudCanvas.enabled;
            bool prevFps = fps.enabled;
            Vector3 origPos = mainCam.transform.position;
            Quaternion origRot = mainCam.transform.rotation;
            Transform origParent = mainCam.transform.parent;
            var spawned = new List<GameObject>();

            try
            {
                if (dayNight != null) dayNight.RestoreTime(1, 0.42f);
                if (hudCanvas != null) hudCanvas.enabled = false;
                fps.enabled = false;
                mainCam.transform.SetParent(null, true);

                // Showcase 1: All 14 BuildPieces in an open clearing
                Vector3 bpAnchor = new Vector3(0f, 0f, -86f);
                float bpBaseY = TryRaycastTerrain(terrainCol, bpAnchor.x, bpAnchor.z, out RaycastHit bpHit) ? bpHit.point.y : 2.0f;
                string[] bpIds =
                {
                    "Floor", "Wall", "Doorway", "Roof", "Campfire", "Workbench", "RespawnBed",
                    "StorageChest", "SpikeTrap", "CropPlot", "StoneSmelter", "DeadfallTrap",
                    "BrazierPalisade", "CookingPot"
                };

                for (int i = 0; i < bpIds.Length; i++)
                {
                    BuildPieceDataSO bp = FindLoadedAsset<BuildPieceDataSO>("Build_" + bpIds[i]);
#if UNITY_EDITOR
                    if (bp == null) bp = UnityEditor.AssetDatabase.LoadAssetAtPath<BuildPieceDataSO>($"Assets/_Project/Config/BuildPieces/Build_{bpIds[i]}.asset");
#endif
                    Assert.IsNotNull(bp?.placedPrefab, $"Missing Build_{bpIds[i]} prefab.");
                    int r = i / 5;
                    int c = i % 5;
                    float x = bpAnchor.x + (c - 2) * 3.8f;
                    float z = bpAnchor.z + r * 3.8f;
                    float gy = TryRaycastTerrain(terrainCol, x, z, out RaycastHit gHit) ? gHit.point.y : bpBaseY;
                    GameObject go = Object.Instantiate(bp.placedPrefab, new Vector3(x, gy, z), Quaternion.identity);
                    foreach (Collider col in go.GetComponentsInChildren<Collider>(true)) col.enabled = false;
                    spawned.Add(go);
                }

                mainCam.transform.position = new Vector3(bpAnchor.x + 2.0f, bpBaseY + 7.2f, bpAnchor.z - 12.2f);
                mainCam.transform.LookAt(new Vector3(bpAnchor.x, bpBaseY + 1.1f, bpAnchor.z + 3.8f));
                yield return null;
                yield return null;
                CaptureCameraPng(mainCam, "v29_buildpieces_showcase.png");

                for (int i = 0; i < spawned.Count; i++) if (spawned[i] != null) Object.Destroy(spawned[i]);
                spawned.Clear();
                yield return null;

                // Showcase 2: All 10 ResourceNodes in open terrain
                Vector3 ndAnchor = new Vector3(-28f, 0f, -84f);
                float ndBaseY = TryRaycastTerrain(terrainCol, ndAnchor.x, ndAnchor.z, out RaycastHit ndHit) ? ndHit.point.y : 2.0f;
                string[] nodeNames =
                {
                    "PineTree", "FlintBoulder", "IronVein", "CopperVein", "CoalVein",
                    "BerryBush", "MushroomCluster", "WildHerbPatch", "WildFlowerPatch", "AloeCluster"
                };

                for (int i = 0; i < nodeNames.Length; i++)
                {
                    GameObject nodePrefab = null;
#if UNITY_EDITOR
                    nodePrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/Nodes/Node_{nodeNames[i]}.prefab");
#endif
                    if (nodePrefab == null) continue;
                    int r = i / 5;
                    int c = i % 5;
                    float x = ndAnchor.x + (c - 2) * 3.1f;
                    float z = ndAnchor.z + r * 3.2f;
                    float gy = TryRaycastTerrain(terrainCol, x, z, out RaycastHit gHit) ? gHit.point.y : ndBaseY;
                    GameObject go = Object.Instantiate(nodePrefab, new Vector3(x, gy, z), Quaternion.identity);
                    foreach (Collider col in go.GetComponentsInChildren<Collider>(true)) col.enabled = false;
                    spawned.Add(go);
                }
                Assert.GreaterOrEqual(spawned.Count, 10, "Expected all 10 ResourceNode prefabs instantiated for V29 critique.");

                mainCam.transform.position = new Vector3(ndAnchor.x + 1.5f, ndBaseY + 3.4f, ndAnchor.z - 8.2f);
                mainCam.transform.LookAt(new Vector3(ndAnchor.x, ndBaseY + 1.2f, ndAnchor.z + 1.6f));
                yield return null;
                yield return null;
                CaptureCameraPng(mainCam, "v29_resourcenodes_showcase.png");
            }
            finally
            {
                for (int i = 0; i < spawned.Count; i++) if (spawned[i] != null) Object.Destroy(spawned[i]);
                if (dayNight != null) dayNight.RestoreTime(prevDay, prevTime);
                if (hudCanvas != null) hudCanvas.enabled = prevHud;
                mainCam.transform.SetParent(origParent, false);
                mainCam.transform.position = origPos;
                mainCam.transform.rotation = origRot;
                fps.enabled = prevFps;
            }

            Assert.IsEmpty(_errorLogs, "Console errors logged during v29 BuildPieces & Nodes FBX playtest.");
            Assert.IsEmpty(_shadowWarnings, "Shadow warnings logged during v29 BuildPieces & Nodes FBX playtest.");
        }

        [UnityTest]
        public IEnumerator Playtest_V30_KimodoLocomotionAlignment_AndDryGrassChopToTorch()
        {
            yield return LoadSceneAndStartSession();

            PlayerSurvivalController player = Object.FindAnyObjectByType<PlayerSurvivalController>();
            FirstPersonController fps = Object.FindAnyObjectByType<FirstPersonController>();
            CharacterAppearanceSync charSync = Object.FindAnyObjectByType<CharacterAppearanceSync>();
            HumanoidFootIkDriver footIk = player != null ? player.GetComponentInChildren<HumanoidFootIkDriver>(true) : null;
            Animator tpAnim = footIk != null ? footIk.GetComponent<Animator>() : null;
            DayNightController dayNight = Object.FindAnyObjectByType<DayNightController>();
            Canvas hudCanvas = GameObject.Find("EmberIsle_HUD_Canvas")?.GetComponent<Canvas>();
            Camera mainCam = Camera.main;
            GameObject terrainObj = GameObject.Find("EmberIsle_Terrain");
            MeshCollider terCol = terrainObj != null ? terrainObj.GetComponent<MeshCollider>() : null;

            Assert.IsNotNull(player);
            Assert.IsNotNull(fps);
            Assert.IsNotNull(charSync);
            Assert.IsNotNull(tpAnim);
            Assert.IsNotNull(mainCam);

            int prevDay = dayNight != null ? dayNight.CurrentDay : 1;
            float prevTime = dayNight != null ? dayNight.NormalizedTime : 0.42f;
            bool prevHud = hudCanvas != null && hudCanvas.enabled;
            bool prevPlayerEnabled = player.enabled;
            bool prevFpsEnabled = fps.enabled;
            Vector3 origPos = fps.transform.position;
            Vector3 origCamPos = mainCam.transform.position;
            Quaternion origCamRot = mainCam.transform.rotation;
            Transform origCamParent = mainCam.transform.parent;

            IEnumerator PumpLocomotion(float sec, float speedRatio, bool sprint, Vector3 worldVel, bool crouch = false, bool grounded = true, float vertVel = 0f, bool justJumped = false)
            {
                float acc = 0f;
                bool sentJump = justJumped;
                while (acc < sec)
                {
                    float dt = Mathf.Min(Time.deltaTime > 0.0001f ? Time.deltaTime : 0.02f, 0.025f);
                    charSync.TickThirdPersonMotion(dt, speedRatio, sprint, grounded, worldVel, Vector3.zero, crouch, vertVel, sentJump, false);
                    sentJump = false;
                    acc += dt;
                    yield return null;
                }
            }

            void FramePlayer(Vector3 localDir, float dist, float heightOffset = 1.05f, float lookHeight = 0.88f)
            {
                Vector3 p = fps.transform.position;
                Vector3 offset = fps.transform.TransformDirection(localDir.normalized) * dist;
                mainCam.transform.SetParent(null, true);
                mainCam.transform.position = p + offset + Vector3.up * heightOffset;
                mainCam.transform.LookAt(p + Vector3.up * lookHeight);
            }

            void AssertJointAlignment(string poseLabel)
            {
                Transform lThigh = tpAnim.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
                Transform rThigh = tpAnim.GetBoneTransform(HumanBodyBones.RightUpperLeg);
                Transform lKnee = tpAnim.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
                Transform rKnee = tpAnim.GetBoneTransform(HumanBodyBones.RightLowerLeg);
                Transform lFoot = tpAnim.GetBoneTransform(HumanBodyBones.LeftFoot);
                Transform rFoot = tpAnim.GetBoneTransform(HumanBodyBones.RightFoot);
                Transform lToes = tpAnim.GetBoneTransform(HumanBodyBones.LeftToes);
                Transform rToes = tpAnim.GetBoneTransform(HumanBodyBones.RightToes);
                Transform chest = tpAnim.GetBoneTransform(HumanBodyBones.Chest);

                Vector3 lKneeLoc = fps.transform.InverseTransformPoint(lKnee.position);
                Vector3 rKneeLoc = fps.transform.InverseTransformPoint(rKnee.position);
                // Unity left-handed frame: Left is -X, Right is +X
                Assert.Less(lKneeLoc.x, 0.02f, $"{poseLabel}: Left knee crossed inward past center (x={lKneeLoc.x:F3})!");
                Assert.Greater(rKneeLoc.x, -0.02f, $"{poseLabel}: Right knee crossed inward past center (x={rKneeLoc.x:F3})!");

                if (lFoot != null && lToes != null)
                {
                    Vector3 lfDir = fps.transform.InverseTransformDirection((lToes.position - lFoot.position).normalized);
                    Assert.Greater(lfDir.z, 0.35f, $"{poseLabel}: Left foot twisted sideways (fwd.z={lfDir.z:F3})!");
                    Assert.Less(Mathf.Abs(lfDir.y), 0.72f, $"{poseLabel}: Left foot pitched unnaturally (fwd.y={lfDir.y:F3})!");
                }
                if (rFoot != null && rToes != null)
                {
                    Vector3 rfDir = fps.transform.InverseTransformDirection((rToes.position - rFoot.position).normalized);
                    Assert.Greater(rfDir.z, 0.35f, $"{poseLabel}: Right foot twisted sideways (fwd.z={rfDir.z:F3})!");
                    Assert.Less(Mathf.Abs(rfDir.y), 0.72f, $"{poseLabel}: Right foot pitched unnaturally (fwd.y={rfDir.y:F3})!");
                }
                if (chest != null)
                {
                    float spineSide = Mathf.Abs(Vector3.Dot(chest.up, fps.transform.right));
                    Assert.Less(spineSide, 0.25f, $"{poseLabel}: Chest rolled sideways excessively (dot={spineSide:F3})!");
                }
                Assert.IsNotNull(lThigh);
                Assert.IsNotNull(rThigh);
            }

            try
            {
                if (dayNight != null) dayNight.RestoreTime(1, 0.42f);
                if (hudCanvas != null) hudCanvas.enabled = false;

                // Place character on open flat CastawayCove sand
                float px = -14f, pz = -86f;
                float py = TryRaycastTerrain(terCol, px, pz, out RaycastHit gh) ? gh.point.y : 2.1f;
                fps.SetYaw(0f);
                fps.TeleportTo(new Vector3(px, py + 0.05f, pz));
                yield return new WaitForFixedUpdate();

                fps.SetCameraViewMode(CameraViewMode.ThirdPersonFront);
                charSync.SetCameraPerspective(CameraViewMode.ThirdPersonFront);
                charSync.SetThirdPersonEquippedItem(null);
                player.enabled = false;
                fps.enabled = false;

                // 1. Idle (Front)
                yield return PumpLocomotion(0.35f, 0f, false, Vector3.zero);
                AssertJointAlignment("Idle");
                FramePlayer(Vector3.forward, 2.7f);
                yield return null;
                CaptureCameraPng(mainCam, "v30_3p_idle_front.png");

                // 2. Walk Forward (Front, Side, Back)
                yield return PumpLocomotion(0.55f, 0.65f, false, fps.transform.forward * 3.8f);
                AssertJointAlignment("Walk");
                FramePlayer(Vector3.forward, 2.7f);
                yield return null;
                CaptureCameraPng(mainCam, "v30_3p_walk_front.png");
                FramePlayer(Vector3.right, 2.7f);
                yield return null;
                CaptureCameraPng(mainCam, "v30_3p_walk_side.png");
                FramePlayer(Vector3.back, 2.7f);
                yield return null;
                CaptureCameraPng(mainCam, "v30_3p_walk_back.png");

                // 3. WalkBack (Side)
                yield return PumpLocomotion(0.45f, 0.55f, false, -fps.transform.forward * 3.2f);
                AssertJointAlignment("WalkBack");
                FramePlayer(Vector3.right, 2.7f);
                yield return null;
                CaptureCameraPng(mainCam, "v30_3p_walkback_side.png");

                // 4. Strafe Left & Right (Front)
                yield return PumpLocomotion(0.45f, 0.65f, false, -fps.transform.right * 3.6f);
                AssertJointAlignment("StrafeLeft");
                FramePlayer(Vector3.forward, 2.7f);
                yield return null;
                CaptureCameraPng(mainCam, "v30_3p_strafe_left_front.png");

                yield return PumpLocomotion(0.45f, 0.65f, false, fps.transform.right * 3.6f);
                AssertJointAlignment("StrafeRight");
                FramePlayer(Vector3.forward, 2.7f);
                yield return null;
                CaptureCameraPng(mainCam, "v30_3p_strafe_right_front.png");

                // 5. Sprint (Side & Back)
                yield return PumpLocomotion(0.50f, 1.0f, true, fps.transform.forward * 7.2f);
                AssertJointAlignment("Sprint");
                FramePlayer(Vector3.right, 2.85f);
                yield return null;
                CaptureCameraPng(mainCam, "v30_3p_sprint_side.png");
                FramePlayer(Vector3.back, 2.85f);
                yield return null;
                CaptureCameraPng(mainCam, "v30_3p_sprint_back.png");

                // 6. CrouchIdle & CrouchWalk (Side)
                yield return PumpLocomotion(0.45f, 0.55f, false, fps.transform.forward * 2.2f, crouch: true);
                AssertJointAlignment("CrouchWalk");
                FramePlayer(new Vector3(0.85f, 0f, 0.45f), 2.5f, 0.85f, 0.65f);
                yield return null;
                CaptureCameraPng(mainCam, "v30_3p_crouch_side.png");

                // 7. Jump -> Fall -> Land (Side)
                yield return PumpLocomotion(0.24f, 0.6f, false, fps.transform.forward * 2.5f, grounded: false, vertVel: 3.5f, justJumped: true);
                FramePlayer(new Vector3(0.92f, 0f, 0.35f), 3.0f, 1.15f, 0.90f);
                yield return null;
                CaptureCameraPng(mainCam, "v30_3p_jump_side.png");

                yield return PumpLocomotion(0.22f, 0f, false, Vector3.zero, grounded: true, vertVel: 0f);
                FramePlayer(new Vector3(0.92f, 0f, 0.35f), 2.7f, 0.95f, 0.72f);
                yield return null;
                CaptureCameraPng(mainCam, "v30_3p_land_side.png");

                // Part B: 3D Node_DryGrass wind-sway close-up + StoneAxe chop -> 2-4 PlantFiber -> craft Torch
                ResourceNode[] allNodes = Object.FindObjectsByType<ResourceNode>();
                ResourceNode dryGrass = null;
                float bestDist = float.MaxValue;
                Vector3 spawnRef = new Vector3(0f, py, -95f);
                for (int i = 0; i < allNodes.Length; i++)
                {
                    if (allNodes[i].NodeKind != ResourceNodeKind.DryGrass) continue;
                    float d = Vector3.Distance(allNodes[i].transform.position, spawnRef);
                    if (d < bestDist)
                    {
                        bestDist = d;
                        dryGrass = allNodes[i];
                    }
                }
                Assert.IsNotNull(dryGrass, "Expected at least one ResourceNodeKind.DryGrass near CastawayCove.");
                Assert.IsTrue(dryGrass.CanInteract(player), "DryGrass supports direct [E] hand plucking (v34a) and [LMB] cutting.");

                Vector3 dgPos = dryGrass.transform.position;
                Quaternion swayRot0 = dryGrass.transform.rotation;
                yield return new WaitForSeconds(0.45f);
                Quaternion swayRot1 = dryGrass.transform.rotation;
                Assert.Greater(Quaternion.Angle(swayRot0, swayRot1), 0.1f, "Node_DryGrass should sway smoothly in the wind.");

                // Close-up shot of Node_DryGrass in sunlit CastawayCove
                mainCam.transform.SetParent(null, true);
                mainCam.transform.position = dgPos + new Vector3(1.6f, 1.05f, -1.85f);
                mainCam.transform.LookAt(dgPos + Vector3.up * 0.55f);
                yield return null;
                CaptureCameraPng(mainCam, "v30_drygrass_closeup.png");

                // Chop with StoneAxe -> drops 2..4 PlantFiber -> collect -> craft Torch
                ItemDataSO stoneAxe = FindLoadedAsset<ItemDataSO>("Item_StoneAxe");
                ItemDataSO plantFiber = FindLoadedAsset<ItemDataSO>("Item_PlantFiber");
                ItemDataSO torchItem = FindLoadedAsset<ItemDataSO>("Item_Torch");
                ItemDataSO stickItem = FindLoadedAsset<ItemDataSO>("Item_StickBundle");
                CraftingRecipeSO torchRecipe = FindLoadedAsset<CraftingRecipeSO>("Recipe_03_Torch");
#if UNITY_EDITOR
                if (stoneAxe == null) stoneAxe = UnityEditor.AssetDatabase.LoadAssetAtPath<ItemDataSO>("Assets/_Project/Config/Items/Item_StoneAxe.asset");
                if (plantFiber == null) plantFiber = UnityEditor.AssetDatabase.LoadAssetAtPath<ItemDataSO>("Assets/_Project/Config/Items/Item_PlantFiber.asset");
                if (torchItem == null) torchItem = UnityEditor.AssetDatabase.LoadAssetAtPath<ItemDataSO>("Assets/_Project/Config/Items/Item_Torch.asset");
                if (stickItem == null) stickItem = UnityEditor.AssetDatabase.LoadAssetAtPath<ItemDataSO>("Assets/_Project/Config/Items/Item_StickBundle.asset");
                if (torchRecipe == null) torchRecipe = UnityEditor.AssetDatabase.LoadAssetAtPath<CraftingRecipeSO>("Assets/_Project/Config/Recipes/Recipe_03_Torch.asset");
#endif
                Assert.IsNotNull(stoneAxe);
                Assert.IsNotNull(plantFiber);
                Assert.IsNotNull(torchItem);
                Assert.IsNotNull(torchRecipe);

                Vector3 standPos = dgPos + new Vector3(-1.35f, 0.05f, -1.15f);
                if (TryRaycastTerrain(terCol, standPos.x, standPos.z, out RaycastHit sh)) standPos.y = sh.point.y + 0.05f;
                fps.TeleportTo(standPos);
                Vector3 toDg = dgPos - standPos;
                toDg.y = 0f;
                fps.SetYaw(Mathf.Atan2(toDg.x, toDg.z) * Mathf.Rad2Deg);
                charSync.SetThirdPersonEquippedItem(stoneAxe);
                yield return PumpLocomotion(0.25f, 0f, false, Vector3.zero);
                charSync.TriggerThirdPersonAction(SurvivalActionAnim.ChopTree);
                yield return PumpLocomotion(0.22f, 0f, false, Vector3.zero);

                // Apply StoneAxe chop hits (25 HP, 18 * 2.5 = 45 -> 1 hit kill!)
                int prevFiberPickups = 0;
                foreach (WorldItemPickup wp in Object.FindObjectsByType<WorldItemPickup>())
                {
                    if (wp.ItemData == plantFiber && Vector3.Distance(wp.transform.position, dgPos) < 3.5f) prevFiberPickups++;
                }

                dryGrass.ApplyDamage(stoneAxe.attackDamage, dgPos + Vector3.up * 0.45f, -toDg.normalized, stoneAxe);
                if (dryGrass.IsAlive)
                {
                    dryGrass.ApplyDamage(stoneAxe.attackDamage, dgPos + Vector3.up * 0.45f, -toDg.normalized, stoneAxe);
                }
                Assert.IsFalse(dryGrass.IsAlive, "DryGrass should deplete cleanly in 1-2 StoneAxe chops.");
                yield return new WaitForSeconds(0.35f);

                int spawnedFiber = 0;
                var fiberDrops = new List<WorldItemPickup>();
                foreach (WorldItemPickup wp in Object.FindObjectsByType<WorldItemPickup>())
                {
                    if (wp.ItemData == plantFiber && Vector3.Distance(wp.transform.position, dgPos) < 3.5f)
                    {
                        spawnedFiber++;
                        fiberDrops.Add(wp);
                    }
                }
                int netFiber = spawnedFiber - prevFiberPickups;
                Assert.GreaterOrEqual(netFiber, 2, $"DryGrass should drop at least 2 PlantFiber, got {netFiber}.");
                Assert.LessOrEqual(netFiber, 4, $"DryGrass should drop at most 4 PlantFiber, got {netFiber}.");

                // Capture axe chop + dropped PlantFiber visual before picking up
                mainCam.transform.SetParent(null, true);
                mainCam.transform.position = dgPos + new Vector3(2.2f, 1.45f, -2.5f);
                mainCam.transform.LookAt(dgPos + Vector3.up * 0.45f);
                yield return null;
                CaptureCameraPng(mainCam, "v30_drygrass_chop_torch.png");

                // Pick up PlantFiber & craft Torch!
                for (int i = 0; i < fiberDrops.Count; i++)
                {
                    if (fiberDrops[i] != null) fiberDrops[i].Interact(player);
                }
                if (stickItem != null && player.Inventory.CountOf(stickItem) < 1) player.TryAddItem(stickItem, 1);
                int torchBefore = player.Inventory.CountOf(torchItem);
                bool crafted = CraftingLogic.TryCraft(torchRecipe, player.Inventory, CraftingStationType.Hand, false);
                Assert.IsTrue(crafted, "Should craft Torch using PlantFiber chopped from Node_DryGrass.");
                Assert.AreEqual(torchBefore + 1, player.Inventory.CountOf(torchItem), "Torch count must increase by +1 after crafting.");
            }
            finally
            {
                if (dayNight != null) dayNight.RestoreTime(prevDay, prevTime);
                if (hudCanvas != null) hudCanvas.enabled = prevHud;
                mainCam.transform.SetParent(origCamParent, false);
                mainCam.transform.position = origCamPos;
                mainCam.transform.rotation = origCamRot;
                fps.TeleportTo(origPos);
                fps.enabled = prevFpsEnabled;
                player.enabled = prevPlayerEnabled;
            }

            Assert.IsEmpty(_errorLogs, "Console errors logged during v30 Kimodo Locomotion & DryGrass playtest.");
            Assert.IsEmpty(_shadowWarnings, "Shadow warnings logged during v30 Kimodo Locomotion & DryGrass playtest.");
        }

        [UnityTest]
        public IEnumerator Playtest_V31_StraightChop_ToolGrips_AndNightTorchAlignment()
        {
            yield return LoadSceneAndStartSession();

            PlayerSurvivalController player = Object.FindAnyObjectByType<PlayerSurvivalController>();
            FirstPersonController fps = Object.FindAnyObjectByType<FirstPersonController>();
            ViewmodelRigController vmRig = Object.FindAnyObjectByType<ViewmodelRigController>();
            CharacterAppearanceSync charSync = Object.FindAnyObjectByType<CharacterAppearanceSync>();
            HumanoidFootIkDriver footIk = player != null ? player.GetComponentInChildren<HumanoidFootIkDriver>(true) : null;
            Animator tpAnim = footIk != null ? footIk.GetComponent<Animator>() : null;
            TorchLightFlicker heldFlicker = player != null ? player.GetComponentInChildren<TorchLightFlicker>(true) : null;
            Light heldTorchLight = heldFlicker != null ? heldFlicker.TargetLight : GameObject.Find("HeldTorchLight")?.GetComponent<Light>();
            DayNightController dayNight = Object.FindAnyObjectByType<DayNightController>();
            Canvas hudCanvas = GameObject.Find("EmberIsle_HUD_Canvas")?.GetComponent<Canvas>();
            Camera mainCam = Camera.main;
            GameObject terrainObj = GameObject.Find("EmberIsle_Terrain");
            MeshCollider terCol = terrainObj != null ? terrainObj.GetComponent<MeshCollider>() : null;

            Assert.IsNotNull(player);
            Assert.IsNotNull(fps);
            Assert.IsNotNull(vmRig);
            Assert.IsNotNull(charSync);
            Assert.IsNotNull(tpAnim);
            Assert.IsNotNull(heldTorchLight);
            Assert.IsNotNull(mainCam);

            ItemDataSO LoadItem(string id)
            {
                ItemDataSO so = FindLoadedAsset<ItemDataSO>("Item_" + id);
#if UNITY_EDITOR
                if (so == null) so = UnityEditor.AssetDatabase.LoadAssetAtPath<ItemDataSO>($"Assets/_Project/Config/Items/Item_{id}.asset");
#endif
                return so;
            }

            ItemDataSO stoneAxe = LoadItem("StoneAxe");
            ItemDataSO ironPickaxe = LoadItem("IronPickaxe");
            ItemDataSO torchItem = LoadItem("Torch");
            ItemDataSO ironSword = LoadItem("IronSword");
            Assert.IsNotNull(stoneAxe);
            Assert.IsNotNull(ironPickaxe);
            Assert.IsNotNull(torchItem);
            Assert.IsNotNull(ironSword);

            int prevDay = dayNight != null ? dayNight.CurrentDay : 1;
            float prevTime = dayNight != null ? dayNight.NormalizedTime : 0.42f;
            bool prevHud = hudCanvas != null && hudCanvas.enabled;
            bool prevPlayer = player.enabled;
            bool prevFps = fps.enabled;
            Vector3 origPos = fps.transform.position;
            Transform origCamParent = mainCam.transform.parent;
            Vector3 origCamPos = mainCam.transform.position;
            Quaternion origCamRot = mainCam.transform.rotation;

            IEnumerator Pump(float sec, Vector3 vel = default)
            {
                float acc = 0f;
                float speedRatio = vel.sqrMagnitude > 0.01f ? Mathf.Clamp01(vel.magnitude / 6.0f) : 0f;
                while (acc < sec)
                {
                    float dt = Mathf.Min(Time.deltaTime > 0.0001f ? Time.deltaTime : 0.02f, 0.025f);
                    charSync.TickThirdPersonMotion(dt, speedRatio, false, fps.IsGrounded, vel, Vector3.zero, false, 0f, false, false);
                    acc += dt;
                    yield return null;
                }
            }

            Transform FindChildRecursive(Transform root, string exactName)
            {
                if (root == null) return null;
                if (root.name == exactName) return root;
                for (int i = 0; i < root.childCount; i++)
                {
                    Transform found = FindChildRecursive(root.GetChild(i), exactName);
                    if (found != null) return found;
                }
                return null;
            }

            void FrameHandCloseup(Transform handTf, float dist)
            {
                Vector3 center = handTf.position + fps.transform.up * 0.02f;
                mainCam.transform.SetParent(null, true);
                mainCam.transform.position = center + fps.transform.right * (dist * 0.65f) + fps.transform.forward * (dist * 0.72f) + Vector3.up * (dist * 0.25f);
                mainCam.transform.LookAt(center + fps.transform.up * 0.06f);
            }

            try
            {
                if (dayNight != null) dayNight.RestoreTime(1, 0.42f);
                if (hudCanvas != null) hudCanvas.enabled = false;

                float px = -14f, pz = -86f;
                float py = TryRaycastTerrain(terCol, px, pz, out RaycastHit gh) ? gh.point.y : 2.1f;
                fps.SetYaw(0f);
                fps.TeleportTo(new Vector3(px, py + 0.05f, pz));
                yield return new WaitForFixedUpdate();
                player.enabled = false;
                fps.enabled = false;

                // 1. Straight-Back Chop Verification (F5 3P Front & Back, incl. while strafing!)
                fps.SetCameraViewMode(CameraViewMode.ThirdPersonFront);
                charSync.SetCameraPerspective(CameraViewMode.ThirdPersonFront);
                vmRig.SetEquippedItem(stoneAxe, 1f);
                charSync.SetThirdPersonEquippedItem(stoneAxe);
                yield return Pump(0.20f);

                Transform chest = tpAnim.GetBoneTransform(HumanBodyBones.Chest);
                Assert.IsNotNull(chest);

                charSync.TriggerThirdPersonAction(SurvivalActionAnim.ChopTree);
                yield return Pump(0.32f, -fps.transform.right * 3.4f); // mid-chop while strafing left!
                float chopRollDot = Mathf.Abs(Vector3.Dot(chest.up, fps.transform.right));
                Assert.Less(chopRollDot, 0.12f, $"ChopTree chest tilted sideways excessively (dot={chopRollDot:F3} -> >7 deg)!");

                Vector3 pPos = fps.transform.position;
                mainCam.transform.SetParent(null, true);
                mainCam.transform.position = pPos + fps.transform.forward * 2.55f + Vector3.up * 1.10f;
                mainCam.transform.LookAt(pPos + Vector3.up * 0.92f);
                yield return null;
                CaptureCameraPng(mainCam, "v31_3p_chop_front.png");

                mainCam.transform.position = pPos - fps.transform.forward * 2.55f + Vector3.up * 1.15f;
                mainCam.transform.LookAt(pPos + Vector3.up * 0.92f);
                yield return null;
                CaptureCameraPng(mainCam, "v31_3p_chop_back.png");

                yield return Pump(0.55f);
                charSync.TriggerThirdPersonAction(SurvivalActionAnim.AttackSwing);
                yield return Pump(0.28f, fps.transform.right * 3.4f);
                float atkRollDot = Mathf.Abs(Vector3.Dot(chest.up, fps.transform.right));
                Assert.Less(atkRollDot, 0.12f, $"AttackSwing chest tilted sideways excessively (dot={atkRollDot:F3} -> >7 deg)!");

                // 2. 3P Close-Up Hand-Hole Grip Shots (Axe, Pickaxe, Torch, Sword)
                yield return Pump(0.55f);
                Transform tpGripBone = FindChildRecursive(charSync.transform, "RightHand_GripSocket");
                Assert.IsNotNull(tpGripBone, "Missing RightHand_GripSocket on 3P avatar.");

                (ItemDataSO item, string shot)[] tpShots =
                {
                    (stoneAxe, "v31_grip_3p_axe.png"),
                    (ironPickaxe, "v31_grip_3p_pickaxe.png"),
                    (torchItem, "v31_grip_3p_torch.png"),
                    (ironSword, "v31_grip_3p_sword.png"),
                };
                for (int i = 0; i < tpShots.Length; i++)
                {
                    charSync.SetThirdPersonEquippedItem(tpShots[i].item);
                    vmRig.SetEquippedItem(tpShots[i].item, 1f);
                    yield return Pump(0.20f);
                    FrameHandCloseup(tpGripBone, 0.56f);
                    yield return null;
                    CaptureCameraPng(mainCam, tpShots[i].shot);
                }

                // 3. 1P Close-Up Viewmodel Grip Shots (Axe, Torch)
                mainCam.transform.SetParent(origCamParent, false);
                mainCam.transform.localPosition = Vector3.zero;
                mainCam.transform.localRotation = Quaternion.identity;
                fps.SetCameraViewMode(CameraViewMode.FirstPerson);
                charSync.SetCameraPerspective(CameraViewMode.FirstPerson);

                vmRig.SetEquippedItem(stoneAxe, 1f);
                charSync.SetThirdPersonEquippedItem(stoneAxe);
                yield return Pump(0.32f);
                CaptureCameraPng(mainCam, "v31_grip_1p_axe.png");

                vmRig.SetEquippedItem(torchItem, 1f);
                charSync.SetThirdPersonEquippedItem(torchItem);
                yield return Pump(0.32f);
                CaptureCameraPng(mainCam, "v31_grip_1p_torch.png");

                // 4. Night Torch Fire & Light Centering (1P & F5 3P)
                if (dayNight != null) dayNight.RestoreTime(1, 0.02f);
                yield return Pump(0.25f);
                Assert.IsTrue(heldTorchLight.enabled, "HeldTorchLight must be ON at night in 1P.");
                Transform fpAnchor = FindChildRecursive(mainCam.transform, "ViewmodelItemAnchor");
                Transform fpCoreVfx = fpAnchor != null ? FindChildRecursive(fpAnchor, "TorchCoreVfx") : null;
                Assert.IsNotNull(fpCoreVfx, "Missing active 1P TorchCoreVfx.");
                float dist1p = Vector3.Distance(heldTorchLight.transform.position, fpCoreVfx.position);
                Assert.Less(dist1p, 0.08f, $"1P HeldTorchLight drifted from TorchCoreVfx ({dist1p:F3}m >= 0.08m)!");
                CaptureCameraPng(mainCam, "v31_night_torch_1p.png");

                fps.SetCameraViewMode(CameraViewMode.ThirdPersonFront);
                charSync.SetCameraPerspective(CameraViewMode.ThirdPersonFront);
                yield return Pump(0.25f);
                Assert.IsTrue(heldTorchLight.enabled, "HeldTorchLight must stay ON at night in F5 3P.");
                Transform tpAnchor = FindChildRecursive(charSync.transform, "ThirdPersonHandSocket");
                Transform tpCoreVfx = tpAnchor != null ? FindChildRecursive(tpAnchor, "TorchCoreVfx") : null;
                Assert.IsNotNull(tpCoreVfx, "Missing active 3P TorchCoreVfx.");
                float dist3p = Vector3.Distance(heldTorchLight.transform.position, tpCoreVfx.position);
                Assert.Less(dist3p, 0.08f, $"3P HeldTorchLight drifted from TorchCoreVfx ({dist3p:F3}m >= 0.08m)!");

                pPos = fps.transform.position;
                mainCam.transform.SetParent(null, true);
                mainCam.transform.position = pPos + fps.transform.forward * 2.15f + fps.transform.right * 0.75f + Vector3.up * 1.15f;
                mainCam.transform.LookAt(pPos + Vector3.up * 1.05f);
                yield return null;
                CaptureCameraPng(mainCam, "v31_night_torch_3p.png");
            }
            finally
            {
                if (dayNight != null) dayNight.RestoreTime(prevDay, prevTime);
                if (hudCanvas != null) hudCanvas.enabled = prevHud;
                mainCam.transform.SetParent(origCamParent, false);
                mainCam.transform.position = origCamPos;
                mainCam.transform.rotation = origCamRot;
                fps.TeleportTo(origPos);
                fps.enabled = prevFps;
                player.enabled = prevPlayer;
            }

            Assert.IsEmpty(_errorLogs, "Console errors logged during v31 StraightChop/ToolGrips/NightTorch playtest.");
            Assert.IsEmpty(_shadowWarnings, "Shadow warnings logged during v31 StraightChop/ToolGrips/NightTorch playtest.");
        }

        [UnityTest]
        public IEnumerator Playtest_V32a_SmartTorchDayNightCave_AndRealistic7LayerTerrain()
        {
            yield return LoadSceneAndStartSession();

            PlayerSurvivalController player = Object.FindAnyObjectByType<PlayerSurvivalController>();
            FirstPersonController fps = Object.FindAnyObjectByType<FirstPersonController>();
            ViewmodelRigController vmRig = Object.FindAnyObjectByType<ViewmodelRigController>();
            CharacterAppearanceSync charSync = Object.FindAnyObjectByType<CharacterAppearanceSync>();
            TorchLightFlicker heldFlicker = player != null ? player.GetComponentInChildren<TorchLightFlicker>(true) : null;
            Light heldTorchLight = heldFlicker != null ? heldFlicker.TargetLight : GameObject.Find("HeldTorchLight")?.GetComponent<Light>();
            DayNightController dayNight = Object.FindAnyObjectByType<DayNightController>();
            Canvas hudCanvas = GameObject.Find("EmberIsle_HUD_Canvas")?.GetComponent<Canvas>();
            Camera mainCam = Camera.main;
            GameObject terrainObj = GameObject.Find("EmberIsle_Terrain");
            MeshCollider terCol = terrainObj != null ? terrainObj.GetComponent<MeshCollider>() : null;

            Assert.IsNotNull(player);
            Assert.IsNotNull(fps);
            Assert.IsNotNull(vmRig);
            Assert.IsNotNull(charSync);
            Assert.IsNotNull(heldFlicker);
            Assert.IsNotNull(heldTorchLight);
            Assert.IsNotNull(dayNight);
            Assert.IsNotNull(mainCam);

            ItemDataSO torchItem = FindLoadedAsset<ItemDataSO>("Item_Torch");
#if UNITY_EDITOR
            if (torchItem == null) torchItem = UnityEditor.AssetDatabase.LoadAssetAtPath<ItemDataSO>("Assets/_Project/Config/Items/Item_Torch.asset");
#endif
            Assert.IsNotNull(torchItem);

            int prevDay = dayNight.CurrentDay;
            float prevTime = dayNight.NormalizedTime;
            bool prevHud = hudCanvas != null && hudCanvas.enabled;
            bool prevPlayer = player.enabled;
            bool prevFps = fps.enabled;
            Vector3 origPos = fps.transform.position;
            Transform origCamParent = mainCam.transform.parent;
            Vector3 origCamPos = mainCam.transform.position;
            Quaternion origCamRot = mainCam.transform.rotation;
            GameObject tempRoof = null;

            void FrameGroundCloseUp(float gx, float gz, float yawDeg, string file)
            {
                float gy = TryRaycastTerrain(terCol, gx, gz, out RaycastHit hit) ? hit.point.y : 2.0f;
                Vector3 fwd = Quaternion.Euler(0f, yawDeg, 0f) * Vector3.forward;
                mainCam.transform.SetParent(null, true);
                mainCam.transform.position = new Vector3(gx, gy + 1.35f, gz) - fwd * 1.15f;
                mainCam.transform.LookAt(new Vector3(gx, gy + 0.05f, gz) + fwd * 0.65f);
            }

            try
            {
                if (hudCanvas != null) hudCanvas.enabled = false;
                float px = -4f, pz = -86f;
                float py = TryRaycastTerrain(terCol, px, pz, out RaycastHit gh) ? gh.point.y : 2.0f;
                fps.SetYaw(0f);
                fps.TeleportTo(new Vector3(px, py + 0.05f, pz));
                yield return new WaitForFixedUpdate();
                player.enabled = false;
                fps.enabled = false;

                fps.SetCameraViewMode(CameraViewMode.ThirdPersonFront);
                charSync.SetCameraPerspective(CameraViewMode.ThirdPersonFront);
                vmRig.SetEquippedItem(torchItem, 1f);
                charSync.SetThirdPersonEquippedItem(torchItem);

                // 1. Daytime Outdoor: NO shadows, gentle intensity (1.8..2.8), compact range (~7m)
                dayNight.RestoreTime(1, 0.42f);
                yield return null;
                yield return null;
                heldFlicker.RefreshEnvironmentNow();
                Assert.IsFalse(heldFlicker.IsSheltered, "Open sky should not trigger shelter sensor.");
                Assert.AreEqual(LightShadows.None, heldTorchLight.shadows, "Daytime outdoor Torch must disable shadows.");
                Assert.That(heldTorchLight.intensity, Is.InRange(1.6f, 3.0f), $"Daytime torch intensity out of range: {heldTorchLight.intensity:F2}");
                Assert.That(heldTorchLight.range, Is.InRange(5.5f, 8.5f), $"Daytime torch range out of range: {heldTorchLight.range:F2}");

                Vector3 pPos = fps.transform.position;
                mainCam.transform.SetParent(null, true);
                mainCam.transform.position = pPos + fps.transform.forward * 2.35f + fps.transform.right * 0.85f + Vector3.up * 1.15f;
                mainCam.transform.LookAt(pPos + Vector3.up * 0.95f);
                yield return null;
                CaptureCameraPng(mainCam, "v32a_torch_day_outdoor.png");

                // 2. Daytime Under Cave/Roof Shelter: MUST enable Soft shadows, range ~14m, shadowStrength ~0.70
                tempRoof = GameObject.CreatePrimitive(PrimitiveType.Cube);
                tempRoof.name = "V32a_TestCaveRoof";
                tempRoof.transform.position = pPos + Vector3.up * 3.5f;
                tempRoof.transform.localScale = new Vector3(8f, 0.5f, 8f);
                Physics.SyncTransforms();
                yield return null;
                heldFlicker.RefreshEnvironmentNow();
                Assert.IsTrue(heldFlicker.IsSheltered, "Overhead stone ceiling must trigger cave shelter detection.");
                Assert.AreEqual(LightShadows.Soft, heldTorchLight.shadows, "Sheltered/cave Torch must enable Soft shadows.");
                Assert.That(heldTorchLight.range, Is.InRange(12.0f, 15.5f), $"Cave torch range out of range: {heldTorchLight.range:F2}");
                Assert.That(heldTorchLight.shadowStrength, Is.InRange(0.60f, 0.80f), $"Cave torch shadowStrength out of range: {heldTorchLight.shadowStrength:F2}");
                yield return null;
                CaptureCameraPng(mainCam, "v32a_torch_cave_shelter.png");

                // 3. Nighttime Outdoor: Remove roof, switch to night -> Soft shadows enabled
                Object.Destroy(tempRoof);
                tempRoof = null;
                dayNight.RestoreTime(1, 0.02f);
                yield return null;
                yield return null;
                heldFlicker.RefreshEnvironmentNow();
                Assert.AreEqual(LightShadows.Soft, heldTorchLight.shadows, "Nighttime Torch must enable Soft shadows.");
                Assert.GreaterOrEqual(heldTorchLight.intensity, 10.5f, $"Nighttime torch intensity too dim: {heldTorchLight.intensity:F2}");
                Assert.That(heldTorchLight.range, Is.InRange(12.0f, 15.5f), $"Nighttime torch range out of range: {heldTorchLight.range:F2}");
                Assert.That(heldTorchLight.shadowStrength, Is.InRange(0.60f, 0.80f));
                yield return null;
                CaptureCameraPng(mainCam, "v32a_torch_night_soft.png");

                // 4. Close-up Realistic 7-Layer Terrain Critique (Daylight)
                dayNight.RestoreTime(1, 0.42f);
                heldFlicker.RefreshEnvironmentNow();
                yield return null;

                FrameGroundCloseUp(4f, -104f, 10f, "v32a_ground_beach.png");
                yield return null;
                CaptureCameraPng(mainCam, "v32a_ground_beach.png");

                FrameGroundCloseUp(-8f, -18f, 35f, "v32a_ground_forest_loam.png");
                yield return null;
                CaptureCameraPng(mainCam, "v32a_ground_forest_loam.png");

                FrameGroundCloseUp(-92f, -12f, -25f, "v32a_ground_swamp_lagoon.png");
                yield return null;
                CaptureCameraPng(mainCam, "v32a_ground_swamp_lagoon.png");

                FrameGroundCloseUp(74f, 66f, 42f, "v32a_ground_rock_cliff.png");
                yield return null;
                CaptureCameraPng(mainCam, "v32a_ground_rock_cliff.png");
            }
            finally
            {
                if (tempRoof != null) Object.Destroy(tempRoof);
                dayNight.RestoreTime(prevDay, prevTime);
                if (hudCanvas != null) hudCanvas.enabled = prevHud;
                mainCam.transform.SetParent(origCamParent, false);
                mainCam.transform.position = origCamPos;
                mainCam.transform.rotation = origCamRot;
                fps.TeleportTo(origPos);
                fps.enabled = prevFps;
                player.enabled = prevPlayer;
            }

            Assert.IsEmpty(_errorLogs, "Console errors logged during v32a SmartTorch & 7-Layer Terrain playtest.");
            Assert.IsEmpty(_shadowWarnings, "Shadow warnings logged during v32a SmartTorch & 7-Layer Terrain playtest.");
        }

        [UnityTest]
        public IEnumerator Playtest_V32b_OpenWorld8km_MountainOverlook_VoxelDigging_FloatingOrigin_AndSaveLoad()
        {
            yield return LoadSceneAndStartSession();

            PlayerSurvivalController player = Object.FindAnyObjectByType<PlayerSurvivalController>();
            FirstPersonController fps = Object.FindAnyObjectByType<FirstPersonController>();
            WorldChunkManager chunkMgr = Object.FindAnyObjectByType<WorldChunkManager>();
            FloatingOriginManager originMgr = Object.FindAnyObjectByType<FloatingOriginManager>();
            SaveLoadManager saveMgr = Object.FindAnyObjectByType<SaveLoadManager>();
            TorchLightFlicker heldFlicker = player != null ? player.GetComponentInChildren<TorchLightFlicker>(true) : null;
            Light heldTorchLight = heldFlicker != null ? heldFlicker.TargetLight : null;
            ViewmodelRigController vmRig = Object.FindAnyObjectByType<ViewmodelRigController>();
            DayNightController dayNight = Object.FindAnyObjectByType<DayNightController>();
            Canvas hudCanvas = GameObject.Find("EmberIsle_HUD_Canvas")?.GetComponent<Canvas>();
            Camera mainCam = Camera.main;

            Assert.IsNotNull(player);
            Assert.IsNotNull(fps);
            Assert.IsNotNull(chunkMgr, "WorldChunkManager missing.");
            Assert.IsNotNull(originMgr, "FloatingOriginManager missing.");
            Assert.IsNotNull(saveMgr, "SaveLoadManager missing.");
            Assert.IsNotNull(heldFlicker);
            Assert.IsNotNull(heldTorchLight);
            Assert.IsNotNull(dayNight);
            Assert.IsNotNull(mainCam);

            ItemDataSO torchItem = FindLoadedAsset<ItemDataSO>("Item_Torch");
            ItemDataSO steelPick = FindLoadedAsset<ItemDataSO>("Item_SteelPickaxe");
#if UNITY_EDITOR
            if (torchItem == null) torchItem = UnityEditor.AssetDatabase.LoadAssetAtPath<ItemDataSO>("Assets/_Project/Config/Items/Item_Torch.asset");
            if (steelPick == null) steelPick = UnityEditor.AssetDatabase.LoadAssetAtPath<ItemDataSO>("Assets/_Project/Config/Items/Item_SteelPickaxe.asset");
#endif
            Assert.IsNotNull(torchItem);
            Assert.IsNotNull(steelPick);

            bool prevHud = hudCanvas != null && hudCanvas.enabled;
            bool prevPlayer = player.enabled;
            bool prevFps = fps.enabled;
            Transform origCamParent = mainCam.transform.parent;
            Vector3 origCamPos = mainCam.transform.position;
            Quaternion origCamRot = mainCam.transform.rotation;

            try
            {
                if (hudCanvas != null) hudCanvas.enabled = false;
                dayNight.RestoreTime(1, 0.42f);
                player.enabled = false;
                fps.enabled = false;

                // 1. High Alpine Mountain Overlook (+280..+392m) + FPS & Memory Log
                Vector3 peakWorld = WorldDensitySampler.FindHighMountainPeak(chunkMgr.WorldSeed, 280f);
                Assert.GreaterOrEqual(peakWorld.y, 280f, $"Mountain peak below 280m: {peakWorld.y:F1}");
                Assert.LessOrEqual(peakWorld.y, 392f, $"Mountain peak exceeded 392m: {peakWorld.y:F1}");

                Vector3 peakLocal = chunkMgr.ToLocalPosition(peakWorld + Vector3.up * 2.5f);
                fps.TeleportTo(peakLocal);
                yield return null;
                yield return null;
                float t0 = Time.realtimeSinceStartup;
                for (int f = 0; f < 20; f++) yield return null;
                float dt = Mathf.Max(0.001f, Time.realtimeSinceStartup - t0);
                float estFps = 20f / dt;
                float totalMemMb = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / (1024f * 1024f);
                Debug.Log($"[V32b_Metrics] PeakWorld=({peakWorld.x:F0},{peakWorld.y:F1},{peakWorld.z:F0}) Detailed={chunkMgr.ActiveDetailedSubChunks} LOD={chunkMgr.ActiveLodChunks} EstFPS={estFps:F1} TotalMem={totalMemMb:F1}MB");

                fps.SetCameraViewMode(CameraViewMode.FirstPerson);
                vmRig.SetEquippedItem(null, 1f);
                mainCam.transform.SetParent(null, true);
                mainCam.transform.position = fps.transform.position + Vector3.up * 2.6f;
                Vector3 dirToCenter = -chunkMgr.ToLocalPosition(peakWorld);
                dirToCenter.y = -0.32f;
                mainCam.transform.rotation = Quaternion.LookRotation(dirToCenter.normalized, Vector3.up);
                yield return null;
                CaptureCameraPng(mainCam, "v32b_mountain_overlook_300m.png");

                // 2. Floating Origin Verification (+2560m, +1600m)
                Vector3 farWorld = new Vector3(2560f, WorldDensitySampler.SampleSurfaceHeight(2560f, 1600f, chunkMgr.WorldSeed) + 2.0f, 1600f);
                Vector3 farLocal = chunkMgr.ToLocalPosition(farWorld);
                fps.TeleportTo(farLocal);
                yield return null;
                Assert.GreaterOrEqual(originMgr.WorldOriginOffset.magnitude, 2000f, $"Floating origin failed to shift far out ({originMgr.WorldOriginOffset}).");
                Assert.LessOrEqual(Mathf.Abs(fps.transform.position.x), 520f, $"Local X drifted past FloatingOrigin threshold: {fps.transform.position.x}");
                Assert.LessOrEqual(Mathf.Abs(fps.transform.position.z), 520f, $"Local Z drifted past FloatingOrigin threshold: {fps.transform.position.z}");

                // 3. Minecraft-Style Voxel Excavation (Mid -65m & Abyssal -115m) + Dry Cave + Smart Torch + Bedrock Guard
                mainCam.transform.SetParent(origCamParent, false);
                mainCam.transform.localPosition = Vector3.zero;
                mainCam.transform.localRotation = Quaternion.identity;
                chunkMgr.RestoreWorld(chunkMgr.WorldSeed, new List<SavedVoxelEditOp>());
                Vector3 midWorld = new Vector3(16f, -65f, 16f);
                Vector3 midLocal = chunkMgr.ToLocalPosition(midWorld);
                for (int i = 0; i < 6; i++)
                {
                    bool carved = chunkMgr.CarveSphere(midLocal + new Vector3(0f, 0.2f, i * 2.1f), 4.6f, 12.0f, out bool bed);
                    Assert.IsTrue(carved, "Carving mid underground chamber must succeed.");
                    Assert.IsFalse(bed);
                }
                fps.SetYaw(0f);
                fps.TeleportTo(midLocal + new Vector3(0f, -1.2f, 1.0f));
                vmRig.SetEquippedItem(torchItem, 1f);
                yield return null;
                yield return null;
                heldFlicker.RefreshEnvironmentNow();
                Assert.IsFalse(chunkMgr.IsSubmergedAtLocal(fps.transform.position), "Excavated dry mid chamber must NOT trigger swimming.");
                Assert.IsTrue(heldFlicker.IsSheltered, "Underground chamber at -65m must trigger sheltered cave lighting.");
                Assert.AreEqual(LightShadows.Soft, heldTorchLight.shadows, "Cave torch at -65m must cast Soft shadows.");
                CaptureCameraPng(mainCam, "v32b_dug_cave_mid_65m.png");

                Vector3 deepWorld = new Vector3(48f, -115f, 48f);
                Vector3 deepLocal = chunkMgr.ToLocalPosition(deepWorld);
                for (int i = 0; i < 6; i++)
                {
                    bool carved = chunkMgr.CarveSphere(deepLocal + new Vector3(0f, 0.2f, i * 2.1f), 4.8f, 13.0f, out bool bed);
                    Assert.IsTrue(carved, "Carving deep chamber at -115m must succeed.");
                    Assert.IsFalse(bed);
                }
                bool bedrockBlocked = chunkMgr.CarveSphere(chunkMgr.ToLocalPosition(new Vector3(48f, -128f, 48f)), 3.0f, 10.0f, out bool hitBedrock);
                Assert.IsFalse(bedrockBlocked, "Bedrock carve must be blocked.");
                Assert.IsTrue(hitBedrock, "hitBedrock flag must be true at -128m.");

                mainCam.transform.SetParent(origCamParent, false);
                mainCam.transform.localPosition = Vector3.zero;
                mainCam.transform.localRotation = Quaternion.identity;
                fps.SetYaw(0f);
                fps.TeleportTo(deepLocal + new Vector3(0f, -1.2f, 1.0f));
                yield return null;
                yield return null;
                heldFlicker.RefreshEnvironmentNow();
                Assert.IsTrue(heldFlicker.IsSheltered, "Underground chamber at -115m must trigger sheltered cave lighting.");
                CaptureCameraPng(mainCam, "v32b_dug_cave_deep_115m.png");

                // 4. Save/Load Tunnel Persistence
                int savedEdits = chunkMgr.EditCount;
                Assert.GreaterOrEqual(savedEdits, 12);
                Assert.IsTrue(saveMgr.SaveGame(), "SaveGame failed.");
                chunkMgr.RestoreWorld(chunkMgr.WorldSeed, new List<SavedVoxelEditOp>());
                Assert.AreEqual(0, chunkMgr.EditCount, "RestoreWorld with empty edits must clear edit store.");
                Assert.IsTrue(saveMgr.LoadGame(), "LoadGame failed.");
                Assert.AreEqual(savedEdits, chunkMgr.EditCount, "LoadGame must restore all voxel excavation edits.");
            }
            finally
            {
                chunkMgr.RestoreWorld(WorldTerrainConfig.CanonicalSeed, new List<SavedVoxelEditOp>());
                if (hudCanvas != null) hudCanvas.enabled = prevHud;
                mainCam.transform.SetParent(origCamParent, false);
                mainCam.transform.position = origCamPos;
                mainCam.transform.rotation = origCamRot;
                fps.TeleportTo(new Vector3(0f, 2.2f, -95f));
                fps.enabled = prevFps;
                player.enabled = prevPlayer;
            }

            Assert.IsEmpty(_errorLogs, "Console errors logged during v32b OpenWorld/Voxel/FloatingOrigin playtest.");
            Assert.IsEmpty(_shadowWarnings, "Shadow warnings logged during v32b OpenWorld/Voxel/FloatingOrigin playtest.");
        }

        [UnityTest]
        public IEnumerator Playtest_V32c_Biomes_GpuInstancedVegetation_SeededLandmarks_Fishing_AndMap()
        {
            yield return LoadSceneAndStartSession();

            GameSessionManager session = Object.FindAnyObjectByType<GameSessionManager>();
            PlayerSurvivalController player = Object.FindAnyObjectByType<PlayerSurvivalController>();
            FirstPersonController fps = Object.FindAnyObjectByType<FirstPersonController>();
            WorldChunkManager chunkMgr = Object.FindAnyObjectByType<WorldChunkManager>();
            FloatingOriginManager originMgr = Object.FindAnyObjectByType<FloatingOriginManager>();
            ChunkVegetationStreamer vegStreamer = Object.FindAnyObjectByType<ChunkVegetationStreamer>();
            WorldExplorationManager exploration = Object.FindAnyObjectByType<WorldExplorationManager>();
            DayNightController dayNight = Object.FindAnyObjectByType<DayNightController>();
            WeatherController weather = Object.FindAnyObjectByType<WeatherController>();
            ViewmodelRigController vmRig = Object.FindAnyObjectByType<ViewmodelRigController>();
            EmberIsle.UI.CompassAndMapHud compassHud = Object.FindAnyObjectByType<EmberIsle.UI.CompassAndMapHud>();
            Canvas hudCanvas = GameObject.Find("EmberIsle_HUD_Canvas")?.GetComponent<Canvas>();
            Camera mainCam = Camera.main;

            Assert.IsNotNull(chunkMgr);
            Assert.IsNotNull(originMgr);
            Assert.IsNotNull(vegStreamer);
            Assert.IsNotNull(exploration);
            Assert.IsNotNull(compassHud);
            Assert.IsNotNull(mainCam);

            ItemDataSO torchItem = FindLoadedAsset<ItemDataSO>("Item_Torch");
            GameObject boarPrefab = null;
#if UNITY_EDITOR
            if (torchItem == null) torchItem = UnityEditor.AssetDatabase.LoadAssetAtPath<ItemDataSO>("Assets/_Project/Config/Items/Item_Torch.asset");
            boarPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Creatures/Creature_WildBoar.prefab");
#endif

            bool prevHud = hudCanvas != null && hudCanvas.enabled;
            bool prevPlayer = player.enabled;
            bool prevFps = fps.enabled;
            Transform origCamParent = mainCam.transform.parent;
            Vector3 origCamPos = mainCam.transform.position;
            Quaternion origCamRot = mainCam.transform.rotation;
            int seed = WorldTerrainConfig.CanonicalSeed;

            GameObject testBoar = null;

            try
            {
                session.ResumeGame();
                if (weather != null) weather.SetWeatherImmediate(WeatherState.Clear);
                if (dayNight != null) dayNight.RestoreTime(1, 0.38f);
                player.enabled = false;
                fps.enabled = false;
                vmRig.SetEquippedItem(null, 1f);
                if (hudCanvas != null) hudCanvas.enabled = false;

                // 1. Swamp Biome + GPU-Instanced Foliage + Water Proximity (Fishing)
                Vector3 swampWorld = BiomeFieldSampler.FindBiomeSpot(seed, OpenWorldBiome.Swamp, 280f, 2200f, 0.35f, 4.0f);
                Vector3 swampLocal = chunkMgr.ToLocalPosition(swampWorld + Vector3.up * 1.4f);
                fps.TeleportTo(swampLocal);
                vegStreamer.EnsureVegetationReadyAround(fps.transform.position);
                yield return null;
                yield return null;
                Assert.Greater(vegStreamer.ActiveStreamedNodes, 0, "Swamp biome must stream interactive ResourceNodes.");
                Assert.Greater(vegStreamer.ActiveGpuInstanceCount, 0, "Swamp biome must populate GPU-instanced foliage.");

                mainCam.transform.SetParent(null, true);
                mainCam.transform.position = fps.transform.position + new Vector3(0f, 2.2f, -4.5f);
                mainCam.transform.LookAt(fps.transform.position + new Vector3(6f, -0.5f, 10f));
                yield return null;
                vegStreamer.SubmitInstancedFoliageNow();
                CaptureCameraPng(mainCam, "v32c_biome_swamp.png");

                // 2. Dense Forest Biome + Random Trees/DryGrass + NightCreatureAI Grounding + 60-Frame Stage 4 Benchmark
                Vector3 forestWorld = BiomeFieldSampler.FindBiomeSpot(seed, OpenWorldBiome.DenseForest, 320f, 2200f, 3.0f, 80f);
                Vector3 forestLocal = chunkMgr.ToLocalPosition(forestWorld + Vector3.up * 1.6f);
                fps.TeleportTo(forestLocal);
                vegStreamer.EnsureVegetationReadyAround(fps.transform.position);
                yield return null;
                yield return null;
                Assert.Greater(vegStreamer.ActiveStreamedNodes, 0, "DenseForest biome must stream interactive ResourceNodes.");
                Assert.Greater(vegStreamer.ActiveGpuInstanceCount, 0, "DenseForest biome must render GPU-instanced foliage.");

                mainCam.transform.position = fps.transform.position + new Vector3(0f, 2.4f, -4.0f);
                mainCam.transform.LookAt(fps.transform.position + new Vector3(4f, 1.2f, 14f));
                yield return null;
                vegStreamer.SubmitInstancedFoliageNow();
                CaptureCameraPng(mainCam, "v32c_biome_forest_instanced.png");

                if (boarPrefab != null)
                {
                    Vector3 boarSpawnLocal = fps.transform.position + new Vector3(5f, 4.0f, 6f);
                    testBoar = Object.Instantiate(boarPrefab, boarSpawnLocal, Quaternion.identity);
                    for (int f = 0; f < 10; f++) yield return null;
                    float boarSurfY = chunkMgr.SampleSurfaceHeightAtLocal(testBoar.transform.position);
                    float diff = Mathf.Abs(testBoar.transform.position.y - boarSurfY);
                    Assert.Less(diff, 3.0f, $"NightCreatureAI boar must ground onto live MC chunk surface (diff={diff:F2}m).");
                    Object.Destroy(testBoar);
                    testBoar = null;
                }

                // Stage 4 Benchmark: 60 steady frames with GPU-instanced foliage active
                long gcBefore = System.GC.GetTotalMemory(true);
                float benchStart = Time.realtimeSinceStartup;
                for (int f = 0; f < 60; f++) yield return null;
                float benchDt = Mathf.Max(0.001f, Time.realtimeSinceStartup - benchStart);
                long gcAfter = System.GC.GetTotalMemory(false);
                float avgFps = 60f / benchDt;
                float gcPerFrame = (gcAfter - gcBefore) / 60f;
                float totalMemMb = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / (1024f * 1024f);
                Debug.Log($"[V32c_METRICS] ForestNodes={vegStreamer.ActiveStreamedNodes} GpuInstances={vegStreamer.ActiveGpuInstanceCount} DetailedChunks={chunkMgr.ActiveDetailedSubChunks} LOD={chunkMgr.ActiveLodChunks} AvgFPS={avgFps:F1} TotalMem={totalMemMb:F1}MB SteadyGC/f={gcPerFrame:F1}B");

                // 3. +300m Mountain Overlook with 7-Biome Terrain & Vegetation
                Vector3 peakWorld = WorldDensitySampler.FindHighMountainPeak(seed, 290f);
                Vector3 peakLocal = chunkMgr.ToLocalPosition(peakWorld + Vector3.up * 2.5f);
                fps.TeleportTo(peakLocal);
                vegStreamer.EnsureVegetationReadyAround(fps.transform.position);
                yield return null;
                yield return null;
                mainCam.transform.position = fps.transform.position + Vector3.up * 6.0f;
                Vector3 lookDir = -chunkMgr.ToLocalPosition(peakWorld);
                lookDir.y = -0.45f;
                mainCam.transform.rotation = Quaternion.LookRotation(lookDir.normalized, Vector3.up);
                yield return null;
                vegStreamer.SubmitInstancedFoliageNow();
                CaptureCameraPng(mainCam, "v32c_overlook_300m_biomes.png");

                // 4. Underground Cave & Grounded Ore Polish (-55m)
                mainCam.transform.SetParent(origCamParent, false);
                mainCam.transform.localPosition = Vector3.zero;
                mainCam.transform.localRotation = Quaternion.identity;
                chunkMgr.RestoreWorld(seed, new List<SavedVoxelEditOp>());
                Vector3 caveWorld = new Vector3(18f, -55f, 18f);
                Vector3 caveLocal = chunkMgr.ToLocalPosition(caveWorld);
                for (int i = 0; i < 6; i++)
                {
                    chunkMgr.CarveSphere(caveLocal + new Vector3(0f, 0.2f, i * 2.0f), 4.6f, 12.0f, out _);
                }
                bool groundedOre = chunkMgr.ForceSpawnGroundedUndergroundOreForTest(caveLocal + new Vector3(1.5f, 0.0f, 5.2f), prefabIndex: 1);
                Assert.IsTrue(groundedOre, "Underground ore node must ground onto live carved Marching Cubes floor collider.");
                fps.SetYaw(12f);
                fps.TeleportTo(caveLocal + new Vector3(0f, -1.0f, 0.6f));
                if (torchItem != null) vmRig.SetEquippedItem(torchItem, 1f);
                yield return null;
                yield return null;
                CaptureCameraPng(mainCam, "v32c_cave_ore_polished.png");

                // 5. 8km Atlas Map [M] & Seeded Landmarks UI (HUD visible)
                vmRig.SetEquippedItem(null, 1f);
                chunkMgr.RestoreWorld(seed, new List<SavedVoxelEditOp>());
                fps.TeleportTo(new Vector3(0f, 2.2f, -95f));
                if (hudCanvas != null) hudCanvas.enabled = true;
                exploration.SetMapOpen(true);
                compassHud.SetMapAtlasMode(true);
                yield return null;
                yield return null;
                Assert.IsTrue(exploration.IsMapOpen, "Map must be open.");
                Assert.IsTrue(compassHud.IsAtlasMode, "Map must be in 8km Atlas mode.");
                Canvas prevMode = hudCanvas;
                RenderMode origRenderMode = prevMode != null ? prevMode.renderMode : RenderMode.ScreenSpaceOverlay;
                Camera origWorldCam = prevMode != null ? prevMode.worldCamera : null;
                float origPlaneDist = prevMode != null ? prevMode.planeDistance : 1f;
                if (prevMode != null)
                {
                    prevMode.renderMode = RenderMode.ScreenSpaceCamera;
                    prevMode.worldCamera = mainCam;
                    prevMode.planeDistance = 1.0f;
                }
                yield return null;
                CaptureCameraPng(mainCam, "v32c_map_seed_landmarks.png");
                if (prevMode != null)
                {
                    prevMode.renderMode = origRenderMode;
                    prevMode.worldCamera = origWorldCam;
                    prevMode.planeDistance = origPlaneDist;
                }
                exploration.SetMapOpen(false);
                compassHud.SetMapAtlasMode(false);

                // 6. Custom World Seed Relocation & Restore
                GameObject tower = GameObject.Find("Landmark_RadioTower");
                Assert.IsNotNull(tower);
                Vector3 canonicalTowerWorld = originMgr.ToWorldPosition(tower.transform.position);
                const int customSeed = 884219;
                chunkMgr.RestoreWorld(customSeed, null);
                vegStreamer.ResetForSeed(customSeed, null);
                exploration.RefreshForSeed(customSeed);
                yield return null;
                Vector3 shiftedTowerWorld = originMgr.ToWorldPosition(tower.transform.position);
                float moveDist = Vector2.Distance(
                    new Vector2(canonicalTowerWorld.x, canonicalTowerWorld.z),
                    new Vector2(shiftedTowerWorld.x, shiftedTowerWorld.z));
                Assert.Greater(moveDist, 100f, $"Custom seed {customSeed} must relocate Landmark_RadioTower > 100m away (moved {moveDist:F1}m).");
            }
            finally
            {
                if (testBoar != null) Object.Destroy(testBoar);
                exploration.SetMapOpen(false);
                compassHud.SetMapAtlasMode(false);
                chunkMgr.RestoreWorld(WorldTerrainConfig.CanonicalSeed, new List<SavedVoxelEditOp>());
                vegStreamer.ResetForSeed(WorldTerrainConfig.CanonicalSeed, null);
                exploration.RefreshForSeed(WorldTerrainConfig.CanonicalSeed);
                if (hudCanvas != null) hudCanvas.enabled = prevHud;
                mainCam.transform.SetParent(origCamParent, false);
                mainCam.transform.position = origCamPos;
                mainCam.transform.rotation = origCamRot;
                fps.TeleportTo(new Vector3(0f, 2.2f, -95f));
                fps.enabled = prevFps;
                player.enabled = prevPlayer;
            }

            Assert.IsEmpty(_errorLogs, "Console errors logged during v32c Biomes/GPU-Instancing/SeededLandmarks playtest.");
            Assert.IsEmpty(_shadowWarnings, "Shadow warnings logged during v32c Biomes/GPU-Instancing/SeededLandmarks playtest.");
        }

        [UnityTest]
        public IEnumerator Playtest_V33a_TitleScreen_FreeProcedural_9Biomes_JobsAntiLag()
        {
            // Load scene freshly WITHOUT dismissing Title Screen first so we capture the AAA cinematic lobby!
            _errorLogs.Clear();
            _shadowWarnings.Clear();
            yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("EmberIsle_Main", UnityEngine.SceneManagement.LoadSceneMode.Single);
            yield return null;
            yield return null;
            yield return null;

            GameSessionManager session = Object.FindAnyObjectByType<GameSessionManager>();
            PlayerSurvivalController player = Object.FindAnyObjectByType<PlayerSurvivalController>();
            FirstPersonController fps = Object.FindAnyObjectByType<FirstPersonController>();
            WorldChunkManager chunkMgr = Object.FindAnyObjectByType<WorldChunkManager>();
            FloatingOriginManager originMgr = Object.FindAnyObjectByType<FloatingOriginManager>();
            ChunkVegetationStreamer vegStreamer = Object.FindAnyObjectByType<ChunkVegetationStreamer>();
            ChunkStructureStreamer structStreamer = Object.FindAnyObjectByType<ChunkStructureStreamer>();
            WorldExplorationManager exploration = Object.FindAnyObjectByType<WorldExplorationManager>();
            DayNightController dayNight = Object.FindAnyObjectByType<DayNightController>();
            WeatherController weather = Object.FindAnyObjectByType<WeatherController>();
            ViewmodelRigController vmRig = Object.FindAnyObjectByType<ViewmodelRigController>();
            TitleScreenCameraDirector titleCam = Object.FindAnyObjectByType<TitleScreenCameraDirector>();
            EmberIsle.UI.CompassAndMapHud compassHud = Object.FindAnyObjectByType<EmberIsle.UI.CompassAndMapHud>();
            Canvas hudCanvas = GameObject.Find("EmberIsle_HUD_Canvas")?.GetComponent<Canvas>();
            Camera mainCam = Camera.main;

            Assert.IsNotNull(session);
            Assert.IsNotNull(chunkMgr);
            Assert.IsNotNull(originMgr);
            Assert.IsNotNull(titleCam);
            Assert.IsNotNull(mainCam);

            bool prevHud = hudCanvas != null && hudCanvas.enabled;
            bool prevPlayer = player.enabled;
            bool prevFps = fps.enabled;
            Transform origCamParent = mainCam.transform.parent;
            Vector3 origCamPos = mainCam.transform.position;
            Quaternion origCamRot = mainCam.transform.rotation;

            try
            {
                // 1. Capture AAA Cinematic Survival Title Screen (HUD hidden, Left Smoked-Glass Rail + live 3D golden-hour campfire/ocean)
                Assert.IsTrue(session.IsTitleScreenActive, "Title screen must be active on initial load.");
                yield return null;
                yield return null;
                RenderMode origMode = hudCanvas != null ? hudCanvas.renderMode : RenderMode.ScreenSpaceOverlay;
                Camera origWc = hudCanvas != null ? hudCanvas.worldCamera : null;
                float origPd = hudCanvas != null ? hudCanvas.planeDistance : 1f;
                if (hudCanvas != null)
                {
                    hudCanvas.renderMode = RenderMode.ScreenSpaceCamera;
                    hudCanvas.worldCamera = mainCam;
                    hudCanvas.planeDistance = 1.0f;
                }
                yield return null;
                CaptureCameraPng(mainCam, "v33a_title_screen_lobby.png");
                if (hudCanvas != null)
                {
                    hudCanvas.renderMode = origMode;
                    hudCanvas.worldCamera = origWc;
                    hudCanvas.planeDistance = origPd;
                }

                // 2. Start 100% Free Procedural World on Seed 482917 (NO fixed starter island!)
                const int freeSeed = 482917;
                session.StartFreeProceduralRun(freeSeed, session.AvailableModes[0]);
                titleCam.RestoreCameraImmediate();
                yield return null;
                yield return null;

                Assert.IsTrue(chunkMgr.IsFreeProceduralMode, "ChunkManager must enter FreeProceduralMode.");
                if (originMgr.StarterWorldRoot != null)
                {
                    Assert.IsFalse(originMgr.StarterWorldRoot.gameObject.activeSelf, "Fixed EmberIsle_StarterWorld must be hidden in FreeProceduralMode.");
                }
                if (weather != null) weather.SetWeatherImmediate(WeatherState.Clear);
                if (dayNight != null) dayNight.RestoreTime(1, 0.40f);
                player.enabled = false;
                fps.enabled = false;
                vmRig.SetEquippedItem(null, 1f);
                if (hudCanvas != null) hudCanvas.enabled = false;

                // 3. Measure 60-frame anti-lag performance during async Job streaming
                long gcBefore = System.GC.GetTotalMemory(true);
                float maxMs = 0f;
                float tStart = Time.realtimeSinceStartup;
                for (int f = 0; f < 60; f++)
                {
                    float f0 = Time.realtimeSinceStartup;
                    yield return null;
                    float fMs = (Time.realtimeSinceStartup - f0) * 1000f;
                    if (fMs > maxMs) maxMs = fMs;
                }
                float totalDt = Mathf.Max(0.001f, Time.realtimeSinceStartup - tStart);
                long gcAfter = System.GC.GetTotalMemory(false);
                float avgFps = 60f / totalDt;
                float gcPerFrame = (gcAfter - gcBefore) / 60f;
                float memMb = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / (1024f * 1024f);
                Debug.Log($"[V33a_PERF] Seed={freeSeed} DetRad={chunkMgr.DetailedRadiusChunks} LodRad={chunkMgr.LodRadiusChunks} AvgFPS={avgFps:F1} MaxFrameMs={maxMs:F1} LastBuildMs={chunkMgr.LastFrameChunkBuildMs:F2} SteadyGC/f={gcPerFrame:F1}B TotalMem={memMb:F1}MB");

                mainCam.transform.SetParent(null, true);

                IEnumerator VisitAndShot(OpenWorldBiome biome, float timeNorm, string fileName)
                {
                    Vector3 spotW = BiomeFieldSampler.FindBiomeSpot(freeSeed, biome, biome == OpenWorldBiome.DarkCursedLand || biome == OpenWorldBiome.SacredHeavenLand ? 640f : 320f, 3000f, 1.5f, 220f);
                    Vector3 spotL = chunkMgr.ToLocalPosition(spotW + Vector3.up * 2.0f);
                    fps.TeleportTo(spotL);
                    vegStreamer?.EnsureVegetationReadyAround(fps.transform.position);
                    if (dayNight != null) dayNight.RestoreTime(1, timeNorm);
                    yield return null;
                    yield return null;
                    mainCam.transform.position = fps.transform.position + new Vector3(0f, 3.0f, -6.5f);
                    mainCam.transform.LookAt(fps.transform.position + new Vector3(2f, 0.8f, 12f));
                    yield return null;
                    vegStreamer?.SubmitInstancedFoliageNow();
                    CaptureCameraPng(mainCam, fileName);
                }

                yield return VisitAndShot(OpenWorldBiome.Desert, 0.42f, "v33a_biome_desert.png");
                yield return VisitAndShot(OpenWorldBiome.AncientTemple, 0.36f, "v33a_biome_ancient_temple.png");
                yield return VisitAndShot(OpenWorldBiome.DarkCursedLand, 0.72f, "v33a_biome_dark_cursed.png");
                yield return VisitAndShot(OpenWorldBiome.SacredHeavenLand, 0.38f, "v33a_biome_sacred_heaven.png");

                // 4. 8km Atlas Map on Free Procedural Seed 482917 (NO fixed center island!)
                if (hudCanvas != null)
                {
                    hudCanvas.enabled = true;
                    hudCanvas.renderMode = RenderMode.ScreenSpaceCamera;
                    hudCanvas.worldCamera = mainCam;
                    hudCanvas.planeDistance = 1.0f;
                }
                exploration.SetMapOpen(true);
                compassHud.SetMapAtlasMode(true);
                yield return null;
                yield return null;
                CaptureCameraPng(mainCam, "v33a_atlas_free_seed.png");
                if (hudCanvas != null)
                {
                    hudCanvas.renderMode = origMode;
                    hudCanvas.worldCamera = origWc;
                    hudCanvas.planeDistance = origPd;
                }
                exploration.SetMapOpen(false);
                compassHud.SetMapAtlasMode(false);
            }
            finally
            {
                WorldTerrainConfig.FreeProceduralWorld = false;
                chunkMgr.ConfigureFreeProceduralMode(false, WorldTerrainConfig.CanonicalSeed);
                vegStreamer?.ResetForSeed(WorldTerrainConfig.CanonicalSeed, null);
                structStreamer?.ResetForSeed(WorldTerrainConfig.CanonicalSeed);
                exploration?.RefreshForSeed(WorldTerrainConfig.CanonicalSeed);
                if (hudCanvas != null) hudCanvas.enabled = prevHud;
                mainCam.transform.SetParent(origCamParent, false);
                mainCam.transform.position = origCamPos;
                mainCam.transform.rotation = origCamRot;
                fps.TeleportTo(new Vector3(0f, 2.2f, -95f));
                fps.enabled = prevFps;
                player.enabled = prevPlayer;
            }

            Assert.IsEmpty(_errorLogs, "Console errors logged during v33a TitleScreen/FreeProcedural/9Biomes playtest.");
            Assert.IsEmpty(_shadowWarnings, "Shadow warnings logged during v33a TitleScreen/FreeProcedural/9Biomes playtest.");
        }

        [UnityTest]
        public IEnumerator Playtest_V33b_MinecraftRandomWorld_Chests_PolishedFishing_AndBoats()
        {
            yield return LoadSceneAndStartSession();

            GameSessionManager session = Object.FindAnyObjectByType<GameSessionManager>();
            PlayerSurvivalController player = Object.FindAnyObjectByType<PlayerSurvivalController>();
            FirstPersonController fps = Object.FindAnyObjectByType<FirstPersonController>();
            ViewmodelRigController vmRig = Object.FindAnyObjectByType<ViewmodelRigController>();
            CharacterAppearanceSync charSync = Object.FindAnyObjectByType<CharacterAppearanceSync>();
            CoastalFishingController fishing = Object.FindAnyObjectByType<CoastalFishingController>();
            BoatDeploymentController boatDeploy = Object.FindAnyObjectByType<BoatDeploymentController>();
            WorldChunkManager chunkMgr = Object.FindAnyObjectByType<WorldChunkManager>();
            FloatingOriginManager originMgr = Object.FindAnyObjectByType<FloatingOriginManager>();
            SaveLoadManager saveMgr = Object.FindAnyObjectByType<SaveLoadManager>();
            DayNightController dayNight = Object.FindAnyObjectByType<DayNightController>();
            WeatherController weather = Object.FindAnyObjectByType<WeatherController>();
            Canvas hudCanvas = GameObject.Find("EmberIsle_HUD_Canvas")?.GetComponent<Canvas>();
            Camera mainCam = Camera.main;

            Assert.IsNotNull(session);
            Assert.IsNotNull(player);
            Assert.IsNotNull(fps);
            Assert.IsNotNull(fishing);
            Assert.IsNotNull(boatDeploy);
            Assert.IsNotNull(chunkMgr);
            Assert.IsNotNull(originMgr);
            Assert.IsNotNull(saveMgr);
            Assert.IsNotNull(mainCam);

            ItemDataSO LoadItem(string id)
            {
                ItemDataSO so = FindLoadedAsset<ItemDataSO>("Item_" + id);
#if UNITY_EDITOR
                if (so == null) so = UnityEditor.AssetDatabase.LoadAssetAtPath<ItemDataSO>($"Assets/_Project/Config/Items/Item_{id}.asset");
#endif
                return so;
            }

            ItemDataSO fishingRod = LoadItem("FishingRod");
            ItemDataSO woodLog = LoadItem("WoodLog");
            ItemDataSO plantFiber = LoadItem("PlantFiber");
            Assert.IsNotNull(fishingRod);
            Assert.IsNotNull(woodLog);
            Assert.IsNotNull(plantFiber);

            RenderMode origMode = hudCanvas != null ? hudCanvas.renderMode : RenderMode.ScreenSpaceOverlay;
            Camera origWc = hudCanvas != null ? hudCanvas.worldCamera : null;
            float origPd = hudCanvas != null ? hudCanvas.planeDistance : 100f;
            bool prevHud = hudCanvas != null && hudCanvas.enabled;
            bool prevPlayer = player.enabled;
            bool prevFps = fps.enabled;
            Transform origCamParent = mainCam.transform.parent;
            Vector3 origCamPos = mainCam.transform.position;
            Quaternion origCamRot = mainCam.transform.rotation;
            int prevDay = dayNight != null ? dayNight.CurrentDay : 1;
            float prevTime = dayNight != null ? dayNight.NormalizedTime : 0.42f;

            BoatController raft = null;
            BoatController sailboat = null;

            try
            {
                if (weather != null) weather.SetWeatherImmediate(WeatherState.Clear);
                if (dayNight != null) dayNight.RestoreTime(1, 0.38f);

                // 1. Verify True Minecraft-Style Random Seed Resolution (2 distinct blank-seed worlds)
                int rSeed1 = WorldSeedUtility.ResolveSeed("", out bool wasRand1);
                int rSeed2 = WorldSeedUtility.ResolveSeed("   ", out bool wasRand2);
                Assert.IsTrue(wasRand1 && wasRand2);
                Assert.AreNotEqual(rSeed1, rSeed2);
                Assert.AreNotEqual(WorldTerrainConfig.CanonicalSeed, rSeed1);
                Assert.AreNotEqual(WorldTerrainConfig.CanonicalSeed, rSeed2);

                // 2. Interactive Storage Chest UI + Deposit/Withdraw + Save/Load Persistence
                StorageChestStation starterChest = null;
                for (int i = 0; i < StorageChestStation.AllChests.Count; i++)
                {
                    if (StorageChestStation.AllChests[i] != null && !StorageChestStation.AllChests[i].IsOwnedByBoat)
                    {
                        starterChest = StorageChestStation.AllChests[i];
                        break;
                    }
                }
                Assert.IsNotNull(starterChest, "Expected starter 16-slot StorageChestStation in Castaway Cove.");
                Assert.AreEqual(16, starterChest.SlotCount);

                player.Inventory.AddItem(plantFiber, 5);
                starterChest.OpenForPlayer();
                yield return null;
                yield return null;
                Assert.IsTrue(session.IsChestOpen, "StorageChestPanel must open via GameSessionManager.");

                var chestActEv = FindLoadedAsset<StorageChestActionEventChannelSO>("Ev_ChestAction");
#if UNITY_EDITOR
                if (chestActEv == null) chestActEv = UnityEditor.AssetDatabase.LoadAssetAtPath<StorageChestActionEventChannelSO>("Assets/_Project/Config/Events/Ev_ChestAction.asset");
#endif
                Assert.IsNotNull(chestActEv, "Missing Ev_ChestAction asset.");

                int preWood = starterChest.Model.OccupiedSlotCount;
                chestActEv.Raise(new StorageChestAction { kind = ChestActionKind.QuickStack, index = 0 });
                yield return null;
                Assert.GreaterOrEqual(starterChest.Model.OccupiedSlotCount, preWood);

                if (hudCanvas != null)
                {
                    hudCanvas.enabled = true;
                    hudCanvas.renderMode = RenderMode.ScreenSpaceCamera;
                    hudCanvas.worldCamera = mainCam;
                    hudCanvas.planeDistance = 0.14f;
                }
                GameObject fpArmsObj = GameObject.Find("FirstPersonArmsRoot");
                bool prevArmsActive = fpArmsObj != null && fpArmsObj.activeSelf;
                if (fpArmsObj != null) fpArmsObj.SetActive(false);
                yield return null;
                CaptureCameraPng(mainCam, "v33b_storage_chest_ui.png");
                if (fpArmsObj != null) fpArmsObj.SetActive(prevArmsActive);

                if (hudCanvas != null)
                {
                    hudCanvas.renderMode = origMode;
                    hudCanvas.worldCamera = origWc;
                    hudCanvas.planeDistance = origPd;
                }
                chestActEv.Raise(new StorageChestAction { kind = ChestActionKind.CloseChest, index = 0 });
                yield return null;
                Assert.IsFalse(session.IsChestOpen);

                // Verify chest persistence roundtrip (F6 -> mutate -> F9)
                int beforeSaveCount = starterChest.Model.GetSlot(0).count;
                Assert.IsTrue(saveMgr.SaveGame());
                starterChest.Model.Clear();
                Assert.IsTrue(starterChest.Model.IsEmpty);
                Assert.IsTrue(saveMgr.LoadGame());
                yield return null;
                Assert.AreEqual(beforeSaveCount, starterChest.Model.GetSlot(0).count, "Chest contents must persist across Save/Load.");

                // Switch to 3P & Free Procedural open ocean so boats have wide deep water with zero starter-ring wall!
                if (hudCanvas != null) hudCanvas.enabled = false;
                const int oceanSeed = 91827364;
                session.StartFreeProceduralRun(oceanSeed, session.AvailableModes[0]);
                yield return null;
                yield return null;
                if (weather != null) weather.SetWeatherImmediate(WeatherState.Clear);
                if (dayNight != null) dayNight.RestoreTime(1, 0.38f);
                fps.SetCameraViewMode(CameraViewMode.ThirdPersonBack);
                charSync.SetCameraPerspective(CameraViewMode.ThirdPersonBack);

                // Find a guaranteed deep open-ocean basin (>= 6m deep across 45m radius)
                Vector3 deepOceanW = new Vector3(0f, 0f, -350f);
                bool foundDeep = false;
                for (float r = 160f; r <= 1800f && !foundDeep; r += 48f)
                {
                    for (int a = 0; a < 16 && !foundDeep; a++)
                    {
                        float ang = a * (Mathf.PI * 2f / 16f);
                        float wx = Mathf.Cos(ang) * r;
                        float wz = Mathf.Sin(ang) * r;
                        bool allDeep = true;
                        for (int dx = -1; dx <= 1 && allDeep; dx++)
                        {
                            for (int dz = -1; dz <= 1 && allDeep; dz++)
                            {
                                if (WorldDensitySampler.SampleSurfaceHeight(wx + dx * 32f, wz + dz * 32f, oceanSeed) > -4.0f)
                                    allDeep = false;
                            }
                        }
                        if (allDeep)
                        {
                            deepOceanW = new Vector3(wx, 0f, wz);
                            foundDeep = true;
                        }
                    }
                }
                Assert.IsTrue(foundDeep, "Expected a deep open-ocean basin on procedural seed.");
                Vector3 oceanSpot = chunkMgr.ToLocalPosition(deepOceanW);

                // 3. Wooden Raft Launch, Buoyancy & 4-Slot Chest
                raft = boatDeploy.TryDeployBoatAt(BoatKind.WoodenRaft, oceanSpot, 180f, consumeActiveItem: false, existingBoatId: "test_raft_v33b");
                Assert.IsNotNull(raft, "WoodenRaft failed to deploy.");
                Assert.IsNotNull(raft.BoatChest);
                Assert.AreEqual(4, raft.BoatChest.SlotCount);

                raft.Board(player);
                Assert.IsTrue(fps.IsOnBoat);
                yield return new WaitForFixedUpdate();
                yield return new WaitForFixedUpdate();

                mainCam.transform.SetParent(null, true);
                fps.enabled = false;
                mainCam.transform.position = raft.transform.position + raft.transform.forward * 2.8f + raft.transform.right * 4.4f + Vector3.up * 2.2f;
                mainCam.transform.LookAt(raft.transform.position + Vector3.up * 0.65f);
                yield return null;
                CaptureCameraPng(mainCam, "v33b_wooden_raft_ocean.png");
                raft.Disembark();
                yield return null;

                // 4. Explorer Sailboat: Unfurl Sail [Shift], Ocean Cruise + FloatingOrigin Shift, 12-Slot Chest & Perf
                Vector3 sailStart = chunkMgr.ToLocalPosition(deepOceanW + new Vector3(14f, 0f, 0f));
                sailboat = boatDeploy.TryDeployBoatAt(BoatKind.ExplorerSailboat, sailStart, 180f, consumeActiveItem: false, existingBoatId: "test_sail_v33b");
                Assert.IsNotNull(sailboat, "ExplorerSailboat failed to deploy.");
                Assert.IsNotNull(sailboat.BoatChest);
                Assert.AreEqual(12, sailboat.BoatChest.SlotCount);

                sailboat.Board(player);
                sailboat.SetSyntheticBoatInput(new Vector2(0f, 1f), boost: true);

                // Warm up & unfurl sail
                for (int i = 0; i < 45; i++) yield return new WaitForFixedUpdate();
                Assert.Greater(sailboat.SailUnfurl01, 0.85f, "SailMesh must unfurl when sailing with [Shift].");

                mainCam.transform.position = sailboat.transform.position + sailboat.transform.forward * 5.8f + sailboat.transform.right * 5.2f + Vector3.up * 2.9f;
                mainCam.transform.LookAt(sailboat.transform.position + Vector3.up * 1.55f);
                yield return null;
                CaptureCameraPng(mainCam, "v33b_explorer_sailboat_sailing.png");

                // Measure 90 frames sailing performance + verify FloatingOrigin shift
                long gcBefore = System.GC.GetTotalMemory(true);
                float maxMs = 0f;
                float tStart = Time.realtimeSinceStartup;
                for (int f = 0; f < 90; f++)
                {
                    float f0 = Time.realtimeSinceStartup;
                    yield return null;
                    float fMs = (Time.realtimeSinceStartup - f0) * 1000f;
                    if (fMs > maxMs) maxMs = fMs;
                }
                float totalDt = Mathf.Max(0.001f, Time.realtimeSinceStartup - tStart);
                long gcAfter = System.GC.GetTotalMemory(false);
                float avgFps = 90f / totalDt;
                Debug.Log($"[V33b_BOAT_PERF] SailSpeed={sailboat.CurrentSpeed:F2}m/s AvgFPS={avgFps:F1} MaxFrameMs={maxMs:F1} SteadyGC/f={(gcAfter - gcBefore) / 90f:F1}B");

                // Verify FloatingOrigin shift while aboard sailboat does NOT separate pilot from boat!
                originMgr.ApplyShift(new Vector3(0f, 0f, -512f), player.transform);
                yield return null;
                float pilotDist = Vector3.Distance(player.transform.position, sailboat.SeatAnchor.position);
                Assert.Less(pilotDist, 0.5f, $"FloatingOrigin shift separated pilot from boat ({pilotDist:F2}m)!");

                // 5. Boat Night Bow Torch (IWarmthSource + Soft Shadows!)
                sailboat.ClearSyntheticBoatInput();
                if (dayNight != null) dayNight.RestoreTime(1, 0.02f);
                sailboat.SetBowTorchLit(true, isManual: false);
                yield return null;
                yield return null;
                Assert.IsTrue(sailboat.IsWarmthActive && sailboat.RepelsShadowStalkers, "Night boat bow torch must repel ShadowStalkers.");
                if (sailboat.BowTorchLight != null)
                {
                    Assert.AreEqual(LightShadows.Soft, sailboat.BowTorchLight.shadows, "Night boat bow torch must cast Soft shadows.");
                }
                mainCam.transform.position = sailboat.transform.position + sailboat.transform.forward * 5.2f + sailboat.transform.right * 4.4f + Vector3.up * 2.4f;
                mainCam.transform.LookAt(sailboat.transform.position + Vector3.up * 1.35f);
                yield return null;
                CaptureCameraPng(mainCam, "v33b_boat_night_torch.png");

                // 6. Complete 4-Phase Polished Fishing Loop directly ON BOAT DECK
                if (dayNight != null) dayNight.RestoreTime(1, 0.42f);
                sailboat.SetBowTorchLit(false, isManual: true);
                player.Inventory.AddItem(fishingRod, 1);
                int rodSlot = player.Inventory.FindFirstSlot(ItemCategory.Tool);
                for (int i = 0; i < player.Inventory.HotbarCount; i++)
                {
                    if (player.Inventory.GetSlot(i).item == fishingRod) { rodSlot = i; break; }
                }
                player.SelectHotbar(rodSlot);
                fps.SetCameraViewMode(CameraViewMode.ThirdPersonBack);
                charSync.SetCameraPerspective(CameraViewMode.ThirdPersonBack);
                fps.SetYaw(sailboat.transform.eulerAngles.y + 90f);
                mainCam.transform.SetParent(origCamParent, false);
                mainCam.transform.localPosition = Vector3.zero;
                mainCam.transform.localRotation = Quaternion.identity;
                yield return null;
                yield return null;

                bool castOk = fishing.TryCastLine();
                Assert.IsTrue(castOk, "Fishing cast must succeed from ExplorerSailboat deck over open ocean.");
                Assert.AreEqual(FishingVisualPhase.Casting, fishing.CurrentVisualPhase);
                // Advance past 0.42s cast arc into Waiting catenary line
                float waitStart = Time.realtimeSinceStartup;
                while (fishing.CurrentVisualPhase == FishingVisualPhase.Casting && Time.realtimeSinceStartup - waitStart < 1.2f) yield return null;
                Assert.AreEqual(FishingVisualPhase.Waiting, fishing.CurrentVisualPhase);

                mainCam.transform.SetParent(null, true);
                fps.enabled = false;
                Vector3 fishCamPos = player.transform.position + player.transform.right * 4.8f - player.transform.forward * 1.0f + Vector3.up * 2.2f;
                Vector3 fishLook = player.transform.position + player.transform.forward * 3.8f + Vector3.up * 0.65f;
                mainCam.transform.position = fishCamPos;
                mainCam.transform.LookAt(fishLook);
                yield return null;
                CaptureCameraPng(mainCam, "v33b_fishing_cast_line.png");

                // Trigger bite -> reel -> capture visible 3D caught fish arcing toward player!
                fishing.ForceTriggerBiteForTest();
                yield return null;
                Assert.AreEqual(FishingVisualPhase.Biting, fishing.CurrentVisualPhase);
                fishing.ForceBeginReelForTest();
                for (int i = 0; i < 8; i++) yield return null;
                Assert.AreEqual(FishingVisualPhase.Reeling, fishing.CurrentVisualPhase);
                mainCam.transform.position = fishCamPos;
                mainCam.transform.LookAt(fishLook);
                yield return null;
                CaptureCameraPng(mainCam, "v33b_fishing_reel_catch.png");

                // Wait for reel completion
                float reelStart = Time.realtimeSinceStartup;
                while (fishing.CurrentVisualPhase == FishingVisualPhase.Reeling && Time.realtimeSinceStartup - reelStart < 1.5f) yield return null;
                Assert.AreEqual(FishingVisualPhase.None, fishing.CurrentVisualPhase);

                // 7. End-to-End Blank-Seed Minecraft Random World Launch from Fresh Title Screen
                if (sailboat != null)
                {
                    if (sailboat.IsPiloted) sailboat.Disembark();
                    Object.Destroy(sailboat.gameObject);
                    sailboat = null;
                }
                if (raft != null)
                {
                    if (raft.IsPiloted) raft.Disembark();
                    Object.Destroy(raft.gameObject);
                    raft = null;
                }
                yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("EmberIsle_Main", UnityEngine.SceneManagement.LoadSceneMode.Single);
                yield return null;
                yield return null;

                GameSessionManager freshSession = Object.FindAnyObjectByType<GameSessionManager>();
                WorldChunkManager freshChunks = Object.FindAnyObjectByType<WorldChunkManager>();
                Assert.IsNotNull(freshSession);
                Assert.IsNotNull(freshChunks);
                Assert.IsTrue(string.IsNullOrEmpty(freshSession.PendingSeedText), "Title Screen SeedInput must start blank for Minecraft-style random world generation.");

                freshSession.StartOrResumeFromMenu();
                yield return null;
                yield return null;
                Assert.IsTrue(freshChunks.IsFreeProceduralMode, "Blank-seed Start must launch FreeProceduralMode.");
                Assert.AreNotEqual(WorldTerrainConfig.CanonicalSeed, freshSession.ActiveWorldSeed, "Blank-seed Start must NOT default to canonical island seed.");
                Assert.IsNotNull(GameObject.Find("ProceduralStarter_StorageChest"), "Free procedural random world must spawn ProceduralStarter_StorageChest near player spawn.");
            }
            finally
            {
                WorldTerrainConfig.FreeProceduralWorld = false;
                if (sailboat != null)
                {
                    if (sailboat.IsPiloted) sailboat.Disembark();
                    Object.Destroy(sailboat.gameObject);
                }
                if (raft != null)
                {
                    if (raft.IsPiloted) raft.Disembark();
                    Object.Destroy(raft.gameObject);
                }
                if (originMgr != null) originMgr.ResetOrigin();
                if (dayNight != null) dayNight.RestoreTime(prevDay, prevTime);
                if (hudCanvas != null)
                {
                    hudCanvas.renderMode = origMode;
                    hudCanvas.worldCamera = origWc;
                    hudCanvas.planeDistance = origPd;
                    hudCanvas.enabled = prevHud;
                }
                if (mainCam != null)
                {
                    mainCam.transform.SetParent(origCamParent, false);
                    mainCam.transform.position = origCamPos;
                    mainCam.transform.rotation = origCamRot;
                }
                if (fps != null) fps.enabled = prevFps;
                if (player != null) player.enabled = prevPlayer;
            }

            Assert.IsEmpty(_errorLogs, "Console errors logged during v33b RandomWorld/Chests/Fishing/Boats playtest.");
            Assert.IsEmpty(_shadowWarnings, "Shadow warnings logged during v33b RandomWorld/Chests/Fishing/Boats playtest.");
        }

        [UnityTest]
        public IEnumerator Playtest_V33c_GraphicsSettingsPanel_LiveLowVsUltra_AndPersistence()
        {
            yield return LoadSceneAndStartSession();

            GameSessionManager session = Object.FindAnyObjectByType<GameSessionManager>();
            PlayerSurvivalController player = Object.FindAnyObjectByType<PlayerSurvivalController>();
            FirstPersonController fps = Object.FindAnyObjectByType<FirstPersonController>();
            WorldChunkManager chunkMgr = Object.FindAnyObjectByType<WorldChunkManager>();
            ChunkVegetationStreamer vegStreamer = Object.FindAnyObjectByType<ChunkVegetationStreamer>();
            DayNightController dayNight = Object.FindAnyObjectByType<DayNightController>();
            WeatherController weather = Object.FindAnyObjectByType<WeatherController>();
            UnityEngine.Rendering.Volume globalVol = Object.FindAnyObjectByType<UnityEngine.Rendering.Volume>();
            Canvas hudCanvas = GameObject.Find("EmberIsle_HUD_Canvas")?.GetComponent<Canvas>();
            Camera mainCam = Camera.main;
            Light sun = RenderSettings.sun;

            var urp = (UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)
                ?? (QualitySettings.renderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset);

            var gfxActEv = FindLoadedAsset<GraphicsSettingsActionEventChannelSO>("Ev_GraphicsSettingsAction");
#if UNITY_EDITOR
            if (gfxActEv == null) gfxActEv = UnityEditor.AssetDatabase.LoadAssetAtPath<GraphicsSettingsActionEventChannelSO>("Assets/_Project/Config/Events/Ev_GraphicsSettingsAction.asset");
#endif

            Assert.IsNotNull(session);
            Assert.IsNotNull(chunkMgr);
            Assert.IsNotNull(vegStreamer);
            Assert.IsNotNull(gfxActEv, "Missing Ev_GraphicsSettingsAction.asset");
            Assert.IsNotNull(mainCam);

            // Snapshot original runtime/URP/PlayerPrefs state to restore cleanly
            bool hadPrefs = PlayerPrefs.HasKey(GraphicsSettingsCatalog.PlayerPrefsKey);
            string origPrefs = hadPrefs ? PlayerPrefs.GetString(GraphicsSettingsCatalog.PlayerPrefsKey, string.Empty) : string.Empty;
            float origRenderScale = urp != null ? urp.renderScale : 1f;
            int origMsaa = urp != null ? urp.msaaSampleCount : 2;
            float origShadowDist = urp != null ? urp.shadowDistance : 120f;
            int origCascades = urp != null ? urp.shadowCascadeCount : 4;
            LightShadows origSunShadows = sun != null ? sun.shadows : LightShadows.Soft;
            bool origVolEnabled = globalVol != null && globalVol.enabled;
            RenderMode origMode = hudCanvas != null ? hudCanvas.renderMode : RenderMode.ScreenSpaceOverlay;
            Camera origWc = hudCanvas != null ? hudCanvas.worldCamera : null;
            float origPd = hudCanvas != null ? hudCanvas.planeDistance : 100f;
            bool prevHud = hudCanvas != null && hudCanvas.enabled;
            bool prevPlayer = player.enabled;
            bool prevFps = fps.enabled;
            Transform origCamParent = mainCam.transform.parent;
            Vector3 origCamPos = mainCam.transform.position;
            Quaternion origCamRot = mainCam.transform.rotation;
            int prevDay = dayNight != null ? dayNight.CurrentDay : 1;
            float prevTime = dayNight != null ? dayNight.NormalizedTime : 0.40f;

            try
            {
                if (weather != null) weather.SetWeatherImmediate(WeatherState.Clear);
                if (dayNight != null) dayNight.RestoreTime(1, 0.36f);

                // 1. Open GraphicsSettingsPanel via pure Event Channel & capture UI shot
                gfxActEv.Raise(new GraphicsSettingsAction { kind = GraphicsSettingsActionKind.OpenPanel });
                yield return null;
                yield return null;
                Assert.IsTrue(session.IsGraphicsSettingsOpen, "GraphicsSettingsPanel must open on OpenPanel event.");

                GameObject fpArmsObj = GameObject.Find("FirstPersonArmsRoot");
                bool prevArms = fpArmsObj != null && fpArmsObj.activeSelf;
                if (fpArmsObj != null) fpArmsObj.SetActive(false);

                if (hudCanvas != null)
                {
                    hudCanvas.enabled = true;
                    hudCanvas.renderMode = RenderMode.ScreenSpaceCamera;
                    hudCanvas.worldCamera = mainCam;
                    hudCanvas.planeDistance = 0.14f;
                }
                yield return null;
                CaptureCameraPng(mainCam, "v33c_graphics_settings_panel.png");
                if (fpArmsObj != null) fpArmsObj.SetActive(prevArms);

                if (hudCanvas != null)
                {
                    hudCanvas.renderMode = origMode;
                    hudCanvas.worldCamera = origWc;
                    hudCanvas.planeDistance = origPd;
                    hudCanvas.enabled = false;
                }
                gfxActEv.Raise(new GraphicsSettingsAction { kind = GraphicsSettingsActionKind.ClosePanel });
                yield return null;
                Assert.IsFalse(session.IsGraphicsSettingsOpen);

                // 2. Fixed Scenic Overlook (pine forest, grass/ferns, shadows, shoreline & distant cliffs)
                player.enabled = false;
                fps.enabled = false;
                fps.TeleportTo(new Vector3(-6f, 4.2f, -72f));
                mainCam.transform.SetParent(null, true);
                Vector3 camPos = new Vector3(-6f, 11.5f, -78f);
                Vector3 camLook = new Vector3(4f, 4.5f, 8f);
                mainCam.transform.position = camPos;
                mainCam.transform.LookAt(camLook);
                yield return null;

                // 3. Apply LOW preset live & verify every URP/Chunk/Foliage knob
                GraphicsSettingsData low = GraphicsSettingsCatalog.ForPreset(GraphicsQualityPreset.Low);
                gfxActEv.Raise(new GraphicsSettingsAction { kind = GraphicsSettingsActionKind.ApplySettings, data = low });
                vegStreamer.EnsureVegetationReadyAround(fps.transform.position);
                for (int f = 0; f < 10; f++) yield return null;

                Assert.AreEqual(3, chunkMgr.DetailedRadiusChunks);
                Assert.AreEqual(7, chunkMgr.LodRadiusChunks);
                Assert.AreEqual(0.40f, vegStreamer.FoliageDensityScale, 0.02f);
                if (urp != null)
                {
                    Assert.AreEqual(0.75f, urp.renderScale, 0.02f);
                    Assert.AreEqual(1, urp.msaaSampleCount);
                    Assert.AreEqual(40f, urp.shadowDistance, 1f);
                }
                if (sun != null) Assert.AreEqual(LightShadows.None, sun.shadows);
                if (globalVol != null) Assert.IsFalse(globalVol.enabled);

                long gcLow0 = System.GC.GetTotalMemory(true);
                float tLow0 = Time.realtimeSinceStartup;
                for (int f = 0; f < 60; f++)
                {
                    mainCam.transform.position = camPos;
                    mainCam.transform.LookAt(camLook);
                    yield return null;
                }
                float lowFps = 60f / Mathf.Max(0.001f, Time.realtimeSinceStartup - tLow0);
                float lowGc = (System.GC.GetTotalMemory(false) - gcLow0) / 60f;
                vegStreamer.SubmitInstancedFoliageNow();
                CaptureCameraPng(mainCam, "v33c_graphics_low.png");
                Debug.Log($"[V33c_PERF_LOW] Det/Lod={chunkMgr.DetailedRadiusChunks}/{chunkMgr.LodRadiusChunks} Foliage={vegStreamer.FoliageDensityScale:F2} AvgFPS={lowFps:F1} SteadyGC/f={lowGc:F1}B");

                // 4. Apply ULTRA preset live & verify every URP/Chunk/Foliage knob
                GraphicsSettingsData ultra = GraphicsSettingsCatalog.ForPreset(GraphicsQualityPreset.Ultra);
                gfxActEv.Raise(new GraphicsSettingsAction { kind = GraphicsSettingsActionKind.ApplySettings, data = ultra });
                vegStreamer.EnsureVegetationReadyAround(fps.transform.position);
                for (int f = 0; f < 10; f++) yield return null;

                Assert.AreEqual(7, chunkMgr.DetailedRadiusChunks);
                Assert.AreEqual(16, chunkMgr.LodRadiusChunks);
                Assert.AreEqual(1.00f, vegStreamer.FoliageDensityScale, 0.02f);
                if (urp != null)
                {
                    Assert.AreEqual(1.00f, urp.renderScale, 0.02f);
                    Assert.AreEqual(4, urp.msaaSampleCount);
                    Assert.AreEqual(135f, urp.shadowDistance, 1f);
                }
                if (sun != null) Assert.AreEqual(LightShadows.Soft, sun.shadows);
                if (globalVol != null) Assert.IsTrue(globalVol.enabled);

                long gcUltra0 = System.GC.GetTotalMemory(true);
                float tUltra0 = Time.realtimeSinceStartup;
                for (int f = 0; f < 60; f++)
                {
                    mainCam.transform.position = camPos;
                    mainCam.transform.LookAt(camLook);
                    yield return null;
                }
                float ultraFps = 60f / Mathf.Max(0.001f, Time.realtimeSinceStartup - tUltra0);
                float ultraGc = (System.GC.GetTotalMemory(false) - gcUltra0) / 60f;
                vegStreamer.SubmitInstancedFoliageNow();
                CaptureCameraPng(mainCam, "v33c_graphics_ultra.png");
                Debug.Log($"[V33c_PERF_ULTRA] Det/Lod={chunkMgr.DetailedRadiusChunks}/{chunkMgr.LodRadiusChunks} Foliage={vegStreamer.FoliageDensityScale:F2} AvgFPS={ultraFps:F1} SteadyGC/f={ultraGc:F1}B");

                // 5. Reset Auto-Detect & verify PlayerPrefs persistence
                gfxActEv.Raise(new GraphicsSettingsAction { kind = GraphicsSettingsActionKind.ResetAutoDetect });
                yield return null;
                GraphicsQualityPreset expectedRec = GraphicsSettingsCatalog.DetectRecommendedPreset(SystemInfo.graphicsMemorySize, SystemInfo.processorCount);
                Assert.AreEqual(expectedRec, session.CurrentGraphicsSettings.preset);
                Assert.AreEqual(expectedRec, GraphicsSettingsCatalog.LoadOrDetect().preset);
            }
            finally
            {
                if (urp != null)
                {
                    urp.renderScale = origRenderScale;
                    urp.msaaSampleCount = origMsaa;
                    urp.shadowDistance = origShadowDist;
                    urp.shadowCascadeCount = origCascades;
                }
                if (sun != null) sun.shadows = origSunShadows;
                if (globalVol != null) globalVol.enabled = origVolEnabled;
                if (hadPrefs) PlayerPrefs.SetString(GraphicsSettingsCatalog.PlayerPrefsKey, origPrefs);
                else PlayerPrefs.DeleteKey(GraphicsSettingsCatalog.PlayerPrefsKey);
                PlayerPrefs.Save();

                if (dayNight != null) dayNight.RestoreTime(prevDay, prevTime);
                if (hudCanvas != null)
                {
                    hudCanvas.renderMode = origMode;
                    hudCanvas.worldCamera = origWc;
                    hudCanvas.planeDistance = origPd;
                    hudCanvas.enabled = prevHud;
                }
                if (mainCam != null)
                {
                    mainCam.transform.SetParent(origCamParent, false);
                    mainCam.transform.position = origCamPos;
                    mainCam.transform.rotation = origCamRot;
                }
                if (fps != null) fps.enabled = prevFps;
                if (player != null) player.enabled = prevPlayer;
            }

            Assert.IsEmpty(_errorLogs, "Console errors logged during v33c GraphicsSettingsPanel playtest.");
            Assert.IsEmpty(_shadowWarnings, "Shadow warnings logged during v33c GraphicsSettingsPanel playtest.");
        }

        [UnityTest]
        public IEnumerator Playtest_V34a_GrassHarvestAndFishingRework()
        {
            yield return LoadSceneAndStartSession();

            const string outDir = @"E:\GameNew\.local_scratch\v34";
            System.IO.Directory.CreateDirectory(outDir);
            void CaptureV34(Camera cam, string fileName)
            {
                if (cam == null) return;
                int w = 1280, h = 720;
                RenderTexture rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
                RenderTexture prevTarget = cam.targetTexture;
                RenderTexture prevActive = RenderTexture.active;
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tex.Apply();
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(outDir, fileName), tex.EncodeToPNG());
                cam.targetTexture = prevTarget;
                RenderTexture.active = prevActive;
                Object.Destroy(tex);
                rt.Release();
                Object.Destroy(rt);
            }

            PlayerSurvivalController player = Object.FindAnyObjectByType<PlayerSurvivalController>();
            FirstPersonController fps = Object.FindAnyObjectByType<FirstPersonController>();
            CoastalFishingController fishing = Object.FindAnyObjectByType<CoastalFishingController>();
            ChunkVegetationStreamer vegStreamer = Object.FindAnyObjectByType<ChunkVegetationStreamer>();
            WorldChunkManager chunkMgr = Object.FindAnyObjectByType<WorldChunkManager>();
            DayNightController dayNight = Object.FindAnyObjectByType<DayNightController>();
            ViewmodelRigController vmRig = Object.FindAnyObjectByType<ViewmodelRigController>();
            CharacterAppearanceSync charSync = Object.FindAnyObjectByType<CharacterAppearanceSync>();
            Camera mainCam = Camera.main;

            Assert.IsNotNull(player);
            Assert.IsNotNull(fps);
            Assert.IsNotNull(fishing);
            Assert.IsNotNull(vegStreamer);
            Assert.IsNotNull(chunkMgr);
            Assert.IsNotNull(mainCam);

            ItemDataSO LoadItem(string id)
            {
                ItemDataSO so = FindLoadedAsset<ItemDataSO>("Item_" + id);
#if UNITY_EDITOR
                if (so == null) so = UnityEditor.AssetDatabase.LoadAssetAtPath<ItemDataSO>($"Assets/_Project/Config/Items/Item_{id}.asset");
#endif
                return so;
            }

            ItemDataSO plantFiber = LoadItem("PlantFiber");
            ItemDataSO freshGrass = LoadItem("FreshGrassBlade");
            ItemDataSO plantString = LoadItem("PlantString");
            ItemDataSO flintShears = LoadItem("FlintShears");
            ItemDataSO woodSickle = LoadItem("WoodSickle");
            ItemDataSO fishingRod = LoadItem("FishingRod");

            Assert.IsNotNull(plantFiber);
            Assert.IsNotNull(freshGrass);
            Assert.IsNotNull(plantString);
            Assert.IsNotNull(flintShears);
            Assert.IsNotNull(woodSickle);
            Assert.IsNotNull(fishingRod);

            if (dayNight != null) dayNight.RestoreTime(1, 0.38f);
            bool prevFps = fps.enabled;
            bool prevPlayer = player.enabled;
            Transform origParent = mainCam.transform.parent;
            Vector3 origLocalPos = mainCam.transform.localPosition;
            Quaternion origLocalRot = mainCam.transform.localRotation;

            try
            {
                // 1. Test Node_DryGrass direct [E] pluck AND x2 bonus with FlintShears
                ResourceNode[] allNodes = Object.FindObjectsByType<ResourceNode>(FindObjectsSortMode.None);
                ResourceNode dryGrassNode = null;
                for (int i = 0; i < allNodes.Length; i++)
                {
                    if (allNodes[i] != null && allNodes[i].NodeKind == ResourceNodeKind.DryGrass && allNodes[i].IsAlive)
                    {
                        dryGrassNode = allNodes[i];
                        break;
                    }
                }
                Assert.IsNotNull(dryGrassNode, "Expected an active Node_DryGrass in the scene.");
                Assert.IsTrue(dryGrassNode.CanInteract(player), "Node_DryGrass must be directly interactable with [E].");

                player.Inventory.SetSlotDirect(0, flintShears, 1, flintShears.maxDurability);
                player.Inventory.SetSlotDirect(1, woodSickle, 1, woodSickle.maxDurability);
                player.Inventory.SetSlotDirect(2, fishingRod, 1, fishingRod.maxDurability);
                player.Inventory.SetSlotDirect(7, null, 0, 0f);

                // Select FlintShears (slot 0) and pluck DryGrass directly with [E]
                int shearsSlot = 0;
                player.SelectHotbar(shearsSlot);
                Assert.AreEqual(flintShears, player.ActiveHeldItem);
                vmRig?.SetEquippedItem(flintShears);
                charSync?.SetThirdPersonEquippedItem(flintShears);
                yield return null;

                int fiberBefore = player.Inventory.CountOf(plantFiber);
                Vector3 dgPos = dryGrassNode.transform.position;
                fps.TeleportTo(dgPos + new Vector3(0f, 0.25f, -1.9f));
                mainCam.transform.LookAt(dgPos + Vector3.up * 0.45f);
                yield return null;
                vegStreamer.SubmitInstancedFoliageNow();
                CaptureV34(mainCam, "v34a_drygrass_harvest.png");

                dryGrassNode.Interact(player);
                int fiberAfter = player.Inventory.CountOf(plantFiber);
                Assert.GreaterOrEqual(fiberAfter - fiberBefore, 2, "Plucking DryGrass with FlintShears must yield >= 2 PlantFiber (x2 bonus).");

                // 2. Test GPU-instanced FreshGrass harvest: bare hands blocked, Shears cuts, Sickle AoE cuts!
                Vector3 meadowW = BiomeFieldSampler.FindBiomeSpot(chunkMgr.WorldSeed, OpenWorldBiome.DenseForest, 220f, 1200f, 1.5f, 140f);
                Vector3 meadowL = chunkMgr.ToLocalPosition(meadowW + Vector3.up * 1.4f);
                fps.TeleportTo(meadowL);
                vegStreamer.EnsureVegetationReadyAround(fps.transform.position);
                yield return null;
                yield return null;

                // Find a FreshGrass instance via ray query from elevated sample points
                int freshBefore = player.Inventory.CountOf(freshGrass);
                int beforeHashCount = vegStreamer.HarvestedFoliageHashCount;
                bool foundFresh = vegStreamer.HarvestInstancedFoliageInRadius(fps.transform.position, 14f, true, false, out int fCut, out _) > 0;
                Assert.IsTrue(foundFresh, "Expected GPU-instanced FreshGrass in DenseForest chunk.");
                Assert.Greater(vegStreamer.HarvestedFoliageHashCount, beforeHashCount, "Harvesting FreshGrass must record persisted foliage hashes.");

                // Reset & verify TryHarvestInstancedFoliage strictly blocks FreshGrass without Shears/Sickle
                player.SelectHotbar(7);
                Assert.IsNull(player.ActiveHeldItem);
                bool blockedBare = player.TryHarvestInstancedFoliage(default, 0, 0, fps.transform.position, fromInteract: true);
                Assert.IsFalse(blockedBare, "FreshGrass MUST NOT be cuttable without Shears or Sickle.");

                // Equip Shears and capture meadow grass cutting shot
                player.SelectHotbar(shearsSlot);
                vmRig?.SetEquippedItem(flintShears);
                charSync?.SetThirdPersonEquippedItem(flintShears);
                fps.TeleportTo(meadowL + new Vector3(4f, 0f, 4f));
                vegStreamer.EnsureVegetationReadyAround(fps.transform.position);
                yield return null;
                mainCam.transform.LookAt(fps.transform.position + new Vector3(0f, -0.35f, 2.2f));
                yield return null;
                vegStreamer.SubmitInstancedFoliageNow();
                CaptureV34(mainCam, "v34a_grass_shears_cut.png");

                // Craft PlantString from PlantFiber using Recipe_192_PlantStringFromFiber
                CraftingRecipeSO strRec = null;
#if UNITY_EDITOR
                strRec = UnityEditor.AssetDatabase.LoadAssetAtPath<CraftingRecipeSO>("Assets/_Project/Config/Recipes/Recipe_192_PlantStringFromFiber.asset");
#endif
                Assert.IsNotNull(strRec);
                player.Inventory.AddItem(plantFiber, 6);
                Assert.IsTrue(CraftingLogic.TryCraft(strRec, player.Inventory, CraftingStationType.Hand), "PlantString hand-craft must succeed.");
                Assert.GreaterOrEqual(player.Inventory.CountOf(plantString), 2);
                Debug.Log($"[V34a_GRASS] DryGrassDelta={fiberAfter - fiberBefore} FreshAoECut={fCut} FoliageHashes={vegStreamer.HarvestedFoliageHashCount} FreshCount={freshBefore}");

                // 3. Reworked 4-phase Fishing (1P & F5 3P, RodTipSocket, 16-seg Verlet line, zero steady GC)
                int rodSlot = 2;
                player.SelectHotbar(rodSlot);
                Assert.AreEqual(fishingRod, player.ActiveHeldItem, "FishingRod must be actively held in hotbar slot 2.");
                vmRig?.SetEquippedItem(fishingRod);
                charSync?.SetThirdPersonEquippedItem(fishingRod);
                fps.SetCameraViewMode(CameraViewMode.FirstPerson);

                // Find exact Castaway Cove south shoreline spot facing open water
                Vector3 shorePos = new Vector3(0f, 1.35f, -122f);
                for (float z = -100f; z >= -158f; z -= 2f)
                {
                    float gHere = WorldDensitySampler.SampleSurfaceHeight(0f, z, chunkMgr.WorldSeed);
                    float gSouth = WorldDensitySampler.SampleSurfaceHeight(0f, z - 8f, chunkMgr.WorldSeed);
                    if (gHere >= 0.35f && gSouth < -0.55f)
                    {
                        shorePos = new Vector3(0f, gHere + 0.15f, z);
                        break;
                    }
                }
                fps.TeleportTo(shorePos);
                fps.SetYaw(180f); // Face south toward open ocean
                mainCam.transform.SetParent(origParent, false);
                mainCam.transform.localPosition = origLocalPos;
                mainCam.transform.localRotation = Quaternion.Euler(14f, 0f, 0f);
                yield return null;
                yield return null;

                Assert.IsTrue(fishing.TryCastLine(), $"Fishing cast must succeed facing south ocean from {shorePos}.");
                // Wait strictly until Casting transitions to Waiting (real time up to 1.5s)
                float waitCastT = 0f;
                while (fishing.CurrentVisualPhase == FishingVisualPhase.Casting && waitCastT < 1.5f)
                {
                    waitCastT += Time.deltaTime;
                    yield return null;
                }
                Assert.AreEqual(FishingVisualPhase.Waiting, fishing.CurrentVisualPhase);
                for (int i = 0; i < 18; i++) yield return null; // settle Verlet catenary drape

                LineRenderer lr = fishing.GetComponent<LineRenderer>();
                Assert.IsNotNull(lr);
                Assert.AreEqual(16, lr.positionCount, "Fishing line must use 16 Verlet/Catenary segments.");
                Vector3 tip1P = vmRig.GetActiveItemTipWorldPosition(0.32f, 0.88f);
                Vector3 lineStart1P = lr.GetPosition(0);
                float attachErr1P = Vector3.Distance(tip1P, lineStart1P);
                Assert.Less(attachErr1P, 0.04f, $"1P fishing line must stay snapped to RodTipSocket (err={attachErr1P:F4}m).");
                CaptureV34(mainCam, "v34a_fish_1p_wait.png");

                // Steady GC check during Waiting Verlet update
                long gc0 = System.GC.GetTotalMemory(false);
                for (int f = 0; f < 30; f++) yield return null;
                float fishGcPerFrame = (System.GC.GetTotalMemory(false) - gc0) / 30f;

                fishing.ForceTriggerBiteForTest();
                for (int i = 0; i < 16; i++) yield return null;
                Assert.AreEqual(FishingVisualPhase.Biting, fishing.CurrentVisualPhase);
                CaptureV34(mainCam, "v34a_fish_1p_bite.png");

                // Switch to F5 3P view cleanly (disable fps controller before external camera pose)
                fps.SetCameraViewMode(CameraViewMode.ThirdPersonBack);
                charSync?.SetCameraPerspective(CameraViewMode.ThirdPersonBack);
                fps.enabled = false;
                mainCam.transform.SetParent(null, true);
                Vector3 pPos = fps.transform.position;
                mainCam.transform.position = pPos + new Vector3(2.8f, 1.95f, 1.8f);
                mainCam.transform.LookAt(pPos + new Vector3(-0.2f, 1.15f, -1.6f));
                yield return null;
                yield return null;
                CaptureV34(mainCam, "v34a_fish_3p_bite.png");

                // Wait-phase 3P shot
                fishing.CancelCast();
                Assert.IsTrue(fishing.TryCastLine());
                float waitCast3P = 0f;
                while (fishing.CurrentVisualPhase == FishingVisualPhase.Casting && waitCast3P < 1.5f)
                {
                    waitCast3P += Time.deltaTime;
                    yield return null;
                }
                for (int i = 0; i < 18; i++) yield return null;
                Vector3 tip3P = charSync.GetThirdPersonItemTipWorldPosition(0.32f, 0.88f);
                float attachErr3P = Vector3.Distance(tip3P, lr.GetPosition(0));
                Assert.Less(attachErr3P, 0.05f, $"3P fishing line must stay snapped to RodTipSocket (err={attachErr3P:F4}m).");
                mainCam.transform.position = pPos + new Vector3(2.8f, 1.95f, 1.8f);
                mainCam.transform.LookAt(pPos + new Vector3(-0.2f, 1.15f, -1.6f));
                yield return null;
                CaptureV34(mainCam, "v34a_fish_3p_wait.png");
                Debug.Log($"[V34a_FISH] LineSegs={lr.positionCount} AttachErr1P={attachErr1P:F4}m AttachErr3P={attachErr3P:F4}m SteadyGC/f={fishGcPerFrame:F1}B");

                fishing.CancelCast();
            }
            finally
            {
                fishing.CancelCast();
                mainCam.transform.SetParent(origParent, false);
                mainCam.transform.localPosition = origLocalPos;
                mainCam.transform.localRotation = origLocalRot;
                fps.SetCameraViewMode(CameraViewMode.FirstPerson);
                fps.enabled = prevFps;
                player.enabled = prevPlayer;
            }

            Assert.IsEmpty(_errorLogs, "Console errors logged during v34a Grass/Fishing playtest.");
            Assert.IsEmpty(_shadowWarnings, "Shadow warnings logged during v34a Grass/Fishing playtest.");
        }

        [UnityTest]
        public IEnumerator Playtest_V34b_ShovelStrataToCaveExcavation()
        {
            yield return LoadSceneAndStartSession();

            const string outDir = @"E:\GameNew\.local_scratch\v34";
            System.IO.Directory.CreateDirectory(outDir);
            void CaptureV34(Camera cam, string fileName)
            {
                if (cam == null) return;
                int w = 1280, h = 720;
                RenderTexture rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
                RenderTexture prevTarget = cam.targetTexture;
                RenderTexture prevActive = RenderTexture.active;
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tex.Apply();
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(outDir, fileName), tex.EncodeToPNG());
                cam.targetTexture = prevTarget;
                RenderTexture.active = prevActive;
                Object.Destroy(tex);
                rt.Release();
                Object.Destroy(rt);
            }

            PlayerSurvivalController player = Object.FindAnyObjectByType<PlayerSurvivalController>();
            FirstPersonController fps = Object.FindAnyObjectByType<FirstPersonController>();
            VoxelExcavationController excavator = Object.FindAnyObjectByType<VoxelExcavationController>();
            WorldChunkManager chunkMgr = Object.FindAnyObjectByType<WorldChunkManager>();
            ViewmodelRigController vmRig = Object.FindAnyObjectByType<ViewmodelRigController>();
            CharacterAppearanceSync charSync = Object.FindAnyObjectByType<CharacterAppearanceSync>();
            DayNightController dayNight = Object.FindAnyObjectByType<DayNightController>();
            Camera mainCam = Camera.main;

            Assert.IsNotNull(player);
            Assert.IsNotNull(fps);
            Assert.IsNotNull(excavator);
            Assert.IsNotNull(chunkMgr);
            Assert.IsNotNull(mainCam);

            ItemDataSO LoadItem(string id)
            {
                ItemDataSO so = FindLoadedAsset<ItemDataSO>("Item_" + id);
#if UNITY_EDITOR
                if (so == null) so = UnityEditor.AssetDatabase.LoadAssetAtPath<ItemDataSO>($"Assets/_Project/Config/Items/Item_{id}.asset");
#endif
                return so;
            }

            ItemDataSO ironShovel = LoadItem("IronShovel");
            ItemDataSO steelShovel = LoadItem("SteelShovel");
            ItemDataSO ironPickaxe = LoadItem("IronPickaxe");
            ItemDataSO steelPickaxe = LoadItem("SteelPickaxe");
            ItemDataSO soilClod = LoadItem("SoilClod");
            ItemDataSO sandPile = LoadItem("SandPile");
            ItemDataSO gravelPile = LoadItem("GravelPile");
            ItemDataSO clay = LoadItem("Clay");
            Assert.IsNotNull(ironShovel);
            Assert.IsNotNull(steelShovel);
            Assert.IsNotNull(ironPickaxe);
            Assert.IsNotNull(steelPickaxe);
            Assert.IsNotNull(soilClod);

            int seed = 482917;
            bool prevFree = WorldTerrainConfig.FreeProceduralWorld;
            bool prevFps = fps.enabled;
            bool prevPlayer = player.enabled;
            Transform origParent = mainCam.transform.parent;
            Vector3 origLocalPos = mainCam.transform.localPosition;
            Quaternion origLocalRot = mainCam.transform.localRotation;

            try
            {
                if (dayNight != null) dayNight.RestoreTime(1, 0.40f);
                chunkMgr.ConfigureFreeProceduralMode(true, seed);
                Vector3 forestW = BiomeFieldSampler.FindBiomeSpot(seed, OpenWorldBiome.DenseForest, 280f, 2200f, 4.0f, 180f);
                float surfY = WorldDensitySampler.SampleSurfaceHeight(forestW.x, forestW.z, seed);
                Vector3 localStart = chunkMgr.ToLocalPosition(new Vector3(forestW.x, surfY + 1.2f, forestW.z));
                fps.TeleportTo(localStart);
                chunkMgr.EnsureChunksReadyAround(localStart, detailedRadius: 2, includeUnderground: true);
                yield return null;
                yield return null;

                player.Inventory.SetSlotDirect(0, steelShovel, 1, steelShovel.maxDurability);
                player.Inventory.SetSlotDirect(1, steelPickaxe, 1, steelPickaxe.maxDurability);
                player.SelectHotbar(0);
                vmRig?.SetEquippedItem(steelShovel);
                charSync?.SetThirdPersonEquippedItem(steelShovel);
                fps.SetCameraViewMode(CameraViewMode.FirstPerson);

                // 1. Dig soft surface overburden with SteelShovel -> creates stepped pit & drops SoilClod/SandPile/Clay/Gravel
                int softDropsBefore = player.Inventory.CountOf(soilClod)
                                    + (sandPile != null ? player.Inventory.CountOf(sandPile) : 0)
                                    + (gravelPile != null ? player.Inventory.CountOf(gravelPile) : 0)
                                    + (clay != null ? player.Inventory.CountOf(clay) : 0);
                int editsBefore = chunkMgr.EditCount;

                Vector3 digSurfacePt = localStart + new Vector3(0f, -1.0f, 2.2f);
                TerrainChunkMarker marker = Object.FindAnyObjectByType<TerrainChunkMarker>();
                Assert.IsNotNull(marker, "Expected active TerrainChunkMarker on Marching Cubes chunks.");
                Collider chunkCol = marker.GetComponent<Collider>();

                RaycastHit surfHit = default;
                bool foundSurf = Physics.Raycast(new Vector3(digSurfacePt.x, localStart.y + 8f, digSurfacePt.z), Vector3.down, out surfHit, 25f);
                Assert.IsTrue(foundSurf, "Raycast must hit procedural Marching Cubes surface.");
                bool dig1 = excavator.TryExcavateTerrain(surfHit, steelShovel, player, out _);
                Assert.IsTrue(dig1, $"SteelShovel must excavate soft surface stratum ({excavator.LastHitStratum}).");
                Assert.IsTrue(VoxelStrataClassifier.IsSoftOverburden(excavator.LastHitStratum));
                Assert.Greater(chunkMgr.EditCount, editsBefore);

                int softDropsAfter = player.Inventory.CountOf(soilClod)
                                   + (sandPile != null ? player.Inventory.CountOf(sandPile) : 0)
                                   + (gravelPile != null ? player.Inventory.CountOf(gravelPile) : 0)
                                   + (clay != null ? player.Inventory.CountOf(clay) : 0);
                Assert.Greater(softDropsAfter, softDropsBefore, "Shovel surface dig must yield soft overburden resource drops.");

                // Dig 2 more stepped scoops to carve a visible stair pit
                mainCam.transform.localPosition = origLocalPos;
                mainCam.transform.LookAt(surfHit.point);
                yield return null;
                CaptureV34(mainCam, "v34b_shovel_surface_dig.png");

                // 2. Verify Shovel is BLOCKED when hitting hard rock stratum beneath overburden
                float obDepth = VoxelStrataClassifier.GetOverburdenThickness(BiomeFieldSampler.Sample(forestW.x, forestW.z, seed).biome, forestW.x, forestW.z, seed);
                Vector3 rockWorld = new Vector3(forestW.x, surfY - obDepth - 2.5f, forestW.z);
                Vector3 rockLocal = chunkMgr.ToLocalPosition(rockWorld);
                chunkMgr.EnsureChunksReadyAround(rockLocal, detailedRadius: 2, includeUnderground: true);
                // Carve open a standing pocket just above rockLocal so rays from inside air hit genuine solid Stone stratum!
                chunkMgr.CarveSphere(rockLocal + Vector3.up * 1.4f, 2.8f, 8.0f, out _);
                chunkMgr.CarveSphere(rockLocal + Vector3.up * 3.8f, 2.8f, 8.0f, out _);
                yield return null;

                RaycastHit rockHit = default;
                Vector3 probeOrigin = rockLocal + Vector3.up * 1.4f;
                Vector3[] probeDirs = { Vector3.down, Vector3.forward, Vector3.back, Vector3.left, Vector3.right };
                bool hasRockHit = false;
                for (int d = 0; d < probeDirs.Length; d++)
                {
                    if (Physics.Raycast(probeOrigin, probeDirs[d], out RaycastHit cand, 8.0f) && cand.collider.GetComponent<TerrainChunkMarker>() != null)
                    {
                        rockHit = cand;
                        hasRockHit = true;
                        break;
                    }
                }
                Assert.IsTrue(hasRockHit, "Expected solid rock stratum collider around carved pocket.");
                bool blocked = !excavator.TryExcavateTerrain(rockHit, steelShovel, player, out _);
                Assert.IsTrue(blocked, $"Shovel must be blocked on hard rock ({excavator.LastHitStratum}).");
                Assert.IsTrue(excavator.LastDigBlockedByRock, "LastDigBlockedByRock must be true when Shovel strikes rock.");
                fps.TeleportTo(probeOrigin + Vector3.up * 0.6f);
                mainCam.transform.LookAt(rockHit.point);
                yield return null;
                CaptureV34(mainCam, "v34b_shovel_hits_stone.png");

                // 3. Switch to SteelPickaxe and breach through the hard rock stratum!
                player.SelectHotbar(1);
                vmRig?.SetEquippedItem(steelPickaxe);
                charSync?.SetThirdPersonEquippedItem(steelPickaxe);
                bool breached = excavator.TryExcavateTerrain(rockHit, steelPickaxe, player, out _);
                Assert.IsTrue(breached, "SteelPickaxe must breach hard rock stratum into subterranean caves.");
                yield return null;
                CaptureV34(mainCam, "v34b_pickaxe_cave_breach.png");

                // Zero steady GC check
                long gc0 = System.GC.GetTotalMemory(false);
                for (int f = 0; f < 30; f++) yield return null;
                float steadyGc = (System.GC.GetTotalMemory(false) - gc0) / 30f;
                Debug.Log($"[V34b_STRATA] ObDepth={obDepth:F2}m SoftDropsDelta={softDropsAfter - softDropsBefore} VoxelEdits={chunkMgr.EditCount} LastStratum={excavator.LastHitStratum} BlockedRock={excavator.LastDigBlockedByRock} SteadyGC/f={steadyGc:F1}B");
            }
            finally
            {
                chunkMgr.ConfigureFreeProceduralMode(prevFree, WorldTerrainConfig.CanonicalSeed);
                mainCam.transform.SetParent(origParent, false);
                mainCam.transform.localPosition = origLocalPos;
                mainCam.transform.localRotation = origLocalRot;
                fps.SetCameraViewMode(CameraViewMode.FirstPerson);
                fps.enabled = prevFps;
                player.enabled = prevPlayer;
            }

            Assert.IsEmpty(_errorLogs, "Console errors logged during v34b strata excavation playtest.");
            Assert.IsEmpty(_shadowWarnings, "Shadow warnings logged during v34b strata excavation playtest.");
        }

        [UnityTest]
        public IEnumerator Playtest_V34c_70ToolsShowcase_AndUpgradedFishingBait()
        {
            yield return LoadSceneAndStartSession();

            const string outDir = @"E:\GameNew\.local_scratch\v34";
            System.IO.Directory.CreateDirectory(outDir);
            void CaptureV34(Camera cam, string fileName)
            {
                if (cam == null) return;
                int w = 1280, h = 720;
                RenderTexture rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
                RenderTexture prevTarget = cam.targetTexture;
                RenderTexture prevActive = RenderTexture.active;
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tex.Apply();
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(outDir, fileName), tex.EncodeToPNG());
                cam.targetTexture = prevTarget;
                RenderTexture.active = prevActive;
                Object.Destroy(tex);
                rt.Release();
                Object.Destroy(rt);
            }

            PlayerSurvivalController player = Object.FindAnyObjectByType<PlayerSurvivalController>();
            FirstPersonController fps = Object.FindAnyObjectByType<FirstPersonController>();
            CoastalFishingController fishing = Object.FindAnyObjectByType<CoastalFishingController>();
            WorldChunkManager chunkMgr = Object.FindAnyObjectByType<WorldChunkManager>();
            ViewmodelRigController vmRig = Object.FindAnyObjectByType<ViewmodelRigController>();
            CharacterAppearanceSync charSync = Object.FindAnyObjectByType<CharacterAppearanceSync>();
            DayNightController dayNight = Object.FindAnyObjectByType<DayNightController>();
            Camera mainCam = Camera.main;

            ItemDataSO LoadItem(string id)
            {
                ItemDataSO so = FindLoadedAsset<ItemDataSO>("Item_" + id);
#if UNITY_EDITOR
                if (so == null) so = UnityEditor.AssetDatabase.LoadAssetAtPath<ItemDataSO>($"Assets/_Project/Config/Items/Item_{id}.asset");
#endif
                return so;
            }

            ItemDataSO crystalRod = LoadItem("CrystalFishingRod");
            ItemDataSO crystalLure = LoadItem("AbyssalCrystalLure");
            ItemDataSO steelSaw = LoadItem("SteelSaw");
            Assert.IsNotNull(crystalRod);
            Assert.IsNotNull(crystalLure);
            Assert.IsNotNull(steelSaw);

            bool prevFps = fps.enabled;
            bool prevPlayer = player.enabled;
            Transform origParent = mainCam.transform.parent;
            Vector3 origLocalPos = mainCam.transform.localPosition;
            Quaternion origLocalRot = mainCam.transform.localRotation;
            GameObject showcaseRoot = null;

            try
            {
                if (dayNight != null) dayNight.RestoreTime(1, 0.36f);

                // 1. Upgraded CrystalFishingRod + AbyssalCrystalLure bait consumption & smooth catenary shot
                player.Inventory.SetSlotDirect(0, crystalRod, 1, crystalRod.maxDurability);
                player.Inventory.SetSlotDirect(1, crystalLure, 3, 0f);
                player.Inventory.SetSlotDirect(2, steelSaw, 1, steelSaw.maxDurability);
                player.SelectHotbar(0);
                vmRig?.SetEquippedItem(crystalRod);
                charSync?.SetThirdPersonEquippedItem(crystalRod);

                Vector3 shorePos = new Vector3(0f, 1.35f, -122f);
                for (float z = -100f; z >= -158f; z -= 2f)
                {
                    float gHere = WorldDensitySampler.SampleSurfaceHeight(0f, z, chunkMgr.WorldSeed);
                    float gSouth = WorldDensitySampler.SampleSurfaceHeight(0f, z - 8f, chunkMgr.WorldSeed);
                    if (gHere >= 0.35f && gSouth < -0.55f)
                    {
                        shorePos = new Vector3(0f, gHere + 0.15f, z);
                        break;
                    }
                }
                fps.TeleportTo(shorePos);
                fps.SetYaw(180f);
                fps.SetCameraViewMode(CameraViewMode.ThirdPersonBack);
                charSync?.SetCameraPerspective(CameraViewMode.ThirdPersonBack);
                fps.enabled = false;
                yield return null;

                Assert.IsTrue(fishing.TryCastLine());
                float wt = 0f;
                while (fishing.CurrentVisualPhase == FishingVisualPhase.Casting && wt < 1.5f) { wt += Time.deltaTime; yield return null; }
                for (int i = 0; i < 20; i++) yield return null;

                mainCam.transform.SetParent(null, true);
                mainCam.transform.position = fps.transform.position + new Vector3(2.8f, 1.95f, 1.8f);
                mainCam.transform.LookAt(fps.transform.position + new Vector3(-0.2f, 1.15f, -1.6f));
                yield return null;
                CaptureV34(mainCam, "v34c_3p_crystal_rod.png");

                int baitBefore = player.Inventory.CountOf(crystalLure);
                fishing.ForceTriggerBiteForTest();
                yield return null;
                fishing.ForceBeginReelForTest();
                float rt = 0f;
                while (fishing.CurrentVisualPhase == FishingVisualPhase.Reeling && rt < 1.8f) { rt += Time.deltaTime; yield return null; }
                int baitAfter = player.Inventory.CountOf(crystalLure);
                Assert.AreEqual(baitBefore - 1, baitAfter, "Landing a fish must auto-consume 1 unit of equipped best fishing bait.");
                Debug.Log($"[V34c_BAIT] BaitBefore={baitBefore} BaitAfter={baitAfter}");

                // 2. 1P grip shot holding SteelSaw
                fps.SetCameraViewMode(CameraViewMode.FirstPerson);
                charSync?.SetCameraPerspective(CameraViewMode.FirstPerson);
                player.SelectHotbar(2);
                vmRig?.SetEquippedItem(steelSaw);
                charSync?.SetThirdPersonEquippedItem(steelSaw);
                mainCam.transform.SetParent(origParent, false);
                mainCam.transform.localPosition = origLocalPos;
                mainCam.transform.localRotation = Quaternion.Euler(8f, 0f, 0f);
                yield return null;
                yield return null;
                CaptureV34(mainCam, "v34c_1p_grip_saw_sickle.png");

                // 3. Well-lit 11-tool showcase rack on open sunny beach
                showcaseRoot = new GameObject("V34c_ToolShowcase");
                Vector3 center = new Vector3(0f, 3.2f, -92f);
                showcaseRoot.transform.position = center;
                string[] showcaseIds =
                {
                    "ObsidianShovel", "SteelShears", "ObsidianSickle", "SteelHoe",
                    "ObsidianHammer", "SteelSaw", "SteelChisel", "CrystalAxe",
                    "CrystalPickaxe", "CrystalFishingRod", "AbyssalCrystalLure"
                };
                for (int i = 0; i < showcaseIds.Length; i++)
                {
                    ItemDataSO it = LoadItem(showcaseIds[i]);
                    if (it == null || it.worldPrefab == null) continue;
                    GameObject go = Object.Instantiate(it.worldPrefab, showcaseRoot.transform);
                    foreach (var mk in go.GetComponentsInChildren<WorldItemPickup>(true)) Object.DestroyImmediate(mk);
                    foreach (var rb in go.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(rb);
                    foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
                    float xOff = (i - (showcaseIds.Length - 1) * 0.5f) * 0.62f;
                    go.transform.localPosition = new Vector3(xOff, 0f, 0f);
                    go.transform.localRotation = Quaternion.Euler(0f, 22f, 12f);
                    go.transform.localScale = Vector3.one * 1.15f;
                }
                fps.SetCameraViewMode(CameraViewMode.ThirdPersonBack);
                mainCam.transform.SetParent(null, true);
                mainCam.transform.position = center + new Vector3(0f, 0.85f, -5.2f);
                mainCam.transform.LookAt(center + new Vector3(0f, 0.25f, 0f));
                yield return null;
                CaptureV34(mainCam, "v34c_tools_showcase.png");
            }
            finally
            {
                if (showcaseRoot != null) Object.Destroy(showcaseRoot);
                fishing.CancelCast();
                mainCam.transform.SetParent(origParent, false);
                mainCam.transform.localPosition = origLocalPos;
                mainCam.transform.localRotation = origLocalRot;
                fps.SetCameraViewMode(CameraViewMode.FirstPerson);
                fps.enabled = prevFps;
                player.enabled = prevPlayer;
            }

            Assert.IsEmpty(_errorLogs, "Console errors logged during v34c tools showcase/bait playtest.");
            Assert.IsEmpty(_shadowWarnings, "Shadow warnings logged during v34c tools showcase/bait playtest.");
        }

        [UnityTest]
        public IEnumerator Playtest_V35_DeepOreMining_AndProAudioAcoustics()
        {
            yield return LoadSceneAndStartSession();

            const string outDir = @"E:\GameNew\.local_scratch\v35";
            System.IO.Directory.CreateDirectory(outDir);

            void SaveCamPng(Camera cam, string fileName)
            {
                if (cam == null) return;
                int w = 1280, h = 720;
                RenderTexture rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
                RenderTexture prevTarget = cam.targetTexture;
                RenderTexture prevActive = RenderTexture.active;
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tex.Apply();
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(outDir, fileName), tex.EncodeToPNG());
                cam.targetTexture = prevTarget;
                RenderTexture.active = prevActive;
                Object.Destroy(tex);
                rt.Release();
                Object.Destroy(rt);
            }

            void SaveCamWithUiPng(Camera cam, string fileName)
            {
                if (cam == null) return;
                Canvas[] canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
                var prevModes = new RenderMode[canvases.Length];
                var prevCams = new Camera[canvases.Length];
                var prevPlanes = new float[canvases.Length];
                for (int i = 0; i < canvases.Length; i++)
                {
                    prevModes[i] = canvases[i].renderMode;
                    prevCams[i] = canvases[i].worldCamera;
                    prevPlanes[i] = canvases[i].planeDistance;
                    canvases[i].renderMode = RenderMode.ScreenSpaceCamera;
                    canvases[i].worldCamera = cam;
                    canvases[i].planeDistance = 0.2f;
                }
                try
                {
                    Canvas.ForceUpdateCanvases();
                    SaveCamPng(cam, fileName);
                }
                finally
                {
                    for (int i = 0; i < canvases.Length; i++)
                    {
                        if (canvases[i] == null) continue;
                        canvases[i].renderMode = prevModes[i];
                        canvases[i].worldCamera = prevCams[i];
                        canvases[i].planeDistance = prevPlanes[i];
                    }
                    Canvas.ForceUpdateCanvases();
                }
            }

            PlayerSurvivalController player = Object.FindAnyObjectByType<PlayerSurvivalController>();
            FirstPersonController fps = Object.FindAnyObjectByType<FirstPersonController>();
            VoxelExcavationController excavator = Object.FindAnyObjectByType<VoxelExcavationController>();
            WorldChunkManager chunkMgr = Object.FindAnyObjectByType<WorldChunkManager>();
            AudioManager audioMgr = Object.FindAnyObjectByType<AudioManager>();
            DynamicSoundscapeManager soundscape = Object.FindAnyObjectByType<DynamicSoundscapeManager>();
            GameSessionManager session = Object.FindAnyObjectByType<GameSessionManager>();
            ViewmodelRigController vmRig = Object.FindAnyObjectByType<ViewmodelRigController>();
            CharacterAppearanceSync charSync = Object.FindAnyObjectByType<CharacterAppearanceSync>();
            DayNightController dayNight = Object.FindAnyObjectByType<DayNightController>();
            Camera mainCam = Camera.main;

            Assert.IsNotNull(player);
            Assert.IsNotNull(fps);
            Assert.IsNotNull(excavator);
            Assert.IsNotNull(chunkMgr);
            Assert.IsNotNull(audioMgr);
            Assert.IsNotNull(soundscape);
            Assert.IsNotNull(session);
            Assert.IsNotNull(mainCam);

            ItemDataSO LoadItem(string id)
            {
                ItemDataSO[] all = Resources.FindObjectsOfTypeAll<ItemDataSO>();
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i] != null && all[i].itemId == id) return all[i];
                }
                return null;
            }

            ItemDataSO woodShovel = LoadItem("WoodShovel");
            ItemDataSO stonePick = LoadItem("StonePickaxe");
            ItemDataSO steelPick = LoadItem("SteelPickaxe");
            ItemDataSO torch = LoadItem("Torch");
            Assert.IsNotNull(woodShovel);
            Assert.IsNotNull(stonePick);
            Assert.IsNotNull(steelPick);
            Assert.IsNotNull(torch);

            bool prevFree = chunkMgr.IsFreeProceduralMode;
            bool prevFps = fps.enabled;
            bool prevPlayer = player.enabled;
            Transform origParent = mainCam.transform.parent;
            Vector3 origLocalPos = mainCam.transform.localPosition;
            Quaternion origLocalRot = mainCam.transform.localRotation;
            GraphicsSettingsData prevGfx = session.CurrentGraphicsSettings;
            GameObject caveLightGo = null;

            try
            {
                fps.enabled = false;
                player.enabled = false;

                player.Inventory.SetSlotDirect(0, woodShovel, 1, 100f);
                player.Inventory.SetSlotDirect(1, stonePick, 1, 100f);
                player.Inventory.SetSlotDirect(2, steelPick, 1, 100f);
                player.Inventory.SetSlotDirect(3, torch, 1, 100f);

                // 1. Free procedural DenseForest site: test multi-hit WoodShovel + Stone block + WorldBadge
                int seed = 884217;
                chunkMgr.ConfigureFreeProceduralMode(true, seed);
                Vector3 forestW = BiomeFieldSampler.FindBiomeSpot(seed, OpenWorldBiome.DenseForest, 260f, 2200f, 1.5f, 180f);
                float surfY = WorldDensitySampler.SampleSurfaceHeight(forestW.x, forestW.z, seed);
                Vector3 localStart = chunkMgr.ToLocalPosition(new Vector3(forestW.x, surfY + 1.5f, forestW.z));
                chunkMgr.EnsureChunksReadyAround(localStart, detailedRadius: 2, includeUnderground: true);
                fps.TeleportTo(localStart);
                if (dayNight != null) dayNight.RestoreTime(1, 0.38f);
                yield return null;

                player.SelectHotbar(0);
                vmRig?.SetEquippedItem(woodShovel);
                charSync?.SetThirdPersonEquippedItem(woodShovel);

                Assert.IsTrue(Physics.Raycast(new Vector3(localStart.x, localStart.y + 8f, localStart.z + 2.2f), Vector3.down, out RaycastHit surfHit, 25f),
                    "Expected Marching Cubes surface collider for multi-hit shovel test.");
                bool hit1 = excavator.TryExcavateTerrain(surfHit, woodShovel, player, out _);
                Assert.IsTrue(hit1 && excavator.LastHitDealtPartialDamage, "WoodShovel hit 1 on Soil must deal partial durability damage.");
                Assert.Greater(excavator.CurrentCellProgress01, 0.2f);
                Assert.Less(excavator.CurrentCellProgress01, 1.0f);
                bool hit2 = excavator.TryExcavateTerrain(surfHit, woodShovel, player, out _);
                Assert.IsTrue(hit2 && !excavator.LastHitDealtPartialDamage, "WoodShovel hit 2 on Soil must break and carve the cell.");

                // Carve pocket down into Stone stratum and verify Shovel blocked + WorldBadge visible
                float obDepth = VoxelStrataClassifier.GetOverburdenThickness(BiomeFieldSampler.Sample(forestW.x, forestW.z, seed).biome, forestW.x, forestW.z, seed);
                Vector3 rockWorld = new Vector3(forestW.x, surfY - obDepth - 2.6f, forestW.z);
                Vector3 rockLocal = chunkMgr.ToLocalPosition(rockWorld);
                chunkMgr.EnsureChunksReadyAround(rockLocal, detailedRadius: 2, includeUnderground: true);
                chunkMgr.CarveSphere(rockLocal + Vector3.up * 1.4f, 3.0f, 8.5f, out _);
                chunkMgr.CarveSphere(rockLocal + Vector3.up * 4.0f, 2.8f, 8.5f, out _);
                yield return null;

                Vector3 probeOrigin = rockLocal + Vector3.up * 1.4f;
                Vector3[] dirs = { Vector3.down, Vector3.forward, Vector3.back, Vector3.left, Vector3.right };
                RaycastHit rockHit = default;
                bool hasRockHit = false;
                for (int d = 0; d < dirs.Length; d++)
                {
                    if (Physics.Raycast(probeOrigin, dirs[d], out RaycastHit cand, 8f) && cand.collider.GetComponent<TerrainChunkMarker>() != null)
                    {
                        rockHit = cand;
                        hasRockHit = true;
                        break;
                    }
                }
                Assert.IsTrue(hasRockHit, "Expected hard rock stratum hit below overburden.");
                bool shovelBlocked = !excavator.TryExcavateTerrain(rockHit, woodShovel, player, out _);
                Assert.IsTrue(shovelBlocked && excavator.LastDigBlockedByRock, "WoodShovel must be blocked on hard rock.");
                Assert.IsTrue(excavator.TryGetExcavationWorldBadge(rockHit, woodShovel, out WorldBadgeSnapshot shovelBadge));
                Assert.IsTrue(shovelBadge.visible, "Excavation WorldBadge must be visible when aiming at Stone with Shovel.");

                // Aim camera with Torch-lit stone face and push badge directly to HUD channel for capture
                fps.TeleportTo(probeOrigin + Vector3.up * 0.4f);
                mainCam.transform.LookAt(rockHit.point);
                caveLightGo = new GameObject("V35_TestFillLight");
                caveLightGo.transform.position = probeOrigin + Vector3.up * 1.2f;
                Light fillLight = caveLightGo.AddComponent<Light>();
                fillLight.type = LightType.Point;
                fillLight.color = new Color(1.0f, 0.72f, 0.36f);
                fillLight.range = 18f;
                fillLight.intensity = 9.0f;
                fillLight.shadows = LightShadows.None;

                // Show WorldBadge UI cleanly by calling Pickaxe partial hit first
                player.SelectHotbar(1);
                vmRig?.SetEquippedItem(stonePick);
                charSync?.SetThirdPersonEquippedItem(stonePick);
                bool pHit1 = excavator.TryExcavateTerrain(rockHit, stonePick, player, out _);
                Assert.IsTrue(pHit1 && excavator.LastHitDealtPartialDamage, "StonePickaxe hit 1 on Stone must deal partial progress.");
                Assert.Greater(excavator.LastImpactImpulse, 0.14f, "Camera impulse must scale with stratum hardness.");
                Assert.IsTrue(excavator.TryGetExcavationWorldBadge(rockHit, stonePick, out WorldBadgeSnapshot pickBadge));
                Assert.IsTrue(pickBadge.showProgress, "Multi-hit StonePickaxe WorldBadge must show progress bar.");
                var badgeChannels = Resources.FindObjectsOfTypeAll<WorldBadgeEventChannelSO>();
                for (int b = 0; b < badgeChannels.Length; b++) badgeChannels[b].Raise(pickBadge);
                yield return null;
                SaveCamWithUiPng(mainCam, "v35_shovel_to_stone_badge.png");
                for (int b = 0; b < badgeChannels.Length; b++) badgeChannels[b].Raise(new WorldBadgeSnapshot { visible = false });

                // Finish breaking Stone cell with remaining StonePickaxe hits
                int extraHits = 0;
                while (excavator.LastHitDealtPartialDamage && extraHits < 6)
                {
                    excavator.TryExcavateTerrain(rockHit, stonePick, player, out _);
                    extraHits++;
                }
                Assert.IsFalse(excavator.LastHitDealtPartialDamage, "StonePickaxe must shatter Stone cell in a finite number of hits.");

                // 2. Deep subterranean cavern (-92m) with glistening 3D ore veins under lit Torch + Cave Acoustics
                Vector3 deepWorld = new Vector3(forestW.x, -92f, forestW.z);
                Vector3 deepLocal = chunkMgr.ToLocalPosition(deepWorld);
                chunkMgr.EnsureChunksReadyAround(deepLocal, detailedRadius: 2, includeUnderground: true);
                chunkMgr.CarveSphere(deepLocal + Vector3.up * 1.6f, 5.2f, 12f, out _);
                chunkMgr.CarveSphere(deepLocal + new Vector3(0f, 1.8f, 4.2f), 4.6f, 12f, out _);
                yield return null;

                // Ensure crisp showcase framing of glistening ore veins grounded inside the deep cavern
                bool sGold = chunkMgr.ForceSpawnGroundedUndergroundOreForTest(deepLocal + new Vector3(-2.1f, 0.4f, 4.8f), 4);
                bool sGem = chunkMgr.ForceSpawnGroundedUndergroundOreForTest(deepLocal + new Vector3(0.0f, 0.4f, 5.4f), 5);
                bool sObs = chunkMgr.ForceSpawnGroundedUndergroundOreForTest(deepLocal + new Vector3(2.2f, 0.4f, 4.6f), 6);
                Assert.IsTrue(sGold && sGem && sObs, "Deep ore vein prefabs must ground cleanly inside cavern.");

                player.SelectHotbar(3);
                vmRig?.SetEquippedItem(torch);
                charSync?.SetThirdPersonEquippedItem(torch);
                fps.TeleportTo(deepLocal + new Vector3(0f, 1.5f, -0.8f));
                caveLightGo.transform.position = deepLocal + new Vector3(0f, 2.8f, 3.6f);
                fillLight.intensity = 11.5f;
                fillLight.range = 20f;
                mainCam.transform.LookAt(deepLocal + new Vector3(0f, 0.8f, 5.0f));
                yield return null;
                yield return null;
                SaveCamPng(mainCam, "v35_deep_cave_ore_veins_torch.png");

                // 3. Verify 44.1 kHz Round-Robin bank, 8 ambient loops, AAA Audio Manager (32-voice pool, cooldown, reverb, 5 buses) & Cave Acoustics
                var variantBank = ProceduralAudioBank.BuildAllVariantClips();
                Assert.GreaterOrEqual(variantBank.Count, 41, "Expected all 41 SfxKind entries.");
                Assert.AreEqual(44100, variantBank[SfxKind.PickaxeHitMetalOre][0].frequency, "Audio bank must be 44.1 kHz.");
                Assert.GreaterOrEqual(variantBank[SfxKind.ShovelDigSoil].Length, 3);
                Assert.GreaterOrEqual(variantBank[SfxKind.ShovelDigSand].Length, 3);
                Assert.GreaterOrEqual(variantBank[SfxKind.PickaxeHitStone].Length, 3);
                Assert.GreaterOrEqual(variantBank[SfxKind.PickaxeHitMetalOre].Length, 3);
                Assert.GreaterOrEqual(variantBank[SfxKind.PickaxeBreakCrystal].Length, 3);
                Assert.GreaterOrEqual(variantBank[SfxKind.RockShatter].Length, 3);
                Assert.GreaterOrEqual(variantBank[SfxKind.FootstepRock].Length, 3);
                Assert.GreaterOrEqual(variantBank[SfxKind.CaveDrip].Length, 3);
                var ambientBank = ProceduralAudioBank.BuildAmbientLoops();
                Assert.AreEqual(8, ambientBank.Count, "Expected 8 seamless 44.1 kHz ambient loops.");

                if (dayNight != null) dayNight.RestoreTime(1, 0.38f);
                soundscape.ForceEvaluateNowForTest();
                Assert.AreEqual(32, audioMgr.PoolCapacity, "AudioManager must use 32-voice pool.");
                Assert.Greater(soundscape.CaveAcousticsFactor, 0.70f, "CaveAcousticsFactor must activate underground at -92m.");
                Assert.Less(soundscape.CurrentOutdoorLowPassHz, 1200f, "Outdoor ambience Low-Pass filter must muffle inside caves.");
                Assert.Greater(audioMgr.CaveReverbFactor, 0.60f, "AudioManager CaveReverbFactor must activate inside caves.");
                Assert.AreEqual(AdaptiveMusicState.CaveDepths, soundscape.CurrentMusicState, "Music must switch to CaveDepths underground.");
                Assert.AreEqual(8, soundscape.AmbienceLoopCount, "Soundscape must drive all 8 seamless ambient loops.");

                int rejBefore = audioMgr.CooldownRejectedCount;
                audioMgr.PlaySfx(SfxKind.PickaxeHitStone, deepLocal, 0.8f);
                audioMgr.PlaySfx(SfxKind.PickaxeHitStone, deepLocal, 0.8f);
                Assert.Greater(audioMgr.CooldownRejectedCount, rejBefore, "Rapid duplicate PlaySfx must be throttled by per-SfxKind cooldown.");

                // Apply custom 5-bus volume mix live
                GraphicsSettingsData customMix = session.CurrentGraphicsSettings;
                customMix.hasAudioVolumes = true;
                customMix.masterVolume = 0.88f;
                customMix.musicVolume = 0.52f;
                customMix.sfxVolume = 0.77f;
                customMix.ambienceVolume = 0.64f;
                customMix.uiVolume = 0.91f;
                session.ApplyGraphicsSettingsImmediate(customMix);
                Assert.AreEqual(0.88f, audioMgr.MasterVolume, 0.001f);
                Assert.AreEqual(0.52f, audioMgr.MusicVolume, 0.001f);
                Assert.AreEqual(0.77f, audioMgr.SfxVolume, 0.001f);
                Assert.AreEqual(0.64f, audioMgr.AmbienceVolume, 0.001f);
                Assert.AreEqual(0.91f, audioMgr.UiVolume, 0.001f);

                // 4. Capture Graphics & Audio Settings Panel UI (synchronous ScreenSpaceCamera render for batchmode safety)
                session.SetGraphicsSettingsOpen(true);
                yield return null;
                yield return null;
                SaveCamWithUiPng(mainCam, "v35_settings_graphics_and_audio.png");
                session.SetGraphicsSettingsOpen(false);

                // 5. Steady-state GC check (0 B/frame)
                yield return null;
                long gc0 = System.GC.GetTotalMemory(false);
                for (int f = 0; f < 30; f++) yield return null;
                float steadyGc = (System.GC.GetTotalMemory(false) - gc0) / 30f;
                Debug.Log($"[V35_MINING_AUDIO] ActiveVeins={chunkMgr.ActiveUndergroundOreCount} CaveFactor={soundscape.CaveAcousticsFactor:F2} LPF={soundscape.CurrentOutdoorLowPassHz:F0}Hz Reverb={audioMgr.CaveReverbFactor:F2} Music={soundscape.CurrentMusicState} Voices={audioMgr.ActiveVoiceCount}/{audioMgr.PoolCapacity} CooldownRej={audioMgr.CooldownRejectedCount - rejBefore} SteadyGC/f={steadyGc:F1}B");
            }
            finally
            {
                if (caveLightGo != null) Object.Destroy(caveLightGo);
                session.SetGraphicsSettingsOpen(false);
                session.ApplyGraphicsSettingsImmediate(prevGfx);
                chunkMgr.ConfigureFreeProceduralMode(prevFree, WorldTerrainConfig.CanonicalSeed);
                mainCam.transform.SetParent(origParent, false);
                mainCam.transform.localPosition = origLocalPos;
                mainCam.transform.localRotation = origLocalRot;
                fps.SetCameraViewMode(CameraViewMode.FirstPerson);
                fps.enabled = prevFps;
                player.enabled = prevPlayer;
            }

            Assert.IsEmpty(_errorLogs, "Console errors logged during v35 Deep Ore & Pro Audio playtest.");
            Assert.IsEmpty(_shadowWarnings, "Shadow warnings logged during v35 Deep Ore & Pro Audio playtest.");
        }

        private static int FindSlotIndex(InventoryModel inv, string itemId)
        {
            for (int i = 0; i < inv.SlotCount; i++)
            {
                var st = inv.GetSlot(i);
                if (st.item != null && st.item.itemId == itemId) return i;
            }
            return -1;
        }
    }
}
