# PROJECT_BLUEPRINT.md — EmberIsle Technical Map

## 1. Folder Layout (`EmberIsle_Unity/Assets/_Project/`)
```text
Assets/_Project/
├── Art/
│   ├── Animations/Kimodo/   # 11 standalone In-Place Humanoid FBX locomotion clips (Anim_Idle..Anim_CrouchWalk, preserveHierarchy=true, auto-configured by KimodoImportIsolationPostprocessor) + README_KimodoImport.txt (NVIDIA Kimodo Space 11-prompt guide)
│   ├── Materials/           # URP Lit PBR multi-material sets (calibrated roughness/AO, MetalCopper/Bronze/Steel/Gold/Silver/ObsidianGlass/CrystalGem, Produce*/Leaf*/Petal*, Mat_PBR_EmberGlow HDR * 5.8f, Mat_FX_Flame/Smoke/Spark), Triplanar Terrain, Realistic Water, Foliage Wind, Skybox
│   ├── Meshes/              # Character/ (CHAR_Survivor_Master.fbx 70-bone Humanoid w/ normalized body Bone Rolls, 30 finger bones, 14 hair bones & RightHand_PalmSocket, CHAR_Survivor_FPArms.fbx 5-finger FP rig w/ ViewmodelPalmSocket, EmberIsle_Survivor3P/FPArms AnimatorControllers), Items/ (264 Blender FBX props: 263/263 ItemDataSO + PROP_Station_CookingPot.fbx, 0 legacy Mesh_Item_*.asset), BuildPieces/ (14 Blender FBXs incl. BUILD_DeadfallHeavyLog.fbx, 0 legacy Mesh_Build_*.asset), Nodes/ (11 Blender FBXs incl. NODE_DryGrass.fbx w/ slope grounding & explicit foliage card UVs, 0 legacy Mesh_Node_*.asset), plus creatures & 6-region terrain
│   ├── Textures/PBR/        # 45 seamless calibrated PBR triplets (+ DryGrass_Straw matte <= 0.24, Foliage_DryGrass alpha-cutout pair) + StudioSoftbox.cubemap
│   └── UI/                  # 29 supersampled 2x UI frames, rings, pills, category/vital icons + ItemIcons/ (263 baked 256x256 transparent 3D PBR item sprite icons)
├── Config/
│   ├── Modes/               # SurvivalModeConfigSO (Survival, BloodMoonHardcore, CozySandbox w/ buildCostMultiplier & freeBuildCost)
│   ├── Character/           # Default CharacterProfileSO asset (4 bodies, 8 hairs, 8 hair/skin tones, 5 eyes, 4 beards, 4 accessories, 6 outfits)
│   ├── Items/               # 263 ItemDataSO assets (33 base/Stage 3 + 50 Batch 1 + 50 Batch 2 + 130 Batch 3 seafood, spices & buffed culinary dishes)
│   ├── Recipes/             # 188 CraftingRecipeSO assets (22 base/Stage 3 + 32 Batch 1 + 34 Batch 2 + 100 Batch 3 recipes)
│   ├── BuildPieces/         # 14 BuildPieceDataSO assets (incl. interactive CookingPot)
│   ├── Events/              # Dedicated SO Event Channel assets (incl. Ev_CookingPotSnapshot, Ev_CookingPotAction, UI/Craft/Toast/Badge/Character channels)
│   └── GameFeelConfig.asset # GameFeelConfigSO (incl. torch light intensity/range/flicker, hair spring & foot IK tuning)
├── Narrative/
│   └── emberisle_story.ink  # 3-Act branching Ink story (3 endings)
├── Prefabs/
│   ├── Items_World/         # 263 physical 3D pickup prefabs (World_Torch w/ 4-layer upward fire VFX + lit flickering PointLight, LightShadows.None)
│   ├── Items_Viewmodel/     # 263 first-person held 3D prefabs (Viewmodel_Torch w/ 4-layer upward fire VFX, shadowCastingMode Off)
│   ├── BuildPieces/         # 14 snap-grid / station prefabs (incl. 15-crop CropPlot, DeadfallTrap, BrazierPalisade & CookingPot)
│   ├── Nodes/               # 11 resource node prefabs (incl. CopperVein, CoalVein, WildHerbPatch, WildFlowerPatch, AloeCluster & DryGrass; 255 placed across biomes incl. 40 DryGrass)
│   ├── Character/           # Prefab_Survivor_3P.prefab (Blender 5.3 + MPFB2 CC0 Humanoid 3P survivor w/ 4 bodies, 8 hairs w/ union scalp under-cap, 3 facial hairs, 3 accessories, 3 outfit details)
│   └── Creatures/           # WildBoar & ShadowStalker prefabs
├── Scenes/
│   └── EmberIsle_Main.unity # 6-region survival island scene (URP ACES Filmic, Bloom threshold 1.05 / intensity 0.34 / scatter 0.78)
├── Scripts/
│   ├── Core/                # EmberIsle.Core.asmdef (Enums incl. FoodBuffType, Models incl. IslandWorldModel, SurvivalExpansionModels & CookingPotModel, CharacterProfileSO, RadialMenuConfigSO, dedicated per-SO EventChannels incl. RadialWheel* & 3-slot WorldBadgeCookSlot, HairSpringBone, HumanoidFootIkDriver, ItemGripResolver)
│   ├── Narrative/           # EmberIsle.Narrative.asmdef (InkStoryRunner, NarrativeManager)
│   ├── Gameplay/            # EmberIsle.Gameplay.asmdef (Managers, SaveLoadManager, Farming/Fishing, Traps, CookingPotStation, BlueprintSiteInteractable, RadialWheelController, CharacterAppearanceSync, ViewmodelRigController w/ WallAvoidance, SurfaceAwareFingerSolver & AnalyticalTwoBoneArmIk, TorchLightFlicker, NightCreatureAI)
│   ├── UI/                  # EmberIsle.UI.asmdef (Obsidian Slate & Warm Ember Glassmorphism HUD w/ Damage-Ghosting, RadialQuickWheelPanel, 3-Col Craft, CookingPotPanel, BuildModeHud, ItemToast3DPanel, BloodMoonAlertBanner, 3-Slot DiegeticWorldBadgeController, CharacterCreationPanel, CharacterPreviewStageController, CharacterTurntableDrag, ItemPreviewStageController, PreviewDragRotator — zero embedded !u!115 MonoScripts)
│   └── Editor/              # EmberIsle.Editor.asmdef (EmberIsleProjectBuilder v29, EmberIsleReleaseBuilder w/ PlayerSettings + D3D11/D3D12 + clean output, EmberIsleAssetImporter w/ BuildPieces/Nodes FBX loaders & KimodoImportIsolationPostprocessor, EmberIsleUiSceneBuilder, ItemIconBaker, ProceduralMeshPrimitives, ProceduralItemMeshGenerator, ProceduralArchetypeMeshBuilder, ProceduralArchetypeMeshBuilderBatch2, ItemCatalogBatch1Definitions, ItemCatalogBatch2Definitions, ItemCatalogBatch3Definitions, ProceduralCharacterMeshBuilder)
├── Shaders/
│   ├── EmberIsle_StylizedLit.shader
│   ├── EmberIsle_Water.shader
│   ├── EmberIsle_PBRTerrain.shader
│   └── EmberIsle_FoliageWind.shader # GPU Instancing enabled (#pragma multi_compile_instancing across all 4 passes)
└── Tests/
    ├── EditMode/            # EmberIsle.Tests.EditMode.asmdef (10 *Tests.cs files incl. CatalogIntegrityTests w/ 263 item FBXs, 14 BuildPieces + 11 ResourceNodes FBXs, 11 In-Place Kimodo clips, 40 DryGrass GUID check, zero !u!115 scene MonoScripts, non-plastic PBR & grip calibration — 46 tests)
    └── PlayMode/            # EmberIsle.Tests.PlayMode.asmdef (EmberIslePlaytestTests.cs + EmberIsleStage4BenchmarkTests.cs — 21 visual, grip, sunlight, wall avoidance, BuildPieces/Nodes, Kimodo F5 3P alignment, DryGrass chop->Torch, benchmark & soak playtests)
```

## 2. Core Managers & Data Flow
- `GameSessionManager`: Selects active `SurvivalModeConfigSO`, orchestrates **once-per-run** `CharacterCreationPanel` flow (`OpenCharacterCreationForTest()` / future `OpenCharacterCreationFromItem()` hook), manages `IsCookingPotOpen` / pause / cursor lock / restart, notifies `DayNightController` and `WorldSpawnerDirector`.
- `SaveLoadManager`: Serializes `EmberIsleSaveData` JSON (day/time, weather, player position/yaw, respawn point, vitals, inventory, discovered regions, placed buildings via `PlacedBuildPieceMarker`, plus 6 character customization fields).
- `WorldExplorationManager` & `WeatherController`: Track transitions across the 6 `IslandRegionCatalog` biomes and dynamic `WeatherState` shifts (rain auto-waters planted `CropPlotStation` beds).
- `PlayerSurvivalController` -> applies **12 `FoodBuffType`** effects (via `NutritionModel`/`SurvivalVitalsModel` including `SovereignFeast` multi-stat aura, `SwiftStride`, `HunterStrike`, `BloodMoonFury`, `LumberjackMight`, `MinerFocus`, `ShadowWard`, `OceanHydration`, `EmberWarmth`, `IronLungs`, `VitalityRegen`, `AnglerLuck`), raises `VitalsEventChannelSO` (w/ `activeBuffsSummary`), `ItemEventChannelSO`, `InventorySnapshotEventChannelSO`, `ItemToastEventChannelSO`, and `CharacterProfileEventChannelSO` (synced to FP arms & 3P avatar via `CharacterAppearanceSync`).
- `TorchLightFlicker` + `ViewmodelRigController`: Zero-GC 3-octave Perlin firelight flicker powering a single shadow-casting `HeldTorchLight` parented under `playerGo` (stays lit across both 1P & F5 3P; `tipOffset = (0, 0.52, 0.12)`, `10.6–13.6` intensity, `22m` range, `LightShadows.Soft` / `Medium` res) plus lit flickering `World_Torch` (`6.5` intensity, `11m` range, `LightShadows.None`), preserving `IWarmthSource` / `repelsShadowStalkers = true` (`warmthAura = 12f`).
- `CoastalFishingController`, `CropPlotStation` & `CookingPotStation`: Coastal shoreline fishing (`FishingRod` -> **52-species weighted table** by Region × Depth × Day/Night × `AnglerLuck`), 15-crop multi-species farming (`BerrySeed`, `EmberHerbSeed`, `SunRootSeed`, plus 12 Batch 2 crops) with reusable `WaterFlask` (`2x` speed, `Soil_Wet` swap), and interactive `CookingPotStation` (`Fuel` + `3 Ingredients` + `2 Spices` + `Output`, `IWarmthSource`, `IStationProvider`, `IWorldBadgeSource`, filtered purely to `CookingPot` & edible/spice `Campfire` recipes).
- `BaseBuildingController` & `BlueprintSiteInteractable`: Places `DeadfallTrapStation` (`4` charges, rearm/repair), `BrazierPalisadeStation` (`IWarmthSource`), `CookingPotStation`, and incremental build sites respecting `CozySandbox` (`0.5x` / `freeBuildCost`), emitting `BuildModeStateEventChannelSO`.
- `NightCreatureAI`: Patrol/hunt/flee behavior with fire recoil (`IWarmthSource`), `ShadowWard` damage reduction hook (`isShadowStalker: true`), and cached `TerrainCollider.Raycast` + non-alloc ground snapping (`SnapToGround`).
- `EmberIsle.UI` Pure Event-Channel Layer: The **12** new/redesigned UI scripts (`SurvivalHudController` w/ Damage-Ghosting, `RadialQuickWheelPanel`, `CraftingInventoryPanel`, `CookingPotPanel`, `BuildModeHud`, `ContextualHudController`, `ItemToast3DPanel`, `BloodMoonAlertBanner`, `DiegeticWorldBadgeController` w/ 3-slot `Campfire` cooking card, `UiMicroInteraction`, `CharacterCreationPanel`, `CharacterPreviewStageController`) plus `ItemPreviewStageController` & `NarrativeDialoguePanel` communicate strictly via Event Channels (`0` `EmberIsle.Gameplay` refs); only legacy `CompassAndMapHud` and `GameModeMenuPanel` retain pre-existing `EmberIsle.Gameplay` refs.

## 3. 4-Stage Hard Gate Tracker
| Stage | Goal | Hard Gate Status |
| :--- | :--- | :--- |
| **1. Greybox Prototype** | FPS locomotion, gather-thunk, inventory, campfire warmth | Complete (included in Vertical Slice architecture) |
| **2. Vertical Slice** | 24 bespoke 3D items, URP PBR shaders, 3 modes, base building, Blood Moon AI, Ink story, HUD + 3D inspect preview | **Verified** |
| **3. Content Production** | **Wave 1 + Wave 2 + Gói 1 + Gói 2 Đợt 1–3 + Sculpted Hair/Torch (`v19`) + Spine/Locomotion/Rigidbody (`v20`) + Lô 2 Blender FBX (`v21`) + Đợt 3 Seafood/Spices/Culinary/`CookingPot` (`v22`) + `ToolGrip`/`PalmCarry` (`v23`) + UI/UX Glassmorphism Overhaul (`v24`) Complete:** 70-bone Humanoid survivor w/ `ToolGrip` & supinated `PalmCarry` (1P+3P), 8 hairs (`0` pokes), 193 Blender FBXs, 263 items / 188 recipes / 14 build pieces / 15 crops / 52 fish species / 12 `FoodBuffType`, Damage-Ghosting HUD bars, **Radial Quick-Wheel (`V`/MMB/LB: Hotbar & Build rings)**, **3-slot Screen-Space `Campfire` cooking card (`READY!` / `!BURN` pulse + Fuel bar)**, Warm Ember drop highlights & unified modal trims (`BuildModeBar` clear of `VitalsPanel`). *(Mốc 4 Profiling/Release queued)* | **Verified (`37/37` EditMode + `13/13` PlayMode Passed, `0` shadow/script warnings)** |
| **4. Polish & Profiling** | **Stage 4 RC (`v25`) + 263/263 Blender FBX (`v26`) + Precision Grip & Daylight (`v27b`) + V28 (`v28a`–`v28c`) + BuildPieces/Nodes FBX & Clean Win64 Release (`v29`) + Zero-Twist Kimodo Locomotion & 3D `Node_DryGrass` (`v30`) Complete:** `EmberIsle_FoliageWind.shader` GPU Instancing (`4` passes), **45 calibrated PBR triplets + `Foliage_DryGrass` cutout pair**, **`11` ResourceNode FBXs** (added `NODE_DryGrass.fbx` w/ slender reed plumes, matte `Smoothness 0.22`, **40 placed clusters**: 8 `CastawayCove`, 18 `WhisperingPines`, 14 `EmeraldLagoon`, axe-chop `2–4 PlantFiber` + 25% `StickBundle` + 15% `WheatSeed`), normalized `CHAR_Survivor_Master` body Bone Rolls + 2-Bone Analytical Leg IK + neutral thumb-forward forearms, upgraded Rest-Pose Delta `kimodo_retarget_bridge.py` (`--export-kimodo-dir`), **`11` standalone In-Place `Assets/_Project/Art/Animations/Kimodo/Anim_*.fbx` clips** (`preserveHierarchy=true`), hip-aligned `HumanoidFootIkDriver` & clamped `CharacterAppearanceSync` spine roll. | **Verified (`46/46` EditMode + `21/21` PlayMode + 0 Console/Shadow errors)** |
