# Sprint Tracker & Living Project State — EmberIsle

> Keep concise (`< 80` lines). Update once at the end of a milestone.

## Current Phase & Active Hard Gate
- **Stage 1 (Greybox Prototype)**: COMPLETE (FPS locomotion, gather-thunk, inventory, campfire warmth).
- **Stage 2 (Vertical Slice)**: COMPLETE (24 bespoke 3D items, URP PBR shaders, 3 modes, base building, Blood Moon AI, Ink story, HUD + 3D inspect preview).
- **Stage 3 — Wave 1 (World & Modular Architecture)**: COMPLETE & VERIFIED (6-region `IslandWorldModel`, `WeatherController`, `SaveLoadManager`, split stations, initial PBR shaders).
- **ACTIVE — Stage 3 — Wave 2 (PBR Realism, Survival Expansion, Glassmorphic HUD & 3D Character Creator)**: COMPLETE & VERIFIED
  - **Realistic PBR & Atmosphere**: Recalibrated 21 PBR texture triplets (`63` PNGs, zero plastic sheen), `EmberIsle_PBRTerrain.shader` macro anti-tiling & deeper crevice AO, Campfire 6-bar iron grate + ash ring, 5-finger FP hand, Pacific Northwest night fog tuning.
  - **Stardew + The Forest Gameplay**: Multi-crop `CropPlotStation` + reusable `WaterFlask` (`2x` speed, `Soil_Wet`, rain watering), `CoastalFishingController`, `DeadfallTrapStation`, `BrazierPalisadeStation`, `BlueprintSiteInteractable` (`CozySandbox` `0.5x` / free cost), `NightCreatureAI.SnapToGround` cached `TerrainCollider` fix.
  - **Catalog**: `33` 1:1 bespoke PBR 3D `ItemDataSO`, `22` `CraftingRecipeSO`, `13` `BuildPieceDataSO`.
  - **Obsidian Slate & Warm Ember UI + 3D Character Creator**: 10 new/redesigned pure Event-Channel UI scripts (`SurvivalHudController`, 3-col `CraftingInventoryPanel`, `BuildModeHud`, `ContextualHudController`, spinning 3D `ItemToast3DPanel`, `BloodMoonAlertBanner`, `DiegeticWorldBadgeController`, `UiMicroInteraction`, `CharacterCreationPanel`, `CharacterPreviewStageController`) + `ProceduralCharacterMeshBuilder` + `CharacterAppearanceSync` + `EmberIsleSaveData` persistence (only legacy `CompassAndMapHud` & `GameModeMenuPanel` retain `EmberIsle.Gameplay` refs).
  - **Verification**: `21/21` EditMode tests (`8` suites) & `5/5` PlayMode tests (`EmberIslePlaytestTests.cs`) PASSED (`0` console/shadow errors) + Art Director visual inspection of rendered screenshots.

## Next Queue
- [ ] **Stage 3 — Wave 3 (Optional Content Polish)**: Additional biome ruins/POIs, Blood Moon elite boss encounter, expanded `emberisle_story.ink` chapters, mirror item for in-run re-customization (`OpenCharacterCreationFromItem()`).
- [ ] **Stage 4 — Polish & Profiling**: Unity Profiler draw-call & GC alloc pass, extended soak test, clean player build.
