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
- **ACTIVE — Real-World 3D Prop Standard, Calibrated PBR & 263/263 Blender FBXs (`CurrentBuildVersion = EmberIsle_Stage3_RealWorldPbr263_v26`)**: COMPLETE & VERIFIED
  - **Standards & Textures**: Added Real-World 3D Prop & Calibrated PBR Law to `GEMINI.md`/`design.md`; generated 8 new/upgraded 512×512 triplets (`Wood_Neutral`, `Stone_Neutral`, `Paper_Parchment`, `Fruit_Skin`, `Plant_Organic`, `Petal_Floral`, `Meat_Raw`, `Meat_Cooked` -> 38 total).
  - **Calibrated Non-Plastic PBR (`EmberIsleProjectBuilder.cs`, `batch3_common.py`)**: Removed `Iron_Forged` overrides on `WoodNeutral`/`StoneNeutral`, lowered `PaperParchment` smoothness `0.85→0.20`, locked 28 matte dielectrics `<= 0.34`, forged metals `0.48–0.76`, preserved `enableInstancing = true`.
  - **Blender FBXs & Verification**: Upgraded 3 `build_batch3b_spices.py` herb packets + built `build_batch4a_produce_seeds.py` (35) + `build_batch4b_flora_survival.py` (36) -> **`264` `PROP_*.fbx` (`263/263` items + `CookingPot`, `0` legacy `Mesh_Item_*.asset`)**, rebaked **`263/263`** icons (`v26_icons_sheet.png`), **`38/38` EditMode**, **`16/16` PlayMode** (incl. daylight ground, 1P `CastawayJournal`, night campfire Art Director shots, `0` errors/shadow warnings).

## Next Queue
- [ ] Migrate remaining **13 `BuildPieces`** and **10 `ResourceNodes`** from procedural `.asset` meshes to Blender 5.3 FBXs.
- [ ] Re-run clean Win64 Release Player build (`EmberIsleReleaseBuilder`) if shipping `v26`, or Đợt 4–6 (tiered build pieces, heavy stations, armor & charms).
