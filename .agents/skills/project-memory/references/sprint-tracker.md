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
- **ACTIVE — UI/UX Glassmorphism Overhaul (`CurrentBuildVersion = EmberIsle_Stage3_UiUxOverhaul_v24`)**: COMPLETE & VERIFIED
  - **Core/Gameplay**: Added `RadialMenuConfigSO`, `RadialWheelEventData`, `RadialWheelSnapshotEventChannelSO`, `RadialWheelSelectionEventChannelSO`, extended `WorldBadgeSnapshot` (`WorldBadgeCookSlot` × 3 + fuel bar); wired `V`/MMB/`LB` in `PlayerInputReader`, `IsRadialWheelOpen` in `GameSessionManager`, `RadialWheelController` (3 rings: Hotbar + Build 1-8 + Build 9-14), `BaseBuildingController` modal auto-hide, upgraded `CampfireStation`/`CropPlotStation`/`BlueprintSiteInteractable` badges.
  - **Pure SO UI (`EmberIsle.UI`)**: Damage-Ghosting bars (`0.18s` hold + `0.65s` trail) & `< 25%` food ring pulse (`SurvivalHudController`), `RadialQuickWheelPanel` (`1.12x` hover + hub tooltip), 3-slot `Campfire` cooking card (`READY!` / pulsing `!BURN` + fuel bar in `DiegeticWorldBadgeController`), Warm Ember drop highlight (`InventorySlotInteractHandler`), brighter `ItemPreviewStudio`, unified Warm Ember trims & compact `BuildModeBar` (`1092px`, clear of `VitalsPanel`).
  - **Verification (`v24`)**: `BUILD_EXIT=0`, **`0` shadow/script warnings**, **`37/37` EditMode**, **`13/13` PlayMode** (`Playtest_UiUxGlassmorphismOverhaul_VisualCritique` added; visually verified all 8 `v24_*.png`).

## Next Queue
- [ ] **Phase C (`v25` / Stage 4) — Profiling, Optimization, Soak Test & Clean Release Build**: 5-scenario Dev Player Profiler baseline (`0 B/frame` GC), SRP Batcher/GPU Instancing/Shadows, torch flame quad softness note, 3-day Blood Moon soak test, clean Win64 Release build & Before/After report.
