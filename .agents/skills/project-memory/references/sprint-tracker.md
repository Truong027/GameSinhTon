# Sprint Tracker & Living Project State — EmberIsle

> Keep concise (`< 80` lines). Update once at the end of a milestone.

## Current Phase & Active Hard Gate
- **Stage 1 (Greybox Prototype)**: COMPLETE (FPS locomotion, gather-thunk, inventory, campfire warmth).
- **Stage 2 (Vertical Slice)**: COMPLETE (24 bespoke 3D items, URP PBR shaders, 3 modes, base building, Blood Moon AI, Ink story, HUD + 3D inspect preview).
- **Stage 3 — Wave 1 (World & Modular Architecture)**: COMPLETE & VERIFIED (6-region `IslandWorldModel`, `WeatherController`, `SaveLoadManager`, split stations, initial PBR shaders).
- **ACTIVE — Stage 3 — Gói 1 Polish + Gói 2 Đợt 1 (PBR Realism, F5 Camera, Rich Character Creator, Drag-Drop HUD & 83-Item Catalog)**: COMPLETE & VERIFIED (`760d808`, `ec64a1c`)
  - **Realistic PBR & World**: Recalibrated `24` PBR triplets (`28` Albedo incl. 4 foliage cards, `29` Normal incl. Water_Normal), matte Pacific Northwest `EmberIsle_PBRTerrain.shader`, Campfire 6-bar grate, `185` natural resource nodes across 6 regions incl. `CopperVein` & `CoalVein`. (Note: Blender MCP / Unity MCP unavailable and `blender.exe` not installed; meshes built procedurally via `PbrMeshBuilder` & verified via Unity 6 CLI.)
  - **Gói 1 Polish & Smooth Game Feel**: Fixed FP/3P character appearance sync, added `F5` First/Third-Back/Third-Front camera (`F6` QuickSave), expanded Character Creator (`4` bodies, `8` hairs, `8` hair/skin colors, `5` eye colors, `4` beards, `4` accessories, `6` outfits, `Randomize`), Minecraft drag-drop/split/merge, `AnimationCurve` swing/bobbing + 6-surface footsteps + `CinemachineImpulseManager.GetImpulseAt`, and `29` supersampled UI sprites/icons.
  - **Gói 2 — Đợt 1 Catalog (`#34–#83`)**: Expanded 1:1 PBR catalog to `83` `ItemDataSO` & `54` `CraftingRecipeSO` (`ProceduralArchetypeMeshBuilder` + `ItemCatalogBatch1Definitions`, `13` `BuildPieceDataSO`) with live `SearchInput` filtering in `CraftingInventoryPanel`.
  - **UI Isolation**: All new/redesigned `EmberIsle.UI` scripts use pure Event Channels (`0` Gameplay refs); only legacy `CompassAndMapHud` & `GameModeMenuPanel` retain `EmberIsle.Gameplay` refs.
  - **Verification**: `25/25` EditMode tests (`9` suites incl. `CatalogIntegrityTests`) & `6/6` PlayMode tests (`EmberIslePlaytestTests.cs`, `0` log issues) PASSED + Art Director screenshot inspection.

## Next Queue
- [ ] **Gói 2 — Đợt 2–6**: Farming/floral expansion (Đợt 2), seafood/cooking (Đợt 3), expanded build pieces (Đợt 4), workstations/furniture (Đợt 5), armor/charms (Đợt 6).
- [ ] **Stage 4 — Polish & Profiling**: Unity Profiler draw-call & GC alloc pass, extended soak test, clean player build.
