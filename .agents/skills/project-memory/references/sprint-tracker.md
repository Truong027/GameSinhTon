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
- **Precision Surface-Aware Grip, Wall Avoidance, Kimodo-SOMA-RP Bridge & Natural Daylight (`v27b`)**: COMPLETE & VERIFIED (`3c50955`; sunlit ground, `SurfaceAwareFingerSolver`, `AnalyticalTwoBoneArmIk`, `ViewmodelWallAvoidance`, dual `Kimodo-SOMA-RP` bridge, `40/40` EditMode + `17/17` PlayMode).
- **V28 Đợt A: Zero-Drift Palm Alignment, Flush Wraps & Unobstructed `OffHandSocket` IK (`v28a`)**: COMPLETE & VERIFIED (`53e8eb3`; slim wraps, unobstructed 1P `FishingRod`/`WoodSpear`, `rotationWeight`, `40/40` EditMode + `17/17` PlayMode).
- **V28 Đợt B: Full Survival Animation Suite & Kimodo State Machine (`v28b`)**: COMPLETE & VERIFIED (`1b36333`; 9 new In-Place Bezier actions, `--batch-dir`, `X` sit + `-0.52m` ground drop, `41/41` EditMode + `18/18` PlayMode).
- **V28 Đợt C: 52 Anatomical Realistic Seafood Species & 6 Dedicated Seafood PBR Triplets (`v28c`)**: COMPLETE & VERIFIED (`f20cf7b`; 6 new PBR triplets -> 44 total, 52 remodeled seafood FBXs `260..660 tris`, `263/263` icons, `42/42` EditMode + `19/19` PlayMode).
- **ACTIVE — V29: 14 BuildPieces + 10 ResourceNodes Blender FBXs & Clean Win64 Release Crash Fix (`CurrentBuildVersion = EmberIsle_Stage4_BuildNodesFbx_Release_v29`)**: COMPLETE & VERIFIED
  - **24 New World FBXs (0 legacy `Mesh_Build_*.asset` / `Mesh_Node_*.asset`)**: Sculpted `build_batch5a_buildpieces.py` (14 `BUILD_*.fbx` incl. hollow `CropPlot`, centered `DeadfallHeavyLog`, aligned `Doorway`/`Campfire`/`RespawnBed`/`StorageChest`/`StoneSmelter`/`BrazierPalisade`) & `build_batch5b_nodes.py` (10 `NODE_*.fbx` w/ `-0.14..-0.48m` slope grounding, prominent ore seams & explicit `[0,1]x[0,1]` foliage cards).
  - **Win64 Release Crash Fix**: Split embedded `CharacterTurntableDrag` & `PreviewDragRotator` into standalone `.cs` (`0` `!u!115` blocks in `EmberIsle_Main.unity`, ending `level0 is corrupted!`), added Standalone shader fallbacks in `CoastalFishingController.EnsureVisuals()`, and hardened `EmberIsleReleaseBuilder` (`EmberIsleStudio`/`EmberIsle`, `1920x1080`, D3D11→D3D12, stale output cleanup).
  - **Verification**: `BUILD_EXIT=0`, **`44/44` EditMode**, **`20/20` PlayMode** (`v29_buildpieces_showcase.png`, `v29_resourcenodes_showcase.png`), Win64 Release **`247.7 MB` (`errors=0`)**, live 10s `EmberIsle.exe` smoke-test (`HAS_EXITED=False`, **`LOG_ERRORS=0`**).

## Next Queue
- [ ] Optional playtest feedback polish / Steam packaging / custom game icon.
- [ ] Optional Kimodo-SOMA-RP batch motion imports into `Assets/_Project/Art/Animations/Kimodo/`.
