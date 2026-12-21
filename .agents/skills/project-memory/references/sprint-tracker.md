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
- **ACTIVE — Stage 4 Release Candidate: Profiling, Soak Test & Clean Win64 Build (`CurrentBuildVersion = EmberIsle_Stage4_ReleaseCandidate_v25`)**: COMPLETE & VERIFIED
  - **GC & Render Optimizations**: `NonAlloc` physics (`NightCreatureAI`, `PlayerSurvivalController`, `FirstPersonController`), cached `StringBuilder`/hash UI strings (`CompassAndMapHud`, `SurvivalHudController`, `SurvivalVitalsModel`), throttled `PlayerInteractionController` prompts, `ProfilerMarker`s, `enableInstancing = true` on `Mat_PBR_*`, soft radial alpha falloff on `FX_FlameSoft.png`.
  - **Profiler Before → After (`NVIDIA GTX 1650`, D3D11, `41–48` Draw Calls, `19` SetPass)**: `S1` `1666→1321 B` (`max 7.74→4.47ms`, `~403 FPS`), `S2` `634→293 B` (`~384 FPS`), `S3` `707→287 B` (`~380 FPS`), `S4_BloodMoon` **`1348→291 B (-78.4%)`**, `S5` `722→286 B` (`~236 FPS`), `S5b` `717→288 B` (`~360 FPS`).
  - **Verification & Release Gate (`v25`)**: `BUILD_EXIT=0`, `0` shadow/script warnings, **`37/37` EditMode**, **`15/15` PlayMode**, **3-day Blood Moon soak test `GC heap delta: +0.27 MB`**, Clean Win64 Release (`EmberIsleReleaseBuilder.cs` → `EmberIsle.exe` **`237.5 MB`**, `0` errors, 6s live smoke test **`0` runtime errors**).

## Next Queue
- [ ] Optional post-RC content: Đợt 4–6 (tiered build pieces, heavy craft stations & furniture, armor & charms) or Steam/distribution packaging.
