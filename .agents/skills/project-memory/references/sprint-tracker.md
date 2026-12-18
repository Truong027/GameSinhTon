# Sprint Tracker & Living Project State — EmberIsle

> Keep concise (`< 80` lines). Update once at the end of a milestone.

## Current Phase & Active Hard Gate
- **Stage 1 (Greybox Prototype)**: COMPLETE (FPS locomotion, gather-thunk, inventory, campfire warmth).
- **Stage 2 (Vertical Slice)**: COMPLETE (24 bespoke 3D items, URP PBR shaders, 3 modes, base building, Blood Moon AI, Ink story, HUD + 3D inspect preview).
- **Stage 3 — Wave 1 (World & Modular Architecture)**: COMPLETE & VERIFIED (6-region `IslandWorldModel`, `WeatherController`, `SaveLoadManager`, split stations, initial PBR shaders).
- **ACTIVE — Stage 3 — Gói 1 Polish + Gói 2 Đợt 1–2 (PBR Realism, F5 Camera, Rich Character Creator, Drag-Drop HUD & 133-Item Catalog)**: COMPLETE & VERIFIED (`760d808`, `ec64a1c`, `3fa4631`)
  - **Realistic PBR & World**: Calibrated `27` PBR triplets (`31` Albedo incl. 4 foliage cards, `32` Normal incl. Water_Normal, new neutral `Plant_Organic`/`Fruit_Skin`/`Petal_Floral` maps), matte Pacific Northwest `EmberIsle_PBRTerrain.shader`, `10` resource node prefabs & `215` placed nodes across 6 regions incl. `CopperVein`, `CoalVein`, `WildHerbPatch`, `WildFlowerPatch`, `AloeCluster`. *(Blender MCP / Unity MCP unavailable & `blender.exe` not installed; meshes built procedurally via `PbrMeshBuilder` & verified via Unity 6 CLI.)*
  - **Gói 1 Polish & Smooth Game Feel**: Fixed FP/3P character appearance sync, `F5` First/Third-Back/Third-Front camera (`F6` QuickSave), expanded Character Creator, Minecraft drag-drop/split/merge, `AnimationCurve` swing/bobbing + 6-surface footsteps + Cinemachine impulse, and `29` supersampled UI sprites/icons.
  - **Gói 2 — Đợt 1 & 2 Catalog (`#34–#133`)**: Expanded 1:1 PBR catalog to `133` `ItemDataSO`, `88` `CraftingRecipeSO`, `13` `BuildPieceDataSO`, `15`-crop `CropPlotStation` support, `3` new botanical crates, and live `SearchInput` filtering in `CraftingInventoryPanel`.
  - **UI Isolation**: All new/redesigned `EmberIsle.UI` scripts use pure Event Channels (`0` Gameplay refs); only legacy `CompassAndMapHud` & `GameModeMenuPanel` retain `EmberIsle.Gameplay` refs.
  - **Verification**: `26/26` EditMode tests (`10` `*Tests.cs` files incl. `CatalogIntegrityTests`) & `7/7` PlayMode tests (`EmberIslePlaytestTests.cs`, `0` log issues) PASSED + Art Director screenshot inspection.

## Next Queue
- [ ] **Gói 2 — Đợt 3–6**: Seafood/cooking (Đợt 3), expanded build pieces (Đợt 4), workstations/furniture (Đợt 5), armor/charms (Đợt 6).
- [ ] **Stage 4 — Polish & Profiling**: Unity Profiler draw-call & GC alloc pass, extended soak test, clean player build.
