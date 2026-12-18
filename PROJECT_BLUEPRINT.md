# PROJECT_BLUEPRINT.md — EmberIsle Technical Map

## 1. Folder Layout (`EmberIsle_Unity/Assets/_Project/`)
```text
Assets/_Project/
├── Art/
│   ├── Materials/           # URP Lit PBR multi-material sets (calibrated roughness/AO, MetalCopper/Bronze/Steel/Gold/Silver/ObsidianGlass/CrystalGem, Produce*/Leaf*/Petal*), Triplanar Terrain, Realistic Water, Foliage Wind, Skybox
│   ├── Meshes/              # Smooth UV-mapped multi-submesh .asset meshes (133 items, 13 build pieces, 10 nodes, articulated creatures, 5-finger FP arms, character variants, 6-region terrain)
│   ├── Textures/PBR/        # 27 seamless PBR triplets (512x512 Albedo + Normal + Metallic/Smoothness incl. Plant_Organic/Fruit_Skin/Petal_Floral: 31 Albedo incl. 4 alpha foliage cards, 32 Normal incl. Water_Normal)
│   └── UI/                  # 29 supersampled 2x UI frames, rings, pills, and category/vital icons
├── Config/
│   ├── Modes/               # SurvivalModeConfigSO (Survival, BloodMoonHardcore, CozySandbox w/ buildCostMultiplier & freeBuildCost)
│   ├── Character/           # Default CharacterProfileSO asset (4 bodies, 8 hairs, 8 hair/skin tones, 5 eyes, 4 beards, 4 accessories, 6 outfits)
│   ├── Items/               # 133 ItemDataSO assets (33 base/Stage 3 + 50 Batch 1 tiered resources/tools + 50 Batch 2 crops, seeds, fruits, flowers, herbs & infusions)
│   ├── Recipes/             # 88 CraftingRecipeSO assets (22 base/Stage 3 + 32 Batch 1 + 34 Batch 2 recipes)
│   ├── BuildPieces/         # 13 BuildPieceDataSO assets
│   ├── Events/              # Dedicated SO Event Channel assets (incl. Stage 3 UI/Craft/Toast/Badge/Character channels)
│   └── GameFeelConfig.asset # GameFeelConfigSO
├── Narrative/
│   └── emberisle_story.ink  # 3-Act branching Ink story (3 endings)
├── Prefabs/
│   ├── Items_World/         # 133 physical 3D pickup prefabs
│   ├── Items_Viewmodel/     # 133 first-person held 3D prefabs
│   ├── BuildPieces/         # 13 snap-grid / station prefabs (incl. 15-crop CropPlot, DeadfallTrap & BrazierPalisade)
│   ├── Nodes/               # 10 resource node prefabs (incl. CopperVein, CoalVein, WildHerbPatch, WildFlowerPatch, AloeCluster; 215 placed across biomes)
│   ├── Character/           # Sculpted rigged-style 3D PBR survivor studio character prefab
│   └── Creatures/           # WildBoar & ShadowStalker prefabs
├── Scenes/
│   └── EmberIsle_Main.unity # 6-region survival island scene
├── Scripts/
│   ├── Core/                # EmberIsle.Core.asmdef (Enums, Models incl. IslandWorldModel & SurvivalExpansionModels, CharacterProfileSO, EventChannels)
│   ├── Narrative/           # EmberIsle.Narrative.asmdef (InkStoryRunner, NarrativeManager)
│   ├── Gameplay/            # EmberIsle.Gameplay.asmdef (Managers, SaveLoadManager, Farming/Fishing, Traps, BlueprintSiteInteractable, CharacterAppearanceSync, NightCreatureAI)
│   ├── UI/                  # EmberIsle.UI.asmdef (Obsidian Slate & Warm Ember HUD, 3-Col Craft, BuildModeHud, ItemToast3DPanel, BloodMoonAlertBanner, DiegeticWorldBadgeController, CharacterCreationPanel)
│   └── Editor/              # EmberIsle.Editor.asmdef (EmberIsleProjectBuilder, EmberIsleUiSceneBuilder, ProceduralMeshPrimitives, ProceduralItemMeshGenerator, ProceduralArchetypeMeshBuilder, ProceduralArchetypeMeshBuilderBatch2, ItemCatalogBatch1Definitions, ItemCatalogBatch2Definitions, ProceduralCharacterMeshBuilder)
├── Shaders/
│   ├── EmberIsle_StylizedLit.shader
│   ├── EmberIsle_Water.shader
│   ├── EmberIsle_PBRTerrain.shader
│   └── EmberIsle_FoliageWind.shader
└── Tests/
    ├── EditMode/            # EmberIsle.Tests.EditMode.asmdef (10 *Tests.cs files incl. CatalogIntegrityTests)
    └── PlayMode/            # EmberIsle.Tests.PlayMode.asmdef (EmberIslePlaytestTests.cs — 7 visual + gameplay playtests)
```

## 2. Core Managers & Data Flow
- `GameSessionManager`: Selects active `SurvivalModeConfigSO`, orchestrates **once-per-run** `CharacterCreationPanel` flow (`OpenCharacterCreationForTest()` / future `OpenCharacterCreationFromItem()` hook), manages pause/cursor lock/restart, notifies `DayNightController` and `WorldSpawnerDirector`.
- `SaveLoadManager`: Serializes `EmberIsleSaveData` JSON (day/time, weather, player position/yaw, respawn point, vitals, inventory, discovered regions, placed buildings via `PlacedBuildPieceMarker`, plus 6 character customization fields).
- `WorldExplorationManager` & `WeatherController`: Track transitions across the 6 `IslandRegionCatalog` biomes and dynamic `WeatherState` shifts (rain auto-waters planted `CropPlotStation` beds).
- `PlayerSurvivalController` -> raises `VitalsEventChannelSO`, `ItemEventChannelSO`, `InventorySnapshotEventChannelSO`, `ItemToastEventChannelSO`, and `CharacterProfileEventChannelSO` (synced to FP arms via `CharacterAppearanceSync`).
- `CoastalFishingController` & `CropPlotStation`: Coastal shoreline fishing (`FishingRod` -> `CoastalTrout` / `LagoonPerch`) and 15-crop multi-species farming (`BerrySeed`, `EmberHerbSeed`, `SunRootSeed`, plus 12 Batch 2 crops from `TurnipSeed` to `ChiliPepperSeed`) with reusable `WaterFlask` (`2x` speed, `Soil_Wet` swap).
- `BaseBuildingController` & `BlueprintSiteInteractable`: Places `DeadfallTrapStation` (`4` charges, rearm/repair), `BrazierPalisadeStation` (`IWarmthSource`), and incremental build sites respecting `CozySandbox` (`0.5x` / `freeBuildCost`), emitting `BuildModeStateEventChannelSO`.
- `NightCreatureAI`: Patrol/hunt/flee behavior with fire recoil (`IWarmthSource`) and cached `TerrainCollider.Raycast` + non-alloc ground snapping (`SnapToGround`).
- `EmberIsle.UI` Pure Event-Channel Layer: The 10 new/redesigned UI scripts (`SurvivalHudController`, `CraftingInventoryPanel`, `BuildModeHud`, `ContextualHudController`, `ItemToast3DPanel`, `BloodMoonAlertBanner`, `DiegeticWorldBadgeController`, `UiMicroInteraction`, `CharacterCreationPanel`, `CharacterPreviewStageController`) plus `ItemPreviewStageController` & `NarrativeDialoguePanel` communicate strictly via Event Channels (`0` `EmberIsle.Gameplay` refs); only legacy `CompassAndMapHud` and `GameModeMenuPanel` retain pre-existing `EmberIsle.Gameplay` refs.

## 3. 4-Stage Hard Gate Tracker
| Stage | Goal | Hard Gate Status |
| :--- | :--- | :--- |
| **1. Greybox Prototype** | FPS locomotion, gather-thunk, inventory, campfire warmth | Complete (included in Vertical Slice architecture) |
| **2. Vertical Slice** | 24 bespoke 3D items, URP PBR shaders, 3 modes, base building, Blood Moon AI, Ink story, HUD + 3D inspect preview | **Verified** |
| **3. Content Production** | **Wave 1 + Wave 2 + Gói 1 + Gói 2 Đợt 1 & 2 Complete:** Matte Pacific Northwest PBR & Triplanar terrain, F5 3-mode Minecraft camera (`F6` QuickSave), rich 3D PBR Character Creator + FP sync, Minecraft drag-drop/split/merge, 29 supersampled HUD icons, recipe search, **133 items / 88 recipes / 13 build pieces / 15 farmable crops**, 215 island nodes (10 prefabs). *(Đợt 3–6 catalog planned next)* | **Verified (`26/26` EditMode + `7/7` PlayMode Passed, `0` log issues; `760d808`, `ec64a1c`, `3fa4631`)** |
| **4. Polish & Profiling** | Unity Profiler draw-call / GC pass, extended soak test, clean player build | Planned |
