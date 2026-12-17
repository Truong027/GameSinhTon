# PROJECT_BLUEPRINT.md — EmberIsle Technical Map

## 1. Folder Layout (`EmberIsle_Unity/Assets/_Project/`)
```text
Assets/_Project/
├── Art/
│   ├── Materials/           # URP Lit PBR multi-material sets, Triplanar Terrain, Realistic Water, Foliage Wind, Skybox
│   ├── Meshes/              # Smooth UV-mapped multi-submesh .asset meshes (24 items, 11 build pieces, 5 nodes, articulated creature parts, FP arms, 6-region island terrain)
│   └── Textures/PBR/        # 18 seamless 512x512 Albedo + Normal + Metallic/Smoothness triplets (54 PNGs)
├── Config/
│   ├── Modes/               # SurvivalModeConfigSO (Survival, BloodMoonHardcore, CozySandbox)
│   ├── Items/               # 24 ItemDataSO assets
│   ├── Recipes/             # 18 CraftingRecipeSO assets
│   ├── BuildPieces/         # 11 BuildPieceDataSO assets
│   ├── Events/              # Dedicated SO Event Channel assets
│   └── GameFeelConfig.asset # GameFeelConfigSO
├── Narrative/
│   └── emberisle_story.ink  # 3-Act branching Ink story (3 endings)
├── Prefabs/
│   ├── Items_World/         # 24 physical 3D pickup prefabs
│   ├── Items_Viewmodel/     # 24 first-person held 3D prefabs
│   ├── BuildPieces/         # 11 snap-grid / station prefabs
│   ├── Nodes/               # 5 resource node prefabs
│   └── Creatures/           # WildBoar & ShadowStalker prefabs
├── Scenes/
│   └── EmberIsle_Main.unity # 6-region survival island scene
├── Scripts/
│   ├── Core/                # EmberIsle.Core.asmdef (Enums, Models incl. IslandWorldModel, 8 dedicated EventChannelSO files)
│   ├── Narrative/           # EmberIsle.Narrative.asmdef (InkStoryRunner, NarrativeManager)
│   ├── Gameplay/            # EmberIsle.Gameplay.asmdef (Core/SaveLoadManager/PlacedBuildPieceMarker, Player, Building, Audio, VFX, World stations & exploration)
│   ├── UI/                  # EmberIsle.UI.asmdef (SurvivalHudController, CraftingInventoryPanel, BuildModeHud, GameModeMenuPanel, NarrativeDialoguePanel, CompassAndMapHud)
│   └── Editor/              # EmberIsle.Editor.asmdef (EmberIsleProjectBuilder, EmberIsleUiSceneBuilder, ProceduralMeshPrimitives, ProceduralItemMeshGenerator)
├── Shaders/
│   ├── EmberIsle_StylizedLit.shader
│   ├── EmberIsle_Water.shader
│   ├── EmberIsle_PBRTerrain.shader
│   └── EmberIsle_FoliageWind.shader
└── Tests/
    ├── EditMode/            # EmberIsle.Tests.EditMode.asmdef (6 suites: Crafting, DayNight, InkStoryRunner, Inventory, NutritionAndVitals, WorldExpansion)
    └── PlayMode/            # EmberIsle.Tests.PlayMode.asmdef (EmberIslePlaytestTests.cs)
```

## 2. Core Managers & Data Flow
- `GameSessionManager`: Selects active `SurvivalModeConfigSO`, manages pause/cursor lock/restart, notifies `DayNightController` and `WorldSpawnerDirector`.
- `SaveLoadManager`: Serializes `EmberIsleSaveData` JSON (day/time, weather, player position/yaw, respawn point, vitals, inventory, discovered regions, placed buildings via `PlacedBuildPieceMarker`).
- `WorldExplorationManager` & `WeatherController`: Track player transitions across the 6 `IslandRegionCatalog` biomes and dynamic `WeatherState` shifts, updating `CompassAndMapHud` and atmosphere.
- `PlayerSurvivalController` -> raises `VitalsEventChannelSO` (`VitalsSnapshot`) & `ItemEventChannelSO` -> consumed by `SurvivalHudController` & `CraftingInventoryPanel`.
- `PlayerInteractionController` -> raises `InteractionPromptEventChannelSO` -> consumed by `SurvivalHudController`.
- `DayNightController` -> raises `TimeEventChannelSO` (`TimeSnapshot`) -> consumed by `SurvivalHudController`, `WorldSpawnerDirector`, `NightCreatureAI`, `WeatherController`.
- `NarrativeManager` -> parses `emberisle_story.ink` via `InkStoryRunner`, raises `NarrativeEventChannelSO` -> consumed by `NarrativeDialoguePanel`, awards items via `PlayerSurvivalController`.
- `AudioManager` -> implements `ISfxService` using `ProceduralAudioBank` and `ComponentPool<AudioSource>`.

## 3. 4-Stage Hard Gate Tracker
| Stage | Goal | Hard Gate Status |
| :--- | :--- | :--- |
| **1. Greybox Prototype** | FPS locomotion, gather-thunk, inventory, campfire warmth | Complete (included in Vertical Slice architecture) |
| **2. Vertical Slice** | 24 bespoke 3D items, URP PBR shaders, 3 modes, base building, Blood Moon AI, Ink story, HUD + 3D inspect preview | **Verified** |
| **3. Content Production** | Wave 1: 6-region island topology, Weather, Save/Load, Compass/Map HUD, modular station interactables, PBR terrain/foliage shaders | **Wave 1 Verified (12/12 EditMode + 3/3 PlayMode Tests Passed)**; Wave 2 (Biomes/Boss/Ink expansion) Planned |
| **4. Polish & Profiling** | Unity Profiler draw-call / GC pass, soak test, clean player build | Planned |
