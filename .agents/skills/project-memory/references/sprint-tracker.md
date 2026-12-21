# Sprint Tracker & Living Project State — EmberIsle

> Keep concise (`< 80` lines). Update once at the end of a milestone.

## Current Phase & Active Hard Gate
- **Stage 1 (Greybox Prototype)**: COMPLETE (FPS locomotion, gather-thunk, inventory, campfire warmth).
- **Stage 2 (Vertical Slice)**: COMPLETE (24 bespoke 3D items, URP PBR shaders, 3 modes, base building, Blood Moon AI, Ink story, HUD + 3D inspect preview).
- **Stage 3 — Wave 1 (World & Modular Architecture)**: COMPLETE & VERIFIED (6-region `IslandWorldModel`, `WeatherController`, `SaveLoadManager`, split stations, initial PBR shaders).
- **Stage 3 — Hair, Locomotion & HUD Unocclusion (`v18`)**: COMPLETE & VERIFIED (sculpted hair shells, Bezier 3P animations + `Anim_Land`, unstiffened `HumanoidFootIkDriver`, Screen-Space Overlay `DiegeticWorldBadge`, auto-fit `ItemPreviewStageController`).
- **Stage 3 — Hair, Scalp Under-Cap & Night Torch (`v19`)**: COMPLETE & VERIFIED (`8/8 CrownAudit` `0` pokes, `FingerAlign 0.0143–0.0155m`, zero-GC `TorchLightFlicker`, `HeldTorchLight` across 1P & F5 3P, `31/31` EditMode + `9/9` PlayMode).
- **Stage 3 — Spine Articulation, Locomotion Flow & Rigidbody Physics (`v20`)**: COMPLETE & VERIFIED (`0be1e05`; multi-bone spine waves, `UpperBodyAttack` dynamic `0 -> 1 -> 0`, `Rigidbody`+`CapsuleCollider`, `0.12s` Coyote/Buffer, `NightCreatureAI` `MeshCollider` snap, `31/31` EditMode + `9/9` PlayMode).
- **Lô 2 Blender FBX Resources, Minerals, Gems & Ingots (`v21`)**: COMPLETE & VERIFIED (`521a9b5`; `36` beveled Y-up `PROP_*.fbx` -> `62/133` FBX, `133/133` icons, `32/32` EditMode + `10/10` PlayMode).
- **ACTIVE — Đợt 3 Thủy sản, Gia vị, Ẩm thực & `CookingPot` (`CurrentBuildVersion = EmberIsle_Stage3_CulinarySeafoodPot_v22`)**: COMPLETE & VERIFIED
  - **Content & Systems**: `+130` items (**`263` `ItemDataSO`**), `+100` recipes (**`188` `CraftingRecipeSO`**), **`14` `BuildPieceDataSO`** (`CookingPot` pre-placed at `(1.4, y, -89.8)`), **12 `FoodBuffType`** buffs in `NutritionModel`/`SurvivalVitalsModel`/`PlayerSurvivalController` + HUD active buffs readout, **52-species weighted fishing** (`FishingRegionResolver.ResolveWeightedCatchId`), pure Event-Channel `CookingPotPanel` (`0` `EmberIsle.Gameplay` refs; filtered to `CookingPot` + edible/spice `Campfire` recipes).
  - **Blender 5.3 Props & Icons**: Exported **131** new Y-up `PROP_*.fbx` (`build_batch3a_seafood.py`, `build_batch3b_spices.py`, `build_batch3c_culinary.py`) -> **`193` `PROP_*.fbx` on disk** (`192/263` items + `PROP_Station_CookingPot.fbx`). Re-baked **`263/263`** icons with `-X` top-facing pitch in `ItemIconBaker.cs`.
  - **Fixes & Verification (`v22`)**: Split `CookingPotEventData`/`CookingPotSnapshotEventChannelSO`/`CookingPotActionEventChannelSO` (`0` `No script asset` warnings), set `interruptionSource = None` on `Land <-> StandingLocomotion` transitions in `EmberIsleAssetImporter.cs`, added explicit `Build_CookingPot.prefab` fallback, moved `World_PlantFiber` to `(0.1, 0, -92.5)`. `BUILD_EXIT=0`, **`36/36` EditMode**, **`11/11` PlayMode**, all 4 `v22_*.png` visually verified.

## Next Queue
- [ ] **Stage 4 — Polish, Profiling & Release Build**: Present Unity Profiler measurement plan (CPU/Draw Calls/`0 B/frame` GC, SRP Batcher/GPU Instancing/Shadows, 1P Torch flame framing, 3-day soak test, clean Release Player build) for approval before optimizing.
