# PROJECT_BLUEPRINT.md — EmberIsle Technical Map

## 1. Folder Layout (`EmberIsle_Unity/Assets/_Project/`)
```text
Assets/_Project/
├── Art/
│   ├── Animations/Kimodo/   # 14 standalone In-Place Humanoid FBX clips (11 locomotion + 3 v34a fishing: Anim_FishCast, Anim_FishIdleWait, Anim_FishPullBite, preserveHierarchy=true, auto-configured by KimodoImportIsolationPostprocessor)
│   ├── Materials/           # URP Lit PBR multi-material sets (calibrated roughness/AO, MetalCopper/Bronze/Steel/Gold/Silver/ObsidianGlass/CrystalGem, Produce*/Leaf*/Petal*, Mat_PBR_EmberGlow HDR * 5.8f, Mat_FX_Flame/Smoke/Spark), Triplanar Terrain, Realistic Water, Foliage Wind, Skybox
│   ├── Meshes/              # Character/ (CHAR_Survivor_Master.fbx 70-bone Humanoid w/ normalized body Bone Rolls, 30 finger bones, 14 hair bones & RightHand_PalmSocket, CHAR_Survivor_FPArms.fbx 5-finger FP rig w/ ViewmodelPalmSocket, EmberIsle_Survivor3P/FPArms AnimatorControllers), Boats/ (BOAT_WoodenRaft.fbx 1730 tris, BOAT_ExplorerSailboat.fbx 1712 tris w/ closed double-sided SailMesh, bow brazier stanchion & solid transom), Items/ (336 Blender FBX props: 335/335 ItemDataSO + PROP_Station_CookingPot.fbx, 0 legacy Mesh_Item_*.asset), BuildPieces/ (14 Blender FBXs incl. BUILD_DeadfallHeavyLog.fbx, 0 legacy Mesh_Build_*.asset), Nodes/ (11 Blender FBXs incl. NODE_DryGrass.fbx w/ slope grounding & explicit foliage card UVs, 0 legacy Mesh_Node_*.asset), plus creatures & 6-region terrain
│   ├── Textures/PBR/        # 45 seamless calibrated PBR triplets (+ DryGrass_Straw matte <= 0.24, Foliage_DryGrass alpha-cutout pair) + StudioSoftbox.cubemap
│   └── UI/                  # 29 supersampled 2x UI frames, rings, pills, category/vital icons + ItemIcons/ (265 baked 256x256 transparent 3D PBR item sprite icons)
├── Config/
│   ├── Modes/               # SurvivalModeConfigSO (Survival, BloodMoonHardcore, CozySandbox w/ buildCostMultiplier & freeBuildCost)
│   ├── Character/           # Default CharacterProfileSO asset (4 bodies, 8 hairs, 8 hair/skin tones, 5 eyes, 4 beards, 4 accessories, 6 outfits)
│   ├── Items/               # 335 ItemDataSO assets (265 v33c + 70 v34 tools, rods, baits, cordage & strata drops)
│   ├── Recipes/             # 262 CraftingRecipeSO assets (190 v33c + 72 v34 recipes incl. cordage, Saw milling, tools, rods & baits)
│   ├── BuildPieces/         # 14 BuildPieceDataSO assets (incl. interactive CookingPot & 16-slot StorageChest)
│   ├── Events/              # Dedicated SO Event Channel assets (incl. Ev_CookingPotSnapshot/Action, Ev_ChestSnapshot/Action, Ev_GraphicsSettingsSnapshot/Action, UI/Craft/Toast/Badge/Character channels)
│   └── GameFeelConfig.asset # GameFeelConfigSO (incl. torch light intensity/range/flicker, hair spring & foot IK tuning)
├── Narrative/
│   └── emberisle_story.ink  # 3-Act branching Ink story (3 endings)
├── Prefabs/
│   ├── Items_World/         # 265 physical 3D pickup prefabs (World_Torch w/ 4-layer upward fire VFX + lit flickering PointLight, LightShadows.None)
│   ├── Items_Viewmodel/     # 265 first-person held 3D prefabs (Viewmodel_Torch w/ 4-layer upward fire VFX, shadowCastingMode Off)
│   ├── Boats/               # Boat_WoodenRaft.prefab (4-slot crate, bow torch IWarmthSource) & Boat_ExplorerSailboat.prefab (12-slot chest, unfurlable SailMesh, bow brazier IWarmthSource)
│   ├── BuildPieces/         # 14 snap-grid / station prefabs (incl. 15-crop CropPlot, DeadfallTrap, BrazierPalisade, CookingPot & 16-slot StorageChest)
│   ├── Nodes/               # 11 resource node prefabs (incl. CopperVein, CoalVein, WildHerbPatch, WildFlowerPatch, AloeCluster & DryGrass; 255 placed across biomes incl. 40 DryGrass)
│   ├── Character/           # Prefab_Survivor_3P.prefab (Blender 5.3 + MPFB2 CC0 Humanoid 3P survivor w/ 4 bodies, 8 hairs w/ union scalp under-cap, 3 facial hairs, 3 accessories, 3 outfit details)
│   └── Creatures/           # WildBoar & ShadowStalker prefabs
├── Scenes/
│   └── EmberIsle_Main.unity # 6-region survival island scene (URP ACES Filmic, Bloom threshold 1.05 / intensity 0.34 / scatter 0.78)
├── Scripts/
│   ├── Core/                # EmberIsle.Core.asmdef (Enums incl. BoatKind & FishingVisualPhase, Models incl. IslandWorldModel w/ SavedBoatData & SavedChestData, WorldTerrainEngine w/ WorldSeedUtility & FreeProceduralWorld, WaterWaveSampler Gerstner mirror, StorageChestModel 4-16 slots, WorldBiomesAndLandmarks w/ 11 OpenWorldBiome states, GraphicsSettingsModel, MarchingCubesTables/Mesher, SurvivalExpansionModels & CookingPotModel, EventChannels incl. Ev_ChestSnapshot/Action)
│   ├── Narrative/           # EmberIsle.Narrative.asmdef (InkStoryRunner, NarrativeManager)
│   ├── Gameplay/            # EmberIsle.Gameplay.asmdef (Managers, SaveLoadManager w/ chest & boat persistence, BoatController, BoatDeploymentController, StorageChestStation w/ starter & wilderness loot, 4-phase CoastalFishingController, CookingPotStation, RadialWheelController, CharacterAppearanceSync, ViewmodelRigController, TitleScreenCameraDirector, TorchLightFlicker, MarchingCubesJobs, WorldChunkManager, ChunkVegetationStreamer, ChunkStructureStreamer, FloatingOriginManager w/ extraWorldRoot & boat sync)
│   ├── UI/                  # EmberIsle.UI.asmdef (Obsidian Slate & Warm Ember HUD, AAA asymmetric left-rail Title Screen GameModeMenuPanel w/ blank Minecraft Seed, GraphicsSettingsPanel pure SO events Low..Ultra live URP apply, StorageChestPanel pure SO events 4/8/12/16 dynamic slots, RadialQuickWheelPanel, 3-Col Craft, CookingPotPanel, BuildModeHud, ItemToast3DPanel, BloodMoonAlertBanner, 3-Slot DiegeticWorldBadgeController, CompassAndMapHud w/ 8km Atlas [Z], CharacterCreationPanel, PreviewStages)
│   └── Editor/              # EmberIsle.Editor.asmdef (EmberIsleProjectBuilder v33c, EmberIsleReleaseBuilder, EmberIsleAssetImporter w/ TryLoadBoatFbx, EmberIsleUiSceneBuilder, ItemIconBaker, Procedural* Builders incl. 7 biome Struct_* prefabs w/ wilderness loot chests)
├── Shaders/
│   ├── EmberIsle_StylizedLit.shader
│   ├── EmberIsle_Water.shader
│   ├── EmberIsle_PBRTerrain.shader  # 10-layer Texture2DArray (+ TempleStone, DarkObsidian, SacredMarble) w/ exact 128x128 _BiomeMapTex, height splatting, 37°/71° anti-tiling, _WorldOriginOffset, _WorldSeedOffset, _FreeProceduralWorld
│   └── EmberIsle_FoliageWind.shader # GPU Instancing enabled (#pragma multi_compile_instancing + global _WorldOriginOffset across all 4 passes)
└── Tests/
    ├── EditMode/            # EmberIsle.Tests.EditMode.asmdef (15 *Tests.cs files incl. WorldChunkEngineTests, WorldBiomeAndLandmarkTests, WorldV33FreeWorldTests, WorldV33BoatsAndChestTests, WorldV33GraphicsSettingsTests — 68 tests)
    └── PlayMode/            # EmberIsle.Tests.PlayMode.asmdef (EmberIslePlaytestTests.cs + EmberIsleStage4BenchmarkTests.cs — 28 tests incl. v33a/v33b/v33c, Benchmark & Soak)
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
| **4. Polish & Profiling** | **v25–v32 + v33a COMPLETE (Wave 1):** **AAA Cinematic Survival Title Screen** (`TitleScreenCameraDirector` golden-hour campfire/ocean orbit, hidden arms & `GameplayHudGroup`, asymmetric left smoked-glass rail + hardware auto-detect + Seed + Graphics preset cycler), **Job-System Anti-Lag Chunk Engine** (`SampleSubChunkDensityJob` + `BakeMeshColliderJob` via Unity `6000.6` `EntityId`, camera-frustum priority, `<= 2.2ms/frame` budget, pooled `SetActive(true)`-first collider fix), **100% Free Procedural 8km World** (`FreeProceduralWorld`, `FindSafeProceduralSpawnPoint`, `EmberIsle_StoryLandmarks` detached from `EmberIsle_StarterWorld`), **10-layer `Texture2DArray` + exact 128×128 `_BiomeMapTex`**, **9+ Biomes** (`Desert` +10°C/+thirst, `AncientTemple`, `DarkCursedLand` dusk Stalkers, `SacredHeavenLand` 0 monsters/+Stamina/+Warmth), `ChunkStructureStreamer` (7 biome structures). *(Next: Wave 2 `v33b` Boats + Wave 3 `v33c` full `GraphicsSettingsPanel`.)* | **Verified (`60/60` EditMode + `26/26` PlayMode, `S1=533 / S2=526 / S3=721 / S4=427 / S5=156 / S5b=308 FPS`, `[V33a_PERF]=333 FPS MaxFrameMs=4.9ms LastBuildMs=0.48ms`, Soak `+0.30 MB`, `0` Console/Shadow errors)** |


## 4. Mốc v35 (`v35a` + `v35b`) — Đào quặng 3D địa tầng & Audio 44.1 kHz chuyên nghiệp
- **`WorldTerrainEngine.cs` / `VoxelExcavationController.cs` / `WorldChunkManager.cs`:** Thêm `DeepRock = 8` (`<= -108m`), `GetStratumHardness`, `OreStratificationTable.TriangularDepthWeight` + `SampleOreVeinAt`, 7 prefab `Node_Deep*Vein` (normal chuẩn outward, `_BumpMap`/`_MetallicGlossMap`/`enableInstancing = true`), `PopulateSubChunkOreVeins` (`slot.col.Raycast`, `ActiveVeins=85`), ring buffer đa nhát 8 slot và `WorldBadge` zero-GC.
- **`SoundscapeConfigSO.cs` / `ProceduralAudioBank.cs` / `AudioManager.cs` / `DynamicSoundscapeManager.cs`:** 4 bản nhạc nền Stereo 44.1 kHz (`Streaming`, `Vorbis 0.72`), bank SFX 44.1 kHz 3–4 biến thể Round-Robin (static cached) + 8 ambient loops, pool 32 voice có cooldown/priority stealing/`AudioReverbFilter`, `AudioLowPassFilter` `22000 -> 720 Hz` trong hang, 3D `CaveDrip`, crossfade nhạc A/B.
- **`GraphicsSettingsModel.cs` / `GraphicsSettingsPanel.cs` / `EmberIsleUiSceneBuilder.cs`:** Panel `960×760` tích hợp 5 thanh trượt `AUDIO MIXER` (`MASTER / MUSIC / SFX / AMBIENCE / UI`), thuần SO Event Channels, tương thích ngược JSON (`hasAudioVolumes`).
- **Nghiệm thu:** `BUILD_EXIT=0`, **`78/78` EditMode**, **`32/32` GPU PlayMode**, `[V35_MINING_AUDIO] ActiveVeins=85 CaveFactor=1.00 LPF=720Hz Reverb=1.00 Music=CaveDepths Voices=1/32 CooldownRej=1` (xem `VerWork/V35.md`).
