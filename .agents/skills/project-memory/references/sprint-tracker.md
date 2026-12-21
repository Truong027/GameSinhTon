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
- **ACTIVE — V28 Đợt B: Full Survival Animation Suite & Kimodo State Machine (`CurrentBuildVersion = EmberIsle_Stage4_SurvivalAnimSuite_v28b`)**: COMPLETE & VERIFIED
  - **Blender & Kimodo Pipeline**: Added 9 In-Place Bezier survival actions (`Anim_SitIdle` cross-legged ground sit, `Anim_GatherPickup`, `Anim_ChopTree`, `Anim_MineOre`, `Anim_AttackMelee`, `Anim_BowDraw`, `Anim_FishCast`, `Anim_FishWait`, `Anim_FishReel`; `CrownAudit Hair_0..7 = 0`, `FingerAlign 0.0143–0.0155m`); added `STANDARD_SURVIVAL_CLIPS` + `--batch-dir` to `kimodo_retarget_bridge.py` & updated `README_KimodoImport.txt`.
  - **Animator & Zero-GC Gameplay Triggers**: Extended `EmberIsle_Survivor3P.controller` (keeps 4 layers, `iKPass = true`, Layer 3 `defaultWeight = 0f`) & `EmberIsle_FPArms.controller` (5 states); added `SurvivalActionAnim`, `X` sit toggle + auto-stand (`FirstPersonController`), Foot IK suppression + `-0.52m` smooth ground drop (`HumanoidFootIkDriver` + `CharacterAppearanceSync`), `TriggerActionSwing` (`ViewmodelRigController`), item-mapped Chop/Mine/Melee/Bow/Gather/Fishing triggers.
  - **Verification**: `BUILD_EXIT=0`, **`41/41` EditMode**, **`18/18` PlayMode**; visually verified all 9 F5 3P action captures in `playtest_v28b/` (`SitIdle` flush on grass, `GatherPickup` planted, `MineOre` overhead, `AttackMelee`, `ChopTree`, `BowDraw`, `FishCast`/`Wait`/`Reel`).

## Next Queue
- [ ] **V28 Đợt C (`v28c`)**: Remodel all 52 seafood species across 8 anatomical groups + 6 dedicated seafood PBR triplets + rebake 263 icons.
- [ ] Migrate remaining **13 `BuildPieces`** and **10 `ResourceNodes`** to Blender 5.3 FBXs; rebuild clean Win64 Release Player.
