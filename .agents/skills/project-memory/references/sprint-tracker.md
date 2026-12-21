# Sprint Tracker & Living Project State — EmberIsle

> Keep concise (`< 80` lines). Update once at the end of a milestone.

## Current Phase & Active Hard Gate
- **Stage 1 (Greybox Prototype)**: COMPLETE (FPS locomotion, gather-thunk, inventory, campfire warmth).
- **Stage 2 (Vertical Slice)**: COMPLETE (24 bespoke 3D items, URP PBR shaders, 3 modes, base building, Blood Moon AI, Ink story, HUD + 3D inspect preview).
- **Stage 3 — Wave 1 (World & Modular Architecture)**: COMPLETE & VERIFIED (6-region `IslandWorldModel`, `WeatherController`, `SaveLoadManager`, split stations, initial PBR shaders).
- **Stage 3 — Hair, Locomotion & HUD Unocclusion (`v18`)**: COMPLETE & VERIFIED (sculpted hair shells, Bezier 3P animations + `Anim_Land`, unstiffened `HumanoidFootIkDriver`, Screen-Space Overlay `DiegeticWorldBadge`, auto-fit `ItemPreviewStageController`).
- **Stage 3 — Hair, Scalp Under-Cap & Night Torch (`v19`)**: COMPLETE & VERIFIED (`8/8 CrownAudit` `0` pokes, `FingerAlign 0.0143–0.0155m`, zero-GC `TorchLightFlicker`, `HeldTorchLight` across 1P & F5 3P, `31/31` EditMode + `9/9` PlayMode).
- **Stage 3 — Spine Articulation, Locomotion Flow & Rigidbody Physics (`v20`)**: COMPLETE & VERIFIED (`0be1e05`; multi-bone spine waves, `UpperBodyAttack` dynamic `0 -> 1 -> 0`, `Rigidbody`+`CapsuleCollider`, `0.12s` Coyote/Buffer, `NightCreatureAI` `MeshCollider` snap, `31/31` EditMode + `9/9` PlayMode).
- **ACTIVE — Lô 2 Blender FBX Resources, Minerals, Gems & Ingots (`CurrentBuildVersion = EmberIsle_Stage3_Batch2PropsFbx_v21`)**: COMPLETE & VERIFIED
  - **Blender 5.3 Pipeline (`ArtSource/Blender/build_batch2_resources.py` -> `PROPS_Batch2_Resources.blend`)**: Sculpted, beveled, UV-unwrapped & exported **36** multi-submesh Y-up `PROP_*.fbx` meshes (`148–976` tris/prop; `11` woods/byproducts, `18` stones/ores/minerals/gems, `7` ingots/fasteners) preserving exact `Mat_PBR_<PbrMatId>` slots and bright neutral bases (`WoodNeutral`/`StoneNeutral`/`CrystalGem`) for all `14` `useVisualTint=true` items. Visually polished & approved `blender_props_batch2_sheet.png` (`1920x1440`) before Unity import.
  - **Unity Integration (`EmberIsleProjectBuilder.cs`, `ItemIconBaker.cs`)**: Raised FBX coverage **`26/133` -> `62/133`**, deleted all `36` replaced legacy procedural `Mesh_Item_*.asset` files cleanly, unified `WoodLog`/`StickBundle` icon pose + added tilted `IronNails` tray pose, re-baked **`133/133`** transparent 256×256 3D PBR icons.
  - **Verification (`v21`)**: `BUILD_EXIT=0` (`-force-d3d11`; `Loaded 62 imported Blender FBX prop meshes`), **`32/32` EditMode** (`Batch2Resources_All36UseImportedBlenderFbxMeshes` added) & **`10/10` PlayMode** (`Playtest_Batch2ResourcesFbx_VisualCritique` added, `0` console/shadow errors). Visually inspected `v21_batch2_world_props`, `1p_hold`, `3p_hold`, `hotbar_icons`, and `v21_icons_sheet`.

## Next Queue
- [ ] **Đợt 3 (`#134–#183`, +50 items)** Thủy sản, Gia vị & Ẩm thực (`CoastalFishingController`, `NutritionModel`, `88+` recipes) — run 5-question `/grill-me` + Implementation Plan table first.
- [ ] **Stage 4 — Polish & Profiling**: Unity Profiler draw-call & GC alloc pass (`0 B/frame`), 1P Torch flame framing polish, extended soak test, clean Release Player build.
