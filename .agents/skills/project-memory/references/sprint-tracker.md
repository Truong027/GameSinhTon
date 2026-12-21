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
- **Đợt 3 Thủy sản, Gia vị, Ẩm thực & `CookingPot` (`v22`)**: COMPLETE & VERIFIED (`5ce13c5`; `263` items, `188` recipes, `14` build pieces, `193` `PROP_*.fbx`, `12` `FoodBuffType`, `52`-species fishing, `36/36` EditMode + `11/11` PlayMode).
- **ACTIVE — Anatomical `ToolGrip` & Supinated `PalmCarry` + 1P Torch Framing (`CurrentBuildVersion = EmberIsle_Stage3_ToolPalmGrip_v23`)**: COMPLETE & VERIFIED
  - **Blender 5.3 (`build_survivor_character.py`)**: Added `RightHand_PalmSocket` (70 bones) & `ViewmodelPalmSocket` (`+Y = palm_in`, `+Z = knuckle_axis`), `align_palm_up()` (60% forearm / 40% hand supination), 2-axis thumb lock in `"grip"` (`72–88°`, 0 palm pokes) and open-cupped `"palm_carry"`; `CrownAudit 8/8` (`0` pokes), `FingerAlign 0.0143–0.0155m`.
  - **Unity Integration**: Added `ToolGrip`/`PalmCarry` aliases, `UsesPalmSocket`, and zero-GC `ApplyHeldVisualPose` in `CharacterRigTypes.cs` (`FlintKnife -> ToolGrip`); wired palm sockets in `ViewmodelRigController`, `CharacterAppearanceSync`, and `EmberIsleProjectBuilder`; compacted 1P `Viewmodel_Torch` flame VFX and replaced `Light.shadowResolution` with `UniversalAdditionalLightData` (`0` shadow/script warnings).
  - **Verification (`v23`)**: `BUILD_EXIT=0`, **`36/36` EditMode**, **`12/12` PlayMode** (`Playtest_ToolGripAndPalmCarry_VisualCritique` added). Visually matched reference photo on `v23_3p_toolgrip_closeup`, `v23_3p_palmcarry_closeup`, `v23_fp_toolgrip_torch`, `v23_fp_palmcarry_ingot`/`feast`.

## Next Queue
- [ ] **Phase B (`v24`) — UI/UX Overhaul (Glassmorphism)**: Damage-Ghosting bars, Radial Quick-Wheel (`V` / MMB / LB), 3-col Craft (`188` recipes) + Drag-Drop polish, 3-slot `Campfire` cooking world card, unified Modal styling.
- [ ] **Phase C (`v25` / Stage 4) — Profiling, Soak Test & Clean Release Build**: Unity Profiler 5-scenario Before/After (`0 B/frame` GC), SRP Batcher/Instancing/Shadows, 3-day Blood Moon soak test, clean Win64 Release build.
