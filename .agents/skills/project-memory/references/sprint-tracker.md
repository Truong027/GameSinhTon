# Sprint Tracker & Living Project State — EmberIsle

> Keep concise (`< 80` lines). Update once at the end of a milestone.

## Current Phase & Active Hard Gate
- **Stage 1 (Greybox Prototype)**: COMPLETE (FPS locomotion, gather-thunk, inventory, campfire warmth).
- **Stage 2 (Vertical Slice)**: COMPLETE (24 bespoke 3D items, URP PBR shaders, 3 modes, base building, Blood Moon AI, Ink story, HUD + 3D inspect preview).
- **Stage 3 — Wave 1 (World & Modular Architecture)**: COMPLETE & VERIFIED (6-region `IslandWorldModel`, `WeatherController`, `SaveLoadManager`, split stations, initial PBR shaders).
- **ACTIVE — Realistic Human Character (Blender MPFB2) & Lô 1 (26 Core Tools/Weapons) + 3D Hotbar Icons (`CurrentBuildVersion = EmberIsle_Stage4_RealisticCharAndTools_v15`)**: COMPLETE & VERIFIED (uncommitted)
  - **Blender Character Pipeline**: Built in Blender `5.3.0` (`E:\GAME\blender.exe`) using MPFB2 CC0 (`CHAR_Survivor_Master.fbx`: 54-bone Humanoid rig + `RightHand_GripSocket`, `4` bodies ~18.5k tris, `8` hairs, `3` facial hairs, `3` accessories, `3` outfit details, `Anim_Idle/Walk/Sprint`; `CHAR_Survivor_FPArms.fbx`: 44-bone 5-finger FP arms + `ViewmodelHandSocket`, `FP_Grip_Open/Tool/Bow`). Exported from `ArtSource/Blender/build_survivor_character.py`. *(Note: Blender MCP not configured in `mcp_config.json`; `unity-mcp` exposes 0 tools -> executed via Blender & Unity 6 CLI directly.)*
  - **Lô 1 Tools & 1024×1024 PBR**: `ArtSource/Blender/build_batch1_tools.py` exported `26` beveled multi-submesh `PROP_*.fbx` core tools/weapons/arrows (`107` remaining items stay on procedural fallback); `generate_character_pbr_textures.py` generated `6` seamless `1024x1024` PBR triplets (`Skin_Human`, `Hair_Strand`, `Cloth_Woven`, `Leather_Fabric`, `Eye_Sclera`, `Eye_Iris`) with matte `_Mask` smoothness (`1.0f` scale). Re-baked `133/133` transparent 256px 3D icons (`ItemIconBaker`).
  - **Unity Importer & Runtime Sync**: Added `EmberIsleAssetImporter.cs` (Humanoid Avatar, Generic FP arms, AnimatorControllers, `Mat_PBR_*` remapping, FBX prop loader), updated `EmberIsleProjectBuilder.cs` (`v15`), `EmberIsleUiSceneBuilder.cs` (`StudioSoftbox.cubemap` probe), `CharacterAppearanceSync.cs`, `CharacterPreviewStageController.cs` (`0` Gameplay refs), and `ViewmodelRigController.cs` (`GripPose`).
  - **Verification**: `30/30` EditMode tests (`UiAndCharacterTests` Humanoid & zero-Gameplay checks + `CatalogIntegrityTests` 26 FBX & 133 icon checks) & `9/9` PlayMode tests (`EmberIslePlaytestTests` incl. character studio, 6 FP grips & F5 sword shots, `0` log issues) PASSED + visual critique.

## Next Queue
- [ ] **Lô 2 (Tài nguyên/Khoáng sản)** & **Lô 3 (Thực phẩm/Thuốc/Cổ vật)** in Blender 5.3, or **Đợt 3 (`#134–#183`)** Seafood/Cooking from `master_catalog_300.md`.
- [ ] **Stage 4 — Polish & Profiling**: Unity Profiler draw-call & GC alloc pass, extended soak test, clean player build.
