# Sprint Tracker & Living Project State — EmberIsle

> Keep concise (`< 80` lines). Update once at the end of a milestone.

## Current Phase & Active Hard Gate
- **Stage 1 (Greybox Prototype)**: COMPLETE (FPS locomotion, gather-thunk, inventory, campfire warmth).
- **Stage 2 (Vertical Slice)**: COMPLETE (24 bespoke 3D items, URP PBR shaders, 3 modes, base building, Blood Moon AI, Ink story, HUD + 3D inspect preview).
- **ACTIVE — Stage 3 (Content Production — Wave 1 World Expansion)**: COMPLETE & VERIFIED
  - **Core & World**: 6-region `IslandWorldModel` (`CastawayCove`, `WhisperingPines`, `SignalCliffs`, `AshenCaldera`, `EmeraldLagoon`, `ShipwreckReef`), `WeatherController`, `WorldExplorationManager`, `SaveLoadManager`, `PlacedBuildPieceMarker`.
  - **Modular Stations & Interactables**: Split `SurvivalStations.cs` into `CropPlotStation`, `DeathPouchInteractable`, `SmelterStation`, `StorageChestStation`, `WorkbenchStation`, `RespawnBedStation`, `FreshwaterSpringInteractable`, `AncientBrazierInteractable`, `LootCrateInteractable`, `JournalRelicInteractable`, `SpikeTrapHazard`.
  - **Events & UI**: Dedicated SO Event Channels (`Void`, `Float`, `String`, `Item`, `Vitals`, `Time`, `InteractionPrompt`, `Narrative`), `CompassAndMapHud`.
  - **Rendering & Art**: `EmberIsle_PBRTerrain.shader`, `EmberIsle_FoliageWind.shader`, `EmberIsle_Water.shader`, `EmberIsle_StylizedLit.shader`, 18 PBR texture triplets (`54` PNGs).
  - **Verification**: `12/12` EditMode tests (`6` suites) + `3/3` PlayMode tests (`EmberIslePlaytestTests.cs`: beach/swim stability, terrain/node/creature grounding, core loop + save/load, 0 console/shadow errors).

## Next Queue
- [ ] **Stage 3 — Wave 2**: Expand biome-specific POIs/encounters (highland relay ruins, caldera hazards, reef wrecks), Blood Moon elite/boss threat, and deeper `emberisle_story.ink` acts/dialogues.
- [ ] **Stage 4 — Polish & Profiling**: Unity Profiler draw-call & GC alloc pass, extended soak test, clean player build.
