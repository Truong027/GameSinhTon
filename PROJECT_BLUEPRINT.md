# PROJECT_BLUEPRINT.md — EmberIsle Technical Map

## 1. Folder Layout (`EmberIsle_Unity/Assets/_Project/`)
```text
Assets/_Project/
├── Art/
│   ├── Materials/           # URP Lit PBR multi-material sets (calibrated roughness/AO), Triplanar Terrain, Realistic Water, Foliage Wind, Skybox
│   ├── Meshes/              # Smooth UV-mapped multi-submesh .asset meshes (33 items, 13 build pieces, 5 nodes, articulated creatures, 5-finger FP arms, character body/hair variants, 6-region terrain)
│   └── Textures/PBR/        # 21 seamless 512x512 Albedo + Normal + Metallic/Smoothness triplets (63 PNGs, incl. Soil_Wet & Fish_Scale)
├── Config/
│   ├── Modes/               # SurvivalModeConfigSO (Survival, BloodMoonHardcore, CozySandbox w/ buildCostMultiplier & freeBuildCost)
│   ├── Character/           # Default CharacterProfileSO asset
│   ├── Items/               # 33 ItemDataSO assets (24 base + 9 Stage 3 farming/fishing/cooking)
│   ├── Recipes/             # 22 CraftingRecipeSO assets
│   ├── BuildPieces/         # 13 BuildPieceDataSO assets
│   ├── Events/              # Dedicated SO Event Channel assets (incl. Stage 3 UI/Craft/Toast/Badge/Character channels)
│   └── GameFeelConfig.asset # GameFeelConfigSO
├── Narrative/
│   └── emberisle_story.ink  # 3-Act branching Ink story (3 endings)
├── Prefabs/
│   ├── Items_World/         # 33 physical 3D pickup prefabs
│   ├── Items_Viewmodel/     # 33 first-person held 3D prefabs
│   ├── BuildPieces/         # 13 snap-grid / station prefabs (incl. DeadfallTrap & BrazierPalisade)
│   ├── Nodes/               # 5 resource node prefabs
│   ├── Character/           # Sculpted rigged-style 3D PBR survivor studio character prefab
│   └── Creatures/           # WildBoar & ShadowStalker prefabs
├── Scenes/
│   └── EmberIsle_Main.unity # 6-region survival island scene
├── Scripts/
│   ├── Core/                # EmberIsle.Core.asmdef (Enums, Models incl. IslandWorldModel & SurvivalExpansionModels, CharacterProfileSO, EventChannels)
│   ├── Narrative/           # EmberIsle.Narrative.asmdef (InkStoryRunner, NarrativeManager)
│   ├── Gameplay/            # EmberIsle.Gameplay.asmdef (Managers, SaveLoadManager, Farming/Fishing, Traps, BlueprintSiteInteractable, CharacterAppearanceSync, NightCreatureAI)
│   ├── UI/                  # EmberIsle.UI.asmdef (Obsidian Slate & Warm Ember HUD, 3-Col Craft, BuildModeHud, ItemToast3DPanel, BloodMoonAlertBanner, DiegeticWorldBadgeController, CharacterCreationPanel)
│   └── Editor/              # EmberIsle.Editor.asmdef (EmberIsleProjectBuilder, EmberIsleUiSceneBuilder, ProceduralMeshPrimitives, ProceduralItemMeshGenerator, ProceduralCharacterMeshBuilder)
├── Shaders/
│   ├── EmberIsle_StylizedLit.shader
│   ├── EmberIsle_Water.shader
│   ├── EmberIsle_PBRTerrain.shader
│   └── EmberIsle_FoliageWind.shader
└── Tests/
    ├── EditMode/            # EmberIsle.Tests.EditMode.asmdef (8 suites: Crafting, DayNight, InkStoryRunner, Inventory, NutritionAndVitals, WorldExpansion, Stage3Expansion, UiAndCharacter)
    └── PlayMode/            # EmberIsle.Tests.PlayMode.asmdef (EmberIslePlaytestTests.cs — 5 visual + gameplay playtests)
```

## 2. Core Managers & Data Flow
- `GameSessionManager`: Selects active `SurvivalModeConfigSO`, orchestrates **once-per-run** `CharacterCreationPanel` flow (`OpenCharacterCreationForTest()` / future `OpenCharacterCreationFromItem()` hook), manages pause/cursor lock/restart, notifies `DayNightController` and `WorldSpawnerDirector`.
- `SaveLoadManager`: Serializes `EmberIsleSaveData` JSON (day/time, weather, player position/yaw, respawn point, vitals, inventory, discovered regions, placed buildings via `PlacedBuildPieceMarker`, plus 6 character customization fields).
- `WorldExplorationManager` & `WeatherController`: Track transitions across the 6 `IslandRegionCatalog` biomes and dynamic `WeatherState` shifts (rain auto-waters planted `CropPlotStation` beds).
- `PlayerSurvivalController` -> raises `VitalsEventChannelSO`, `ItemEventChannelSO`, `InventorySnapshotEventChannelSO`, `ItemToastEventChannelSO`, and `CharacterProfileEventChannelSO` (synced to FP arms via `CharacterAppearanceSync`).
- `CoastalFishingController` & `CropPlotStation`: Coastal shoreline fishing (`FishingRod` -> `CoastalTrout` / `LagoonPerch`) and multi-crop farming (`BerrySeed`, `EmberHerbSeed`, `SunRootSeed`) with reusable `WaterFlask` (`2x` speed, `Soil_Wet` swap).
- `BaseBuildingController` & `BlueprintSiteInteractable`: Places `DeadfallTrapStation` (`4` charges, rearm/repair), `BrazierPalisadeStation` (`IWarmthSource`), and incremental build sites respecting `CozySandbox` (`0.5x` / `freeBuildCost`), emitting `BuildModeStateEventChannelSO`.
- `NightCreatureAI`: Patrol/hunt/flee behavior with fire recoil (`IWarmthSource`) and cached `TerrainCollider.Raycast` + non-alloc ground snapping (`SnapToGround`).
- `EmberIsle.UI` Pure Event-Channel Layer: The 10 new/redesigned UI scripts (`SurvivalHudController`, `CraftingInventoryPanel`, `BuildModeHud`, `ContextualHudController`, `ItemToast3DPanel`, `BloodMoonAlertBanner`, `DiegeticWorldBadgeController`, `UiMicroInteraction`, `CharacterCreationPanel`, `CharacterPreviewStageController`) plus `ItemPreviewStageController` & `NarrativeDialoguePanel` communicate strictly via Event Channels (`0` `EmberIsle.Gameplay` refs); only legacy `CompassAndMapHud` and `GameModeMenuPanel` retain pre-existing `EmberIsle.Gameplay` refs.

## 3. 4-Stage Hard Gate Tracker
| Stage | Goal | Hard Gate Status |
| :--- | :--- | :--- |
| **1. Greybox Prototype** | FPS locomotion, gather-thunk, inventory, campfire warmth | Complete (included in Vertical Slice architecture) |
| **2. Vertical Slice** | 24 bespoke 3D items, URP PBR shaders, 3 modes, base building, Blood Moon AI, Ink story, HUD + 3D inspect preview | **Verified** |
| **3. Content Production** | **Wave 1 + Wave 2 Complete:** Pacific Northwest PBR & Triplanar terrain, 33 items / 22 recipes / 13 build pieces (farming, fishing, traps, blueprint sites), Glassmorphic HUD & 3-col Craft UI & 3D toasts, 3D PBR Character Creator + FP sync | **Verified (`21/21` EditMode + `5/5` PlayMode Passed, 0 errors)** |
| **4. Polish & Profiling** | Unity Profiler draw-call / GC pass, extended soak test, clean player build | Planned |
