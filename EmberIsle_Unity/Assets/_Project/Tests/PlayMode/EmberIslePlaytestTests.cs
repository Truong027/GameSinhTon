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
                try
                {
                    if (hudCanvas != null)
                    {
                        hudCanvas.renderMode = RenderMode.ScreenSpaceCamera;
                        hudCanvas.worldCamera = cam;
                        hudCanvas.planeDistance = 0.35f;
                    }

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
                    hudCanvas.planeDistance = 0.35f;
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

            Canvas[] allCanvases = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None);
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

            Canvas[] allCanvases = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None);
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
                    hudCanvas.planeDistance = 0.35f;
                }

                // Trigger slot change to Torch (slot 4) so Hotbar icons & 1.5s HeldItemBadge appear
                invActEv.Raise(new InventorySlotAction { slotIndex = 4, kind = SlotActionKind.SelectHotbar });
                yield return new WaitForSecondsRealtime(0.20f);

                Transform hotbarTf = hudCanvas.transform.Find("Hotbar");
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

                Transform badgeTf = hudCanvas.transform.Find("HeldItemBadge");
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
            bool prevPreviewCamEnabled = previewCam.enabled;

            try
            {
                // 1. Studio Portraits (Male Front, Male Side, Female Long Hair + Scarf)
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
                CaptureCameraPng(previewCam, "playtest_char_male_front.png");

                charStage.RotateBy(75f);
                yield return null;
                CaptureCameraPng(previewCam, "playtest_char_male_side.png");

                charStage.RotateBy(-75f);
                charStage.ApplyAppearance(new CharacterAppearanceData
                {
                    survivorName = "FemaleCritique",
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
                CaptureCameraPng(previewCam, "playtest_char_female_front.png");
                charStage.SetCameraEnabled(false);

                // Apply Castaway Male appearance to live player for FP Grip & F5 critique
                session.RestoreCharacterAppearance(new CharacterAppearanceData
                {
                    survivorName = "LiveSurvivor",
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

                // 2. First-Person 5-Finger Grip Critique across 6 core tools/weapons
                (string itemId, string fileName)[] fpShots =
                {
                    ("StoneAxe", "playtest_fp_grip_stoneaxe.png"),
                    ("IronSword", "playtest_fp_grip_ironsword.png"),
                    ("SteelAxe", "playtest_fp_grip_steelaxe.png"),
                    ("Torch", "playtest_fp_grip_torch.png"),
                    ("HuntingBow", "playtest_fp_grip_bow.png"),
                    ("FishingRod", "playtest_fp_grip_fishingrod.png")
                };

                for (int i = 0; i < fpShots.Length; i++)
                {
                    ItemDataSO item = FindLoadedAsset<ItemDataSO>($"Item_{fpShots[i].itemId}");
                    Assert.IsNotNull(item, $"Missing Item_{fpShots[i].itemId}");
                    vmRig.SetEquippedItem(item, 1f);
                    charSync.SetThirdPersonEquippedItem(item);
                    yield return new WaitForSeconds(0.32f);
                    CaptureCameraPng(mainCam, fpShots[i].fileName);
                }

                // 3. Third-Person Back & Front F5 holding IronSword
                ItemDataSO sword = FindLoadedAsset<ItemDataSO>("Item_IronSword");
                Assert.IsNotNull(sword);
                vmRig.SetEquippedItem(sword, 1f);
                charSync.SetThirdPersonEquippedItem(sword);

                CameraViewMode backMode = fps.CycleCameraViewMode();
                charSync.SetCameraPerspective(backMode);
                Assert.AreEqual(CameraViewMode.ThirdPersonBack, backMode);
                yield return new WaitForSeconds(0.30f);
                CaptureCameraPng(mainCam, "playtest_f5_back_sword.png");

                CameraViewMode frontMode = fps.CycleCameraViewMode();
                charSync.SetCameraPerspective(frontMode);
                Assert.AreEqual(CameraViewMode.ThirdPersonFront, frontMode);
                yield return new WaitForSeconds(0.30f);
                CaptureCameraPng(mainCam, "playtest_f5_front_sword.png");

                CameraViewMode fpReturn = fps.CycleCameraViewMode();
                charSync.SetCameraPerspective(fpReturn);
                Assert.AreEqual(CameraViewMode.FirstPerson, fpReturn);
            }
            finally
            {
                if (previewCam != null) previewCam.enabled = prevPreviewCamEnabled;
                session.RestoreCharacterAppearance(origAppearance);
                charSync.SetCameraPerspective(CameraViewMode.FirstPerson);
            }

            Assert.IsEmpty(_errorLogs, "Console errors logged during Realistic Character & FP Grip PlayMode playtest.");
            Assert.IsEmpty(_shadowWarnings, "Shadow atlas warnings logged during Realistic Character & FP Grip PlayMode playtest.");
        }
    }
}
