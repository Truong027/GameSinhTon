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
- **Anatomical `ToolGrip` & Supinated `PalmCarry` + 1P Torch Framing (`v23`)**: COMPLETE & VERIFIED (`466a3c3`; 70-bone rig, palm sockets 1P+3P, `0` shadow/script warnings, `36/36` EditMode + `12/12` PlayMode).
- **UI/UX Glassmorphism Overhaul (`v24`)**: COMPLETE & VERIFIED (`e02eab7`; Damage-Ghosting, Radial Quick-Wheel `V`/MMB/`LB`, 3-slot `Campfire` cooking card, unified trims, `37/37` EditMode + `13/13` PlayMode).
- **Stage 4 Release Candidate: Profiling, Soak Test & Clean Win64 Build (`v25`)**: COMPLETE & VERIFIED (`dce7111`; `NonAlloc` physics, cached HUD strings, `S4_BloodMoon` GC `1348→291 B`, `enableInstancing = true`, 3-day soak `+0.27 MB`, Win64 Release `237.5 MB`, `37/37` EditMode + `15/15` PlayMode).
- **Real-World 3D Prop Standard, Calibrated PBR & 263/263 Blender FBXs (`v26`)**: COMPLETE & VERIFIED (`456158c`; `264` `PROP_*.fbx`, `0` legacy `Mesh_Item_*.asset`, `38` PBR triplets, `263/263` icons, `38/38` EditMode + `16/16` PlayMode).
- **ACTIVE — Precision Surface-Aware Grip, Wall Avoidance, Kimodo-SOMA-RP Bridge & Natural Daylight (`CurrentBuildVersion = EmberIsle_Stage4_PrecisionGripKimodo_v27b`)**: COMPLETE & VERIFIED
  - **Daylight & Non-Black Ground**: `DayNightController` (`1.85–3.10` sun, lifted `>=22°` day pitch, azimuth `128°`, `grdAmbDay 0.20→0.45`, skybox `1.05–1.32`), `EmberIsle_PBRTerrain.shader` (AO floor `0.36→0.68`, wet `0.48→0.68`, `pow(0.84)` linear soil lift), sunlit terrain tints, lifted ACES post-process (`postExposure 0.18`, `contrast 6`, `sat +6`, `shadows.w +0.03`).
  - **Precision Grip & Wall Avoidance (0 B/frame GC)**: `ItemDataSO` grip fields + 263-item defaults (`Ingot`/`Journal` `90°` Y cross-palm, `Farming → PalmCarry`, `0` `Open` fallbacks, `6` `OffHandSocket` prefabs), Blender socket/pose polish (`CrownAudit 0` pokes), `SurfaceAwareFingerSolver` (shaft cylinder `Ø 0.033 m` / `PalmCarry` OBB, `1.5 mm` stop), `AnalyticalTwoBoneArmIk`, `ViewmodelWallAvoidance` (`SphereCastNonAlloc`, `0.60 m` / `0.22 m` pullback).
  - **Kimodo-SOMA-RP Dual Bridge**: `ArtSource/Blender/kimodo_retarget_bridge.py` + `Art/Animations/Kimodo/README_KimodoImport.txt` + `KimodoImportIsolationPostprocessor` (In-Place Humanoid override merge preserving 4 layers, `iKPass = true`, `HairSpringBone`).
  - **Verification**: `BUILD_EXIT=0`, **`40/40` EditMode**, **`17/17` PlayMode** (`0` console/shadow warnings; visually verified sunlit ground, 1P/3P axe/bow/torch/rod/meat/ore/trout/journal/ingot, wall pullback & night campfire).

## Next Queue
- [ ] Optional: drop `Kimodo-SOMA-RP` FBX clips into `Assets/_Project/Art/Animations/Kimodo/` (or run `kimodo_retarget_bridge.py`).
- [ ] Migrate remaining **13 `BuildPieces`** and **10 `ResourceNodes`** from procedural `.asset` meshes to Blender 5.3 FBXs.
- [ ] Rebuild clean Win64 Release Player (`EmberIsleReleaseBuilder`) to ship `v27`.
