# PROJECT_BLUEPRINT.md — EmberIsle Technical Map

## 1. Folder Layout (`EmberIsle_Unity/Assets/_Project/`)
```text
Assets/_Project/
├── Art/
│   ├── Materials/           # URP Lit PBR multi-material sets (calibrated roughness/AO, MetalCopper/Bronze/Steel/Gold/Silver/ObsidianGlass/CrystalGem, Produce*/Leaf*/Petal*, Mat_PBR_EmberGlow HDR * 5.8f, Mat_FX_Flame/Smoke/Spark), Triplanar Terrain, Realistic Water, Foliage Wind, Skybox
│   ├── Meshes/              # Character/ (CHAR_Survivor_Master.fbx 69-bone Humanoid w/ 30 finger bones & 14 hair bones, CHAR_Survivor_FPArms.fbx 44-bone 5-finger FP rig, EmberIsle_Survivor3P/FPArms AnimatorControllers), Items/ (26 Lô 1 Blender FBX tools/weapons), plus .asset meshes (107 remaining items, 13 build pieces, 10 nodes, creatures, 6-region terrain)
│   ├── Textures/PBR/        # 29+ seamless PBR triplets: 1024x1024 character/fabric triplets (Skin_Human, Hair_Strand, Cloth_Woven, Leather_Fabric, Eye_Sclera, Eye_Iris) + StudioSoftbox.cubemap + 512x512 world/nature triplets
│   └── UI/                  # 29 supersampled 2x UI frames, rings, pills, category/vital icons + ItemIcons/ (133 baked 256x256 transparent 3D PBR item sprite icons)
├── Config/
│   ├── Modes/               # SurvivalModeConfigSO (Survival, BloodMoonHardcore, CozySandbox w/ buildCostMultiplier & freeBuildCost)
│   ├── Character/           # Default CharacterProfileSO asset (4 bodies, 8 hairs, 8 hair/skin tones, 5 eyes, 4 beards, 4 accessories, 6 outfits)
│   ├── Items/               # 133 ItemDataSO assets (33 base/Stage 3 + 50 Batch 1 tiered resources/tools + 50 Batch 2 crops, seeds, fruits, flowers, herbs & infusions)
│   ├── Recipes/             # 88 CraftingRecipeSO assets (22 base/Stage 3 + 32 Batch 1 + 34 Batch 2 recipes)
│   ├── BuildPieces/         # 13 BuildPieceDataSO assets
│   ├── Events/              # Dedicated SO Event Channel assets (incl. Stage 3 UI/Craft/Toast/Badge/Character channels)
│   └── GameFeelConfig.asset # GameFeelConfigSO (incl. torch light intensity/range/flicker, hair spring & foot IK tuning)
├── Narrative/
│   └── emberisle_story.ink  # 3-Act branching Ink story (3 endings)
├── Prefabs/
│   ├── Items_World/         # 133 physical 3D pickup prefabs (World_Torch w/ 4-layer upward fire VFX + lit flickering PointLight, LightShadows.None)
│   ├── Items_Viewmodel/     # 133 first-person held 3D prefabs (Viewmodel_Torch w/ 4-layer upward fire VFX, shadowCastingMode Off)
│   ├── BuildPieces/         # 13 snap-grid / station prefabs (incl. 15-crop CropPlot, DeadfallTrap & BrazierPalisade)
│   ├── Nodes/               # 10 resource node prefabs (incl. CopperVein, CoalVein, WildHerbPatch, WildFlowerPatch, AloeCluster; 215 placed across biomes)
│   ├── Character/           # Prefab_Survivor_3P.prefab (Blender 5.3 + MPFB2 CC0 Humanoid 3P survivor w/ 4 bodies, 8 hairs w/ union scalp under-cap, 3 facial hairs, 3 accessories, 3 outfit details)
│   └── Creatures/           # WildBoar & ShadowStalker prefabs
├── Scenes/
│   └── EmberIsle_Main.unity # 6-region survival island scene (URP ACES Filmic, Bloom threshold 1.05 / intensity 0.34 / scatter 0.78)
├── Scripts/
│   ├── Core/                # EmberIsle.Core.asmdef (Enums, Models incl. IslandWorldModel & SurvivalExpansionModels, CharacterProfileSO, EventChannels, HairSpringBone, HumanoidFootIkDriver, ItemGripResolver)
│   ├── Narrative/           # EmberIsle.Narrative.asmdef (InkStoryRunner, NarrativeManager)
│   ├── Gameplay/            # EmberIsle.Gameplay.asmdef (Managers, SaveLoadManager, Farming/Fishing, Traps, BlueprintSiteInteractable, CharacterAppearanceSync, ViewmodelRigController, TorchLightFlicker, NightCreatureAI)
│   ├── UI/                  # EmberIsle.UI.asmdef (Obsidian Slate & Warm Ember HUD, 3-Col Craft, BuildModeHud, ItemToast3DPanel, BloodMoonAlertBanner, DiegeticWorldBadgeController, CharacterCreationPanel, CharacterPreviewStageController, ItemPreviewStageController)
│   └── Editor/              # EmberIsle.Editor.asmdef (EmberIsleProjectBuilder v20, EmberIsleAssetImporter, EmberIsleUiSceneBuilder, ItemIconBaker, ProceduralMeshPrimitives, ProceduralItemMeshGenerator, ProceduralArchetypeMeshBuilder, ProceduralArchetypeMeshBuilderBatch2, ItemCatalogBatch1Definitions, ItemCatalogBatch2Definitions, ProceduralCharacterMeshBuilder)
├── Shaders/
│   ├── EmberIsle_StylizedLit.shader
│   ├── EmberIsle_Water.shader
│   ├── EmberIsle_PBRTerrain.shader
│   └── EmberIsle_FoliageWind.shader
└── Tests/
    ├── EditMode/            # EmberIsle.Tests.EditMode.asmdef (10 *Tests.cs files incl. CatalogIntegrityTests & UiAndCharacterTests — 31 tests)
    └── PlayMode/            # EmberIsle.Tests.PlayMode.asmdef (EmberIslePlaytestTests.cs — 9 visual + gameplay playtests)
```

## 2. Core Managers & Data Flow
- `GameSessionManager`: Selects active `SurvivalModeConfigSO`, orchestrates **once-per-run** `CharacterCreationPanel` flow (`OpenCharacterCreationForTest()` / future `OpenCharacterCreationFromItem()` hook), manages pause/cursor lock/restart, notifies `DayNightController` and `WorldSpawnerDirector`.
- `SaveLoadManager`: Serializes `EmberIsleSaveData` JSON (day/time, weather, player position/yaw, respawn point, vitals, inventory, discovered regions, placed buildings via `PlacedBuildPieceMarker`, plus 6 character customization fields).
- `WorldExplorationManager` & `WeatherController`: Track transitions across the 6 `IslandRegionCatalog` biomes and dynamic `WeatherState` shifts (rain auto-waters planted `CropPlotStation` beds).
- `PlayerSurvivalController` -> raises `VitalsEventChannelSO`, `ItemEventChannelSO`, `InventorySnapshotEventChannelSO`, `ItemToastEventChannelSO`, and `CharacterProfileEventChannelSO` (synced to FP arms & 3P avatar via `CharacterAppearanceSync`).
- `TorchLightFlicker` + `ViewmodelRigController`: Zero-GC 3-octave Perlin firelight flicker powering a single shadow-casting `HeldTorchLight` parented under `playerGo` (stays lit across both 1P & F5 3P; `tipOffset = (0, 0.52, 0.12)`, `10.6–13.6` intensity, `22m` range, `LightShadows.Soft` / `Medium` res) plus lit flickering `World_Torch` (`6.5` intensity, `11m` range, `LightShadows.None`), preserving `IWarmthSource` / `repelsShadowStalkers = true` (`warmthAura = 12f`).
- `CoastalFishingController` & `CropPlotStation`: Coastal shoreline fishing (`FishingRod` -> `CoastalTrout` / `LagoonPerch`) and 15-crop multi-species farming (`BerrySeed`, `EmberHerbSeed`, `SunRootSeed`, plus 12 Batch 2 crops from `TurnipSeed` to `ChiliPepperSeed`) with reusable `WaterFlask` (`2x` speed, `Soil_Wet` swap).
- `BaseBuildingController` & `BlueprintSiteInteractable`: Places `DeadfallTrapStation` (`4` charges, rearm/repair), `BrazierPalisadeStation` (`IWarmthSource`), and incremental build sites respecting `CozySandbox` (`0.5x` / `freeBuildCost`), emitting `BuildModeStateEventChannelSO`.
- `NightCreatureAI`: Patrol/hunt/flee behavior with fire recoil (`IWarmthSource`) and cached `TerrainCollider.Raycast` + non-alloc ground snapping (`SnapToGround`).
- `EmberIsle.UI` Pure Event-Channel Layer: The 10 new/redesigned UI scripts (`SurvivalHudController`, `CraftingInventoryPanel`, `BuildModeHud`, `ContextualHudController`, `ItemToast3DPanel`, `BloodMoonAlertBanner`, `DiegeticWorldBadgeController`, `UiMicroInteraction`, `CharacterCreationPanel`, `CharacterPreviewStageController`) plus `ItemPreviewStageController` & `NarrativeDialoguePanel` communicate strictly via Event Channels (`0` `EmberIsle.Gameplay` refs); only legacy `CompassAndMapHud` and `GameModeMenuPanel` retain pre-existing `EmberIsle.Gameplay` refs.

## 3. 4-Stage Hard Gate Tracker
| Stage | Goal | Hard Gate Status |
| :--- | :--- | :--- |
| **1. Greybox Prototype** | FPS locomotion, gather-thunk, inventory, campfire warmth | Complete (included in Vertical Slice architecture) |
| **2. Vertical Slice** | 24 bespoke 3D items, URP PBR shaders, 3 modes, base building, Blood Moon AI, Ink story, HUD + 3D inspect preview | **Verified** |
| **3. Content Production** | **Wave 1 + Wave 2 + Gói 1 + Gói 2 Đợt 1 & 2 + 3D Hotbar Icons + Sculpted Hair/Torch (`v19`) + Spine Articulation, Locomotion Flow & Rigidbody Physics (`v20`) Complete:** Matte Pacific Northwest PBR & Triplanar terrain, F5 3-mode camera (`F6` QuickSave), **Blender 5.3 + MPFB2 CC0 69-bone Humanoid 3P survivor (`30,528` tris on `Body_0`)** w/ normalized finger Bone Rolls (`0.0143–0.0155m`), **all 8 hairstyles (`Hair_0..7`) w/ union scalp under-cap + hard crown weight lock (`non_head_crown=0, scalp_pokes=0, max_poke=0.0000m`)**, **17 upgraded 3P clips (`v20`)** w/ multi-bone `Spine`/`Chest`/`UpperChest`/`Neck`/`Head` counter-rotation & coronal counter-roll, `~20°` sprint lean, `2f` jump anticipation + chest lift, floating fall balance & elastic `Anim_Land` rebound, **4-layer `EmberIsle_Survivor3P`** (`UpperBodyAttack` dynamic weight `0 -> 1 -> 0` + non-exit-time interruptible `Anim_Land -> StandingLocomotion`), **HairSpringBone** (5 capsules + 3 spheres), **`HumanoidFootIkDriver`** (instant airborne zero + `MoveTowards`/`SmoothDamp` ramp-in), **`CharacterAppearanceSync`** (zero-GC `SmoothDamp` spine banking leaving feet flat), **`FirstPersonController` migrated to `Rigidbody` + `CapsuleCollider`** (`FixedUpdate` + `linearVelocity` + `Interpolate` + `Continuous`, `0.12s` Coyote/Buffer, Ease-Out accel/decel curves, anti-flicker slope grounding), **`NightCreatureAI`** `MeshCollider` terrain grounding, **Realistic Night `Torch` Lighting** (zero-GC `TorchLightFlicker`, `HeldTorchLight` `10.6–13.6` / `22m` / `Soft Shadows` across 1P & F5 3P, `World_Torch` `6.5` / `11m` / `Shadows.None`, 4-layer upward `+Y` VFX), **26 Lô 1 Blender FBX tools**, **133 items / 88 recipes / 13 build pieces / 15 farmable crops**, 215 island nodes. *(Lô 2 & Đợt 3–6 queued)* | **Verified (`31/31` EditMode + `9/9` PlayMode Passed, `0` shadow/console warnings)** |
| **4. Polish & Profiling** | Unity Profiler draw-call / GC pass, extended soak test, clean player build | Planned |
